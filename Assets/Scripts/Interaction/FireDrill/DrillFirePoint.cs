using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// One fire of the drill. Seeds (auditorium, lobbies, rooms) are placed by the installer and ignited by
    /// the DrillManager; the rest are created at runtime by <see cref="FireSpreadManager"/> as the fire spreads.
    /// A fire is born small and grows: after <see cref="FireSpreadManager.GrowSeconds"/> it is large
    /// (bigger flames, more light, more damage, cannot be put out). Each fire emits a growing smoke zone.
    /// Small fires can be put out with the extinguisher (<see cref="ApplyExtinguisher"/>).
    /// </summary>
    public sealed class DrillFirePoint : MonoBehaviour
    {
        public enum ExtinguishResult { Hit, Extinguished, TooLarge, NotBurning }

        [SerializeField] private string zone = "Auditorio";
        [SerializeField] private float delay;
        [SerializeField] private bool isLarge = true;
        [SerializeField] private GameObject fireVisual;
        [SerializeField] private Light fireLight;

        private const float ExtinguishSeconds = 2.5f;
        private const float MaxSmokeRadius = 6f;
        private const float SmokeGrowRate = 0.07f;    // m/s

        private static AudioClip _crackle;
        private AudioSource _audio;
        private ParticleSystem _smoke;
        private bool _burning, _extinguished;
        private float _growth;           // 0 small .. 1 large
        private float _igniteTime;
        private float _smokeRadius;
        private float _extinguishProgress;
        private float _seed;
        private bool _inAuditorium;

        public string Zone => zone;
        public float Delay => delay;
        public bool IsBurning => _burning;
        public bool IsExtinguished => _extinguished;
        public bool IsLarge => _growth >= 1f;
        public float Growth => _growth;
        public float Age => _burning ? Time.time - _igniteTime : 0f;
        public float SmokeRadius => _smokeRadius;
        public float DamageRadius => Mathf.Lerp(0.8f, 1.7f, _growth);
        public int Floor => Mathf.RoundToInt((transform.position.y - 0.2f) / 3.7f);
        public float ExtinguishProgress01 => _extinguishProgress / ExtinguishSeconds;

        public void Configure(string zoneName, float igniteDelay, bool large, GameObject visual, Light light)
        {
            zone = zoneName;
            delay = igniteDelay;
            isLarge = large;
            fireVisual = visual;
            fireLight = light;
        }

        private void Awake()
        {
            _seed = Random.value * 100f;
            if (fireVisual != null) fireVisual.SetActive(false);
            if (fireLight != null) fireLight.enabled = false;
        }

        [ContextMenu("Encender (prueba)")]
        public void Ignite()
        {
            if (_burning || _extinguished) return;
            _burning = true;
            _igniteTime = Time.time;
            _growth = isLarge ? 1f : 0f;
            _smokeRadius = isLarge ? 2.5f : 0.8f;

            var mgr = FireSpreadManager.Instance;
            _inAuditorium = mgr != null && mgr.IsInAuditorium(transform.position);

            if (fireVisual != null)
            {
                fireVisual.SetActive(true);
                foreach (var ps in fireVisual.GetComponentsInChildren<ParticleSystem>(true)) ps.Play(true);
            }
            if (fireLight != null) fireLight.enabled = true;
            ApplyGrowthVisuals();

            // Hitbox for the extinguisher raycast (Ignore Raycast layer: does not disturb E/F interaction)
            var hit = new GameObject("FireHitbox");
            hit.layer = 2;
            hit.transform.SetParent(transform, false);
            var sc = hit.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.center = new Vector3(0f, 0.6f, 0f);
            sc.radius = 0.9f;

            if (mgr != null && mgr.SmokeMaterial != null)
                _smoke = CreateSmoke(transform, mgr.SmokeMaterial, new Color(0.25f, 0.25f, 0.27f, 0.28f), false);

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.clip = Crackle();
            _audio.loop = true;
            _audio.spatialBlend = 1f;
            _audio.rolloffMode = AudioRolloffMode.Linear;
            _audio.minDistance = 1.5f;
            _audio.maxDistance = 16f;
            _audio.volume = 0.7f;
            _audio.time = Random.Range(0f, 2f);
            _audio.Play();

            if (mgr != null) mgr.Register(this);
        }

        /// <summary>Spray from the extinguisher for dt seconds. Large fires cannot be put out.</summary>
        public ExtinguishResult ApplyExtinguisher(float dt)
        {
            if (!_burning) return ExtinguishResult.NotBurning;
            if (IsLarge) return ExtinguishResult.TooLarge;
            _extinguishProgress += dt;
            _growth = Mathf.Max(0f, _growth - dt * 0.15f); // spraying also holds it back
            if (_extinguishProgress < ExtinguishSeconds) return ExtinguishResult.Hit;
            Extinguish();
            return ExtinguishResult.Extinguished;
        }

        public void Extinguish()
        {
            if (!_burning) return;
            _burning = false;
            _extinguished = true;
            if (fireVisual != null)
                foreach (var ps in fireVisual.GetComponentsInChildren<ParticleSystem>(true))
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (fireLight != null) fireLight.enabled = false;
            if (_audio != null) _audio.Stop();
            var hb = transform.Find("FireHitbox");
            if (hb != null) Destroy(hb.gameObject);

            // Scorch mark on the floor
            var mgr = FireSpreadManager.Instance;
            if (mgr != null && mgr.ScorchMaterial != null)
            {
                var mark = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(mark.GetComponent<Collider>());
                mark.name = "Quemadura";
                mark.transform.SetParent(transform, false);
                mark.transform.localPosition = new Vector3(0f, 0.015f, 0f);
                mark.transform.localScale = new Vector3(1.4f, 0.005f, 1.4f);
                mark.GetComponent<MeshRenderer>().sharedMaterial = mgr.ScorchMaterial;
            }
        }

        private void Update()
        {
            if (_burning)
            {
                var mgr = FireSpreadManager.Instance;
                float grow = mgr != null ? mgr.GrowSeconds : 60f;
                if (_growth < 1f)
                {
                    _growth = Mathf.Min(1f, _growth + Time.deltaTime / grow);
                    ApplyGrowthVisuals();
                }
                // Closed auditorium doors slow down its smoke
                float rate = SmokeGrowRate * (_inAuditorium && mgr != null && mgr.AuditoriumDoorsClosed ? 0.5f : 1f);
                _smokeRadius = Mathf.Min(MaxSmokeRadius, _smokeRadius + rate * Time.deltaTime);

                if (fireLight != null)
                {
                    float n = Mathf.PerlinNoise(_seed, Time.time * 6f);
                    fireLight.intensity = Mathf.Lerp(2.2f, 4.5f, _growth) * (0.7f + 0.6f * n);
                }
            }
            else if (_extinguished && _smokeRadius > 0f)
            {
                _smokeRadius = Mathf.Max(0f, _smokeRadius - 0.6f * Time.deltaTime);
                if (_smokeRadius <= 0f && _smoke != null) _smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            if (_smoke != null && _smokeRadius > 0f)
            {
                var shape = _smoke.shape;
                shape.radius = Mathf.Max(0.3f, _smokeRadius * 0.65f);
                var em = _smoke.emission;
                em.rateOverTime = _burning ? Mathf.Lerp(4f, 12f, _smokeRadius / MaxSmokeRadius) : 1f;
            }
        }

        private void ApplyGrowthVisuals()
        {
            if (fireVisual != null) fireVisual.transform.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.6f, _growth);
            if (fireLight != null) fireLight.range = Mathf.Lerp(4f, 8f, _growth);
        }

        /// <summary>Grey smoke that rises and spreads under the ceiling. Also used for window plumes.</summary>
        public static ParticleSystem CreateSmoke(Transform parent, Material mat, Color color, bool plume)
        {
            var go = new GameObject(plume ? "HumoVentana" : "Humo");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, plume ? 1.2f : 1.4f, 0f);
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // emit upward
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.duration = 5f;
            main.startLifetime = plume ? new ParticleSystem.MinMaxCurve(6f, 9f) : new ParticleSystem.MinMaxCurve(5f, 7f);
            main.startSpeed = plume ? new ParticleSystem.MinMaxCurve(1.2f, 2.0f) : new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
            main.startSize = plume ? new ParticleSystem.MinMaxCurve(1.5f, 2.8f) : new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = plume ? 70 : 90;
            main.gravityModifier = plume ? -0.03f : -0.01f;

            var em = ps.emission;
            em.rateOverTime = plume ? 10f : 4f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone; // cone emits along +Z = world up here
            shape.angle = plume ? 12f : 35f;
            shape.radius = plume ? 0.6f : 0.5f;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, plume ? 2.4f : 1.8f));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.3f;
            noise.frequency = 0.4f;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.sortingFudge = 10f;
            ps.Play();
            return ps;
        }

        /// <summary>Brown-noise crackle with random pops; loops for 3 s.</summary>
        private static AudioClip Crackle()
        {
            if (_crackle != null) return _crackle;
            const int rate = 22050;
            int samples = rate * 3;
            var data = new float[samples];
            var rng = new System.Random(42);
            float brown = 0f;
            for (int i = 0; i < samples; i++)
            {
                float white = (float)rng.NextDouble() * 2f - 1f;
                brown = Mathf.Clamp(brown + white * 0.04f, -1f, 1f) * 0.995f;
                float pop = rng.NextDouble() < 0.0016 ? white * 0.9f : 0f;
                data[i] = brown * 0.6f + pop;
            }
            for (int i = 0; i < 400; i++)
            {
                float k = i / 400f;
                data[i] *= k;
                data[samples - 1 - i] *= k;
            }
            _crackle = AudioClip.Create("FireCrackle", samples, 1, rate, false);
            _crackle.SetData(data, 0);
            return _crackle;
        }
    }
}
