using System;
using System.Collections.Generic;
using UnityEngine;

namespace SchoolEscape.Audio {
    /// <summary>The clips and settings of one SoundId.</summary>
    [Serializable]
    public sealed class SoundEntry {
        public SoundId id;
        [Tooltip("Several clips = a random one each time (use 4-8 for footsteps).")]
        public AudioClip[] clips = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float volume = 0.8f;
        [Range(0.5f, 2f)] public float pitchMin = 1f;
        [Range(0.5f, 2f)] public float pitchMax = 1f;
        public SoundCategory category = SoundCategory.Sfx;
        [Tooltip("3D sound: comes from a position, gets quieter with distance. Use mono clips for 3D sounds.")]
        public bool spatial;
        [Min(0.1f)] public float minDistance = 2f;
        [Min(1f)] public float maxDistance = 25f;
        [Tooltip("Minimum seconds between two plays of this sound.")]
        [Min(0f)] public float cooldown;

        [NonSerialized] private int _lastIndex = -1;

        public bool HasClips {
            get {
                if (clips == null) return false;
                foreach (AudioClip c in clips) if (c != null) return true;
                return false;
            }
        }

        /// <summary>A random clip, never the same one twice in a row.</summary>
        public AudioClip PickClip() {
            if (clips == null || clips.Length == 0) return null;
            if (clips.Length == 1) return clips[0];
            int index;
            int guard = 0;
            do { index = UnityEngine.Random.Range(0, clips.Length); } while (index == _lastIndex && ++guard < 8);
            _lastIndex = index;
            return clips[index];
        }
    }

    /// <summary>
    /// All game sounds in one asset. Create with School Escape > Setup > Add Audio System To Scene,
    /// then fill the clips in by hand or with School Escape > Audio > Auto-Fill Library From Folder.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "School Escape/Audio/Audio Library")]
    public sealed class AudioLibrary : ScriptableObject {
        [SerializeField] private List<SoundEntry> entries = new List<SoundEntry>();

        private Dictionary<SoundId, SoundEntry> _lookup;

        public IReadOnlyList<SoundEntry> Entries => entries;

        public bool TryGet(SoundId id, out SoundEntry entry) {
            if (_lookup == null) {
                _lookup = new Dictionary<SoundId, SoundEntry>();
                foreach (SoundEntry e in entries) if (e != null && !_lookup.ContainsKey(e.id)) _lookup.Add(e.id, e);
            }
            return _lookup.TryGetValue(id, out entry);
        }

        private void OnValidate() {
            _lookup = null;
            EnsureAllEntries();
        }

        /// <summary>Adds an entry (with sensible defaults) for every SoundId that is missing.</summary>
        public void EnsureAllEntries() {
            var present = new HashSet<SoundId>();
            foreach (SoundEntry e in entries) if (e != null) present.Add(e.id);
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
                if (!present.Contains(id)) entries.Add(CreateDefault(id));
        }

        [ContextMenu("Log missing sounds (no clips yet)")]
        private void LogMissing() {
            int missing = 0;
            foreach (SoundEntry e in entries) {
                if (e.HasClips) continue;
                Debug.Log("No clips yet: " + e.id, this);
                missing++;
            }
            Debug.Log($"AudioLibrary: {missing} of {entries.Count} sounds have no clips yet.", this);
        }

        public static SoundEntry CreateDefault(SoundId id) {
            var e = new SoundEntry { id = id, volume = 0.8f };
            switch (id) {
                case SoundId.FootstepWalk: e.volume = 0.5f; e.pitchMin = 0.94f; e.pitchMax = 1.06f; break;
                case SoundId.FootstepRun: e.volume = 0.75f; e.pitchMin = 0.95f; e.pitchMax = 1.08f; break;
                case SoundId.Jump: e.volume = 0.5f; e.pitchMin = 0.95f; e.pitchMax = 1.05f; break;
                case SoundId.Land: e.volume = 0.7f; e.pitchMin = 0.92f; e.pitchMax = 1.05f; break;
                case SoundId.FlashlightOn:
                case SoundId.FlashlightOff: e.volume = 0.6f; e.pitchMin = 0.98f; e.pitchMax = 1.02f; break;

                case SoundId.DoorOpen:
                case SoundId.DoorClose:
                case SoundId.DoorUnlock:
                case SoundId.BarricadeBreak: e.spatial = true; e.minDistance = 2f; e.maxDistance = 22f; break;
                case SoundId.DoorLocked: e.spatial = true; e.minDistance = 2f; e.maxDistance = 18f; e.volume = 0.7f; e.cooldown = 0.3f; break;

                case SoundId.KeypadPress: e.volume = 0.6f; e.pitchMin = 0.97f; e.pitchMax = 1.03f; break;
                case SoundId.PlayerPanting: e.volume = 0.7f; break;
                case SoundId.UiClick: e.volume = 0.5f; e.cooldown = 0.05f; break;
                case SoundId.SuspicionUp: e.volume = 0.6f; e.cooldown = 1f; break;
                case SoundId.ZoneWarning: e.volume = 0.6f; break;
                case SoundId.CaughtSting: e.volume = 0.7f; break;

                case SoundId.SupervisorFootstepWalk:
                    e.spatial = true; e.minDistance = 2f; e.maxDistance = 22f; e.volume = 0.7f; e.pitchMin = 0.93f; e.pitchMax = 1.05f; break;
                case SoundId.SupervisorFootstepRun:
                    e.spatial = true; e.minDistance = 3f; e.maxDistance = 32f; e.volume = 0.9f; e.pitchMin = 0.95f; e.pitchMax = 1.08f; break;
                case SoundId.SupervisorNotice:
                case SoundId.SupervisorSpotted:
                case SoundId.SupervisorSearching:
                case SoundId.SupervisorGaveUp:
                case SoundId.SupervisorCaught:
                    e.category = SoundCategory.Voice; e.spatial = true; e.minDistance = 3f; e.maxDistance = 28f; e.volume = 0.9f; e.cooldown = 1.5f; break;

                case SoundId.AmbienceLoop: e.category = SoundCategory.Ambience; e.volume = 0.35f; break;
                case SoundId.AmbienceRandom:
                    e.category = SoundCategory.Ambience; e.spatial = true; e.minDistance = 5f; e.maxDistance = 45f; e.volume = 0.6f; break;
                case SoundId.MusicCalm: e.category = SoundCategory.Music; e.volume = 0.35f; break;
                case SoundId.MusicTense: e.category = SoundCategory.Music; e.volume = 0.4f; break;
                case SoundId.MusicChase: e.category = SoundCategory.Music; e.volume = 0.5f; break;
            }
            return e;
        }
    }
}