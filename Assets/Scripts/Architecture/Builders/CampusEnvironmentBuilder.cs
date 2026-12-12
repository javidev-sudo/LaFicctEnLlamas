using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Builds the map-fitted campus surfaces around the existing M236 anchor.
    /// Coordinates remain in the source map; the existing building is never moved.
    /// </summary>
    public sealed class CampusEnvironmentBuilder
    {
        internal const uint DefaultSceneRenderingLayer = 1u;
        internal const uint CampusNightFillRendererLayer = 1u << 1;
        internal const int CampusNightFillLightRenderingLayer = 1 << 1;
        internal const uint CampusSurfaceRenderingLayers = DefaultSceneRenderingLayer | CampusNightFillRendererLayer;

        private const float GroundY = -0.38f;
        private const float RoadY = -0.36f;
        private const float CurbY = -0.32f;
        private const float SidewalkY = -0.31f;
        private const float WaterY = -0.22f;
        private const float CurbWidth = 0.25f;
        private const float GrassTileMeters = 2.0f;
        private const float RoadTileMeters = 4.0f;
        private const float PavementTileMeters = 3.0f;
        private const float GroundCellMeters = 1.0f;
        private const int GroundCellsPerChunk = 64;
        private const int RoundaboutSegments = 96;
        private const float SurfaceBoundsTolerance = 0.02f;

        internal static bool IntersectsSurfaceLayer(Bounds bounds)
        {
            return bounds.max.y >= GroundY - SurfaceBoundsTolerance &&
                bounds.min.y <= SidewalkY + SurfaceBoundsTolerance;
        }

        private readonly MaterialLibrary _materials;
        private readonly CampusEnvironmentLayout _layout;
        private readonly IReadOnlyList<Bounds> _protectedBounds;

        public CampusEnvironmentBuilder(MaterialLibrary materials)
            : this(materials, CampusEnvironmentLayout.LoadFromResources(), Array.Empty<Bounds>())
        {
        }

        public CampusEnvironmentBuilder(MaterialLibrary materials, CampusEnvironmentLayout layout)
            : this(materials, layout, Array.Empty<Bounds>())
        {
        }

        public CampusEnvironmentBuilder(MaterialLibrary materials, IReadOnlyList<Bounds> protectedBounds)
            : this(materials, CampusEnvironmentLayout.LoadFromResources(), protectedBounds)
        {
        }

        public CampusEnvironmentBuilder(MaterialLibrary materials, CampusEnvironmentLayout layout,
            IReadOnlyList<Bounds> protectedBounds)
        {
            _materials = materials ?? throw new ArgumentNullException(nameof(materials));
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _protectedBounds = protectedBounds ?? Array.Empty<Bounds>();
            _layout.Validate();
        }

        public GameObject Build(Transform parent)
        {
            GameObject root = new GameObject("MappedCampusEnvironment");
            if (parent != null) root.transform.SetParent(parent, false);

            BuildLandscape(root.transform);
            BuildRoadNetwork(root.transform);
            BuildLagoon(root.transform);
            CreateCampusNightFill(root.transform);
            return root;
        }

        private static void CreateCampusNightFill(Transform parent)
        {
            var lightObject = new GameObject("CampusEnvironmentNightFill");
            lightObject.transform.SetParent(parent, false);

            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.62f, 0.67f, 0.78f);
            light.intensity = 0.35f;
            light.shadows = LightShadows.None;
            light.renderingLayerMask = CampusNightFillLightRenderingLayer;
            light.GetUniversalAdditionalLightData().renderingLayers = CampusNightFillLightRenderingLayer;
            light.transform.rotation = Quaternion.Euler(55f, 328f, 0f);
        }

        private void BuildLandscape(Transform parent)
        {
            GetPixelBounds(_layout.campusBoundary, out float minX, out float minY, out float maxX, out float maxY);
            float worldMinX = (minX - _layout.anchor.point.x) * _layout.metersPerPixel;
            float worldMaxX = (maxX - _layout.anchor.point.x) * _layout.metersPerPixel;
            float worldMinZ = (_layout.anchor.point.y - maxY) * _layout.metersPerPixel;
            float worldMaxZ = (_layout.anchor.point.y - minY) * _layout.metersPerPixel;
            int cellsX = Mathf.CeilToInt((worldMaxX - worldMinX) / GroundCellMeters);
            int cellsZ = Mathf.CeilToInt((worldMaxZ - worldMinZ) / GroundCellMeters);
            int chunksX = Mathf.CeilToInt((float)cellsX / GroundCellsPerChunk);
            int chunksZ = Mathf.CeilToInt((float)cellsZ / GroundCellsPerChunk);

            for (int chunkZ = 0; chunkZ < chunksZ; chunkZ++)
            {
                int startZ = chunkZ * GroundCellsPerChunk;
                int countZ = Mathf.Min(GroundCellsPerChunk, cellsZ - startZ);
                for (int chunkX = 0; chunkX < chunksX; chunkX++)
                {
                    int startX = chunkX * GroundCellsPerChunk;
                    int countX = Mathf.Min(GroundCellsPerChunk, cellsX - startX);
                    Mesh mesh = BuildGroundChunk(worldMinX, worldMinZ, worldMaxX, worldMaxZ,
                        startX, startZ, countX, countZ);
                    if (mesh == null) continue;
                    CreateMeshObject($"Landscape_{chunkX:D2}_{chunkZ:D2}", parent,
                        mesh, _materials.CampusLandscapeGrass, true);
                }
            }
        }

        private Mesh BuildGroundChunk(float worldMinX, float worldMinZ, float worldMaxX, float worldMaxZ,
            int startCellX, int startCellZ, int cellsX, int cellsZ)
        {
            int columns = cellsX + 1;
            int rows = cellsZ + 1;
            var vertices = new Vector3[columns * rows];
            var uv = new Vector2[vertices.Length];
            var triangles = new List<int>(cellsX * cellsZ * 6);

            for (int z = 0; z < rows; z++)
            {
                float worldZ = Mathf.Min(worldMinZ + (startCellZ + z) * GroundCellMeters, worldMaxZ);
                for (int x = 0; x < columns; x++)
                {
                    float worldX = Mathf.Min(worldMinX + (startCellX + x) * GroundCellMeters, worldMaxX);
                    int index = z * columns + x;
                    vertices[index] = new Vector3(worldX, GroundY, worldZ);
                    uv[index] = new Vector2(worldX / GrassTileMeters, worldZ / GrassTileMeters);
                }
            }

            for (int z = 0; z < cellsZ; z++)
            {
                float z0 = Mathf.Min(worldMinZ + (startCellZ + z) * GroundCellMeters, worldMaxZ);
                float z1 = Mathf.Min(worldMinZ + (startCellZ + z + 1) * GroundCellMeters, worldMaxZ);
                for (int x = 0; x < cellsX; x++)
                {
                    float x0 = Mathf.Min(worldMinX + (startCellX + x) * GroundCellMeters, worldMaxX);
                    float x1 = Mathf.Min(worldMinX + (startCellX + x + 1) * GroundCellMeters, worldMaxX);
                    Vector3 center = new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f);
                    PixelPoint sourcePoint = WorldToPixel(center);
                    if (!Contains(sourcePoint, _layout.campusBoundary) || Contains(sourcePoint, _layout.lagoon.water))
                        continue;

                    int a = z * columns + x;
                    int b = a + 1;
                    int c = a + columns;
                    int d = c + 1;
                    triangles.Add(a); triangles.Add(c); triangles.Add(b);
                    triangles.Add(b); triangles.Add(c); triangles.Add(d);
                }
            }

            if (triangles.Count == 0) return null;
            return CreateMesh(vertices, uv, triangles, "CampusLandscapeChunk", _protectedBounds);
        }

        private void BuildRoadNetwork(Transform parent)
        {
            var asphalt = new MeshAccumulator();
            var curbsAndSidewalks = new MeshAccumulator();
            var maxWidthByNode = new Dictionary<string, float>();

            foreach (CampusRoad road in _layout.roads)
            {
                TrackNodeWidth(maxWidthByNode, road.fromNode, road.widthMeters);
                TrackNodeWidth(maxWidthByNode, road.toNode, road.widthMeters);
            }

            List<RoadChain> roadChains = BuildRoadChains();
            foreach (RoadChain chain in roadChains)
            {
                Vector3[] path = ToWorldPath(chain.points.ToArray(), RoadY, 0.5f);
                float halfWidth = chain.widthMeters * 0.5f;
                asphalt.AddStrip(path, -halfWidth, halfWidth, RoadY, RoadTileMeters);

                curbsAndSidewalks.AddStrip(path, halfWidth, halfWidth + CurbWidth, CurbY, PavementTileMeters);
                curbsAndSidewalks.AddStrip(path, -halfWidth - CurbWidth, -halfWidth, CurbY, PavementTileMeters);
                if (chain.sidewalkWidthMeters > 0f)
                {
                    curbsAndSidewalks.AddStrip(path, halfWidth + CurbWidth,
                        halfWidth + CurbWidth + chain.sidewalkWidthMeters, SidewalkY, PavementTileMeters);
                    curbsAndSidewalks.AddStrip(path, -halfWidth - CurbWidth - chain.sidewalkWidthMeters,
                        -halfWidth - CurbWidth, SidewalkY, PavementTileMeters);
                }
            }

            foreach (CampusNode node in _layout.nodes)
            {
                if (node.kind == "roundabout")
                {
                    Vector3 center = _layout.ToWorld(node.point, RoadY);
                    float outer = node.outerRadiusPixels * _layout.metersPerPixel;
                    List<AnnulusOpening> curbOpenings = BuildRoundaboutOpenings(node, roadChains, false);
                    List<AnnulusOpening> sidewalkOpenings = BuildRoundaboutOpenings(node, roadChains, true);
                    asphalt.AddAnnulus(center,
                        node.innerRadiusPixels * _layout.metersPerPixel,
                        node.outerRadiusPixels * _layout.metersPerPixel,
                        RoadY, RoadTileMeters, RoundaboutSegments);
                    curbsAndSidewalks.AddAnnulus(center, outer,
                        outer + CurbWidth, CurbY, PavementTileMeters, RoundaboutSegments, curbOpenings);
                    curbsAndSidewalks.AddAnnulus(center, outer + CurbWidth,
                        outer + CurbWidth + 2.0f, SidewalkY, PavementTileMeters, RoundaboutSegments, sidewalkOpenings);
                }
                else if (node.kind == "junction")
                {
                    float width = maxWidthByNode.TryGetValue(node.id, out float measured) ? measured : 0f;
                    float radius = Mathf.Max(node.outerRadiusPixels * _layout.metersPerPixel, width * 0.55f);
                    asphalt.AddDisk(_layout.ToWorld(node.point, RoadY), radius, RoadY, RoadTileMeters, 64);
                }
            }

            Mesh roadMesh = asphalt.ToMesh("CampusRoadNetwork", _protectedBounds);
            if (roadMesh != null)
                CreateMeshObject("RoadNetworkMesh", parent, roadMesh, _materials.CampusRoadSurface, true);
            Mesh pavementMesh = curbsAndSidewalks.ToMesh("CampusPavementNetwork", _protectedBounds);
            if (pavementMesh != null)
                CreateMeshObject("PavementNetworkMesh", parent, pavementMesh, _materials.CampusPavement, true);
        }

        private List<AnnulusOpening> BuildRoundaboutOpenings(
            CampusNode roundabout, IReadOnlyList<RoadChain> roadChains, bool includeSidewalk)
        {
            Vector3 center = _layout.ToWorld(roundabout.point, RoadY);
            var openings = new List<AnnulusOpening>();

            foreach (RoadChain chain in roadChains)
            {
                if (chain.startNodeId != roundabout.id && chain.endNodeId != roundabout.id) continue;

                Vector3[] path = ToWorldPath(chain.points.ToArray(), RoadY, 0.5f);
                float halfRoadWidth = chain.widthMeters * 0.5f;
                float curbOffset = halfRoadWidth + CurbWidth;
                float outerSidewalkOffset = curbOffset + (includeSidewalk ? chain.sidewalkWidthMeters : 0f);
                float negativeClamp = includeSidewalk && chain.sidewalkWidthMeters > 0f
                    ? curbOffset
                    : halfRoadWidth;
                Vector3[] positiveBoundary = MeshAccumulator.CreateOffsetBoundary(
                    path, outerSidewalkOffset, outerSidewalkOffset, includeSidewalk ? SidewalkY : CurbY);
                Vector3[] negativeBoundary = MeshAccumulator.CreateOffsetBoundary(
                    path, -outerSidewalkOffset, negativeClamp, includeSidewalk ? SidewalkY : CurbY);

                var corridor = new List<Vector2>(positiveBoundary.Length + negativeBoundary.Length);
                for (int i = 0; i < positiveBoundary.Length; i++)
                    corridor.Add(new Vector2(positiveBoundary[i].x, positiveBoundary[i].z));
                for (int i = negativeBoundary.Length - 1; i >= 0; i--)
                    corridor.Add(new Vector2(negativeBoundary[i].x, negativeBoundary[i].z));

                Vector3 endpoint = chain.startNodeId == roundabout.id ? path[0] : path[path.Length - 1];
                Vector3 direction = endpoint - center;
                float referenceAngle = Mathf.Atan2(direction.z, direction.x);
                openings.Add(new AnnulusOpening(corridor.ToArray(), referenceAngle));
            }

            return openings;
        }

        private List<RoadChain> BuildRoadChains()
        {
            var nodesById = new Dictionary<string, CampusNode>();
            var roadsByNode = new Dictionary<string, List<CampusRoad>>();
            foreach (CampusNode node in _layout.nodes)
            {
                nodesById[node.id] = node;
                roadsByNode[node.id] = new List<CampusRoad>();
            }
            foreach (CampusRoad road in _layout.roads)
            {
                roadsByNode[road.fromNode].Add(road);
                roadsByNode[road.toNode].Add(road);
            }

            var visited = new HashSet<CampusRoad>();
            var chains = new List<RoadChain>();
            foreach (CampusNode node in _layout.nodes)
            {
                if (node.kind == "bend") continue;
                foreach (CampusRoad road in roadsByNode[node.id])
                {
                    if (visited.Contains(road)) continue;
                    chains.Add(TraceRoadChain(node.id, road, nodesById, roadsByNode, visited));
                }
            }

            foreach (CampusRoad road in _layout.roads)
            {
                if (!visited.Contains(road))
                    throw new InvalidOperationException($"Road {road.id} belongs to a closed chain without a non-bend node.");
            }

            return chains;
        }

        private static RoadChain TraceRoadChain(string startNodeId, CampusRoad firstRoad,
            IReadOnlyDictionary<string, CampusNode> nodesById,
            IReadOnlyDictionary<string, List<CampusRoad>> roadsByNode,
            HashSet<CampusRoad> visited)
        {
            var chain = new RoadChain();
            string currentNodeId = startNodeId;
            CampusRoad currentRoad = firstRoad;

            while (true)
            {
                bool forward = currentRoad.fromNode == currentNodeId;
                if (!forward && currentRoad.toNode != currentNodeId)
                    throw new InvalidOperationException($"Road {currentRoad.id} is not incident to {currentNodeId}.");

                if (chain.points.Count == 0)
                {
                    chain.widthMeters = currentRoad.widthMeters;
                    chain.sidewalkWidthMeters = currentRoad.sidewalkWidthMeters;
                }
                else if (!Mathf.Approximately(chain.widthMeters, currentRoad.widthMeters) ||
                    !Mathf.Approximately(chain.sidewalkWidthMeters, currentRoad.sidewalkWidthMeters))
                {
                    throw new InvalidOperationException($"Road profile changes at bend {currentNodeId}.");
                }

                PixelPoint[] segment = currentRoad.points;
                PixelPoint junction = forward ? segment[0] : segment[segment.Length - 1];
                if (chain.points.Count > 0 && Vector2.Distance(
                    new Vector2(chain.points[chain.points.Count - 1].x, chain.points[chain.points.Count - 1].y),
                    new Vector2(junction.x, junction.y)) > 0.001f)
                    throw new InvalidOperationException($"Road {currentRoad.id} does not meet bend {currentNodeId} exactly.");

                int start = chain.points.Count == 0 ? 0 : 1;
                for (int i = start; i < segment.Length; i++)
                    chain.points.Add(segment[forward ? i : segment.Length - 1 - i]);

                visited.Add(currentRoad);
                string nextNodeId = forward ? currentRoad.toNode : currentRoad.fromNode;
                if (nodesById[nextNodeId].kind != "bend")
                {
                    chain.startNodeId = startNodeId;
                    chain.endNodeId = nextNodeId;
                    return chain;
                }

                List<CampusRoad> connectedRoads = roadsByNode[nextNodeId];
                CampusRoad nextRoad = null;
                for (int i = 0; i < connectedRoads.Count; i++)
                {
                    if (connectedRoads[i] == currentRoad) continue;
                    if (nextRoad != null)
                        throw new InvalidOperationException($"Bend {nextNodeId} has more than one continuation.");
                    nextRoad = connectedRoads[i];
                }
                if (nextRoad == null || visited.Contains(nextRoad))
                    throw new InvalidOperationException($"Bend {nextNodeId} does not have one unvisited continuation.");

                currentNodeId = nextNodeId;
                currentRoad = nextRoad;
            }
        }

        private sealed class RoadChain
        {
            public readonly List<PixelPoint> points = new List<PixelPoint>();
            public string startNodeId;
            public string endNodeId;
            public float widthMeters;
            public float sidewalkWidthMeters;
        }

        private void BuildLagoon(Transform parent)
        {
            PixelPoint[] outline = _layout.lagoon.water;
            Vector3 center = Vector3.zero;
            for (int i = 0; i < outline.Length; i++) center += _layout.ToWorld(outline[i], WaterY);
            center /= outline.Length;

            var vertices = new Vector3[outline.Length + 1];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[outline.Length * 3];
            vertices[0] = center;
            uv[0] = new Vector2(center.x / 2f, center.z / 2f);
            for (int i = 0; i < outline.Length; i++)
            {
                Vector3 point = _layout.ToWorld(outline[i], WaterY);
                vertices[i + 1] = point;
                uv[i + 1] = new Vector2(point.x / 2f, point.z / 2f);
                int next = (i + 1) % outline.Length;
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = next + 1;
            }

            // The outline is deliberately digitized as a convex, water-only silhouette.
            Mesh water = CreateMesh(vertices, uv, triangles, "ElCurichiWaterSurface", _protectedBounds);
            if (water == null) return;
            GameObject waterObj = CreateMeshObject("ElCurichi_Water", parent, water, _materials.CampusLagoonWater, false);
            var waterCol = waterObj.AddComponent<BoxCollider>();
            waterCol.center = new Vector3(center.x, WaterY - 0.70f, center.z);
            waterCol.size = new Vector3(90f, 1.50f, 80f);
            waterCol.isTrigger = true;
            var waterZone = waterObj.AddComponent<WaterZone>();
            waterZone.Configure(WaterY);

            // Procedural multi-ring basin bed with gradual depth from shore to center.
            const int bedRings = 6;
            int ringPoints = outline.Length;
            var bedVerts = new Vector3[1 + bedRings * ringPoints];
            var bedUvs = new Vector2[bedVerts.Length];
            var bedTris = new int[ringPoints * 3 + (bedRings - 1) * ringPoints * 6];
            bedVerts[0] = new Vector3(center.x, WaterY - 2.00f, center.z);
            bedUvs[0] = new Vector2(center.x * 0.1f, center.z * 0.1f);
            for (int r = 0; r < bedRings; r++)
            {
                float tRing = (r + 1) / (float)bedRings;
                float depthY = Mathf.Lerp(WaterY - 2.00f, WaterY - 0.16f, tRing * tRing);
                for (int i = 0; i < ringPoints; i++)
                {
                    Vector3 p = Vector3.Lerp(center, vertices[i + 1], tRing);
                    int idx = 1 + r * ringPoints + i;
                    bedVerts[idx] = new Vector3(p.x, depthY, p.z);
                    bedUvs[idx] = new Vector2(p.x * 0.1f, p.z * 0.1f);
                }
            }
            int bt = 0;
            for (int i = 0; i < ringPoints; i++)
            {
                int next = (i + 1) % ringPoints;
                bedTris[bt++] = 0;
                bedTris[bt++] = 1 + i;
                bedTris[bt++] = 1 + next;
            }
            for (int r = 0; r < bedRings - 1; r++)
            {
                int row0 = 1 + r * ringPoints;
                int row1 = 1 + (r + 1) * ringPoints;
                for (int i = 0; i < ringPoints; i++)
                {
                    int next = (i + 1) % ringPoints;
                    bedTris[bt++] = row0 + i;
                    bedTris[bt++] = row1 + i;
                    bedTris[bt++] = row1 + next;
                    bedTris[bt++] = row0 + i;
                    bedTris[bt++] = row1 + next;
                    bedTris[bt++] = row0 + next;
                }
            }
            Mesh bed = CreateMesh(bedVerts, bedUvs, bedTris, "ElCurichiBed", _protectedBounds);
            if (bed != null)
            {
                GameObject bedObj = CreateMeshObject("ElCurichi_Bed", parent, bed, _materials.LagoonBedRock, true);
                var safetyFloor = bedObj.AddComponent<BoxCollider>();
                safetyFloor.center = new Vector3(center.x, WaterY - 2.25f, center.z);
                safetyFloor.size = new Vector3(95f, 0.8f, 85f);
            }

            // Shore embankment ring around the lagoon with organic radial variation.
            int n = outline.Length;
            var shoreVerts = new Vector3[n * 2];
            var shoreUvs = new Vector2[n * 2];
            var shoreTris = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                Vector3 inner = vertices[i + 1];
                Vector3 outward = (inner - center);
                outward.y = 0f;
                outward = outward.sqrMagnitude > 0.001f ? outward.normalized : Vector3.forward;

                float bankWidth = 3.4f + Mathf.Sin(i * 1.7f) * 1.15f;
                Vector3 innerBank = new Vector3(inner.x, WaterY - 0.08f, inner.z);
                Vector3 outerBank = new Vector3(inner.x + outward.x * bankWidth, 0.04f, inner.z + outward.z * bankWidth);

                shoreVerts[i * 2] = innerBank;
                shoreVerts[i * 2 + 1] = outerBank;
                shoreUvs[i * 2] = new Vector2(innerBank.x * 0.25f, innerBank.z * 0.25f);
                shoreUvs[i * 2 + 1] = new Vector2(outerBank.x * 0.25f, outerBank.z * 0.25f);

                int next = (i + 1) % n;
                int a = i * 2;
                int b = i * 2 + 1;
                int c = next * 2;
                int d = next * 2 + 1;

                shoreTris[i * 6] = a;
                shoreTris[i * 6 + 1] = b;
                shoreTris[i * 6 + 2] = d;
                shoreTris[i * 6 + 3] = a;
                shoreTris[i * 6 + 4] = d;
                shoreTris[i * 6 + 5] = c;
            }
            Mesh shore = CreateMesh(shoreVerts, shoreUvs, shoreTris, "ElCurichiShore", _protectedBounds);
            if (shore != null)
            {
                CreateMeshObject("ElCurichi_Shore", parent, shore, _materials.LagoonShoreSand, true);
            }

            // Perimeter low curb wall (blue on pedestrian side, red on road side) and brick walkway matching UAGRM photos
            GameObject perimeterGroup = new GameObject("ElCurichi_Perimeter");
            perimeterGroup.transform.SetParent(parent, false);
            for (int i = 0; i < n; i++)
            {
                Vector3 p0 = vertices[i + 1];
                Vector3 p1 = vertices[((i + 1) % n) + 1];
                Vector3 o0 = (p0 - center); o0.y = 0f; o0 = o0.sqrMagnitude > 0.001f ? o0.normalized : Vector3.forward;
                Vector3 o1 = (p1 - center); o1.y = 0f; o1 = o1.sqrMagnitude > 0.001f ? o1.normalized : Vector3.forward;

                float bw0 = 3.4f + Mathf.Sin(i * 1.7f) * 1.15f;
                float bw1 = 3.4f + Mathf.Sin(((i + 1) % n) * 1.7f) * 1.15f;
                Vector3 c0 = new Vector3(p0.x + o0.x * bw0, 0.10f, p0.z + o0.z * bw0);
                Vector3 c1 = new Vector3(p1.x + o1.x * bw1, 0.10f, p1.z + o1.z * bw1);
                Vector3 seg = c1 - c0;
                float segLen = seg.magnitude;
                if (segLen < 0.1f) continue;

                var curb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                curb.name = $"LagoonCurb_{i}";
                curb.transform.SetParent(perimeterGroup.transform, false);
                curb.transform.position = (c0 + c1) * 0.5f;
                curb.transform.rotation = Quaternion.LookRotation(seg.normalized, Vector3.up);
                curb.transform.localScale = new Vector3(0.32f, 0.22f, segLen + 0.15f);
                curb.GetComponent<MeshRenderer>().sharedMaterial = (i < n / 2) ? _materials.RoyalBlue : _materials.CoralRed;
                var curbCol = curb.GetComponent<Collider>();
                if (curbCol != null) curbCol.enabled = false;

                Vector3 wOut = Vector3.Cross(Vector3.up, seg.normalized).normalized;
                var walk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                walk.name = $"LagoonWalk_{i}";
                walk.transform.SetParent(perimeterGroup.transform, false);
                walk.transform.position = (c0 + c1) * 0.5f + wOut * 1.35f + Vector3.down * 0.04f;
                walk.transform.rotation = curb.transform.rotation;
                walk.transform.localScale = new Vector3(2.4f, 0.10f, segLen + 0.35f);
                walk.GetComponent<MeshRenderer>().sharedMaterial = _materials.RedBrickPlaza;
            }

