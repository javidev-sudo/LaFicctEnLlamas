using System;
using System.Collections.Generic;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Pure C# planner for Upper Floors (Floors 1 to 4).
    /// Responsible for computing exact, grid-aligned bounding boxes, zones, and room codes
    /// for classrooms, laboratories, auditorium, data center, and restroom wings of Módulo 236.
    /// Strictly adheres to the 10cm grid contract (BuildingGrid.Snap).
    /// Zero UnityEngine / GameObject dependencies.
    /// </summary>
    public sealed class UpperFloorPlanner : IFloorPlanner
    {
        public int TargetFloor { get; }

        public UpperFloorPlanner(int targetFloor)
        {
            if (targetFloor < 1 || targetFloor >= BuildingSpec.FloorCount)
                throw new ArgumentOutOfRangeException(nameof(targetFloor), $"UpperFloorPlanner supports floors 1 to {BuildingSpec.FloorCount - 1}, but received {targetFloor}.");

            TargetFloor = targetFloor;
        }

        public FloorPlanData Plan()
        {
            float fy = BuildingSpec.FloorY(TargetFloor);
            float clearHeight = BuildingSpec.FloorHeight - BuildingSpec.SlabThickness;
            float wallLimitX = BuildingSpec.OuterWindowPlaneX;

            var zones = new List<ZonePlanData>();

            // 1. Front Zone (Balcony on F1, Overlook Lounge on F2..F4)
            if (TargetFloor == 1)
            {
                zones.Add(new ZonePlanData(
                    $"F1_01_Balcon_Frontal",
                    "01 BALCON FRONTAL",
                    -wallLimitX, wallLimitX, 0.70f, BuildingSpec.CoreStartZ,
                    m => m.TileFloor,
                    isOpenExterior: true
                ));
            }
            else
            {
                zones.Add(new ZonePlanData(
                    $"F{TargetFloor}_01_Mirador_Lounge",
                    $"01 MIRADOR Y ESTUDIO P{TargetFloor}",
                    -wallLimitX, wallLimitX, 0.70f, BuildingSpec.CoreStartZ,
                    m => m.TileFloor,
                    isOpenExterior: false
                ));
            }

            // 2. Circulation Core: Stairs (Left), Elevators (Right), Lobby (Center)
            zones.Add(new ZonePlanData(
                $"F{TargetFloor}_02_Escaleras_Principal",
                $"02 ESCALERAS P{TargetFloor}",
                BuildingSpec.MainStairMinX, BuildingSpec.MainStairMaxX,
                BuildingSpec.MainStairMinZ, BuildingSpec.MainStairMaxZ,
                m => m.GraniteSpeckled,
                isOpenExterior: false
            ));

            zones.Add(new ZonePlanData(
                $"F{TargetFloor}_03_Ascensores_Lobby",
                $"03 ASCENSORES P{TargetFloor}",
                BuildingSpec.ElevatorWallX, 7.45f,
                5.80f, 11.30f,
                m => m.CreamElevatorDoor,
                isOpenExterior: false
            ));

            zones.Add(new ZonePlanData(
                $"F{TargetFloor}_04_Lobby_Circulacion",
                $"04 LOBBY CENTRAL P{TargetFloor}",
                -2.65f, 3.45f, BuildingSpec.CoreStartZ, BuildingSpec.CoreEndZ,
                m => m.TileFloor,
                isOpenExterior: false
            ));

            // 3. Central Corridor
            zones.Add(new ZonePlanData(
                $"F{TargetFloor}_05_Pasillo_Central",
                $"05 PASILLO CENTRAL P{TargetFloor}",
                -BuildingSpec.CorridorHalfWidth, BuildingSpec.CorridorHalfWidth,
                BuildingSpec.ClassZoneStartZ, BuildingSpec.ClassZoneEndZ,
                m => m.TileFloor,
                isOpenExterior: false
            ));

            // 4. Room Bays (3 on Left, 3 on Right)
            for (int i = 0; i < 3; i++)
            {
                float zStart = BuildingSpec.RoomBoundsZ[i];
                float zEnd = BuildingSpec.RoomBoundsZ[i + 1];

                // Left room
                string leftCode = BuildingSpec.GetRoomCode(TargetFloor, true, i);
                string leftTitle = GetRoomTitle(TargetFloor, true, i, leftCode);
                zones.Add(new ZonePlanData(
                    $"F{TargetFloor}_Left_Bay_{i}_{leftCode}",
                    leftTitle,
                    -wallLimitX, -BuildingSpec.CorridorHalfWidth, zStart, zEnd,
                    m => GetRoomFloorMaterial(TargetFloor, true, i, m),
                    isOpenExterior: false
                ));

                // Right room
                string rightCode = BuildingSpec.GetRoomCode(TargetFloor, false, i);
                string rightTitle = GetRoomTitle(TargetFloor, false, i, rightCode);
                zones.Add(new ZonePlanData(
                    $"F{TargetFloor}_Right_Bay_{i}_{rightCode}",
                    rightTitle,
                    BuildingSpec.CorridorHalfWidth, wallLimitX, zStart, zEnd,
                    m => GetRoomFloorMaterial(TargetFloor, false, i, m),
                    isOpenExterior: false
                ));
            }

            // 5. Rear Restrooms / Data Center
            float rearZ0 = BuildingSpec.RearZoneStartZ;
            float rearZ1 = BuildingSpec.RearZoneEndZ - 0.4f;

            // Left: Men's Restroom on all upper floors
            zones.Add(new ZonePlanData(
                $"F{TargetFloor}_Rear_Bano_Varones",
                "",
                -wallLimitX, -BuildingSpec.CorridorHalfWidth, rearZ0, rearZ1,
                m => m.BathroomTile,
                isOpenExterior: false
            ));

            // Right: Women's Restroom (F1..F3) or Data Center (F4)
            if (TargetFloor <= 3)
            {
                zones.Add(new ZonePlanData(
                    $"F{TargetFloor}_Rear_Bano_Damas",
                    "",
                    BuildingSpec.CorridorHalfWidth, wallLimitX, rearZ0, rearZ1,
                    m => m.BathroomTile,
                    isOpenExterior: false
                ));
            }
            else
            {
                zones.Add(new ZonePlanData(
                    $"F4_Rear_Data_Center",
                    "DATA CENTER FICCT",
                    BuildingSpec.CorridorHalfWidth, wallLimitX, rearZ0, rearZ1,
                    m => m.CharcoalGray,
                    isOpenExterior: false
                ));
            }

            // Transverse and corridor partition walls
            var walls = new List<WallSegmentData>();

            for (int i = 0; i <= 3; i++)
            {
                float z = BuildingSpec.RoomBoundsZ[i];
                // Left transverse partition
                walls.Add(new WallSegmentData($"Wall_F{TargetFloor}_Partition_L_{i}", WallOrientation.AlongX, z,
                    -wallLimitX, -BuildingSpec.CorridorHalfWidth, BuildingSpec.WallThickness, clearHeight));

                // Right transverse partition
                walls.Add(new WallSegmentData($"Wall_F{TargetFloor}_Partition_R_{i}", WallOrientation.AlongX, z,
                    BuildingSpec.CorridorHalfWidth, wallLimitX, BuildingSpec.WallThickness, clearHeight));
            }

            return new FloorPlanData(TargetFloor, fy, clearHeight, wallLimitX, zones, walls);
        }

        private static string GetRoomTitle(int floor, bool leftSide, int index, string code)
        {
            if (floor == 4)
            {
                if (leftSide && index == 0) return "AULA 236-42 (DISEÑO)";
                return $"{code} LAB COMPUTACION";
            }
            if (floor == 1 && !leftSide && index == 1)
            {
                return "AUDITORIO FICCT (AULA 15)";
            }
            return $"AULA {code}";
        }

        private static UnityEngine.Material GetRoomFloorMaterial(int floor, bool leftSide, int index, MaterialLibrary mats)
        {
            if (floor == 4)
                return mats.DeskWhite;
            if (floor == 1 && !leftSide && index == 1)
                return mats.WoodBrown;
            return mats.TileFloor;
        }
    }
}
