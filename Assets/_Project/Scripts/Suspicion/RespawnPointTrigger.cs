using UnityEngine;

namespace SchoolEscape.Stealth
{
    /// <summary>
    /// Optional checkpoint: when the player walks into this trigger box, this becomes the respawn point
    /// for the caught sequence. Needs a Collider with "Is Trigger".
    /// </summary>
    [AddComponentMenu("School Escape/Stealth/Respawn Point Trigger")]
    public sealed class RespawnPointTrigger : MonoBehaviour
    {
        [SerializeField] private CaughtPlayerHandler handler;
        [Tooltip("Where the player appears. Empty = this object (position and facing direction).")]
        [SerializeField] private Transform respawnTransform;

        private void Awake()
        {
            if (handler == null) handler = FindFirstObjectByType<CaughtPlayerHandler>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (handler == null || other.GetComponentInParent<PlayerStealthTarget>() == null) return;
            handler.SetRespawnPoint(respawnTransform != null ? respawnTransform : transform);
        }
    }
}