#if UNITY_EDITOR
            var bushPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Art/External/Quaternius/Nature/Processed/QuaterniusBush1Visual.prefab");
            var treePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Art/External/Quaternius/Nature/Processed/QuaterniusCommonTree1Visual.prefab");
            var palmPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Art/External/Quaternius/Nature/Processed/QuaterniusPalmTree2Visual.prefab");

            GameObject floraGroup = new GameObject("ElCurichi_Flora");
            floraGroup.transform.SetParent(parent, false);

            for (int i = 0; i < n; i++)
            {
                Vector3 inner = vertices[i + 1];
                Vector3 outward = (inner - center);
                outward.y = 0f;
                outward = outward.sqrMagnitude > 0.001f ? outward.normalized : Vector3.forward;

                // Shoreline reeds/bushes and large shade trees matching UAGRM lagoon photos
                if (bushPrefab != null)
                {
                    Vector3 pos = inner + outward * (1.1f + (i % 3) * 0.55f);
                    pos.y = -0.04f;
                    var bush = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(bushPrefab, floraGroup.transform);
                    bush.name = $"LagoonBush_{i}";
                    bush.transform.position = pos;
                    bush.transform.rotation = Quaternion.Euler(0f, i * 47f, 0f);
                    bush.transform.localScale = Vector3.one * (1.1f + (i % 3) * 0.4f);
                }

                if (i % 2 == 0)
                {
                    GameObject chosenTree = (i % 6 == 0 && palmPrefab != null) ? palmPrefab : treePrefab;
                    if (chosenTree != null)
                    {
                        Vector3 pos = inner + outward * (2.6f + (i % 3) * 1.1f);
                        pos.y = 0.04f;
                        var tree = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(chosenTree, floraGroup.transform);
                        tree.name = $"LagoonTree_{i}";
                        tree.transform.position = pos;
                        tree.transform.rotation = Quaternion.Euler(0f, i * 63f, 0f);
                        tree.transform.localScale = Vector3.one * (1.85f + (i % 3) * 0.35f);
                    }
                }
            }
