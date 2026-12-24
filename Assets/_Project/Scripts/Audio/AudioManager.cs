using System;
using System.Collections.Generic;
using UnityEngine;
using SchoolEscape.NPC;
using SchoolEscape.Objectives;
using SchoolEscape.Inventory;
using SchoolEscape.Player;
using SchoolEscape.Puzzles;
using SchoolEscape.Stealth;

namespace SchoolEscape.Audio {
    /// <summary>
    /// Plays every sound of the game: pooled one-shots (2D and 3D), an ambience loop with random distant sounds,
    /// and music that reacts to suspicion and chases. It also hooks the game's events (items, flashlight, puzzles,
    /// objectives, zones, supervisor...) so most sounds need no extra code.
    /// One per scene. Place on the "AudioSystems" object.
    /// </summary>
    [AddComponentMenu("School Escape/Audio/Audio Manager")]
    public sealed class AudioManager : MonoBehaviour {
        private const string MusicKey = "opt_music";
        private const string SfxKey = "opt_sfx";

        public static AudioManager Instance { get; private set; }

        [SerializeField] private AudioLibrary library;

        [Header("Voices")]
        [Tooltip("How many sounds can play at the same time.")]
        [SerializeField, Range(4, 48)] private int poolSize = 20;

        [Header("Ambience")]
        [SerializeField] private bool playAmbience = true;
        [Tooltip("Seconds between random distant sounds (pipes, a door far away...).")]
        [SerializeField, Min(1f)] private float randomAmbienceMin = 25f;
        [SerializeField, Min(1f)] private float randomAmbienceMax = 70f;
        [SerializeField, Min(3f)] private float randomAmbienceDistance = 18f;

        [Header("Music")]
        [SerializeField] private bool playMusic = true;
        [Tooltip("Calm music normally, tense music when suspicion is high, chase music while chased.")]
        [SerializeField] private bool reactiveMusic = true;
        [SerializeField, Min(0.1f)] private float defaultFade = 2.5f;

        [Header("Footsteps without their own clips (reuse the walk steps, sped up)")]
        [Tooltip("Player run steps = the walk steps played this much faster/higher.")]
        [SerializeField, Range(0.5f, 2f)] private float runPitchMultiplier = 1.2f;
        [Tooltip("Supervisor walking = the walk steps at this pitch (below 1 = a bit heavier).")]
        [SerializeField, Range(0.5f, 2f)] private float supervisorWalkPitchMultiplier = 0.95f;
        [SerializeField, Range(0.5f, 2f)] private float supervisorRunPitchMultiplier = 1.2f;

        [Header("Automatic sounds")]
        [SerializeField] private bool hookGameEvents = true;
        [SerializeField, Min(0f)] private float zoneWarningCooldown = 20f;

        private sealed class MusicChannel { public AudioSource source; public float target; }

        private AudioSource[] _pool;
        private int _steal;
        private AudioSource _ambience;
        private MusicChannel[] _music;
        private float[] _lastPlayed;
        private float _musicVolume = 1f;
        private float _effectsVolume = 1f;
        private float _duck = 1f;
        private float _fadeTime = 2.5f;
        private SoundId _currentMusic = (SoundId)(-1);
        private float _nextRandomAt;
        private Transform _listener;
        private int _chasers;

        private SuspicionManager _suspicion;
        private ZoneManager _zones;
        private PlayerInventory _inventory;
        private PuzzleManager _puzzles;
        private Flashlight _flashlight;
        private ObjectiveManager _objectives;
        private readonly List<SupervisorBrain> _brains = new List<SupervisorBrain>();
        private readonly Dictionary<SchoolZone, float> _zoneSoundTimes = new Dictionary<SchoolZone, float>();

        // ---------------------------------------------------------------- Static helpers (safe when no manager exists)

        /// <summary>Plays a sound. Returns how many seconds it lasts (0 = nothing played).</summary>
        public static float Play(SoundId id, float volumeScale = 1f)
            => Instance != null ? Instance.PlayInternal(id, null, volumeScale) : 0f;

        public static float PlayAt(SoundId id, Vector3 position, float volumeScale = 1f)
            => Instance != null ? Instance.PlayInternal(id, position, volumeScale) : 0f;

