using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Building fire alarm. The siren sound is generated in code (a rising/falling 600–1200 Hz wail
    /// with a buzzy edge), so no audio file is needed. Plays as a 2D loop heard everywhere.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class AlarmSiren : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float volume = 0.35f;
        [SerializeField] private float cycleSeconds = 1.6f;

        private AudioSource _source;

        public bool IsPlaying => _source != null && _source.isPlaying;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.spatialBlend = 0f;
            _source.volume = volume;
            _source.clip = CreateSirenClip(cycleSeconds);
        }

        public void Play()
        {
            if (_source != null && !_source.isPlaying) _source.Play();
        }

        public void Stop()
        {
            if (_source != null) _source.Stop();
        }

        private static AudioClip CreateSirenClip(float seconds)
        {
            const int rate = 44100;
            int samples = Mathf.RoundToInt(rate * seconds);
            var data = new float[samples];
            double phase = 0;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;                       // 0..1 over one cycle
                float sweep = 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI * 2f); // up and back down: loops seamlessly
                double freq = 600.0 + 600.0 * sweep;
                phase += 2.0 * Mathf.PI * freq / rate;
                float s = Mathf.Sin((float)phase);
                float square = s >= 0f ? 1f : -1f;
                data[i] = (0.65f * s + 0.35f * square) * 0.8f;
            }
            var clip = AudioClip.Create("Siren", samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
