using System.Collections.Generic;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Pure C# planner for Floor 0 (Planta Baja).
    /// Responsible for computing exact, grid-aligned bounding boxes and openings
    /// for the 9 architectural zones and structural walls of Módulo 236.
    /// Zero UnityEngine / GameObject dependencies.
    /// </summary>
    public sealed class GroundFloorPlanner : IFloorPlanner
    {
        public int TargetFloor => 0;

        public const float PB_FrontServiceZ = 13.5f;
        public const float PB_LibStartZ = 19.0f;
        public const float PB_LibEndZ = 39.0f;
        public const float PB_RearRoomEndZ = 45.4f;
        public const float PB_RearEnd = 49.0f;

        public FloorPlanData Plan()
        {
            float fy = BuildingSpec.FloorY(0);
            float clearHeight = BuildingSpec.FloorHeight - BuildingSpec.SlabThickness;
            float leftWallLimitX = BuildingSpec.OuterWindowPlaneX; // 8.85m: flush to outer facade on West (Plaza) side, no exterior colonnade corridor
            float rightWallLimitX = BuildingSpec.GroundColonnadeWallX; // 7.45m: recessed for Right Colonnade Gallery on East (Parking) side
            float outerLimitX = BuildingSpec.OuterWindowPlaneX;

            var zones = new List<ZonePlanData>
            {
                // Zone 01: Vestíbulo Ingreso (Z = 0.0 .. 13.5, X = -2.65 .. 3.45)
                new ZonePlanData(
                    "PB_01_Vestibulo_Ingreso",
                    "01 VESTIBULO INGRESO",
                    -2.65f, 3.45f, 0.0f, PB_FrontServiceZ,
                    m => m.TileFloor,
                    isOpenExterior: false
                ),

                // Zone 02: Escaleras y Oficina PB (Z = 5.8 .. 11.3, X = -leftWallLimitX .. -2.65)
                new ZonePlanData(
                    "PB_02_Escaleras_Y_Oficina",
                    "02 ESCALERAS Y OFICINA PB",
                    -leftWallLimitX, -2.65f, 5.8f, 11.3f,
                    m => m.GraniteSpeckled,
                    isOpenExterior: false
                ),

                // Zone 03: Ascensores Lobby (Z = 5.8 .. 11.3, X = 3.45 .. rightWallLimitX)
                new ZonePlanData(
                    "PB_03_Ascensores_Lobby",
                    "03 ASCENSORES LOBBY",
                    3.45f, rightWallLimitX, 5.8f, 11.3f,
                    m => m.TileFloor,
                    isOpenExterior: false
                ),

                // Zone 04: Atención al Estudiante (Z = 13.5 .. 19.0, X = -leftWallLimitX .. rightWallLimitX)
                new ZonePlanData(
                    "PB_04_Atencion_Al_Estudiante",
                    "04 ATENCION AL ESTUDIANTE",
                    -leftWallLimitX, rightWallLimitX, PB_FrontServiceZ, PB_LibStartZ,
                    m => m.DeskWhite,
                    isOpenExterior: false,
                    new[] { new OpeningData(OpeningType.ServiceWindow, 0f, 4.0f, 1.4f, 1.0f) }
                ),

                // Zone 05: Gran Biblioteca (Z = 19.0 .. 39.0, X = -leftWallLimitX .. rightWallLimitX)
                new ZonePlanData(
                    "PB_05_Gran_Biblioteca",
                    "05 GRAN BIBLIOTECA",
                    -leftWallLimitX, rightWallLimitX, PB_LibStartZ, PB_LibEndZ,
                    m => m.TileFloor,
                    isOpenExterior: false,
                    new[] { new OpeningData(OpeningType.DoubleDoor, 0f, 2.0f, 2.4f) }
                ),

                // Zone 06: Galería Abierta Derecha (Z = 13.5 .. 45.4, X = rightWallLimitX .. outerLimitX)
                new ZonePlanData(
                    "PB_06_Galeria_Abierta_Derecha",
                    "06 GALERIA DERECHA",
                    rightWallLimitX, outerLimitX, PB_FrontServiceZ, PB_RearRoomEndZ,
                    m => m.TileFloor,
                    isOpenExterior: true
                ),

                // Zone 07: Centro Interno (Z = 39.0 .. 45.4, X = -leftWallLimitX .. -1.00)
                new ZonePlanData(
                    "PB_07_Centro_Interno",
                    "07 CENTRO INTERNO",
                    -leftWallLimitX, -1.00f, PB_LibEndZ, PB_RearRoomEndZ,
                    m => m.TileFloor,
                    isOpenExterior: false,
                    new[] { new OpeningData(OpeningType.GlazedPartition, -4.2f, 5.0f, 2.5f) }
                ),

                // Zone 08: Snack FICCT (Z = 39.0 .. 45.4, X = -1.00 .. rightWallLimitX)
                new ZonePlanData(
                    "PB_08_Snack_FICCT",
                    "08 SNACK FICCT",
                    -1.00f, rightWallLimitX, PB_LibEndZ, PB_RearRoomEndZ,
                    m => m.TileFloor,
                    isOpenExterior: false,
                    new[] { new OpeningData(OpeningType.ServiceWindow, 3.2f, 6.0f, 2.5f) }
                ),

                // Zone 09: MiniPasillo Trasero (Z = 45.4 .. 49.0, X = -leftWallLimitX .. outerLimitX)
                new ZonePlanData(
                    "PB_09_MiniPasillo_Trasero",
                    "09 PASILLO TRASERO",
                    -leftWallLimitX, outerLimitX, PB_RearRoomEndZ, PB_RearEnd,
                    m => m.TileFloor,
                    isOpenExterior: false
                )
            };

            var walls = new List<WallSegmentData>
            {
                // Front boundary wall with service window / door at Z = 13.5
                new WallSegmentData("Wall_PB_FrontBoundary_Z13.5", WallOrientation.AlongX, PB_FrontServiceZ,
                    -leftWallLimitX, rightWallLimitX, BuildingSpec.WallThickness, clearHeight,
                    new[] {
                        new OpeningData(OpeningType.ServiceWindow, 0.80f, 4.80f, 1.40f, 1.00f),
                        new OpeningData(OpeningType.StandardDoor, 5.80f, 1.10f, 2.80f, 0.00f)
                    }),

                // Wall between Atención and Library at Z = 19.0
                new WallSegmentData("Wall_PB_Atencion_Library_Z19.0", WallOrientation.AlongX, PB_LibStartZ,
                    -leftWallLimitX, rightWallLimitX, BuildingSpec.WallThickness, clearHeight),

                // Wall between Library and Rear Rooms at Z = 39.0
                new WallSegmentData("Wall_PB_Library_Rear_Z39.0", WallOrientation.AlongX, PB_LibEndZ,
                    -leftWallLimitX, rightWallLimitX, BuildingSpec.WallThickness, clearHeight),

                // Dividing wall between Centro Interno and Snack at X = -1.00
                new WallSegmentData("Wall_PB_Centro_Snack_Divider_X_minus1", WallOrientation.AlongZ, -1.00f,
                    PB_LibEndZ, PB_RearRoomEndZ, BuildingSpec.WallThickness, clearHeight),

                // Rear structural divider with glazed openings for Centro Interno and Snack storefront at Z = 45.4
                new WallSegmentData("Wall_PB_RearDivider_Z45.4", WallOrientation.AlongX, PB_RearRoomEndZ,
                    -leftWallLimitX, rightWallLimitX, BuildingSpec.WallThickness, clearHeight,
                    new[] {
                        new OpeningData(OpeningType.GlazedPartition, -4.20f, 6.10f, 2.50f, 0.00f),
                        new OpeningData(OpeningType.GlazedPartition, 3.20f, 8.10f, 2.50f, 0.00f)
                    }),

                // Longitudinal wall separating Ground Floor interior from Galería Abierta at X = rightWallLimitX
                new WallSegmentData("Wall_PB_Interior_Galeria_Divider_X_right", WallOrientation.AlongZ, rightWallLimitX,
                    PB_FrontServiceZ, PB_RearRoomEndZ, BuildingSpec.WallThickness, clearHeight,
                    new[] {
                        new OpeningData(OpeningType.DoubleDoor, 23.5f, 2.10f, 2.50f),
                        new OpeningData(OpeningType.StandardDoor, 42.0f, 1.15f, 2.25f)
                    }),

                // Left exterior wall at X = -leftWallLimitX
                new WallSegmentData("Wall_PB_Exterior_Left", WallOrientation.AlongZ, -leftWallLimitX,
                    PB_FrontServiceZ, PB_RearRoomEndZ, BuildingSpec.WallThickness, clearHeight)
            };

            return new FloorPlanData(0, fy, clearHeight, rightWallLimitX, zones, walls);
        }
    }
}
