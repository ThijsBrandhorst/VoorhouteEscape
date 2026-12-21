using System;
using UnityEngine;
using SchoolEscape.Stealth;

namespace SchoolEscape.NPC {
    [Serializable]
    public struct LevelReaction {
        [Tooltip("Multiplies the supervisor's speed at this suspicion level.")]
        public float speedMultiplier;
        [Tooltip("Multiplies the vision range at this suspicion level.")]
        public float visionRangeMultiplier;
        [Tooltip("Multiplies how fast the supervisor notices you at this suspicion level.")]
        public float awarenessMultiplier;

        public LevelReaction(float speed, float vision, float awareness) {
            speedMultiplier = speed;
            visionRangeMultiplier = vision;
            awarenessMultiplier = awareness;
        }
    }

    [Serializable]
    public struct SupervisorDifficulty {
        public float speedMultiplier;
        public float visionMultiplier;
        public float awarenessMultiplier;
        [Tooltip("Multiplies how long the supervisor keeps chasing without seeing you. Lower = easier.")]
        public float loseSightMultiplier;

        public SupervisorDifficulty(float speed, float vision, float awareness, float loseSight) {
            speedMultiplier = speed;
            visionMultiplier = vision;
            awarenessMultiplier = awareness;
            loseSightMultiplier = loseSight;
        }
    }

    /// <summary>
    /// Every number of a supervisor in one place. Create via Create > School Escape > NPC > Supervisor Settings.
    /// Several supervisors can share one asset or have their own.
    /// </summary>
    [CreateAssetMenu(fileName = "SupervisorSettings", menuName = "School Escape/NPC/Supervisor Settings")]
    public sealed class SupervisorSettings : ScriptableObject {
        [Header("Speeds (metres per second). Player walks 4, sprints 6.5")]
        [SerializeField, Min(0.1f)] private float patrolSpeed = 1.6f;
        [SerializeField, Min(0.1f)] private float investigateSpeed = 2.2f;
        [SerializeField, Min(0.1f)] private float searchSpeed = 2.4f;
        [SerializeField, Min(0.1f)] private float chaseSpeed = 4f;
        [SerializeField, Min(0.1f)] private float acceleration = 10f;
        [SerializeField, Min(10f)] private float turnSpeed = 240f;

        [Header("Vision")]
        [SerializeField, Min(1f)] private float visionRange = 14f;
        [Tooltip("Total viewing angle in degrees.")]
        [SerializeField, Range(10f, 360f)] private float fieldOfView = 100f;
        [Tooltip("Within this distance the supervisor also notices you outside the viewing cone (peripheral / hearing).")]
        [SerializeField, Min(0f)] private float closeSenseRange = 2.2f;
        [SerializeField, Min(1f)] private float closeSenseMultiplier = 3f;
        [Tooltip("Seconds to notice you at a normal distance. Lower = notices faster.")]
        [SerializeField, Min(0.1f)] private float spotSeconds = 1.4f;
        [Tooltip("Seconds for awareness to drain from full to empty when you are out of sight.")]
        [SerializeField, Min(0.1f)] private float awarenessLoseSeconds = 4f;
        [Tooltip("Awareness (0..1) at which the supervisor stops and looks toward you.")]
        [SerializeField, Range(0.05f, 0.95f)] private float noticeAwareness = 0.3f;
        [Tooltip("Suspicion points per second added while the supervisor can see you.")]
        [SerializeField, Min(0f)] private float seenSuspicionPerSecond = 20f;

        [Header("Timings (seconds)")]
        [SerializeField, Min(0f)] private float alertLookSeconds = 2.5f;
        [SerializeField, Min(0f)] private float investigateLookSeconds = 4f;
        [SerializeField, Min(0f)] private float lookAroundDegrees = 70f;
        [SerializeField, Min(1f)] private float searchSeconds = 18f;
        [SerializeField, Min(1f)] private float searchRadius = 9f;
        [SerializeField, Min(0f)] private float searchPointPause = 2f;
        [Tooltip("How long the supervisor keeps running to your last position after losing sight of you.")]
        [SerializeField, Min(0f)] private float loseSightSeconds = 3.5f;
        [SerializeField, Min(0.05f)] private float chaseRepathInterval = 0.2f;

        [Header("Catching")]
        [Tooltip("Distance at which the supervisor stops you.")]
        [SerializeField, Min(0.5f)] private float catchDistance = 1.8f;

        [Header("Reactions")]
        [Tooltip("When the supervisor spots you he stops, turns to you and reacts (shout/point animation) for this long before running. 0 = runs immediately.")]
        [SerializeField, Min(0f)] private float spottedPauseSeconds = 0.9f;
        [Tooltip("Degrees per second he turns on the spot while pausing during a search. 0 = no turning (use a look-around animation instead).")]
        [SerializeField, Min(0f)] private float searchTurnSpeed = 70f;

        [Header("Reaction per suspicion level (order: Calm, Alert, Suspicious, Searching, Caught)")]
        [SerializeField]
        private LevelReaction[] reactions =
        {
            new LevelReaction(1f, 1f, 1f),
            new LevelReaction(1f, 1.05f, 1.2f),
            new LevelReaction(1.05f, 1.15f, 1.5f),
            new LevelReaction(1.1f, 1.3f, 2f),
            new LevelReaction(1f, 1f, 1f)
        };

        [Header("Difficulty (order: Easy, Normal, Challenging)")]
        [SerializeField]
        private SupervisorDifficulty[] difficulties =
        {
            new SupervisorDifficulty(0.85f, 0.8f, 0.75f, 0.75f),
            new SupervisorDifficulty(1f, 1f, 1f, 1f),
            new SupervisorDifficulty(1.15f, 1.2f, 1.3f, 1.3f)
        };

        public float PatrolSpeed => patrolSpeed;
        public float InvestigateSpeed => investigateSpeed;
        public float SearchSpeed => searchSpeed;
        public float ChaseSpeed => chaseSpeed;
        public float Acceleration => acceleration;
        public float TurnSpeed => turnSpeed;
        public float VisionRange => visionRange;
        public float FieldOfView => fieldOfView;
        public float CloseSenseRange => closeSenseRange;
        public float CloseSenseMultiplier => closeSenseMultiplier;
        public float SpotSeconds => spotSeconds;
        public float AwarenessLoseSeconds => awarenessLoseSeconds;
        public float NoticeAwareness => noticeAwareness;
        public float SeenSuspicionPerSecond => seenSuspicionPerSecond;
        public float AlertLookSeconds => alertLookSeconds;
        public float InvestigateLookSeconds => investigateLookSeconds;
        public float LookAroundDegrees => lookAroundDegrees;
        public float SearchSeconds => searchSeconds;
        public float SearchRadius => searchRadius;
        public float SearchPointPause => searchPointPause;
        public float LoseSightSeconds => loseSightSeconds;
        public float ChaseRepathInterval => chaseRepathInterval;
        public float CatchDistance => catchDistance;
        public float SpottedPauseSeconds => spottedPauseSeconds;
        public float SearchTurnSpeed => searchTurnSpeed;

        public LevelReaction GetReaction(SuspicionLevel level) {
            int i = (int)level;
            return reactions != null && i < reactions.Length ? reactions[i] : new LevelReaction(1f, 1f, 1f);
        }

        public SupervisorDifficulty GetDifficulty(StealthDifficulty difficulty) {
            int i = (int)difficulty;
            return difficulties != null && i < difficulties.Length ? difficulties[i] : new SupervisorDifficulty(1f, 1f, 1f, 1f);
        }
    }
}