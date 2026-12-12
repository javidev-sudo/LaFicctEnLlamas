using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Assembly point in the plaza. People and the player count as safe once inside its area.
    /// </summary>
    public sealed class AssemblyPoint : MonoBehaviour
    {
        [SerializeField] private Vector3 areaSize = new Vector3(12f, 6f, 16f);
        [SerializeField] private float gatherRadius = 4.5f;

        public Vector3 AreaSize => areaSize;

        public void Configure(Vector3 size, float radius)
        {
            areaSize = size;
            gatherRadius = radius;
        }

        public bool Contains(Vector3 worldPos)
        {
            Vector3 d = worldPos - transform.position;
            return Mathf.Abs(d.x) <= areaSize.x * 0.5f && Mathf.Abs(d.z) <= areaSize.z * 0.5f
                   && Mathf.Abs(d.y) <= areaSize.y * 0.5f;
        }

        /// <summary>A spot to stand on inside the area, so people do not all pile on one point.</summary>
        public Vector3 RandomGatherSpot()
        {
            Vector2 r = Random.insideUnitCircle * gatherRadius;
            return transform.position + new Vector3(r.x, 0f, r.y);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.35f);
            Gizmos.DrawWireCube(transform.position, areaSize);
        }
    }
}
