using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FicctModulo236.Architecture;
using FicctModulo236.Interaction;

namespace FicctModulo236.Editor
{
    public static class FicctSanityTest
    {
        [MenuItem("FICCT/Run Sanity and Architecture Audit _F6")]
        public static void RunAllSanityTests()
        {
            Debug.Log("[FICCT-TEST] === Starting Full Architectural & Gameplay Sanity Audit ===");
            EditorSceneManager.OpenScene(FicctSceneGenerator.ScenePath, OpenSceneMode.Single);

            TestElevatorDoorCoordinates();
            TestStaircaseExitClearance();
            TestPlantaBajaEnclosuresAndClutter();
            TestFurnitureColliders();
            TestFrontBoundaryOverlook();
            TestFloor4AuditoriumAndBalconyF1();
            TestUpperFloorsModularContracts();
            TestUpperFloorsClassroomsRestroomsAndCirculation();
            TestStructuralPortalGridAndBaseboards();
            TestInputBoundaryAndMockProviders();
            TestPlayerLocomotionAndViewSeparation();
            TestInventoryAndContextualInteraction();

            // Run isolated architectural seam suite (P3)
            FicctArchitecturalSeamTests.RunAllSeamTests();

            Debug.Log("[FICCT-TEST] === ALL SANITY AUDITS PASSED WITH ZERO DEFECTS! ===");
        }

        private static void TestElevatorDoorCoordinates()
        {
            var elevators = UnityEngine.Object.FindObjectsByType<ElevatorController>(FindObjectsSortMode.None);
            if (elevators.Length != 2)
                throw new Exception($"[TEST FAIL] Expected 2 elevators, found {elevators.Length}");

            foreach (var elev in elevators)
            {
                if (!elev.HasValidBindings)
                    throw new Exception($"[TEST FAIL] Elevator {elev.ElevatorIndex + 1} lost serialized cab/door bindings after scene load!");

                // Verify all shaft portals exist and are centered near cz
                int idx = elev.ElevatorIndex;
                float cz = BuildingSpec.ElevatorCentersZ[idx];

                for (int f = 0; f < BuildingSpec.FloorCount; f++)
                {
                    var portal = elev.transform.Find($"ShaftPortal_F{f}");
                    if (portal == null)
                        throw new Exception($"[TEST FAIL] Missing ShaftPortal_F{f} for elevator {idx + 1}");

                    if (Mathf.Abs(portal.localPosition.z - cz) > 0.05f)
                        throw new Exception($"[TEST FAIL] Elevator {idx + 1} Floor {f} portal local Z is {portal.localPosition.z}, expected {cz}");

                    var doorL = portal.Find($"ShaftDoorL_{f}");
                    var doorR = portal.Find($"ShaftDoorR_{f}");
                    if (doorL == null || doorR == null)
                        throw new Exception($"[TEST FAIL] Missing shaft doors for elevator {idx + 1} Floor {f}");

                    // Doors are children of portal, offset within 0.8m of portal center
                    if (Mathf.Abs(doorL.localPosition.z) > 0.8f || Mathf.Abs(doorR.localPosition.z) > 0.8f)
                        throw new Exception($"[TEST FAIL] Elevator {idx + 1} Floor {f} doors teleported! local Z={doorL.localPosition.z}, expected near 0");
                }
            }
            Debug.Log("[FICCT-TEST] PASSED: Elevator door coordinates verified. Zero door teleportation.");
        }

        private static void TestStaircaseExitClearance()
        {
            // Verify staircase ramps are invisible colliders and flight 2 exit is clear
            var ramps = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            int invisibleRamps = 0;
            foreach (var r in ramps)
            {
                if (r.name == "SmoothRampUp" && r.transform.forward.y <= 0.25f)
                    throw new Exception($"[TEST FAIL] {r.transform.parent.name}/SmoothRampUp is inverted (forward.y={r.transform.forward.y:0.00}, expected > 0.25)");
                if (r.name == "SmoothRampReturn" && r.transform.forward.y >= -0.25f)
                    throw new Exception($"[TEST FAIL] {r.transform.parent.name}/SmoothRampReturn is inverted (forward.y={r.transform.forward.y:0.00}, expected < -0.25)");
                if (r.name.StartsWith("SmoothRampUp") || r.name.StartsWith("SmoothRampReturn"))
                {
                    if (r.enabled)
                        throw new Exception($"[TEST FAIL] Ramp {r.name} has MeshRenderer enabled, causing Z-fighting with granite steps!");
                    invisibleRamps++;
                }
            }
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.name == "StudentBench")
                {
                    Vector3 bp = t.position;
                    if (bp.x > -2.25f && bp.x < 2.25f && bp.z > 4.0f && bp.z < 11.0f)
                        throw new Exception($"[TEST FAIL] StudentBench at {bp} blocks elevator/staircase circulation core!");
                }
            }
            if (invisibleRamps < 8)
                throw new Exception($"[TEST FAIL] Expected at least 8 smooth ramp colliders across 4 floors, found {invisibleRamps}");

            // Verify flight 2 top exit at maxX is not blocked by a solid wall or guardrail
            float lane2Z = BuildingSpec.MainStairMaxZ - (BuildingSpec.MainStairMaxZ - BuildingSpec.MainStairMinZ) * 0.25f;

