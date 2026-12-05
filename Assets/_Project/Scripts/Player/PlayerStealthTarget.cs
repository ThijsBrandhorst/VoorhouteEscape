using UnityEngine;
using SchoolEscape.Player;

namespace SchoolEscape.Stealth {
    /// <summary>
    /// Marks the player as something the stealth systems care about and exposes
    /// stealth-relevant facts (position, running, hidden). Place on the Player root.
    /// Zones find the player through this component; the supervisor will use it for vision and hiding.
    /// </summary>
    [AddComponentMenu("School Escape/Stealth/Player Stealth Target")]
    public sealed class PlayerStealthTarget : MonoBehaviour {
        [SerializeField] private PlayerMotor motor;
        [Tooltip("Where the supervisor 'looks' at. Usually CameraPivot (eye height). Empty = the player root.")]
        [SerializeField] private Transform detectionPoint;

        public Vector3 Position => transform.position;
        public Transform DetectionPoint => detectionPoint != null ? detectionPoint : transform;
        public bool IsSprinting => motor != null && motor.IsSprinting && motor.HorizontalSpeed > 0.5f;
        public bool IsMoving => motor != null && motor.HorizontalSpeed > 0.1f;

        /// <summary>True while inside a valid hiding spot (set by the hiding system in a later phase).</summary>
        public bool IsHidden { get; private set; }
        public void SetHidden(bool hidden) => IsHidden = hidden;

        private void Awake() {
            if (motor == null) motor = GetComponent<PlayerMotor>();
        }
    }
}