#endif
            BuildForestAndPaths(parent);
        }

        private void BuildForestAndPaths(Transform parent)
        {
#if UNITY_EDITOR
            string[] pinePaths =
            {
                "Assets/Pine Trees/Prefabs/pine_tree_1.prefab",
                "Assets/Pine Trees/Prefabs/pine_tree_2.prefab",
                "Assets/Pine Trees/Prefabs/pine_tree_3.prefab",
                "Assets/Pine Trees/Prefabs/pine_tree_4_fall.prefab",
                "Assets/Pine Trees/Prefabs/pine_tree_5_fall.prefab",
                "Assets/Pine Trees/Prefabs/pine_tree_6_fall.prefab"
            };
            var pines = new List<GameObject>();
            foreach (var p in pinePaths)
            {
                var go = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (go != null) pines.Add(go);
            }
            var brokenPine = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Pine Trees/Prefabs/broken_pine.prefab");
            var stump = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Pine Trees/Prefabs/stump7.prefab");
            var bush1 = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Pine Trees/Prefabs/bush_01.prefab");
            var bush2 = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Pine Trees/Prefabs/bush_02.prefab");
            var bush3 = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Pine Trees/Prefabs/bush_03.prefab");
            var bush4 = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Pine Trees/Prefabs/bush_4_fall.prefab");
            var bush5 = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Pine Trees/Prefabs/bush_5_fall.prefab");
            var bush6 = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Pine Trees/Prefabs/bush_6_fall.prefab");
            var grassPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Pine Trees/Prefabs/grass_1.prefab");
            var rock4 = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Pine Trees/Prefabs/rock4.prefab");
            var rock5 = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Pine Trees/Prefabs/rock5.prefab");
            if (pines.Count == 0) return;

            GameObject forestGroup = new GameObject("CampusForest_And_Paths");
            forestGroup.transform.SetParent(parent, false);

            var rng = new System.Random(2362026);
            int treeCount = 0;
            for (int i = 0; i < 650; i++)
            {
                float x = -225f + (float)rng.NextDouble() * 330f;
                float z = -75f + (float)rng.NextDouble() * 280f;

                // Keep clear of lagoon basin & immediate core campus
                float ldx = (x - (-157.17f)) / 52f;
                float ldz = (z - 133.30f) / 46f;
                if (ldx * ldx + ldz * ldz < 1.0f) continue;
                if (x > -55f && x < 55f && z > -40f && z < 95f) continue;

                Vector3 pos = new Vector3(x, -0.46f, z);
                bool blocked = false;
                foreach (var b in _protectedBounds)
                {
                    if (b.Contains(new Vector3(x, b.center.y, z))) { blocked = true; break; }
                }
                if (blocked) continue;

                GameObject prefab = (i % 19 == 0 && brokenPine != null) ? brokenPine
                    : (i % 23 == 0 && stump != null) ? stump
                    : pines[rng.Next(pines.Count)];
                var tree = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, forestGroup.transform);
                tree.name = $"ForestPine_{treeCount++}";
                tree.transform.position = pos;
                tree.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                float scale = 0.85f + (float)rng.NextDouble() * 0.75f;
                tree.transform.localScale = Vector3.one * scale;

                // Add undergrowth (bushes, grass tufts, rocks) around trees
                if (i % 2 == 0)
                {
                    GameObject[] bushes = { bush1, bush2, bush3, bush4, bush5, bush6 };
                    GameObject bPref = bushes[rng.Next(bushes.Length)];
                    if (bPref != null)
                    {
                        var bObj = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(bPref, forestGroup.transform);
                        bObj.transform.position = pos + new Vector3((float)(rng.NextDouble() - 0.5) * 3.8f, 0f, (float)(rng.NextDouble() - 0.5) * 3.8f);
                        bObj.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                        bObj.transform.localScale = Vector3.one * (0.9f + (float)rng.NextDouble() * 0.7f);
                    }
                }
                if (grassPrefab != null)
                {
                    for (int g = 0; g < 2; g++)
                    {
                        var gObj = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(grassPrefab, forestGroup.transform);
                        gObj.transform.position = pos + new Vector3((float)(rng.NextDouble() - 0.5) * 6.5f, 0f, (float)(rng.NextDouble() - 0.5) * 6.5f);
                        gObj.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                        gObj.transform.localScale = Vector3.one * (1.2f + (float)rng.NextDouble() * 1.1f);
                    }
                }
                if (i % 7 == 0 && (rock4 != null || rock5 != null))
                {
                    var rPref = (i % 2 == 0 && rock4 != null) ? rock4 : rock5;
                    var rObj = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(rPref, forestGroup.transform);
                    rObj.transform.position = pos + new Vector3((float)(rng.NextDouble() - 0.5) * 4.0f, 0f, (float)(rng.NextDouble() - 0.5) * 4.0f);
                    rObj.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                }
            }

            // Dense 3D grass carpet across all free forest ground
            if (grassPrefab != null)
            {
                for (int g = 0; g < 15000; g++)
                {
                    float gx = -225f + (float)rng.NextDouble() * 330f;
                    float gz = -75f + (float)rng.NextDouble() * 280f;
                    float ldx = (gx - (-157.17f)) / 50f;
                    float ldz = (gz - 133.30f) / 44f;
                    if (ldx * ldx + ldz * ldz < 1.0f) continue;
                    if (gx > -42f && gx < 48f && gz > -28f && gz < 72f) continue;

                    var hits = Physics.RaycastAll(new Vector3(gx, 12f, gz), Vector3.down, 20f);
                    if (hits.Length == 0) continue;
                    RaycastHit topHit = hits[0];
                    for (int h = 1; h < hits.Length; h++)
                    {
                        if (hits[h].point.y > topHit.point.y)
                            topHit = hits[h];
                    }
                    string hitName = topHit.collider.gameObject.name;
                    if (hitName != "CampusBaseGround" && !hitName.StartsWith("Landscape_"))
                        continue;

                    var gObj = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(grassPrefab, forestGroup.transform);
                    gObj.transform.position = topHit.point;
                    gObj.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                    gObj.transform.localScale = Vector3.one * (1.4f + (float)rng.NextDouble() * 1.2f);
                }
            }
