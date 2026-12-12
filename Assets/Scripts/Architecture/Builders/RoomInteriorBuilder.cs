using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Specialized builder responsible for educational and administrative rooms:
    /// Central Library (Mario Gomber Zeballos Cruz), Standard Classrooms (pupitres, whiteboards, curtains),
    /// Computer Laboratories (workstations, cable trays), Auditorium (stage, podium, flags, projector),
    /// Faculty Offices, and Glass Server Rooms.
    /// </summary>
    public sealed class RoomInteriorBuilder
    {
        private readonly MaterialLibrary _mats;
        private readonly float _clearHeight = BuildingSpec.FloorHeight - BuildingSpec.SlabThickness;

        public RoomInteriorBuilder(MaterialLibrary mats)
        {
            _mats = mats;
        }

        public void BuildLibrary(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            // Zona 05: Gran Biblioteca PB (Z = 19.0 .. 39.0, X = -7.45 .. 7.45).
            // Main entrance from Right Colonnade Gallery at X = 7.45m, Z = 23.5m (photos 56, 57, 60, 61, 62).
            // Structural walls are built by GroundFloorPlanner.
            GameObject lib = MeshHelper.CreateGroup("Library_PB", parent);
            float wallX = maxX; // 7.45m
            float clearH = _clearHeight;
            float doorCenterZ = 23.50f;

            // 1. Institutional 3D Lettering Sign on the exterior gallery wall (photos 56, 61)
            // Rotated (0, -90, 0) so the front face points East (+X) into the gallery
            MeshHelper.CreateTextSign("LibrarySign_Gallery", lib.transform,
                new Vector3(wallX + 0.11f, fy + 2.75f, doorCenterZ + 3.20f), new Vector3(0f, -90f, 0f),
                "BIBLIOTECA FICCT", _mats, Color.white, new Color(0.12f, 0.20f, 0.45f), 3.20f, 0.42f);

            MeshHelper.CreateTextSign("LibrarySign_Subtitle", lib.transform,
                new Vector3(wallX + 0.11f, fy + 2.30f, doorCenterZ + 3.20f), new Vector3(0f, -90f, 0f),
                "Lic. Mario Gunber Zeballos Cruz", _mats, Color.white, new Color(0.25f, 0.25f, 0.30f), 3.00f, 0.28f);

            // Yellow student trash bin next to the entrance wall (photos 56, 61)
            MeshHelper.CreateBox("YellowTrashBin", lib.transform,
                new Vector3(wallX + 0.28f, fy + 0.42f, doorCenterZ + 1.65f),
                new Vector3(0.35f, 0.84f, 0.35f), _mats.GetSignMaterial("BIN_YEL", new Color(0.95f, 0.82f, 0.10f), Color.black), true);
            MeshHelper.CreateBox("YellowTrashLid", lib.transform,
                new Vector3(wallX + 0.28f, fy + 0.86f, doorCenterZ + 1.65f),
                new Vector3(0.37f, 0.04f, 0.37f), _mats.GetSignMaterial("BIN_LID", new Color(0.92f, 0.78f, 0.08f), Color.black), false);

            // Decorative colorful academic career panels along gallery wall (photos 46, 56)
            MeshHelper.CreateTextSign("GalleryPanel_Red", lib.transform,
                new Vector3(wallX + 0.11f, fy + 1.60f, doorCenterZ + 5.80f), new Vector3(0f, -90f, 0f),
                "INGENIERIA EN REDES Y TELECOMUNICACIONES", _mats, new Color(0.85f, 0.18f, 0.18f), Color.white, 2.40f, 1.80f);

            MeshHelper.CreateTextSign("GalleryPanel_Teal", lib.transform,
                new Vector3(wallX + 0.11f, fy + 1.60f, doorCenterZ + 8.80f), new Vector3(0f, -90f, 0f),
                "INGENIERIA EN SISTEMAS", _mats, new Color(0.08f, 0.55f, 0.55f), Color.white, 2.40f, 1.80f);

            // 2. Folding Accordion Steel Security Grille folded on left jamb (photos 56, 62)
            MeshHelper.CreateBox("AccordionGrille", lib.transform,
                new Vector3(wallX + 0.10f, fy + 1.20f, doorCenterZ - 1.25f),
                new Vector3(0.08f, 2.30f, 0.35f), _mats.AccordionGrille, false);

            // Horizontal ventilation louvers / celosías above entrance door
            MeshHelper.CreateBox("DoorLouvers", lib.transform,
                new Vector3(wallX, fy + 2.65f, doorCenterZ),
                new Vector3(0.10f, 0.50f, 2.10f), _mats.AluminumMetal, false);

            // 3. Double Glass Entrance Doors with Aluminum Frame & Frosted Safety Bands (photos 57, 60)
            float leafW = 1.05f;
            float leafH = 2.30f;

            // Leaf 1 (South leaf, pivot at south jamb)
            GameObject pivot1 = MeshHelper.CreateGroup("LibDoorPivot1", lib.transform, new Vector3(wallX, fy, doorCenterZ - leafW));
            pivot1.AddComponent<DoorHingeAnchor>().openAngle = 85f;
            MeshHelper.CreateBox("LibDoorLeaf1", pivot1.transform,
                new Vector3(0f, leafH * 0.5f, leafW * 0.5f), new Vector3(0.06f, leafH, leafW), _mats.ClearGlass);
            MeshHelper.CreateBox("LibDoorFrame1_Top", pivot1.transform,
                new Vector3(0f, leafH - 0.04f, leafW * 0.5f), new Vector3(0.07f, 0.08f, leafW), _mats.AluminumMetal);
            MeshHelper.CreateBox("LibDoorFrame1_Bottom", pivot1.transform,
                new Vector3(0f, 0.08f, leafW * 0.5f), new Vector3(0.07f, 0.16f, leafW), _mats.AluminumMetal);
            MeshHelper.CreateBox("LibDoorFrame1_StileL", pivot1.transform,
                new Vector3(0f, leafH * 0.5f, 0.03f), new Vector3(0.07f, leafH, 0.06f), _mats.AluminumMetal);
            MeshHelper.CreateBox("LibDoorFrame1_StileR", pivot1.transform,
                new Vector3(0f, leafH * 0.5f, leafW - 0.03f), new Vector3(0.07f, leafH, 0.06f), _mats.AluminumMetal);
            MeshHelper.CreateBox("LibFrostedBand1", pivot1.transform,
                new Vector3(0f, 1.15f, leafW * 0.5f), new Vector3(0.065f, 0.15f, leafW - 0.12f), _mats.Whiteboard, false);
            MeshHelper.CreateBox("LibHandle1", pivot1.transform,
                new Vector3(0.05f, 1.10f, leafW - 0.10f), new Vector3(0.04f, 0.35f, 0.04f), _mats.AluminumMetal, false);

            // Leaf 2 (North leaf, pivot at north jamb)
            GameObject pivot2 = MeshHelper.CreateGroup("LibDoorPivot2", lib.transform, new Vector3(wallX, fy, doorCenterZ + leafW));
            pivot2.AddComponent<DoorHingeAnchor>().openAngle = -85f;
            MeshHelper.CreateBox("LibDoorLeaf2", pivot2.transform,
                new Vector3(0f, leafH * 0.5f, -leafW * 0.5f), new Vector3(0.06f, leafH, leafW), _mats.ClearGlass);
            MeshHelper.CreateBox("LibDoorFrame2_Top", pivot2.transform,
                new Vector3(0f, leafH - 0.04f, -leafW * 0.5f), new Vector3(0.07f, 0.08f, leafW), _mats.AluminumMetal);
            MeshHelper.CreateBox("LibDoorFrame2_Bottom", pivot2.transform,
                new Vector3(0f, 0.08f, -leafW * 0.5f), new Vector3(0.07f, 0.16f, leafW), _mats.AluminumMetal);
            MeshHelper.CreateBox("LibDoorFrame2_StileL", pivot2.transform,
                new Vector3(0f, leafH * 0.5f, -0.03f), new Vector3(0.07f, leafH, 0.06f), _mats.AluminumMetal);
            MeshHelper.CreateBox("LibDoorFrame2_StileR", pivot2.transform,
                new Vector3(0f, leafH * 0.5f, -leafW + 0.03f), new Vector3(0.07f, leafH, 0.06f), _mats.AluminumMetal);
            MeshHelper.CreateBox("LibFrostedBand2", pivot2.transform,
                new Vector3(0f, 1.15f, -leafW * 0.5f), new Vector3(0.065f, 0.15f, leafW - 0.12f), _mats.Whiteboard, false);
            MeshHelper.CreateBox("LibHandle2", pivot2.transform,
                new Vector3(0.05f, 1.10f, -leafW + 0.10f), new Vector3(0.04f, 0.35f, 0.04f), _mats.AluminumMetal, false);

            // 4. Electronic Anti-Theft Security Sensor Gates inside entrance (photo 57)
            float gateX = wallX - 0.75f;
            for (int g = -1; g <= 1; g += 2)
            {
                float gz = doorCenterZ + g * 0.65f;
                string gn = g < 0 ? "SecurityGate1" : "SecurityGate2";
                GameObject gateGroup = MeshHelper.CreateGroup(gn, lib.transform, new Vector3(gateX, fy, gz));
                // Beige base controller box
                MeshHelper.CreateBox($"{gn}_Base", gateGroup.transform, new Vector3(0f, 0.20f, 0f), new Vector3(0.12f, 0.40f, 0.38f), _mats.WarmWall, true);
                // Aluminum loop frame
                MeshHelper.CreateBox($"{gn}_Loop", gateGroup.transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.06f, 1.15f, 0.36f), _mats.AluminumMetal, false);
                // Clear acrylic sensor pane
                MeshHelper.CreateBox($"{gn}_Pane", gateGroup.transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.02f, 1.05f, 0.30f), _mats.ClearGlass, false);
            }

            // 5. Librarian Circulation & Book Loan Counter (photo 60)
            MeshHelper.CreateBox("LibrarianCounter", lib.transform,
                new Vector3(wallX - 2.40f, fy + 0.55f, doorCenterZ - 2.50f), new Vector3(2.00f, 1.05f, 0.80f), _mats.WoodBrown, true);
            MeshHelper.CreateBox("LibMonitor", lib.transform,
                new Vector3(wallX - 2.40f, fy + 1.25f, doorCenterZ - 2.50f), new Vector3(0.48f, 0.30f, 0.04f), _mats.MonitorScreen, false);
            MeshHelper.CreateBox("LibChair", lib.transform,
                new Vector3(wallX - 2.40f, fy + 0.45f, doorCenterZ - 3.20f), new Vector3(0.48f, 0.85f, 0.48f), _mats.RoyalBlue, false);

            // 6. Wide Group Study Tables arranged in two columns (photo 60)
            float[] tableCols = { -3.20f, 1.80f };
            for (int col = 0; col < tableCols.Length; col++)
            {
                float tx = tableCols[col];
                for (int t = 0; t < 3; t++)
                {
                    float tz = zStart + 7.0f + t * 4.20f;
                    MeshHelper.CreateBox($"StudyTable_{col}_{t}", lib.transform,
                        new Vector3(tx, fy + 0.38f, tz), new Vector3(2.40f, 0.75f, 1.20f), _mats.DeskWhite, true);

                    MeshHelper.CreateBox($"Chair_1_{col}_{t}", lib.transform, new Vector3(tx - 0.75f, fy + 0.23f, tz - 0.85f), new Vector3(0.42f, 0.46f, 0.42f), _mats.RoyalBlue, true);
                    MeshHelper.CreateBox($"Chair_2_{col}_{t}", lib.transform, new Vector3(tx + 0.75f, fy + 0.23f, tz - 0.85f), new Vector3(0.42f, 0.46f, 0.42f), _mats.RoyalBlue, true);
                    MeshHelper.CreateBox($"Chair_3_{col}_{t}", lib.transform, new Vector3(tx - 0.75f, fy + 0.23f, tz + 0.85f), new Vector3(0.42f, 0.46f, 0.42f), _mats.RoyalBlue, true);
                    MeshHelper.CreateBox($"Chair_4_{col}_{t}", lib.transform, new Vector3(tx + 0.75f, fy + 0.23f, tz + 0.85f), new Vector3(0.42f, 0.46f, 0.42f), _mats.RoyalBlue, true);
                }
            }

            // 7. Metal Book Stack Shelving with multi-colored books along left wall (photo 60)
            for (int s = 0; s < 4; s++)
            {
                float sz = zStart + 6.80f + s * 3.40f;
                float sx = minX + 1.10f;
                MeshHelper.CreateBox($"BookStack_{s}", lib.transform,
                    new Vector3(sx, fy + 1.15f, sz), new Vector3(0.65f, 2.25f, 2.60f), _mats.DarkMetal, true);

                Color[] bookColors = { Color.red, Color.blue, Color.green, new Color(0.85f, 0.65f, 0.15f), Color.black };
                for (int b = 0; b < 5; b++)
                {
                    MeshHelper.CreateBox($"Books_{s}_{b}", lib.transform,
                        new Vector3(sx, fy + 0.35f + b * 0.42f, sz),
                        new Vector3(0.55f, 0.30f, 2.45f), _mats.GetSignMaterial($"LIB_{s}_{b}", bookColors[b % bookColors.Length], Color.white), false);
                }
            }

            // 8. Individual Quiet Study Cubicles (Carrels) along front partition
            for (int c = 0; c < 4; c++)
            {
                float cx = -4.80f + c * 1.40f;
                float cz = zStart + 1.50f;
                MeshHelper.CreateBox($"CarrelDesk_{c}", lib.transform,
                    new Vector3(cx, fy + 0.38f, cz), new Vector3(1.10f, 0.75f, 0.70f), _mats.DeskWhite, true);
                MeshHelper.CreateBox($"CarrelDivider_L_{c}", lib.transform,
                    new Vector3(cx - 0.55f, fy + 0.65f, cz), new Vector3(0.04f, 1.30f, 0.75f), _mats.WoodBrown, false);
                MeshHelper.CreateBox($"CarrelDivider_R_{c}", lib.transform,
                    new Vector3(cx + 0.55f, fy + 0.65f, cz), new Vector3(0.04f, 1.30f, 0.75f), _mats.WoodBrown, false);
                MeshHelper.CreateBox($"CarrelChair_{c}", lib.transform,
                    new Vector3(cx, fy + 0.23f, cz + 0.65f), new Vector3(0.42f, 0.46f, 0.42f), _mats.RoyalBlue, true);
            }

            // Ceiling Luminaires
            InteriorLightingHelper.AddCeilingLight(lib.transform, new Vector3(-3.0f, fy + clearH - 0.03f, zStart + 6.0f), _mats.FluorescentGlow, true);
            InteriorLightingHelper.AddCeilingLight(lib.transform, new Vector3(2.5f, fy + clearH - 0.03f, zStart + 6.0f), _mats.FluorescentGlow, false);
            InteriorLightingHelper.AddCeilingLight(lib.transform, new Vector3(-3.0f, fy + clearH - 0.03f, zStart + 14.0f), _mats.FluorescentGlow, false);
            InteriorLightingHelper.AddCeilingLight(lib.transform, new Vector3(2.5f, fy + clearH - 0.03f, zStart + 14.0f), _mats.FluorescentGlow, false);

            // Transverse structural concrete beams across library ceiling (bays 5..10)
            for (int b = 5; b <= 10; b++)
            {
                float bz = b * BuildingSpec.BayLength;
                if (bz > zStart + 1.2f && bz < zEnd - 1.2f)
                {
                    MeshHelper.CreateBox($"LibraryBeam_{b}", lib.transform,
                        new Vector3((minX + maxX) * 0.5f, fy + clearH - 0.15f, bz),
                        new Vector3(maxX - minX, 0.30f, 0.36f), _mats.WhiteConcrete);
                }
            }

            // Perimeter baseboards
            MeshHelper.CreateBox("LibBaseboard_Front", lib.transform,
                new Vector3((minX + maxX) * 0.5f, fy + 0.04f, zStart + 0.08f),
                new Vector3(maxX - minX, 0.08f, 0.02f), _mats.PorticoGray);
            MeshHelper.CreateBox("LibBaseboard_Rear", lib.transform,
                new Vector3((minX + maxX) * 0.5f, fy + 0.04f, zEnd - 0.08f),
                new Vector3(maxX - minX, 0.08f, 0.02f), _mats.PorticoGray);
        }

        public void BuildStandardClassroomInterior(
            Transform parent,
            float fy,
            float minX,
            float maxX,
            float zStart,
            float zEnd,
            bool leftSide)
        {
            GameObject room = MeshHelper.CreateGroup("ClassroomInterior", parent);
            float midX = (minX + maxX) * 0.5f;

            // Front acrylic whiteboard with marker diagrams (photos 09, 44)
            MeshHelper.CreateBox("Whiteboard", room.transform,
                new Vector3(midX, fy + 1.65f, zStart + 0.14f),
                new Vector3(3.6f, 1.30f, 0.05f), _mats.WhiteboardDrawn, false);
            MeshHelper.CreateBox("MarkerTray", room.transform,
                new Vector3(midX, fy + 0.98f, zStart + 0.18f),
                new Vector3(3.6f, 0.04f, 0.10f), _mats.AluminumMetal, false);

            // Ceiling drop projection screen at front
            MeshHelper.CreateBox("ScreenHousing", room.transform,
                new Vector3(midX, fy + _clearHeight - 0.15f, zStart + 0.35f),
                new Vector3(3.2f, 0.12f, 0.12f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("DropScreen", room.transform,
                new Vector3(midX, fy + _clearHeight - 1.10f, zStart + 0.35f),
                new Vector3(2.9f, 1.80f, 0.02f), _mats.DeskWhite, false);

            // Ceiling video projector on drop tube (photo 08)
            BuildVideoProjector(room.transform, new Vector3(midX, fy + _clearHeight - 0.55f, zStart + 4.8f));

            // Teacher desk & chair
            MeshHelper.CreateBox("TeacherDesk", room.transform,
                new Vector3(midX + (leftSide ? 1.6f : -1.6f), fy + 0.38f, zStart + 1.25f),
                new Vector3(1.3f, 0.76f, 0.70f), _mats.WoodBrown);

            // Student seating: rows of blue student arm-desks (pupitres universitarios) (photos 08, 09, 44)
            float startX = minX + 0.9f;
            float stepX = (maxX - minX - 1.8f) / 3f;
            for (int row = 0; row < 5; row++)
            {
                float rz = zStart + 2.8f + row * 1.35f;
                if (rz > zEnd - 0.8f) break;
                for (int col = 0; col < 4; col++)
                {
                    float rx = startX + col * stepX;
                    BuildPupitreArmDesk(room.transform, new Vector3(rx, fy, rz));
                }
            }

            // Split AC unit on side wall (photo 10)
            MeshHelper.CreateBox("SplitAC_Indoor", room.transform,
                new Vector3(leftSide ? minX + 0.14f : maxX - 0.14f, fy + 2.85f, zStart + 3.0f),
                new Vector3(0.24f, 0.30f, 1.15f), _mats.DeskWhite, false);

            // Pleated royal blue curtains on window wall (photos 10, 44)
            float windowWallX = leftSide ? minX + 0.04f : maxX - 0.04f;
            MeshHelper.CreateBox("RoyalBlueCurtain", room.transform,
                new Vector3(windowWallX, fy + _clearHeight * 0.5f, (zStart + zEnd) * 0.5f),
                new Vector3(0.10f, _clearHeight - 0.02f, zEnd - zStart - 0.25f), _mats.RoyalBlueCurtain, false);

            InteriorLightingHelper.AddCeilingLight(room.transform, new Vector3(midX, fy + _clearHeight - 0.03f, zStart + 3.4f), _mats.FluorescentGlow, false);
            InteriorLightingHelper.AddCeilingLight(room.transform, new Vector3(midX, fy + _clearHeight - 0.03f, zEnd - 2.6f), _mats.FluorescentGlow, false);

            // Transverse structural concrete beams dividing classroom ceiling into bays (photos 08, 44)
            for (int b = 3; b <= 11; b++)
            {
                float bz = b * BuildingSpec.BayLength;
                if (bz > zStart + 1.2f && bz < zEnd - 1.2f)
                {
                    MeshHelper.CreateBox($"ClassTransverseBeam_{b}", room.transform,
                        new Vector3(midX, fy + _clearHeight - 0.15f, bz),
                        new Vector3(Mathf.Abs(maxX - minX) - 0.10f, 0.30f, 0.32f), _mats.WhiteConcrete);
                }
            }

            // Perimeter baseboard on front and rear partitions
            MeshHelper.CreateBox("ClassBaseboard_Front", room.transform,
                new Vector3(midX, fy + 0.04f, zStart + 0.08f),
                new Vector3(Mathf.Abs(maxX - minX) - 0.10f, 0.08f, 0.02f), _mats.PorticoGray);
            MeshHelper.CreateBox("ClassBaseboard_Rear", room.transform,
                new Vector3(midX, fy + 0.04f, zEnd - 0.08f),
                new Vector3(Mathf.Abs(maxX - minX) - 0.10f, 0.08f, 0.02f), _mats.PorticoGray);
        }

        public void BuildPupitreArmDesk(Transform parent, Vector3 basePos)
        {
            GameObject desk = MeshHelper.CreateGroup("Pupitre", parent, basePos);

            MeshHelper.CreateBox("Seat", desk.transform,
                new Vector3(0f, 0.44f, 0f), new Vector3(0.44f, 0.05f, 0.42f), _mats.RoyalBlue, true);
            MeshHelper.CreateBox("Backrest", desk.transform,
                new Vector3(0f, 0.72f, 0.22f), new Vector3(0.44f, 0.32f, 0.05f), _mats.RoyalBlue, true);
            MeshHelper.CreateBox("ArmPalette", desk.transform,
                new Vector3(0.26f, 0.68f, -0.08f), new Vector3(0.32f, 0.04f, 0.52f), _mats.WoodBrown, true);
            MeshHelper.CreateBox("LegFrame", desk.transform,
                new Vector3(0f, 0.22f, 0f), new Vector3(0.48f, 0.44f, 0.48f), _mats.CharcoalGray, false);
        }

        public void BuildAuditoriumInterior(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            BuildGrandAuditoriumInterior(parent, fy, minX, maxX, zStart, zEnd);
        }

        public void BuildGrandAuditoriumInterior(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            GameObject aud = MeshHelper.CreateGroup("Auditorium_FICCT", parent);
            float midX = (minX + maxX) * 0.5f;
            float midZ = (zStart + zEnd) * 0.5f;
            float hallWidth = Mathf.Abs(maxX - minX);
            float hallLength = Mathf.Abs(zEnd - zStart);

            // 1. Raised wooden stage platform on RIGHT wall (East / Parking side) (photo 46 & user specification)
            // Depth along X = 3.4m, width along Z = 7.4m, height = 0.42m
            float stageCenterX = maxX - 1.75f;
            float stageDepthX = 3.40f;
            float stageWidthZ = Mathf.Min(hallLength - 1.8f, 7.60f);

            MeshHelper.CreateBox("StagePlatform", aud.transform,
                new Vector3(stageCenterX, fy + 0.21f, midZ),
                new Vector3(stageDepthX, 0.42f, stageWidthZ), _mats.WoodBrown);

            // Wide steps down to audience floor on West edge of stage (facing -X)
            float stepX = maxX - stageDepthX;
            MeshHelper.CreateBox("StageStep1", aud.transform,
                new Vector3(stepX - 0.22f, fy + 0.10f, midZ),
                new Vector3(0.44f, 0.20f, 4.80f), _mats.WoodBrown);
            MeshHelper.CreateBox("StageStep2", aud.transform,
                new Vector3(stepX - 0.05f, fy + 0.21f, midZ),
                new Vector3(0.38f, 0.20f, 4.80f), _mats.WoodBrown);

            // North & South stage side steps
            MeshHelper.CreateBox("StageStep_N", aud.transform,
                new Vector3(stageCenterX, fy + 0.12f, midZ + stageWidthZ * 0.5f + 0.22f),
                new Vector3(1.80f, 0.24f, 0.44f), _mats.WoodBrown);
            MeshHelper.CreateBox("StageStep_S", aud.transform,
                new Vector3(stageCenterX, fy + 0.12f, midZ - stageWidthZ * 0.5f - 0.22f),
                new Vector3(1.80f, 0.24f, 0.44f), _mats.WoodBrown);

            // 2. Rich garnet velvet stage drapery covering right stage wall (photo 46)
            MeshHelper.CreateBox("StageDrapery_Back", aud.transform,
                new Vector3(maxX - 0.06f, fy + _clearHeight * 0.5f, midZ),
                new Vector3(0.08f, _clearHeight - 0.08f, stageWidthZ + 0.8f), _mats.VelvetRedCurtain);

            // 3. Large projection screen centered high on right wall (photo 46)
            MeshHelper.CreateBox("ScreenHousing", aud.transform,
                new Vector3(maxX - 0.14f, fy + _clearHeight - 0.12f, midZ),
                new Vector3(0.15f, 0.15f, 5.20f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("ProjectionScreen", aud.transform,
                new Vector3(maxX - 0.14f, fy + _clearHeight - 1.45f, midZ),
                new Vector3(0.02f, 2.50f, 4.80f), _mats.DeskWhite, false);

            BuildVideoProjector(aud.transform, new Vector3(maxX - 5.50f, fy + _clearHeight - 0.45f, midZ));

            // 4. Executive presidium table on stage with chairs facing audience (-X) (photo 46)
            MeshHelper.CreateBox("PresidiumTable", aud.transform,
                new Vector3(maxX - 1.65f, fy + 0.42f + 0.38f, midZ),
                new Vector3(0.85f, 0.74f, 4.60f), _mats.DarkWoodDoor);

            for (int ch = 0; ch < 4; ch++)
            {
                float cz = midZ - 1.65f + ch * 1.10f;
                MeshHelper.CreateBox($"PresidiumChair_Seat_{ch}", aud.transform,
                    new Vector3(maxX - 0.95f, fy + 0.42f + 0.42f, cz),
                    new Vector3(0.50f, 0.08f, 0.52f), _mats.RoyalBlue, false);
                MeshHelper.CreateBox($"PresidiumChair_Back_{ch}", aud.transform,
                    new Vector3(maxX - 0.68f, fy + 0.42f + 0.72f, cz),
                    new Vector3(0.08f, 0.55f, 0.52f), _mats.RoyalBlue, false);
            }

            // 5. Speaker podium / lectern with gooseneck microphone (photo 46) facing -X
            GameObject podium = MeshHelper.CreateBox("Podium", aud.transform,
                new Vector3(maxX - 2.50f, fy + 0.42f + 0.55f, midZ + 2.20f),
                new Vector3(0.58f, 1.10f, 0.72f), _mats.DarkWoodDoor);
            MeshHelper.CreateCylinder("Microphone", podium.transform,
                new Vector3(0f, 0.62f, 0.15f), new Vector3(0.02f, 0.22f, 0.02f), _mats.DarkMetal, false);
            MeshHelper.CreateBox("FicctSeal", podium.transform,
                new Vector3(-0.30f, 0.15f, 0f), new Vector3(0.02f, 0.28f, 0.28f), _mats.BronzePlaque, false);

            // 6. Ceremonial flags on golden pedestals: Bolivia and Santa Cruz / UAGRM
            BuildCeremonialFlag(aud.transform, new Vector3(maxX - 1.05f, fy + 0.42f, midZ - 2.60f), true);
            BuildCeremonialFlag(aud.transform, new Vector3(maxX - 1.05f, fy + 0.42f, midZ + 2.60f), false);

            // 7. Side acoustic curtains on west window wall (navy blue)
            MeshHelper.CreateBox("SideDrapery_L", aud.transform,
                new Vector3(minX + 0.12f, fy + _clearHeight * 0.5f, midZ),
                new Vector3(0.08f, _clearHeight - 0.12f, hallLength - 1.20f), _mats.RoyalBlue);

            // 8. Audience seating: 6 rows facing RIGHT (+X towards the stage) with central aisle along X
            // 48 upholstered blue auditorium armchairs
            for (int r = 0; r < 6; r++)
            {
                float rx = minX + 2.20f + r * 1.45f;
                // South seating bank (4 seats, Z < midZ)
                for (int c = 0; c < 4; c++)
                {
                    float rz = midZ - 1.00f - c * 0.78f;
                    MeshHelper.CreateBox($"AudSeat_S_{r}_{c}", aud.transform,
                        new Vector3(rx, fy + 0.38f, rz), new Vector3(0.50f, 0.42f, 0.55f), _mats.RoyalBlue, true);
                    MeshHelper.CreateBox($"AudBack_S_{r}_{c}", aud.transform,
                        new Vector3(rx - 0.22f, fy + 0.68f, rz), new Vector3(0.08f, 0.45f, 0.55f), _mats.RoyalBlue, true);
                }
                // North seating bank (4 seats, Z > midZ)
                for (int c = 0; c < 4; c++)
                {
                    float rz = midZ + 1.00f + c * 0.78f;
                    MeshHelper.CreateBox($"AudSeat_N_{r}_{c}", aud.transform,
                        new Vector3(rx, fy + 0.38f, rz), new Vector3(0.50f, 0.42f, 0.55f), _mats.RoyalBlue, true);
                    MeshHelper.CreateBox($"AudBack_N_{r}_{c}", aud.transform,
                        new Vector3(rx - 0.22f, fy + 0.68f, rz), new Vector3(0.08f, 0.45f, 0.55f), _mats.RoyalBlue, true);
                }
            }

            // 9. Ceiling lighting grid with subtle horror flicker
            InteriorLightingHelper.AddCeilingLight(aud.transform, new Vector3(midX - 3.5f, fy + _clearHeight - 0.03f, zStart + 2.4f), _mats.FluorescentGlow, true, false);
            InteriorLightingHelper.AddCeilingLight(aud.transform, new Vector3(midX + 3.5f, fy + _clearHeight - 0.03f, zStart + 2.4f), _mats.FluorescentGlow, true, true);
            InteriorLightingHelper.AddCeilingLight(aud.transform, new Vector3(midX - 3.5f, fy + _clearHeight - 0.03f, zStart + 6.2f), _mats.FluorescentGlow, true, true);
            InteriorLightingHelper.AddCeilingLight(aud.transform, new Vector3(midX + 3.5f, fy + _clearHeight - 0.03f, zStart + 6.2f), _mats.FluorescentGlow, true, false);

            // Perimeter baseboard
            MeshHelper.CreateBox("AudBaseboard_Rear", aud.transform,
                new Vector3(midX, fy + 0.04f, zEnd - 0.08f),
                new Vector3(hallWidth - 0.10f, 0.08f, 0.02f), _mats.PorticoGray);
        }

        public void BuildCeremonialFlag(Transform parent, Vector3 basePos, bool isBolivia)
        {
            if (isBolivia)
            {
                MeshHelper.CreateTriBandFlag("Flag_Bolivia", parent, basePos,
                    _mats.BronzePlaque, _mats.BolivianRed, _mats.BolivianYellow, _mats.BolivianGreen, ceremonialStand: true);
            }
            else
            {
                MeshHelper.CreateTriBandFlag("Flag_SantaCruz", parent, basePos,
                    _mats.BronzePlaque, _mats.SantaCruzGreen, _mats.DeskWhite, _mats.SantaCruzGreen, ceremonialStand: true);
            }
        }

        public void BuildVideoProjector(Transform parent, Vector3 pos)
        {
            GameObject proj = MeshHelper.CreateGroup("CeilingProjector", parent, pos);
            MeshHelper.CreateCylinder("DropTube", proj.transform,
                new Vector3(0f, 0.35f, 0f), new Vector3(0.04f, 0.35f, 0.04f), _mats.DarkMetal, false);
            MeshHelper.CreateBox("ProjectorBody", proj.transform,
                new Vector3(0f, 0f, 0f), new Vector3(0.36f, 0.12f, 0.28f), _mats.DeskWhite, false);
            MeshHelper.CreateCylinder("Lens", proj.transform,
                new Vector3(0.08f, -0.01f, -0.15f), new Vector3(0.07f, 0.04f, 0.07f), _mats.ClearGlass, false);
        }

        public void BuildComputerLabInterior(
            Transform parent,
            float fy,
            float minX,
            float maxX,
            float zStart,
            float zEnd,
            bool leftSide)
        {
            GameObject lab = MeshHelper.CreateGroup("ComputerLabInterior", parent);
            float midX = (minX + maxX) * 0.5f;
            float windowWallX = leftSide ? minX + 0.04f : maxX - 0.04f;

            // Pleated royal blue curtains (photo 48)
            MeshHelper.CreateBox("LabCurtain", lab.transform,
                new Vector3(windowWallX, fy + _clearHeight * 0.5f, (zStart + zEnd) * 0.5f),
                new Vector3(0.10f, _clearHeight - 0.02f, zEnd - zStart - 0.25f), _mats.RoyalBlueCurtain, false);

            // Front Whiteboard & projection screen (photo 52)
            MeshHelper.CreateBox("LabWhiteboard", lab.transform,
                new Vector3(midX, fy + 1.65f, zStart + 0.14f),
                new Vector3(3.6f, 1.30f, 0.05f), _mats.WhiteboardDrawn, false);
            MeshHelper.CreateBox("LabProjScreen", lab.transform,
                new Vector3(midX, fy + _clearHeight - 1.10f, zStart + 0.40f),
                new Vector3(3.2f, 1.90f, 0.02f), _mats.DeskWhite, false);
            BuildVideoProjector(lab.transform, new Vector3(midX, fy + _clearHeight - 0.55f, zStart + 4.5f));

            MeshHelper.CreateBox("InstructorDesk", lab.transform,
                new Vector3(midX + (leftSide ? 1.8f : -1.8f), fy + 0.38f, zStart + 1.15f),
                new Vector3(1.4f, 0.76f, 0.70f), _mats.DeskWhite, false);

            // 5 rows of PC workstations in 2 banks (matching photos 47, 48, 52)
            const int rows = 5;
            const int perSideBank = 4;
            float pcSpacing = 0.74f;
            float leftBankStart = midX - 0.55f - (perSideBank - 0.5f) * pcSpacing;
            float rightBankStart = midX + 0.55f + 0.5f * pcSpacing;

            for (int r = 0; r < rows; r++)
            {
                float rz = zStart + 2.35f + r * 1.48f;
                float bankWidth = perSideBank * pcSpacing;
                CreateLabDeskBank(lab.transform, midX - 0.55f - bankWidth * 0.5f, fy, rz, bankWidth);
                CreateLabDeskBank(lab.transform, midX + 0.55f + bankWidth * 0.5f, fy, rz, bankWidth);

                // Plastic cable conduits along floor (photo 48)
                MeshHelper.CreateBox($"CableTrayL_{r}", lab.transform,
                    new Vector3(midX - 0.55f - bankWidth * 0.5f, fy + 0.03f, rz),
                    new Vector3(bankWidth, 0.06f, 0.08f), _mats.DeskWhite, false);
                MeshHelper.CreateBox($"CableTrayR_{r}", lab.transform,
                    new Vector3(midX + 0.55f + bankWidth * 0.5f, fy + 0.03f, rz),
                    new Vector3(bankWidth, 0.06f, 0.08f), _mats.DeskWhite, false);

                for (int c = 0; c < perSideBank; c++)
                {
                    CreateWorkstation(lab.transform, leftBankStart + c * pcSpacing, fy, rz);
                    CreateWorkstation(lab.transform, rightBankStart + c * pcSpacing, fy, rz);
                }
            }

            // Split AC
            MeshHelper.CreateBox("LabAC", lab.transform,
                new Vector3(windowWallX + (leftSide ? 0.14f : -0.14f), fy + 2.95f, zStart + 2.2f),
                new Vector3(0.24f, 0.30f, 1.15f), _mats.DeskWhite, false);

            InteriorLightingHelper.AddCeilingLight(lab.transform, new Vector3(midX - 1.4f, fy + _clearHeight - 0.03f, zStart + 3.4f), _mats.FluorescentGlow, true);
            InteriorLightingHelper.AddCeilingLight(lab.transform, new Vector3(midX + 1.4f, fy + _clearHeight - 0.03f, zStart + 3.4f), _mats.FluorescentGlow, false);
            InteriorLightingHelper.AddCeilingLight(lab.transform, new Vector3(midX - 1.4f, fy + _clearHeight - 0.03f, zEnd - 2.6f), _mats.FluorescentGlow, false);
            InteriorLightingHelper.AddCeilingLight(lab.transform, new Vector3(midX + 1.4f, fy + _clearHeight - 0.03f, zEnd - 2.6f), _mats.FluorescentGlow, false);

            // Transverse structural concrete beams dividing computer lab ceiling into bays (photos 47, 48, 52)
            for (int b = 3; b <= 11; b++)
            {
                float bz = b * BuildingSpec.BayLength;
                if (bz > zStart + 1.2f && bz < zEnd - 1.2f)
                {
                    MeshHelper.CreateBox($"LabTransverseBeam_{b}", lab.transform,
                        new Vector3(midX, fy + _clearHeight - 0.15f, bz),
                        new Vector3(Mathf.Abs(maxX - minX) - 0.10f, 0.30f, 0.32f), _mats.WhiteConcrete);
                }
            }

            // Perimeter baseboards
            MeshHelper.CreateBox("LabBaseboard_Front", lab.transform,
                new Vector3(midX, fy + 0.04f, zStart + 0.08f),
                new Vector3(Mathf.Abs(maxX - minX) - 0.10f, 0.08f, 0.02f), _mats.PorticoGray);
            MeshHelper.CreateBox("LabBaseboard_Rear", lab.transform,
                new Vector3(midX, fy + 0.04f, zEnd - 0.08f),
                new Vector3(Mathf.Abs(maxX - minX) - 0.10f, 0.08f, 0.02f), _mats.PorticoGray);
        }

        public void BuildWoodenTableClassroomInterior(
            Transform parent,
            float fy,
            float minX,
            float maxX,
            float zStart,
            float zEnd,
            bool leftSide)
        {
            // Aula 236-42 (photo 47): long wooden tables with black steel legs, blue chairs, dark blue curtains, no PCs
            GameObject aula = MeshHelper.CreateGroup("WoodenTableClassroom_42", parent);
            float midX = (minX + maxX) * 0.5f;
            float windowWallX = leftSide ? minX + 0.04f : maxX - 0.04f;

            MeshHelper.CreateBox("Aula42Curtain", aula.transform,
                new Vector3(windowWallX, fy + _clearHeight * 0.5f, (zStart + zEnd) * 0.5f),
                new Vector3(0.10f, _clearHeight - 0.02f, zEnd - zStart - 0.25f), _mats.RoyalBlueCurtain, false);

            MeshHelper.CreateBox("Aula42Whiteboard", aula.transform,
                new Vector3(midX, fy + 1.65f, zStart + 0.14f),
                new Vector3(3.6f, 1.30f, 0.05f), _mats.WhiteboardDrawn, false);
            MeshHelper.CreateBox("Aula42SpeakerBox", aula.transform,
                new Vector3(windowWallX + (leftSide ? 0.24f : -0.24f), fy + 2.60f, zStart + 0.25f),
                new Vector3(0.36f, 0.55f, 0.36f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("Aula42TeacherDesk", aula.transform,
                new Vector3(midX + (leftSide ? 1.8f : -1.8f), fy + 0.38f, zStart + 1.15f),
                new Vector3(1.5f, 0.76f, 0.75f), _mats.WoodBrown, true);

            const int rows = 5;
            const int seatsPerTable = 2;
            float tableW = 2.05f;
            float leftTableX = midX - 1.35f;
            float rightTableX = midX + 1.35f;

            for (int r = 0; r < rows; r++)
            {
                float rz = zStart + 2.35f + r * 1.48f;
                CreateWoodenTable(aula.transform, leftTableX, fy, rz, tableW, seatsPerTable);
                CreateWoodenTable(aula.transform, rightTableX, fy, rz, tableW, seatsPerTable);
            }

            InteriorLightingHelper.AddCeilingLight(aula.transform, new Vector3(midX - 1.4f, fy + _clearHeight - 0.03f, zStart + 3.4f), _mats.FluorescentGlow, true);
            InteriorLightingHelper.AddCeilingLight(aula.transform, new Vector3(midX + 1.4f, fy + _clearHeight - 0.03f, zStart + 3.4f), _mats.FluorescentGlow, false);
            InteriorLightingHelper.AddCeilingLight(aula.transform, new Vector3(midX - 1.4f, fy + _clearHeight - 0.03f, zEnd - 2.6f), _mats.FluorescentGlow, false);
            InteriorLightingHelper.AddCeilingLight(aula.transform, new Vector3(midX + 1.4f, fy + _clearHeight - 0.03f, zEnd - 2.6f), _mats.FluorescentGlow, false);

            // Transverse structural concrete beams dividing classroom 42 ceiling into bays (photo 47)
            for (int b = 3; b <= 11; b++)
            {
                float bz = b * BuildingSpec.BayLength;
                if (bz > zStart + 1.2f && bz < zEnd - 1.2f)
                {
                    MeshHelper.CreateBox($"Aula42TransverseBeam_{b}", aula.transform,
                        new Vector3(midX, fy + _clearHeight - 0.15f, bz),
                        new Vector3(Mathf.Abs(maxX - minX) - 0.10f, 0.30f, 0.32f), _mats.WhiteConcrete);
                }
            }

            // Perimeter baseboards
            MeshHelper.CreateBox("Aula42Baseboard_Front", aula.transform,
                new Vector3(midX, fy + 0.04f, zStart + 0.08f),
                new Vector3(Mathf.Abs(maxX - minX) - 0.10f, 0.08f, 0.02f), _mats.PorticoGray);
            MeshHelper.CreateBox("Aula42Baseboard_Rear", aula.transform,
                new Vector3(midX, fy + 0.04f, zEnd - 0.08f),
                new Vector3(Mathf.Abs(maxX - minX) - 0.10f, 0.08f, 0.02f), _mats.PorticoGray);
        }

        private void CreateWoodenTable(Transform parent, float centerX, float fy, float rz, float width, int chairs)
        {
            MeshHelper.CreateBox("WoodTableTop", parent,
                new Vector3(centerX, fy + 0.74f, rz), new Vector3(width, 0.05f, 0.65f), _mats.WoodBrown, true);
            MeshHelper.CreateBox("WoodTableLegL", parent,
                new Vector3(centerX - width * 0.45f, fy + 0.36f, rz), new Vector3(0.05f, 0.72f, 0.56f), _mats.CharcoalGray, true);
            MeshHelper.CreateBox("WoodTableLegR", parent,
                new Vector3(centerX + width * 0.45f, fy + 0.36f, rz), new Vector3(0.05f, 0.72f, 0.56f), _mats.CharcoalGray, true);

            for (int c = 0; c < chairs; c++)
            {
                float cx = centerX + (c == 0 ? -width * 0.24f : width * 0.24f);
                MeshHelper.CreateBox($"BlueChairSeat_{c}", parent,
                    new Vector3(cx, fy + 0.44f, rz + 0.42f), new Vector3(0.42f, 0.05f, 0.42f), _mats.RoyalBlue, true);
                MeshHelper.CreateBox($"BlueChairBack_{c}", parent,
                    new Vector3(cx, fy + 0.72f, rz + 0.61f), new Vector3(0.42f, 0.36f, 0.05f), _mats.RoyalBlue, false);
            }
        }

        private void CreateLabDeskBank(Transform parent, float centerX, float fy, float rz, float width)
        {
            MeshHelper.CreateBox("DeskTop", parent,
                new Vector3(centerX, fy + 0.74f, rz), new Vector3(width, 0.05f, 0.62f), _mats.DeskWhite, true);
            MeshHelper.CreateBox("DeskBlueEdge", parent,
                new Vector3(centerX, fy + 0.74f, rz + 0.31f), new Vector3(width, 0.05f, 0.03f), _mats.RoyalBlue, false);
            MeshHelper.CreateBox("DeskLegL", parent,
                new Vector3(centerX - width * 0.46f, fy + 0.36f, rz), new Vector3(0.05f, 0.72f, 0.54f), _mats.AluminumMetal, true);
            MeshHelper.CreateBox("DeskLegR", parent,
                new Vector3(centerX + width * 0.46f, fy + 0.36f, rz), new Vector3(0.05f, 0.72f, 0.54f), _mats.AluminumMetal, true);
        }

        private void CreateWorkstation(Transform parent, float x, float fy, float rz)
        {
            MeshHelper.CreateBox("MonStand", parent, new Vector3(x, fy + 0.84f, rz - 0.14f), new Vector3(0.14f, 0.14f, 0.10f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("Monitor", parent, new Vector3(x, fy + 0.99f, rz - 0.12f), new Vector3(0.48f, 0.30f, 0.04f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("Screen", parent, new Vector3(x, fy + 0.99f, rz - 0.098f), new Vector3(0.44f, 0.26f, 0.01f), _mats.MonitorScreen, false);
            MeshHelper.CreateBox("Tower", parent, new Vector3(x + 0.26f, fy + 0.92f, rz - 0.08f), new Vector3(0.15f, 0.34f, 0.32f), _mats.CharcoalGray, true);
            MeshHelper.CreateBox("Keyboard", parent, new Vector3(x - 0.04f, fy + 0.775f, rz + 0.10f), new Vector3(0.36f, 0.02f, 0.13f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("ChairSeat", parent, new Vector3(x, fy + 0.44f, rz + 0.52f), new Vector3(0.38f, 0.04f, 0.38f), _mats.RoyalBlue, true);
            MeshHelper.CreateBox("ChairBack", parent, new Vector3(x, fy + 0.66f, rz + 0.70f), new Vector3(0.38f, 0.36f, 0.04f), _mats.RoyalBlue, true);
        }

        public void BuildFacultyOfficesInterior(
            Transform parent,
            float fy,
            float minX,
            float maxX,
            float zStart,
            float zEnd)
        {
            GameObject office = MeshHelper.CreateGroup("FacultyOffices_PB", parent);
            float midX = (minX + maxX) * 0.5f;

            // Administrative wooden desks with computers (photo 41)
            MeshHelper.CreateBox("AdminDesk1", office.transform,
                new Vector3(minX + 1.6f, fy + 0.38f, zStart + 3.2f), new Vector3(1.6f, 0.75f, 0.85f), _mats.WoodBrown, true);
            MeshHelper.CreateBox("AdminDesk2", office.transform,
                new Vector3(maxX - 1.6f, fy + 0.38f, zStart + 3.2f), new Vector3(1.6f, 0.75f, 0.85f), _mats.WoodBrown, true);

            MeshHelper.CreateBox("DeskPC1", office.transform,
                new Vector3(minX + 1.6f, fy + 0.95f, zStart + 3.2f), new Vector3(0.48f, 0.30f, 0.04f), _mats.MonitorScreen, false);
            MeshHelper.CreateBox("DeskPC2", office.transform,
                new Vector3(maxX - 1.6f, fy + 0.95f, zStart + 3.2f), new Vector3(0.48f, 0.30f, 0.04f), _mats.MonitorScreen, false);

            // Metal filing cabinets (photo 41)
            MeshHelper.CreateBox("FileCabinet1", office.transform,
                new Vector3(minX + 0.55f, fy + 0.75f, zEnd - 1.4f), new Vector3(0.55f, 1.50f, 0.65f), _mats.DarkMetal, true);
            MeshHelper.CreateBox("FileCabinet2", office.transform,
                new Vector3(minX + 1.15f, fy + 0.75f, zEnd - 1.4f), new Vector3(0.55f, 1.50f, 0.65f), _mats.DarkMetal, true);

            // Meeting table with chairs
            MeshHelper.CreateBox("OfficeMeetingTable", office.transform,
                new Vector3(midX, fy + 0.38f, zStart + 7.2f), new Vector3(2.40f, 0.75f, 1.10f), _mats.WoodBrown, true);

            for (int i = -1; i <= 1; i += 2)
            {
                MeshHelper.CreateBox($"OfficeChair_{i}_A", office.transform,
                    new Vector3(midX + i * 0.8f, fy + 0.44f, zStart + 6.3f), new Vector3(0.45f, 0.45f, 0.45f), _mats.RoyalBlue, true);
                MeshHelper.CreateBox($"OfficeChair_{i}_B", office.transform,
                    new Vector3(midX + i * 0.8f, fy + 0.44f, zStart + 8.1f), new Vector3(0.45f, 0.45f, 0.45f), _mats.RoyalBlue, true);
            }

            // Blue mailbox & bulletin board on wall (photo 41)
            MeshHelper.CreateBox("BlueMailbox", office.transform,
                new Vector3(minX + 0.08f, fy + 1.45f, zStart + 1.5f), new Vector3(0.08f, 0.45f, 0.35f), _mats.RoyalBlue, false);
            MeshHelper.CreateBox("OfficeNoticeBoard", office.transform,
                new Vector3(maxX - 0.08f, fy + 1.65f, zStart + 5.5f), new Vector3(0.04f, 1.10f, 2.20f), _mats.CorkBoard, false);

            InteriorLightingHelper.AddCeilingLight(office.transform, new Vector3(midX, fy + _clearHeight - 0.03f, zStart + 3.5f), _mats.FluorescentGlow, true);
            InteriorLightingHelper.AddCeilingLight(office.transform, new Vector3(midX, fy + _clearHeight - 0.03f, zEnd - 2.5f), _mats.FluorescentGlow, false);
        }

        public void BuildServerRoomWing(Transform parent, float fy, float minX, float maxX, float z0, float z1)
        {
            GameObject srv = MeshHelper.CreateGroup("ServerRoom_F4", parent);
            MeshHelper.CreateBox("ServerWall", srv.transform,
                new Vector3(minX, fy + _clearHeight * 0.5f, (z0 + z1) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, _clearHeight, z1 - z0), _mats.WarmWall);
            for (int r = 0; r < 4; r++)
            {
                MeshHelper.CreateBox($"Rack_{r}", srv.transform,
                    new Vector3((minX + maxX) * 0.5f, fy + 1.05f, z0 + 1.8f + r * 1.25f),
                    new Vector3(0.95f, 2.10f, 0.80f), _mats.DarkMetal);
            }
        }

        public void BuildServerHallwayInterior(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            GameObject srv = MeshHelper.CreateGroup("ServerRoom_PB", parent);
            float wallX = maxX; // -1.70f (corridor wall)
            float clearH = _clearHeight;

            // Clear glass aluminum partition along corridor (photo 69)
            MeshHelper.CreateBox("GlassWall", srv.transform,
                new Vector3(wallX, fy + clearH * 0.5f, (zStart + zEnd) * 0.5f),
                new Vector3(0.06f, clearH, zEnd - zStart), _mats.ClearGlass, false);
            MeshHelper.CreateBox("GlassWallMullion1", srv.transform,
                new Vector3(wallX, fy + clearH * 0.5f, zStart + 3.4f),
                new Vector3(0.10f, clearH, 0.10f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("GlassWallMullion2", srv.transform,
                new Vector3(wallX, fy + clearH * 0.5f, zStart + 6.8f),
                new Vector3(0.10f, clearH, 0.10f), _mats.AluminumMetal, false);

            // 4 Server racks with blinking indicator LEDs (photo 69)
            float midX = (minX + maxX) * 0.5f;
            for (int r = 0; r < 4; r++)
            {
                float rz = zStart + 2.0f + r * 1.8f;
                MeshHelper.CreateBox($"ServerRack_{r}", srv.transform,
                    new Vector3(midX, fy + 1.05f, rz), new Vector3(0.85f, 2.10f, 0.90f), _mats.DarkMetal);
                MeshHelper.CreateBox($"PatchLED_{r}", srv.transform,
                    new Vector3(midX + 0.44f, fy + 1.45f, rz),
                    new Vector3(0.04f, 0.20f, 0.65f), _mats.FluorescentGlow, false);
            }
        }

        public void BuildCentroInternoPB(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            // Centro Interno directly behind Library (Z = 39.0..45.4, X = -7.45..-1.80) facing +Z into rear mini-hallway (photo 69)
            GameObject ci = MeshHelper.CreateGroup("CentroInterno_PB", parent);
            float clearH = _clearHeight;
            float rearZ = zEnd;
            float midX = (minX + maxX) * 0.5f;

            // Side wall separating from rear stairs (X = maxX)
            MeshHelper.CreateBox("CentroSideWall_R", ci.transform,
                new Vector3(maxX, fy + clearH * 0.5f, (zStart + zEnd) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, clearH, zEnd - zStart), _mats.WarmWall);

            // Glass partition wall with aluminum mullions facing the rear mini-hallway behind it (Z = 45.4, photo 69)
            float glassW = (maxX - minX) - 1.3f;
            float glassCenterX = minX + glassW * 0.5f;
            MeshHelper.CreateBox("CentroGlassWall", ci.transform,
                new Vector3(glassCenterX, fy + clearH * 0.5f, rearZ),
                new Vector3(glassW, clearH, 0.06f), _mats.ClearGlass, false);
            MeshHelper.CreateBox("CentroMullion_1", ci.transform,
                new Vector3(minX + glassW * 0.33f, fy + clearH * 0.5f, rearZ),
                new Vector3(0.08f, clearH, 0.08f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("CentroMullion_2", ci.transform,
                new Vector3(minX + glassW * 0.66f, fy + clearH * 0.5f, rearZ),
                new Vector3(0.08f, clearH, 0.08f), _mats.AluminumMetal, false);

            // Glass door on right side of Centro Interno
            GameObject ciDoor = MeshHelper.CreateGroup("CentroDoorPivot", ci.transform, new Vector3(maxX - 1.25f, fy, rearZ));
            ciDoor.AddComponent<DoorHingeAnchor>().openAngle = 85f;
            MeshHelper.CreateBox("CentroGlassDoor", ciDoor.transform,
                new Vector3(0.55f, 1.12f, 0f), new Vector3(1.10f, 2.25f, 0.06f), _mats.ClearGlass);

            // Inside Centro Interno: meeting table, whiteboard & lights
            MeshHelper.CreateBox("CentroTable", ci.transform,
                new Vector3(midX, fy + 0.38f, (zStart + zEnd) * 0.5f), new Vector3(2.20f, 0.75f, 1.10f), _mats.WoodBrown, true);
            MeshHelper.CreateBox("CentroWhiteboard", ci.transform,
                new Vector3(midX, fy + 1.65f, zStart + 0.14f), new Vector3(2.4f, 1.10f, 0.04f), _mats.WhiteboardDrawn, false);
            InteriorLightingHelper.AddCeilingLight(ci.transform, new Vector3(midX, fy + clearH - 0.03f, (zStart + zEnd) * 0.5f), _mats.FluorescentGlow, true);
        }
    }
}
