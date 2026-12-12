using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using FicctModulo236.Architecture;
using FicctModulo236.Interaction;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Phase 2 of the fire drill install: DrillManager + siren, player spawn on the 4th floor,
    /// fire spots (auditorium of the 4th floor + other spots of floors 4 and 3), red alarm push buttons
    /// on floors 1-4, exits, assembly point in the plaza, HUD and results screen.
    /// Positions are world space, measured on the current scene (campus rotated 180°).
    /// </summary>
    internal static class FireDrillPhase2
    {
        private const string FirePrefabPath = "Assets/4_Fire/Objects/PS_Parent.prefab";
        private const string GenDir = "Assets/Generated/FireDrill";
        private const float FloorHeight = 3.7f;

        public static string Install(Transform root, Transform content, UnityEngine.SceneManagement.Scene scene)
        {
            var report = new StringBuilder();
            EnsureFolder(GenDir);
            Physics.SyncTransforms();

            // ── Managers ──
            var managers = new GameObject("DrillManager");
            managers.transform.SetParent(root, false);
            var dm = managers.AddComponent<DrillManager>();
            var sirenGo = new GameObject("AlarmSiren");
            sirenGo.transform.SetParent(managers.transform, false);
            sirenGo.AddComponent<AudioSource>();
            var siren = sirenGo.AddComponent<AlarmSiren>();

            // ── Player spawn: 4th-floor corridor, looking toward the restrooms ──
            var spawn = Marker(root, "PlayerSpawn_F4", OnNav(new Vector3(0.1f, 4 * FloorHeight + 0.3f, 24f)) + Vector3.up * 0.1f);
            spawn.rotation = Quaternion.Euler(0f, 180f, 0f);

            // ── Exits and assembly point ──
            var exits = new GameObject("Exits").transform;
            exits.SetParent(root, false);
            var mainExit = Marker(exits, "Salida_Principal", OnNav(new Vector3(0f, 0.5f, 43.5f)));
            var emergencyExit = Marker(exits, "Salida_Emergencia", OnNav(new Vector3(11f, 0.5f, -6f)));
            var assembly = CreateAssemblyPoint(root, OnNav(new Vector3(20.5f, 0.5f, 13.9f)));

            // ── Fires ──
            var fires = CreateFires(root, content, report);

            // ── Alarm push buttons, floors 1..4 ──
            int buttons = CreateAlarmButtons(root, report);

            // ── Rescue spot reserved in the auditorium (phase 3) ──
            Marker(root, "RescateSpot_Auditorio", OnNav(new Vector3(-6.5f, 4 * FloorHeight + 0.5f, 40.5f)));

            // ── Restroom trigger: only starts the event, no fire in the restroom ──
            int triggers = 0;
            foreach (var t in Object.FindObjectsByType<BathroomFireTrigger>(FindObjectsInactive.Include))
            {
                if (t.gameObject.scene != scene) continue;
                var so = new SerializedObject(t);
                so.FindProperty("igniteLocalFire").boolValue = false;
                so.ApplyModifiedProperties();
                triggers++;
            }

            // ── UI ──
            var ui = new GameObject("UI");
            ui.transform.SetParent(root, false);
            var hud = new GameObject("DrillHUD");
            hud.transform.SetParent(ui.transform, false);
            hud.AddComponent<DrillHUD>();
            var results = new GameObject("ResultsScreen");
            results.transform.SetParent(ui.transform, false);
            results.AddComponent<ResultsScreen>();

            dm.Configure(spawn, mainExit, emergencyExit, assembly, siren, fires);
            report.Append($"Fuegos: {fires.Count}. Pulsadores: {buttons}. Detector baño: {triggers}.");
            return report.ToString();
        }

        // ── Fires ──

        private static List<DrillFirePoint> CreateFires(Transform root, Transform content, StringBuilder report)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FirePrefabPath);
            var group = new GameObject("Fires").transform;
            group.SetParent(root, false);
            var list = new List<DrillFirePoint>();
            float f4 = 4 * FloorHeight, f3 = 3 * FloorHeight;

            // Main focus: the 4th-floor auditorium (big fires among seats and stage)
            var aud = new[] { new Vector3(-5f, 0, 36.5f), new Vector3(0.5f, 0, 38.5f), new Vector3(5f, 0, 36.2f),
                              new Vector3(-3f, 0, 41.5f), new Vector3(4.5f, 0, 41.8f) };
            for (int i = 0; i < aud.Length; i++)
                list.Add(CreateFire(group, prefab, "Auditorio", new Vector3(aud[i].x, f4, aud[i].z), i * 1.5f, true));

            // Spread to other spots of the 4th floor
            list.Add(CreateFire(group, prefab, "Lobby 4to piso", new Vector3(-4.5f, f4, 31f), 14f, false));
            var lab = FrontmostRoom(content, 4, "Room_LAB");
            if (lab.HasValue) list.Add(CreateFire(group, prefab, "Laboratorio 4to piso", new Vector3(lab.Value.x, f4, lab.Value.z), 22f, false));

            // ... and to the 3rd floor (under the auditorium)
            list.Add(CreateFire(group, prefab, "Lobby 3er piso", new Vector3(-2.5f, f3, 36.5f), 28f, false));
            var room3 = FrontmostRoom(content, 3, "Room_");
            if (room3.HasValue) list.Add(CreateFire(group, prefab, "Aula 3er piso", new Vector3(room3.Value.x, f3, room3.Value.z), 36f, false));

            return list;
        }

        private static DrillFirePoint CreateFire(Transform parent, GameObject prefab, string zone, Vector3 floorPos, float delay, bool large)
        {
            // Land on whatever is there (floor, seats, desks)
            Vector3 pos = floorPos;
            if (Physics.Raycast(floorPos + Vector3.up * 2.2f, Vector3.down, out var hit, 2.6f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                pos = hit.point;

            var go = new GameObject($"Fuego_{zone.Replace(' ', '_')}_{parent.childCount + 1}");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            GameObject visual = null;
            if (prefab != null)
            {
                visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab, go.transform);
                visual.name = "FireFX";
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localScale = Vector3.one * (large ? 1.5f : 0.85f);
                visual.SetActive(false);
            }

            var lightGo = new GameObject("FireLight");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, large ? 1.2f : 0.7f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.48f, 0.12f);
            light.range = large ? 8f : 4.5f;
            light.intensity = large ? 4f : 2.5f;
            light.shadows = LightShadows.None;
            light.enabled = false;

            var fp = go.AddComponent<DrillFirePoint>();
            fp.Configure(zone, delay, large, visual, light);
            return fp;
        }

        /// <summary>Centre (world) of the room of a floor that is closest to the front (auditorium side).</summary>
        private static Vector3? FrontmostRoom(Transform content, int floor, string prefix)
        {
            var floorRoot = content.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Floor_" + floor);
            if (floorRoot == null) return null;
            Vector3? best = null;
            foreach (Transform room in floorRoot)
            {
                if (!room.name.StartsWith(prefix)) continue;
                var rs = room.GetComponentsInChildren<Renderer>(true);
                if (rs.Length == 0) continue;
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                if (!best.HasValue || b.center.z > best.Value.z) best = b.center;
            }
            return best;
        }

        // ── Alarm push buttons ──

        private static int CreateAlarmButtons(Transform root, StringBuilder report)
        {
            var group = new GameObject("AlarmButtons").transform;
            group.SetParent(root, false);
            var red = SaveMat("AlarmRed", new Color(0.78f, 0.05f, 0.04f), new Color(0.35f, 0.0f, 0.0f));
            var knobMat = SaveMat("AlarmKnob", new Color(0.95f, 0.92f, 0.88f), Color.black);
            var signMat = SaveSignMat("AlarmSign", "ALARMA", new Color(0.75f, 0.04f, 0.04f), Color.white);
            int count = 0;

            for (int f = 1; f <= 4; f++)
            {
                float y = f * FloorHeight + 1.35f;
                bool placed = false;
                foreach (float z in new[] { 25.5f, 24.5f, 26.5f, 23.5f, 22.5f, 21.5f, 27.5f })
                {
                    foreach (var dir in new[] { Vector3.left, Vector3.right })
                    {
                        var from = new Vector3(0.1f, y, z);
                        if (!Physics.Raycast(from, dir, out var hit, 3f, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                        if (hit.distance < 1.2f || Mathf.Abs(hit.normal.y) > 0.2f) continue;
                        if (hit.collider.GetComponentInParent<DoorController>() != null) continue;
                        if (hit.collider.GetComponentInParent<IInteractable>() != null) continue;
                        CreateButton(group, f, hit.point, hit.normal, red, knobMat, signMat);
                        placed = true;
                        count++;
                        break;
                    }
                    if (placed) break;
                }
                if (!placed) report.Append($"[sin pared para pulsador F{f}] ");
            }
            return count;
        }

        private static void CreateButton(Transform parent, int floor, Vector3 wallPoint, Vector3 normal,
            Material red, Material knobMat, Material signMat)
        {
            var go = new GameObject($"PulsadorAlarma_F{floor}");
            go.transform.SetParent(parent, false);
            go.transform.position = wallPoint;
            go.transform.rotation = Quaternion.LookRotation(-normal); // +Z into the wall, -Z faces the corridor

            var housing = Box(go.transform, "Caja", new Vector3(0f, 0f, -0.03f), new Vector3(0.14f, 0.17f, 0.06f), red);
            var glass = Box(go.transform, "Placa", new Vector3(0f, 0f, -0.062f), new Vector3(0.10f, 0.10f, 0.004f), knobMat);
            var knob = Box(go.transform, "Boton", new Vector3(0f, 0f, -0.07f), new Vector3(0.045f, 0.045f, 0.014f), red);

            var sign = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sign.name = "Letrero";
            Object.DestroyImmediate(sign.GetComponent<Collider>());
            sign.transform.SetParent(go.transform, false);
            sign.transform.localPosition = new Vector3(0f, 0.19f, -0.004f);
            sign.transform.localScale = new Vector3(0.34f, 0.085f, 1f);
            sign.GetComponent<MeshRenderer>().sharedMaterial = signMat;

            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.06f, -0.04f);
            col.size = new Vector3(0.36f, 0.42f, 0.08f);

            go.AddComponent<AlarmPushButton>().Configure(floor, knob.transform);
        }

        // ── Assembly point ──

        private static AssemblyPoint CreateAssemblyPoint(Transform root, Vector3 center)
        {
            var go = new GameObject("PuntoDeEncuentro");
            go.transform.SetParent(root, false);
            go.transform.position = center;
            var ap = go.AddComponent<AssemblyPoint>();
            ap.Configure(new Vector3(12f, 6f, 16f), 4.5f);

            // Green circle painted on the ground
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Marca_Suelo";
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.transform.SetParent(go.transform, false);
            disc.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            disc.transform.localScale = new Vector3(9f, 0.01f, 9f);
            disc.GetComponent<MeshRenderer>().sharedMaterial = SaveMat("AssemblyGreen", new Color(0.10f, 0.62f, 0.25f), new Color(0.02f, 0.12f, 0.04f));

            // Sign post at the edge of the area
            var post = new GameObject("Letrero_PuntoEncuentro").transform;
            post.SetParent(go.transform, false);
            post.localPosition = new Vector3(0f, 0f, 8.6f);
            post.rotation = Quaternion.Euler(0f, 180f, 0f);
            var metal = SaveMat("SignPost", new Color(0.55f, 0.57f, 0.6f), Color.black);
            Box(post, "Poste", new Vector3(0f, 1.2f, 0f), new Vector3(0.08f, 2.4f, 0.08f), metal);
            Box(post, "Placa", new Vector3(0f, 2.55f, 0f), new Vector3(1.9f, 0.62f, 0.05f), metal);
            var signMat = SaveSignMat("AssemblySign", "PUNTO DE ENCUENTRO", new Color(0.08f, 0.55f, 0.22f), Color.white);
            foreach (float side in new[] { -1f, 1f })
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "Texto";
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(post, false);
                q.transform.localPosition = new Vector3(0f, 2.55f, side * 0.03f);
                q.transform.localRotation = side < 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
                q.transform.localScale = new Vector3(1.84f, 0.56f, 1f);
                q.GetComponent<MeshRenderer>().sharedMaterial = signMat;
            }
            return ap;
        }

        // ── Helpers ──

        internal static Vector3 OnNav(Vector3 p)
        {
            return NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas) ? hit.position : p;
        }

        private static Transform Marker(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go.transform;
        }

        internal static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            Object.DestroyImmediate(b.GetComponent<Collider>());
            b.transform.SetParent(parent, false);
            b.transform.localPosition = localPos;
            b.transform.localScale = size;
            b.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return b;
        }

        internal static Material SaveMat(string name, Color baseColor, Color emission)
        {
            string path = $"{GenDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", 0.45f);
            if (emission.maxColorComponent > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        internal static Material SaveSignMat(string name, string text, Color bg, Color fg)
        {
            string texPath = $"{GenDir}/{name}.png";
            var gen = new SignageTextureGenerator(new Dictionary<string, Texture2D>());
            var tex = gen.GetSignTexture(name, text, bg, fg);
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(texPath);
            var imported = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            string path = $"{GenDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", imported);
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
