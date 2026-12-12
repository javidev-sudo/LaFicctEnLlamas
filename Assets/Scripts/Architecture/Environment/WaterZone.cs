using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Applies hydrodynamic drag and buoyancy to vehicles and slows down
    /// foot movement when entering the El Curichi lagoon water volume.
    /// </summary>
    public sealed class WaterZone : MonoBehaviour
    {
        [SerializeField] private float waterSurfaceY = -0.37f;
        [SerializeField] private float buoyancyStrength = 18.0f;
        [SerializeField] private float waterLinearDrag = 3.2f;
        [SerializeField] private float waterAngularDrag = 2.5f;

        public void Configure(float surfaceY)
        {
            waterSurfaceY = surfaceY;
        }

        private void OnTriggerStay(Collider other)
        {
            if (other == null) return;

            Rigidbody rb = other.attachedRigidbody;
            if (rb != null && !rb.isKinematic)
            {
                float depth = waterSurfaceY - rb.worldCenterOfMass.y;
                if (depth > -0.35f)
                {
                    float submersion = Mathf.Clamp01((depth + 0.35f) / 0.9f);
                    rb.AddForce(Vector3.up * (buoyancyStrength * submersion * rb.mass), ForceMode.Force);
                    rb.linearVelocity *= Mathf.Clamp01(1f - waterLinearDrag * Time.fixedDeltaTime);
                    rb.angularVelocity *= Mathf.Clamp01(1f - waterAngularDrag * Time.fixedDeltaTime);
                }
            }
        }
    }
}