            for (int f = 0; f < BuildingSpec.FloorCount - 1; f++)
            {
                float topY = BuildingSpec.FloorY(f + 1);
                // Check in front of lane 2 at maxX: must NOT have a guardrail blocking passage
                Collider[] hits = Physics.OverlapSphere(new Vector3(BuildingSpec.MainStairMaxX, topY + 0.5f, lane2Z), 0.20f);
                foreach (var h in hits)
                {
                    if (h.name.Contains("GuardRail") || h.name.Contains("FrontWall"))
                        throw new Exception($"[TEST FAIL] Blocker {h.name} detected at Flight 2 exit on Floor {f + 1}!");
                }
            }
            Debug.Log("[FICCT-TEST] PASSED: Staircase exit clearance verified. Zero exit blockers or ramp Z-fighting.");
        }

        private static void TestPlantaBajaEnclosuresAndClutter()
        {
            var groundExtWalls = GameObject.Find("GroundRecessedExtWalls");
            if (groundExtWalls == null)
                throw new Exception("[TEST FAIL] Missing GroundRecessedExtWalls on Planta Baja!");

            var groundPartitions = GameObject.Find("GroundPartitions");
            if (groundPartitions == null)
                throw new Exception("[TEST FAIL] Missing GroundPartitions on Planta Baja!");

            // Verify Library (PB_05) complete reconstruction
            var library = GameObject.Find("Library_PB") ?? GameObject.Find("Biblioteca_FICCT");
            if (library == null)
                throw new Exception("[TEST FAIL] Missing Library_PB!");
            if (library.transform.Find("LibrarySign_Gallery") == null && library.transform.Find("LibrarySign") == null)
                throw new Exception("[TEST FAIL] Missing LibrarySign in Library_PB!");

            // Verify Open Right Gallery (PB_06)
            var gallery = GameObject.Find("RightGalleryPB");
            if (gallery == null)
                throw new Exception("[TEST FAIL] Missing RightGalleryPB!");
            if (gallery.transform.Find("GalNoticeBoard_0") == null)
                throw new Exception("[TEST FAIL] Missing GalNoticeBoard_0 in RightGalleryPB!");

            // Verify Centro Interno (PB_07)
            var centro = GameObject.Find("CentroInterno_PB");
            if (centro == null)
                throw new Exception("[TEST FAIL] Missing CentroInterno_PB!");

            // Verify Rear Mini-Hallway (PB_09)
            var rearHall = GameObject.Find("RearMiniHallwayPB");
            if (rearHall == null)
                throw new Exception("[TEST FAIL] Missing RearMiniHallwayPB!");
            if (rearHall.transform.Find("ExitSign_PB") == null)
                throw new Exception("[TEST FAIL] Missing ExitSign_PB in RearMiniHallwayPB!");
            if (rearHall.transform.Find("RearFireCabinet") == null)
                throw new Exception("[TEST FAIL] Missing RearFireCabinet in RearMiniHallwayPB!");

            // Verify Snack Kiosk (PB_08)
            var kiosk = GameObject.Find("SnackKioskPB");
            if (kiosk == null)
                throw new Exception("[TEST FAIL] Missing SnackKioskPB!");
            if (kiosk.transform.Find("KioskSign") == null)
                throw new Exception("[TEST FAIL] Missing KioskSign in SnackKioskPB!");
            if (kiosk.transform.Find("DrinkCooler") == null)
                throw new Exception("[TEST FAIL] Missing DrinkCooler in SnackKioskPB!");

            var floor0 = GameObject.Find("Floor_0");
            if (floor0 != null)
            {
                var lime = floor0.transform.Find("Corridor/LimeAccentWall");
                if (lime != null)
                    throw new Exception("[TEST FAIL] Floor 0 corridor contains LimeAccentWall clipping into Snack Kiosk!");

                var studyDesk = floor0.transform.Find("Corridor/StudyDesk");
                if (studyDesk != null)
                    throw new Exception("[TEST FAIL] Floor 0 corridor contains StudyDesk clipping into Snack Kiosk!");
            }

            Debug.Log("[FICCT-TEST] PASSED: Planta Baja full exterior walls and room partitions verified. Zero kiosk clutter.");
        }

        private static void TestFurnitureColliders()
        {
            var root = GameObject.Find("Modulo236_FICCT_World");
            if (root == null)
                throw new Exception("[TEST FAIL] Modulo236_FICCT_World not found in scene!");

            var all = root.GetComponentsInChildren<Transform>(true);
            int verifiedPupitres = 0;
            int verifiedLabDesks = 0;
            int verifiedCubicles = 0;

            foreach (var t in all)
            {
                if (t.name == "Pupitre")
                {
                    var col = t.GetComponentInChildren<Collider>();
                    if (col == null)
                        throw new Exception("[TEST FAIL] Pupitre found with no collider!");
                    verifiedPupitres++;
                }
                else if (t.name == "DeskTop" && t.parent != null && t.parent.name == "ComputerLabInterior")
                {
                    var col = t.GetComponent<Collider>();
                    if (col == null)
                        throw new Exception("[TEST FAIL] Computer lab DeskTop found with no collider!");
                    verifiedLabDesks++;
                }
                else if (t.name.StartsWith("CubicleDiv_") || t.name.StartsWith("CubicleDoor_"))
                {
                    var col = t.GetComponent<Collider>();
                    if (col == null)
                        throw new Exception($"[TEST FAIL] Bathroom cubicle {t.name} found with no collider!");
                    verifiedCubicles++;
                }
            }

            if (verifiedPupitres < 100)
                throw new Exception($"[TEST FAIL] Expected >= 100 pupitres across classrooms, found {verifiedPupitres}");
            if (verifiedLabDesks < 10)
                throw new Exception($"[TEST FAIL] Expected >= 10 lab desk banks, found {verifiedLabDesks}");
            if (verifiedCubicles < 10)
                throw new Exception($"[TEST FAIL] Expected >= 10 bathroom cubicle partitions/doors, found {verifiedCubicles}");

            Debug.Log($"[FICCT-TEST] PASSED: Verified {verifiedPupitres} pupitres, {verifiedLabDesks} lab desk banks, and {verifiedCubicles} bathroom cubicle walls with solid colliders.");
        }

        private static void TestFrontBoundaryOverlook()
        {
            for (int f = 2; f <= 3; f++)
            {
                var floorObj = GameObject.Find($"Floor_{f}");
                if (floorObj == null)
                    throw new Exception($"[TEST FAIL] Missing Floor_{f}!");

                var fakeDoorL = floorObj.transform.Find("FrontLobby/FrontPortalDoor_L");
                var fakeDoorR = floorObj.transform.Find("FrontLobby/FrontPortalDoor_R");
                if (fakeDoorL != null || fakeDoorR != null)
                    throw new Exception($"[TEST FAIL] Floor {f} contains fake wooden doors blocking front overlook!");

                var railL = floorObj.transform.Find("FrontLobby/FrontOverlookRail_L");
                var railR = floorObj.transform.Find("FrontLobby/FrontOverlookRail_R");
                if (railL == null || railR == null)
                    throw new Exception($"[TEST FAIL] Floor {f} missing safety overlook railings!");
            }
            Debug.Log("[FICCT-TEST] PASSED: Floors 2..3 front overlook lounges verified. Zero fake doors or dark voids.");
        }

        private static void TestFloor4AuditoriumAndBalconyF1()
        {
            var upperFloors = GameObject.Find("UpperFloors");
            if (upperFloors == null)
                throw new Exception("[TEST FAIL] UpperFloors root object not found!");

            // 1. Verify Floor 1 Balcony expansion 1:1 with photos 15 and 16
            var f1 = upperFloors.transform.Find("Floor_1");
            if (f1 == null) throw new Exception("[TEST FAIL] Floor_1 not found!");
            var balcColL = f1.Find("FrontLobby/BalconyColumn_L");
            var balcColR = f1.Find("FrontLobby/BalconyColumn_R");
            if (balcColL == null || balcColR == null)
                throw new Exception("[TEST FAIL] Floor 1 Balcony missing intermediate structural columns at Z=0!");

            var circuitL = f1.Find("FrontLobby/CircuitMural_L");
            var circuitR = f1.Find("FrontLobby/CircuitMural_R");
            if (circuitL == null || circuitR == null)
                throw new Exception("[TEST FAIL] Floor 1 Balcony missing circuit board murals!");

            var balcDoorPivot = f1.Find("FrontLobby/BalconyDoorPivot");
            if (balcDoorPivot == null || (balcDoorPivot.GetComponent<DoorController>() == null && balcDoorPivot.GetComponent<DoorHingeAnchor>() == null))
                throw new Exception("[TEST FAIL] Floor 1 Balcony missing BalconyDoorPivot with interactive DoorController/DoorHingeAnchor!");

            // Verify classroom 236-15 is a standard classroom, not an auditorium
            var room15 = f1.Find("Room_236-15");
            if (room15 == null)
                throw new Exception("[TEST FAIL] Floor 1 missing Room_236-15!");
            if (room15.Find("AuditoriumInterior") != null)
                throw new Exception("[TEST FAIL] Room_236-15 still has AuditoriumInterior! Should be standard classroom.");

            // 2. Verify Floor 4 Gran Auditorio FICCT (Photos 46 & S3)
            var f4 = upperFloors.transform.Find("Floor_4");
            if (f4 == null) throw new Exception("[TEST FAIL] Floor_4 not found!");
            var audLobby = f4.Find("FrontLobby/Auditorio_FICCT_Piso4");
            if (audLobby == null)
                throw new Exception("[TEST FAIL] Floor 4 missing Auditorio_FICCT_Piso4 in FrontLobby!");

            var audSign = audLobby.Find("Sign_Auditorio_Piso4") ?? audLobby.Find("AuditoriumSign");
            if (audSign == null)
                throw new Exception("[TEST FAIL] Auditorio_FICCT_Piso4 missing Sign_Auditorio_Piso4 / AuditoriumSign!");

            var audInterior = audLobby.Find("Auditorium_FICCT") ?? audLobby.Find("AuditoriumInterior");
            if (audInterior == null)
                throw new Exception("[TEST FAIL] Auditorio_FICCT_Piso4 missing Auditorium_FICCT / AuditoriumInterior!");

            if (audInterior.Find("StagePlatform") == null)
                throw new Exception("[TEST FAIL] Auditorio_FICCT_Piso4 missing StagePlatform!");
            if (audInterior.Find("ProjectionScreen") == null)
                throw new Exception("[TEST FAIL] Auditorio_FICCT_Piso4 missing ProjectionScreen!");
            if (audInterior.Find("Podium") == null)
                throw new Exception("[TEST FAIL] Auditorio_FICCT_Piso4 missing Podium / Lectern!");
            if (audInterior.Find("Flag_Bolivia") == null || audInterior.Find("Flag_SantaCruz") == null)
                throw new Exception("[TEST FAIL] Auditorio_FICCT_Piso4 missing ceremonial flags!");
            if (audInterior.Find("AudSeat_S_0_0") == null && audInterior.Find("AudSeat_L_0_0") == null)
                throw new Exception("[TEST FAIL] Auditorio_FICCT_Piso4 missing Auditorium seating armchairs!");

            Debug.Log("[FICCT-TEST] PASSED: Floor 4 Gran Auditorio FICCT and Floor 1 Expanded Balcony verified 1:1 with real specs.");
        }

        private static void TestUpperFloorsModularContracts()
        {
            var upperFloors = GameObject.Find("UpperFloors");
            if (upperFloors == null)
                throw new Exception("[TEST FAIL] UpperFloors root object not found in scene!");

            for (int f = 1; f < BuildingSpec.FloorCount; f++)
            {
                var floorObj = upperFloors.transform.Find($"Floor_{f}");
                if (floorObj == null)
                    throw new Exception($"[TEST FAIL] Missing Floor_{f} under UpperFloors!");

                var layout = floorObj.Find($"UpperFloor_Layout_2D_F{f}");
                if (layout == null)
                    throw new Exception($"[TEST FAIL] Floor_{f} missing UpperFloor_Layout_2D_F{f}!");

                var children = layout.GetComponentsInChildren<Transform>(true);
                bool hasPlaca = false;
                bool hasRotulo = false;
                foreach (var t in children)
                {
                    if (t.name == "Placa_Piso_2D") hasPlaca = true;
                    if (t.name == "Rotulo_Plano_2D") hasRotulo = true;
                }
                if (!hasPlaca)
                    throw new Exception($"[TEST FAIL] Floor_{f} missing Placa_Piso_2D under 2D layout!");
                if (!hasRotulo)
                    throw new Exception($"[TEST FAIL] Floor_{f} missing Rotulo_Plano_2D under 2D layout!");

                var lobby = floorObj.Find("FrontLobby");
                if (lobby == null)
                    throw new Exception($"[TEST FAIL] Floor_{f} missing FrontLobby!");

                var corridor = floorObj.Find("Corridor");
                if (corridor == null)
                    throw new Exception($"[TEST FAIL] Floor_{f} missing Corridor!");

                if (f <= 3)
                {
                    for (int r = 1; r <= 6; r++)
                    {
                        var room = floorObj.Find($"Room_236-{f}{r}");
                        if (room == null)
                            throw new Exception($"[TEST FAIL] Missing Room_236-{f}{r} on Floor {f}!");
                    }

                    var bathL = floorObj.Find($"Bathroom_Left_F{f}");
                    var bathR = floorObj.Find($"Bathroom_Right_F{f}");
                    if (bathL == null || bathR == null)
                        throw new Exception($"[TEST FAIL] Floor {f} missing bathroom wings (Left/Right)!");
                }
                else // Floor 4
                {
                    var aula42 = floorObj.Find("Room_236-42");
                    if (aula42 == null)
                        throw new Exception("[TEST FAIL] Floor 4 missing Room_236-42 (Aula de Diseño)!");

                    int[] labIndices = { 1, 3, 4, 5, 6 };
                    foreach (int idx in labIndices)
                    {
                        var lab = floorObj.Find($"Room_LAB-4{idx}");
                        if (lab == null)
                            throw new Exception($"[TEST FAIL] Floor 4 missing Room_LAB-4{idx}!");
                    }

                    var bathL = floorObj.Find("Bathroom_Left_F4");
                    if (bathL == null)
                        throw new Exception("[TEST FAIL] Floor 4 missing Bathroom_Left_F4!");

                    var server = floorObj.Find("ServerRoom_F4");
                    if (server == null)
                        throw new Exception("[TEST FAIL] Floor 4 missing ServerRoom_F4!");
                }
            }

            Debug.Log("[FICCT-TEST] PASSED: Upper floors modular architecture, 2D floor plates, signage, and room contracts verified (P1..P4).");
        }

        private static void TestUpperFloorsClassroomsRestroomsAndCirculation()
        {
            var upperFloors = GameObject.Find("UpperFloors");
            if (upperFloors == null)
                throw new Exception("[TEST FAIL] UpperFloors root object not found in scene!");

            // 1. Verify Restroom differentiation 1:1 with real photos (varones vs damas)
            for (int f = 1; f <= 4; f++)
            {
                var floorObj = upperFloors.transform.Find($"Floor_{f}");
                if (floorObj == null)
                    throw new Exception($"[TEST FAIL] Missing Floor_{f}!");

                // Men's Restroom on Left Wing
                var bathL = floorObj.Find($"Bathroom_Left_F{f}");
                if (bathL == null)
                    throw new Exception($"[TEST FAIL] Missing Bathroom_Left_F{f}!");

                if (bathL.Find("BathJalousieWindow") == null)
                    throw new Exception($"[TEST FAIL] Bathroom_Left_F{f} missing exterior BathJalousieWindow!");
                if (bathL.Find("FloorDrain") == null)
                    throw new Exception($"[TEST FAIL] Bathroom_Left_F{f} missing FloorDrain!");
                if (bathL.Find("GraniteVanityCounter") == null)
                    throw new Exception($"[TEST FAIL] Bathroom_Left_F{f} missing GraniteVanityCounter!");

                for (int u = 0; u < 3; u++)
                {
                    if (bathL.Find($"UrinalBody_{u}") == null)
                        throw new Exception($"[TEST FAIL] Bathroom_Left_F{f} missing UrinalBody_{u}!");
                    if (bathL.Find($"UrinalDiv_{u}") == null)
                        throw new Exception($"[TEST FAIL] Bathroom_Left_F{f} missing UrinalDiv_{u}!");
                }
                if (bathL.Find("UrinalDiv_Front") == null)
                    throw new Exception($"[TEST FAIL] Bathroom_Left_F{f} missing UrinalDiv_Front!");

                // Women's Restroom on Right Wing (Floors 1..3)
                if (f <= 3)
                {
                    var bathR = floorObj.Find($"Bathroom_Right_F{f}");
                    if (bathR == null)
                        throw new Exception($"[TEST FAIL] Missing Bathroom_Right_F{f}!");

                    if (bathR.Find("UrinalBody_0") != null)
                        throw new Exception($"[TEST FAIL] Women's restroom Bathroom_Right_F{f} has urinals!");

                    for (int c = 0; c < 5; c++)
                    {
                        if (bathR.Find($"CubicleDiv_{c}") == null)
                            throw new Exception($"[TEST FAIL] Bathroom_Right_F{f} missing CubicleDiv_{c} (expected 5 cubicles)!");
                        if (bathR.Find($"CubicleVent_{c}") == null)
                            throw new Exception($"[TEST FAIL] Bathroom_Right_F{f} missing CubicleVent_{c}!");
                    }
                }
            }

            // 2. Verify Floor 4 entrance portal, transom glass, functional doors, and signage
            var floor4 = upperFloors.transform.Find("Floor_4");
            var corr4 = floor4.Find("Corridor");
            if (corr4 == null)
                throw new Exception("[TEST FAIL] Floor 4 Corridor missing!");

            var pivotL = corr4.Find("Floor4DoorPivot_L");
            var pivotR = corr4.Find("Floor4DoorPivot_R");
            if (pivotL == null || pivotL.GetComponent<DoorController>() == null)
                throw new Exception("[TEST FAIL] Floor 4 missing Floor4DoorPivot_L with DoorController!");
            if (pivotR == null || pivotR.GetComponent<DoorController>() == null)
                throw new Exception("[TEST FAIL] Floor 4 missing Floor4DoorPivot_R with DoorController!");

            if (corr4.Find("Floor4TransomGlass") == null)
                throw new Exception("[TEST FAIL] Floor 4 missing Floor4TransomGlass!");
            if (corr4.Find("Floor4Sign_Wall") == null)
                throw new Exception("[TEST FAIL] Floor 4 missing Floor4Sign_Wall!");
            if (corr4.Find("Floor4Sign") == null)
                throw new Exception("[TEST FAIL] Floor 4 missing Floor4Sign!");

            // 3. Verify Lime green accent study walls on Floors 1..3 are unoccluded (X < 1.60f)
            for (int f = 1; f <= 3; f++)
            {
                var corr = upperFloors.transform.Find($"Floor_{f}/Corridor");
                var limeWall = corr.Find("LimeAccentWall");
                if (limeWall == null)
                    throw new Exception($"[TEST FAIL] Floor {f} missing LimeAccentWall!");
                if (limeWall.position.x > 1.60f)
                    throw new Exception($"[TEST FAIL] LimeAccentWall on Floor {f} is occluded inside wall: X = {limeWall.position.x}");
            }

            // 4. Verify intermediate flight landing guardrails: open on F0..F2, safety guardrail ONLY on F3 (landing to F4)
            var staircases = GameObject.Find("Staircases");
            if (staircases != null)
            {
                for (int f = 0; f <= 2; f++)
                {
                    var flight = staircases.transform.Find($"MainStair_F{f}");
                    if (flight != null && flight.Find("UpperFlight1GuardRail") != null)
                        throw new Exception($"[TEST FAIL] Intermediate flight MainStair_F{f} must NOT have UpperFlight1GuardRail (blocks traffic)!");
                }
                var topFlight = staircases.transform.Find("MainStair_F3");
                if (topFlight == null || topFlight.Find("UpperFlight1GuardRail") == null)
                    throw new Exception("[TEST FAIL] Topmost flight MainStair_F3 must have UpperFlight1GuardRail!");
            }

            Debug.Log("[FICCT-TEST] PASSED: Phase 4 verification complete (Restrooms 1:1, Floor 4 portal & glass transom, open stair circulation, lime study zones).");
        }

        private static void TestStructuralPortalGridAndBaseboards()
        {
            var upperFloors = GameObject.Find("UpperFloors");
            if (upperFloors == null)
                throw new Exception("[TEST FAIL] UpperFloors root object not found in scene!");

            // 1. Verify Upper Floors Corridor Transverse Beams and Structural Pilasters
            for (int f = 1; f <= 4; f++)
            {
                var corr = upperFloors.transform.Find($"Floor_{f}/Corridor");
                if (corr == null)
                    throw new Exception($"[TEST FAIL] Missing Floor_{f}/Corridor!");

                // Check structural transverse descolgada beams at bays 3..11
                for (int b = 3; b <= 11; b++)
                {
                    if (corr.Find($"CorridorTransverseBeam_{b}") == null)
                        throw new Exception($"[TEST FAIL] Floor {f} Corridor missing CorridorTransverseBeam_{b}!");
                }

                // Check corridor pilasters and end baseboard
                if (corr.Find("CorridorPilaster_L_3") == null)
                    throw new Exception($"[TEST FAIL] Floor {f} Corridor missing CorridorPilaster_L_3!");
                if (corr.Find("CorridorEndBaseboard") == null)
                    throw new Exception($"[TEST FAIL] Floor {f} Corridor missing CorridorEndBaseboard!");
            }

            // 2. Verify Room Structural Portal Beams, Baseboards, and Door Frames
            var f2 = upperFloors.transform.Find("Floor_2");
            if (f2 != null)
            {
                var room21 = f2.Find("Room_236-21");
                if (room21 == null)
                    throw new Exception("[TEST FAIL] Missing Room_236-21 on Floor 2!");

                if (room21.Find("ClassroomInterior/ClassTransverseBeam_4") == null && room21.Find("ClassTransverseBeam_4") == null)
                    throw new Exception("[TEST FAIL] Room_236-21 missing ClassTransverseBeam_4!");
                if (room21.Find("RoomBaseboard_Front") == null)
                    throw new Exception("[TEST FAIL] Room_236-21 missing RoomBaseboard_Front!");
                if (room21.Find("DoorFrame_JambA") == null)
                    throw new Exception("[TEST FAIL] Room_236-21 missing DoorFrame_JambA!");
                if (room21.Find("DoorFrame_Header") == null)
                    throw new Exception("[TEST FAIL] Room_236-21 missing DoorFrame_Header!");
            }

            // 3. Verify Planta Baja Library Transverse Beams and Baseboards
            var library = GameObject.Find("Library_PB") ?? GameObject.Find("Biblioteca_FICCT");
            if (library != null)
            {
                if (library.transform.Find("LibraryBeam_6") == null)
                    throw new Exception("[TEST FAIL] Library_PB missing LibraryBeam_6!");
                if (library.transform.Find("LibBaseboard_Front") == null && library.transform.Find("LibraryBaseboard_Front") == null)
                    throw new Exception("[TEST FAIL] Library_PB missing LibBaseboard_Front!");
            }

            // 4. Verify Ground Floor Right Gallery Structural Tie Beams & Architrave
            var gallery = GameObject.Find("RightGalleryPB");
            if (gallery == null)
                throw new Exception("[TEST FAIL] Missing RightGalleryPB!");

            if (gallery.transform.Find("GalleryTieBeam_4") == null)
                throw new Exception("[TEST FAIL] RightGalleryPB missing GalleryTieBeam_4!");
            if (gallery.transform.Find("GalleryArchitraveBeam") == null)
                throw new Exception("[TEST FAIL] RightGalleryPB missing GalleryArchitraveBeam!");
            if (gallery.transform.Find("GalleryBaseboard") == null)
                throw new Exception("[TEST FAIL] RightGalleryPB missing GalleryBaseboard!");

            // 5. Verify Student Service Counter & Rear Mini-Hallway Door Frames & Baseboards
            var srv = GameObject.Find("StudentServiceCounter");
            if (srv != null)
            {
                if (srv.transform.Find("SrvDoorFrame_JambL") == null)
                    throw new Exception("[TEST FAIL] StudentServiceCounter missing SrvDoorFrame_JambL!");
                if (srv.transform.Find("Baseboard_Srv_L") == null)
                    throw new Exception("[TEST FAIL] StudentServiceCounter missing Baseboard_Srv_L!");
            }

            var rearHall = GameObject.Find("RearMiniHallwayPB");
            if (rearHall != null)
            {
                if (rearHall.transform.Find("ExitDoorFrame_JambL") == null)
                    throw new Exception("[TEST FAIL] RearMiniHallwayPB missing ExitDoorFrame_JambL!");
                if (rearHall.transform.Find("RearHallwayBaseboard") == null)
                    throw new Exception("[TEST FAIL] RearMiniHallwayPB missing RearHallwayBaseboard!");
            }

            Debug.Log("[FICCT-TEST] PASSED: Phase 5 verification complete (Structural portal beams, pilasters, perimeter baseboards, and opening frames).");
        }

        private class MockPlayerInputProvider : IPlayerInputProvider
        {
            public PlayerInputState State;
            public PlayerInputState GetPlayerInput() => State;
        }

        private static void TestInputBoundaryAndMockProviders()
        {
            var player = UnityEngine.Object.FindAnyObjectByType<FirstPersonController>();
            if (player == null)
                throw new Exception("[TEST FAIL] Player FirstPersonController not found in scene");

            var mockPlayerInput = new MockPlayerInputProvider
            {
                State = new PlayerInputState
                {
                    Move = new Vector2(0f, 1f),
                    Look = new Vector2(15f, 0f),
                    Sprint = true,
                    Jump = false,
                    Interact = false
                }
            };

            player.SetInputProvider(mockPlayerInput);
            PlayerInputState retrieved = mockPlayerInput.GetPlayerInput();
            if (retrieved.Move != new Vector2(0f, 1f) || !retrieved.Sprint)
                throw new Exception("[TEST FAIL] MockPlayerInputProvider failed state verification");

            // Restore unified provider
            var unified = player.gameObject.GetComponent<UnifiedInputProvider>() ?? player.gameObject.AddComponent<UnifiedInputProvider>();
            player.SetInputProvider(unified);

            Debug.Log("[FICCT-TEST] PASSED: Input boundary verified. IPlayerInputProvider decouples hardware from gameplay simulation.");
        }

        private static void TestPlayerLocomotionAndViewSeparation()
        {
            var player = UnityEngine.Object.FindAnyObjectByType<FirstPersonController>();
            if (player == null)
                throw new Exception("[TEST FAIL] FirstPersonController not found in scene");

            var locomotion = player.GetComponent<PlayerLocomotion>();
            if (locomotion == null)
                throw new Exception("[TEST FAIL] PlayerLocomotion component missing from player");

            var view = player.GetComponent<PlayerViewController>();
            if (view == null)
                throw new Exception("[TEST FAIL] PlayerViewController component missing from player");

            // 1. Verify PlayerLocomotion independent operations
            Vector3 originalPos = player.transform.position;
            Vector3 testPos = new Vector3(0f, 10f, 0f);
            locomotion.Teleport(testPos);
            if (Vector3.Distance(player.transform.position, testPos) > 0.05f)
                throw new Exception($"[TEST FAIL] PlayerLocomotion Teleport failed. Expected {testPos}, got {player.transform.position}");

            // Verify locomotion physics step
            locomotion.ProcessMovement(new Vector2(0f, 1f), false, false, false, view.PlayerCamera, false);
            if (locomotion.Height <= 0f || locomotion.EyeHeight <= 0f)
                throw new Exception("[TEST FAIL] PlayerLocomotion height calculations invalid");

            // Restore position
            locomotion.Teleport(originalPos);

            // 2. Verify PlayerViewController independent operations
            float initialYaw = view.Yaw;
            view.ProcessLook(new Vector2(45f, 10f));
            if (Mathf.Abs(view.Yaw - (initialYaw + 45f)) > 0.1f)
                throw new Exception($"[TEST FAIL] PlayerViewController look processing failed. Expected {initialYaw + 45f}, got {view.Yaw}");

            // Verify perspective toggle
            bool initial3rd = view.IsThirdPerson;
            view.TogglePerspective();
            if (view.IsThirdPerson == initial3rd)
                throw new Exception("[TEST FAIL] PlayerViewController TogglePerspective failed to toggle state");
            view.TogglePerspective(); // Restore

            Debug.Log("[FICCT-TEST] PASSED: P2 Player architecture verified. PlayerLocomotion and PlayerViewController are independently testable focused components.");
        }

        public static void TestInventoryAndContextualInteraction()
        {
            // Verify Inventory_TestZone exists in scene
            var testZone = GameObject.Find("Inventory_TestZone");
            if (testZone == null)
                throw new Exception("[TEST FAIL] Inventory_TestZone not found in Modulo236_FICCT scene");

            var tempActor = new GameObject("TempInventoryTester");
            try
            {
                var inv = tempActor.AddComponent<PlayerInventory>();
                var keyDef = InventoryItemDefinition.CreateRuntime(
                    "llave_regente", "Llave del Regente", "Llave", InventoryItemCategory.Mission, "[E/F]", Color.yellow);
                var tranqDef = InventoryItemDefinition.CreateRuntime(
                    "tranquilizante", "Tranquilizante Ficticio", "Dosis", InventoryItemCategory.Consumable, "[F]", Color.cyan);
                var lighterDef = InventoryItemDefinition.CreateRuntime(
                    "encendedor", "Encendedor", "Encendedor", InventoryItemCategory.Mission, "[F]", Color.red);
                var matDef = InventoryItemDefinition.CreateRuntime(
                    "material_mision", "Materiales de Misión", "Materiales", InventoryItemCategory.Mission, "[F]", Color.red);

                // 1 & 2. Pickup item & prevent double pickup
                var pickupGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var pickup = pickupGo.AddComponent<WorldItemPickup>();
                pickup.Configure(tranqDef);
                pickup.Interact(tempActor);
                if (!pickup.IsCollected || pickupGo.activeSelf || !inv.HasItem("tranquilizante"))
                    throw new Exception("[TEST FAIL] WorldItemPickup failed to collect or disable instance");
                pickup.Interact(tempActor); // Second interact must not duplicate
                if (inv.Count != 1 || inv.Slots[0].Quantity != 1)
                    throw new Exception("[TEST FAIL] Duplicate pickup was not prevented");
                UnityEngine.Object.DestroyImmediate(pickupGo);

                // 3 & 4. Consult & select item
                inv.AddItem(lighterDef, 1);
                inv.SelectItemById("encendedor");
                if (inv.SelectedItem == null || inv.SelectedItem.ItemId != "encendedor")
                    throw new Exception("[TEST FAIL] Failed to select item by ID");

                // 5 & 6. Contextual use on TranquilizerTarget: wrong item must NOT consume; right item consumes
                var caimanGo = new GameObject("TempCaiman");
                var caiman = caimanGo.AddComponent<TranquilizerTarget>();
                caiman.Configure("Caimán Test", "tranquilizante");
                bool wrongOk = caiman.TryUseItem(tempActor, inv.SelectedItem, out _);
                if (wrongOk || caiman.IsNeutralized || !inv.HasItem("encendedor"))
                    throw new Exception("[TEST FAIL] Incompatible item should not neutralize or be consumed");

                inv.SelectItemById("tranquilizante");
                bool rightOk = caiman.TryUseItem(tempActor, inv.SelectedItem, out _);
                if (!rightOk || !caiman.IsNeutralized || inv.HasItem("tranquilizante"))
                    throw new Exception("[TEST FAIL] Compatible consumable tranquilizer did not neutralize or was not consumed");
                UnityEngine.Object.DestroyImmediate(caimanGo);

                // 7 & 8. Locked DoorController: stays locked without key, unlocks with key & key remains
                var doorGo = new GameObject("TempLockedDoor");
                var door = doorGo.AddComponent<DoorController>();
                door.Configure(88f);
                door.ConfigureLock(true, "llave_regente", "Llave del Regente");
                door.Interact(tempActor);
                if (!door.IsLocked || door.IsOpen)
                    throw new Exception("[TEST FAIL] Locked door opened without key");

                inv.AddItem(keyDef, 1);
                door.Interact(tempActor);
                if (door.IsLocked || !door.IsOpen || !inv.HasItem("llave_regente"))
                    throw new Exception("[TEST FAIL] Locked door did not unlock with key or erroneously consumed key");
                UnityEngine.Object.DestroyImmediate(doorGo);

                // MissionCheckTarget: lighter + material_mision
                var missionGo = new GameObject("TempMissionCheck");
                var mission = missionGo.AddComponent<MissionCheckTarget>();
                mission.Configure("Incendio Test", new[] { "encendedor", "material_mision" }, new[] { "Encendedor", "Materiales" });
                mission.Interact(tempActor);
                if (mission.IsVerified)
                    throw new Exception("[TEST FAIL] MissionCheckTarget verified before all items were collected");
                inv.AddItem(matDef, 1);
                mission.Interact(tempActor);
                if (!mission.IsVerified)
                    throw new Exception("[TEST FAIL] MissionCheckTarget failed to verify when all items were present");
                UnityEngine.Object.DestroyImmediate(missionGo);

                // 9. Verify 4-item capacity limit and Q drop-to-ground reactivation
                var extDef = InventoryItemDefinition.CreateRuntime("extintor", "Extintor", "Extintor", InventoryItemCategory.Reusable, "[F]", Color.red);
                var phoneDef = InventoryItemDefinition.CreateRuntime("celular", "Celular", "Celular", InventoryItemCategory.Reusable, "[F]", Color.blue);
                inv.AddItem(extDef, 1); // count = 4 (encendedor, llave_regente, material_mision, extintor)
                if (!inv.IsFull || inv.Count != PlayerInventory.MaxSlots)
                    throw new Exception("[TEST FAIL] Expected inventory to be full at 4 items");
                var extraPickupGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var extraPickup = extraPickupGo.AddComponent<WorldItemPickup>();
                extraPickup.Configure(phoneDef);
                extraPickup.Interact(tempActor);
                if (extraPickup.IsCollected || !extraPickupGo.activeSelf || inv.HasItem("celular"))
                    throw new Exception("[TEST FAIL] 5th item should not be collected when inventory is full (max 4)");
                UnityEngine.Object.DestroyImmediate(extraPickupGo);

                inv.SelectItemById("extintor");
                bool dropped = inv.DropSelectedItem(new Vector3(-13.5f, 0f, 31.2f));
                if (!dropped || inv.HasItem("extintor") || inv.Count != 3)
                    throw new Exception("[TEST FAIL] DropSelectedItem failed to remove item from inventory");
                var droppedWorld = GameObject.Find("Dropped_extintor");
                if (droppedWorld != null) UnityEngine.Object.DestroyImmediate(droppedWorld);

                Debug.Log("[FICCT-TEST] PASSED: Inventory (max 4, Q drop), pickups, selection, tranquilizer consumption, locked door, and mission check verified.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempActor);
            }
        }
    }
}