        public static void SetMusicVolume(float value) {
            if (Instance != null) Instance._musicVolume = Mathf.Clamp01(value);
        }

        public static void SetEffectsVolume(float value) {
            if (Instance != null) Instance._effectsVolume = Mathf.Clamp01(value);
        }

        /// <summary>Pauses all game sounds (UI and music keep playing, music gets quieter).</summary>
        public static void SetPaused(bool paused) {
            AudioListener.pause = paused;
            if (Instance != null) Instance._duck = paused ? 0.4f : 1f;
        }

        // ---------------------------------------------------------------- Setup

        private void Awake() {
            if (Instance != null && Instance != this) {
                Debug.LogWarning("There is more than one AudioManager in the scene. This one is disabled.", this);
                enabled = false;
                return;
            }
            Instance = this;

            if (library == null) {
                Debug.LogError("AudioManager: no AudioLibrary assigned.", this);
                enabled = false;
                return;
            }

            library.EnsureAllEntries(); // picks up sounds added in newer versions
            _musicVolume = PlayerPrefs.GetFloat(MusicKey, 1f);
            _effectsVolume = PlayerPrefs.GetFloat(SfxKey, 1f);
            _lastPlayed = new float[Enum.GetValues(typeof(SoundId)).Length];
            for (int i = 0; i < _lastPlayed.Length; i++) _lastPlayed[i] = -999f;

            _pool = new AudioSource[poolSize];
            for (int i = 0; i < poolSize; i++) _pool[i] = CreateSource("Voice" + i);

            _ambience = CreateSource("AmbienceLoop");
            _ambience.loop = true;

            _music = new MusicChannel[2];
            for (int i = 0; i < 2; i++) {
                AudioSource s = CreateSource("Music" + i);
                s.loop = true;
                s.spatialBlend = 0f;
                s.ignoreListenerPause = true;
                _music[i] = new MusicChannel { source = s };
            }
        }

        private AudioSource CreateSource(string objectName) {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            return s;
        }

        private void Start() {
            AudioListener listener = FindFirstObjectByType<AudioListener>();
            _listener = listener != null ? listener.transform : null;

            if (hookGameEvents) HookEvents();
            StartAmbience();
            if (playMusic) RefreshMusic();
        }

        private void OnDestroy() {
            if (Instance == this) Instance = null;
            UnhookEvents();
        }

        // ---------------------------------------------------------------- Playing

        private float PlayInternal(SoundId id, Vector3? position, float volumeScale) {
            if (!enabled || library == null || !library.TryGet(id, out SoundEntry entry)) return 0f;

            AudioClip clip = entry.PickClip();
            float pitchMultiplier = 1f;
            if (clip == null && TryGetFallback(id, out SoundId fallbackId, out pitchMultiplier)
                && library.TryGet(fallbackId, out SoundEntry fallbackEntry)) {
                clip = fallbackEntry.PickClip();
            }
            if (clip == null) return 0f;

            int index = (int)id;
            float now = Time.unscaledTime;
            if (entry.cooldown > 0f && now - _lastPlayed[index] < entry.cooldown) return 0f;
            _lastPlayed[index] = now;

            AudioSource src = GetFreeSource();
            bool spatial = entry.spatial && position.HasValue;
            if (position.HasValue) src.transform.position = position.Value;

            src.clip = clip;
            src.volume = Mathf.Clamp01(entry.volume * volumeScale * CategoryVolume(entry.category));
            src.pitch = UnityEngine.Random.Range(entry.pitchMin, entry.pitchMax) * pitchMultiplier;
            src.spatialBlend = spatial ? 1f : 0f;
            src.minDistance = entry.minDistance;
            src.maxDistance = entry.maxDistance;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.ignoreListenerPause = id == SoundId.UiClick;
            src.loop = false;
            src.Play();
            return clip.length / Mathf.Max(0.1f, src.pitch);
        }

