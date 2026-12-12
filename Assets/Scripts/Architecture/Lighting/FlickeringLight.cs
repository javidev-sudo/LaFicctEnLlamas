using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Simulates erratic fluorescent tube flickering and ballast failure
    /// for atmospheric horror lighting in corridors and classrooms.
    /// </summary>
    public class FlickeringLight : MonoBehaviour
    {
        [Header("Intensity Settings")]
        [SerializeField] private float baseIntensity = 0.65f;
        [SerializeField] private float minFlickerIntensity = 0.05f;
        [SerializeField] private float maxFlickerIntensity = 0.95f;

        [Header("Timing")]
        [SerializeField] private float flickerSpeed = 24f;
        [SerializeField] private float blackoutProbability = 0.035f;
        [SerializeField] private float minBlackoutDuration = 0.08f;
        [SerializeField] private float maxBlackoutDuration = 0.32f;

        private Light _light;
        private float _seed;
        private float _blackoutTimer;

        private void Awake()
        {
            _light = GetComponent<Light>();
            if (_light != null)
            {
                baseIntensity = _light.intensity;
            }
            _seed = Random.Range(0f, 1000f);
        }

        private void Update()
        {
            if (_light == null) return;

            if (_blackoutTimer > 0f)
            {
                _blackoutTimer -= Time.deltaTime;
                _light.intensity = minFlickerIntensity * 0.2f;
                return;
            }

            // Random chance to trigger a dying-tube blackout
            if (Random.value < blackoutProbability * Time.deltaTime * 60f)
            {
                _blackoutTimer = Random.Range(minBlackoutDuration, maxBlackoutDuration);
                _light.intensity = 0f;
                return;
            }

            // Perlin noise for organic stutter and erratic surge
            float noise = Mathf.PerlinNoise(_seed, Time.time * flickerSpeed);
            if (noise < 0.25f)
            {
                _light.intensity = minFlickerIntensity;
            }
            else if (noise > 0.85f)
            {
                _light.intensity = maxFlickerIntensity;
            }
            else
            {
                _light.intensity = Mathf.Lerp(minFlickerIntensity, baseIntensity, (noise - 0.25f) / 0.60f);
            }
        }
    }
}
