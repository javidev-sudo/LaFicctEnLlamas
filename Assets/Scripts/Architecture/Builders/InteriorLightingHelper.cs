using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Shared helper for placing fluorescent light fixtures and optional point lights across interior spaces.
    /// Supports horror atmosphere calibration and erratic fluorescent flickering.
    /// </summary>
    public static class InteriorLightingHelper
    {
        public static void AddCeilingLight(Transform parent, Vector3 pos, Material glowMaterial, bool withPointLight, bool flicker = false)
        {
            MeshHelper.CreateBox("FluorescentTube", parent, pos, new Vector3(0.18f, 0.05f, 1.25f), glowMaterial, false);
            if (withPointLight)
            {
                var lightObj = new GameObject("CeilingPointLight");
                lightObj.transform.SetParent(parent, false);
                lightObj.transform.localPosition = pos - new Vector3(0f, 0.45f, 0f);
                var light = lightObj.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(0.88f, 0.94f, 0.92f);
                light.intensity = 0.65f;
                light.range = 14f;

                if (flicker)
                {
                    lightObj.AddComponent<FlickeringLight>();
                }
            }
        }
    }
}
