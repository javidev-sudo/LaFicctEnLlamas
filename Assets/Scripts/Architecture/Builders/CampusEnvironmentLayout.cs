using System;
using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Architecture
{
    [Serializable]
    public sealed class CampusEnvironmentLayout
    {
        public int version;
        public string referenceImage;
        public string satelliteReferenceImage;
        public int mapWidthPixels;
        public int mapHeightPixels;
        public float metersPerPixel;
        public string coordinateConvention;
        public string calibrationNote;
        public CampusAnchor anchor;
        public string groundMaterial;
        public string roadMaterial;
        public string sidewalkMaterial;
        public PixelPoint[] campusBoundary;
        public PixelPoint[] m236Footprint;
        public LagoonLayout lagoon;
        public string[] additionalBuildingIds;
        public CampusNode[] nodes;
        public CampusRoad[] roads;

        public static CampusEnvironmentLayout LoadFromResources()
        {
            TextAsset source = Resources.Load<TextAsset>("CampusEnvironmentLayout");
            if (source == null)
                throw new InvalidOperationException("Missing Resources/CampusEnvironmentLayout.json.");

            CampusEnvironmentLayout layout = JsonUtility.FromJson<CampusEnvironmentLayout>(source.text);
            if (layout == null)
                throw new InvalidOperationException("CampusEnvironmentLayout.json could not be parsed.");
            layout.Validate();
            return layout;
        }

        public Vector3 ToWorld(PixelPoint point, float y)
        {
            return new Vector3(
                (point.x - anchor.point.x) * metersPerPixel,
                y,
                (anchor.point.y - point.y) * metersPerPixel);
        }

        public CampusNode FindNode(string id)
        {
            if (nodes == null) return null;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null && nodes[i].id == id) return nodes[i];
            }
            return null;
        }

        public void Validate()
        {
            var errors = new List<string>();
            if (version != 1) errors.Add("Only layout version 1 is supported.");
            if (mapWidthPixels <= 0 || mapHeightPixels <= 0) errors.Add("Map dimensions must be positive.");
            if (metersPerPixel <= 0f || float.IsNaN(metersPerPixel) || float.IsInfinity(metersPerPixel))
                errors.Add("metersPerPixel must be finite and positive.");
            if (anchor == null || anchor.point == null) errors.Add("The fixed M236 anchor is required.");
            else
            {
                if (anchor.id != "M236_FICCT") errors.Add("The map anchor must identify M236_FICCT.");
                CheckMapPoint(anchor.point, "M236 anchor", errors);
            }
            if (string.IsNullOrWhiteSpace(groundMaterial) || string.IsNullOrWhiteSpace(roadMaterial) ||
                string.IsNullOrWhiteSpace(sidewalkMaterial))
                errors.Add("Ground, road, and sidewalk material IDs are required.");
            if (additionalBuildingIds != null && additionalBuildingIds.Length != 0)
                errors.Add("This environment layout must not create any additional buildings.");

            ValidatePolygon(campusBoundary, "Campus boundary", errors);
            ValidatePolygon(m236Footprint, "M236 protected footprint", errors);
            if (lagoon == null) errors.Add("The lagoon definition is required.");
            else ValidatePolygon(lagoon.water, "Lagoon water", errors);

            var nodeById = new Dictionary<string, CampusNode>();
            if (nodes == null || nodes.Length == 0) errors.Add("At least one road node is required.");
            else
            {
                foreach (CampusNode node in nodes)
                {
                    if (node == null || string.IsNullOrWhiteSpace(node.id) || node.point == null)
                    {
                        errors.Add("Every road node needs an ID and a point.");
                        continue;
                    }
                    if (nodeById.ContainsKey(node.id)) errors.Add($"Duplicate road node: {node.id}.");
                    else nodeById.Add(node.id, node);
                    CheckMapPoint(node.point, $"Node {node.id}", errors);
                    if (node.kind != "endpoint" && node.kind != "bend" &&
                        node.kind != "junction" && node.kind != "roundabout")
                        errors.Add($"Unsupported node kind at {node.id}: {node.kind}.");
                    if (float.IsNaN(node.outerRadiusPixels) || float.IsInfinity(node.outerRadiusPixels) ||
                        float.IsNaN(node.innerRadiusPixels) || float.IsInfinity(node.innerRadiusPixels) ||
                        node.outerRadiusPixels < 0f || node.innerRadiusPixels < 0f ||
                        node.innerRadiusPixels >= node.outerRadiusPixels && node.kind == "roundabout")
                        errors.Add($"Invalid roundabout radii at {node.id}.");
                }
            }

            var adjacency = new Dictionary<string, HashSet<string>>();
            var incidentRoads = new Dictionary<string, List<CampusRoad>>();
            foreach (string nodeId in nodeById.Keys)
            {
                adjacency[nodeId] = new HashSet<string>();
                incidentRoads[nodeId] = new List<CampusRoad>();
            }
            if (roads == null || roads.Length == 0) errors.Add("At least one road is required.");
            else
            {
                foreach (CampusRoad road in roads)
                {
                    if (road == null || string.IsNullOrWhiteSpace(road.id) || road.points == null || road.points.Length < 2)
                    {
                        errors.Add("Every road needs an ID and at least two centerline points.");
                        continue;
                    }
                    if (road.widthMeters <= 0f || float.IsNaN(road.widthMeters) || float.IsInfinity(road.widthMeters))
                        errors.Add($"Road {road.id} must have a finite positive width.");
                    if (road.sidewalkWidthMeters < 0f || float.IsNaN(road.sidewalkWidthMeters) ||
                        float.IsInfinity(road.sidewalkWidthMeters))
                        errors.Add($"Road {road.id} has an invalid sidewalk width.");
                    if (string.IsNullOrWhiteSpace(road.fromNode) || string.IsNullOrWhiteSpace(road.toNode) ||
                        !nodeById.ContainsKey(road.fromNode) || !nodeById.ContainsKey(road.toNode))
                    {
                        errors.Add($"Road {road.id} references a missing graph node.");
                        continue;
                    }

                    adjacency[road.fromNode].Add(road.toNode);
                    adjacency[road.toNode].Add(road.fromNode);
                    incidentRoads[road.fromNode].Add(road);
                    incidentRoads[road.toNode].Add(road);
                    for (int i = 0; i < road.points.Length; i++)
                    {
                        PixelPoint point = road.points[i];
                        if (point == null)
                        {
                            errors.Add($"Road {road.id} contains a null centerline point.");
                            continue;
                        }
                        CheckMapPoint(point, $"Road {road.id}", errors);
                        if (campusBoundary != null && !Contains(point, campusBoundary))
                            errors.Add($"Road {road.id} leaves the campus boundary.");
                    }

                    CheckEndpoint(road.points[0], nodeById[road.fromNode], road, errors);
                    CheckEndpoint(road.points[road.points.Length - 1], nodeById[road.toNode], road, errors);
                    CheckRoadClearance(road, errors);
                    CheckM236Clearance(road, errors);
                }
            }

            foreach (CampusNode node in nodeById.Values)
            {
                List<CampusRoad> connectedRoads = incidentRoads[node.id];
                if (node.kind == "endpoint" && connectedRoads.Count != 1)
                    errors.Add($"Endpoint {node.id} must connect exactly one road.");
                else if (node.kind == "bend")
                {
                    if (connectedRoads.Count != 2)
                        errors.Add($"Bend {node.id} must connect exactly two roads.");
                    else if (!Mathf.Approximately(connectedRoads[0].widthMeters, connectedRoads[1].widthMeters) ||
                        !Mathf.Approximately(connectedRoads[0].sidewalkWidthMeters, connectedRoads[1].sidewalkWidthMeters))
                        errors.Add($"Bend {node.id} requires matching road and sidewalk widths for a continuous corridor.");
                }
                else if (node.kind == "junction" && connectedRoads.Count < 3)
                    errors.Add($"Junction {node.id} must connect at least three roads.");
            }

            if (anchor != null && !string.IsNullOrWhiteSpace(anchor.networkRootNodeId) &&
                nodeById.ContainsKey(anchor.networkRootNodeId))
            {
                var visited = new HashSet<string> { anchor.networkRootNodeId };
                var pending = new Queue<string>();
                pending.Enqueue(anchor.networkRootNodeId);
                while (pending.Count > 0)
                {
                    string current = pending.Dequeue();
                    foreach (string neighbor in adjacency[current])
                    {
                        if (visited.Add(neighbor)) pending.Enqueue(neighbor);
                    }
                }
                if (visited.Count != nodeById.Count) errors.Add("The internal road graph is disconnected.");
            }
            else errors.Add("The layout must identify a road-graph root for connectivity validation.");

            if (anchor != null && anchor.point != null && m236Footprint != null && m236Footprint.Length >= 3 &&
                !Contains(anchor.point, m236Footprint))
                errors.Add("The red-pin anchor must remain inside the estimated M236 footprint.");

            if (lagoon != null && campusBoundary != null && lagoon.water != null)
            {
                foreach (PixelPoint point in lagoon.water)
                {
                    if (point != null && !Contains(point, campusBoundary))
                        errors.Add("The lagoon extends outside the campus boundary.");
                }
                if (anchor != null && anchor.point != null && Contains(anchor.point, lagoon.water))
                    errors.Add("The lagoon overlaps the fixed M236 anchor.");
            }

            if (errors.Count > 0)
                throw new InvalidOperationException("Invalid campus environment layout: " + string.Join(" ", errors));
        }

        private void ValidatePolygon(PixelPoint[] polygon, string label, List<string> errors)
        {
            if (polygon == null || polygon.Length < 3)
            {
                errors.Add($"{label} must have at least three points.");
                return;
            }
            double area = 0d;
            for (int i = 0; i < polygon.Length; i++)
            {
                PixelPoint current = polygon[i];
                PixelPoint next = polygon[(i + 1) % polygon.Length];
                if (current == null || next == null)
                {
                    errors.Add($"{label} contains a null point.");
                    return;
                }
                CheckMapPoint(current, label, errors);
                area += current.x * next.y - next.x * current.y;
            }
            if (Math.Abs(area) < 1d) errors.Add($"{label} has no measurable area.");
        }

        private void CheckMapPoint(PixelPoint point, string label, List<string> errors)
        {
            if (float.IsNaN(point.x) || float.IsInfinity(point.x) || float.IsNaN(point.y) || float.IsInfinity(point.y) ||
                point.x < 0f || point.x > mapWidthPixels || point.y < 0f || point.y > mapHeightPixels)
                errors.Add($"{label} has a point outside the reference image.");
        }

        private void CheckEndpoint(PixelPoint point, CampusNode node, CampusRoad road, List<string> errors)
        {
            if (point == null || node.point == null) return;
            float tolerance = node.kind == "roundabout"
                ? Mathf.Max(node.outerRadiusPixels, road.widthMeters / metersPerPixel)
                : 0.001f;
            if (Distance(point, node.point) > tolerance)
                errors.Add($"Road {road.id} misses graph node {node.id}.");
        }

        private void CheckRoadClearance(CampusRoad road, List<string> errors)
        {
            if (lagoon == null || lagoon.water == null || lagoon.water.Length < 3 || road.points == null) return;
            float clearance = (road.widthMeters * 0.5f + road.sidewalkWidthMeters + 0.25f) / metersPerPixel;
            for (int segment = 0; segment < road.points.Length - 1; segment++)
            {
                PixelPoint start = road.points[segment];
                PixelPoint end = road.points[segment + 1];
                if (start == null || end == null) continue;
                if (Contains(start, lagoon.water) || Contains(end, lagoon.water))
                {
                    errors.Add($"Road {road.id} crosses the lagoon.");
                    return;
                }
                for (int edge = 0; edge < lagoon.water.Length; edge++)
                {
                    PixelPoint a = lagoon.water[edge];
                    PixelPoint b = lagoon.water[(edge + 1) % lagoon.water.Length];
                    if (a != null && b != null && SegmentDistance(start, end, a, b) < clearance)
                    {
                        errors.Add($"Road {road.id} is too close to the lagoon shoreline.");
                        return;
                    }
                }
            }
        }

        private void CheckM236Clearance(CampusRoad road, List<string> errors)
        {
            if (m236Footprint == null || m236Footprint.Length < 3 || road.points == null) return;
            float required = (road.widthMeters * 0.5f + road.sidewalkWidthMeters + 0.25f) / metersPerPixel;
            for (int i = 0; i < road.points.Length - 1; i++)
            {
                PixelPoint start = road.points[i];
                PixelPoint end = road.points[i + 1];
                if (start == null || end == null) continue;
                if (Contains(start, m236Footprint) || Contains(end, m236Footprint))
                {
                    errors.Add($"Road {road.id} overlaps the preserved M236 footprint.");
                    return;
                }
                for (int edge = 0; edge < m236Footprint.Length; edge++)
                {
                    PixelPoint a = m236Footprint[edge];
                    PixelPoint b = m236Footprint[(edge + 1) % m236Footprint.Length];
                    if (a != null && b != null && SegmentDistance(start, end, a, b) < required)
                    {
                        errors.Add($"Road {road.id} or its sidewalk overlaps the preserved M236 footprint.");
                        return;
                    }
                }
            }
        }

        private static bool Contains(PixelPoint point, PixelPoint[] polygon)
        {
            if (point == null || polygon == null || polygon.Length < 3) return false;
            bool inside = false;
            PixelPoint previous = polygon[polygon.Length - 1];
            for (int i = 0; i < polygon.Length; i++)
            {
                PixelPoint current = polygon[i];
                if (current == null || previous == null) return false;
                if ((current.y > point.y) != (previous.y > point.y) &&
                    point.x < (previous.x - current.x) * (point.y - current.y) /
                    (previous.y - current.y) + current.x)
                    inside = !inside;
                previous = current;
            }
            return inside;
        }

        private static float Distance(PixelPoint a, PixelPoint b)
        {
            return Vector2.Distance(new Vector2(a.x, a.y), new Vector2(b.x, b.y));
        }

        private static float PointSegmentDistance(PixelPoint point, PixelPoint a, PixelPoint b)
        {
            Vector2 p = new Vector2(point.x, point.y);
            Vector2 start = new Vector2(a.x, a.y);
            Vector2 segment = new Vector2(b.x - a.x, b.y - a.y);
            float lengthSquared = Vector2.Dot(segment, segment);
            if (lengthSquared <= Mathf.Epsilon) return Vector2.Distance(p, start);
            float t = Mathf.Clamp01(Vector2.Dot(p - start, segment) / lengthSquared);
            return Vector2.Distance(p, start + segment * t);
        }

        private static float SegmentDistance(PixelPoint a, PixelPoint b, PixelPoint c, PixelPoint d)
        {
            if (SegmentsIntersect(a, b, c, d)) return 0f;
            return Mathf.Min(
                Mathf.Min(PointSegmentDistance(a, c, d), PointSegmentDistance(b, c, d)),
                Mathf.Min(PointSegmentDistance(c, a, b), PointSegmentDistance(d, a, b)));
        }

        private static bool SegmentsIntersect(PixelPoint a, PixelPoint b, PixelPoint c, PixelPoint d)
        {
            float abC = Cross(a, b, c);
            float abD = Cross(a, b, d);
            float cdA = Cross(c, d, a);
            float cdB = Cross(c, d, b);
            const float epsilon = 0.0001f;
            if (abC * abD < -epsilon && cdA * cdB < -epsilon) return true;
            return (Mathf.Abs(abC) <= epsilon && OnSegment(a, c, b)) ||
                   (Mathf.Abs(abD) <= epsilon && OnSegment(a, d, b)) ||
                   (Mathf.Abs(cdA) <= epsilon && OnSegment(c, a, d)) ||
                   (Mathf.Abs(cdB) <= epsilon && OnSegment(c, b, d));
        }

        private static bool OnSegment(PixelPoint a, PixelPoint point, PixelPoint b)
        {
            return point.x >= Mathf.Min(a.x, b.x) && point.x <= Mathf.Max(a.x, b.x) &&
                   point.y >= Mathf.Min(a.y, b.y) && point.y <= Mathf.Max(a.y, b.y);
        }

        private static float Cross(PixelPoint a, PixelPoint b, PixelPoint c)
        {
            return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        }
    }

    [Serializable]
    public sealed class PixelPoint
    {
        public float x;
        public float y;
    }

    [Serializable]
    public sealed class CampusAnchor
    {
        public string id;
        public PixelPoint point;
        public string networkRootNodeId;
    }

    [Serializable]
    public sealed class LagoonLayout
    {
        public string id;
        public PixelPoint[] water;
    }

    [Serializable]
    public sealed class CampusNode
    {
        public string id;
        public string kind;
        public PixelPoint point;
        public float outerRadiusPixels;
        public float innerRadiusPixels;
    }

    [Serializable]
    public sealed class CampusRoad
    {
        public string id;
        public string fromNode;
        public string toNode;
        public float widthMeters;
        public float sidewalkWidthMeters;
        public PixelPoint[] points;
    }
}
