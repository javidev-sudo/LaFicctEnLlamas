using System.Linq;
using FicctModulo236.Interaction;
using UnityEditor;
using UnityEngine;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Phase 6: exit signs with the Shader Graph "FICCT/EmergencySign" (normal / emergency blinking / blocked red)
    /// and emergency lighting (normal lights off at the alarm, red emergency lights on).
    /// </summary>
    internal static class FireDrillPhase6
    {
        private const string GenDir = "Assets/Generated/FireDrill";
        private const string ShaderPath = "Assets/Shaders/FireDrill/EmergencySign.shadergraph";
        private const float FloorHeight = 3.7f;

        public static string Install(Transform root)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null) return "ERROR fase 6: no encontré " + ShaderPath;

            string matPath = $"{GenDir}/EmergencySign_SG.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, matPath); }
            mat.shader = shader;

            var green = new Color(0.04f, 0.55f, 0.22f);
            var red = new Color(0.75f, 0.06f, 0.04f);
            var texEscape = SignTex("Sign_SalidaEmergencia", "SALIDA DE EMERGENCIA", green);
            var texStair = SignTex("Sign_EscaleraSalida", "ESCALERA - SALIDA", green);
            var texStairBlocked = SignTex("Sign_EscaleraBloqueada", "ESCALERA BLOQUEADA", red);
            var texToEscape = SignTex("Sign_AlFondo", "SALIDA EMERGENCIA AL FONDO", green);
            mat.SetTexture("_BaseMap", texStair);
            EditorUtility.SetDirty(mat);

            var signsRoot = new GameObject("Senales_Emergencia").transform;
            signsRoot.SetParent(root, false);
            int signs = 0;

            // 1) The fire-escape door signs become Shader Graph signs
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Letrero_SalidaEmergencia"))
            {
                r.sharedMaterial = mat;
                r.gameObject.AddComponent<EmergencySign>().Configure(new Renderer[] { r }, texEscape, null, false);
                signs++;
            }

            for (int f = 1; f <= 4; f++)
            {
                float y = f * FloorHeight;
                // 2) Main stair sign in the corridor (double-sided). Floors 3 and 4 lose it in the collapse.
                signs += HangingSign(signsRoot, $"Senal_Escalera_P{f}", new Vector3(0.1f, y + 2.45f, 27.4f), mat, texStair,
                    f >= 3 ? texStairBlocked : null, f >= 3);
                // 3) Mid-corridor sign towards the rear metal fire escape
                signs += HangingSign(signsRoot, $"Senal_AlFondo_P{f}", new Vector3(0.1f, y + 2.45f, 13f), mat, texToEscape, null, false);
            }

            // ── Emergency lighting ──
            var lightsRoot = new GameObject("IluminacionEmergencia");
            lightsRoot.transform.SetParent(root, false);
            lightsRoot.AddComponent<EmergencyLighting>();
            var fixture = FireDrillPhase2.SaveMat("EmergencyLightFixture", new Color(0.6f, 0.08f, 0.05f), new Color(0.15f, 0.02f, 0.01f));
            int lights = 0;
            for (int f = 0; f <= 4; f++)
            {
                float y = f * FloorHeight;
                float[] zs = f == 0 ? new[] { 38f, -6.5f } : new[] { 1f, 9f, 17f, 25f };
                foreach (float z in zs) { EmergencyLight(lightsRoot.transform, new Vector3(0.1f, y + 2.75f, z), fixture, 9f); lights++; }
                if (f >= 1) { EmergencyLight(lightsRoot.transform, new Vector3(-0.8f, y + 2.6f, -10.3f), fixture, 6f); lights++; } // fire-escape landing
                EmergencyLight(lightsRoot.transform, new Vector3(4.8f, y + 2.9f, 31.5f), fixture, 7f); lights++;                // main stair
            }
            return $"Señales Shader Graph: {signs}. Luces de emergencia: {lights}.";
        }

        private static int HangingSign(Transform parent, string name, Vector3 pos, Material mat, Texture normal, Texture blocked, bool blockOnCollapse)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var dark = FireDrillPhase2.SaveMat("SignHousing", new Color(0.12f, 0.12f, 0.13f), Color.black);
            FireDrillPhase2.Box(go.transform, "Caja", Vector3.zero, new Vector3(1.32f, 0.36f, 0.06f), dark);
            FireDrillPhase2.Box(go.transform, "Soporte", new Vector3(0f, 0.32f, 0f), new Vector3(0.04f, 0.3f, 0.04f), dark);
            var faces = new Renderer[2];
            for (int i = 0; i < 2; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = i == 0 ? "Cara_Sur" : "Cara_Norte";
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(go.transform, false);
                q.transform.localPosition = new Vector3(0f, 0f, i == 0 ? -0.035f : 0.035f);
                q.transform.localRotation = Quaternion.Euler(0f, i == 0 ? 0f : 180f, 0f);
                q.transform.localScale = new Vector3(1.26f, 0.3f, 1f);
                var r = q.GetComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                faces[i] = r;
            }
            go.AddComponent<EmergencySign>().Configure(faces, normal, blocked, blockOnCollapse);
            return 1;
        }

        private static void EmergencyLight(Transform parent, Vector3 pos, Material fixture, float range)
        {
            var go = new GameObject("LuzEmergencia");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var box = FireDrillPhase2.Box(go.transform, "Lampara", new Vector3(0f, 0.08f, 0f), new Vector3(0.34f, 0.1f, 0.16f), fixture);
            box.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.18f, 0.1f);
            l.intensity = 3.2f;
            l.range = range;
            l.shadows = LightShadows.None;
            l.enabled = false;
        }

        private static Texture2D SignTex(string name, string text, Color bg)
        {
            FireDrillPhase2.SaveSignMat(name, text, bg, Color.white); // writes {GenDir}/{name}.png
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{GenDir}/{name}.png");
        }
    }
}
