using UnityEngine;

namespace SchoolEscape.Player
{
    /// <summary>
    /// Procedural motion for the first-person arm: look sway, walk bob, sprint pose and a
    /// "raise" dip when the held item changes. Put on the "ViewModel" object under the camera.
    /// It moves its own transform around the pose it has at start.
    /// </summary>
    public sealed class ViewModelMotion : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerSettings settings;
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerControlLock controlLock;

        [Header("Look sway")]
        [SerializeField, Min(0f)] private float swayPerPixel = 0.0006f;
        [SerializeField, Min(0f)] private float maxSway = 0.035f;
        [SerializeField, Min(0f)] private float swayRollDegrees = 2f;
        [SerializeField, Min(0.1f)] private float swaySmoothing = 9f;

        [Header("Walk bob")]
        [SerializeField, Min(0f)] private float bobAmount = 0.012f;

        [Header("Sprint pose")]
        [SerializeField] private Vector3 sprintOffset = new Vector3(0.02f, -0.05f, -0.02f);
        [SerializeField] private Vector3 sprintEuler = new Vector3(12f, -8f, 0f);
        [SerializeField, Min(0.1f)] private float poseSmoothing = 8f;

        [Header("Switch dip")]
        [SerializeField, Min(0f)] private float dipDepth = 0.2f;
        [SerializeField, Min(0.05f)] private float dipDuration = 0.28f;

        private Vector3 _basePosition;
        private Quaternion _baseRotation;
        private Vector3 _sway;
        private float _roll;
        private float _phase;
        private float _bobBlend;
        private float _sprintBlend;
        private float _dipTime = 99f;

        public void PlayDip() => _dipTime = 0f;

        private void Awake()
        {
            if (motor == null || settings == null || input == null)
            {
                Debug.LogError("ViewModelMotion: Motor, Settings and Input must be assigned.", this);
                enabled = false;
                return;
            }
            _basePosition = transform.localPosition;
            _baseRotation = transform.localRotation;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            bool locked = controlLock != null && controlLock.IsLocked;
            Vector2 look = locked ? Vector2.zero : input.LookDelta;

            // Look sway (the arm lags behind camera movement)
            Vector3 targetSway = new Vector3(-look.x, -look.y, 0f) * swayPerPixel;
            targetSway = Vector3.ClampMagnitude(targetSway, maxSway);
            float k = 1f - Mathf.Exp(-swaySmoothing * dt);
            _sway = Vector3.Lerp(_sway, targetSway, k);
            _roll = Mathf.Lerp(_roll, Mathf.Clamp(-look.x * 0.3f, -swayRollDegrees, swayRollDegrees), k);

            // Walk bob
            float speed = motor.HorizontalSpeed;
            bool moving = motor.IsGrounded && speed > 0.1f;
            float targetBlend = moving ? Mathf.Clamp01(speed / Mathf.Max(0.01f, settings.WalkSpeed)) : 0f;
            _bobBlend = Mathf.MoveTowards(_bobBlend, targetBlend, 8f * dt);
            float freq = motor.IsSprinting ? settings.SprintBobFrequency : settings.WalkBobFrequency;
            _phase = Mathf.Repeat(_phase + freq * 2f * Mathf.PI * dt, 4f * Mathf.PI);
            Vector3 bob = new Vector3(Mathf.Sin(_phase * 0.5f) * bobAmount * 0.5f, Mathf.Sin(_phase) * bobAmount, 0f) * _bobBlend;

            // Sprint pose
            float sprintTarget = motor.IsSprinting && moving ? 1f : 0f;
            _sprintBlend = Mathf.Lerp(_sprintBlend, sprintTarget, 1f - Mathf.Exp(-poseSmoothing * dt));

            // Switch dip: starts lowered, rises into place
            _dipTime += dt;
            float t = Mathf.Clamp01(_dipTime / dipDuration);
            float ease = 1f - (1f - t) * (1f - t) * (1f - t);
            Vector3 dip = Vector3.down * dipDepth * (1f - ease);

            transform.localPosition = _basePosition + _sway + bob + sprintOffset * _sprintBlend + dip;
            transform.localRotation = _baseRotation * Quaternion.Euler(sprintEuler * _sprintBlend + new Vector3(0f, 0f, _roll));
        }
    }
}
