using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using FicctModulo236.Architecture;
using FicctModulo236.Interaction;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Automated regression tests for critical architectural seams:
    /// 1. Anchor-to-gameplay binding (SceneGameplayBinder)
    /// 2. Polymorphic interaction dispatch (IInteractable & PlayerInteraction)
    /// 3. Player control behavior (Locomotion, View clamping)
    /// </summary>
    public static class FicctArchitecturalSeamTests
    {
        [MenuItem("FICCT/Run Architectural Seam Tests (P3)")]
        public static void RunAllSeamTests()
        {
            bool hadEventSystem = UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() != null;
            try
            {
                Debug.Log("[SEAM-TEST] === Starting Automated Architectural Seam Verification ===");

                // Seam 1: Anchor to gameplay binding
                TestDoorAnchorBinding();
                TestElevatorAnchorBinding();

                // Seam 2: Interactable dispatch
                TestPolymorphicInteractableDispatch();
                TestPlayerInteractionTriggerDecoupling();

                // Seam 3: Control behavior
                TestPlayerLocomotionPhysicsSeam();
                TestPlayerViewPitchClampSeam();
                TestCanvasHudMigrationSeam();
                TestFirstPersonControllerInputBoundarySeam();
                TestUrpPipelineAndMaterialsSeam();
                TestUrpPostProcessVolumeSeam();
                TestBuiltInFallbackConvertsTransientMaterials();
                TestBuiltInFallbackRejectsUnsupportedBlendWithoutPartialChanges();
                TestTextureThemeSwitcherAndOptionsHudSeam();
                TestPbrFoliageAlphaClipConfiguration();
                TestQuaterniusBathroomCatalogCandidates();
                TestQuaterniusBathroomAccessoryCatalogCandidates();
                TestQuaterniusLibraryBookshelfCatalogCandidate();
                TestQuaterniusLibraryChairCatalogCandidate();
                TestQuaterniusLibrarySofaCatalogCandidates();
                TestQuaterniusIndoorPlantCatalogCandidates();

                Debug.Log("[SEAM-TEST] === ALL ARCHITECTURAL SEAM TESTS PASSED WITH ZERO DEFECTS! ===");
            }
            finally
            {
                DestroyEventSystemIfCreated(hadEventSystem);
            }
        }

        public static void TestQuaterniusBathroomCatalogCandidates()
        {
            const string catalogPath = "Assets/Resources/CampusAssets/CampusAssetCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<CampusAssetCatalog>(catalogPath);
            if (catalog == null)
                throw new Exception("[SEAM FAIL] Quaternius bathroom campus catalog asset was not found.");

            catalog.ValidateCatalog();
            var catalogObject = new SerializedObject(catalog);
            SerializedProperty entries = catalogObject.FindProperty("entries");
            if (entries == null || entries.arraySize < 2)
                throw new Exception("[SEAM FAIL] Quaternius bathroom catalog must contain both verified fixture candidates.");

            var expected = new Dictionary<string, string>
            {
                { "quaternius.ultimate-house-interior.bathroom-sink", "5c845efc13e012e19c45406440058172fb41c54940ca30c0f528764342de52e6" },
                { "quaternius.ultimate-house-interior.bathroom-toilet", "2bcd3d5e4543b904becbbadca78c50c134e0f4a87f85a6182e8e64519f60aac5" }
            };

            var foundBathroomCandidates = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                string assetId = entry.FindPropertyRelative("assetId").stringValue;
                if (!expected.TryGetValue(assetId, out string sourceHash))
                    continue;
                foundBathroomCandidates.Add(assetId);
                if (entry.FindPropertyRelative("status").enumValueIndex != (int)CampusAssetStatus.Candidate)
                    throw new Exception($"[SEAM FAIL] Bathroom candidate '{assetId}' must remain fail-closed as Candidate.");
                if (entry.FindPropertyRelative("category").enumValueIndex != (int)CampusAssetCategory.Bathroom)
                    throw new Exception($"[SEAM FAIL] Bathroom candidate '{assetId}' has the wrong category.");
                if (entry.FindPropertyRelative("licenseId").stringValue != "CC0-1.0" ||
                    entry.FindPropertyRelative("sourceSha256").stringValue != sourceHash)
                    throw new Exception($"[SEAM FAIL] Bathroom candidate '{assetId}' has unverified provenance.");
                if (entry.FindPropertyRelative("sourceUrl").stringValue != "https://quaternius.com/packs/ultimatehomeinterior.html" ||
                    entry.FindPropertyRelative("author").stringValue != "Quaternius")
                    throw new Exception($"[SEAM FAIL] Bathroom candidate '{assetId}' has incorrect source attribution.");

                GameObject prefab = entry.FindPropertyRelative("prefab").objectReferenceValue as GameObject;
                if (prefab == null)
                    throw new Exception($"[SEAM FAIL] Bathroom candidate '{assetId}' has no prefab reference.");

                string prefabPath = AssetDatabase.GetAssetPath(prefab);
                GameObject prefabContents = PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    Transform sourceModel = prefabContents.transform.Find("SourceModel");
                    if (sourceModel == null || (sourceModel.localScale - Vector3.one * 0.5f).sqrMagnitude > 0.0001f)
                        throw new Exception($"[SEAM FAIL] Bathroom candidate '{assetId}' has no declared half-scale source wrapper.");
                    Transform importedModel = sourceModel.Find("ImportedFBX");
                    if (importedModel == null || (importedModel.localScale - Vector3.one * 100f).sqrMagnitude > 0.01f)
                        throw new Exception($"[SEAM FAIL] Bathroom candidate '{assetId}' did not preserve the imported FBX root scale.");
                    Vector3 declaredOffset = entry.FindPropertyRelative("wrapperOffset").vector3Value;
                    if (Vector3.Distance(sourceModel.localPosition, declaredOffset) > 0.001f)
                        throw new Exception($"[SEAM FAIL] Bathroom candidate '{assetId}' wrapper offset differs from its catalog anchor.");

                    Renderer[] renderers = prefabContents.GetComponentsInChildren<Renderer>(true);
                    if (renderers.Length == 0)
                        throw new Exception($"[SEAM FAIL] Bathroom candidate '{assetId}' has no renderers.");
                    Bounds actualBounds = renderers[0].bounds;
                    for (int rendererIndex = 1; rendererIndex < renderers.Length; rendererIndex++)
                        actualBounds.Encapsulate(renderers[rendererIndex].bounds);

                    Vector3 declaredDimensions = entry.FindPropertyRelative("nominalDimensionsMeters").vector3Value;
                    if (Vector3.Distance(actualBounds.size, declaredDimensions) > 0.025f)
                        throw new Exception($"[SEAM FAIL] Bathroom candidate '{assetId}' declares dimensions that differ from prefab bounds.");
                    Vector3 expectedDimensions = assetId.EndsWith("bathroom-sink", StringComparison.Ordinal)
                        ? new Vector3(0.6945f, 0.7235f, 0.4075f)
                        : new Vector3(0.5985f, 0.9505f, 0.8455f);
                    if (Vector3.Distance(actualBounds.size, expectedDimensions) > 0.03f)
                        throw new Exception($"[SEAM FAIL] Bathroom candidate '{assetId}' is not normalized to the measured pack scale.");
                    if (Mathf.Abs(actualBounds.min.y) > 0.01f)
                        throw new Exception($"[SEAM FAIL] Bathroom candidate '{assetId}' does not rest on its base anchor.");

                    bool hasPorcelain = false;
                    bool hasChrome = false;
                    foreach (Renderer renderer in renderers)
                    {
                        foreach (Material material in renderer.sharedMaterials)
                        {
                            if (material == null) continue;
                            hasPorcelain |= material.name == "CeramicWhite";
                            hasChrome |= material.name == "ChromeMetal";
                        }
                    }
                    if (!hasPorcelain || (assetId.EndsWith("bathroom-sink", StringComparison.Ordinal) && !hasChrome))
                        throw new Exception($"[SEAM FAIL] Bathroom candidate '{assetId}' has incomplete porcelain/chrome material assignments.");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(prefabContents);
                }
            }

            if (foundBathroomCandidates.Count != expected.Count)
                throw new Exception("[SEAM FAIL] Quaternius bathroom catalog is missing a verified fixture candidate.");

            Debug.Log("[SEAM-TEST] PASSED: Quaternius bathroom candidates retain CC0 provenance, normalized scale, measured bounds, and fail-closed catalog status.");
        }

        public static void TestQuaterniusLibraryBookshelfCatalogCandidate()
        {
            const string catalogPath = "Assets/Resources/CampusAssets/CampusAssetCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<CampusAssetCatalog>(catalogPath);
            if (catalog == null)
                throw new Exception("[SEAM FAIL] Quaternius library shelf campus catalog asset was not found.");

            catalog.ValidateCatalog();
            var catalogObject = new SerializedObject(catalog);
            SerializedProperty entries = catalogObject.FindProperty("entries");
            if (entries == null || entries.arraySize < 5)
                throw new Exception("[SEAM FAIL] Campus catalog must contain at least five source-verified candidates.");

            SerializedProperty candidate = null;
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("assetId").stringValue == "quaternius.ultimate-house-interior.library-bookshelf")
                {
                    candidate = entry;
                    break;
                }
            }
            if (candidate == null)
                throw new Exception("[SEAM FAIL] Quaternius library shelf candidate was not registered.");

            if (candidate.FindPropertyRelative("status").enumValueIndex != (int)CampusAssetStatus.Candidate ||
                candidate.FindPropertyRelative("category").enumValueIndex != (int)CampusAssetCategory.Furniture)
                throw new Exception("[SEAM FAIL] Quaternius library shelf must remain a fail-closed furniture candidate.");
            if (candidate.FindPropertyRelative("sourceUrl").stringValue != "https://quaternius.com/packs/ultimatehomeinterior.html" ||
                candidate.FindPropertyRelative("author").stringValue != "Quaternius" ||
                candidate.FindPropertyRelative("sourceVersion").stringValue != "Ultimate House Interior Pack - June 2020" ||
                candidate.FindPropertyRelative("sourceFormat").stringValue != "FBX" ||
                candidate.FindPropertyRelative("licenseId").stringValue != "CC0-1.0" ||
                candidate.FindPropertyRelative("sourceSha256").stringValue != "6125bb56f3cb545d82498af9bc3f72d7b98a53b0360b327b99275ea0ce8c0bca")
                throw new Exception("[SEAM FAIL] Quaternius library shelf candidate has incorrect source provenance.");
            if (candidate.FindPropertyRelative("materialProfileId").stringValue != "DarkMetal")
                throw new Exception("[SEAM FAIL] Library shelf must reuse the existing DarkMetal visual profile.");

            bool allowedInLibrary = false;
            SerializedProperty zones = candidate.FindPropertyRelative("zoneIds");
            for (int i = 0; i < zones.arraySize; i++)
                allowedInLibrary |= zones.GetArrayElementAtIndex(i).stringValue == "library";
            SerializedProperty modes = candidate.FindPropertyRelative("allowedPlacementModes");
            if (!allowedInLibrary || modes.arraySize != 1 || modes.GetArrayElementAtIndex(0).enumValueIndex != (int)CampusPlacementMode.FloorProp)
                throw new Exception("[SEAM FAIL] Library shelf candidate has an unsafe zone or placement mode.");

            GameObject prefab = candidate.FindPropertyRelative("prefab").objectReferenceValue as GameObject;
            if (prefab == null)
                throw new Exception("[SEAM FAIL] Quaternius library shelf candidate has no prefab reference.");
            string prefabPath = AssetDatabase.GetAssetPath(prefab);
            GameObject prefabContents = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Transform sourceModel = prefabContents.transform.Find("SourceModel");
                if (sourceModel == null || Vector3.Distance(sourceModel.localScale, Vector3.one * 0.5f) > 0.001f ||
                    Vector3.Distance(sourceModel.localPosition, new Vector3(0f, 0.0117583f, 0f)) > 0.001f)
                    throw new Exception("[SEAM FAIL] Library shelf wrapper scale or base-centering offset is incorrect.");
                Transform importedModel = sourceModel.Find("ImportedFBX");
                if (importedModel == null || Vector3.Distance(importedModel.localScale, Vector3.one * 100f) > 0.01f)
                    throw new Exception("[SEAM FAIL] Library shelf did not preserve the imported FBX root scale.");

                Renderer[] renderers = prefabContents.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length != 1 || prefabContents.GetComponentsInChildren<Collider>(true).Length != 0)
                    throw new Exception("[SEAM FAIL] Library shelf candidate must be one visual renderer without gameplay colliders.");
                Bounds actualBounds = renderers[0].bounds;
                if (Vector3.Distance(actualBounds.size, new Vector3(1.16f, 2.22f, 0.38f)) > 0.02f || Mathf.Abs(actualBounds.min.y) > 0.01f)
                    throw new Exception("[SEAM FAIL] Library shelf candidate has incorrect normalized bounds or base anchor.");
                bool hasDarkMetal = false;
                foreach (Material material in renderers[0].sharedMaterials)
                    hasDarkMetal |= material != null && material.name == "DarkMetal";
                if (!hasDarkMetal)
                    throw new Exception("[SEAM FAIL] Library shelf candidate is not assigned the existing DarkMetal material.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabContents);
            }

            Debug.Log("[SEAM-TEST] PASSED: Quaternius library shelf retains CC0 provenance, candidate-only status, library zoning, normalized bounds, base anchor, and source root scale.");
        }

        public static void TestQuaterniusLibraryChairCatalogCandidate()
        {
            const string catalogPath = "Assets/Resources/CampusAssets/CampusAssetCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<CampusAssetCatalog>(catalogPath);
            if (catalog == null)
                throw new Exception("[SEAM FAIL] Quaternius library chair campus catalog asset was not found.");

            catalog.ValidateCatalog();
            var catalogObject = new SerializedObject(catalog);
            SerializedProperty entries = catalogObject.FindProperty("entries");
            SerializedProperty candidate = null;
            for (int i = 0; entries != null && i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("assetId").stringValue == "quaternius.ultimate-house-interior.library-chair-3")
                {
                    candidate = entry;
                    break;
                }
            }
            if (candidate == null)
                throw new Exception("[SEAM FAIL] Quaternius library chair candidate was not registered.");

            if (candidate.FindPropertyRelative("status").enumValueIndex != (int)CampusAssetStatus.Candidate ||
                candidate.FindPropertyRelative("category").enumValueIndex != (int)CampusAssetCategory.Furniture ||
                candidate.FindPropertyRelative("anchor").enumValueIndex != (int)CampusAnchorKind.Base ||
                candidate.FindPropertyRelative("colliderPolicy").enumValueIndex != (int)CampusColliderPolicy.None)
                throw new Exception("[SEAM FAIL] Quaternius library chair must remain a base-anchored, collider-free furniture candidate.");

            if (candidate.FindPropertyRelative("sourceUrl").stringValue != "https://quaternius.com/packs/ultimatehomeinterior.html" ||
                candidate.FindPropertyRelative("author").stringValue != "Quaternius" ||
                candidate.FindPropertyRelative("sourceVersion").stringValue != "Ultimate House Interior Pack - June 2020" ||
                candidate.FindPropertyRelative("sourceFormat").stringValue != "FBX" ||
                candidate.FindPropertyRelative("licenseId").stringValue != "CC0-1.0" ||
                candidate.FindPropertyRelative("sourceSha256").stringValue != "e9fadad7fb5a7eb873f615106856cd3aea700c4e0071da2a411bb5f5f88f76de" ||
                candidate.FindPropertyRelative("materialProfileId").stringValue != "QuaterniusIndoorFurniturePbr")
                throw new Exception("[SEAM FAIL] Quaternius library chair candidate has incorrect source provenance or material profile.");

            SerializedProperty zones = candidate.FindPropertyRelative("zoneIds");
            bool allowedInLibrary = false;
            bool allowedInOffice = false;
            for (int i = 0; zones != null && i < zones.arraySize; i++)
            {
                string zone = zones.GetArrayElementAtIndex(i).stringValue;
                allowedInLibrary |= zone == "library";
                allowedInOffice |= zone == "office";
            }
            SerializedProperty modes = candidate.FindPropertyRelative("allowedPlacementModes");
            if (!allowedInLibrary || !allowedInOffice || modes == null || modes.arraySize != 1 ||
                modes.GetArrayElementAtIndex(0).enumValueIndex != (int)CampusPlacementMode.FloorProp)
                throw new Exception("[SEAM FAIL] Library chair candidate has an unsafe zone or placement mode.");

            GameObject prefab = candidate.FindPropertyRelative("prefab").objectReferenceValue as GameObject;
            if (prefab == null)
                throw new Exception("[SEAM FAIL] Quaternius library chair candidate has no prefab reference.");
            GameObject prefabContents = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));
            try
            {
                Transform sourceModel = prefabContents.transform.Find("SourceModel");
                Vector3 expectedOffset = new Vector3(0f, 0.003277f, 0.0189465f);
                if (sourceModel == null || Vector3.Distance(sourceModel.localScale, Vector3.one * 0.5f) > 0.001f ||
                    Vector3.Distance(sourceModel.localPosition, expectedOffset) > 0.002f ||
                    Vector3.Distance(sourceModel.localPosition, candidate.FindPropertyRelative("wrapperOffset").vector3Value) > 0.001f)
                    throw new Exception("[SEAM FAIL] Library chair wrapper scale or base-centering offset is incorrect.");

                Transform importedModel = sourceModel.Find("ImportedFBX");
                if (importedModel == null || Vector3.Distance(importedModel.localScale, Vector3.one * 100f) > 0.01f)
                    throw new Exception("[SEAM FAIL] Library chair did not preserve the imported FBX root scale.");
                GameObject sourceAsset = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Art/External/Quaternius/UltimateHouseInterior/Source/ImportCandidates/FBX/Chair_3.fbx");
                if (sourceAsset == null || Quaternion.Angle(importedModel.localRotation, sourceAsset.transform.localRotation) > 0.05f)
                    throw new Exception("[SEAM FAIL] Library chair wrapper did not preserve the imported FBX axis-conversion rotation.");

                Renderer[] renderers = prefabContents.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length != 1 || prefabContents.GetComponentsInChildren<Collider>(true).Length != 0)
                    throw new Exception("[SEAM FAIL] Library chair candidate must be one visual renderer without gameplay colliders.");
                Bounds actualBounds = renderers[0].bounds;
                if (Vector3.Distance(actualBounds.size, new Vector3(0.381f, 0.847f, 0.419f)) > 0.01f ||
                    Mathf.Abs(actualBounds.min.y) > 0.005f || Mathf.Abs(actualBounds.center.x) > 0.005f || Mathf.Abs(actualBounds.center.z) > 0.005f)
                    throw new Exception("[SEAM FAIL] Library chair candidate has incorrect normalized bounds or base anchor.");

                bool hasWood = false;
                bool hasCushion = false;
                foreach (Material material in renderers[0].sharedMaterials)
                {
                    hasWood |= material != null && material.name == "WoodBrown";
                    hasCushion |= material != null && material.name == "CharcoalGray";
                }
                if (!hasWood || !hasCushion)
                    throw new Exception("[SEAM FAIL] Library chair must reuse existing WoodBrown and CharcoalGray materials.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabContents);
            }

            bool failClosed = false;
            try
            {
                catalog.ResolveApproved("quaternius.ultimate-house-interior.library-chair-3");
            }
            catch (InvalidOperationException)
            {
                failClosed = true;
            }
            if (!failClosed)
                throw new Exception("[SEAM FAIL] Library chair candidate was unexpectedly available for production placement.");

            Debug.Log("[SEAM-TEST] PASSED: Quaternius library chair retains CC0 provenance, candidate-only status, indoor zoning, normalized bounds, existing materials, and source root scale.");
        }

        public static void TestQuaterniusLibrarySofaCatalogCandidates()
        {
            const string catalogPath = "Assets/Resources/CampusAssets/CampusAssetCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<CampusAssetCatalog>(catalogPath);
            if (catalog == null)
                throw new Exception("[SEAM FAIL] Quaternius library sofa campus catalog asset was not found.");

            catalog.ValidateCatalog();
            var catalogObject = new SerializedObject(catalog);
            SerializedProperty entries = catalogObject.FindProperty("entries");
            string[] assetIds =
            {
                "quaternius.ultimate-house-interior.library-sofa-medium-1",
                "quaternius.ultimate-house-interior.library-sofa-small-1"
            };
            string[] sourceNames = { "Couch_Medium1", "Couch_Small1" };
            string[] sourceHashes =
            {
                "97234d176b72176d4d0dd9fd16b405f0d625b30d0910e096f91147dc65e926b5",
                "5723b4ddd8d7d6801501eff40bb1989abf1c896b19f0a75a0c519acfefce8237"
            };
            Vector3[] expectedDimensions =
            {
                new Vector3(1.4064f, 0.5730f, 0.6610f),
                new Vector3(0.8656f, 0.5730f, 0.6610f)
            };
            Vector3 expectedOffset = new Vector3(0f, 0.00393f, 0.02453f);

            for (int candidateIndex = 0; candidateIndex < assetIds.Length; candidateIndex++)
            {
                SerializedProperty candidate = null;
                for (int i = 0; entries != null && i < entries.arraySize; i++)
                {
                    SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                    if (entry.FindPropertyRelative("assetId").stringValue == assetIds[candidateIndex])
                    {
                        candidate = entry;
                        break;
                    }
                }
                if (candidate == null)
                    throw new Exception("[SEAM FAIL] Quaternius library sofa candidate was not registered: " + assetIds[candidateIndex]);

                if (candidate.FindPropertyRelative("status").enumValueIndex != (int)CampusAssetStatus.Candidate ||
                    candidate.FindPropertyRelative("category").enumValueIndex != (int)CampusAssetCategory.Furniture ||
                    candidate.FindPropertyRelative("anchor").enumValueIndex != (int)CampusAnchorKind.Base ||
                    candidate.FindPropertyRelative("colliderPolicy").enumValueIndex != (int)CampusColliderPolicy.None ||
                    candidate.FindPropertyRelative("materialProfileId").stringValue != "QuaterniusIndoorFurniturePbr" ||
                    candidate.FindPropertyRelative("sourceSha256").stringValue != sourceHashes[candidateIndex] ||
                    candidate.FindPropertyRelative("sourceFormat").stringValue != "FBX" ||
                    candidate.FindPropertyRelative("licenseId").stringValue != "CC0-1.0")
                    throw new Exception("[SEAM FAIL] Quaternius library sofa candidate has incorrect source or placement policy: " + assetIds[candidateIndex]);

                SerializedProperty zones = candidate.FindPropertyRelative("zoneIds");
                bool allowedInLibrary = false;
                bool allowedInOffice = false;
                for (int i = 0; zones != null && i < zones.arraySize; i++)
                {
                    string zone = zones.GetArrayElementAtIndex(i).stringValue;
                    allowedInLibrary |= zone == "library";
                    allowedInOffice |= zone == "office";
                }
                SerializedProperty modes = candidate.FindPropertyRelative("allowedPlacementModes");
                if (!allowedInLibrary || !allowedInOffice || modes == null || modes.arraySize != 1 ||
                    modes.GetArrayElementAtIndex(0).enumValueIndex != (int)CampusPlacementMode.FloorProp)
                    throw new Exception("[SEAM FAIL] Library sofa candidate has an unsafe zone or placement mode.");

                GameObject prefab = candidate.FindPropertyRelative("prefab").objectReferenceValue as GameObject;
                if (prefab == null)
                    throw new Exception("[SEAM FAIL] Quaternius library sofa candidate has no prefab reference.");
                GameObject prefabContents = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));
                try
                {
                    Transform sourceModel = prefabContents.transform.Find("SourceModel");
                    if (sourceModel == null || Vector3.Distance(sourceModel.localScale, Vector3.one * 0.3f) > 0.001f ||
                        Vector3.Distance(sourceModel.localPosition, expectedOffset) > 0.001f ||
                        Vector3.Distance(sourceModel.localPosition, candidate.FindPropertyRelative("wrapperOffset").vector3Value) > 0.001f)
                        throw new Exception("[SEAM FAIL] Library sofa wrapper scale or base-centering offset is incorrect.");

                    Transform importedModel = sourceModel.Find("ImportedFBX");
                    GameObject sourceAsset = AssetDatabase.LoadAssetAtPath<GameObject>(
                        "Assets/Art/External/Quaternius/UltimateHouseInterior/Source/ImportCandidates/FBX/" + sourceNames[candidateIndex] + ".fbx");
                    if (importedModel == null || sourceAsset == null ||
                        Vector3.Distance(importedModel.localScale, Vector3.one * 100f) > 0.01f ||
                        Quaternion.Angle(importedModel.localRotation, sourceAsset.transform.localRotation) > 0.05f)
                        throw new Exception("[SEAM FAIL] Library sofa wrapper did not preserve the imported FBX root transform.");

                    Renderer[] renderers = prefabContents.GetComponentsInChildren<Renderer>(true);
                    if (renderers.Length != 1 || prefabContents.GetComponentsInChildren<Collider>(true).Length != 0)
                        throw new Exception("[SEAM FAIL] Library sofa candidate must be one visual renderer without gameplay colliders.");
                    Bounds actualBounds = renderers[0].bounds;
                    if (Vector3.Distance(actualBounds.size, expectedDimensions[candidateIndex]) > 0.01f ||
                        Mathf.Abs(actualBounds.min.y) > 0.005f || Mathf.Abs(actualBounds.center.x) > 0.005f ||
                        Mathf.Abs(actualBounds.center.z) > 0.005f)
                        throw new Exception("[SEAM FAIL] Library sofa candidate has incorrect normalized bounds or base anchor.");

                    bool hasCharcoalUpholstery = false;
                    bool hasDarkMetalFrame = false;
                    foreach (Material material in renderers[0].sharedMaterials)
                    {
                        hasCharcoalUpholstery |= material != null && material.name == "CharcoalGray";
                        hasDarkMetalFrame |= material != null && material.name == "DarkMetal";
                    }
                    if (!hasCharcoalUpholstery || !hasDarkMetalFrame)
                        throw new Exception("[SEAM FAIL] Library sofa must reuse existing CharcoalGray and DarkMetal materials.");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(prefabContents);
                }

                bool failClosed = false;
                try
                {
                    catalog.ResolveApproved(assetIds[candidateIndex]);
                }
                catch (InvalidOperationException)
                {
                    failClosed = true;
                }
                if (!failClosed)
                    throw new Exception("[SEAM FAIL] Library sofa candidate was unexpectedly available for production placement.");
            }

            Debug.Log("[SEAM-TEST] PASSED: Quaternius sofa candidates retain CC0 provenance, candidate-only status, indoor zoning, normalized bounds, existing materials, and source root transforms.");
        }

        public static void TestQuaterniusIndoorPlantCatalogCandidates()
        {
            const string catalogPath = "Assets/Resources/CampusAssets/CampusAssetCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<CampusAssetCatalog>(catalogPath);
            if (catalog == null)
                throw new Exception("[SEAM FAIL] Quaternius indoor plant campus catalog asset was not found.");

            catalog.ValidateCatalog();
            var catalogObject = new SerializedObject(catalog);
            SerializedProperty entries = catalogObject.FindProperty("entries");
            var expected = new Dictionary<string, Vector3>
            {
                { "quaternius.ultimate-house-interior.houseplant-6", new Vector3(1.040f, 0.959f, 1.050f) },
                { "quaternius.ultimate-house-interior.houseplant-7", new Vector3(1.166f, 0.882f, 1.220f) }
            };
            if (entries == null || entries.arraySize < 5 + expected.Count)
                throw new Exception("[SEAM FAIL] Campus catalog must contain both selected indoor plant candidates.");

            var expectedHashes = new Dictionary<string, string>
            {
                { "quaternius.ultimate-house-interior.houseplant-6", "8ae6238920b53bd04df4cfa39f58c9e1bd8ac712020db335fec4d616aafa7f75" },
                { "quaternius.ultimate-house-interior.houseplant-7", "7211512ae209dcca280c0f87a867b6e07870e23c7d3f8eb855cafbfeaf488583" }
            };
            var found = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty candidate = entries.GetArrayElementAtIndex(i);
                string assetId = candidate.FindPropertyRelative("assetId").stringValue;
                if (!expected.TryGetValue(assetId, out Vector3 expectedDimensions))
                    continue;
                found.Add(assetId);

                if (candidate.FindPropertyRelative("status").enumValueIndex != (int)CampusAssetStatus.Candidate ||
                    candidate.FindPropertyRelative("category").enumValueIndex != (int)CampusAssetCategory.Vegetation ||
                    candidate.FindPropertyRelative("anchor").enumValueIndex != (int)CampusAnchorKind.Base ||
                    candidate.FindPropertyRelative("colliderPolicy").enumValueIndex != (int)CampusColliderPolicy.None)
                    throw new Exception($"[SEAM FAIL] Indoor plant '{assetId}' must remain a base-anchored, collider-free vegetation candidate.");
                if (candidate.FindPropertyRelative("sourceSha256").stringValue != expectedHashes[assetId] ||
                    candidate.FindPropertyRelative("licenseId").stringValue != "CC0-1.0" ||
                    candidate.FindPropertyRelative("sourceUrl").stringValue != "https://quaternius.com/packs/ultimatehomeinterior.html" ||
                    candidate.FindPropertyRelative("author").stringValue != "Quaternius")
                    throw new Exception($"[SEAM FAIL] Indoor plant '{assetId}' has incorrect source provenance.");
                if (candidate.FindPropertyRelative("materialProfileId").stringValue != "QuaterniusIndoorPlantsPbr")
                    throw new Exception($"[SEAM FAIL] Indoor plant '{assetId}' has no selected PBR material profile.");

                SerializedProperty zones = candidate.FindPropertyRelative("zoneIds");
                bool hasLibraryZone = false;
                bool hasOfficeZone = false;
                for (int zoneIndex = 0; zones != null && zoneIndex < zones.arraySize; zoneIndex++)
                {
                    string zone = zones.GetArrayElementAtIndex(zoneIndex).stringValue;
                    hasLibraryZone |= zone == "library";
                    hasOfficeZone |= zone == "office";
                }
                SerializedProperty modes = candidate.FindPropertyRelative("allowedPlacementModes");
                if (!hasLibraryZone || !hasOfficeZone || modes == null || modes.arraySize != 1 ||
                    modes.GetArrayElementAtIndex(0).enumValueIndex != (int)CampusPlacementMode.Foliage)
                    throw new Exception($"[SEAM FAIL] Indoor plant '{assetId}' has an unsafe zone or placement policy.");

                GameObject prefab = candidate.FindPropertyRelative("prefab").objectReferenceValue as GameObject;
                if (prefab == null)
                    throw new Exception($"[SEAM FAIL] Indoor plant '{assetId}' has no prefab reference.");
                GameObject prefabContents = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));
                try
                {
                    Transform sourceModel = prefabContents.transform.Find("SourceModel");
                    Vector3 expectedOffset = assetId.EndsWith("houseplant-6", StringComparison.Ordinal)
                        ? new Vector3(0.045f, -0.0015f, 0.046f)
                        : new Vector3(0.045f, -0.001f, -0.024f);
                    if (sourceModel == null || Vector3.Distance(sourceModel.localScale, Vector3.one) > 0.001f ||
                        Vector3.Distance(sourceModel.localPosition, expectedOffset) > 0.015f ||
                        Vector3.Distance(sourceModel.localPosition, candidate.FindPropertyRelative("wrapperOffset").vector3Value) > 0.001f)
                        throw new Exception($"[SEAM FAIL] Indoor plant '{assetId}' has an invalid wrapper scale or base-centering offset.");

                    Transform importedModel = sourceModel.Find("ImportedFBX");
                    if (importedModel == null || Vector3.Distance(importedModel.localScale, Vector3.one * 100f) > 0.01f)
                        throw new Exception($"[SEAM FAIL] Indoor plant '{assetId}' did not preserve its imported FBX root scale.");
                    Renderer[] renderers = prefabContents.GetComponentsInChildren<Renderer>(true);
                    if (renderers.Length != 1 || prefabContents.GetComponentsInChildren<Collider>(true).Length != 0)
                        throw new Exception($"[SEAM FAIL] Indoor plant '{assetId}' must have one renderer and no gameplay collider.");

                    Bounds actualBounds = renderers[0].bounds;
                    Vector3 nominalDimensions = candidate.FindPropertyRelative("nominalDimensionsMeters").vector3Value;
                    if (Vector3.Distance(actualBounds.size, expectedDimensions) > 0.02f ||
                        Vector3.Distance(nominalDimensions, expectedDimensions) > 0.02f ||
                        Mathf.Abs(actualBounds.center.x) > 0.02f || Mathf.Abs(actualBounds.center.z) > 0.02f ||
                        Mathf.Abs(actualBounds.min.y) > 0.01f)
                        throw new Exception($"[SEAM FAIL] Indoor plant '{assetId}' has incorrect normalized bounds or base placement.");

                    var materialNames = new HashSet<string>(StringComparer.Ordinal);
                    foreach (Material material in renderers[0].sharedMaterials)
                        if (material != null) materialNames.Add(material.name);
                    if (!materialNames.Contains("CeramicWhite") || !materialNames.Contains("SoilBed") || !materialNames.Contains("FoliageGreen"))
                        throw new Exception($"[SEAM FAIL] Indoor plant '{assetId}' is missing its selected campus PBR material assignments.");

                    try
                    {
                        catalog.ResolveApproved(assetId);
                        throw new Exception($"[SEAM FAIL] Indoor plant '{assetId}' must not be placeable before approval.");
                    }
                    catch (InvalidOperationException)
                    {
                        // Candidate status intentionally prevents runtime placement.
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(prefabContents);
                }
            }

            if (found.Count != expected.Count)
                throw new Exception("[SEAM FAIL] Quaternius campus catalog is missing a selected indoor plant candidate.");

            Debug.Log("[SEAM-TEST] PASSED: Quaternius indoor plants retain CC0 provenance, normalized bounds, existing campus PBR materials, indoor-only zones, and fail-closed candidate status.");
        }

        public static void TestQuaterniusBathroomAccessoryCatalogCandidates()
        {
            const string catalogPath = "Assets/Resources/CampusAssets/CampusAssetCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<CampusAssetCatalog>(catalogPath);
            if (catalog == null)
                throw new Exception("[SEAM FAIL] Quaternius bathroom accessory campus catalog asset was not found.");

            catalog.ValidateCatalog();
            var catalogObject = new SerializedObject(catalog);
            SerializedProperty entries = catalogObject.FindProperty("entries");
            if (entries == null || entries.arraySize < 5)
                throw new Exception("[SEAM FAIL] Campus catalog must contain five source-verified candidates.");

            var expected = new Dictionary<string, string>
            {
                { "quaternius.ultimate-house-interior.bathroom-mirror1", "eb97bf073be126f337ebf13835107ac9b9a31aeba037a60c45d63e42272a18a7" },
                { "quaternius.ultimate-house-interior.bathroom-toiletpaper", "84038ff2a0743816ba28a831c8ea03a1f77d1af67cf8b6206a119f076b44655b" }
            };
            var found = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty candidate = entries.GetArrayElementAtIndex(i);
                string assetId = candidate.FindPropertyRelative("assetId").stringValue;
                if (!expected.TryGetValue(assetId, out string sourceHash))
                    continue;
                found.Add(assetId);

                if (candidate.FindPropertyRelative("status").enumValueIndex != (int)CampusAssetStatus.Candidate ||
                    candidate.FindPropertyRelative("category").enumValueIndex != (int)CampusAssetCategory.Bathroom ||
                    candidate.FindPropertyRelative("anchor").enumValueIndex != (int)CampusAnchorKind.WallMount)
                    throw new Exception($"[SEAM FAIL] Bathroom accessory '{assetId}' must remain a wall-mounted bathroom candidate.");
                if (candidate.FindPropertyRelative("sourceSha256").stringValue != sourceHash ||
                    candidate.FindPropertyRelative("licenseId").stringValue != "CC0-1.0" ||
                    candidate.FindPropertyRelative("sourceUrl").stringValue != "https://quaternius.com/packs/ultimatehomeinterior.html" ||
                    candidate.FindPropertyRelative("author").stringValue != "Quaternius")
                    throw new Exception($"[SEAM FAIL] Bathroom accessory '{assetId}' has incorrect source provenance.");
                if (candidate.FindPropertyRelative("materialProfileId").stringValue != "QuaterniusBathroomFixtures")
                    throw new Exception($"[SEAM FAIL] Bathroom accessory '{assetId}' has no existing fixture material profile.");

                bool allowedInBathroom = false;
                SerializedProperty zones = candidate.FindPropertyRelative("zoneIds");
                for (int zoneIndex = 0; zoneIndex < zones.arraySize; zoneIndex++)
                    allowedInBathroom |= zones.GetArrayElementAtIndex(zoneIndex).stringValue == "bathroom";
                SerializedProperty modes = candidate.FindPropertyRelative("allowedPlacementModes");
                if (!allowedInBathroom || modes.arraySize != 1 ||
                    modes.GetArrayElementAtIndex(0).enumValueIndex != (int)CampusPlacementMode.WallMounted)
                    throw new Exception($"[SEAM FAIL] Bathroom accessory '{assetId}' has an unsafe zone or placement mode.");

                GameObject prefab = candidate.FindPropertyRelative("prefab").objectReferenceValue as GameObject;
                if (prefab == null)
                    throw new Exception($"[SEAM FAIL] Bathroom accessory '{assetId}' has no prefab reference.");
                GameObject prefabContents = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));
                try
                {
                    Transform sourceModel = prefabContents.transform.Find("SourceModel");
                    if (sourceModel == null || Vector3.Distance(sourceModel.localScale, Vector3.one * 0.5f) > 0.001f ||
                        Vector3.Distance(sourceModel.localPosition, candidate.FindPropertyRelative("wrapperOffset").vector3Value) > 0.001f)
                        throw new Exception($"[SEAM FAIL] Bathroom accessory '{assetId}' has an invalid scale or anchor offset.");
                    Transform importedModel = sourceModel.Find("ImportedFBX");
                    if (importedModel == null || Vector3.Distance(importedModel.localScale, Vector3.one * 100f) > 0.01f)
                        throw new Exception($"[SEAM FAIL] Bathroom accessory '{assetId}' did not preserve the imported FBX root scale.");

                    Renderer[] renderers = prefabContents.GetComponentsInChildren<Renderer>(true);
                    if (renderers.Length != 1 || prefabContents.GetComponentsInChildren<Collider>(true).Length != 0)
                        throw new Exception($"[SEAM FAIL] Bathroom accessory '{assetId}' must have one renderer and no gameplay collider.");
                    Vector3 expectedDimensions = assetId.EndsWith("bathroom-mirror1", StringComparison.Ordinal)
                        ? new Vector3(0.32404f, 0.46483f, 0.05099f)
                        : new Vector3(0.14997f, 0.17220f, 0.08744f);
                    Bounds bounds = renderers[0].bounds;
                    if (Vector3.Distance(bounds.size, expectedDimensions) > 0.015f || bounds.center.magnitude > 0.01f ||
                        Vector3.Distance(candidate.FindPropertyRelative("nominalDimensionsMeters").vector3Value, expectedDimensions) > 0.015f)
                        throw new Exception($"[SEAM FAIL] Bathroom accessory '{assetId}' has incorrect normalized bounds or centering.");

                    var materialNames = new HashSet<string>(StringComparer.Ordinal);
                    foreach (Material material in renderers[0].sharedMaterials)
                        if (material != null) materialNames.Add(material.name);
                    bool hasRequiredMaterials = assetId.EndsWith("bathroom-mirror1", StringComparison.Ordinal)
                        ? materialNames.Contains("DarkMetal") && materialNames.Contains("ChromeMetal")
                        : materialNames.Contains("WoodBrown") && materialNames.Contains("CeramicWhite") && materialNames.Contains("AluminumMetal");
                    if (!hasRequiredMaterials)
                        throw new Exception($"[SEAM FAIL] Bathroom accessory '{assetId}' is missing its existing material assignments.");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(prefabContents);
                }
            }

            if (found.Count != expected.Count)
                throw new Exception("[SEAM FAIL] Quaternius bathroom accessory catalog is missing a verified candidate.");
            Debug.Log("[SEAM-TEST] PASSED: Quaternius mirror and toilet-paper holder retain provenance, wall-mount constraints, normalized bounds, existing materials, and candidate-only status.");
        }

        #region Seam 1: Anchor Binding Tests

        public static void TestDoorAnchorBinding()
        {
            var root = new GameObject("TestDoorRoot");
            try
            {
                var anchor = root.AddComponent<DoorHingeAnchor>();
                anchor.openAngle = 88.5f;

                SceneGameplayBinder.BindDoors(root);

                if (root.GetComponent<DoorHingeAnchor>() != null)
                    throw new Exception("[SEAM FAIL] DoorHingeAnchor was not consumed and destroyed during binding.");

                var door = root.GetComponent<DoorController>();
                if (door == null)
                    throw new Exception("[SEAM FAIL] DoorController component was not attached during binding.");

                Debug.Log("[SEAM-TEST] PASSED: Door anchor binding seam verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        public static void TestElevatorAnchorBinding()
        {
            var root = new GameObject("TestElevatorRoot");
            try
            {
                var anchor = root.AddComponent<ElevatorShaftAnchor>();
                anchor.elevatorIndex = 0;
                anchor.cab = new GameObject("TestCab").transform;
                anchor.cab.SetParent(root.transform);
                anchor.cabDoorL = new GameObject("CabDoorL").transform;
                anchor.cabDoorL.SetParent(anchor.cab);
                anchor.cabDoorR = new GameObject("CabDoorR").transform;
                anchor.cabDoorR.SetParent(anchor.cab);

                anchor.cabButtonPanel = new GameObject("CabPanel");
                anchor.cabButtonPanel.transform.SetParent(anchor.cab);

                var callPanel = new GameObject("CallPanel");
                callPanel.transform.SetParent(root.transform);
                anchor.callPanels = new List<FloorButtonAnchor>
                {
                    new FloorButtonAnchor { floor = 0, buttonPanel = callPanel }
                };

                SceneGameplayBinder.BindElevators(root);

                if (root.GetComponent<ElevatorShaftAnchor>() != null)
                    throw new Exception("[SEAM FAIL] ElevatorShaftAnchor was not consumed and destroyed during binding.");

                var controller = root.GetComponent<ElevatorController>();
                if (controller == null)
                    throw new Exception("[SEAM FAIL] ElevatorController component was not attached during binding.");

                var cabButton = anchor.cabButtonPanel.GetComponent<ElevatorButtonInteractable>();
                if (cabButton == null)
                    throw new Exception("[SEAM FAIL] ElevatorButtonInteractable missing from cab panel.");

                var callButton = callPanel.GetComponent<ElevatorButtonInteractable>();
                if (callButton == null)
                    throw new Exception("[SEAM FAIL] ElevatorButtonInteractable missing from call panel.");

                Debug.Log("[SEAM-TEST] PASSED: Elevator anchor binding seam verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        #endregion

        #region Seam 2: Interactable Dispatch Tests

        private class DummyInteractable : MonoBehaviour, IInteractable
        {
            public bool Interacted { get; private set; }
            public GameObject LastInteractor { get; private set; }
            public string PromptLabel => "<b>[E] Dummy Interact</b>";

            public void Interact(GameObject interactor)
            {
                Interacted = true;
                LastInteractor = interactor;
            }
        }

        public static void TestPolymorphicInteractableDispatch()
        {
            var doorObj = new GameObject("TestDoorObj");
            var btnObj = new GameObject("TestBtnObj");
            var interactorObj = new GameObject("TestInteractor");

            try
            {
                var door = doorObj.AddComponent<DoorController>();
                door.Configure(90f);
                var btn = btnObj.AddComponent<ElevatorButtonInteractable>();

                // Polymorphic list of interactables
                var interactables = new List<IInteractable> { door, btn };

                foreach (var item in interactables)
                {
                    if (string.IsNullOrEmpty(item.PromptLabel))
                        throw new Exception($"[SEAM FAIL] IInteractable {item.GetType().Name} has empty prompt label.");

                    // Verify polymorphic call does not throw
                    item.Interact(interactorObj);
                }

                Debug.Log("[SEAM-TEST] PASSED: Polymorphic IInteractable dispatch seam verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(doorObj);
                UnityEngine.Object.DestroyImmediate(btnObj);
                UnityEngine.Object.DestroyImmediate(interactorObj);
            }
        }

        public static void TestPlayerInteractionTriggerDecoupling()
        {
            var playerObj = new GameObject("TestPlayerInteraction");
            var targetObj = new GameObject("TestTarget");
            var camObj = new GameObject("TestCamera");

            try
            {
                var interaction = playerObj.AddComponent<PlayerInteraction>();
                var target = targetObj.AddComponent<DummyInteractable>();
                var col = targetObj.AddComponent<BoxCollider>();
                col.size = new Vector3(2f, 2f, 2f);

                Vector3 testOrigin = new Vector3(500f, 500f, 500f);
                playerObj.transform.position = testOrigin;
                var cam = camObj.AddComponent<Camera>();
                cam.transform.position = testOrigin;
                cam.transform.forward = Vector3.forward;
                targetObj.transform.position = testOrigin + new Vector3(0f, 0f, 2f);

                Physics.SyncTransforms();

                // Step 1: Update without interactTriggered -> Should detect target but NOT trigger Interact()
                interaction.UpdateInteraction(cam, false, 0f, interactTriggered: false);
                if (target.Interacted)
                    throw new Exception("[SEAM FAIL] PlayerInteraction triggered Interact() when interactTriggered was false.");

                if (string.IsNullOrEmpty(interaction.ActivePrompt))
                    throw new Exception($"[SEAM FAIL] PlayerInteraction failed to detect target in line of sight. ActivePrompt='{interaction.ActivePrompt}', Target={interaction.CurrentTarget != null}, CamPos={cam.transform.position}, TargetPos={targetObj.transform.position}");

                // Step 2: Update with interactTriggered: true -> Should trigger Interact()
                interaction.UpdateInteraction(cam, false, 0f, interactTriggered: true);
                if (!target.Interacted || target.LastInteractor != playerObj)
                    throw new Exception("[SEAM FAIL] PlayerInteraction failed to trigger Interact() when interactTriggered was true.");

                Debug.Log("[SEAM-TEST] PASSED: PlayerInteraction trigger decoupling seam verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(playerObj);
                UnityEngine.Object.DestroyImmediate(targetObj);
                UnityEngine.Object.DestroyImmediate(camObj);
            }
        }

        #endregion

        #region Seam 3: Control Behavior Tests

        public static void TestPlayerLocomotionPhysicsSeam()
        {
            var playerObj = new GameObject("TestLocomotionPlayer");
            try
            {
                var cc = playerObj.AddComponent<CharacterController>();
                var loco = playerObj.AddComponent<PlayerLocomotion>();
                loco.Initialize(cc);

                // Standing height test
                if (Mathf.Abs(loco.Height - 1.75f) > 0.05f)
                    throw new Exception($"[SEAM FAIL] Initial standing height is {loco.Height}, expected 1.75f");

                // Crouch input processing
                loco.ProcessMovement(Vector2.zero, false, crouch: true, false, null, false);
                if (!loco.IsCrouching)
                    throw new Exception("[SEAM FAIL] PlayerLocomotion failed to register crouching state.");

                // Teleportation seam
                Vector3 dest = new Vector3(12f, 4f, -18f);
                loco.Teleport(dest);
                if (Vector3.Distance(playerObj.transform.position, dest) > 0.05f)
                    throw new Exception($"[SEAM FAIL] PlayerLocomotion Teleport failed. Expected {dest}, got {playerObj.transform.position}");

                Debug.Log("[SEAM-TEST] PASSED: Player locomotion physics seam verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(playerObj);
            }
        }

        public static void TestPlayerViewPitchClampSeam()
        {
            var viewObj = new GameObject("TestViewPlayer");
            var camObj = new GameObject("TestViewCam");
            try
            {
                var cam = camObj.AddComponent<Camera>();
                var view = viewObj.AddComponent<PlayerViewController>();
                view.Initialize(cam);

                // 1st-Person Pitch clamp test (min -80, max 80)
                view.SetPerspective(false);
                view.ProcessLook(new Vector2(0f, 100f));
                if (view.Pitch > 80f)
                    throw new Exception($"[SEAM FAIL] 1st-Person pitch exceeded maximum: {view.Pitch}");

                view.ProcessLook(new Vector2(0f, -200f));
                if (view.Pitch < -80f)
                    throw new Exception($"[SEAM FAIL] 1st-Person pitch exceeded minimum: {view.Pitch}");

                // 3rd-Person Pitch clamp test (min -35, max 65)
                view.SetPerspective(true);
                view.ProcessLook(new Vector2(0f, 100f));
                if (view.Pitch > 65f)
                    throw new Exception($"[SEAM FAIL] 3rd-Person pitch exceeded maximum: {view.Pitch}");

                view.ProcessLook(new Vector2(0f, -150f));
                if (view.Pitch < -35f)
                    throw new Exception($"[SEAM FAIL] 3rd-Person pitch exceeded minimum: {view.Pitch}");

                // Perspective toggle test
                bool was3rd = view.IsThirdPerson;
                view.TogglePerspective();
                if (view.IsThirdPerson == was3rd)
                    throw new Exception("[SEAM FAIL] TogglePerspective failed to toggle view mode.");

                // Cinemachine rig structure and obstacle avoidance verification
                if (!viewObj.CompareTag("Player"))
                    throw new Exception("[SEAM FAIL] Player object not tagged as 'Player' for Cinemachine decolliders.");

                var fpTarget = view.CameraTarget;
                if (fpTarget == null)
                    throw new Exception("[SEAM FAIL] CinemachineCameraTarget missing.");

                var fpVcam = fpTarget.transform.Find("Vcam_FirstPerson");
                var tpVcam = viewObj.transform.Find("Vcam_ThirdPerson");
                if (fpVcam == null || tpVcam == null)
                    throw new Exception("[SEAM FAIL] Cinemachine virtual cameras missing.");

                if (view.IsThirdPerson)
                {
                    if (!tpVcam.gameObject.activeSelf || fpVcam.gameObject.activeSelf)
                        throw new Exception("[SEAM FAIL] ThirdPerson mode camera activation mismatch.");
                }
                else
                {
                    if (tpVcam.gameObject.activeSelf || !fpVcam.gameObject.activeSelf)
                        throw new Exception("[SEAM FAIL] FirstPerson mode camera activation mismatch.");
                }

                var follow = tpVcam.GetComponent<Unity.Cinemachine.CinemachineThirdPersonFollow>();
                if (follow == null || follow.AvoidObstacles.IgnoreTag != "Player")
                    throw new Exception("[SEAM FAIL] CinemachineThirdPersonFollow obstacle avoidance IgnoreTag is not 'Player'.");

                Debug.Log("[SEAM-TEST] PASSED: Player view pitch clamp and perspective seam verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(viewObj);
                UnityEngine.Object.DestroyImmediate(camObj);
            }
        }

        private static void DestroyEventSystemIfCreated(bool hadEventSystem)
        {
            if (hadEventSystem)
                return;

            var generatedEventSystem = UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (generatedEventSystem != null)
                UnityEngine.Object.DestroyImmediate(generatedEventSystem.gameObject);
        }


        public static void TestCanvasHudMigrationSeam()
        {
            var playerObj = new GameObject("TestHudPlayer");
            bool hadEventSystem = UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() != null;

            try
            {
                // 1. PlayerHUD Canvas verification
                playerObj.AddComponent<FirstPersonController>();
                var playerHud = playerObj.GetComponent<PlayerHUD>();
                playerHud.EnsureUI();

                if (playerHud.HudCanvas == null || playerHud.HudCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    throw new Exception("[SEAM FAIL] PlayerHUD did not create ScreenSpaceOverlay Canvas.");

                bool initialHelp = playerHud.ShowHelp;
                playerHud.ToggleHelp();
                if (playerHud.ShowHelp == initialHelp)
                    throw new Exception("[SEAM FAIL] PlayerHUD ToggleHelp did not change ShowHelp state.");

                var lateUpdatePlayer = typeof(PlayerHUD).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                lateUpdatePlayer?.Invoke(playerHud, null);
                if (!playerHud.HeaderLabel.Contains("Módulo 236 - FICCT"))
                    throw new Exception($"[SEAM FAIL] PlayerHUD header label missing title: {playerHud.HeaderLabel}");
                if (!playerHud.HeaderLabel.Contains("[V]"))
                    throw new Exception($"[SEAM FAIL] PlayerHUD header label missing [V] view toggle: {playerHud.HeaderLabel}");

                Debug.Log("[SEAM-TEST] PASSED: Canvas HUD migration seam verified for PlayerHUD.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(playerObj);

                DestroyEventSystemIfCreated(hadEventSystem);
            }
        }

        private class MockPlayerSeamInput : IPlayerInputProvider
        {
            public PlayerInputState State;
            public PlayerInputState GetPlayerInput() => State;
        }

        public static void TestFirstPersonControllerInputBoundarySeam()
        {
            var playerObj = new GameObject("TestFpcInputSeam");
            bool hadEventSystem = UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() != null;
            try
            {
                var fpc = playerObj.AddComponent<FirstPersonController>();
                var mockInput = new MockPlayerSeamInput();
                fpc.SetInputProvider(mockInput);

                var awake = typeof(FirstPersonController).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var update = typeof(FirstPersonController).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                awake?.Invoke(fpc, null);

                var hud = playerObj.GetComponent<PlayerHUD>();
                bool initialHelp = hud.ShowHelp;

                mockInput.State = new PlayerInputState
                {
                    ToggleHelp = true,
                    HasTeleportRequest = true,
                    TeleportFloor = 5
                };
                update?.Invoke(fpc, null);

                if (hud.ShowHelp == initialHelp)
                    throw new Exception("[SEAM FAIL] FirstPersonController did not route ToggleHelp through IPlayerInputProvider.");

                if (Vector3.Distance(playerObj.transform.position, new Vector3(0f, 0.2f, -9.5f)) > 0.05f)
                    throw new Exception($"[SEAM FAIL] FirstPersonController did not route TeleportFloor through IPlayerInputProvider. Pos: {playerObj.transform.position}");

                Debug.Log("[SEAM-TEST] PASSED: FirstPersonController input boundary zero-leak seam verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(playerObj);
                DestroyEventSystemIfCreated(hadEventSystem);
            }
        }

        public static void TestUrpPipelineAndMaterialsSeam()
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urpAsset))
                throw new Exception("[SEAM FAIL] Active render pipeline is not UniversalRenderPipelineAsset.");

            if (!urpAsset.supportsHDR)
                throw new Exception("[SEAM FAIL] URP asset should have HDR enabled for ACES/Bloom.");

            // Verify MaterialLibrary produces URP/Lit materials (opaque, transparent, emissive, textured)
            var mats = new MaterialLibrary();
            Material[] samples = { mats.WhiteConcrete, mats.ClearGlass, mats.FluorescentGlow, mats.RedBrickPlaza, mats.AccordionGrille };
            foreach (var mat in samples)
            {
                if (mat == null || mat.shader == null || mat.shader.name != "Universal Render Pipeline/Lit")
                    throw new Exception($"[SEAM FAIL] Material {mat?.name} is not using Universal Render Pipeline/Lit (found {mat?.shader?.name}).");
            }

            if (!mats.ClearGlass.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"))
                throw new Exception("[SEAM FAIL] ClearGlass does not have _SURFACE_TYPE_TRANSPARENT enabled for URP.");

            // Verify all generated .mat assets in Assets/Generated/Materials use URP/Lit
            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Generated/Materials" });
            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m != null && m.shader != null && m.shader.name != "Universal Render Pipeline/Lit" && m.shader.name != "Universal Render Pipeline/Custom/ForestGroundAntiTile")
                    throw new Exception($"[SEAM FAIL] Persisted material {path} still uses shader '{m.shader.name}' instead of URP/Lit.");
            }

            Debug.Log($"[SEAM-TEST] PASSED: URP pipeline and {matGuids.Length} persisted materials verified on Universal Render Pipeline/Lit.");
        }

        public static void TestUrpPostProcessVolumeSeam()
        {
            var volumes = UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsSortMode.None);
            Volume globalVolume = null;
            foreach (var volume in volumes)
            {
                if (volume.isGlobal)
                {
                    globalVolume = volume;
                    break;
                }
            }

            if (globalVolume == null || globalVolume.sharedProfile == null)
                throw new Exception("[SEAM FAIL] Scene must have a global Volume with a shared profile.");

            var profile = globalVolume.sharedProfile;
            if (!profile.TryGet(out Tonemapping tonemapping) || !tonemapping.active ||
                !tonemapping.mode.overrideState || tonemapping.mode.value != TonemappingMode.ACES)
                throw new Exception("[SEAM FAIL] Global Volume profile must persist an active ACES Tonemapping override.");

            if (!profile.TryGet(out Bloom bloom))
                throw new Exception("[SEAM FAIL] Global Volume profile Bloom component missing.");
            if (!bloom.active)
                throw new Exception("[SEAM FAIL] Bloom not active.");
            if (!bloom.threshold.overrideState || Mathf.Abs(bloom.threshold.value - 0.95f) > 0.001f)
                throw new Exception($"[SEAM FAIL] Bloom threshold mismatch: override={bloom.threshold.overrideState}, val={bloom.threshold.value}");
            if (!bloom.intensity.overrideState || Mathf.Abs(bloom.intensity.value - 0.45f) > 0.001f)
                throw new Exception($"[SEAM FAIL] Bloom intensity mismatch: override={bloom.intensity.overrideState}, val={bloom.intensity.value}");
            if (!bloom.scatter.overrideState || Mathf.Abs(bloom.scatter.value - 0.65f) > 0.001f)
                throw new Exception($"[SEAM FAIL] Bloom scatter mismatch: override={bloom.scatter.overrideState}, val={bloom.scatter.value}");

            if (!profile.TryGet(out Vignette vignette) || !vignette.active ||
                !vignette.intensity.overrideState || Mathf.Abs(vignette.intensity.value - 0.22f) > 0.001f ||
                !vignette.smoothness.overrideState || Mathf.Abs(vignette.smoothness.value - 0.45f) > 0.001f)
                throw new Exception("[SEAM FAIL] Global Volume profile must persist the configured Vignette overrides.");

            bool cameraPostProcessingEnabled = false;
            foreach (var camera in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                var cameraData = camera.GetComponent<UniversalAdditionalCameraData>();
                if (cameraData != null && cameraData.renderPostProcessing)
                {
                    cameraPostProcessingEnabled = true;
                    break;
                }
            }

            if (!cameraPostProcessingEnabled)
                throw new Exception("[SEAM FAIL] At least one scene camera must enable URP post-processing.");

            Debug.Log("[SEAM-TEST] PASSED: Saved scene volume profile persists ACES, Bloom, Vignette, and camera post-processing.");
        }

        public static void TestWebGpuWaterCurichiSeam()
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urpAsset))
                throw new Exception("[SEAM FAIL] Active render pipeline is not UniversalRenderPipelineAsset.");

            if (!urpAsset.supportsCameraDepthTexture)
                throw new Exception("[SEAM FAIL] URP asset must have supportsCameraDepthTexture enabled for WebGpuWater.");

            if (!urpAsset.supportsCameraOpaqueTexture)
                throw new Exception("[SEAM FAIL] URP asset must have supportsCameraOpaqueTexture enabled for WebGpuWater.");

            var waterVolumeObj = GameObject.Find("ElCurichi_WaterVolume");
            if (waterVolumeObj == null)
                throw new Exception("[SEAM FAIL] ElCurichi_WaterVolume GameObject is missing from scene.");

            var wv = waterVolumeObj.GetComponent<AbstractOcclusion.WebGpuWater.WaterVolume>();
            if (wv == null)
                throw new Exception("[SEAM FAIL] ElCurichi_WaterVolume does not have a WaterVolume component.");

            var above = waterVolumeObj.transform.Find("Water (above)");
            var under = waterVolumeObj.transform.Find("Water (under)");
            if (above == null || under == null)
                throw new Exception("[SEAM FAIL] ElCurichi_WaterVolume missing surface renderers 'Water (above)' or 'Water (under)'.");

            var aboveMr = above.GetComponent<MeshRenderer>();
            var underMr = under.GetComponent<MeshRenderer>();
            if (aboveMr == null || aboveMr.sharedMaterial == null || aboveMr.sharedMaterial.shader == null || !aboveMr.sharedMaterial.shader.name.Contains("Water"))
                throw new Exception("[SEAM FAIL] Water (above) renderer is missing valid WebGpuWater material/shader.");
            if (underMr == null || underMr.sharedMaterial == null || underMr.sharedMaterial.shader == null || !underMr.sharedMaterial.shader.name.Contains("Water"))
                throw new Exception("[SEAM FAIL] Water (under) renderer is missing valid WebGpuWater material/shader.");

            var curichiWater = GameObject.Find("ElCurichi_Water");
            if (curichiWater == null)
                throw new Exception("[SEAM FAIL] ElCurichi_Water is missing from scene.");

            var col = curichiWater.GetComponent<BoxCollider>();
            if (col == null || !col.isTrigger)
                throw new Exception("[SEAM FAIL] ElCurichi_Water must retain its trigger BoxCollider for immersion.");

            var waterZone = curichiWater.GetComponent<FicctModulo236.Architecture.WaterZone>();
            if (waterZone == null)
                throw new Exception("[SEAM FAIL] ElCurichi_Water must retain its WaterZone component.");

            var curichiMr = curichiWater.GetComponent<MeshRenderer>();
            if (curichiMr != null && curichiMr.enabled)
                throw new Exception("[SEAM FAIL] ElCurichi_Water placeholder MeshRenderer should be disabled to prevent z-fighting with WaterVolume.");

            var player = GameObject.Find("Player_FirstPerson");
            if (player != null)
            {
                var interactable = player.GetComponent<AbstractOcclusion.WebGpuWater.WaterInteractable>();
                if (interactable == null)
                    throw new Exception("[SEAM FAIL] Player_FirstPerson does not have WaterInteractable attached.");
            }

            Debug.Log("[SEAM-TEST] PASSED: WebGpuWater Curichi lagoon integration, URP textures, and player interaction verified.");
        }

        public static void TestBuiltInFallbackConvertsTransientMaterials()
        {
            Shader urpShader = Shader.Find("Universal Render Pipeline/Lit");
            if (urpShader == null)
                throw new Exception("[SEAM FAIL] URP/Lit shader is unavailable for the Built-in conversion test.");

            var transparent = new Material(urpShader);
            var opaque = new Material(urpShader);
            var texture = new Texture2D(2, 2);
            try
            {
                Color expectedColor = new Color(0.56f, 0.72f, 0.82f, 0.38f);
                Color expectedEmission = new Color(0.4f, 0.6f, 0.8f, 1f);
                Vector2 expectedScale = new Vector2(2f, 3f);
                Vector2 expectedOffset = new Vector2(0.25f, -0.5f);
                transparent.SetFloat("_Surface", 1f);
                transparent.SetFloat("_Blend", 0f);
                transparent.SetColor("_BaseColor", expectedColor);
                transparent.SetTexture("_BaseMap", texture);
                transparent.SetTextureScale("_BaseMap", expectedScale);
                transparent.SetTextureOffset("_BaseMap", expectedOffset);
                transparent.SetFloat("_Smoothness", 0.88f);
                transparent.SetFloat("_Metallic", 0.08f);
                transparent.SetColor("_EmissionColor", expectedEmission);
                transparent.EnableKeyword("_EMISSION");

                if (!FicctUrpPipelineSetup.TryRevertMaterialToBuiltIn(transparent, out string reason))
                    throw new Exception($"[SEAM FAIL] Transparent URP material conversion failed: {reason}");

                if (transparent.shader == null || transparent.shader.name != "Standard" ||
                    Mathf.Abs(transparent.GetFloat("_Mode") - 2f) > 0.001f ||
                    !transparent.IsKeywordEnabled("_ALPHABLEND_ON") ||
                    transparent.GetColor("_Color") != expectedColor || transparent.GetTexture("_MainTex") != texture ||
                    transparent.GetTextureScale("_MainTex") != expectedScale ||
                    transparent.GetTextureOffset("_MainTex") != expectedOffset ||
                    Mathf.Abs(transparent.GetFloat("_Glossiness") - 0.88f) > 0.001f ||
                    Mathf.Abs(transparent.GetFloat("_Metallic") - 0.08f) > 0.001f ||
                    !transparent.IsKeywordEnabled("_EMISSION") || transparent.GetColor("_EmissionColor") != expectedEmission)
                    throw new Exception("[SEAM FAIL] Built-in conversion did not preserve transparent material properties.");

                opaque.SetFloat("_Surface", 0f);
                opaque.SetColor("_BaseColor", Color.white);
                if (!FicctUrpPipelineSetup.TryRevertMaterialToBuiltIn(opaque, out reason) ||
                    opaque.shader == null || opaque.shader.name != "Standard" ||
                    Mathf.Abs(opaque.GetFloat("_Mode")) > 0.001f)
                    throw new Exception("[SEAM FAIL] Built-in conversion did not restore an opaque URP material.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(transparent);
                UnityEngine.Object.DestroyImmediate(opaque);
                UnityEngine.Object.DestroyImmediate(texture);
            }

            Debug.Log("[SEAM-TEST] PASSED: Built-in conversion preserves opaque and transparent material properties in memory.");
        }

        public static void TestBuiltInFallbackRejectsUnsupportedBlendWithoutPartialChanges()
        {
            Shader urpShader = Shader.Find("Universal Render Pipeline/Lit");
            if (urpShader == null)
                throw new Exception("[SEAM FAIL] URP/Lit shader is unavailable for the Built-in rejection test.");

            var material = new Material(urpShader);
            try
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 2f);
                material.SetColor("_BaseColor", new Color(0.2f, 0.3f, 0.4f, 0.5f));
                Shader originalShader = material.shader;
                Color originalColor = material.GetColor("_BaseColor");

                if (FicctUrpPipelineSetup.TryRevertMaterialToBuiltIn(material, out string reason) ||
                    material.shader != originalShader || Mathf.Abs(material.GetFloat("_Blend") - 2f) > 0.001f ||
                    material.GetColor("_BaseColor") != originalColor || string.IsNullOrEmpty(reason))
                    throw new Exception("[SEAM FAIL] Unsupported fallback mode must be rejected without changing the material.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(material);
            }

            Debug.Log("[SEAM-TEST] PASSED: Unsupported Built-in fallback mode is rejected without partial conversion.");
        }

        public static void TestTextureThemeSwitcherAndOptionsHudSeam()
        {
            var testObj = new GameObject("TestTextureThemeObj");
            bool hadEventSystem = UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() != null;
            try
            {
                testObj.AddComponent<FirstPersonController>();
                var switcher = testObj.AddComponent<TextureThemeSwitcher>();
                var hud = testObj.GetComponent<PlayerHUD>();
                hud.EnsureUI();
                hud.BindThemeSwitcher(switcher);

                if (switcher.CurrentProfile != TextureThemeProfile.ProceduralOriginal)
                    throw new Exception($"[SEAM FAIL] Expected default profile ProceduralOriginal, got {switcher.CurrentProfile}");

                bool eventFired = false;
                System.Action<TextureThemeProfile> handler = (p) => { eventFired = true; };
                TextureThemeSwitcher.OnProfileChanged += handler;

                try
                {
                    hud.SwitchTheme(TextureThemeProfile.PbrOpenSource);
                    if (switcher.CurrentProfile != TextureThemeProfile.PbrOpenSource)
                        throw new Exception($"[SEAM FAIL] SwitchTheme did not switch to PbrOpenSource. Current: {switcher.CurrentProfile}");

                    if (!eventFired)
                        throw new Exception("[SEAM FAIL] OnProfileChanged event was not fired when switching to PbrOpenSource.");

                    if (hud.CurrentTextureTheme != TextureThemeProfile.PbrOpenSource)
                        throw new Exception($"[SEAM FAIL] HUD CurrentTextureTheme does not match switcher: {hud.CurrentTextureTheme}");

                    switcher.ToggleProfile();
                    if (switcher.CurrentProfile != TextureThemeProfile.ProceduralOriginal)
                        throw new Exception($"[SEAM FAIL] ToggleProfile did not toggle back to ProceduralOriginal. Current: {switcher.CurrentProfile}");
                }
                finally
                {
                    TextureThemeSwitcher.OnProfileChanged -= handler;
                }

                // Verify Options HUD UI elements
                var optionsPanel = hud.HudCanvas.transform.Find("OptionsPanel");
                if (optionsPanel == null)
                    throw new Exception("[SEAM FAIL] OptionsPanel not found in PlayerHUD canvas.");

                var opt1Btn = optionsPanel.Find("Opt1_ActualBtn");
                var opt2Btn = optionsPanel.Find("Opt2_PbrBtn");
                if (opt1Btn == null || opt2Btn == null)
                    throw new Exception("[SEAM FAIL] OptionsPanel missing Option 1 or Option 2 buttons.");

                Debug.Log("[SEAM-TEST] PASSED: TextureThemeSwitcher and Options HUD seam verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(testObj);
                DestroyEventSystemIfCreated(hadEventSystem);
            }
        }

        public static void TestPbrFoliageAlphaClipConfiguration()
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null)
                throw new Exception("[SEAM FAIL] URP/Lit shader not found for foliage alpha-clip test.");

            var material = new Material(litShader);
            try
            {
                int originalRenderQueue = material.renderQueue;
                var method = typeof(TextureThemeSwitcher).GetMethod(
                    "EnableAlphaClip",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                if (method == null)
                    throw new Exception("[SEAM FAIL] TextureThemeSwitcher alpha-clip helper was not found.");

                const float cutoff = 0.42f;
                method.Invoke(null, new object[] { material, cutoff });

                if (Mathf.Abs(material.GetFloat("_Surface")) > 0.001f ||
                    Mathf.Abs(material.GetFloat("_AlphaClip") - 1f) > 0.001f ||
                    Mathf.Abs(material.GetFloat("_Cutoff") - cutoff) > 0.001f)
                    throw new Exception("[SEAM FAIL] Foliage alpha-clip material properties were not configured.");

                if (!material.IsKeywordEnabled("_ALPHATEST_ON") ||
                    material.renderQueue != (int)RenderQueue.AlphaTest ||
                    material.GetTag("RenderType", false, "") != "TransparentCutout")
                    throw new Exception("[SEAM FAIL] Foliage alpha-clip keyword, queue, or render tag is incorrect.");

                var snapshotType = typeof(TextureThemeSwitcher).GetNestedType(
                    "MaterialSnapshot",
                    System.Reflection.BindingFlags.NonPublic);
                object snapshot = Activator.CreateInstance(snapshotType, true);
                var snapshotFlags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
                snapshotType.GetField("Surface", snapshotFlags).SetValue(snapshot, 0f);
                snapshotType.GetField("AlphaClip", snapshotFlags).SetValue(snapshot, 0f);
                snapshotType.GetField("AlphaCutoff", snapshotFlags).SetValue(snapshot, 0.5f);
                snapshotType.GetField("AlphaTestKeyword", snapshotFlags).SetValue(snapshot, false);
                snapshotType.GetField("RenderQueue", snapshotFlags).SetValue(snapshot, originalRenderQueue);
                snapshotType.GetField("RenderTypeTag", snapshotFlags).SetValue(snapshot, "Opaque");

                var restore = typeof(TextureThemeSwitcher).GetMethod(
                    "RestoreAlphaClipState",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                if (restore == null)
                    throw new Exception("[SEAM FAIL] TextureThemeSwitcher alpha-clip restore helper was not found.");
                restore.Invoke(null, new object[] { material, snapshot });

                if (Mathf.Abs(material.GetFloat("_AlphaClip")) > 0.001f ||
                    Mathf.Abs(material.GetFloat("_Cutoff") - 0.5f) > 0.001f ||
                    material.IsKeywordEnabled("_ALPHATEST_ON") ||
                    material.renderQueue != originalRenderQueue ||
                    material.GetTag("RenderType", false, "") != "Opaque")
                    throw new Exception("[SEAM FAIL] Procedural material state was not restored after alpha clipping.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(material);
            }

            Debug.Log("[SEAM-TEST] PASSED: PBR foliage alpha clipping uses the URP cutout surface contract.");
        }

        #endregion
    }
}
