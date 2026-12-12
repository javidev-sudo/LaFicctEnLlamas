import json
import math
import struct
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
LAYOUT_PATH = ROOT / "Assets/Resources/CampusEnvironmentLayout.json"
DASHBOARD_PATH = ROOT / "Assets/Scripts/Editor/FicctDashboardWindow.cs"
SCENE_GENERATOR_PATH = ROOT / "Assets/Scripts/Editor/FicctSceneGenerator.cs"
CAMPUS_SITE_BUILDER_PATH = ROOT / "Assets/Scripts/Architecture/Builders/CampusSiteBuilder.cs"
CAMPUS_ENVIRONMENT_BUILDER_PATH = ROOT / "Assets/Scripts/Architecture/Builders/CampusEnvironmentBuilder.cs"
CAMPUS_ENVIRONMENT_VALIDATION_PATH = ROOT / "Assets/Scripts/Editor/CampusEnvironmentEditorValidation.cs"
CAMPUS_ARCHITECTURE_ASMDEF_PATH = ROOT / "Assets/Scripts/Architecture/FicctModulo236.Architecture.asmdef"
URP_PIPELINE_PATH = ROOT / "Assets/Settings/URP/URP_Balanced_Pipeline.asset"
TAG_MANAGER_PATH = ROOT / "ProjectSettings/TagManager.asset"


def distance(a, b):
    return math.hypot(a[0] - b[0], a[1] - b[1])


def polygon_area(points):
    return abs(sum(
        points[i][0] * points[(i + 1) % len(points)][1]
        - points[(i + 1) % len(points)][0] * points[i][1]
        for i in range(len(points))
    )) * 0.5


def point_in_polygon(point, polygon):
    x, y = point
    inside = False
    previous = polygon[-1]
    for current in polygon:
        x1, y1 = previous
        x2, y2 = current
        if (y1 > y) != (y2 > y):
            crossing_x = (x2 - x1) * (y - y1) / (y2 - y1) + x1
            if x < crossing_x:
                inside = not inside
        previous = current
    return inside


def point_segment_distance(point, start, end):
    dx, dy = end[0] - start[0], end[1] - start[1]
    length_sq = dx * dx + dy * dy
    if length_sq == 0:
        return distance(point, start)
    t = max(0.0, min(1.0, ((point[0] - start[0]) * dx + (point[1] - start[1]) * dy) / length_sq))
    return distance(point, (start[0] + t * dx, start[1] + t * dy))


def segments_intersect(a, b, c, d):
    def orientation(p, q, r):
        return (q[0] - p[0]) * (r[1] - p[1]) - (q[1] - p[1]) * (r[0] - p[0])

    def on_segment(p, q, r):
        return (min(p[0], r[0]) <= q[0] <= max(p[0], r[0])
                and min(p[1], r[1]) <= q[1] <= max(p[1], r[1]))

    o1, o2 = orientation(a, b, c), orientation(a, b, d)
    o3, o4 = orientation(c, d, a), orientation(c, d, b)
    epsilon = 1e-8
    if o1 * o2 < -epsilon and o3 * o4 < -epsilon:
        return True
    return ((abs(o1) <= epsilon and on_segment(a, c, b))
            or (abs(o2) <= epsilon and on_segment(a, d, b))
            or (abs(o3) <= epsilon and on_segment(c, a, d))
            or (abs(o4) <= epsilon and on_segment(c, b, d)))


def segment_distance(a, b, c, d):
    if segments_intersect(a, b, c, d):
        return 0
    return min(
        point_segment_distance(a, c, d), point_segment_distance(b, c, d),
        point_segment_distance(c, a, b), point_segment_distance(d, a, b),
    )


class CampusEnvironmentLayoutTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        if not LAYOUT_PATH.is_file():
            raise AssertionError(f"Missing environment layout: {LAYOUT_PATH}")
        cls.data = json.loads(LAYOUT_PATH.read_text(encoding="utf-8"))

    def test_reference_frame_and_ficct_anchor_are_explicit(self):
        data = self.data
        self.assertEqual(data["referenceImage"], "docs/references/campus-m236/05_internal_roads_map.png")
        self.assertGreater(data["metersPerPixel"], 0)
        self.assertEqual(data["anchor"]["id"], "M236_FICCT")
        self.assertEqual(data["additionalBuildingIds"], [])
        self.assertEqual(data["mapHeightPixels"], 842)
        self.assertTrue((ROOT / data["satelliteReferenceImage"]).is_file())
        reference_path = ROOT / data["referenceImage"]
        self.assertTrue(reference_path.is_file())
        with reference_path.open("rb") as image_file:
            header = image_file.read(24)
        self.assertEqual(struct.unpack(">II", header[16:24]), (data["mapWidthPixels"], data["mapHeightPixels"]))

        anchor = data["anchor"]["point"]
        scale = data["metersPerPixel"]
        to_world = lambda point: (
            (point["x"] - anchor["x"]) * scale,
            (anchor["y"] - point["y"]) * scale,
        )
        self.assertEqual(to_world(anchor), (0, 0))
        self.assertAlmostEqual(scale, 0.62)
        self.assertAlmostEqual(to_world({"x": 718, "y": 625})[0], 62.0)
        self.assertAlmostEqual(to_world({"x": 718, "y": 625})[1], 62.0)

    def test_scene_rebuild_is_manual_not_automatic_on_editor_load(self):
        dashboard = DASHBOARD_PATH.read_text(encoding="utf-8")
        scene_generator = SCENE_GENERATOR_PATH.read_text(encoding="utf-8")

        self.assertNotIn("[InitializeOnLoadMethod]", dashboard)
        self.assertIn('[MenuItem("FICCT/Generate Modulo 236 Scene")]', scene_generator)

    def test_campus_site_keeps_existing_surroundings_before_adding_map_overlay(self):
        source = CAMPUS_SITE_BUILDER_PATH.read_text(encoding="utf-8")
        build_body = source.split("public GameObject Build(Transform parent)", 1)[1].split("private void", 1)[0]
        existing_stages = (
            "BuildGroundPlanes(site.transform)",
            "BuildCoveredWalkway(site.transform)",
            "BuildOutdoorStudyArea(site.transform)",
            "BuildAdjacentOldBuilding(site.transform)",
            "BuildRearPlazaAndSportsCourt(site.transform)",
            "BuildOppositeBuilding225(site.transform)",
            "BuildParkingAndVehicles(site.transform)",
            "BuildLandscapingAndTrees(site.transform)",
        )

        missing_stages = [stage for stage in existing_stages if stage not in build_body]
        self.assertFalse(missing_stages, f"CampusSiteBuilder omits existing stages: {missing_stages}")
        stage_positions = [build_body.index(stage) for stage in existing_stages]
        self.assertEqual(stage_positions, sorted(stage_positions))
        self.assertIn("new CampusEnvironmentBuilder(_mats, protectedBounds).Build(site.transform)", build_body)
        self.assertLess(build_body.index("BuildLandscapingAndTrees(site.transform)"),
                        build_body.index("new CampusEnvironmentBuilder(_mats, protectedBounds).Build(site.transform)"))

    def test_new_meshes_clip_existing_features_but_leave_generic_ground_as_underlay(self):
        site_builder = CAMPUS_SITE_BUILDER_PATH.read_text(encoding="utf-8")
        environment_builder = CAMPUS_ENVIRONMENT_BUILDER_PATH.read_text(encoding="utf-8")

        self.assertIn('renderer.gameObject.name == "CampusBaseGround"', site_builder)
        self.assertIn("CampusEnvironmentBuilder.IntersectsSurfaceLayer(renderer.bounds)", site_builder)
        self.assertIn("internal static bool IntersectsSurfaceLayer(Bounds bounds)", environment_builder)
        self.assertIn("bounds.max.y >= GroundY - SurfaceBoundsTolerance", environment_builder)
        self.assertIn("bounds.min.y <= SidewalkY + SurfaceBoundsTolerance", environment_builder)
        self.assertIn("new CampusEnvironmentBuilder(_mats, protectedBounds)", site_builder)
        self.assertIn("OverlapsProtectedBounds", environment_builder)
        self.assertIn('GroundY = -0.38f', environment_builder)
        self.assertIn('WaterY = -0.37f', environment_builder)

    def test_campus_night_fill_isolated_from_existing_scene_lighting(self):
        pipeline = URP_PIPELINE_PATH.read_text(encoding="utf-8")
        builder = CAMPUS_ENVIRONMENT_BUILDER_PATH.read_text(encoding="utf-8")
        validation = CAMPUS_ENVIRONMENT_VALIDATION_PATH.read_text(encoding="utf-8")
        architecture_assembly = CAMPUS_ARCHITECTURE_ASMDEF_PATH.read_text(encoding="utf-8")

        self.assertIn("m_SupportsLightLayers: 1", pipeline)
        self.assertIn("Unity.RenderPipelines.Universal.Runtime", architecture_assembly)
        self.assertIn("CampusEnvironmentNightFill", builder)
        self.assertIn("light.intensity = 0.35f;", builder)
        self.assertIn("renderingLayerMask = CampusNightFillLightRenderingLayer", builder)
        self.assertIn(
            "light.GetUniversalAdditionalLightData().renderingLayers = CampusNightFillLightRenderingLayer;",
            builder,
        )
        self.assertIn("CampusNightFillRendererLayer", builder)
        self.assertIn("renderingLayerMask = CampusSurfaceRenderingLayers", builder)
        self.assertIn("ValidateCampusNightFillIsolation", validation)
        self.assertIn("pipeline.renderingLayerMaskNames", validation)
        self.assertIn('"Campus Night Fill"', validation)
        self.assertIn("fillLightData.renderingLayers.value", validation)
        self.assertIn("additionalLightData.renderingLayers.value", validation)
        self.assertIn("Campus environment changed global ambient lighting settings.", validation)

    def test_campus_night_fill_layer_is_defined_after_default_in_tag_manager(self):
        tag_manager = TAG_MANAGER_PATH.read_text(encoding="utf-8")

        self.assertIn(
            "m_RenderingLayers:\n  - Default\n  - Campus Night Fill\n",
            tag_manager,
        )

    def test_m236_siblings_are_protected_and_present_in_the_editor_preview(self):
        site_builder = CAMPUS_SITE_BUILDER_PATH.read_text(encoding="utf-8")
        preview = CAMPUS_ENVIRONMENT_VALIDATION_PATH.read_text(encoding="utf-8")

        self.assertIn("GetProtectedBounds(parent)", site_builder)
        self.assertIn("parent.GetComponentsInChildren<Renderer>(true)", site_builder)
        self.assertIn('AddGroupEnvelopeBounds(parent.Find("ExteriorShell"), bounds)', site_builder)
        self.assertIn('AddGroupEnvelopeBounds(parent.Find("InteriorBuilding"), bounds)', site_builder)
        self.assertIn("new ExteriorBuilder(materials).Build(root.transform)", preview)
        self.assertIn("new InteriorBuilder(materials).Build(root.transform)", preview)
        self.assertIn("ValidateNoOverlayTrianglesOverM236", preview)

    def test_cc0_grass_import_has_all_required_maps_and_provenance(self):
        grass = ROOT / "Assets/Resources/PBR/Grass001_AmbientCG"
        for filename in ("albedo.jpg", "normal.jpg", "mask.png", "SOURCE.md"):
            self.assertTrue((grass / filename).is_file(), filename)
        source = (grass / "SOURCE.md").read_text(encoding="utf-8")
        self.assertIn("Grass001", source)
        self.assertIn("CC0", source)

    def test_road_graph_is_connected_and_paths_are_within_the_campus(self):
        data = self.data
        boundary = [tuple(point.values()) for point in data["campusBoundary"]]
        node_by_id = {node["id"]: node for node in data["nodes"]}
        self.assertEqual(len(node_by_id), len(data["nodes"]), "Node IDs must be unique")
        adjacency = {node_id: set() for node_id in node_by_id}

        for road in data["roads"]:
            points = [tuple(point.values()) for point in road["points"]]
            self.assertGreaterEqual(len(points), 2, road["id"])
            self.assertGreater(road["widthMeters"], 0, road["id"])
            self.assertIn(road["fromNode"], node_by_id, road["id"])
            self.assertIn(road["toNode"], node_by_id, road["id"])
            adjacency[road["fromNode"]].add(road["toNode"])
            adjacency[road["toNode"]].add(road["fromNode"])

            for point in points:
                self.assertGreaterEqual(point[0], 0, road["id"])
                self.assertLessEqual(point[0], data["mapWidthPixels"], road["id"])
                self.assertGreaterEqual(point[1], 0, road["id"])
                self.assertLessEqual(point[1], data["mapHeightPixels"], road["id"])
                self.assertTrue(point_in_polygon(point, boundary), f"{road['id']} leaves the mapped campus")

            for node_id, endpoint in ((road["fromNode"], points[0]), (road["toNode"], points[-1])):
                node = node_by_id[node_id]
                node_point = tuple(node["point"].values())
                tolerance = max(
                    node.get("outerRadiusPixels", 0.0),
                    road["widthMeters"] / data["metersPerPixel"],
                )
                self.assertLessEqual(distance(endpoint, node_point), tolerance, f"{road['id']} misses {node_id}")

        start = data["anchor"]["networkRootNodeId"]
        self.assertIn(start, node_by_id)
        visited = {start}
        pending = [start]
        while pending:
            current = pending.pop()
            for neighbor in adjacency[current] - visited:
                visited.add(neighbor)
                pending.append(neighbor)
        self.assertEqual(visited, set(node_by_id), "Every mapped road node must belong to the internal network")

    def test_lagoon_is_inside_the_campus_and_clear_of_road_centerlines(self):
        data = self.data
        boundary = [tuple(point.values()) for point in data["campusBoundary"]]
        lagoon = [tuple(point.values()) for point in data["lagoon"]["water"]]
        self.assertGreater(polygon_area(lagoon), 0)
        self.assertTrue(all(point_in_polygon(point, boundary) for point in lagoon))
        self.assertTrue(all(point_in_polygon(tuple(point.values()), boundary) for point in data["m236Footprint"]))
        turns = []
        for i, point in enumerate(lagoon):
            previous = lagoon[i - 1]
            following = lagoon[(i + 1) % len(lagoon)]
            turns.append(
                (point[0] - previous[0]) * (following[1] - point[1])
                - (point[1] - previous[1]) * (following[0] - point[0])
            )
        self.assertTrue(all(turn > 0 for turn in turns) or all(turn < 0 for turn in turns),
                        "The center-fan water mesh requires a convex lagoon outline")

        for road in data["roads"]:
            points = [tuple(point.values()) for point in road["points"]]
            minimum_clearance = (
                road["widthMeters"] * 0.5 + road["sidewalkWidthMeters"] + 0.25
            ) / data["metersPerPixel"]
            for point in points:
                self.assertFalse(point_in_polygon(point, lagoon), f"{road['id']} crosses the lagoon")
            for start, end in zip(points, points[1:]):
                for edge_start, edge_end in zip(lagoon, lagoon[1:] + lagoon[:1]):
                    self.assertGreaterEqual(
                        segment_distance(start, end, edge_start, edge_end), minimum_clearance,
                        f"{road['id']} is too close to the waterline",
                    )

    def test_junction_nodes_are_true_branches_and_centerlines_meet_at_node(self):
        nodes = {node["id"]: node for node in self.data["nodes"]}
        degree = {node_id: 0 for node_id in nodes}
        incident = {node_id: [] for node_id in nodes}
        for road in self.data["roads"]:
            degree[road["fromNode"]] += 1
            degree[road["toNode"]] += 1
            incident[road["fromNode"]].append(road)
            incident[road["toNode"]].append(road)

            for node_id, endpoint in ((road["fromNode"], road["points"][0]),
                                      (road["toNode"], road["points"][-1])):
                node = nodes[node_id]
                if node["kind"] == "roundabout":
                    continue
                self.assertLessEqual(
                    distance(tuple(endpoint.values()), tuple(node["point"].values())),
                    0.001,
                    f"{road['id']} must meet the exact center of {node_id}",
                )

        for node_id, node in nodes.items():
            if node["kind"] == "endpoint":
                self.assertEqual(degree[node_id], 1, f"{node_id} must terminate a road chain")
            if node["kind"] == "bend":
                self.assertEqual(degree[node_id], 2, f"{node_id} must connect exactly two road segments")
                profiles = {(road["widthMeters"], road["sidewalkWidthMeters"]) for road in incident[node_id]}
                self.assertEqual(len(profiles), 1, f"{node_id} needs one continuous road and sidewalk profile")
            if node["kind"] == "junction":
                self.assertGreaterEqual(
                    degree[node_id], 3,
                    f"{node_id} is a bend, not a branch; it must not receive a junction disk",
                )

    def test_map_has_three_roundabouts_and_the_expected_internal_arterials(self):
        data = self.data
        roundabouts = {node["id"] for node in data["nodes"] if node["kind"] == "roundabout"}
        self.assertEqual(roundabouts, {"west_roundabout", "east_roundabout", "north_roundabout"})
        road_ids = {road["id"] for road in data["roads"]}
        self.assertTrue({
            "west_north_south_access",
            "central_east_west_arterial",
            "north_roundabout_east_connector",
            "service_access_to_east_roundabout",
        }.issubset(road_ids))

    def test_central_arterial_tracks_the_map_with_only_a_local_clearance_bend(self):
        road = next(road for road in self.data["roads"] if road["id"] == "central_east_west_arterial")
        map_reference = [(266, 620), (550, 626), (700, 636), (888, 665)]

        def expected_map_y(x):
            for (start_x, start_y), (end_x, end_y) in zip(map_reference, map_reference[1:]):
                if start_x <= x <= end_x:
                    ratio = (x - start_x) / (end_x - start_x)
                    return start_y + (end_y - start_y) * ratio
            self.fail(f"Central arterial point x={x} is outside the mapped arterial span")

        for point in road["points"]:
            x, y = point["x"], point["y"]
            deviation = abs(y - expected_map_y(x))
            self.assertLessEqual(
                deviation, 45,
                f"{road['id']} deviates too far from the map at ({x}, {y}); only a local clearance bend is allowed",
            )
            if deviation > 18:
                self.assertTrue(
                    500 <= x <= 760,
                    f"{road['id']} may bend away from the mapped arterial only near the existing campus obstruction, not at x={x}",
                )

    def test_non_ficct_module_areas_are_grass_and_ficct_stays_clear(self):
        data = self.data
        self.assertEqual(data["groundMaterial"], "CampusLandscapeGrass")
        self.assertEqual(data["additionalBuildingIds"], [])
        anchor = tuple(data["anchor"]["point"].values())
        footprint = [tuple(point.values()) for point in data["m236Footprint"]]
        lagoon = [tuple(point.values()) for point in data["lagoon"]["water"]]
        self.assertTrue(point_in_polygon(anchor, footprint))
        self.assertFalse(point_in_polygon(anchor, lagoon))
        for road in data["roads"]:
            points = [tuple(point.values()) for point in road["points"]]
            for start, end in zip(points, points[1:]):
                self.assertFalse(point_in_polygon(start, footprint), f"{road['id']} enters the M236 footprint")
                clearance = min(
                    segment_distance(start, end, edge_start, edge_end)
                    for edge_start, edge_end in zip(footprint, footprint[1:] + footprint[:1])
                )
                required = (
                    road["widthMeters"] * 0.5 + road["sidewalkWidthMeters"] + 0.25
                ) / data["metersPerPixel"]
                self.assertGreaterEqual(clearance, required, f"{road['id']} or its sidewalk overlaps M236")

    def test_m236_mask_covers_its_measured_world_bounds_and_roads_clear_it(self):
        data = self.data
        anchor = data["anchor"]["point"]
        scale = data["metersPerPixel"]
        measured_world_bounds = (-10.23, 10.27, -9.32, 49.42)
        min_x, max_x, min_z, max_z = measured_world_bounds
        projected_bounds = (
            anchor["x"] + min_x / scale,
            anchor["x"] + max_x / scale,
            anchor["y"] - max_z / scale,
            anchor["y"] - min_z / scale,
        )
        footprint = [tuple(point.values()) for point in data["m236Footprint"]]
        mask_bounds = (
            min(point[0] for point in footprint),
            max(point[0] for point in footprint),
            min(point[1] for point in footprint),
            max(point[1] for point in footprint),
        )

        self.assertLessEqual(mask_bounds[0], projected_bounds[0] - 1.0)
        self.assertGreaterEqual(mask_bounds[1], projected_bounds[1] + 1.0)
        self.assertLessEqual(mask_bounds[2], projected_bounds[2] - 1.0)
        self.assertGreaterEqual(mask_bounds[3], projected_bounds[3] + 1.0)

        for road in data["roads"]:
            points = [tuple(point.values()) for point in road["points"]]
            for start, end in zip(points, points[1:]):
                clearance = min(
                    segment_distance(start, end, edge_start, edge_end)
                    for edge_start, edge_end in zip(footprint, footprint[1:] + footprint[:1])
                )
                required = (
                    road["widthMeters"] * 0.5 + road["sidewalkWidthMeters"] + 0.25
                ) / scale
                self.assertGreaterEqual(clearance, required, f"{road['id']} crosses M236's measured footprint")
                if road["id"] == "central_east_west_arterial":
                    remaining_margin_meters = clearance * scale - (
                        road["widthMeters"] * 0.5 + road["sidewalkWidthMeters"] + 0.25
                    )
                    self.assertGreaterEqual(
                        remaining_margin_meters, 5.0,
                        "The central arterial must leave a visible 5 m green buffer beyond its sidewalk and curb around M236",
                    )


if __name__ == "__main__":
    unittest.main()
