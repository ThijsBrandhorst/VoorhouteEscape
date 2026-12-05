using UnityEngine;
using SchoolEscape.World;

namespace SchoolEscape.NPC
{
    /// <summary>
    /// Lets the supervisor open doors that are already unlocked when it walks into them.
    /// Locked doors stay closed. Put on the supervisor root.
    /// </summary>
    [AddComponentMenu("School Escape/NPC/Supervisor Door Handler")]
    public sealed class SupervisorDoorHandler : MonoBehaviour
    {
        [SerializeField, Min(0.2f)] private float reach = 1.4f;
        [SerializeField, Min(0.05f)] private float checkInterval = 0.2f;
        [SerializeField] private LayerMask doorLayers = ~0;

        private readonly Collider[] _buffer = new Collider[16];
        private float _next;

        private void Update()
        {
            if (Time.time < _next) return;
            _next = Time.time + checkInterval;

            Vector3 center = transform.position + Vector3.up * 1f + transform.forward * reach * 0.6f;
            int count = Physics.OverlapSphereNonAlloc(center, reach, _buffer, doorLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                DoorController door = _buffer[i].GetComponentInParent<DoorController>();
                if (door != null && door.IsUnlocked && !door.IsOpen) door.Open();
            }
        }
    }
}
