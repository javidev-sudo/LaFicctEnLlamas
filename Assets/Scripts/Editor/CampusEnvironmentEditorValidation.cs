using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using FicctModulo236.Architecture;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Runs the campus builder in a temporary additive scene without saving or replacing the open scene.
    /// </summary>
    public static class CampusEnvironmentEditorValidation
    {
        [MenuItem("FICCT/Validate Campus Environment Builder")]
        public static void ValidateBuilderInIsolatedScene()
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene previewScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(previewScene);
                AmbientMode ambientModeBefore = RenderSettings.ambientMode;
                Color ambientLightBefore = RenderSettings.ambientLight;
                float ambientIntensityBefore = RenderSettings.ambientIntensity;
                Material skyboxBefore = RenderSettings.skybox;
                CampusEnvironmentLayout layout = CampusEnvironmentLayout.LoadFromResources();
                var materials = new MaterialLibrary();
                var root = new GameObject("CampusEnvironmentValidationRoot");
                new ExteriorBuilder(materials).Build(root.transform);
                new InteriorBuilder(materials).Build(root.transform);
                GameObject site = new CampusSiteBuilder(materials).Build(root.transform);
                string[] expectedExistingGroups =
                {
                    "GroundPlanes", "EastWalkwayCanopy", "StudyArea", "OldCampusBuilding_PlazaWest",
                    "RearPlazaAndFutsalCourt", "Building225_AcrossRoad", "ParkingLotEast", "TreesAndShade"
                };
                foreach (string groupName in expectedExistingGroups)
                {
                    if (site.transform.Find(groupName) == null)
                        throw new InvalidOperationException($"CampusSiteBuilder omitted existing group: {groupName}.");
                }

                Transform environment = site.transform.Find("MappedCampusEnvironment");
                if (environment == null)
                    throw new InvalidOperationException("CampusSiteBuilder did not add the mapped environment as a sibling overlay.");

                MeshRenderer[] renderers = environment.GetComponentsInChildren<MeshRenderer>(true);
                if (renderers.Length < 3)
                    throw new InvalidOperationException("Campus builder did not create the ground, roads, pavements, and lagoon meshes.");
                foreach (MeshRenderer renderer in renderers)
                {
                    MeshFilter filter = renderer.GetComponent<MeshFilter>();
                    if (filter == null || filter.sharedMesh == null || renderer.sharedMaterial == null)
                        throw new InvalidOperationException($"Generated mesh is incomplete: {renderer.name}.");
                    if (filter.sharedMesh.triangles.Length < 3)
                        throw new InvalidOperationException($"Generated surface is empty: {renderer.name}.");
                    Vector3[] normals = filter.sharedMesh.normals;
                    for (int i = 0; i < normals.Length; i++)
                    {
                        if (Vector3.Dot(normals[i], Vector3.up) < 0.95f)
                            throw new InvalidOperationException($"Generated surface has an inverted or non-planar normal: {renderer.name}.");
                    }
                }

                if (environment.Find("RoadNetworkMesh") == null ||
                    environment.Find("PavementNetworkMesh") == null ||
                    environment.Find("ElCurichi_Water") == null)
                    throw new InvalidOperationException("A required campus surface is missing from the generated hierarchy.");

                ValidateNoOverlayTrianglesOverM236(
                    environment,
                    root.transform.Find("ExteriorShell"),
                    root.transform.Find("InteriorBuilding"));
                ValidateCampusNightFillIsolation(root.transform, environment);
                if (RenderSettings.ambientMode != ambientModeBefore ||
                    RenderSettings.ambientLight != ambientLightBefore ||
                    !Mathf.Approximately(RenderSettings.ambientIntensity, ambientIntensityBefore) ||
                    RenderSettings.skybox != skyboxBefore)
                    throw new InvalidOperationException("Campus environment changed global ambient lighting settings.");
                ValidateRoadNetworkCoverage(environment, layout);
                ValidateBendSidewalkClearance(environment, layout);
                ValidateRoundaboutSidewalkClearance(environment, layout);
                ValidateRoundaboutPavementCoverage(environment, layout);

                MeshCollider[] colliders = environment.GetComponentsInChildren<MeshCollider>(true);
                if (colliders.Length < 3)
                    throw new InvalidOperationException("Campus walkable surfaces are missing mesh colliders.");

                Debug.Log($"[CAMPUS-ENV] Layout and mesh builder passed in a temporary scene: {renderers.Length} renderers, {colliders.Length} mesh colliders, {layout.roads.Length} mapped road segments.");
            }
            finally
            {
                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                    SceneManager.SetActiveScene(previousActiveScene);
                if (previewScene.IsValid() && previewScene.isLoaded)
                    EditorSceneManager.CloseScene(previewScene, true);
            }
        }

        private static void ValidateCampusNightFillIsolation(Transform siteRoot, Transform environment)
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline) ||
                !pipeline.useRenderingLayers)
                throw new InvalidOperationException("URP must enable Rendering Layers for isolated campus lighting.");

            string[] renderingLayerNames = pipeline.renderingLayerMaskNames;
            if (renderingLayerNames == null || renderingLayerNames.Length < 2 ||
                renderingLayerNames[0] != "Default" || renderingLayerNames[1] != "Campus Night Fill")
                throw new InvalidOperationException(
                    "URP global settings must define Campus Night Fill as the second rendering layer after Default.");

            const uint existingSceneLayer = 1u;
            const uint campusFillRendererLayer = 1u << 1;
            const int campusFillLightLayer = 1 << 1;
            const uint campusSurfaceLayers = existingSceneLayer | campusFillRendererLayer;

            foreach (Renderer renderer in environment.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.renderingLayerMask != campusSurfaceLayers)
                    throw new InvalidOperationException($"Campus surface must retain existing lighting and accept only the campus fill layer: {renderer.name}.");
            }

            Light[] campusLights = environment.GetComponentsInChildren<Light>(true);
            UniversalAdditionalLightData fillLightData = campusLights.Length == 1
                ? campusLights[0].GetComponent<UniversalAdditionalLightData>()
                : null;
            if (campusLights.Length != 1 || campusLights[0].name != "CampusEnvironmentNightFill" ||
                campusLights[0].type != LightType.Directional ||
                campusLights[0].renderingLayerMask != campusFillLightLayer ||
                fillLightData == null || fillLightData.renderingLayers.value != (uint)campusFillLightLayer ||
                campusLights[0].shadows != LightShadows.None ||
                campusLights[0].intensity <= 0f || campusLights[0].intensity > 1f)
                throw new InvalidOperationException("Campus night fill must be one bounded, non-shadowing light on the campus-only rendering layer.");

            foreach (Renderer renderer in siteRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.transform.IsChildOf(environment)) continue;
                if (renderer.renderingLayerMask != existingSceneLayer)
                    throw new InvalidOperationException($"Existing campus/FICCT renderer was moved off its original lighting layer: {renderer.name}.");
            }

            foreach (Light light in siteRoot.GetComponentsInChildren<Light>(true))
            {
                if (light.transform.IsChildOf(environment)) continue;
                UniversalAdditionalLightData additionalLightData = light.GetComponent<UniversalAdditionalLightData>();
                uint additionalRenderingLayers = additionalLightData != null
                    ? additionalLightData.renderingLayers.value
                    : existingSceneLayer;
                if (light.renderingLayerMask != existingSceneLayer || additionalRenderingLayers != existingSceneLayer)
                    throw new InvalidOperationException($"Existing campus/FICCT light was changed by the local fill: {light.name}.");
            }
        }

        [MenuItem("FICCT/Validate Campus Roundabout Joins (Temporary)")]
        public static void ValidateRoundaboutJoinsAgainstCurrentScene()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid() || !activeScene.isLoaded || string.IsNullOrEmpty(activeScene.path))
                throw new InvalidOperationException("Roundabout validation requires the saved active scene.");
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Roundabout validation must run in Edit Mode.");

            bool wasDirty = activeScene.isDirty;
            GameObject temporaryRoot = new GameObject("CampusRoundaboutJoinValidationTemporaryRoot")
            {
                hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
            };
            try
            {
                CampusEnvironmentLayout layout = CampusEnvironmentLayout.LoadFromResources();
                List<Bounds> protectedBounds = GetCurrentSceneProtectedBounds(activeScene);
                var builder = new CampusEnvironmentBuilder(new MaterialLibrary(), layout, protectedBounds);
                GameObject environment = builder.Build(temporaryRoot.transform);
                environment.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
                ValidateRoundaboutPavementCoverage(environment.transform, layout);
            }
            finally
            {
                if (temporaryRoot != null) UnityEngine.Object.DestroyImmediate(temporaryRoot);
                if (activeScene.isDirty != wasDirty)
                    Debug.LogError("Temporary roundabout validation changed the saved scene's dirty state.");
            }
        }

        private static List<Bounds> GetCurrentSceneProtectedBounds(Scene scene)
        {
            const float GroundY = -0.38f;
            const float SidewalkY = -0.31f;
            const float SurfaceBoundsTolerance = 0.02f;
            var protectedBounds = new List<Bounds>();
            foreach (GameObject sceneRoot in scene.GetRootGameObjects())
            {
                foreach (Renderer renderer in sceneRoot.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer.gameObject.name == "CampusBaseGround") continue;
                    Bounds bounds = renderer.bounds;
                    if (bounds.max.y < GroundY - SurfaceBoundsTolerance ||
                        bounds.min.y > SidewalkY + SurfaceBoundsTolerance) continue;
                    protectedBounds.Add(bounds);
                }
            }

            AddNamedSceneEnvelope(scene, "ExteriorShell", protectedBounds);
            AddNamedSceneEnvelope(scene, "InteriorBuilding", protectedBounds);
            return protectedBounds;
        }

        private static void AddNamedSceneEnvelope(Scene scene, string groupName, List<Bounds> bounds)
        {
            Transform group = null;
            foreach (GameObject sceneRoot in scene.GetRootGameObjects())
            {
                foreach (Transform candidate in sceneRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (candidate.name != groupName) continue;
                    group = candidate;
                    break;
                }
                if (group != null) break;
            }

            if (group == null) return;
            Renderer[] renderers = group.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            Bounds envelope = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) envelope.Encapsulate(renderers[i].bounds);
            bounds.Add(envelope);
        }

        private static void ValidateNoOverlayTrianglesOverM236(
            Transform environment, Transform exteriorShell, Transform interiorBuilding)
        {
            Bounds[] m236Bounds =
            {
                GetRendererEnvelope(exteriorShell, "ExteriorShell"),
                GetRendererEnvelope(interiorBuilding, "InteriorBuilding")
            };

            foreach (MeshFilter filter in environment.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null) continue;
                Vector3[] vertices = mesh.vertices;
                int[] triangles = mesh.triangles;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 first = filter.transform.TransformPoint(vertices[triangles[i]]);
                    Vector3 second = filter.transform.TransformPoint(vertices[triangles[i + 1]]);
                    Vector3 third = filter.transform.TransformPoint(vertices[triangles[i + 2]]);
                    for (int j = 0; j < m236Bounds.Length; j++)
                    {
                        if (TriangleOverlapsBoundsXZ(first, second, third, m236Bounds[j]))
                        {
                            throw new InvalidOperationException(
                                $"Generated overlay triangle in {filter.name} overlaps immutable M236 bounds.");
                        }
                    }
                }
            }
        }

        private static void ValidateRoadNetworkCoverage(Transform environment, CampusEnvironmentLayout layout)
        {
            Transform roadObject = environment.Find("RoadNetworkMesh");
            MeshFilter roadFilter = roadObject != null ? roadObject.GetComponent<MeshFilter>() : null;
            Mesh mesh = roadFilter != null ? roadFilter.sharedMesh : null;
            if (mesh == null)
                throw new InvalidOperationException("Generated road network has no asphalt mesh.");
            if (layout.roads == null || layout.roads.Length == 0)
                throw new InvalidOperationException("Mapped road network has no source paths.");

            Vector3[] localVertices = mesh.vertices;
            var worldVertices = new Vector3[localVertices.Length];
            for (int i = 0; i < localVertices.Length; i++)
                worldVertices[i] = roadFilter.transform.TransformPoint(localVertices[i]);

            int[] triangles = mesh.triangles;
            int totalSamples = 0;
            foreach (CampusRoad mappedRoad in layout.roads)
            {
                if (mappedRoad == null || mappedRoad.points == null || mappedRoad.points.Length < 2)
                    throw new InvalidOperationException("A mapped road is missing its source path.");

                int roadSamples = 0;
                for (int segment = 0; segment < mappedRoad.points.Length - 1; segment++)
                {
                    Vector3 start = layout.ToWorld(mappedRoad.points[segment], -0.36f);
                    Vector3 end = layout.ToWorld(mappedRoad.points[segment + 1], -0.36f);
                    int subdivisions = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(start, end) / 0.5f));
                    for (int step = segment == 0 ? 0 : 1; step <= subdivisions; step++)
                    {
                        Vector3 sample = Vector3.Lerp(start, end, step / (float)subdivisions);
                        if (!MeshContainsPointXZ(sample, worldVertices, triangles))
                            throw new InvalidOperationException(
                                $"Generated road {mappedRoad.id} has a mesh gap at world position ({sample.x:F2}, {sample.z:F2}).");
                        roadSamples++;
                    }
                }

                totalSamples += roadSamples;
                Debug.Log($"[CAMPUS-ENV] Road centerline covered: {mappedRoad.id}, samples={roadSamples}.");
            }

            Debug.Log($"[CAMPUS-ENV] All {layout.roads.Length} mapped road centerlines covered across {totalSamples} samples.");
        }

        private static void ValidateBendSidewalkClearance(Transform environment, CampusEnvironmentLayout layout)
        {
            const float SidewalkY = -0.31f;
            const float CurbWidth = 0.25f;
            const float HeightTolerance = 0.002f;
            Transform roadObject = environment.Find("RoadNetworkMesh");
            Transform pavementObject = environment.Find("PavementNetworkMesh");
            MeshFilter roadFilter = roadObject != null ? roadObject.GetComponent<MeshFilter>() : null;
            MeshFilter pavementFilter = pavementObject != null ? pavementObject.GetComponent<MeshFilter>() : null;
            Mesh roadMesh = roadFilter != null ? roadFilter.sharedMesh : null;
            Mesh pavementMesh = pavementFilter != null ? pavementFilter.sharedMesh : null;
            if (roadMesh == null || pavementMesh == null)
                throw new InvalidOperationException("Bend validation requires both road and pavement meshes.");

            Vector3[] roadVertices = roadMesh.vertices;
            for (int i = 0; i < roadVertices.Length; i++)
                roadVertices[i] = roadFilter.transform.TransformPoint(roadVertices[i]);
            int[] roadTriangles = roadMesh.triangles;
            Vector3[] pavementVertices = pavementMesh.vertices;
            for (int i = 0; i < pavementVertices.Length; i++)
                pavementVertices[i] = pavementFilter.transform.TransformPoint(pavementVertices[i]);
            int[] pavementTriangles = pavementMesh.triangles;

            int checkedBends = 0;
            foreach (CampusNode node in layout.nodes)
            {
                if (node.kind != "bend") continue;
                Vector3 center = layout.ToWorld(node.point, SidewalkY);
                float checkRadius = 0f;
                foreach (CampusRoad road in layout.roads)
                {
                    if (road.fromNode != node.id && road.toNode != node.id) continue;
                    checkRadius = Mathf.Max(checkRadius,
                        road.widthMeters * 0.5f + CurbWidth + road.sidewalkWidthMeters + 0.5f);
                }

                for (int i = 0; i < pavementTriangles.Length; i += 3)
                {
                    Vector3 first = pavementVertices[pavementTriangles[i]];
                    Vector3 second = pavementVertices[pavementTriangles[i + 1]];
                    Vector3 third = pavementVertices[pavementTriangles[i + 2]];
                    if (Mathf.Abs((first.y + second.y + third.y) / 3f - SidewalkY) > HeightTolerance)
                        continue;

                    Vector3 centroid = (first + second + third) / 3f;
                    if (Vector2.Distance(new Vector2(center.x, center.z), new Vector2(centroid.x, centroid.z)) > checkRadius)
                        continue;

                    if (MeshContainsPointXZ(centroid, roadVertices, roadTriangles))
                        throw new InvalidOperationException(
                            $"A sidewalk triangle crosses asphalt near bend {node.id} at ({centroid.x:F2}, {centroid.z:F2}).");
                }
                checkedBends++;
            }

            Debug.Log($"[CAMPUS-ENV] Sidewalk bands stay outside asphalt at {checkedBends} mapped bends.");
        }

        private static void ValidateRoundaboutSidewalkClearance(Transform environment, CampusEnvironmentLayout layout)
        {
            const float SidewalkY = -0.31f;
            const float CurbWidth = 0.25f;
            const float RoundaboutSidewalkWidth = 2f;
            Transform pavementObject = environment.Find("PavementNetworkMesh");
            MeshFilter pavementFilter = pavementObject != null ? pavementObject.GetComponent<MeshFilter>() : null;
            Mesh pavementMesh = pavementFilter != null ? pavementFilter.sharedMesh : null;
            if (pavementMesh == null)
                throw new InvalidOperationException("Roundabout validation requires the pavement mesh.");

            Vector3[] pavementVertices = pavementMesh.vertices;
            for (int i = 0; i < pavementVertices.Length; i++)
                pavementVertices[i] = pavementFilter.transform.TransformPoint(pavementVertices[i]);
            int[] pavementTriangles = pavementMesh.triangles;

            int checkedEntries = 0;
            foreach (CampusNode node in layout.nodes)
            {
                if (node.kind != "roundabout") continue;
                Vector3 center = layout.ToWorld(node.point, SidewalkY);
                float crossingRadius = node.outerRadiusPixels * layout.metersPerPixel +
                    CurbWidth + RoundaboutSidewalkWidth * 0.5f;
                foreach (CampusRoad road in layout.roads)
                {
                    bool startsAtRoundabout = road.fromNode == node.id;
                    if (!startsAtRoundabout && road.toNode != node.id) continue;
                    if (!TryFindRoadPointAtRadius(layout, node, road, crossingRadius, SidewalkY,
                            out Vector3 crossing, out Vector3 direction))
                        throw new InvalidOperationException(
                            $"Road {road.id} has no centerline crossing through the sidewalk ring at roundabout {node.id}.");

                    Vector3 lateral = new Vector3(-direction.z, 0f, direction.x);
                    float laneEdge = road.widthMeters * 0.5f - 0.25f;
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Vector3 laneSample = crossing + lateral * laneEdge * side;
                        if (MeshContainsPointXZ(laneSample, pavementVertices, pavementTriangles))
                            throw new InvalidOperationException(
                                $"Roundabout sidewalk overlaps the asphalt lane edge for {road.id} at {node.id}.");
                    }
                    checkedEntries++;
                }
            }

            Debug.Log($"[CAMPUS-ENV] Roundabout sidewalk openings clear {checkedEntries} road entries.");
        }

        private static void ValidateRoundaboutPavementCoverage(Transform environment, CampusEnvironmentLayout layout)
        {
            const float SidewalkY = -0.31f;
            const float CurbWidth = 0.25f;
            const float RoundaboutSidewalkWidth = 2.0f;
            const float SampleStepMeters = 0.2f;
            const float RingEdgeMarginMeters = 0.1f;
            Transform pavementObject = environment.Find("PavementNetworkMesh");
            MeshFilter pavementFilter = pavementObject != null ? pavementObject.GetComponent<MeshFilter>() : null;
            Mesh pavementMesh = pavementFilter != null ? pavementFilter.sharedMesh : null;
            if (pavementMesh == null)
                throw new InvalidOperationException("Roundabout coverage validation requires the pavement mesh.");

            Vector3[] vertices = pavementMesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = pavementFilter.transform.TransformPoint(vertices[i]);
            int[] triangles = pavementMesh.triangles;
            int checkedSamples = 0;

            foreach (CampusNode node in layout.nodes)
            {
                if (node.kind != "roundabout") continue;
                Vector3 center = layout.ToWorld(node.point, SidewalkY);
                float innerRadius = node.outerRadiusPixels * layout.metersPerPixel;
                float outerRadius = innerRadius + CurbWidth + RoundaboutSidewalkWidth;
                float sampleInnerRadius = innerRadius + RingEdgeMarginMeters;
                float sampleOuterRadius = outerRadius - RingEdgeMarginMeters;
                int radialSteps = Mathf.Max(1, Mathf.CeilToInt(
                    (sampleOuterRadius - sampleInnerRadius) / SampleStepMeters));
                int angularSteps = Mathf.Max(96, Mathf.CeilToInt(
                    Mathf.PI * 2f * sampleOuterRadius / SampleStepMeters));
                int[] localTriangles = GetTrianglesOverlappingBoundsXZ(vertices, triangles,
                    center, sampleOuterRadius + 1f);

                for (int radialIndex = 0; radialIndex < radialSteps; radialIndex++)
                {
                    float radius = Mathf.Lerp(sampleInnerRadius, sampleOuterRadius,
                        (radialIndex + 0.5f) / radialSteps);
                    for (int angleIndex = 0; angleIndex < angularSteps; angleIndex++)
                    {
                        float angle = angleIndex * Mathf.PI * 2f / angularSteps;
                        Vector3 sample = new Vector3(
                            center.x + Mathf.Cos(angle) * radius,
                            SidewalkY,
                            center.z + Mathf.Sin(angle) * radius);
                        if (IsWithinRoundaboutRoadAndCurb(sample, node, layout, CurbWidth)) continue;
                        if (!MeshContainsPointAtHeightXZ(sample, SidewalkY, vertices, localTriangles))
                            throw new InvalidOperationException(
                                $"Roundabout {node.id} has a pavement gap at " +
                                $"({sample.x:F2}, {sample.z:F2}).");
                        checkedSamples++;
                    }
                }
            }

            Debug.Log($"[CAMPUS-ENV] Roundabout pavement joins covered {checkedSamples} annulus samples.");
        }

        private static int[] GetTrianglesOverlappingBoundsXZ(
            Vector3[] vertices, int[] triangles, Vector3 center, float radius)
        {
            float minX = center.x - radius;
            float maxX = center.x + radius;
            float minZ = center.z - radius;
            float maxZ = center.z + radius;
            var localTriangles = new List<int>();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 first = vertices[triangles[i]];
                Vector3 second = vertices[triangles[i + 1]];
                Vector3 third = vertices[triangles[i + 2]];
                if (Mathf.Max(first.x, Mathf.Max(second.x, third.x)) < minX ||
                    Mathf.Min(first.x, Mathf.Min(second.x, third.x)) > maxX ||
                    Mathf.Max(first.z, Mathf.Max(second.z, third.z)) < minZ ||
                    Mathf.Min(first.z, Mathf.Min(second.z, third.z)) > maxZ)
                    continue;

                localTriangles.Add(triangles[i]);
                localTriangles.Add(triangles[i + 1]);
                localTriangles.Add(triangles[i + 2]);
            }
            return localTriangles.ToArray();
        }

        private static bool MeshContainsPointAtHeightXZ(
            Vector3 point, float expectedHeight, Vector3[] vertices, int[] triangles)
        {
            const float tolerance = 0.01f;
            const float barycentricTolerance = 0.001f;
            const float heightTolerance = 0.015f;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 first = vertices[triangles[i]];
                Vector3 second = vertices[triangles[i + 1]];
                Vector3 third = vertices[triangles[i + 2]];
                float minX = Mathf.Min(first.x, Mathf.Min(second.x, third.x)) - tolerance;
                float maxX = Mathf.Max(first.x, Mathf.Max(second.x, third.x)) + tolerance;
                float minZ = Mathf.Min(first.z, Mathf.Min(second.z, third.z)) - tolerance;
                float maxZ = Mathf.Max(first.z, Mathf.Max(second.z, third.z)) + tolerance;
                if (point.x < minX || point.x > maxX || point.z < minZ || point.z > maxZ)
                    continue;

                float denominator = (second.z - third.z) * (first.x - third.x) +
                    (third.x - second.x) * (first.z - third.z);
                if (Mathf.Abs(denominator) < 0.000001f) continue;
                float firstWeight = ((second.z - third.z) * (point.x - third.x) +
                    (third.x - second.x) * (point.z - third.z)) / denominator;
                float secondWeight = ((third.z - first.z) * (point.x - third.x) +
                    (first.x - third.x) * (point.z - third.z)) / denominator;
                if (firstWeight < -barycentricTolerance || secondWeight < -barycentricTolerance ||
                    firstWeight + secondWeight > 1f + barycentricTolerance)
                    continue;

                float thirdWeight = 1f - firstWeight - secondWeight;
                float height = first.y * firstWeight + second.y * secondWeight + third.y * thirdWeight;
                if (Mathf.Abs(height - expectedHeight) <= heightTolerance) return true;
            }
            return false;
        }

        private static bool IsWithinRoundaboutRoadAndCurb(
            Vector3 point, CampusNode roundabout, CampusEnvironmentLayout layout, float curbWidth)
        {
            foreach (CampusRoad road in layout.roads)
            {
                if (road.fromNode != roundabout.id && road.toNode != roundabout.id) continue;
                float halfSpan = road.widthMeters * 0.5f + curbWidth + 0.03f;
                float halfSpanSquared = halfSpan * halfSpan;
                for (int i = 0; i < road.points.Length - 1; i++)
                {
                    Vector3 start = layout.ToWorld(road.points[i], point.y);
                    Vector3 end = layout.ToWorld(road.points[i + 1], point.y);
                    Vector2 segment = new Vector2(end.x - start.x, end.z - start.z);
                    Vector2 offset = new Vector2(point.x - start.x, point.z - start.z);
                    float denominator = segment.sqrMagnitude;
                    float along = denominator > 0.0001f
                        ? Mathf.Clamp01(Vector2.Dot(offset, segment) / denominator)
                        : 0f;
                    Vector2 nearest = new Vector2(start.x, start.z) + segment * along;
                    if ((new Vector2(point.x, point.z) - nearest).sqrMagnitude <= halfSpanSquared)
                        return true;
                }
            }

            return false;
        }

        private static bool TryFindRoadPointAtRadius(
            CampusEnvironmentLayout layout, CampusNode roundabout, CampusRoad road,
            float radius, float y, out Vector3 crossing, out Vector3 direction)
        {
            bool forward = road.fromNode == roundabout.id;
            int index = forward ? 0 : road.points.Length - 1;
            int step = forward ? 1 : -1;
            Vector3 center = layout.ToWorld(roundabout.point, y);
            Vector3 previous = layout.ToWorld(road.points[index], y);
            for (int nextIndex = index + step; nextIndex >= 0 && nextIndex < road.points.Length; nextIndex += step)
            {
                Vector3 next = layout.ToWorld(road.points[nextIndex], y);
                float previousDistance = Vector2.Distance(
                    new Vector2(center.x, center.z), new Vector2(previous.x, previous.z));
                float nextDistance = Vector2.Distance(
                    new Vector2(center.x, center.z), new Vector2(next.x, next.z));
                if (previousDistance <= radius && nextDistance >= radius)
                {
                    float low = 0f;
                    float high = 1f;
                    for (int iteration = 0; iteration < 20; iteration++)
                    {
                        float middle = (low + high) * 0.5f;
                        Vector3 candidate = Vector3.Lerp(previous, next, middle);
                        float distance = Vector2.Distance(
                            new Vector2(center.x, center.z), new Vector2(candidate.x, candidate.z));
                        if (distance < radius) low = middle;
                        else high = middle;
                    }
                    crossing = Vector3.Lerp(previous, next, (low + high) * 0.5f);
                    direction = next - previous;
                    direction.y = 0f;
                    direction.Normalize();
                    return true;
                }
                previous = next;
            }

            crossing = default;
            direction = default;
            return false;
        }

        private static bool MeshContainsPointXZ(Vector3 point, Vector3[] vertices, int[] triangles)
        {
            const float tolerance = 0.01f;
            const float barycentricTolerance = 0.001f;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 first = vertices[triangles[i]];
                Vector3 second = vertices[triangles[i + 1]];
                Vector3 third = vertices[triangles[i + 2]];
                float minX = Mathf.Min(first.x, Mathf.Min(second.x, third.x)) - tolerance;
                float maxX = Mathf.Max(first.x, Mathf.Max(second.x, third.x)) + tolerance;
                float minZ = Mathf.Min(first.z, Mathf.Min(second.z, third.z)) - tolerance;
                float maxZ = Mathf.Max(first.z, Mathf.Max(second.z, third.z)) + tolerance;
                if (point.x < minX || point.x > maxX || point.z < minZ || point.z > maxZ)
                    continue;

                float denominator = (second.z - third.z) * (first.x - third.x) +
                    (third.x - second.x) * (first.z - third.z);
                if (Mathf.Abs(denominator) < 0.000001f)
                    continue;

                float firstWeight = ((second.z - third.z) * (point.x - third.x) +
                    (third.x - second.x) * (point.z - third.z)) / denominator;
                float secondWeight = ((third.z - first.z) * (point.x - third.x) +
                    (first.x - third.x) * (point.z - third.z)) / denominator;
                if (firstWeight >= -barycentricTolerance && secondWeight >= -barycentricTolerance &&
                    firstWeight + secondWeight <= 1f + barycentricTolerance)
                    return true;
            }
            return false;
        }

        private static Bounds GetRendererEnvelope(Transform group, string groupName)
        {
            if (group == null)
                throw new InvalidOperationException($"Validation preview is missing M236 group {groupName}.");

            Renderer[] renderers = group.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                throw new InvalidOperationException($"Validation preview has no renderers in M236 group {groupName}.");

            Bounds envelope = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) envelope.Encapsulate(renderers[i].bounds);
            return envelope;
        }

        private static bool TriangleOverlapsBoundsXZ(Vector3 first, Vector3 second, Vector3 third, Bounds bounds)
        {
            float minX = Mathf.Min(first.x, Mathf.Min(second.x, third.x)) - 0.2f;
            float maxX = Mathf.Max(first.x, Mathf.Max(second.x, third.x)) + 0.2f;
            float minZ = Mathf.Min(first.z, Mathf.Min(second.z, third.z)) - 0.2f;
            float maxZ = Mathf.Max(first.z, Mathf.Max(second.z, third.z)) + 0.2f;
            return maxX >= bounds.min.x && minX <= bounds.max.x &&
                maxZ >= bounds.min.z && minZ <= bounds.max.z;
        }
    }
}
