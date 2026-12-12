using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Master orchestrator for constructing the 5-story interior of Módulo 236 (FICCT - UAGRM).
    /// Coordinates floor slabs, corridors, and delegates specialized construction to:
    /// - CirculationBuilder: dual elevators and granite staircases.
    /// - RoomInteriorBuilder: library, classrooms, computer labs, auditorium, and faculty offices.
    /// - FacilityInteriorBuilder: restrooms, student service counter, snack kiosk, and amenities.
    /// </summary>
    public sealed class InteriorBuilder
    {
        private readonly MaterialLibrary _mats;
        private readonly float _clearHeight = BuildingSpec.FloorHeight - BuildingSpec.SlabThickness;

        private readonly CirculationBuilder _circulation;
        private readonly RoomInteriorBuilder _rooms;
        private readonly FacilityInteriorBuilder _facilities;
        private readonly GroundFloorPlanner _groundPlanner;
        private readonly GroundFloorConstructor _groundConstructor;
        private readonly UpperFloorConstructor _upperConstructor;

        public InteriorBuilder(MaterialLibrary mats)
        {
            _mats = mats;
            _circulation = new CirculationBuilder(mats);
            _rooms = new RoomInteriorBuilder(mats);
            _facilities = new FacilityInteriorBuilder(mats);
            _groundPlanner = new GroundFloorPlanner();
            _groundConstructor = new GroundFloorConstructor(_facilities, _rooms);
            _upperConstructor = new UpperFloorConstructor(_facilities, _rooms);
        }

        public GameObject Build(Transform parent)
        {
            GameObject root = MeshHelper.CreateGroup("InteriorBuilding", parent);

            BuildSlabsAndCeilings(root.transform);
            _circulation.BuildElevators(root.transform);
            _circulation.BuildStaircases(root.transform);

            // Floor 0 (Planta Baja 2D Architectural Layout)
            BuildFloor(root.transform, 0);

            // Upper floors 1 to 4 grouped so they can be easily hidden/isolated for 2D PB editing
            GameObject upperFloors = MeshHelper.CreateGroup("UpperFloors", root.transform);
            for (int f = 1; f < BuildingSpec.FloorCount; f++)
                BuildFloor(upperFloors.transform, f);

            return root;
        }

        private void BuildSlabsAndCeilings(Transform parent)
        {
            GameObject slabs = MeshHelper.CreateGroup("FloorSlabs", parent);
            Rect[] openings =
            {
                new Rect(3.40f, 5.80f, 2.30f, 5.50f), // 2-elevator shaft, aligned with the lobby wall (Z = 5.80..11.30)
                new Rect(BuildingSpec.MainStairMinX, BuildingSpec.MainStairMinZ,
                    BuildingSpec.MainStairMaxX - BuildingSpec.MainStairMinX,
                    BuildingSpec.MainStairMaxZ - BuildingSpec.MainStairMinZ)
            };

            // Slab_F0 is the ground base floor plate spanning from FrontZMin to BuildingLength
            float totalLen = BuildingSpec.BuildingLength - BuildingSpec.FrontZMin;
            float totalCenterZ = (BuildingSpec.FrontZMin + BuildingSpec.BuildingLength) * 0.5f;

            MeshHelper.CreateBox("Slab_F0", slabs.transform,
                new Vector3(0f, -BuildingSpec.SlabThickness * 0.5f, totalCenterZ),
                new Vector3(BuildingSpec.BuildingWidth, BuildingSpec.SlabThickness, totalLen),
                _mats.TileFloor);

            // Upper floor slabs and ceilings grouped so they can be isolated with 1 click
            GameObject upperSlabs = MeshHelper.CreateGroup("UpperFloorSlabs", slabs.transform);

            for (int f = 1; f < BuildingSpec.FloorCount; f++)
            {
                float fy = BuildingSpec.FloorY(f);
                float slabStartZ = (f == 4) ? BuildingSpec.FrontZMin : BuildingSpec.CoreStartZ;

                MeshHelper.CreateSlabWithOpenings($"Slab_F{f}", upperSlabs.transform,
                    -BuildingSpec.OuterWindowPlaneX, BuildingSpec.OuterWindowPlaneX,
                    slabStartZ, BuildingSpec.BuildingLength,
                    fy, BuildingSpec.SlabThickness, _mats.TileFloor, openings);

                // Bright white ceiling lining on underside of slab for floor f-1
                MeshHelper.CreateSlabWithOpenings($"Ceiling_F{f - 1}", upperSlabs.transform,
                    -BuildingSpec.OuterWindowPlaneX, BuildingSpec.OuterWindowPlaneX,
                    slabStartZ, BuildingSpec.BuildingLength,
                    fy - BuildingSpec.SlabThickness + 0.02f, 0.03f, _mats.CeilingWhite, openings);

                if (f == 1)
                {
                    // Floor 1 expanded balcony slab (from FrontZMin = -3.8m to CoreStartZ = 3.8m, depth 7.6m)
                    float balcCenterZ = (BuildingSpec.FrontZMin + BuildingSpec.CoreStartZ) * 0.5f;
                    float balcLen = BuildingSpec.CoreStartZ - BuildingSpec.FrontZMin;
                    MeshHelper.CreateBox("Slab_F1_Balcony", upperSlabs.transform,
                        new Vector3(0f, fy - BuildingSpec.SlabThickness * 0.5f, balcCenterZ),
                        new Vector3(BuildingSpec.BuildingWidth - 0.2f, BuildingSpec.SlabThickness, balcLen),
                        _mats.TileFloor);
                }
                else if (f < 4)
                {
                    // Floors 2 & 3: front bay floor slab
                    float frontBayCenterZ = (BuildingSpec.FrontZMin + BuildingSpec.CoreStartZ) * 0.5f;
                    float frontBayLen = BuildingSpec.CoreStartZ - BuildingSpec.FrontZMin;
                    MeshHelper.CreateBox($"Slab_F{f}_FrontBay", upperSlabs.transform,
                        new Vector3(0f, fy - BuildingSpec.SlabThickness * 0.5f, frontBayCenterZ),
                        new Vector3(BuildingSpec.BuildingWidth - 1.4f, BuildingSpec.SlabThickness, frontBayLen),
                        _mats.TileFloor);
                }
            }

            // Top ceiling slab (Floor 4 ceiling spanning full building from FrontZMin to BuildingLength)
            // Includes openings for both elevator shaft and roof access stair shaft
            float topCeilY = BuildingSpec.FloorY(BuildingSpec.FloorCount);
            MeshHelper.CreateSlabWithOpenings("Slab_Ceiling_F4", upperSlabs.transform,
                -BuildingSpec.OuterWindowPlaneX, BuildingSpec.OuterWindowPlaneX,
                BuildingSpec.FrontZMin, BuildingSpec.BuildingLength,
                topCeilY, BuildingSpec.SlabThickness, _mats.CeilingWhite, openings);
        }

        private void BuildFloor(Transform parent, int floor)
        {
            float fy = BuildingSpec.FloorY(floor);
            GameObject floorRoot = MeshHelper.CreateGroup($"Floor_{floor}", parent);

            if (floor == 0)
            {
                BuildLobbyAndFrontBoundaryPB(floorRoot.transform, fy);
                BuildCorridorPB(floorRoot.transform, fy);

                // Decoupled Procedural Architecture: FloorPlanData planned by GroundFloorPlanner,
                // constructed by GroundFloorConstructor.
                FloorPlanData plan = _groundPlanner.Plan();
                _groundConstructor.Construct(floorRoot.transform, plan, _mats);
            }
            else
            {
                // Decoupled Procedural Architecture: FloorPlanData planned by UpperFloorPlanner,
                // constructed by UpperFloorConstructor.
                var upperPlanner = new UpperFloorPlanner(floor);
                FloorPlanData plan = upperPlanner.Plan();
                _upperConstructor.Construct(floorRoot.transform, plan, _mats);
            }
        }

        private void BuildLobbyAndFrontBoundaryPB(Transform parent, float fy)
        {
            GameObject lobby = MeshHelper.CreateGroup("FrontLobby", parent);

            // Planta Baja (PB): Open front entrance + waiting benches ONLY in front of the module / elevators
            _facilities.BuildStudentBench(lobby.transform, new Vector3(4.2f, fy, 2.3f), 0f);
            _facilities.BuildStudentBench(lobby.transform, new Vector3(6.2f, fy, 2.3f), 0f);

            // Left wall spanning front lobby up to Atención al Estudiante (Z = 3.8..14.5) flush to outer window plane
            MeshHelper.CreateBox("GroundSideWall_L", lobby.transform,
                new Vector3(-BuildingSpec.OuterWindowPlaneX, fy + _clearHeight * 0.5f, 9.15f),
                new Vector3(0.16f, _clearHeight, 10.7f), _mats.WarmWall);

            InteriorLightingHelper.AddCeilingLight(lobby.transform, new Vector3(0f, fy + _clearHeight - 0.03f, 7.2f), _mats.FluorescentGlow, true);
        }

        private void BuildCorridorPB(Transform parent, float fy)
        {
            GameObject corr = MeshHelper.CreateGroup("Corridor", parent);

            // Planta Baja lighting runs along right-side colonnade gallery (X = 8.6m) & rear mini-hallway (Z = 40.6m)
            for (float z = 14.0f; z <= 42.0f; z += 5.6f)
            {
                InteriorLightingHelper.AddCeilingLight(corr.transform,
                    new Vector3(8.6f, fy + _clearHeight - 0.03f, z), _mats.FluorescentGlow, Mathf.Approximately(z, 19.6f));
            }
            InteriorLightingHelper.AddCeilingLight(corr.transform,
                new Vector3(-2.5f, fy + _clearHeight - 0.03f, 47.2f), _mats.FluorescentGlow, true);
            InteriorLightingHelper.AddCeilingLight(corr.transform,
                new Vector3(3.5f, fy + _clearHeight - 0.03f, 47.2f), _mats.FluorescentGlow, false);

            // Trash bins along right-side gallery wall
            MeshHelper.CreateBox("TrashBin_Yellow", corr.transform,
                new Vector3(BuildingSpec.GroundColonnadeWallX + 0.32f, fy + 0.36f, 26.5f), new Vector3(0.36f, 0.72f, 0.36f), _mats.BolivianYellow);
            MeshHelper.CreateBox("TrashBin_Blue", corr.transform,
                new Vector3(BuildingSpec.GroundColonnadeWallX + 0.32f, fy + 0.36f, 27.0f), new Vector3(0.36f, 0.72f, 0.36f), _mats.RoyalBlue);
        }
    }
}
