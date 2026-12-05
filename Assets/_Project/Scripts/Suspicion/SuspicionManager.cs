using System;
using System.Collections.Generic;
using UnityEngine;

namespace SchoolEscape.Stealth {
    /// <summary>
    /// Tracks how suspicious the school supervisor is of the player (0 .. Caught threshold).
    /// Phase 1 sources: restricted zones and running in high-supervision zones.
    /// Later phases (vision, noise, hiding) only call the public API; nothing here references the NPC.
    /// Place on the "StealthSystems" object.
    /// </summary>
    [AddComponentMenu("School Escape/Stealth/Suspicion Manager")]
    public sealed class SuspicionManager : MonoBehaviour {
        [SerializeField] private SuspicionSettings settings;
        [SerializeField] private ZoneManager zoneManager;
        [SerializeField] private PlayerStealthTarget player;
        [SerializeField] private StealthDifficulty difficulty = StealthDifficulty.Normal;

        private readonly HashSet<object> _decayBlockers = new HashSet<object>();
        private readonly Dictionary<SchoolZone, float> _lastImpulse = new Dictionary<SchoolZone, float>();
        private float _value;
        private float _lastGainTime = -999f;
        private float _zoneTime;
        private bool _caught;

        public SuspicionSettings Settings => settings;
        public StealthDifficulty Difficulty => difficulty;
        public float Value => _value;
        /// <summary>0..1 where 1 = the Caught threshold.</summary>
        public float Normalized => settings != null ? Mathf.Clamp01(_value / settings.CaughtThreshold) : 0f;
        public SuspicionLevel Level { get; private set; }
        public Vector3 LastSuspiciousPosition { get; private set; }
        /// <summary>The supervisor that caught the player (set by TriggerCaught).</summary>
        public Transform Catcher { get; private set; }

        /// <summary>Raised whenever the value changes noticeably.</summary>
        public event Action<float> ValueChanged;
        public event Action<SuspicionLevel, SuspicionLevel> LevelChanged;
        /// <summary>Raised for discrete suspicious events (not for the continuous per-second gain). The supervisor subscribes here.</summary>
        public event Action<SuspicionReport> Reported;
        public event Action PlayerCaught;
        /// <summary>Raised after the caught sequence moved the player. Supervisors reset themselves on this.</summary>
        public event Action PlayerRespawned;

        private void Awake() {
            if (zoneManager == null) zoneManager = FindFirstObjectByType<ZoneManager>();
            if (player == null) player = FindFirstObjectByType<PlayerStealthTarget>();
            if (settings == null) {
                Debug.LogError("SuspicionManager: no SuspicionSettings assigned.", this);
                enabled = false;
                return;
            }
            if (zoneManager == null) Debug.LogWarning("SuspicionManager: no ZoneManager found; zones will have no effect.", this);
            if (player == null) Debug.LogWarning("SuspicionManager: no PlayerStealthTarget found.", this);
        }

        private void OnEnable() {
            if (zoneManager == null) return;
            zoneManager.ZoneEntered += OnZoneEntered;
            zoneManager.CurrentZoneChanged += OnCurrentZoneChanged;
        }

        private void OnDisable() {
            if (zoneManager == null) return;
            zoneManager.ZoneEntered -= OnZoneEntered;
            zoneManager.CurrentZoneChanged -= OnCurrentZoneChanged;
        }

        private void Update() {
            float dt = Time.deltaTime;
            if (dt <= 0f || _caught) return;

            SchoolZone zone = zoneManager != null ? zoneManager.CurrentZone : null;
            TickZone(zone, dt);
            TickDecay(zone, dt);
        }

        // ------------------------------------------------------------ Public API

        /// <summary>Adds suspicion from a discrete event and notifies listeners (e.g. the supervisor).</summary>
        public void AddSuspicion(float amount, SuspicionSource source, Vector3 position) {
            if (!enabled || amount <= 0f || _caught) return;
            amount *= settings.GetProfile(difficulty).gainMultiplier;
            LastSuspiciousPosition = position;
            ApplyGain(amount);
            Reported?.Invoke(new SuspicionReport(amount, source, position));
        }

        /// <summary>Gradual gain (for example while being seen). Does not raise Reported, so listeners are not spammed.</summary>
        public void AddContinuousSuspicion(float amount, Vector3 position) {
            if (!enabled || amount <= 0f || _caught) return;
            LastSuspiciousPosition = position;
            ApplyGain(amount * settings.GetProfile(difficulty).gainMultiplier);
        }

        public void NotifyPlayerRespawned() => PlayerRespawned?.Invoke();

        public void ReduceSuspicion(float amount) {
            if (_caught || amount <= 0f) return;
            SetValue(_value - amount);
        }

        /// <summary>Raises suspicion to at least the start of a level (e.g. when the supervisor hears something).</summary>
        public void RaiseToAtLeast(SuspicionLevel level) {
            if (_caught || level == SuspicionLevel.Caught) return;
            float target = settings.ThresholdFor(level) + 0.01f;
            if (_value < target) {
                _lastGainTime = Time.time;
                SetValue(target);
            }
        }

