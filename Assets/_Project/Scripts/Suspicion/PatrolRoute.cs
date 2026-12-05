using System.Collections.Generic;
using UnityEngine;

namespace SchoolEscape.NPC
{
    /// <summary>
    /// A list of waypoints for a supervisor. Put the waypoint objects as children of this object
    /// (or drag them into the list). Waypoints must be on the baked NavMesh (within ~3 m).
    /// Swap routes during gameplay with SupervisorBrain.SetPatrolRoute (from a UnityEvent, for example).
    /// </summary>
    [AddComponentMenu("School Escape/NPC/Patrol Route")]
    public sealed class PatrolRoute : MonoBehaviour
    {
        [Tooltip("Leave empty to use all child objects in order.")]
        [SerializeField] private List<Transform> waypoints = new List<Transform>();
        [SerializeField, Min(0f)] private float waitSeconds = 3f;
        [Tooltip("Random extra waiting time (0 .. this value) at each point.")]
        [SerializeField, Min(0f)] private float randomExtraWait = 1.5f;
        [SerializeField] private bool randomOrder;
        [Tooltip("Walk 1,2,3,4,3,2,1... instead of 1,2,3,4,1,2...")]
        [SerializeField] private bool pingPong;

        public int Count { get { EnsurePoints(); return waypoints.Count; } }
        public Transform GetPoint(int index) { EnsurePoints(); return waypoints[Mathf.Clamp(index, 0, waypoints.Count - 1)]; }
        public float WaitAt(int index) => waitSeconds + Random.Range(0f, randomExtraWait);

        private void EnsurePoints()
        {
            if (waypoints.Count > 0) return;
            foreach (Transform child in transform) waypoints.Add(child);
        }

        public int NextIndex(int current, ref int direction)
        {
            int n = Count;
            if (n <= 1) return 0;
            if (randomOrder)
            {
                int pick;
                do { pick = Random.Range(0, n); } while (pick == current);
                return pick;
            }
            if (pingPong)
            {
                int next = current + direction;
                if (next >= n || next < 0) { direction = -direction; next = current + direction; }
                return next;
            }
            return (current + 1) % n;
        }

        public int NearestIndex(Vector3 position)
        {
            int best = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < Count; i++)
            {
                float d = (GetPoint(i).position - position).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = i; }
            }
            return best;
        }

        private void OnDrawGizmos()
        {
            EnsurePointsForGizmo(out List<Transform> points);
            Gizmos.color = new Color(1f, 0.85f, 0.2f);
            for (int i = 0; i < points.Count; i++)
            {
                if (points[i] == null) continue;
                Gizmos.DrawSphere(points[i].position, 0.25f);
                if (i + 1 < points.Count && points[i + 1] != null) Gizmos.DrawLine(points[i].position, points[i + 1].position);
            }
            if (!randomOrder && !pingPong && points.Count > 2 && points[0] != null && points[points.Count - 1] != null)
                Gizmos.DrawLine(points[points.Count - 1].position, points[0].position);
        }

        private void EnsurePointsForGizmo(out List<Transform> points)
        {
            if (waypoints.Count > 0) { points = waypoints; return; }
            points = new List<Transform>();
            foreach (Transform child in transform) points.Add(child);
        }
    }
}
