using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using FicctModulo236.Interaction;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Phase 4 of the fire drill install: FireSpreadManager (spread spots on floors 4 and 3, facade windows
    /// for flames coming out, smoke/scorch materials) and two extinguishers to pick up (4th and 3rd floor).
    /// The player's health and extinguisher tool are added at runtime by the DrillManager.
    /// </summary>
    internal static class FireDrillPhase4
    {
        private const string GenDir = "Assets/Generated/FireDrill";
        private const string FirePrefabPath = "Assets/4_Fire/Objects/PS_Parent.prefab";
        private const string ExtinguisherItemPath = "Assets/Generated/Inventory/extintor.asset";
        private const float FloorHeight = 3.7f;

        // World-space areas kept free of random spread: the main stair (only way down), the corridor
        // stretch leading to it and the elevator core. Blocking the stair on purpose is phase 5.
        private static readonly Rect[] NoFireZones =
        {
            Rect.MinMaxRect(2.3f, 27.5f, 8.3f, 35.8f),    // main stair
            Rect.MinMaxRect(-1.9f, 21.5f, 2.3f, 35.8f),   // corridor + lobby in front of the stair
            Rect.MinMaxRect(-6.0f, 28.4f, -3.1f, 34.5f),  // elevator core
            Rect.MinMaxRect(-2.0f, -16f, 8.5f, -6.5f),    // rear corridor end + metal fire escape
        };

        public static string Install(Transform root, Transform content)
        {
            var sb = new StringBuilder();
            var dmGo = root.Find("DrillManager");
            if (dmGo == null) return "ERROR fase 4: falta DrillManager. ";

            // ── Materials ──
            var smokeMat = SmokeMaterial();
            var scorchMat = FireDrillPhase2.SaveMat("Scorch", new Color(0.05f, 0.045f, 0.04f), Color.black);
            scorchMat.SetFloat("_Smoothness", 0.05f);

            // ── Spread spots on floors 4 and 3 ──
            var interior = content.Find("InteriorBuilding");
            Bounds building = Bounds(interior);
            var spots = new List<Vector3>();
            foreach (int f in new[] { 4, 3 })
            {
                float floorY = f * FloorHeight;
                for (float x = building.min.x + 0.8f; x < building.max.x - 0.5f; x += 2.4f)
                for (float z = building.min.z + 0.8f; z < building.max.z - 0.5f; z += 2.4f)
                {
                    if (NoFireZones.Any(r => r.Contains(new Vector2(x, z)))) continue;
                    if (!NavMesh.SamplePosition(new Vector3(x, floorY + 0.4f, z), out var hit, 0.7f, NavMesh.AllAreas)) continue;
                    if (Mathf.Abs(hit.position.y - floorY) > 0.3f) continue;
                    if (NoFireZones.Any(r => r.Contains(new Vector2(hit.position.x, hit.position.z)))) continue;
                    spots.Add(hit.position);
                }
            }
            sb.Append($"Puntos de propagación: {spots.Count}. ");

            // ── Facade windows on floors 4 and 3 ──
            var windows = new List<FireSpreadManager.WindowSpot>();
            foreach (var r in content.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue; // e.g. windows replaced by the fire-escape doors
                if (r.name != "Glass" || r.transform.parent == null || r.transform.parent.name != "Window") continue;
                var b = r.bounds;
                int floor = Mathf.FloorToInt(b.center.y / FloorHeight);
                if (floor != 3 && floor != 4) continue;
                Vector3 n;
                float width;
                if (Mathf.Abs(b.center.x) > 8.8f) { n = new Vector3(Mathf.Sign(b.center.x), 0f, 0f); width = b.size.z; }
                else if (b.center.z > 42.5f) { n = Vector3.forward; width = b.size.x; }
                else if (b.center.z < -8.6f) { n = Vector3.back; width = b.size.x; }
                else continue;
                windows.Add(new FireSpreadManager.WindowSpot
                {
                    outside = new Vector3(b.center.x, b.min.y + 0.15f, b.center.z) + n * 0.3f,
                    inside = new Vector3(b.center.x, floor * FloorHeight, b.center.z) - n * 1.6f,
                    normal = n,
                    glass = r,
                    width = width
                });
            }
            sb.Append($"Ventanas: {windows.Count}. ");

            // ── Auditorium area and doors mission ──
            var aud = content.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Auditorio_FICCT_Piso4");
            Bounds audBounds = aud != null ? Bounds(aud) : new Bounds(new Vector3(0f, 16.6f, 38f), new Vector3(19f, 4f, 10f));
            var doors = root.Find("Mision_PuertasAuditorio")?.GetComponent<DoorsClosedMission>();

            var seeds = root.Find("Fires") != null
                ? root.Find("Fires").GetComponentsInChildren<DrillFirePoint>(true).ToList()
                : new List<DrillFirePoint>();

            var spread = dmGo.gameObject.AddComponent<FireSpreadManager>();
            spread.Configure(AssetDatabase.LoadAssetAtPath<GameObject>(FirePrefabPath), smokeMat, scorchMat, seeds,
                spots, windows, audBounds, doors);

            // ── Extinguishers to pick up ──
            int ext = 0;
            foreach (int f in new[] { 4, 3 })
                if (CreateExtinguisher(root, f)) ext++;
            sb.Append($"Extintores: {ext}.");
            return sb.ToString();
        }

        private static bool CreateExtinguisher(Transform root, int floor)
        {
            var def = AssetDatabase.LoadAssetAtPath<InventoryItemDefinition>(ExtinguisherItemPath);
            if (def == null) return false;
            float y = floor * FloorHeight;
            foreach (float z in new[] { 23f, 22f, 24f, 21f, 20f })
            {
                var from = new Vector3(0.1f, y + 0.35f, z);
                if (!Physics.Raycast(from, Vector3.right, out var hit, 3f, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                if (hit.collider.GetComponentInParent<DoorController>() != null || Mathf.Abs(hit.normal.y) > 0.2f) continue;

                var red = FireDrillPhase2.SaveMat("AlarmRed", new Color(0.78f, 0.05f, 0.04f), new Color(0.35f, 0f, 0f));
                var black = FireDrillPhase2.SaveMat("ExtinguisherBlack", new Color(0.06f, 0.06f, 0.06f), Color.black);

                var go = new GameObject($"Extintor_F{floor}");
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(hit.point.x, y, hit.point.z) + hit.normal * 0.18f;
                go.transform.rotation = Quaternion.LookRotation(hit.normal);

                var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                body.name = "Cuerpo";
                Object.DestroyImmediate(body.GetComponent<Collider>());
                body.transform.SetParent(go.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.3f, 0f);
                body.transform.localScale = new Vector3(0.17f, 0.27f, 0.17f);
                body.GetComponent<MeshRenderer>().sharedMaterial = red;
                FireDrillPhase2.Box(go.transform, "Valvula", new Vector3(0f, 0.62f, 0f), new Vector3(0.06f, 0.08f, 0.06f), black);
                FireDrillPhase2.Box(go.transform, "Manija", new Vector3(0f, 0.68f, 0.03f), new Vector3(0.03f, 0.02f, 0.14f), black);
                FireDrillPhase2.Box(go.transform, "Manguera", new Vector3(0.09f, 0.45f, 0.02f), new Vector3(0.02f, 0.32f, 0.02f), black);

                // Sign on the wall above it
                var sign = GameObject.CreatePrimitive(PrimitiveType.Quad);
                sign.name = "Letrero";
                Object.DestroyImmediate(sign.GetComponent<Collider>());
                sign.transform.SetParent(go.transform, false);
                sign.transform.localPosition = new Vector3(0f, 1.55f, -0.16f);
                sign.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                sign.transform.localScale = new Vector3(0.5f, 0.13f, 1f);
                sign.GetComponent<MeshRenderer>().sharedMaterial =
                    FireDrillPhase2.SaveSignMat("ExtinguisherSign", "EXTINTOR", new Color(0.78f, 0.05f, 0.04f), Color.white);

                var col = go.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.35f, 0f);
                col.size = new Vector3(0.3f, 0.72f, 0.3f);
                go.AddComponent<WorldItemPickup>().Configure(def);
                return true;
            }
            return false;
        }

        /// <summary>Soft round particle (URP Particles/Unlit, alpha blended) shared by smoke and extinguisher jet.</summary>
        private static Material SmokeMaterial()
        {
            FireDrillPhase2.EnsureFolder(GenDir);
            string texPath = $"{GenDir}/SoftParticle.png";
            if (!File.Exists(texPath))
            {
                const int size = 64;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                }
                tex.Apply();
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(texPath);
                var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            var soft = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            string matPath = $"{GenDir}/Smoke.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.SetTexture("_BaseMap", soft);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Bounds Bounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToArray();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
