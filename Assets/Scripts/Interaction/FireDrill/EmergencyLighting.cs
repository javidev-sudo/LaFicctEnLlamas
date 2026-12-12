using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Emergency lighting. When the alarm sounds the building's normal lights flicker and go out (point/spot lights
    /// of the scene and the emission of the ceiling tube fixtures), the ambient light drops, and the red emergency
    /// lights placed by the installer (children of this object, off until then) switch on with a slow pulse.
    /// Fire lights and anything else under the FireDrill root are left alone.
    /// </summary>
    public sealed class EmergencyLighting : MonoBehaviour
    {
        private static readonly Regex TubeName = new Regex("(?i)fluor|tube|tubo|lampara|lámpara|ceilinglight|lightpanel");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private float ambientFactor = 0.55f;

        private readonly List<Light> _emergency = new List<Light>();
        private readonly List<float> _baseIntensity = new List<float>();
        private bool _active;

        public bool Active => _active;
        public int NormalLightsOff { get; private set; }

        private void Awake()
        {
            foreach (var l in GetComponentsInChildren<Light>(true))
            {
                _emergency.Add(l);
                _baseIntensity.Add(l.intensity);
                l.enabled = false;
            }
            SetFixturesGlow(false);
        }

        private void OnEnable() => DrillManager.AlarmRaised += OnAlarm;
        private void OnDisable() => DrillManager.AlarmRaised -= OnAlarm;

        private void OnAlarm()
        {
            if (_active) return;
            _active = true;
            StartCoroutine(SwitchOver());
        }

        private IEnumerator SwitchOver()
        {
            Transform drillRoot = transform.root;
            var normal = new List<Light>();
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                if (l.enabled && l.type != LightType.Directional && l.transform.root != drillRoot
                    && l.GetComponentInParent<FirstPersonController>() == null) normal.Add(l); // keep the player's flashlight

            // Power failure flicker
            for (int i = 0; i < 4; i++)
            {
                foreach (var l in normal) l.enabled = i % 2 == 1;
                yield return new WaitForSeconds(i % 2 == 0 ? 0.12f : 0.08f);
            }
            foreach (var l in normal) l.enabled = false;
            NormalLightsOff = normal.Count;

            var mpb = new MaterialPropertyBlock();
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (r.transform.root == drillRoot) continue;
                var m = r.sharedMaterial;
                if (m == null || !m.IsKeywordEnabled("_EMISSION")) continue;
                if (!TubeName.IsMatch(m.name) && !TubeName.IsMatch(r.name)) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(EmissionColor, Color.black);
                r.SetPropertyBlock(mpb);
            }
            RenderSettings.ambientIntensity *= ambientFactor;

            foreach (var l in _emergency) l.enabled = true;
            SetFixturesGlow(true);
        }

        private void SetFixturesGlow(bool on)
        {
            var mpb = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                r.GetPropertyBlock(mpb);
                mpb.SetColor(EmissionColor, on ? new Color(4f, 0.4f, 0.2f) : new Color(0.15f, 0.02f, 0.01f));
                r.SetPropertyBlock(mpb);
            }
        }

        private void Update()
        {
            if (!_active) return;
            for (int i = 0; i < _emergency.Count; i++)
                _emergency[i].intensity = _baseIntensity[i] * (0.7f + 0.3f * Mathf.Sin(Time.time * 3f + i * 0.7f));
        }
    }
}
