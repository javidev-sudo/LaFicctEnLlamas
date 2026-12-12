using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Non-destructive cleanup tools that edit the OPEN scene in place (never regenerate it).
    /// Changes are undoable (Ctrl+Z) and are not saved until you save the scene yourself.
    /// </summary>
    public static class FicctSceneCleanupTools
    {
        private static readonly string[] VehicleNamePrefixes =
        {
            "Campus_ElectricTruck",
            "Vehicle_Car_",
            "Vehicle_SUV_",
            "Vehicle_TouringMotorcycle"
        };

        [MenuItem("FICCT/Limpieza/Quitar vehículos de la escena abierta")]
        public static void RemoveVehiclesFromOpenScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var toDelete = new List<GameObject>();

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (IsVehicleName(t.name) && !HasVehicleAncestor(t))
                        toDelete.Add(t.gameObject);
                }
            }

            if (toDelete.Count == 0)
            {
                EditorUtility.DisplayDialog("Quitar vehículos", "No se encontraron vehículos en la escena abierta.", "OK");
                return;
            }

            if (!EditorUtility.DisplayDialog("Quitar vehículos",
                    $"Se quitarán {toDelete.Count} vehículo(s) de la escena abierta.\n\n" +
                    "Solo se borran esos objetos; el resto de la escena no se toca.\n" +
                    "Puedes deshacer con Ctrl+Z. Recuerda guardar la escena (Ctrl+S) después.",
                    "Quitar", "Cancelar"))
                return;

            Undo.SetCurrentGroupName("Quitar vehículos");
            foreach (var go in toDelete)
            {
                if (go != null) Undo.DestroyObjectImmediate(go);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[FICCT] Quitados {toDelete.Count} vehículo(s) de la escena '{scene.name}'. Guarda la escena para conservar el cambio.");
        }

        private const string CompactGroundMeshPath = "Assets/Generated/Meshes/CampusBaseGround_Compact.asset";

        [MenuItem("FICCT/Limpieza/Quitar árboles y achicar entorno")]
        public static void TrimTerrainToBuildingSurroundings()
        {
            var scene = EditorSceneManager.GetActiveScene();
            Transform content = FindInScene(scene, "Modulo236_CampusContent");
            Transform site = content != null ? content.Find("CampusSite") : null;
            if (content == null || site == null)
            {
                EditorUtility.DisplayDialog("Recortar terreno",
                    "No encontré 'Modulo236_CampusContent/CampusSite' en la escena abierta.\nAbre la escena Modulo236_FICCT.", "OK");
                return;
            }

            var farObjects = new List<GameObject>();
            foreach (var name in new[] { "MappedCampusEnvironment", "ElCurichi_WaterVolume" })
            {
                Transform t = FindInScene(scene, name);
                if (t != null) farObjects.Add(t.gameObject);
            }

            // Far site pieces that make the surroundings large (roads, west garden, futsal court)
            var farSiteNames = new HashSet<string>
            {
                "WestGardenLawn", "StreetDrainDitch", "FrontYellowCurb", "FrontCampusRoad",
                "EastCampusRoad", "EastRoadCurb", "FutsalCourtSurface",
                "FenceCable_Top", "FenceCable_Mid", "FenceCable_Bot"
            };

            // Trees (procedural or prefab instances) and the grass tufts planted at their roots
            var treeRoots = new List<Vector3>();
            int treeCount = 0;
            foreach (var t in site.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                // Only palms are removed; campus shade trees are kept
                bool isTree = n.StartsWith("RoyalPalmTree") || n.StartsWith("PalmPlanter");
                bool isFar = farSiteNames.Contains(n) || n.StartsWith("FencePole_");
                bool isWestGrassField = n == "GrassField" && t.localPosition.x < -30f;
                if ((isTree || isFar || isWestGrassField) && !HasAncestorIn(t, farObjects))
                {
                    farObjects.Add(t.gameObject);
                    if (isTree) { treeRoots.Add(t.position); treeCount++; }
                }
            }
            foreach (var t in site.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("GrassTuft") || HasAncestorIn(t, farObjects)) continue;
                foreach (var root in treeRoots)
                {
                    Vector3 d = t.position - root; d.y = 0f;
                    if (d.sqrMagnitude < 1.6f * 1.6f) { farObjects.Add(t.gameObject); break; }
                }
            }

            Transform oldGround = FindInScene(scene, "CampusBaseGround");

            if (!EditorUtility.DisplayDialog("Achicar entorno",
                    "Se hará lo siguiente en la escena ABIERTA (sin regenerarla):\n\n" +
                    $"• Quitar {treeCount} palmera(s) y el pasto de sus raíces (los árboles de sombra se quedan).\n" +
                    "• Quitar lo lejano: campus mapeado, laguna, calles, pasto del jardín oeste y cancha de futsal.\n" +
                    "• Ajustar el césped base para que solo cubra el edificio y su entorno cercano.\n\n" +
                    "Tus otros cambios en la escena no se tocan. Se puede deshacer con Ctrl+Z.",
                    "Aplicar", "Cancelar"))
                return;

            Undo.SetCurrentGroupName("Recortar terreno");
            int group = Undo.GetCurrentGroup();

            foreach (var go in farObjects)
                Undo.DestroyObjectImmediate(go);

            Material grass = null;
            if (oldGround != null)
            {
                if (oldGround.TryGetComponent(out MeshRenderer oldRenderer)) grass = oldRenderer.sharedMaterial;
                Undo.DestroyObjectImmediate(oldGround.gameObject);
            }
            if (grass == null) grass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/Materials/GrassGreen.mat");

            if (!FicctModulo236.Architecture.CampusSiteBuilder.TryGetLocalFootprint(site, content,
                    out float minX, out float maxX, out float minZ, out float maxZ))
            {
                Debug.LogWarning("[FICCT] No se pudo calcular el contorno del entorno; no se creó el césped base.");
                return;
            }

            float m = FicctModulo236.Architecture.CampusSiteBuilder.CompactGroundMargin;
            var ground = new GameObject("CampusBaseGround");
            ground.transform.SetParent(site, false);
            Mesh mesh = FicctModulo236.Architecture.CampusSiteBuilder.ApplyFlatGround(ground,
                minX - m, maxX + m, minZ - m, maxZ + m,
                FicctModulo236.Architecture.CampusSiteBuilder.BaseGroundY, grass);

            // Persist the mesh as an asset so it survives saving/reloading the scene
            System.IO.Directory.CreateDirectory("Assets/Generated/Meshes");
            AssetDatabase.DeleteAsset(CompactGroundMeshPath);
            AssetDatabase.CreateAsset(mesh, CompactGroundMeshPath);
            AssetDatabase.SaveAssets();

            Undo.RegisterCreatedObjectUndo(ground, "Crear césped base compacto");
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);

            Debug.Log($"[FICCT] Terreno recortado a {(maxX - minX + 2 * m):0} x {(maxZ - minZ + 2 * m):0} m. Guarda la escena (Ctrl+S) para conservar el cambio.");
        }

        [MenuItem("FICCT/Limpieza/Restaurar árboles de sombra")]
        public static void RestoreShadeTrees() => RestoreShadeTrees(true);

        /// <summary>Same as the menu, optionally without the confirmation dialog (for automation).</summary>
        public static int RestoreShadeTrees(bool confirm)
        {
            var scene = EditorSceneManager.GetActiveScene();
            Transform content = FindInScene(scene, "Modulo236_CampusContent");
            Transform site = content != null ? content.Find("CampusSite") : null;
            if (site == null)
            {
                EditorUtility.DisplayDialog("Restaurar árboles de sombra",
                    "No encontré 'Modulo236_CampusContent/CampusSite' en la escena abierta.\nAbre la escena Modulo236_FICCT.", "OK");
                return 0;
            }

            Transform flora = site.Find("TreesAndShade");
            var oldTrees = new List<GameObject>();
            foreach (var t in site.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("CampusShadeTree")) oldTrees.Add(t.gameObject);
            }

            if (confirm && !EditorUtility.DisplayDialog("Restaurar árboles de sombra",
                    $"Se pondrán {FicctModulo236.Architecture.CampusSiteBuilder.ShadeTreePositions.Length} árboles de sombra en sus lugares originales " +
                    $"(reemplazando {oldTrees.Count} árbol(es) roto(s) o existente(s)).\n\n" +
                    "El resto de la escena no se toca. Se puede deshacer con Ctrl+Z.",
                    "Restaurar", "Cancelar"))
                return 0;

            Undo.SetCurrentGroupName("Restaurar árboles de sombra");
            int group = Undo.GetCurrentGroup();

            foreach (var go in oldTrees)
                Undo.DestroyObjectImmediate(go);

            if (flora == null)
            {
                flora = new GameObject("TreesAndShade").transform;
                flora.SetParent(site, false);
                Undo.RegisterCreatedObjectUndo(flora.gameObject, "Crear TreesAndShade");
            }

            var builder = new FicctModulo236.Architecture.CampusFoliageBuilder(new FicctModulo236.Architecture.MaterialLibrary());
            var positions = FicctModulo236.Architecture.CampusSiteBuilder.ShadeTreePositions;
            var heights = FicctModulo236.Architecture.CampusSiteBuilder.ShadeTreeHeights;
            var radii = FicctModulo236.Architecture.CampusSiteBuilder.ShadeTreeCrownRadii;
            var matCache = new Dictionary<string, Material>();

            for (int i = 0; i < positions.Length; i++)
            {
                GameObject tree = builder.BuildCampusShadeTree(flora, positions[i], heights[i], radii[i]);

                // Save the generated bark/leaf meshes as assets so they survive saving/reloading the scene
                System.IO.Directory.CreateDirectory("Assets/Generated/Meshes/Trees");
                foreach (var mf in tree.GetComponentsInChildren<MeshFilter>(true))
                {
                    Mesh mesh = mf.sharedMesh;
                    if (mesh == null || AssetDatabase.Contains(mesh)) continue;
                    string meshPath = $"Assets/Generated/Meshes/Trees/{mesh.name}.asset";
                    AssetDatabase.DeleteAsset(meshPath);
                    AssetDatabase.CreateAsset(mesh, meshPath);
                }

                // Use the saved project materials so the trees survive saving/reloading the scene
                foreach (var r in tree.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Material m = r.sharedMaterial;
                    if (m == null) continue;
                    if (!matCache.TryGetValue(m.name, out Material asset))
                    {
                        asset = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Generated/Materials/{m.name}.mat");
                        matCache[m.name] = asset;
                    }
                    if (asset != null) r.sharedMaterial = asset;
                }

                Undo.RegisterCreatedObjectUndo(tree, "Crear árbol de sombra");
            }

            AssetDatabase.SaveAssets();
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            if (flora.childCount > 0) Selection.activeGameObject = flora.Find("CampusShadeTree")?.gameObject;
            Debug.Log($"[FICCT] Restaurados {positions.Length} árboles de sombra. Guarda la escena (Ctrl+S) para conservar el cambio.");
            return positions.Length;
        }

        private static readonly System.Text.RegularExpressions.Regex GeneratedElevatorPart =
            new System.Text.RegularExpressions.Regex(
                @"^(Shaft\w*|Elevator_\d+|CoreGap\w*|CoreSkirting\w*|Cab|ShaftPortal_F\d+|CallPanel_F\d+|CallPlate_F\d+|CareSign_F\d+|BienestarSign)$");

        [MenuItem("FICCT/Limpieza/Reconstruir ascensores (simétricos)")]
        public static void RebuildElevatorsMenu() => RebuildElevators(true);

        /// <summary>
        /// Replaces the ElevatorCore of the open scene with a freshly built, symmetric one.
        /// Keeps the existing text signs and any object the user added by hand inside the core.
        /// </summary>
        public static int RebuildElevators(bool confirm)
        {
            var scene = EditorSceneManager.GetActiveScene();
            Transform oldCore = FindInScene(scene, "ElevatorCore");
            if (oldCore == null)
            {
                if (confirm) EditorUtility.DisplayDialog("Reconstruir ascensores", "No encontré 'ElevatorCore' en la escena abierta.", "OK");
                return 0;
            }
            if (confirm && !EditorUtility.DisplayDialog("Reconstruir ascensores",
                    "Se reemplazará solo el núcleo de ascensores (ElevatorCore) por uno simétrico.\n" +
                    "Se conservan los letreros y cualquier objeto que hayas agregado dentro.\n\n" +
                    "El resto de la escena no se toca. Se puede deshacer con Ctrl+Z.",
                    "Reconstruir", "Cancelar"))
                return 0;

            Undo.SetCurrentGroupName("Reconstruir ascensores");
            int group = Undo.GetCurrentGroup();

            Transform parent = oldCore.parent;
            int sibling = oldCore.GetSiblingIndex();

            // Collect what must survive: signs (have generated textures) and user-added objects
            var signs = new List<Transform>();
            var userObjects = new List<Transform>();
            foreach (var t in oldCore.GetComponentsInChildren<Transform>(true))
            {
                if (t == oldCore) continue;
                if (t.name.StartsWith("CareSign_F") || t.name == "BienestarSign") { signs.Add(t); continue; }
                if (HasAncestorIn(t, signs) || HasAncestorIn(t.parent, userObjects)) continue;
                Transform p = t.parent;
                bool parentIsGenerated = p == oldCore || GeneratedElevatorPart.IsMatch(p.name) || p.name.StartsWith("ShaftPortal_F");
                bool isGeneratedChildOfPortalOrCab = p.name == "Cab" || p.name.StartsWith("ShaftPortal_F");
                if (parentIsGenerated && !GeneratedElevatorPart.IsMatch(t.name) && !isGeneratedChildOfPortalOrCab)
                    userObjects.Add(t);
            }

            new FicctModulo236.Architecture.CirculationBuilder(new FicctModulo236.Architecture.MaterialLibrary())
                .BuildElevators(parent, false);
            Transform built = parent.GetChild(parent.childCount - 1);
            Undo.RegisterCreatedObjectUndo(built.gameObject, "Crear ElevatorCore");

            foreach (var s in signs)
            {
                Transform target = built.Find("Elevator_1") ?? built;
                Undo.SetTransformParent(s, target, "Mover letrero");
            }
            foreach (var u in userObjects)
                Undo.SetTransformParent(u, built, "Mover objeto del usuario");

            Undo.DestroyObjectImmediate(oldCore.gameObject);
            built.SetSiblingIndex(sibling);

            // Use the saved project materials so the result survives saving/reloading the scene
            var matCache = new Dictionary<string, Material>();
            foreach (var r in built.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name.StartsWith("CareSign_F") || r.name == "BienestarSign" || HasAncestorIn(r.transform, signs)) continue;
                Material m = r.sharedMaterial;
                if (m == null || AssetDatabase.Contains(m)) continue;
                if (!matCache.TryGetValue(m.name, out Material asset))
                    matCache[m.name] = asset = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Generated/Materials/{m.name}.mat");
                if (asset != null) r.sharedMaterial = asset;
            }

            FicctModulo236.Interaction.SceneGameplayBinder.BindElevators(built.gameObject);

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = built.gameObject;
            Debug.Log($"[FICCT] Ascensores reconstruidos (simétricos). Letreros conservados: {signs.Count}, objetos tuyos conservados: {userObjects.Count}. Guarda con Ctrl+S.");
            return built.childCount;
        }

        private static bool HasAncestorIn(Transform t, List<Transform> set)
        {
            for (var p = t; p != null; p = p.parent)
                if (set.Contains(p)) return true;
            return false;
        }

        private static bool HasAncestorIn(Transform t, List<GameObject> set)
        {
            for (var p = t; p != null; p = p.parent)
            {
                if (set.Contains(p.gameObject)) return true;
            }
            return false;
        }

        private static Transform FindInScene(UnityEngine.SceneManagement.Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == name) return root.transform;
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == name) return t;
                }
            }
            return null;
        }

        private static bool IsVehicleName(string name)
        {
            foreach (var prefix in VehicleNamePrefixes)
            {
                if (name.StartsWith(prefix)) return true;
            }
            return false;
        }

        private static bool HasVehicleAncestor(Transform t)
        {
            for (var p = t.parent; p != null; p = p.parent)
            {
                if (IsVehicleName(p.name)) return true;
            }
            return false;
        }
    }
}