        // Sounds that have no clips of their own borrow the walk footsteps (at another pitch).
        private bool TryGetFallback(SoundId id, out SoundId fallback, out float pitch) {
            fallback = id;
            pitch = 1f;
            switch (id) {
                case SoundId.FootstepRun: fallback = SoundId.FootstepWalk; pitch = runPitchMultiplier; return true;
                case SoundId.SupervisorFootstepWalk: fallback = SoundId.FootstepWalk; pitch = supervisorWalkPitchMultiplier; return true;
                case SoundId.SupervisorFootstepRun: fallback = SoundId.FootstepWalk; pitch = supervisorRunPitchMultiplier; return true;
                default: return false;
            }
        }

        private AudioSource GetFreeSource() {
            for (int i = 0; i < _pool.Length; i++)
                if (!_pool[i].isPlaying) return _pool[i];
            _steal = (_steal + 1) % _pool.Length; // all busy: reuse the next one
            return _pool[_steal];
        }

        private float CategoryVolume(SoundCategory category)
            => category == SoundCategory.Music ? _musicVolume : _effectsVolume;

        // ---------------------------------------------------------------- Ambience

        private void StartAmbience() {
            if (!playAmbience) return;
            if (library.TryGet(SoundId.AmbienceLoop, out SoundEntry loop)) {
                AudioClip clip = loop.PickClip();
                if (clip != null) {
                    _ambience.clip = clip;
                    _ambience.spatialBlend = 0f;
                    _ambience.volume = loop.volume * _effectsVolume;
                    _ambience.Play();
                }
            }
            ScheduleRandomAmbience();
        }

        private void ScheduleRandomAmbience()
            => _nextRandomAt = Time.time + UnityEngine.Random.Range(randomAmbienceMin, randomAmbienceMax);

        private void Update() {
            UpdateMusicChannels();

            if (playAmbience) {
                if (_ambience.isPlaying && library.TryGet(SoundId.AmbienceLoop, out SoundEntry loop))
                    _ambience.volume = loop.volume * _effectsVolume;

                if (Time.time >= _nextRandomAt) {
                    ScheduleRandomAmbience();
                    Vector3 origin = _listener != null ? _listener.position : transform.position;
                    Vector3 dir = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward;
                    PlayInternal(SoundId.AmbienceRandom, origin + dir * randomAmbienceDistance * UnityEngine.Random.Range(0.6f, 1.2f) + Vector3.up, 1f);
                }
            }
        }

        // ---------------------------------------------------------------- Music

        public void PlayMusic(SoundId id, float fadeSeconds = -1f) {
            if (!playMusic || library == null || id == _currentMusic) return;
            _fadeTime = fadeSeconds > 0f ? fadeSeconds : defaultFade;
            _currentMusic = id;

            foreach (MusicChannel ch in _music) ch.target = 0f; // fade everything out first

            if (!library.TryGet(id, out SoundEntry entry)) return;
            AudioClip clip = entry.PickClip();
            if (clip == null) return;

            MusicChannel free = _music[0].source.isPlaying && _music[0].source.volume > 0.001f ? _music[1] : _music[0];
            free.source.Stop();
            free.source.clip = clip;
            free.source.volume = 0f;
            free.source.Play();
            free.target = entry.volume;
        }

        private void UpdateMusicChannels() {
            float step = Time.unscaledDeltaTime / Mathf.Max(0.1f, _fadeTime);
            foreach (MusicChannel ch in _music) {
                float want = ch.target * _musicVolume * _duck;
                ch.source.volume = Mathf.MoveTowards(ch.source.volume, want, step);
                if (ch.target <= 0f && ch.source.isPlaying && ch.source.volume <= 0.001f) ch.source.Stop();
            }
        }

        private void RefreshMusic() {
            if (!playMusic) return;
            if (!reactiveMusic) { PlayMusic(SoundId.MusicCalm); return; }

            SoundId wanted = SoundId.MusicCalm;
            float fade = 3f;
            if (_chasers > 0) { wanted = SoundId.MusicChase; fade = 1.2f; } else if (_suspicion != null && _suspicion.Level >= SuspicionLevel.Suspicious) { wanted = SoundId.MusicTense; fade = 2.5f; }

            // Fall back to a calmer track if the wanted one has no clips yet.
            if (wanted == SoundId.MusicChase && !HasClips(SoundId.MusicChase)) wanted = SoundId.MusicTense;
            if (wanted == SoundId.MusicTense && !HasClips(SoundId.MusicTense)) wanted = SoundId.MusicCalm;
            PlayMusic(wanted, fade);
        }

