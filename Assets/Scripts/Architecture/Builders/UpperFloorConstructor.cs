using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Pure constructor for Upper Floors (Floors 1 to 4).
    /// Consumes a FloorPlanData contract (produced by UpperFloorPlanner) and generates:
    /// - 2D layout plates and readable top-down blueprint labels.
    /// - Front lobby (glazed balcony for F1, safety overlook railings for F2..F4).
    /// - Central corridor (study desks, water fountains, fire cabinets, and F4 portal).
    /// - Classroom and laboratory wings (alcoves, clerestory windows, doors, and specialized interiors).
    /// - Restroom wings and Data Center.
    /// Strictly decoupled from spatial plan calculations.
    /// </summary>
    public sealed class UpperFloorConstructor : IFloorConstructor
    {
        private readonly FacilityInteriorBuilder _facilities;
        private readonly RoomInteriorBuilder _rooms;

        public UpperFloorConstructor(FacilityInteriorBuilder facilities, RoomInteriorBuilder rooms)
        {
            _facilities = facilities;
            _rooms = rooms;
        }

        public GameObject Construct(Transform parent, FloorPlanData plan, MaterialLibrary mats)
        {
            float fy = plan.ElevationY;
            float clearHeight = plan.ClearHeight;
            int floor = plan.FloorIndex;

            // 1. 2D Architectural Layout Plates and Blueprint Labels (Exclude vertical shafts so stairwells & elevator shafts remain open)
            GameObject layout2D = MeshHelper.CreateGroup($"UpperFloor_Layout_2D_F{floor}", parent);
            foreach (var zone in plan.Zones)
            {
                if (zone.Id.Contains("Escaleras") || zone.Id.Contains("Ascensores"))
                    continue;

                GameObject zoneGroup = MeshHelper.CreateGroup(zone.Id, layout2D.transform);
                BuildZonePlateAndLabel(zoneGroup.transform, zone, fy, mats);
            }

            // 2. Front Lobby and Circulation Boundary
            BuildFrontLobby(parent, floor, fy, clearHeight, mats);

            // 3. Central Corridor
            BuildCorridor(parent, floor, fy, clearHeight, mats);

            // 4. Classrooms & Laboratories (3 bays on Left, 3 bays on Right)
            for (int i = 0; i < 3; i++)
            {
                float zStart = BuildingSpec.RoomBoundsZ[i];
                float zEnd = BuildingSpec.RoomBoundsZ[i + 1];

                // Left room
                BuildRoom(parent, floor, true, i, fy, clearHeight,
                    -plan.WallLimitX, -BuildingSpec.CorridorHalfWidth, zStart, zEnd, mats);

                // Right room
                BuildRoom(parent, floor, false, i, fy, clearHeight,
                    BuildingSpec.CorridorHalfWidth, plan.WallLimitX, zStart, zEnd, mats);
            }

            // 5. Rear Restrooms and Data Center Wing
            _facilities.BuildRearBathrooms(parent, floor, fy, plan.WallLimitX, _rooms);

            return layout2D;
        }

        private void BuildZonePlateAndLabel(Transform zoneParent, ZonePlanData zone, float fy, MaterialLibrary mats)
        {
            Material floorMat = zone.FloorMaterialSelector(mats);

            // 2D colored floor plate
            MeshHelper.CreateBox("Placa_Piso_2D", zoneParent,
                new Vector3(zone.CenterX, fy + 0.02f, zone.CenterZ),
                new Vector3(zone.Width - 0.06f, 0.04f, zone.Length - 0.06f),
                floorMat, false);

            // Top-down readable blueprint label
            if (!string.IsNullOrEmpty(zone.Title))
            {
                MeshHelper.CreateTextSign("Rotulo_Plano_2D", zoneParent,
                    new Vector3(zone.CenterX, fy + 0.06f, zone.CenterZ),
                    new Vector3(90f, 0f, 0f),
                    zone.Title, mats, new Color(0.12f, 0.20f, 0.35f), Color.white,
                    Mathf.Min(zone.Width * 0.7f, 4.2f), 0.55f);
            }
        }

        private void BuildFrontLobby(Transform parent, int floor, float fy, float clearHeight, MaterialLibrary mats)
        {
            GameObject lobby = MeshHelper.CreateGroup("FrontLobby", parent);
            float frontZ = BuildingSpec.CoreStartZ; // 3.8m

            if (floor == 1)
            {
                // Floor 1: Expanded Balcony 1:1 with photos 15 and 16 (depth = 7.6m from FrontZMin = -3.8m to CoreStartZ = 3.8m)
                // Glazed portal connecting lobby to open front balcony at Z = 3.8m
                MeshHelper.CreateBox("FrontWall_L", lobby.transform,
                    new Vector3(-5.8f, fy + clearHeight * 0.5f, frontZ),
                    new Vector3(7.2f, clearHeight, 0.16f), mats.ClearGlass);
                MeshHelper.CreateBox("FrontWall_R", lobby.transform,
                    new Vector3(5.8f, fy + clearHeight * 0.5f, frontZ),
                    new Vector3(7.2f, clearHeight, 0.16f), mats.ClearGlass);
                MeshHelper.CreateBox("FrontDoorHeader", lobby.transform,
                    new Vector3(0f, fy + 2.95f, frontZ),
                    new Vector3(4.4f, 1.02f, 0.16f), mats.WarmWall);

                GameObject balcDoorPivot = MeshHelper.CreateGroup("BalconyDoorPivot", lobby.transform, new Vector3(-1.12f, fy, frontZ));
                balcDoorPivot.AddComponent<DoorHingeAnchor>().openAngle = -88f;
                MeshHelper.CreateBox("BalconyGlassDoor", balcDoorPivot.transform,
                    new Vector3(1.12f, 1.15f, 0f), new Vector3(2.20f, 2.30f, 0.06f), mats.ClearGlass);

                // Circuit/electronic board mural next to doors on inner solid wall (photo 16)
                MeshHelper.CreateBox("CircuitMural_L", lobby.transform,
                    new Vector3(-7.2f, fy + 1.8f, frontZ - 0.10f),
                    new Vector3(3.2f, 2.4f, 0.04f), mats.MuralFront);
                MeshHelper.CreateBox("CircuitMural_R", lobby.transform,
                    new Vector3(7.2f, fy + 1.8f, frontZ - 0.10f),
                    new Vector3(3.2f, 2.4f, 0.04f), mats.MuralFront);

                // Intermediate structural square columns at Z = 0 (photos 15, 16)
                MeshHelper.CreateBox("BalconyColumn_L", lobby.transform,
                    new Vector3(-BuildingSpec.PorticoColumnX, fy + clearHeight * 0.5f, 0f),
                    new Vector3(0.55f, clearHeight, 0.55f), mats.WhiteConcrete);
                MeshHelper.CreateBox("BalconyColumn_R", lobby.transform,
                    new Vector3(BuildingSpec.PorticoColumnX, fy + clearHeight * 0.5f, 0f),
                    new Vector3(0.55f, clearHeight, 0.55f), mats.WhiteConcrete);

                // Study stations with laptops and benches (photos 15, 16)
                BuildBalconyStudyStation(lobby.transform, new Vector3(-5.2f, fy, 0.2f), mats);
                BuildBalconyStudyStation(lobby.transform, new Vector3(5.2f, fy, 0.2f), mats);

                // Double row of sturdy wooden benches with metal legs (photos 15, 16)
                // Front row along balcony railing
                _facilities.BuildStudentBench(lobby.transform, new Vector3(-5.5f, fy, -2.2f), 0f);
                _facilities.BuildStudentBench(lobby.transform, new Vector3(-1.8f, fy, -2.2f), 0f);
                _facilities.BuildStudentBench(lobby.transform, new Vector3(1.8f, fy, -2.2f), 0f);
                _facilities.BuildStudentBench(lobby.transform, new Vector3(5.5f, fy, -2.2f), 0f);

                // Mid row near columns
                _facilities.BuildStudentBench(lobby.transform, new Vector3(-4.5f, fy, 2.2f), 0f);
                _facilities.BuildStudentBench(lobby.transform, new Vector3(4.5f, fy, 2.2f), 0f);
            }
            else if (floor == 4)
            {
                // Floor 4: Gran Auditorio FICCT (Photos 46 & User Floor 4 Capture)
                // Spanning full width (X = -9.45 .. +9.45) from FrontZMin (-3.8m) to stair/elevator core (Z = 5.8m) (~181 m²)
                BuildFloor4Auditorium(lobby.transform, fy, clearHeight, mats);
            }
            else
            {
                // Floors 2 & 3: Open study/lounge overlook area connecting directly to front facade windows
                _facilities.BuildStudentBench(lobby.transform, new Vector3(-3.2f, fy, 2.2f), 0f);
                _facilities.BuildStudentBench(lobby.transform, new Vector3(3.2f, fy, 2.2f), 0f);

                MeshHelper.CreateBox("FrontOverlookRail_L", lobby.transform,
                    new Vector3(-3.2f, fy + 0.52f, 0.90f), new Vector3(5.4f, 1.05f, 0.08f), mats.AluminumMetal, true);
                MeshHelper.CreateBox("FrontOverlookRail_R", lobby.transform,
                    new Vector3(3.2f, fy + 0.52f, 0.90f), new Vector3(5.4f, 1.05f, 0.08f), mats.AluminumMetal, true);
            }

            InteriorLightingHelper.AddCeilingLight(lobby.transform, new Vector3(0f, fy + clearHeight - 0.03f, 7.2f), mats.FluorescentGlow, true, true);
        }

        private void BuildFloor4Auditorium(Transform parent, float fy, float clearHeight, MaterialLibrary mats)
        {
            GameObject audGroup = MeshHelper.CreateGroup("Auditorio_FICCT_Piso4", parent);

            float minX = -BuildingSpec.OuterWindowPlaneX; // -9.45m
            float maxX = BuildingSpec.OuterWindowPlaneX;   // +9.45m
            float zStart = BuildingSpec.FrontZMin;         // -3.8m
            float zEnd = BuildingSpec.MainStairMinZ;       // 5.8m (~181 m² total)

            // Acoustic rear dividing wall at Z = 5.8m separating auditorium from circulation lobby
            // Left segment
            MeshHelper.CreateBox("AuditoriumRearWall_L", audGroup.transform,
                new Vector3(-5.4f, fy + clearHeight * 0.5f, zEnd),
                new Vector3(8.1f, clearHeight, 0.22f), mats.WarmWall);

            // Right segment
            MeshHelper.CreateBox("AuditoriumRearWall_R", audGroup.transform,
                new Vector3(5.4f, fy + clearHeight * 0.5f, zEnd),
                new Vector3(8.1f, clearHeight, 0.22f), mats.WarmWall);

            // Wall header above double entrance doors
            MeshHelper.CreateBox("AuditoriumRearWall_Header", audGroup.transform,
                new Vector3(0f, fy + 2.85f, zEnd),
                new Vector3(2.7f, clearHeight - 2.50f, 0.22f), mats.WarmWall);

            // Double entrance doors frame (aluminum) & transparent blindex glass doors (Photo 49)
            MeshHelper.CreateBox("AuditoriumDoorFrame_L", audGroup.transform,
                new Vector3(-1.25f, fy + 1.25f, zEnd), new Vector3(0.08f, 2.50f, 0.16f), mats.AluminumMetal);
            MeshHelper.CreateBox("AuditoriumDoorFrame_R", audGroup.transform,
                new Vector3(1.25f, fy + 1.25f, zEnd), new Vector3(0.08f, 2.50f, 0.16f), mats.AluminumMetal);
            MeshHelper.CreateBox("AuditoriumDoorFrame_Top", audGroup.transform,
                new Vector3(0f, fy + 2.46f, zEnd), new Vector3(2.58f, 0.08f, 0.16f), mats.AluminumMetal);

            GameObject doorPivotL = MeshHelper.CreateGroup("AuditoriumDoorPivot_L", audGroup.transform, new Vector3(-1.20f, fy, zEnd));
            doorPivotL.AddComponent<DoorHingeAnchor>().openAngle = -85f;
            MeshHelper.CreateBox("DoorLeaf_L", doorPivotL.transform,
                new Vector3(0.58f, 1.18f, 0f), new Vector3(1.14f, 2.34f, 0.04f), mats.ClearGlass, false);
            MeshHelper.CreateBox("DoorFrame_L", doorPivotL.transform,
                new Vector3(0.58f, 1.18f, 0f), new Vector3(1.16f, 2.36f, 0.05f), mats.AluminumMetal, true);
            MeshHelper.CreateBox("DoorHandle_L", doorPivotL.transform,
                new Vector3(1.10f, 1.10f, 0f), new Vector3(0.04f, 0.35f, 0.10f), mats.AluminumMetal, false);

            GameObject doorPivotR = MeshHelper.CreateGroup("AuditoriumDoorPivot_R", audGroup.transform, new Vector3(1.20f, fy, zEnd));
            doorPivotR.AddComponent<DoorHingeAnchor>().openAngle = 85f;
            MeshHelper.CreateBox("DoorLeaf_R", doorPivotR.transform,
                new Vector3(-0.58f, 1.18f, 0f), new Vector3(1.14f, 2.34f, 0.04f), mats.ClearGlass, false);
            MeshHelper.CreateBox("DoorFrame_R", doorPivotR.transform,
                new Vector3(-0.58f, 1.18f, 0f), new Vector3(1.16f, 2.36f, 0.05f), mats.AluminumMetal, true);
            MeshHelper.CreateBox("DoorHandle_R", doorPivotR.transform,
                new Vector3(-1.10f, 1.10f, 0f), new Vector3(0.04f, 0.35f, 0.10f), mats.AluminumMetal, false);

            // Institutional sign above entrance facing the floor 4 lobby
            MeshHelper.CreateTextSign("Sign_Auditorio_Piso4", audGroup.transform,
                new Vector3(0f, fy + 2.75f, zEnd + 0.13f), Vector3.zero,
                "AUDITORIO FICCT", mats, new Color(0.12f, 0.18f, 0.32f), new Color(0.95f, 0.78f, 0.28f), 2.2f, 0.42f);

            // Construct rich detailed auditorium interior (~181 m²) (photo 46)
            _rooms.BuildGrandAuditoriumInterior(audGroup.transform, fy, minX, maxX, zStart, zEnd);
        }

        private void BuildBalconyStudyStation(Transform parent, Vector3 center, MaterialLibrary mats)
        {
            GameObject station = MeshHelper.CreateGroup("BalconyStudyStation", parent, center);
            MeshHelper.CreateBox("TableTop", station.transform,
                new Vector3(0f, 0.74f, 0f), new Vector3(2.4f, 0.06f, 1.0f), mats.DeskWhite);
            MeshHelper.CreateBox("Leg_FL", station.transform,
                new Vector3(-1.12f, 0.36f, -0.42f), new Vector3(0.06f, 0.72f, 0.06f), mats.AluminumMetal, false);
            MeshHelper.CreateBox("Leg_FR", station.transform,
                new Vector3(1.12f, 0.36f, -0.42f), new Vector3(0.06f, 0.72f, 0.06f), mats.AluminumMetal, false);
            MeshHelper.CreateBox("Leg_BL", station.transform,
                new Vector3(-1.12f, 0.36f, 0.42f), new Vector3(0.06f, 0.72f, 0.06f), mats.AluminumMetal, false);
            MeshHelper.CreateBox("Leg_BR", station.transform,
                new Vector3(1.12f, 0.36f, 0.42f), new Vector3(0.06f, 0.72f, 0.06f), mats.AluminumMetal, false);

            // Student laptops
            MeshHelper.CreateBox("Laptop1_Base", station.transform,
                new Vector3(-0.55f, 0.78f, 0f), new Vector3(0.32f, 0.02f, 0.24f), mats.DarkMetal, false);
            MeshHelper.CreateBox("Laptop1_Screen", station.transform,
                new Vector3(-0.55f, 0.88f, -0.10f), new Vector3(0.32f, 0.20f, 0.02f), mats.DarkMetal, false);

            MeshHelper.CreateBox("Laptop2_Base", station.transform,
                new Vector3(0.55f, 0.78f, 0f), new Vector3(0.32f, 0.02f, 0.24f), mats.AluminumMetal, false);
            MeshHelper.CreateBox("Laptop2_Screen", station.transform,
                new Vector3(0.55f, 0.88f, 0.10f), new Vector3(0.32f, 0.20f, 0.02f), mats.AluminumMetal, false);

            _facilities.BuildStudentBench(station.transform, new Vector3(0f, 0f, -0.92f), 0f);
            _facilities.BuildStudentBench(station.transform, new Vector3(0f, 0f, 0.92f), 180f);
        }

        private void BuildCorridor(Transform parent, int floor, float fy, float clearHeight, MaterialLibrary mats)
        {
            GameObject corr = MeshHelper.CreateGroup("Corridor", parent);

            // Ceiling fluorescent light fixtures along corridor
            for (float z = 13.0f; z <= 41.0f; z += 4.6f)
            {
                bool withPointLight = Mathf.Approximately(z, 17.6f) || Mathf.Approximately(z, 31.4f);
                InteriorLightingHelper.AddCeilingLight(corr.transform, new Vector3(0f, fy + clearHeight - 0.03f, z), mats.FluorescentGlow, withPointLight);
            }

            // Transverse structural concrete beams across corridor ceiling at each structural bay (photos 27, 28)
            for (int b = 3; b <= 11; b++)
            {
                float beamZ = b * BuildingSpec.BayLength;
                MeshHelper.CreateBox($"CorridorTransverseBeam_{b}", corr.transform,
                    new Vector3(0f, fy + clearHeight - 0.15f, beamZ),
                    new Vector3(BuildingSpec.CorridorHalfWidth * 2f, 0.30f, 0.32f), mats.WhiteConcrete);
            }

            // Structural column pilasters (machones) along corridor walls at interaxes (photos 27, 28)
            float[] pilasterBays = { 11.4f, 15.2f, 19.0f, 21.6f, 26.6f, 30.4f, 31.8f, 38.0f, 41.8f };
            for (int p = 0; p < pilasterBays.Length; p++)
            {
                float pz = pilasterBays[p];
                MeshHelper.CreateBox($"CorridorPilaster_L_{p}", corr.transform,
                    new Vector3(-BuildingSpec.CorridorHalfWidth + 0.03f, fy + clearHeight * 0.5f, pz),
                    new Vector3(0.06f, clearHeight, 0.38f), mats.WhiteConcrete);
                MeshHelper.CreateBox($"CorridorPilaster_R_{p}", corr.transform,
                    new Vector3(BuildingSpec.CorridorHalfWidth - 0.03f, fy + clearHeight * 0.5f, pz),
                    new Vector3(0.06f, clearHeight, 0.38f), mats.WhiteConcrete);
            }

            // Floor 4 Entrance portal with aluminum structure, transom glass, hinged double glass doors & sign (photos 47, 49)
            if (floor == 4)
            {
                // Wall header above portal
                MeshHelper.CreateBox("Floor4PortalHeader", corr.transform,
                    new Vector3(0f, fy + 2.95f, 11.4f), new Vector3(BuildingSpec.CorridorHalfWidth * 2f, clearHeight - 2.70f, 0.16f), mats.WarmWall);

                // Aluminum perimeter frame & transom
                MeshHelper.CreateBox("Floor4PortalFrame_L", corr.transform,
                    new Vector3(-1.55f, fy + 1.35f, 11.4f), new Vector3(0.10f, 2.70f, 0.12f), mats.AluminumMetal);
                MeshHelper.CreateBox("Floor4PortalFrame_R", corr.transform,
                    new Vector3(1.55f, fy + 1.35f, 11.4f), new Vector3(0.10f, 2.70f, 0.12f), mats.AluminumMetal);
                MeshHelper.CreateBox("Floor4PortalFrame_Top", corr.transform,
                    new Vector3(0f, fy + 2.70f, 11.4f), new Vector3(BuildingSpec.CorridorHalfWidth * 2f, 0.08f, 0.12f), mats.AluminumMetal);
                MeshHelper.CreateBox("Floor4TransomBeam", corr.transform,
                    new Vector3(0f, fy + 2.22f, 11.4f), new Vector3(BuildingSpec.CorridorHalfWidth * 2f, 0.08f, 0.12f), mats.AluminumMetal);

                // Upper transom glass window above doors
                MeshHelper.CreateBox("Floor4TransomGlass", corr.transform,
                    new Vector3(0f, fy + 2.46f, 11.4f), new Vector3(BuildingSpec.CorridorHalfWidth * 2f - 0.20f, 0.40f, 0.04f), mats.ClearGlass, false);

                // Fixed side glass panels and door jamb mullions
                MeshHelper.CreateBox("Floor4SideGlass_L", corr.transform,
                    new Vector3(-1.32f, fy + 1.10f, 11.4f), new Vector3(0.36f, 2.16f, 0.04f), mats.ClearGlass, false);
                MeshHelper.CreateBox("Floor4Mullion_L", corr.transform,
                    new Vector3(-1.12f, fy + 1.10f, 11.4f), new Vector3(0.06f, 2.16f, 0.10f), mats.AluminumMetal);

                MeshHelper.CreateBox("Floor4SideGlass_R", corr.transform,
                    new Vector3(1.32f, fy + 1.10f, 11.4f), new Vector3(0.36f, 2.16f, 0.04f), mats.ClearGlass, false);
                MeshHelper.CreateBox("Floor4Mullion_R", corr.transform,
                    new Vector3(1.12f, fy + 1.10f, 11.4f), new Vector3(0.06f, 2.16f, 0.10f), mats.AluminumMetal);

                // Double swinging glazed doors with aluminum framing and stainless steel pull handles
                // Left door leaf (hinged on left mullion at X = -1.09f)
                GameObject doorPivotL = MeshHelper.CreateGroup("Floor4DoorPivot_L", corr.transform, new Vector3(-1.09f, fy, 11.4f));
                doorPivotL.AddComponent<DoorHingeAnchor>().openAngle = 88f;
                MeshHelper.CreateBox("Floor4GlassDoor_L", doorPivotL.transform,
                    new Vector3(0.53f, 1.10f, 0f), new Vector3(1.04f, 2.16f, 0.05f), mats.ClearGlass);
                MeshHelper.CreateBox("Floor4DoorFrame_L_Top", doorPivotL.transform,
                    new Vector3(0.53f, 2.15f, 0f), new Vector3(1.04f, 0.06f, 0.06f), mats.AluminumMetal, false);
                MeshHelper.CreateBox("Floor4DoorFrame_L_Bottom", doorPivotL.transform,
                    new Vector3(0.53f, 0.05f, 0f), new Vector3(1.04f, 0.10f, 0.06f), mats.AluminumMetal, false);
                MeshHelper.CreateBox("Floor4DoorFrame_L_Hinge", doorPivotL.transform,
                    new Vector3(0.03f, 1.10f, 0f), new Vector3(0.06f, 2.16f, 0.06f), mats.AluminumMetal, false);
                MeshHelper.CreateBox("Floor4DoorFrame_L_Lock", doorPivotL.transform,
                    new Vector3(1.03f, 1.10f, 0f), new Vector3(0.06f, 2.16f, 0.06f), mats.AluminumMetal, false);
                MeshHelper.CreateCylinder("Floor4DoorHandle_L", doorPivotL.transform,
                    new Vector3(0.96f, 1.10f, -0.06f), new Vector3(0.035f, 0.50f, 0.035f), mats.WaterFountainSteel, false);

                // Right door leaf (hinged on right mullion at X = 1.09f)
                GameObject doorPivotR = MeshHelper.CreateGroup("Floor4DoorPivot_R", corr.transform, new Vector3(1.09f, fy, 11.4f));
                doorPivotR.AddComponent<DoorHingeAnchor>().openAngle = -88f;
                MeshHelper.CreateBox("Floor4GlassDoor_R", doorPivotR.transform,
                    new Vector3(-0.53f, 1.10f, 0f), new Vector3(1.04f, 2.16f, 0.05f), mats.ClearGlass);
                MeshHelper.CreateBox("Floor4DoorFrame_R_Top", doorPivotR.transform,
                    new Vector3(-0.53f, 2.15f, 0f), new Vector3(1.04f, 0.06f, 0.06f), mats.AluminumMetal, false);
                MeshHelper.CreateBox("Floor4DoorFrame_R_Bottom", doorPivotR.transform,
                    new Vector3(-0.53f, 0.05f, 0f), new Vector3(1.04f, 0.10f, 0.06f), mats.AluminumMetal, false);
                MeshHelper.CreateBox("Floor4DoorFrame_R_Hinge", doorPivotR.transform,
                    new Vector3(-0.03f, 1.10f, 0f), new Vector3(0.06f, 2.16f, 0.06f), mats.AluminumMetal, false);
                MeshHelper.CreateBox("Floor4DoorFrame_R_Lock", doorPivotR.transform,
                    new Vector3(-1.03f, 1.10f, 0f), new Vector3(0.06f, 2.16f, 0.06f), mats.AluminumMetal, false);
                MeshHelper.CreateCylinder("Floor4DoorHandle_R", doorPivotR.transform,
                    new Vector3(-0.96f, 1.10f, -0.06f), new Vector3(0.035f, 0.50f, 0.035f), mats.WaterFountainSteel, false);

                // Institutional blue plaque on left corridor wall (photo 49: "PISO #4")
                MeshHelper.CreateTextSign("Floor4Sign_Wall", corr.transform,
                    new Vector3(-1.58f, fy + 1.80f, 10.60f), new Vector3(0f, 90f, 0f),
                    "PISO #4", mats, new Color(0.10f, 0.28f, 0.66f), Color.white, 1.10f, 0.38f);

                // Overhead lintel sign
                MeshHelper.CreateTextSign("Floor4Sign", corr.transform,
                    new Vector3(0f, fy + 2.85f, 11.32f), new Vector3(0f, 0f, 0f),
                    "PISO #4 - LABORATORIOS", mats, new Color(0.10f, 0.28f, 0.66f), Color.white, 2.4f, 0.42f);
            }

            // Lime green accent study zone with built-in wooden study desk and bench on floors 1..3 (photos 27, 28)
            if (floor >= 1 && floor <= 3)
            {
                float studyZ = 28.5f;
                // Positioned at X = 1.585f (flush against corridor inner wall surface at X = 1.60m)
                MeshHelper.CreateBox("LimeAccentWall", corr.transform,
                    new Vector3(1.585f, fy + clearHeight * 0.5f, studyZ),
                    new Vector3(0.02f, clearHeight - 0.08f, 4.40f), mats.LimeGreen, false);
                MeshHelper.CreateBox("StudyDesk", corr.transform,
                    new Vector3(1.22f, fy + 0.74f, studyZ),
                    new Vector3(0.70f, 0.05f, 3.40f), mats.WoodBrown);
                MeshHelper.CreateBox("StudyDeskLeg1", corr.transform,
                    new Vector3(0.92f, fy + 0.36f, studyZ - 1.45f),
                    new Vector3(0.06f, 0.72f, 0.55f), mats.CharcoalGray);
                MeshHelper.CreateBox("StudyDeskLeg2", corr.transform,
                    new Vector3(0.92f, fy + 0.36f, studyZ + 1.45f),
                    new Vector3(0.06f, 0.72f, 0.55f), mats.CharcoalGray);
                _facilities.BuildStudentBench(corr.transform, new Vector3(0.70f, fy, studyZ), -90f);
            }

            // Recessed drinking water fountain
            _facilities.BuildWaterFountain(corr.transform, new Vector3(-1.58f, fy, 24.0f), 90f);

            // Recessed red fire hose cabinet
            _facilities.BuildFireCabinet(corr.transform, new Vector3(-1.58f, fy, 36.0f), 90f);

            // Waste & recycling bins
            float binZ = 20.5f;
            MeshHelper.CreateBox("TrashBin_Blue", corr.transform,
                new Vector3(-1.40f, fy + 0.36f, binZ), new Vector3(0.36f, 0.72f, 0.36f), mats.RoyalBlue);
            MeshHelper.CreateBox("TrashBin_Green", corr.transform,
                new Vector3(-1.40f, fy + 0.36f, binZ + 0.5f), new Vector3(0.36f, 0.72f, 0.36f), mats.BolivianGreen);

            MeshHelper.CreateBox("CorridorEndHeader", corr.transform,
                new Vector3(0f, fy + clearHeight - 0.25f, BuildingSpec.RearZoneStartZ),
                new Vector3(BuildingSpec.CorridorHalfWidth * 2f, 0.50f, 0.16f), mats.WarmWall);

            // Corridor end baseboard
            MeshHelper.CreateBox("CorridorEndBaseboard", corr.transform,
                new Vector3(0f, fy + 0.04f, BuildingSpec.RearZoneStartZ - 0.01f),
                new Vector3(BuildingSpec.CorridorHalfWidth * 2f, 0.08f, 0.02f), mats.PorticoGray);
        }

        private void BuildRoom(
            Transform parent,
            int floor,
            bool leftSide,
            int roomIndex,
            float fy,
            float clearHeight,
            float minX,
            float maxX,
            float zStart,
            float zEnd,
            MaterialLibrary mats)
        {
            string code = BuildingSpec.GetRoomCode(floor, leftSide, roomIndex);
            GameObject room = MeshHelper.CreateGroup($"Room_{code}", parent);

            float dir = leftSide ? -1f : 1f;
            float wallX = leftSide ? -BuildingSpec.CorridorHalfWidth : BuildingSpec.CorridorHalfWidth;

            // Transverse partitions
            MeshHelper.CreateBox("PartitionFront", room.transform,
                new Vector3((minX + maxX) * 0.5f, fy + clearHeight * 0.5f, zStart),
                new Vector3(maxX - minX, clearHeight, BuildingSpec.WallThickness), mats.WarmWall);

            // Perimeter baseboard on front partition inside room
            MeshHelper.CreateBox("RoomBaseboard_Front", room.transform,
                new Vector3((minX + maxX) * 0.5f, fy + 0.04f, zStart + 0.10f),
                new Vector3(Mathf.Abs(maxX - minX), 0.08f, 0.02f), mats.PorticoGray);

            if (roomIndex == 2)
            {
                MeshHelper.CreateBox("PartitionRear", room.transform,
                    new Vector3((minX + maxX) * 0.5f, fy + clearHeight * 0.5f, zEnd),
                    new Vector3(maxX - minX, clearHeight, BuildingSpec.WallThickness), mats.WarmWall);

                // Perimeter baseboard on rear partition inside room
                MeshHelper.CreateBox("RoomBaseboard_Rear", room.transform,
                    new Vector3((minX + maxX) * 0.5f, fy + 0.04f, zEnd - 0.10f),
                    new Vector3(Mathf.Abs(maxX - minX), 0.08f, 0.02f), mats.PorticoGray);
            }

            // Corridor wall with alcove, interactive door, clerestory windows, and signage
            float doorCenterZ = zStart + 1.65f;
            BuildCorridorWallWithAlcove(room.transform, fy, clearHeight, wallX, dir, zStart, zEnd, doorCenterZ, code, mats);

            float innerMinX = Mathf.Min(minX, maxX) + 0.25f;
            float innerMaxX = Mathf.Max(minX, maxX) - 0.25f;

            // Specialized interior layout
            if (floor == 4)
            {
                if (leftSide && roomIndex == 0)
                    _rooms.BuildWoodenTableClassroomInterior(room.transform, fy, innerMinX, innerMaxX, zStart, zEnd, leftSide);
                else
                    _rooms.BuildComputerLabInterior(room.transform, fy, innerMinX, innerMaxX, zStart, zEnd, leftSide);
            }
            else
            {
                _rooms.BuildStandardClassroomInterior(room.transform, fy, innerMinX, innerMaxX, zStart, zEnd, leftSide);
            }
        }

        private void BuildCorridorWallWithAlcove(
            Transform parent,
            float fy,
            float clearHeight,
            float wallX,
            float intoRoomDir,
            float zStart,
            float zEnd,
            float doorZ,
            string roomCode,
            MaterialLibrary mats)
        {
            float alcoveHalf = BuildingSpec.DoorWidth * 0.5f + 0.14f;
            float alcoveZ0 = doorZ - alcoveHalf;
            float alcoveZ1 = doorZ + alcoveHalf;
            float alcoveWallX = wallX + intoRoomDir * BuildingSpec.AlcoveDepth;

            if (alcoveZ0 - zStart > 0.05f)
            {
                MeshHelper.CreateBox("CorrWall_Pre", parent,
                    new Vector3(wallX, fy + clearHeight * 0.5f, (zStart + alcoveZ0) * 0.5f),
                    new Vector3(BuildingSpec.WallThickness, clearHeight, alcoveZ0 - zStart), mats.WarmWall);

                // Corridor baseboard pre-alcove
                MeshHelper.CreateBox("Baseboard_Pre", parent,
                    new Vector3(wallX - intoRoomDir * (BuildingSpec.WallThickness * 0.5f + 0.01f), fy + 0.04f, (zStart + alcoveZ0) * 0.5f),
                    new Vector3(0.02f, 0.08f, alcoveZ0 - zStart), mats.PorticoGray);
            }

            float postLen = zEnd - alcoveZ1;
            float postMidZ = (alcoveZ1 + zEnd) * 0.5f;
            float winW = Mathf.Min(1.85f, postLen - 1.4f);
            float winZ0 = postMidZ - winW * 0.5f;
            float winZ1 = postMidZ + winW * 0.5f;

            MeshHelper.CreateBox("CorrWall_PostLow", parent,
                new Vector3(wallX, fy + 1.18f, postMidZ),
                new Vector3(BuildingSpec.WallThickness, 2.36f, postLen), mats.WarmWall);

            // Corridor baseboard post-alcove
            MeshHelper.CreateBox("Baseboard_Post", parent,
                new Vector3(wallX - intoRoomDir * (BuildingSpec.WallThickness * 0.5f + 0.01f), fy + 0.04f, postMidZ),
                new Vector3(0.02f, 0.08f, postLen), mats.PorticoGray);

            MeshHelper.CreateBox("CorrWall_PostTop", parent,
                new Vector3(wallX, fy + 3.20f, postMidZ),
                new Vector3(BuildingSpec.WallThickness, 0.52f, postLen), mats.WarmWall);

            MeshHelper.CreateBox("CorrWall_WinSideA", parent,
                new Vector3(wallX, fy + 2.65f, (alcoveZ1 + winZ0) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, 0.58f, winZ0 - alcoveZ1), mats.WarmWall);

            MeshHelper.CreateBox("CorrWall_WinSideB", parent,
                new Vector3(wallX, fy + 2.65f, (winZ1 + zEnd) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, 0.58f, zEnd - winZ1), mats.WarmWall);

            MeshHelper.CreateBox("ClerestoryGlass", parent,
                new Vector3(wallX, fy + 2.65f, postMidZ),
                new Vector3(0.04f, 0.55f, winW), mats.ClearGlass, false);
            MeshHelper.CreateBox("ClerestoryMullionA", parent,
                new Vector3(wallX, fy + 2.65f, postMidZ - winW * 0.16f),
                new Vector3(0.06f, 0.56f, 0.04f), mats.AluminumMetal, false);
            MeshHelper.CreateBox("ClerestoryMullionB", parent,
                new Vector3(wallX, fy + 2.65f, postMidZ + winW * 0.16f),
                new Vector3(0.06f, 0.56f, 0.04f), mats.AluminumMetal, false);

            float cheekCenterX = wallX + intoRoomDir * (BuildingSpec.AlcoveDepth * 0.5f);
            MeshHelper.CreateBox("AlcoveCheek_A", parent,
                new Vector3(cheekCenterX, fy + clearHeight * 0.5f, alcoveZ0),
                new Vector3(BuildingSpec.AlcoveDepth, clearHeight, 0.14f), mats.WarmWall);
            MeshHelper.CreateBox("AlcoveCheek_B", parent,
                new Vector3(cheekCenterX, fy + clearHeight * 0.5f, alcoveZ1),
                new Vector3(BuildingSpec.AlcoveDepth, clearHeight, 0.14f), mats.WarmWall);

            // Alcove cheek baseboards
            MeshHelper.CreateBox("Baseboard_CheekA", parent,
                new Vector3(cheekCenterX, fy + 0.04f, alcoveZ0 + (intoRoomDir > 0 ? 0.06f : -0.06f)),
                new Vector3(BuildingSpec.AlcoveDepth, 0.08f, 0.02f), mats.PorticoGray);
            MeshHelper.CreateBox("Baseboard_CheekB", parent,
                new Vector3(cheekCenterX, fy + 0.04f, alcoveZ1 - (intoRoomDir > 0 ? 0.06f : -0.06f)),
                new Vector3(BuildingSpec.AlcoveDepth, 0.08f, 0.02f), mats.PorticoGray);

            // Alcove entrance portal casing trim
            MeshHelper.CreateBox("AlcovePortalTrim_A", parent,
                new Vector3(wallX, fy + clearHeight * 0.5f, alcoveZ0),
                new Vector3(BuildingSpec.WallThickness + 0.04f, clearHeight, 0.06f), mats.WhiteConcrete);
            MeshHelper.CreateBox("AlcovePortalTrim_B", parent,
                new Vector3(wallX, fy + clearHeight * 0.5f, alcoveZ1),
                new Vector3(BuildingSpec.WallThickness + 0.04f, clearHeight, 0.06f), mats.WhiteConcrete);
            MeshHelper.CreateBox("AlcovePortalTrim_Top", parent,
                new Vector3(wallX, fy + clearHeight - 0.04f, doorZ),
                new Vector3(BuildingSpec.WallThickness + 0.04f, 0.08f, alcoveHalf * 2f), mats.WhiteConcrete);

            MeshHelper.CreateBox("AlcoveHeader", parent,
                new Vector3(alcoveWallX, fy + BuildingSpec.DoorHeight + (clearHeight - BuildingSpec.DoorHeight) * 0.5f, doorZ),
                new Vector3(BuildingSpec.WallThickness, clearHeight - BuildingSpec.DoorHeight, alcoveHalf * 2f), mats.WarmWall);

            // Structural door frame (jambs and lintel with rebate)
            MeshHelper.CreateBox("DoorFrame_JambA", parent,
                new Vector3(alcoveWallX, fy + BuildingSpec.DoorHeight * 0.5f, doorZ - BuildingSpec.DoorWidth * 0.5f - 0.035f),
                new Vector3(BuildingSpec.WallThickness + 0.04f, BuildingSpec.DoorHeight, 0.07f), mats.DarkWoodDoor);
            MeshHelper.CreateBox("DoorFrame_JambB", parent,
                new Vector3(alcoveWallX, fy + BuildingSpec.DoorHeight * 0.5f, doorZ + BuildingSpec.DoorWidth * 0.5f + 0.035f),
                new Vector3(BuildingSpec.WallThickness + 0.04f, BuildingSpec.DoorHeight, 0.07f), mats.DarkWoodDoor);
            MeshHelper.CreateBox("DoorFrame_Header", parent,
                new Vector3(alcoveWallX, fy + BuildingSpec.DoorHeight + 0.035f, doorZ),
                new Vector3(BuildingSpec.WallThickness + 0.04f, 0.07f, BuildingSpec.DoorWidth + 0.14f), mats.DarkWoodDoor);

            // Interactive wooden door
            GameObject pivot = MeshHelper.CreateGroup("DoorPivot", parent,
                new Vector3(alcoveWallX, fy, doorZ - BuildingSpec.DoorWidth * 0.5f));
            pivot.AddComponent<DoorHingeAnchor>().openAngle = (intoRoomDir < 0 ? -88f : 88f);

            MeshHelper.CreateBox("DoorLeaf", pivot.transform,
                new Vector3(0f, BuildingSpec.DoorHeight * 0.5f, BuildingSpec.DoorWidth * 0.5f),
                new Vector3(0.06f, BuildingSpec.DoorHeight, BuildingSpec.DoorWidth), mats.DarkWoodDoor);

            // Stainless steel door handle
            MeshHelper.CreateBox("DoorHandle", pivot.transform,
                new Vector3(intoRoomDir * 0.04f, 1.05f, BuildingSpec.DoorWidth - 0.10f),
                new Vector3(0.12f, 0.04f, 0.14f), mats.WaterFountainSteel, false);

            // Blue room plaque & schedule holder
            float signX = wallX - intoRoomDir * 0.105f;
            float signRotY = intoRoomDir < 0 ? -90f : 90f;
            MeshHelper.CreateTextSign("RoomPlaque", parent,
                new Vector3(signX, fy + 2.65f, alcoveZ0 - 0.25f),
                new Vector3(0f, signRotY, 0f),
                roomCode, mats, new Color(0.10f, 0.28f, 0.66f), Color.white, 0.42f, 0.24f);

            MeshHelper.CreateBox("ScheduleHolder", parent,
                new Vector3(signX, fy + 1.55f, alcoveZ1 + 0.38f),
                new Vector3(0.03f, 0.72f, 0.38f), mats.RoyalBlue, false);
        }
    }
}
