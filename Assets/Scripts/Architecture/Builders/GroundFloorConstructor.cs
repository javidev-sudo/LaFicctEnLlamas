using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Pure constructor for Floor 0 (Planta Baja).
    /// Consumes a FloorPlanData contract (produced by GroundFloorPlanner) and generates
    /// the physical 2D layout plates, zone groups, walls, and delegates specialized furnishings.
    /// Strictly separated from layout calculations.
    /// </summary>
    public sealed class GroundFloorConstructor : IFloorConstructor
    {
        private readonly FacilityInteriorBuilder _facilities;
        private readonly RoomInteriorBuilder _rooms;

        public GroundFloorConstructor(FacilityInteriorBuilder facilities, RoomInteriorBuilder rooms)
        {
            _facilities = facilities;
            _rooms = rooms;
        }

        public GameObject Construct(Transform parent, FloorPlanData plan, MaterialLibrary mats)
        {
            GameObject pbLayout = MeshHelper.CreateGroup("PlantaBaja_Layout_2D", parent);
            float fy = plan.ElevationY;

            // 1. Build discrete Zone Groups, 2D Floor Plates, and Blueprint Labels (Exclude vertical shafts)
            foreach (var zone in plan.Zones)
            {
                GameObject zoneGroup = MeshHelper.CreateGroup(zone.Id, pbLayout.transform);
                if (!zone.Id.Contains("Escaleras") && !zone.Id.Contains("Ascensores"))
                {
                    BuildZonePlateAndLabel(zoneGroup.transform, zone, fy, mats);
                }

                // Build specialized interior systems inside their designated zone container
                BuildSpecializedZoneInterior(zoneGroup.transform, zone, fy);
            }

            // 2. Build Structural & Partition Walls from the Plan
            GameObject extWallsGroup = MeshHelper.CreateGroup("GroundRecessedExtWalls", pbLayout.transform);
            GameObject partitionsGroup = MeshHelper.CreateGroup("GroundPartitions", pbLayout.transform);

            foreach (var wall in plan.Walls)
            {
                Transform wallParent = wall.Name.Contains("Ext") ? extWallsGroup.transform : partitionsGroup.transform;
                BuildWallSegment(wallParent, wall, fy, mats);
            }

            return pbLayout;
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

        private void BuildSpecializedZoneInterior(Transform zoneParent, ZonePlanData zone, float fy)
        {
            switch (zone.Id)
            {
                case "PB_01_Vestibulo_Ingreso":
                    _facilities?.BuildEntranceHall(zoneParent, fy, zone.MinX, zone.MaxX, zone.MinZ, zone.MaxZ);
                    break;

                case "PB_02_Escaleras_Y_Oficina":
                    _facilities?.BuildStairsAndOfficePB(zoneParent, fy, zone.MinX, zone.MaxX, zone.MinZ, zone.MaxZ);
                    break;

                case "PB_03_Ascensores_Lobby":
                    _facilities?.BuildElevatorLobbyPB(zoneParent, fy, zone.MinX, zone.MaxX, zone.MinZ, zone.MaxZ);
                    break;

                case "PB_04_Atencion_Al_Estudiante":
                    _facilities?.BuildStudentServiceCounter(zoneParent, fy, zone.MinX, zone.MaxX, zone.MinZ, zone.MaxZ);
                    break;

                case "PB_05_Gran_Biblioteca":
                    _rooms?.BuildLibrary(zoneParent, fy, zone.MinX, zone.MaxX, zone.MinZ, zone.MaxZ);
                    break;

                case "PB_06_Galeria_Abierta_Derecha":
                    _facilities?.BuildRightGalleryPB(zoneParent, fy, zone.MinX, zone.MaxX, zone.MinZ, zone.MaxZ);
                    break;

                case "PB_07_Centro_Interno":
                    _rooms?.BuildCentroInternoPB(zoneParent, fy, zone.MinX, zone.MaxX, zone.MinZ, zone.MaxZ);
                    break;

                case "PB_08_Snack_FICCT":
                    _facilities?.BuildSnackKiosk(zoneParent, fy, zone.MinX, zone.MaxX, zone.MinZ, zone.MaxZ);
                    break;

                case "PB_09_MiniPasillo_Trasero":
                    _facilities?.BuildRearMiniHallwayPB(zoneParent, fy, zone.MinX, zone.MaxX, zone.MinZ, zone.MaxZ);
                    break;
            }
        }

        private void BuildWallSegment(Transform parent, WallSegmentData wall, float fy, MaterialLibrary mats)
        {
            if (wall.Openings == null || wall.Openings.Count == 0)
            {
                // Solid continuous wall
                Vector3 center;
                Vector3 size;

                if (wall.Orientation == WallOrientation.AlongX)
                {
                    center = new Vector3((wall.StartCoord + wall.EndCoord) * 0.5f, fy + wall.Height * 0.5f, wall.FixedCoord);
                    size = new Vector3(wall.Length, wall.Height, wall.Thickness);
                }
                else
                {
                    center = new Vector3(wall.FixedCoord, fy + wall.Height * 0.5f, (wall.StartCoord + wall.EndCoord) * 0.5f);
                    size = new Vector3(wall.Thickness, wall.Height, wall.Length);
                }

                MeshHelper.CreateBox(wall.Name, parent, center, size, mats.WarmWall);
                return;
            }

            // Wall with openings: construct piers, sills, and lintels to eliminate gaps and overlaps
            GameObject wallGroup = MeshHelper.CreateGroup(wall.Name, parent);
            float currentCoord = wall.StartCoord;

            for (int i = 0; i < wall.Openings.Count; i++)
            {
                var op = wall.Openings[i];
                float opStart = Mathf.Max(wall.StartCoord, op.MinCoord);
                float opEnd = Mathf.Min(wall.EndCoord, op.MaxCoord);

                // Pier before opening
                if (opStart > currentCoord + 0.05f)
                {
                    BuildWallPiece(wallGroup.transform, wall, fy, currentCoord, opStart, 0f, wall.Height, mats);
                }

                // Sill below opening (if any)
                if (op.SillHeight > 0.05f)
                {
                    BuildWallPiece(wallGroup.transform, wall, fy, opStart, opEnd, 0f, op.SillHeight, mats);
                }

                // Lintel above opening
                float lintelBottom = op.SillHeight + op.Height;
                if (lintelBottom < wall.Height - 0.05f)
                {
                    BuildWallPiece(wallGroup.transform, wall, fy, opStart, opEnd, lintelBottom, wall.Height, mats);
                }

                currentCoord = opEnd;
            }

            // Final pier after last opening
            if (currentCoord < wall.EndCoord - 0.05f)
            {
                BuildWallPiece(wallGroup.transform, wall, fy, currentCoord, wall.EndCoord, 0f, wall.Height, mats);
            }
        }

        private void BuildWallPiece(Transform parent, WallSegmentData wall, float fy, float startCoord, float endCoord, float bottomY, float topY, MaterialLibrary mats)
        {
            float len = endCoord - startCoord;
            if (len <= 0.02f) return;

            float h = topY - bottomY;
            if (h <= 0.02f) return;

            float midCoord = (startCoord + endCoord) * 0.5f;
            float midY = fy + (bottomY + topY) * 0.5f;

            Vector3 center;
            Vector3 size;

            if (wall.Orientation == WallOrientation.AlongX)
            {
                center = new Vector3(midCoord, midY, wall.FixedCoord);
                size = new Vector3(len, h, wall.Thickness);
            }
            else
            {
                center = new Vector3(wall.FixedCoord, midY, midCoord);
                size = new Vector3(wall.Thickness, h, len);
            }

            MeshHelper.CreateBox("Wall_Piece", parent, center, size, mats.WarmWall);
        }
    }
}