        private bool HasClips(SoundId id) => library.TryGet(id, out SoundEntry e) && e.HasClips;

        // ---------------------------------------------------------------- Automatic hooks

        private void HookEvents() {
            _suspicion = FindFirstObjectByType<SuspicionManager>();
            if (_suspicion != null) {
                _suspicion.LevelChanged += OnSuspicionLevel;
                _suspicion.PlayerCaught += OnCaught;
            }
            _zones = FindFirstObjectByType<ZoneManager>();
            if (_zones != null) _zones.ZoneEntered += OnZoneEntered;
            _inventory = FindFirstObjectByType<PlayerInventory>();
            if (_inventory != null) _inventory.ItemAdded += OnItemAdded;
            _puzzles = FindFirstObjectByType<PuzzleManager>();
            if (_puzzles != null) _puzzles.PuzzleOpened += OnPuzzleOpened;
            _flashlight = FindFirstObjectByType<Flashlight>();
            if (_flashlight != null) _flashlight.Toggled += OnFlashlight;
            _objectives = FindFirstObjectByType<ObjectiveManager>();
            if (_objectives != null) {
                _objectives.ObjectiveActivated += OnObjectiveActivated;
                _objectives.ObjectiveCompleted += OnObjectiveCompleted;
            }
            foreach (SupervisorBrain brain in FindObjectsByType<SupervisorBrain>(FindObjectsSortMode.None)) {
                _brains.Add(brain);
                brain.StateChanged += OnSupervisorState;
            }
        }

        private void UnhookEvents() {
            if (_suspicion != null) { _suspicion.LevelChanged -= OnSuspicionLevel; _suspicion.PlayerCaught -= OnCaught; }
            if (_zones != null) _zones.ZoneEntered -= OnZoneEntered;
            if (_inventory != null) _inventory.ItemAdded -= OnItemAdded;
            if (_puzzles != null) _puzzles.PuzzleOpened -= OnPuzzleOpened;
            if (_flashlight != null) _flashlight.Toggled -= OnFlashlight;
            if (_objectives != null) {
                _objectives.ObjectiveActivated -= OnObjectiveActivated;
                _objectives.ObjectiveCompleted -= OnObjectiveCompleted;
            }
            foreach (SupervisorBrain brain in _brains) if (brain != null) brain.StateChanged -= OnSupervisorState;
            _brains.Clear();
        }

        private void OnSuspicionLevel(SuspicionLevel from, SuspicionLevel to) {
            if (to > from && to != SuspicionLevel.Caught) Play(SoundId.SuspicionUp);
            RefreshMusic();
        }

        private void OnCaught() => Play(SoundId.CaughtSting);

        private void OnZoneEntered(SchoolZone zone) {
            bool warns = zone.ShowEntryMessage && (zone.Type == ZoneType.Restricted || zone.Type == ZoneType.HighSupervision);
            if (!warns || zone.EntrySound != null) return; // a zone with its own sound plays that one
            if (_zoneSoundTimes.TryGetValue(zone, out float last) && Time.unscaledTime - last < zoneWarningCooldown) return;
            _zoneSoundTimes[zone] = Time.unscaledTime;
            Play(SoundId.ZoneWarning);
        }

        private void OnItemAdded(ItemDefinition item, int amount) => Play(SoundId.ItemPickup);
        private void OnPuzzleOpened(PuzzleDefinition puzzle) => Play(SoundId.PuzzleOpen);
        private void OnFlashlight(bool on) => Play(on ? SoundId.FlashlightOn : SoundId.FlashlightOff);
        private void OnObjectiveActivated(ObjectiveDefinition o) => Play(SoundId.ObjectiveNew);
        private void OnObjectiveCompleted(ObjectiveDefinition o) => Play(SoundId.ObjectiveComplete);

        private void OnSupervisorState(SupervisorStateKind from, SupervisorStateKind to) {
            if (to == SupervisorStateKind.Chase) _chasers++;
            if (from == SupervisorStateKind.Chase) _chasers = Mathf.Max(0, _chasers - 1);
            RefreshMusic();
        }
    }
}