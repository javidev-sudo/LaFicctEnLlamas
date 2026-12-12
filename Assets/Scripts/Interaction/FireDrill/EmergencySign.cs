using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Exit sign driven by the Shader Graph "FICCT/EmergencySign" (Assets/Shaders/FireDrill/EmergencySign.shadergraph).
    /// Three states through a MaterialPropertyBlock:
    ///  · Normal    – steady green sign.
    ///  · Emergency – brighter and blinking (after the alarm).
    ///  · Blocked   – red "BLOQUEADA" texture blinking fast (route lost after the stair collapse).
    /// </summary>
    public sealed class EmergencySign : MonoBehaviour
    {
        public enum SignState { Normal, Emergency, Blocked }

        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int BlinkSpeed = Shader.PropertyToID("_BlinkSpeed");
        private static readonly int BlinkAmount = Shader.PropertyToID("_BlinkAmount");
        private static readonly int Glow = Shader.PropertyToID("_Glow");

        [SerializeField] private Renderer[] renderers;
        [SerializeField] private Texture normalTexture;
        [SerializeField] private Texture blockedTexture;
        [SerializeField] private bool blockOnCollapse;

        private MaterialPropertyBlock _mpb;
        public SignState State { get; private set; }

        public void Configure(Renderer[] signRenderers, Texture normal, Texture blocked, bool blockedByCollapse)
        {
            renderers = signRenderers;
            normalTexture = normal;
            blockedTexture = blocked;
            blockOnCollapse = blockedByCollapse;
        }

        private void OnEnable()
        {
            DrillManager.AlarmRaised += OnAlarm;
            DrillManager.RouteBlocked += OnRouteBlocked;
        }

        private void OnDisable()
        {
            DrillManager.AlarmRaised -= OnAlarm;
            DrillManager.RouteBlocked -= OnRouteBlocked;
        }

        private void Start() => SetState(SignState.Normal);

        private void OnAlarm()
        {
            if (State == SignState.Normal) SetState(SignState.Emergency);
        }

        private void OnRouteBlocked()
        {
            if (blockOnCollapse) SetState(SignState.Blocked);
        }

        public void SetState(SignState state)
        {
            State = state;
            _mpb ??= new MaterialPropertyBlock();
            Texture tex = state == SignState.Blocked && blockedTexture != null ? blockedTexture : normalTexture;
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                if (tex != null) _mpb.SetTexture(BaseMap, tex);
                _mpb.SetColor(BaseColor, Color.white);
                switch (state)
                {
                    case SignState.Normal:
                        _mpb.SetFloat(Glow, 1.0f); _mpb.SetFloat(BlinkAmount, 0f); _mpb.SetFloat(BlinkSpeed, 0f);
                        break;
                    case SignState.Emergency:
                        _mpb.SetFloat(Glow, 1.6f); _mpb.SetFloat(BlinkAmount, 0.6f); _mpb.SetFloat(BlinkSpeed, 4f);
                        break;
                    case SignState.Blocked:
                        _mpb.SetFloat(Glow, 1.8f); _mpb.SetFloat(BlinkAmount, 0.9f); _mpb.SetFloat(BlinkSpeed, 11f);
                        break;
                }
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
