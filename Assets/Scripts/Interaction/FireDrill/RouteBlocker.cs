using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Collapse of the main stair (flight from the 3rd floor down to the half landing) some seconds after the alarm.
    /// The debris (hidden until then) carries a NavMeshObstacle with carving, so the NavMesh loses that flight at
    /// runtime: agents get a stale path and re-plan, and the ones above it switch to the rear metal fire escape
    /// (NpcPerson listens to DrillManager.RouteBlocked). A solid collider stops the player too, and a large fire
    /// burns on the rubble.
    /// </summary>
    public sealed class RouteBlocker : MonoBehaviour
    {
        [SerializeField] private float delayAfterAlarm = 75f;
        [SerializeField] private GameObject debris;          // inactive until the collapse
        [SerializeField] private Vector3 firePoint;
        [SerializeField] private Vector3 safeLanding;        // where to put the player if caught inside

        public bool Collapsed { get; private set; }

        public void Configure(GameObject debrisRoot, Vector3 fire, Vector3 landing, float delay)
        {
            debris = debrisRoot;
            firePoint = fire;
            safeLanding = landing;
            delayAfterAlarm = delay;
        }

        private void OnEnable() => DrillManager.AlarmRaised += OnAlarm;
        private void OnDisable() => DrillManager.AlarmRaised -= OnAlarm;

        private void Start()
        {
            if (debris != null && !Collapsed) debris.SetActive(false);
        }

        private void OnAlarm() => StartCoroutine(CollapseAfter(delayAfterAlarm));

        private IEnumerator CollapseAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            var dm = DrillManager.Instance;
            if (dm != null && (dm.Phase == DrillManager.DrillPhase.Alarm || dm.Phase == DrillManager.DrillPhase.Finishing))
                ForceCollapse();
        }

        /// <summary>Collapse now (also used by tests).</summary>
        public void ForceCollapse()
        {
            if (Collapsed || debris == null) return;
            Collapsed = true;
            StartCoroutine(DoCollapse());
        }

        private IEnumerator DoCollapse()
        {
            var box = debris.GetComponent<BoxCollider>();
            var dm = DrillManager.Instance;

            // Player standing in the falling flight: move them up to the 3rd-floor landing
            if (dm != null && dm.Player != null && box != null)
            {
                var b = new Bounds(debris.transform.TransformPoint(box.center), box.size + Vector3.one * 0.6f);
                if (b.Contains(dm.Player.transform.position + Vector3.up * 0.9f)) dm.Player.TeleportTo(safeLanding);
            }

            debris.SetActive(true);
            Burst();
            PlayCrash();

            var fires = FireSpreadManager.Instance;
            if (fires != null) fires.IgniteAt(firePoint, "Derrumbe escalera principal", true);

            // Carving applies at the end of the frame; then rescue any agent left off the mesh
            yield return null;
            yield return null;
            foreach (var agent in FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Exclude))
            {
                if (agent.isOnNavMesh && !InsideDebris(agent.transform.position, box)) continue;
                if (NavMesh.SamplePosition(agent.transform.position, out var hit, 4f, NavMesh.AllAreas))
                    agent.Warp(hit.position);
            }

            if (dm != null) dm.NotifyRouteBlocked();
        }

        private bool InsideDebris(Vector3 p, BoxCollider box)
        {
            if (box == null) return false;
            var local = debris.transform.InverseTransformPoint(p) - box.center;
            var h = box.size / 2f;
            return Mathf.Abs(local.x) < h.x && Mathf.Abs(local.y) < h.y && Mathf.Abs(local.z) < h.z;
        }

        // ── Effects ──

        private void Burst()
        {
            var go = new GameObject("PolvoDerrumbe");
            go.transform.SetParent(transform, false);
            go.transform.position = firePoint + Vector3.up * 0.5f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
            main.startSize = new ParticleSystem.MinMaxCurve(1f, 2.5f);
            main.startColor = new Color(0.55f, 0.5f, 0.45f, 0.6f);
            main.gravityModifier = -0.05f;
            main.maxParticles = 200;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 90) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1.2f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (FireSpreadManager.Instance != null && FireSpreadManager.Instance.SmokeMaterial != null)
                r.sharedMaterial = FireSpreadManager.Instance.SmokeMaterial;
            ps.Play();
            Destroy(go, 6f);
        }

        private void PlayCrash()
        {
            const int rate = 22050;
            var data = new float[rate * 2];
            var rng = new System.Random(236);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                low = Mathf.Lerp(low, noise, 0.08f);                   // rumble
                float env = Mathf.Exp(-t * 2.2f);
                float crack = t < 0.15f ? noise * (1f - t / 0.15f) : 0f; // initial crack
                data[i] = Mathf.Clamp((low * 2.2f + crack * 0.6f) * env, -1f, 1f);
            }
            var clip = AudioClip.Create("Derrumbe", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            var src = new GameObject("SonidoDerrumbe").AddComponent<AudioSource>();
            src.transform.position = firePoint;
            src.clip = clip;
            src.spatialBlend = 0.6f;
            src.minDistance = 6f;
            src.maxDistance = 60f;
            src.volume = 1f;
            src.Play();
            Destroy(src.gameObject, 3f);
        }
    }
}
