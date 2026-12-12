using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Walkable points (world space, on the NavMesh) of one building floor: corridor and room spots
    /// that people wander between before the alarm. Filled by the FireDrill installer.
    /// </summary>
    public sealed class FloorWaypoints : MonoBehaviour
    {
        [SerializeField] private int floor;
        [SerializeField] private List<Vector3> points = new List<Vector3>();

        public int Floor => floor;
        public IReadOnlyList<Vector3> Points => points;

        public void Configure(int floorIndex, List<Vector3> worldPoints)
        {
            floor = floorIndex;
            points = worldPoints;
        }

        /// <summary>Random point that is not too close to <paramref name="from"/> (so people actually move).</summary>
        public Vector3 GetRandom(Vector3 from, float minDistance = 4f)
        {
            if (points.Count == 0) return from;
            for (int tries = 0; tries < 12; tries++)
            {
                Vector3 p = points[Random.Range(0, points.Count)];
                if ((p - from).sqrMagnitude >= minDistance * minDistance) return p;
            }
            return points[Random.Range(0, points.Count)];
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            foreach (var p in points) Gizmos.DrawWireSphere(p + Vector3.up * 0.1f, 0.25f);
        }
    }
}
