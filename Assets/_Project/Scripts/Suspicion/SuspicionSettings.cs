using System;
using UnityEngine;

namespace SchoolEscape.Stealth
{
    [Serializable]
    public struct DifficultyProfile
    {
        [Tooltip("Multiplies all suspicion gains. Lower = easier.")]
        public float gainMultiplier;
        [Tooltip("Multiplies the decay speed. Higher = easier.")]
        public float decayMultiplier;
        [Tooltip("Multiplies the waiting time before decay starts. Lower = easier.")]
        public float decayDelayMultiplier;

        public DifficultyProfile(float gain, float decay, float delay)
        {
            gainMultiplier = gain;
            decayMultiplier = decay;
            decayDelayMultiplier = delay;
        }
    }

    /// <summary>
    /// All numbers of the suspicion system. Create via Create > School Escape > Stealth > Suspicion Settings.
    /// The scale runs from 0 to the "Caught" threshold (default 100).
    /// </summary>
    [CreateAssetMenu(fileName = "SuspicionSettings", menuName = "School Escape/Stealth/Suspicion Settings")]
    public sealed class SuspicionSettings : ScriptableObject
    {
        [Header("Level thresholds (value where a level starts)")]
        [SerializeField, Min(1f)] private float alertThreshold = 15f;
        [SerializeField, Min(1f)] private float suspiciousThreshold = 40f;
        [SerializeField, Min(1f)] private float searchingThreshold = 70f;
        [Tooltip("Top of the scale. Only the supervisor (later phase) can push the player into 'Caught'.")]
        [SerializeField, Min(1f)] private float caughtThreshold = 100f;
        [Tooltip("The value must fall this far below a threshold before the level drops (prevents flickering).")]
        [SerializeField, Min(0f)] private float levelHysteresis = 3f;

        [Header("Passive gain (per second, before zone modifier)")]
        [Tooltip("Seconds in a restricted zone before suspicion starts to build.")]
        [SerializeField, Min(0f)] private float restrictedGraceSeconds = 2f;
        [SerializeField, Min(0f)] private float restrictedGainPerSecond = 5f;
        [Tooltip("Running through a high-supervision zone.")]
        [SerializeField, Min(0f)] private float highSupervisionSprintGainPerSecond = 6f;
        [Tooltip("Just standing/walking in a high-supervision zone (0 = nothing).")]
        [SerializeField, Min(0f)] private float highSupervisionIdleGainPerSecond = 0f;

        [Header("One-off gain when entering a zone")]
        [SerializeField, Min(0f)] private float enterRestrictedImpulse = 8f;
        [SerializeField, Min(0f)] private float enterHighSupervisionImpulse = 0f;
        [Tooltip("Entering the same zone again within this time gives no new impulse.")]
        [SerializeField, Min(0f)] private float reentryImpulseCooldown = 10f;

        [Header("Decay")]
        [SerializeField, Min(0f)] private float decayPerSecond = 4f;
        [Tooltip("Seconds after the last increase before suspicion starts to fall.")]
        [SerializeField, Min(0f)] private float decayDelaySeconds = 2.5f;
        [Tooltip("Decay speed multiplier while standing in a Safe zone.")]
        [SerializeField, Min(1f)] private float safeZoneDecayMultiplier = 3f;

        [Header("Difficulty (Easy, Normal, Challenging)")]
        [SerializeField] private DifficultyProfile[] profiles =
        {
            new DifficultyProfile(0.7f, 1.5f, 0.75f),
            new DifficultyProfile(1f, 1f, 1f),
            new DifficultyProfile(1.3f, 0.7f, 1.25f)
        };

        public float AlertThreshold => alertThreshold;
        public float SuspiciousThreshold => suspiciousThreshold;
        public float SearchingThreshold => searchingThreshold;
        public float CaughtThreshold => caughtThreshold;
        public float LevelHysteresis => levelHysteresis;
        public float RestrictedGraceSeconds => restrictedGraceSeconds;
        public float RestrictedGainPerSecond => restrictedGainPerSecond;
        public float HighSupervisionSprintGainPerSecond => highSupervisionSprintGainPerSecond;
        public float HighSupervisionIdleGainPerSecond => highSupervisionIdleGainPerSecond;
        public float EnterRestrictedImpulse => enterRestrictedImpulse;
        public float EnterHighSupervisionImpulse => enterHighSupervisionImpulse;
        public float ReentryImpulseCooldown => reentryImpulseCooldown;
        public float DecayPerSecond => decayPerSecond;
        public float DecayDelaySeconds => decayDelaySeconds;
        public float SafeZoneDecayMultiplier => safeZoneDecayMultiplier;

        public DifficultyProfile GetProfile(StealthDifficulty difficulty)
        {
            int i = (int)difficulty;
            return profiles != null && i < profiles.Length ? profiles[i] : new DifficultyProfile(1f, 1f, 1f);
        }

        public float ThresholdFor(SuspicionLevel level)
        {
            switch (level)
            {
                case SuspicionLevel.Alert: return alertThreshold;
                case SuspicionLevel.Suspicious: return suspiciousThreshold;
                case SuspicionLevel.Searching: return searchingThreshold;
                case SuspicionLevel.Caught: return caughtThreshold;
                default: return 0f;
            }
        }

        private void OnValidate()
        {
            suspiciousThreshold = Mathf.Max(suspiciousThreshold, alertThreshold + 1f);
            searchingThreshold = Mathf.Max(searchingThreshold, suspiciousThreshold + 1f);
            caughtThreshold = Mathf.Max(caughtThreshold, searchingThreshold + 1f);
        }
    }
}
