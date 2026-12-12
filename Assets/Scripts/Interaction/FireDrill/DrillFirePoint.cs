using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// One fire spot of the drill (auditorium, labs, corridor of floors 4 and 3). Hidden until the
    /// DrillManager ignites it <see cref="Delay"/> seconds after the fire starts. It has its own
    /// flickering orange light and a crackling sound generated in code.
    /// (Spread, damage, smoke and the extinguisher come in phase 4.)
    /// </summary>
    public sealed class DrillFirePoint : MonoBehaviour
    {
        [SerializeField] private string zone = "Auditorio";
        [SerializeField] private float delay;
        [SerializeField] private bool isLarge = true;
        [SerializeField] private GameObject fireVisual;
        [SerializeField] private Light fireLight;

        private static AudioClip _crackle;
        private AudioSource _audio;
        private bool _burning;
        private float _baseIntensity;
        private float _seed;

        public string Zone => zone;
        public float Delay => delay;
        public bool IsLarge => isLarge;
        public bool IsBurning => _burning;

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
            if (fireLight != null)
            {
                _baseIntensity = fireLight.intensity;
                fireLight.enabled = false;
            }
        }

        [ContextMenu("Encender (prueba)")]
        public void Ignite()
        {
            if (_burning) return;
            _burning = true;
            if (fireVisual != null)
            {
                fireVisual.SetActive(true);
                foreach (var ps in fireVisual.GetComponentsInChildren<ParticleSystem>(true)) ps.Play(true);
            }
            if (fireLight != null) fireLight.enabled = true;

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.clip = Crackle();
            _audio.loop = true;
            _audio.spatialBlend = 1f;
            _audio.rolloffMode = AudioRolloffMode.Linear;
            _audio.minDistance = 1.5f;
            _audio.maxDistance = isLarge ? 18f : 10f;
            _audio.volume = isLarge ? 0.8f : 0.5f;
            _audio.time = Random.Range(0f, 2f);
            _audio.Play();
        }

        public void Extinguish()
        {
            if (!_burning) return;
            _burning = false;
            if (fireVisual != null)
                foreach (var ps in fireVisual.GetComponentsInChildren<ParticleSystem>(true))
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (fireLight != null) fireLight.enabled = false;
            if (_audio != null) _audio.Stop();
        }

        private void Update()
        {
            if (!_burning || fireLight == null) return;
            float n = Mathf.PerlinNoise(_seed, Time.time * 6f);
            fireLight.intensity = _baseIntensity * (0.7f + 0.6f * n);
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
            // fade the loop seam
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