#endif
        }

        private Vector3[] ToWorldPath(PixelPoint[] points, float y, float maxSegmentLength)
        {
            var controlPoints = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++) controlPoints[i] = _layout.ToWorld(points[i], y);

            var path = new List<Vector3>();
            for (int i = 0; i < controlPoints.Length - 1; i++)
            {
                Vector3 start = controlPoints[i];
                Vector3 end = controlPoints[i + 1];
                int subdivisions = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(start, end) / maxSegmentLength));
                for (int step = 0; step < subdivisions; step++)
                    path.Add(Vector3.Lerp(start, end, step / (float)subdivisions));
            }
            path.Add(controlPoints[controlPoints.Length - 1]);
            return path.ToArray();
        }

        private PixelPoint WorldToPixel(Vector3 point)
        {
            return new PixelPoint
            {
                x = point.x / _layout.metersPerPixel + _layout.anchor.point.x,
                y = _layout.anchor.point.y - point.z / _layout.metersPerPixel
            };
        }

        private static bool Contains(PixelPoint point, PixelPoint[] polygon)
        {
            bool inside = false;
            PixelPoint previous = polygon[polygon.Length - 1];
            for (int i = 0; i < polygon.Length; i++)
            {
                PixelPoint current = polygon[i];
                if ((current.y > point.y) != (previous.y > point.y) &&
                    point.x < (previous.x - current.x) * (point.y - current.y) /
                    (previous.y - current.y) + current.x)
                    inside = !inside;
                previous = current;
            }
            return inside;
        }

        private static void GetPixelBounds(PixelPoint[] points, out float minX, out float minY, out float maxX, out float maxY)
        {
            minX = maxX = points[0].x;
            minY = maxY = points[0].y;
            for (int i = 1; i < points.Length; i++)
            {
                minX = Mathf.Min(minX, points[i].x);
                minY = Mathf.Min(minY, points[i].y);
                maxX = Mathf.Max(maxX, points[i].x);
                maxY = Mathf.Max(maxY, points[i].y);
            }
        }

        private static void TrackNodeWidth(Dictionary<string, float> widths, string nodeId, float width)
        {
            if (!widths.TryGetValue(nodeId, out float current) || width > current) widths[nodeId] = width;
        }

        private static Mesh CreateMesh(Vector3[] vertices, Vector2[] uv, IList<int> triangles, string name,
            IReadOnlyList<Bounds> protectedBounds = null)
        {
            if (vertices == null || uv == null || triangles == null || triangles.Count < 3) return null;
            var filteredVertices = new List<Vector3>(triangles.Count);
            var filteredUv = new List<Vector2>(triangles.Count);
            var filteredTriangles = new List<int>(triangles.Count);
            for (int i = 0; i < triangles.Count; i += 3)
            {
                int a = triangles[i];
                int b = triangles[i + 1];
                int c = triangles[i + 2];
                Vector3 first = vertices[a];
                Vector3 second = vertices[b];
                Vector3 third = vertices[c];
                if (OverlapsProtectedBounds(first, second, third, protectedBounds)) continue;

                int index = filteredVertices.Count;
                filteredVertices.Add(first);
                filteredVertices.Add(second);
                filteredVertices.Add(third);
                filteredUv.Add(uv[a]);
                filteredUv.Add(uv[b]);
                filteredUv.Add(uv[c]);
                filteredTriangles.Add(index);
                filteredTriangles.Add(index + 1);
                filteredTriangles.Add(index + 2);
            }
            if (filteredTriangles.Count < 3) return null;

            var mesh = new Mesh { name = name };
            if (filteredVertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(filteredVertices);
            mesh.SetUVs(0, filteredUv);
            mesh.SetTriangles(filteredTriangles, 0, true);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static bool OverlapsProtectedBounds(Vector3 a, Vector3 b, Vector3 c,
            IReadOnlyList<Bounds> protectedBounds)
        {
            if (protectedBounds == null || protectedBounds.Count == 0) return false;
            float minX = Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - 0.2f;
            float maxX = Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + 0.2f;
            float minZ = Mathf.Min(a.z, Mathf.Min(b.z, c.z)) - 0.2f;
            float maxZ = Mathf.Max(a.z, Mathf.Max(b.z, c.z)) + 0.2f;
            for (int i = 0; i < protectedBounds.Count; i++)
            {
                Bounds bounds = protectedBounds[i];
                if (maxX >= bounds.min.x && minX <= bounds.max.x &&
                    maxZ >= bounds.min.z && minZ <= bounds.max.z)
                    return true;
            }
            return false;
        }

        private static GameObject CreateMeshObject(string name, Transform parent, Mesh mesh, Material material, bool collider)
        {
            if (mesh == null) return null;
            var gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent, false);
            var filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderingLayerMask = CampusSurfaceRenderingLayers;
            if (collider)
            {
                var meshCollider = gameObject.AddComponent<MeshCollider>();
                meshCollider.sharedMesh = mesh;
            }
            return gameObject;
        }

        private sealed class MeshAccumulator
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<Vector2> _uv = new List<Vector2>();
            private readonly List<int> _triangles = new List<int>();

            public int TriangleCount => _triangles.Count / 3;

            public void AddStrip(Vector3[] path, float innerOffset, float outerOffset, float y, float tileMeters)
            {
                if (path == null || path.Length < 2 || Mathf.Approximately(innerOffset, outerOffset)) return;
                int first = _vertices.Count;
                Vector3[] insideBoundary = CreateOffsetBoundary(path, innerOffset, outerOffset, y);
                Vector3[] outsideBoundary = CreateOffsetBoundary(path, outerOffset, outerOffset, y);
                for (int i = 0; i < path.Length; i++)
                {
                    AddVertex(insideBoundary[i], tileMeters);
                    AddVertex(outsideBoundary[i], tileMeters);
                }

                for (int i = 0; i < path.Length - 1; i++)
                {
                    int inner0 = first + i * 2;
                    int outer0 = inner0 + 1;
                    int inner1 = inner0 + 2;
                    int outer1 = inner0 + 3;
                    AddTriangleFacingUp(inner0, outer0, inner1);
                    AddTriangleFacingUp(inner1, outer0, outer1);
                }
            }

            public static Vector3[] CreateOffsetBoundary(Vector3[] path, float offset, float clampOffset, float y)
            {
                var boundary = new Vector3[path.Length];
                for (int i = 0; i < path.Length; i++)
                {
                    Vector3 miter = GetMiter(path, i);
                    float denominator = GetMiterDenominator(path, i, miter);
                    float distance = Mathf.Clamp(offset / denominator,
                        -Mathf.Abs(clampOffset) * 2.5f, Mathf.Abs(clampOffset) * 2.5f);
                    boundary[i] = path[i] + miter * distance;
                    boundary[i].y = y;
                }
                return boundary;
            }

            private void AddTriangleFacingUp(int first, int second, int third)
            {
                if (Vector3.Cross(_vertices[second] - _vertices[first],
                    _vertices[third] - _vertices[first]).y < 0f)
                {
                    int swap = second;
                    second = third;
                    third = swap;
                }

                _triangles.Add(first);
                _triangles.Add(second);
                _triangles.Add(third);
            }

            public void AddAnnulus(Vector3 center, float innerRadius, float outerRadius, float y,
                float tileMeters, int segments, IReadOnlyList<AnnulusOpening> openings = null)
            {
                if (openings != null && openings.Count > 0)
                {
                    AddAnnulusWithApproachOpenings(
                        center, innerRadius, outerRadius, y, tileMeters, openings);
                    return;
                }

                var angles = new List<float>(segments + 1);
                for (int i = 0; i <= segments; i++)
                    angles.Add(i * Mathf.PI * 2f / segments);
                angles.Sort();
                for (int i = angles.Count - 1; i > 0; i--)
                {
                    if (Mathf.Abs(angles[i] - angles[i - 1]) < 0.0001f)
                        angles.RemoveAt(i);
                }

                int first = _vertices.Count;
                foreach (float angle in angles)
                {
                    float x = Mathf.Cos(angle);
                    float z = Mathf.Sin(angle);
                    Vector3 inner = new Vector3(center.x + x * innerRadius, y, center.z + z * innerRadius);
                    Vector3 outer = new Vector3(center.x + x * outerRadius, y, center.z + z * outerRadius);
                    AddVertex(inner, tileMeters);
                    AddVertex(outer, tileMeters);
                }
                for (int i = 0; i < angles.Count - 1; i++)
                {
                    int inner0 = first + i * 2;
                    int outer0 = inner0 + 1;
                    int inner1 = inner0 + 2;
                    int outer1 = inner0 + 3;
                    _triangles.Add(inner0); _triangles.Add(inner1); _triangles.Add(outer0);
                    _triangles.Add(outer0); _triangles.Add(inner1); _triangles.Add(outer1);
                }
            }

            private void AddAnnulusWithApproachOpenings(Vector3 center, float innerRadius, float outerRadius,
                float y, float tileMeters, IReadOnlyList<AnnulusOpening> openings)
            {
                const float MaximumRadialStepMeters = 0.1f;
                const float MaximumArcStepMeters = 0.5f;
                float fullTurn = Mathf.PI * 2f;
                int radialSteps = Mathf.Max(1,
                    Mathf.CeilToInt((outerRadius - innerRadius) / MaximumRadialStepMeters));
                var intervalRows = new List<AngularInterval[]>(radialSteps + 1);
                for (int radialIndex = 0; radialIndex <= radialSteps; radialIndex++)
                {
                    float radius = Mathf.Lerp(innerRadius, outerRadius, radialIndex / (float)radialSteps);
                    var intervals = new List<AngularInterval>(openings.Count);
                    for (int openingIndex = 0; openingIndex < openings.Count; openingIndex++)
                        intervals.Add(GetOpeningInterval(center, radius, openings[openingIndex]));
                    intervals.Sort((first, second) => first.centerAngleRadians.CompareTo(second.centerAngleRadians));
                    intervalRows.Add(intervals.ToArray());
                }

                for (int gapIndex = 0; gapIndex < openings.Count; gapIndex++)
                {
                    float maximumGapAngle = 0f;
                    for (int radialIndex = 0; radialIndex < intervalRows.Count; radialIndex++)
                    {
                        GetGapAngles(intervalRows[radialIndex], gapIndex,
                            out float gapStart, out float gapEnd);
                        maximumGapAngle = Mathf.Max(maximumGapAngle, gapEnd - gapStart);
                    }
                    int angularSteps = Mathf.Max(1,
                        Mathf.CeilToInt(maximumGapAngle * outerRadius / MaximumArcStepMeters));

                    for (int radialIndex = 0; radialIndex < radialSteps; radialIndex++)
                    {
                        GetGapAngles(intervalRows[radialIndex], gapIndex,
                            out float innerStart, out float innerEnd);
                        GetGapAngles(intervalRows[radialIndex + 1], gapIndex,
                            out float outerStart, out float outerEnd);
                        float innerMidpoint = (innerStart + innerEnd) * 0.5f;
                        float outerMidpoint = (outerStart + outerEnd) * 0.5f;
                        float shift = Mathf.Round((innerMidpoint - outerMidpoint) / fullTurn) * fullTurn;
                        outerStart += shift;
                        outerEnd += shift;

                        int first = _vertices.Count;
                        for (int angularIndex = 0; angularIndex <= angularSteps; angularIndex++)
                        {
                            float t = angularIndex / (float)angularSteps;
                            float innerAngle = Mathf.Lerp(innerStart, innerEnd, t);
                            float outerAngle = Mathf.Lerp(outerStart, outerEnd, t);
                            AddVertex(ToPolarPoint(center, innerRadius +
                                (outerRadius - innerRadius) * radialIndex / radialSteps, innerAngle, y), tileMeters);
                            AddVertex(ToPolarPoint(center, innerRadius +
                                (outerRadius - innerRadius) * (radialIndex + 1) / radialSteps, outerAngle, y), tileMeters);
                        }

                        for (int angularIndex = 0; angularIndex < angularSteps; angularIndex++)
                        {
                            int inner0 = first + angularIndex * 2;
                            int outer0 = inner0 + 1;
                            int inner1 = inner0 + 2;
                            int outer1 = inner0 + 3;
                            AddTriangleFacingUp(inner0, inner1, outer0);
                            AddTriangleFacingUp(inner1, outer0, outer1);
                        }
                    }
                }
            }

            private static Vector3 ToPolarPoint(Vector3 center, float radius, float angle, float y)
            {
                return new Vector3(center.x + Mathf.Cos(angle) * radius, y,
                    center.z + Mathf.Sin(angle) * radius);
            }

            private static void GetGapAngles(AngularInterval[] intervals, int gapIndex,
                out float start, out float end)
            {
                float fullTurn = Mathf.PI * 2f;
                AngularInterval previous = intervals[gapIndex];
                AngularInterval next = intervals[(gapIndex + 1) % intervals.Length];
                start = previous.centerAngleRadians + previous.halfAngleRadians;
                end = next.centerAngleRadians - next.halfAngleRadians;
                if (next.centerAngleRadians <= previous.centerAngleRadians) end += fullTurn;
                if (end < start) end = start;
            }

            private static AngularInterval GetOpeningInterval(
                Vector3 center, float radius, AnnulusOpening opening)
            {
                const float fullTurn = Mathf.PI * 2f;
                var intersections = new List<float>(opening.corridor.Length);
                Vector2 centerPoint = new Vector2(center.x, center.z);
                for (int i = 0; i < opening.corridor.Length; i++)
                {
                    Vector2 first = opening.corridor[i] - centerPoint;
                    Vector2 second = opening.corridor[(i + 1) % opening.corridor.Length] - centerPoint;
                    Vector2 segment = second - first;
                    float a = segment.sqrMagnitude;
                    if (a < 0.000001f) continue;
                    float b = 2f * Vector2.Dot(first, segment);
                    float c = first.sqrMagnitude - radius * radius;
                    float discriminant = b * b - 4f * a * c;
                    if (discriminant < 0f) continue;

                    float root = Mathf.Sqrt(discriminant);
                    AddCircleAngle(intersections, first, segment, (-b - root) / (2f * a));
                    AddCircleAngle(intersections, first, segment, (-b + root) / (2f * a));
                }

                intersections.Sort();
                for (int i = intersections.Count - 1; i > 0; i--)
                    if (Mathf.Abs(intersections[i] - intersections[i - 1]) < 0.0001f)
                        intersections.RemoveAt(i);
                if (intersections.Count > 1 &&
                    intersections[0] + fullTurn - intersections[intersections.Count - 1] < 0.0001f)
                    intersections.RemoveAt(intersections.Count - 1);
                if (intersections.Count < 2)
                    return new AngularInterval(NormalizeAngle(opening.referenceAngleRadians), 0f);

                bool found = false;
                float bestCenter = 0f;
                float bestHalfAngle = 0f;
                float bestReferenceDistance = float.MaxValue;
                for (int i = 0; i < intersections.Count; i++)
                {
                    float start = intersections[i];
                    float end = i == intersections.Count - 1
                        ? intersections[0] + fullTurn
                        : intersections[i + 1];
                    float middle = (start + end) * 0.5f;
                    Vector2 sample = centerPoint + new Vector2(Mathf.Cos(middle), Mathf.Sin(middle)) * radius;
                    if (!PointInPolygon(sample, opening.corridor)) continue;

                    float centerAngle = NormalizeAngle(middle);
                    float referenceDistance = Mathf.Abs(Mathf.DeltaAngle(
                        centerAngle * Mathf.Rad2Deg, opening.referenceAngleRadians * Mathf.Rad2Deg));
                    if (referenceDistance >= bestReferenceDistance) continue;
                    found = true;
                    bestCenter = centerAngle;
                    bestHalfAngle = (end - start) * 0.5f;
                    bestReferenceDistance = referenceDistance;
                }

                return found
                    ? new AngularInterval(bestCenter, bestHalfAngle)
                    : new AngularInterval(NormalizeAngle(opening.referenceAngleRadians), 0f);
            }

            private static void AddCircleAngle(List<float> angles, Vector2 origin, Vector2 segment, float parameter)
            {
                if (parameter < -0.000001f || parameter > 1.000001f) return;
                Vector2 point = origin + segment * Mathf.Clamp01(parameter);
                float angle = Mathf.Atan2(point.y, point.x);
                angles.Add(NormalizeAngle(angle));
            }

            private static bool PointInPolygon(Vector2 point, IReadOnlyList<Vector2> polygon)
            {
                bool inside = false;
                Vector2 previous = polygon[polygon.Count - 1];
                for (int i = 0; i < polygon.Count; i++)
                {
                    Vector2 current = polygon[i];
                    if ((current.y > point.y) != (previous.y > point.y) &&
                        point.x < (previous.x - current.x) * (point.y - current.y) /
                        (previous.y - current.y) + current.x)
                        inside = !inside;
                    previous = current;
                }
                return inside;
            }

            private static float NormalizeAngle(float angle)
            {
                float fullTurn = Mathf.PI * 2f;
                angle %= fullTurn;
                return angle < 0f ? angle + fullTurn : angle;
            }

            public void AddDisk(Vector3 center, float radius, float y, float tileMeters, int segments)
            {
                center.y = y;
                int rings = Mathf.Max(1, Mathf.CeilToInt(radius / 0.5f));
                for (int ring = 0; ring < rings; ring++)
                {
                    float innerRadius = radius * ring / rings;
                    float outerRadius = radius * (ring + 1) / rings;
                    int first = _vertices.Count;
                    if (ring == 0)
                    {
                        AddVertex(center, tileMeters);
                        for (int i = 0; i <= segments; i++)
                        {
                            float angle = i * Mathf.PI * 2f / segments;
                            AddVertex(new Vector3(center.x + Mathf.Cos(angle) * outerRadius, y,
                                center.z + Mathf.Sin(angle) * outerRadius), tileMeters);
                        }
                        for (int i = 0; i < segments; i++)
                        {
                            _triangles.Add(first);
                            _triangles.Add(first + i + 2);
                            _triangles.Add(first + i + 1);
                        }
                        continue;
                    }

                    for (int i = 0; i <= segments; i++)
                    {
                        float angle = i * Mathf.PI * 2f / segments;
                        float x = Mathf.Cos(angle);
                        float z = Mathf.Sin(angle);
                        Vector3 inner = new Vector3(center.x + x * innerRadius, y, center.z + z * innerRadius);
                        Vector3 outer = new Vector3(center.x + x * outerRadius, y,
                            center.z + z * outerRadius);
                        AddVertex(inner, tileMeters);
                        AddVertex(outer, tileMeters);
                    }
                    for (int i = 0; i < segments; i++)
                    {
                        int inner0 = first + i * 2;
                        int outer0 = inner0 + 1;
                        int inner1 = inner0 + 2;
                        int outer1 = inner0 + 3;
                        _triangles.Add(inner0); _triangles.Add(inner1); _triangles.Add(outer0);
                        _triangles.Add(outer0); _triangles.Add(inner1); _triangles.Add(outer1);
                    }
                }
            }

            public Mesh ToMesh(string name, IReadOnlyList<Bounds> protectedBounds)
            {
                return CreateMesh(_vertices.ToArray(), _uv.ToArray(), _triangles, name, protectedBounds);
            }

            private void AddVertex(Vector3 position, float tileMeters)
            {
                _vertices.Add(position);
                _uv.Add(new Vector2(position.x / tileMeters, position.z / tileMeters));
            }

            private static Vector3 GetMiter(Vector3[] path, int index)
            {
                Vector3 normal = GetNormal(path, index);
                if (index == 0 || index == path.Length - 1) return normal;

                Vector3 before = Direction(path[index - 1], path[index]);
                Vector3 after = Direction(path[index], path[index + 1]);
                Vector3 previousNormal = new Vector3(-before.z, 0f, before.x);
                Vector3 nextNormal = new Vector3(-after.z, 0f, after.x);
                Vector3 sum = previousNormal + nextNormal;
                if (sum.sqrMagnitude < 0.0001f) return nextNormal;
                return sum.normalized;
            }

            private static Vector3 GetNormal(Vector3[] path, int index)
            {
                Vector3 direction;
                if (index == 0) direction = Direction(path[0], path[1]);
                else if (index == path.Length - 1) direction = Direction(path[index - 1], path[index]);
                else direction = Direction(path[index - 1], path[index + 1]);
                return new Vector3(-direction.z, 0f, direction.x);
            }

            private static float GetMiterDenominator(Vector3[] path, int index, Vector3 miter)
            {
                if (index == 0 || index == path.Length - 1) return 1f;

                Vector3 before = Direction(path[index - 1], path[index]);
                Vector3 after = Direction(path[index], path[index + 1]);
                Vector3 previousNormal = new Vector3(-before.z, 0f, before.x);
                Vector3 nextNormal = new Vector3(-after.z, 0f, after.x);
                float previousProjection = Mathf.Abs(Vector3.Dot(miter, previousNormal));
                float nextProjection = Mathf.Abs(Vector3.Dot(miter, nextNormal));
                return Mathf.Max(0.25f, Mathf.Min(previousProjection, nextProjection));
            }

            private static Vector3 Direction(Vector3 from, Vector3 to)
            {
                Vector3 direction = to - from;
                direction.y = 0f;
                return direction.sqrMagnitude < 0.0001f ? Vector3.forward : direction.normalized;
            }
        }

        private struct AnnulusOpening
        {
            public readonly Vector2[] corridor;
            public readonly float referenceAngleRadians;

            public AnnulusOpening(Vector2[] corridor, float referenceAngleRadians)
            {
                this.corridor = corridor;
                this.referenceAngleRadians = referenceAngleRadians;
            }
        }

        private struct AngularInterval
        {
            public readonly float centerAngleRadians;
            public readonly float halfAngleRadians;

            public AngularInterval(float centerAngleRadians, float halfAngleRadians)
            {
                this.centerAngleRadians = centerAngleRadians;
                this.halfAngleRadians = halfAngleRadians;
            }
        }
    }
}
