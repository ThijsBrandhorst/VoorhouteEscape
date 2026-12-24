using UnityEngine;
using SchoolEscape.NPC;

namespace SchoolEscape.Audio
{
    /// <summary>
    /// The supervisor's 3D sounds: footsteps (walking and running, you can hear him coming through the corridors)
    /// and short reactions when his behaviour changes. Place on the supervisor root.
    /// </summary>
    [AddComponentMenu("School Escape/Audio/Supervisor Audio")]
    public sealed class SupervisorAudio : MonoBehaviour
    {
        [SerializeField] private SupervisorBrain brain;
        [Tooltip("Metres walked between two footsteps while walking.")]
        [SerializeField, Min(0.2f)] private float walkStepDistance = 0.95f;
        [Tooltip("Metres between two footsteps while running.")]
        [SerializeField, Min(0.2f)] private float runStepDistance = 1.5f;
        [Tooltip("From this speed (m/s) the run footsteps are used.")]
        [SerializeField, Min(0.5f)] private float runSpeedThreshold = 3f;
        [SerializeField, Min(0f)] private float soundHeight = 0.3f;

        private float _distance;

        private void Awake()
        {
            if (brain == null) brain = GetComponent<SupervisorBrain>();
            if (brain == null)
            {
                Debug.LogError("SupervisorAudio: no SupervisorBrain found.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (brain != null) brain.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            if (brain != null) brain.StateChanged -= OnStateChanged;
        }

        private void Update()
        {
            if (brain.Agent == null) return;
            Vector3 v = brain.Agent.velocity;
            v.y = 0f;
            float speed = v.magnitude;
            if (speed < 0.3f) return;

            bool running = speed >= runSpeedThreshold;
            _distance += speed * Time.deltaTime;
            float step = running ? runStepDistance : walkStepDistance;
            if (_distance < step) return;

            _distance -= step;
            AudioManager.PlayAt(running ? SoundId.SupervisorFootstepRun : SoundId.SupervisorFootstepWalk,
                transform.position + Vector3.up * soundHeight);
        }

        private void OnStateChanged(SupervisorStateKind from, SupervisorStateKind to)
        {
            Vector3 head = transform.position + Vector3.up * 1.6f;
            switch (to)
            {
                case SupervisorStateKind.Suspicious: AudioManager.PlayAt(SoundId.SupervisorNotice, head); break;
                case SupervisorStateKind.Chase: AudioManager.PlayAt(SoundId.SupervisorSpotted, head); break;
                case SupervisorStateKind.Search:
                    if (from != SupervisorStateKind.Chase) AudioManager.PlayAt(SoundId.SupervisorSearching, head);
                    break;
                case SupervisorStateKind.Patrol:
                    if (from == SupervisorStateKind.Search || from == SupervisorStateKind.Investigate)
                        AudioManager.PlayAt(SoundId.SupervisorGaveUp, head);
                    break;
                case SupervisorStateKind.Catch: AudioManager.PlayAt(SoundId.SupervisorCaught, head); break;
            }
        }
    }
}
