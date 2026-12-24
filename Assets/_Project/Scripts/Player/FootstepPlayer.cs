using UnityEngine;
using SchoolEscape.Player;

namespace SchoolEscape.Audio
{
    /// <summary>
    /// Plays the player's footsteps on the floor, plus jump and landing sounds. Steps follow the same rhythm as the
    /// head bob, so they match the camera. Place on the Player root.
    /// </summary>
    [AddComponentMenu("School Escape/Audio/Footstep Player")]
    public sealed class FootstepPlayer : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerSettings settings;
        [Tooltip("Below this speed (m/s) there are no footsteps.")]
        [SerializeField, Min(0f)] private float minSpeed = 0.4f;
        [Tooltip("Landings softer than this impact speed make no sound.")]
        [SerializeField, Min(0f)] private float minLandImpact = 3f;
        [SerializeField, Min(1f)] private float maxLandImpact = 14f;

        private float _phase = 0.5f;

        private void Awake()
        {
            if (motor == null) motor = GetComponent<PlayerMotor>();
            if (motor == null || settings == null)
            {
                Debug.LogError("FootstepPlayer: Motor and Settings must be assigned.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (motor == null) return;
            motor.Jumped += OnJumped;
            motor.Landed += OnLanded;
        }

        private void OnDisable()
        {
            if (motor == null) return;
            motor.Jumped -= OnJumped;
            motor.Landed -= OnLanded;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float speed = motor.HorizontalSpeed;
            if (!motor.IsGrounded || speed < minSpeed)
            {
                _phase = 0.5f; // the first step comes quickly after you start walking
                return;
            }

            bool sprint = motor.IsSprinting;
            float stepsPerSecond = sprint ? settings.SprintBobFrequency : settings.WalkBobFrequency;
            float targetSpeed = sprint ? settings.SprintSpeed : settings.WalkSpeed;
            stepsPerSecond *= Mathf.Clamp(speed / Mathf.Max(0.1f, targetSpeed), 0.5f, 1.2f);

            _phase += stepsPerSecond * dt;
            if (_phase >= 1f)
            {
                _phase -= 1f;
                float volume = Mathf.Lerp(0.6f, 1f, Mathf.InverseLerp(minSpeed, targetSpeed, speed));
                AudioManager.Play(sprint ? SoundId.FootstepRun : SoundId.FootstepWalk, volume);
            }
        }

        private void OnJumped() => AudioManager.Play(SoundId.Jump);

        private void OnLanded(float impact)
        {
            if (impact < minLandImpact) return;
            AudioManager.Play(SoundId.Land, Mathf.Lerp(0.5f, 1.2f, Mathf.InverseLerp(minLandImpact, maxLandImpact, impact)));
        }
    }
}
