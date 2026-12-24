using UnityEngine;
using SchoolEscape.Player;

namespace SchoolEscape.Audio
{
    /// <summary>
    /// The player pants when the stamina is used up, until he may sprint again (quieter as it recovers).
    /// Needs "Stamina Enabled" in the Player Settings. Place on the Player root.
    /// </summary>
    [AddComponentMenu("School Escape/Audio/Panting Player")]
    public sealed class PantingPlayer : MonoBehaviour
    {
        [SerializeField] private PlayerStamina stamina;
        [Tooltip("Volume when the stamina is almost recovered (1 = as loud as when empty).")]
        [SerializeField, Range(0f, 1f)] private float minVolume = 0.5f;
        [Tooltip("Extra pause between two breaths.")]
        [SerializeField, Min(0f)] private float extraPause = 0.15f;

        private bool _panting;
        private float _nextAt;

        private void Awake()
        {
            if (stamina == null) stamina = GetComponent<PlayerStamina>();
            if (stamina == null)
            {
                Debug.LogWarning("PantingPlayer: no PlayerStamina found.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (stamina == null) return;
            stamina.Exhausted += OnExhausted;
            stamina.Recovered += OnRecovered;
        }

        private void OnDisable()
        {
            if (stamina == null) return;
            stamina.Exhausted -= OnExhausted;
            stamina.Recovered -= OnRecovered;
        }

        private void OnExhausted()
        {
            _panting = true;
            _nextAt = Time.time;
        }

        private void OnRecovered() => _panting = false;

        private void Update()
        {
            if (!_panting || Time.time < _nextAt) return;

            float volume = Mathf.Lerp(1f, minVolume, stamina.Normalized);
            float duration = AudioManager.Play(SoundId.PlayerPanting, volume);
            _nextAt = Time.time + (duration > 0f ? duration * 0.9f + extraPause : 3f);
        }
    }
}