        /// <summary>Called by the supervisor / caught handler (later phases). Only this puts the player into 'Caught'.</summary>
        public void TriggerCaught(Transform catcher = null) {
            if (_caught) return;
            _caught = true;
            Catcher = catcher;
            _value = settings.CaughtThreshold;
            ChangeLevel(SuspicionLevel.Caught);
            ValueChanged?.Invoke(_value);
            PlayerCaught?.Invoke();
        }

        public void ResetSuspicion() {
            _caught = false;
            _value = 0f;
            _zoneTime = 0f;
            _lastGainTime = -999f;
            ChangeLevel(SuspicionLevel.Calm);
            ValueChanged?.Invoke(_value);
        }

        /// <summary>While anything blocks decay (supervisor sees the player, is searching...), suspicion will not fall.</summary>
        public void SetDecayBlocked(object owner, bool blocked) {
            if (owner == null) return;
            if (blocked) _decayBlockers.Add(owner);
            else _decayBlockers.Remove(owner);
        }

        public void SetDifficulty(StealthDifficulty value) => difficulty = value;

        // ------------------------------------------------------------ Internals

        private void OnZoneEntered(SchoolZone zone) {
            float impulse = 0f;
            SuspicionSource source = SuspicionSource.EnteredRestrictedArea;
            if (zone.Type == ZoneType.Restricted) impulse = settings.EnterRestrictedImpulse;
            else if (zone.Type == ZoneType.HighSupervision) { impulse = settings.EnterHighSupervisionImpulse; source = SuspicionSource.RunningInMonitoredArea; }
            if (impulse <= 0f) return;

            if (_lastImpulse.TryGetValue(zone, out float last) && Time.time - last < settings.ReentryImpulseCooldown) return;
            _lastImpulse[zone] = Time.time;

            AddSuspicion(impulse * zone.SuspicionModifier, source, player != null ? player.Position : transform.position);
        }

        private void OnCurrentZoneChanged(SchoolZone previous, SchoolZone current) => _zoneTime = 0f;

        private void TickZone(SchoolZone zone, float dt) {
            if (zone == null || player == null) return;
            _zoneTime += dt;

            float rate = 0f;
            SuspicionSource source = SuspicionSource.InRestrictedArea;
            switch (zone.Type) {
                case ZoneType.Restricted:
                    if (_zoneTime >= settings.RestrictedGraceSeconds) rate = settings.RestrictedGainPerSecond;
                    break;
                case ZoneType.HighSupervision:
                    rate = player.IsSprinting ? settings.HighSupervisionSprintGainPerSecond : settings.HighSupervisionIdleGainPerSecond;
                    source = SuspicionSource.RunningInMonitoredArea;
                    break;
            }
            if (rate <= 0f || zone.SuspicionModifier <= 0f) return;

            float amount = rate * zone.SuspicionModifier * settings.GetProfile(difficulty).gainMultiplier * dt;
            LastSuspiciousPosition = player.Position;
            ApplyGain(amount);
        }

        private void TickDecay(SchoolZone zone, float dt) {
            if (_value <= 0f || _decayBlockers.Count > 0) return;
            // No falling while the player is still in a restricted room.
            if (zone != null && zone.Type == ZoneType.Restricted) return;

            DifficultyProfile profile = settings.GetProfile(difficulty);
            if (Time.time - _lastGainTime < settings.DecayDelaySeconds * profile.decayDelayMultiplier) return;

            float multiplier = zone != null && zone.Type == ZoneType.Safe ? settings.SafeZoneDecayMultiplier : 1f;
            SetValue(_value - settings.DecayPerSecond * profile.decayMultiplier * multiplier * dt);
        }

        private void ApplyGain(float amount) {
            _lastGainTime = Time.time;
            SetValue(_value + amount);
        }

        // Automatic suspicion tops out just below 'Caught'; only TriggerCaught() goes beyond.
        private void SetValue(float newValue) {
            float max = settings.CaughtThreshold - 0.01f;
            newValue = Mathf.Clamp(newValue, 0f, max);
            if (Mathf.Abs(newValue - _value) < 0.0001f) return;

            _value = newValue;
            UpdateLevel();
            ValueChanged?.Invoke(_value);
        }

        private void UpdateLevel() {
            SuspicionLevel raw = SuspicionLevel.Calm;
            if (_value >= settings.SearchingThreshold) raw = SuspicionLevel.Searching;
            else if (_value >= settings.SuspiciousThreshold) raw = SuspicionLevel.Suspicious;
            else if (_value >= settings.AlertThreshold) raw = SuspicionLevel.Alert;

            if (raw > Level) ChangeLevel(raw);
            else if (raw < Level && _value < settings.ThresholdFor(Level) - settings.LevelHysteresis) ChangeLevel(raw);
        }

        private void ChangeLevel(SuspicionLevel newLevel) {
            if (newLevel == Level) return;
            SuspicionLevel old = Level;
            Level = newLevel;
            LevelChanged?.Invoke(old, newLevel);
        }

        // ------------------------------------------------------------ Testing helpers

        [ContextMenu("Debug: Add 20 suspicion")]
        private void DebugAdd() => AddSuspicion(20f, SuspicionSource.Other, player != null ? player.Position : transform.position);

        [ContextMenu("Debug: Reset suspicion")]
        private void DebugReset() => ResetSuspicion();
    }
}