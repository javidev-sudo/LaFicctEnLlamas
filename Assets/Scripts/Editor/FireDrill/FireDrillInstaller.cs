using System.Collections.Generic;
using System.Linq;
using System.Text;
using FicctModulo236.Interaction;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Installs the fire drill into the OPEN scene (never regenerates it). Everything lives under a root
    /// "FireDrill" object, so re-running replaces only that group. Undoable; the user saves with Ctrl+S.
    /// Phase 1: NavMesh bake + people wandering on every floor.
    /// </summary>
    public static class FireDrillInstaller
    {
        public const string RootName = "FireDrill";
        private const string NavMeshAssetPath = "Assets/Scenes/Modulo236_FICCT/NavMesh-FireDrill.asset";
        internal const string ArmaturePrefabPath = "Assets/Starter Assets/Runtime/ThirdPersonController/Prefabs/PlayerArmature.prefab";
        private const float FloorHeight = 3.7f;
        private const int FloorCount = 5;

        // People per floor (PB, 1..4) = 22
        private static readonly int[] PeoplePerFloor = { 5, 4, 4, 4, 5 };

        private static readonly string[] Names =
        {
            "Ana", "Luis", "Carla", "Diego", "Sofía", "Jorge", "Valeria", "Marco", "Daniela", "Pablo", "Lucía",
            "Andrés", "Camila", "Rodrigo", "Paola", "Fernando", "Gabriela", "Mateo", "Natalia", "Sergio", "Mariana", "Iván"
        };

        private static readonly Color[] Clothes =
        {
            new Color(0.85f, 0.25f, 0.25f), new Color(0.25f, 0.45f, 0.85f), new Color(0.25f, 0.70f, 0.35f),
            new Color(0.95f, 0.75f, 0.20f), new Color(0.60f, 0.35f, 0.75f), new Color(0.95f, 0.55f, 0.20f),
            new Color(0.20f, 0.70f, 0.75f), new Color(0.90f, 0.90f, 0.90f), new Color(0.35f, 0.35f, 0.38f),
            new Color(0.75f, 0.50f, 0.35f)
        };

        [MenuItem("FICCT/Simulacro/Instalar simulacro de incendio (escena abierta)")]
        public static void InstallMenu()
        {
            if (!EditorUtility.DisplayDialog("Simulacro de incendio",
                    "Se agregará el grupo 'FireDrill' a la escena abierta: NavMesh, 22 personas, fuego en el auditorio del 4to piso, " +
                    "pulsadores de alarma (pisos 1-4), salidas, punto de encuentro, HUD y resultados.\n\n" +
                    "No se regenera la escena ni se tocan tus cambios. Si ya existe 'FireDrill', se reemplaza. Se puede deshacer con Ctrl+Z.",
                    "Instalar", "Cancelar"))
                return;
            Debug.Log("[FICCT][Simulacro] " + Install());
        }

        public static string Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return "ERROR: sal del modo Play antes de instalar el simulacro (los cambios en Play se pierden).";

            var report = new StringBuilder();
            var scene = EditorSceneManager.GetActiveScene();
            Transform content = FindInScene(scene, "Modulo236_CampusContent");
            Transform interior = content != null ? content.Find("InteriorBuilding") : null;
            Transform site = content != null ? content.Find("CampusSite") : null;
            if (interior == null) return "ERROR: no encontré Modulo236_CampusContent/InteriorBuilding";

            Undo.SetCurrentGroupName("Instalar simulacro de incendio");
            int group = Undo.GetCurrentGroup();

            // Replace an earlier install
            // (also leftover copies such as "FireDrill (1)" from a duplicate or a recovered scene)
            foreach (var old in scene.GetRootGameObjects().Where(g => g.name == RootName || g.name.StartsWith(RootName + " (")))
                Undo.DestroyObjectImmediate(old);

            ConfigureHumanAgent();
            ExcludeFromNavMesh(scene);

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Crear FireDrill");
            root.AddComponent<FireDrillBootstrap>();

            // ── Rear metal fire escape (before the bake so the NavMesh includes it) ──
            report.Append(FireEscapeBuilder.Build(root.transform, content));
            // ── Dean's office, 3rd floor front-left (before the bake) ──
            report.Append(FireDrillDeanOffice.Build(root.transform, content));
            Physics.SyncTransforms();

            // ── NavMesh ──
            Bounds area = WorldBounds(interior);
            if (site != null) area.Encapsulate(WorldBounds(site));
            area.min = new Vector3(area.min.x - 1f, -2f, area.min.z - 1f);
            area.max = new Vector3(area.max.x + 1f, FloorCount * FloorHeight + 4f, area.max.z + 1f);

            var surface = root.AddComponent<NavMeshSurface>();
            surface.agentTypeID = 0;
            surface.collectObjects = CollectObjects.Volume;
            surface.center = area.center;
            surface.size = area.size;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~((1 << 2) | (1 << 5)); // skip Ignore Raycast (triggers) and UI
            surface.BuildNavMesh();
            if (surface.navMeshData == null) return "ERROR: el NavMesh no se generó";
            AssetDatabase.DeleteAsset(NavMeshAssetPath);
            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshAssetPath);
            report.Append($"NavMesh horneado ({area.size.x:F0}x{area.size.z:F0} m). ");

            // ── Waypoints per floor ──
            var wpRoot = new GameObject("Waypoints");
            wpRoot.transform.SetParent(root.transform, false);
            var floors = new FloorWaypoints[FloorCount];
            Bounds building = WorldBounds(interior);
            for (int f = 0; f < FloorCount; f++)
            {
                float floorY = content.TransformPoint(new Vector3(0f, f * FloorHeight, 0f)).y;
                var pts = CollectFloorPoints(content, building, floorY, f);
                var go = new GameObject($"Waypoints_F{f}");
                go.transform.SetParent(wpRoot.transform, false);
                floors[f] = go.AddComponent<FloorWaypoints>();
                floors[f].Configure(f, pts);
                report.Append($"F{f}:{pts.Count}pts ");
            }

            // ── People ──
            var armature = AssetDatabase.LoadAssetAtPath<GameObject>(ArmaturePrefabPath);
            if (armature == null) return "ERROR: no encontré " + ArmaturePrefabPath;
            var peopleRoot = new GameObject("People");
            peopleRoot.transform.SetParent(root.transform, false);
            var rng = new System.Random(236);
            int idx = 0;
            for (int f = 0; f < FloorCount; f++)
            {
                var pts = floors[f].Points.ToList();
                if (pts.Count == 0) continue;
                var used = new List<Vector3>();
                for (int i = 0; i < PeoplePerFloor[f]; i++)
                {
                    Vector3 spawn = PickSpread(pts, used, rng);
                    used.Add(spawn);
                    float speed = Mathf.Lerp(0.9f, 1.8f, (float)rng.NextDouble());
                    var pauses = new Vector2(1.5f + (float)rng.NextDouble() * 2f, 5f + (float)rng.NextDouble() * 5f);
                    var person = CreatePerson(peopleRoot.transform, armature, $"Persona_F{f}_{i + 1}_{Names[idx % Names.Length]}",
                        spawn, (float)rng.NextDouble() * 360f);
                    person.Configure(Names[idx % Names.Length], f, floors[f], speed, pauses,
                        Clothes[idx % Clothes.Length], NpcPerson.NpcState.Wander);
                    float runSpeed = Mathf.Lerp(1.8f, 3.4f, (float)rng.NextDouble());
                    float reaction = Mathf.Lerp(0.3f, 6f, (float)rng.NextDouble());
                    person.ConfigureEvacuation(runSpeed, reaction, idx % 3 == 0);
                    idx++;
                }
            }
            report.Append($"| {idx} personas. ");

            // ── Phase 2: drill flow ──
            report.Append(FireDrillPhase2.Install(root.transform, content, scene));
            FireEscapeBuilder.RegisterExit(root.transform);

            // ── Phase 3: rescues, disoriented person, extra missions ──
            report.Append(" ").Append(FireDrillPhase3.Install(root.transform, content));

            // ── Staff (dean, vice-dean, secretary, teacher, assistant): warned by the player with E ──
            report.Append(" ").Append(FireDrillDeanOffice.CreateStaff(root.transform, content));

            // ── Phase 4: fire spread, windows, smoke, extinguishers ──
            report.Append(" ").Append(FireDrillPhase4.Install(root.transform, content));

            // ── Phase 5: blocked route (main stair collapse, NavMeshObstacle carve) ──
            report.Append(" ").Append(FireDrillPhase5.Install(root.transform));

            // ── Phase 6: Shader Graph exit signs + emergency lighting ──
            report.Append(" ").Append(FireDrillPhase6.Install(root.transform));

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = root;
            return report.ToString();
        }

        // ── NavMesh helpers ──

        /// <summary>Person-sized agent so people fit through classroom doors and climb the stair ramps.</summary>
        private static void ConfigureHumanAgent()
        {
            var settingsAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset").FirstOrDefault();
            if (settingsAsset == null) return;
            var so = new SerializedObject(settingsAsset);
            var s = so.FindProperty("m_Settings").GetArrayElementAtIndex(0);
            s.FindPropertyRelative("agentRadius").floatValue = 0.28f;
            s.FindPropertyRelative("agentHeight").floatValue = 1.8f;
            s.FindPropertyRelative("agentClimb").floatValue = 0.4f;
            s.FindPropertyRelative("agentSlope").floatValue = 45f;
            s.FindPropertyRelative("minRegionArea").floatValue = 1f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Door leaves (opened at runtime) and the player must not cut holes in the NavMesh.</summary>
        private static void ExcludeFromNavMesh(UnityEngine.SceneManagement.Scene scene)
        {
            var targets = new List<GameObject>();
            foreach (var door in Object.FindObjectsByType<DoorController>(FindObjectsInactive.Include)) targets.Add(door.gameObject);
            foreach (var cc in Object.FindObjectsByType<CharacterController>(FindObjectsInactive.Include)) targets.Add(cc.gameObject);
            foreach (var go in targets)
            {
                if (go.scene != scene) continue;
                if (!go.TryGetComponent<NavMeshModifier>(out var mod)) mod = Undo.AddComponent<NavMeshModifier>(go);
                mod.ignoreFromBuild = true;
            }
        }

        private static List<Vector3> CollectFloorPoints(Transform content, Bounds building, float floorY, int floor)
        {
            // Reference spot next to the main stair on every floor: points must be reachable from it
            Vector3 reference = content.TransformPoint(new Vector3(-1.8f, floor * FloorHeight, 9.9f));
            bool hasRef = NavMesh.SamplePosition(reference + Vector3.up * 0.4f, out var refHit, 1.5f, NavMesh.AllAreas)
                          && Mathf.Abs(refHit.position.y - floorY) < 0.4f;

            var candidates = new List<Vector3>();
            var path = new NavMeshPath();
            const float step = 1.6f;
            for (float x = building.min.x + 0.8f; x < building.max.x; x += step)
            for (float z = building.min.z + 0.8f; z < building.max.z; z += step)
            {
                var p = new Vector3(x, floorY + 0.4f, z);
                if (!NavMesh.SamplePosition(p, out var hit, 0.6f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(hit.position.y - floorY) > 0.25f) continue;
                if (new Vector2(hit.position.x - x, hit.position.z - z).magnitude > 0.5f) continue;
                if (hasRef)
                {
                    if (!NavMesh.CalculatePath(refHit.position, hit.position, NavMesh.AllAreas, path)) continue;
                    if (path.status != NavMeshPathStatus.PathComplete) continue;
                }
                candidates.Add(hit.position);
            }

            // Thin out: keep well-spread spots (corridor + inside rooms)
            var rng = new System.Random(100 + floor);
            var shuffled = candidates.OrderBy(_ => rng.Next()).ToList();
            var result = new List<Vector3>();
            foreach (var c in shuffled)
            {
                if (result.All(r => (r - c).sqrMagnitude > 3.2f * 3.2f)) result.Add(c);
                if (result.Count >= 40) break;
            }
            return result;
        }

        private static Vector3 PickSpread(List<Vector3> pts, List<Vector3> used, System.Random rng)
        {
            for (int t = 0; t < 30; t++)
            {
                var p = pts[rng.Next(pts.Count)];
                if (used.All(u => (u - p).sqrMagnitude > 9f)) return p;
            }
            return pts[rng.Next(pts.Count)];
        }

        // ── People ──

        internal static NpcPerson CreatePerson(Transform parent, GameObject armature, string name, Vector3 pos, float yaw)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

            var body = (GameObject)PrefabUtility.InstantiatePrefab(armature);
            body.name = "Body";
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            StripPlayerComponents(body);
            body.AddComponent<NpcAnimationEvents>();
            var cam = body.transform.Find("PlayerCameraRoot");
            if (cam != null) Object.DestroyImmediate(cam.gameObject);

            var agent = go.AddComponent<NavMeshAgent>();
            agent.agentTypeID = 0;
            agent.radius = 0.28f;
            agent.height = 1.8f;
            agent.stoppingDistance = 0.3f;
            agent.angularSpeed = 420f;
            agent.acceleration = 8f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
            agent.avoidancePriority = 30 + Mathf.Abs(name.GetHashCode()) % 40;

            var col = go.AddComponent<CapsuleCollider>();
            col.radius = 0.28f;
            col.height = 1.8f;
            col.center = new Vector3(0f, 0.9f, 0f);

            return go.AddComponent<NpcPerson>();
        }

        private static void StripPlayerComponents(GameObject body)
        {
            var tpc = body.GetComponent<StarterAssets.ThirdPersonController>(); if (tpc != null) Object.DestroyImmediate(tpc);
            var pi = body.GetComponent<UnityEngine.InputSystem.PlayerInput>(); if (pi != null) Object.DestroyImmediate(pi);
            var push = body.GetComponent<StarterAssets.BasicRigidBodyPush>(); if (push != null) Object.DestroyImmediate(push);
            var sai = body.GetComponent<StarterAssets.StarterAssetsInputs>(); if (sai != null) Object.DestroyImmediate(sai);
            var cc = body.GetComponent<CharacterController>(); if (cc != null) Object.DestroyImmediate(cc);
        }

        // ── Generic helpers ──

        private static Bounds WorldBounds(Transform t)
        {
            var renderers = t.GetComponentsInChildren<Renderer>(true)
                .Where(r => !(r is ParticleSystemRenderer) && !(r is TrailRenderer) && !(r is LineRenderer)).ToArray();
            if (renderers.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        private static Transform FindInScene(UnityEngine.SceneManagement.Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == name) return root.transform;
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t;
            }
            return null;
        }
    }
}
