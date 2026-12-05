using UnityEngine;
using SchoolEscape.Stealth;

namespace SchoolEscape.NPC
{
    /// <summary>
    /// What the supervisor can see: distance, viewing cone and line of sight, with an awareness value
    /// that fills while the player is visible and drains when not. Ticked by the SupervisorBrain.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("School Escape/NPC/Supervisor Vision")]
    public sealed class SupervisorVision : MonoBehaviour
    {
        [SerializeField] private SupervisorBrain brain;
        [Tooltip("The eyes: an empty child object at head height whose blue arrow (Z) points forward.")]
        [SerializeField] private Transform eye;
        [Tooltip("Layers that block sight (walls, doors, furniture). Do NOT include the Player layer.")]
        [SerializeField] private LayerMask obstacleMask = ~0;

        public float Awareness { get; private set; }
        public bool CanSeePlayer { get; private set; }
        public bool HasLastKnownPosition { get; private set; }
        public Vector3 LastKnownPosition { get; private set; }
        public float TimeSinceSeen { get; private set; } = 999f;

        private void Awake()
        {
            if (brain == null) brain = GetComponent<SupervisorBrain>();
            if (eye == null) eye = transform;
        }

        public void ResetAwareness()
        {
            Awareness = 0f;
            CanSeePlayer = false;
            HasLastKnownPosition = false;
            TimeSinceSeen = 999f;
        }

        public void Tick(float dt)
        {
            SupervisorSettings s = brain.Settings;
            PlayerStealthTarget player = brain.Player;
            float distance = 0f;
            bool visible = player != null && Evaluate(player, s, out distance);
            CanSeePlayer = visible;

            if (visible)
            {
                LastKnownPosition = player.Position;
                HasLastKnownPosition = true;
                TimeSinceSeen = 0f;

                float range = s.VisionRange * brain.VisionMultiplier;
                float proximity = Mathf.Lerp(2f, 0.5f, Mathf.Clamp01(distance / Mathf.Max(0.01f, range)));
                float rate = proximity / s.SpotSeconds * brain.AwarenessMultiplier;
                if (distance <= s.CloseSenseRange) rate *= s.CloseSenseMultiplier;
                Awareness = Mathf.Min(1f, Awareness + rate * dt);
            }
            else
            {
                TimeSinceSeen += dt;
                Awareness = Mathf.Max(0f, Awareness - dt / s.AwarenessLoseSeconds);
            }
        }

        private bool Evaluate(PlayerStealthTarget player, SupervisorSettings s, out float distance)
        {
            distance = 0f;
            if (player.IsHidden) return false;

            Vector3 eyePos = eye.position;
            Vector3 head = player.DetectionPoint.position;
            distance = (head - eyePos).magnitude;
            if (distance > s.VisionRange * brain.VisionMultiplier) return false;

            bool inCone = Vector3.Angle(eye.forward, head - eyePos) <= s.FieldOfView * 0.5f;
            if (!inCone && distance > s.CloseSenseRange) return false;

            if (HasLineOfSight(eyePos, head)) return true;
            return HasLineOfSight(eyePos, player.Position + Vector3.up * 0.9f); // partly behind cover
        }

        private bool HasLineOfSight(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float dist = delta.magnitude;
            if (dist < 0.01f) return true;
            if (Physics.Raycast(from, delta / dist, out RaycastHit hit, dist, obstacleMask, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponentInParent<PlayerStealthTarget>() != null;
            return true;
        }

        private void OnDrawGizmosSelected()
        {
            if (brain == null) brain = GetComponent<SupervisorBrain>();
            if (brain == null || brain.Settings == null) return;
            Transform e = eye != null ? eye : transform;
            float range = brain.Settings.VisionRange;
            float half = brain.Settings.FieldOfView * 0.5f;

            Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.9f);
            Gizmos.DrawRay(e.position, Quaternion.AngleAxis(-half, Vector3.up) * e.forward * range);
            Gizmos.DrawRay(e.position, Quaternion.AngleAxis(half, Vector3.up) * e.forward * range);
            Gizmos.color = new Color(1f, 0.5f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(e.position, brain.Settings.CloseSenseRange);
        }
    }
}
