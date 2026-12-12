using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Constructs the exterior architecture of Módulo 236 (FICCT - UAGRM)
    /// faithfully matching the 11 reference photographs: coral-red perimeter frame,
    /// double-height charcoal portico, 1st-floor front balcony, louvered central shaft,
    /// 13-bay brise-soleil side grids, raised ground colonnade, and hipped roof with 3 towers.
    /// </summary>
    public sealed class ExteriorBuilder
    {
        private readonly MaterialLibrary _mats;

        public ExteriorBuilder(MaterialLibrary mats)
        {
            _mats = mats;
        }

        public GameObject Build(Transform parent)
        {
            GameObject root = MeshHelper.CreateGroup("ExteriorShell", parent);

            BuildCoralRedFrame(root.transform);
            BuildFrontFacade(root.transform);
            BuildRearFacade(root.transform);
            BuildSideFacades(root.transform);
            BuildRoofAndTowers(root.transform);

            return root;
        }

        private void BuildCoralRedFrame(Transform parent)
        {
            // Concrete framing structure of Módulo 236: white concrete finish per real reference photo 58
            GameObject frame = MeshHelper.CreateGroup("StructuralConcreteFrame", parent);
            float fw = BuildingSpec.RedFrameWidth;
            float fd = BuildingSpec.RedFrameDepth;
            float topY = BuildingSpec.ParapetTopY;
            float hw = BuildingSpec.HalfWidth;
            float len = BuildingSpec.BuildingLength;
            float frontFrameZ = BuildingSpec.FrontZMin + fd * 0.5f;

            // Front U-shaped concrete frame (slight proud offset eliminates any z-fighting)
            MeshHelper.CreateBox("FrontFrame_Left", frame.transform,
                new Vector3(-hw + fw * 0.5f, topY * 0.5f, frontFrameZ),
                new Vector3(fw + 0.04f, topY, fd + 0.04f), _mats.WhiteConcrete);

            MeshHelper.CreateBox("FrontFrame_Right", frame.transform,
                new Vector3(hw - fw * 0.5f, topY * 0.5f, frontFrameZ),
                new Vector3(fw + 0.04f, topY, fd + 0.04f), _mats.WhiteConcrete);

            MeshHelper.CreateBox("FrontFrame_Top", frame.transform,
                new Vector3(0f, topY - fw * 0.5f, frontFrameZ),
                new Vector3(BuildingSpec.BuildingWidth + 0.04f, fw, fd + 0.04f), _mats.WhiteConcrete);

            // Long side top cornice beams (between front and rear frames)
            float sideBeamH = 0.78f;
            float sideBeamW = 0.58f;
            float midLen = len - BuildingSpec.FrontZMin - fd * 2f;
            float midCenterZ = (BuildingSpec.FrontZMin + len) * 0.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                MeshHelper.CreateBox($"SideCornice_{(side < 0 ? "L" : "R")}", frame.transform,
                    new Vector3(side * (hw - sideBeamW * 0.5f + 0.01f), topY - sideBeamH * 0.5f, midCenterZ),
                    new Vector3(sideBeamW, sideBeamH, midLen), _mats.WhiteConcrete);

                // Rear vertical concrete corners
                MeshHelper.CreateBox($"RearCorner_{(side < 0 ? "L" : "R")}", frame.transform,
                    new Vector3(side * (hw - fw * 0.5f), topY * 0.5f, len - fd * 0.5f),
                    new Vector3(fw + 0.04f, topY, fd + 0.04f), _mats.WhiteConcrete);
            }

            MeshHelper.CreateBox("RearFrame_Top", frame.transform,
                new Vector3(0f, topY - fw * 0.5f, len - fd * 0.5f),
                new Vector3(BuildingSpec.BuildingWidth + 0.04f, fw, fd + 0.04f), _mats.WhiteConcrete);

            // Crisp single-sided "236" quad signs on both front pillars (photos 0 & 9)
            Color coralBg = new Color(0.84f, 0.31f, 0.26f);
            MeshHelper.CreateTextSign("Sign236_Right", frame.transform,
                new Vector3(hw + 0.03f, 4.45f, frontFrameZ),
                new Vector3(0f, -90f, 0f),
                "236", _mats, coralBg, Color.white, 0.80f, 0.42f);

            MeshHelper.CreateTextSign("Sign236_Left", frame.transform,
                new Vector3(-hw - 0.03f, 4.45f, frontFrameZ),
                new Vector3(0f, 90f, 0f),
                "236", _mats, coralBg, Color.white, 0.80f, 0.42f);
        }

        private void BuildFrontFacade(Transform parent)
        {
            GameObject front = MeshHelper.CreateGroup("FrontFacade", parent);

            // 1. Double-height central charcoal-gray portico (Planta Baja + Piso 1)
            float porticoH = BuildingSpec.FloorHeight * 2f + 0.15f;
            float colW = 0.72f;
            float colD = 0.76f;
            float porticoZ = BuildingSpec.FrontZMin + 0.58f;

            MeshHelper.CreateBox("Portico_ColLeft", front.transform,
                new Vector3(-BuildingSpec.PorticoColumnX, porticoH * 0.5f, porticoZ),
                new Vector3(colW, porticoH, colD), _mats.PorticoGray);

            MeshHelper.CreateBox("Portico_ColRight", front.transform,
                new Vector3(BuildingSpec.PorticoColumnX, porticoH * 0.5f, porticoZ),
                new Vector3(colW, porticoH, colD), _mats.PorticoGray);

            MeshHelper.CreateBox("Portico_HeaderBeam", front.transform,
                new Vector3(0f, porticoH - 0.35f, porticoZ),
                new Vector3(BuildingSpec.PorticoColumnX * 2f + colW, 0.70f, colD), _mats.PorticoGray);

            // White soffit ceiling under Floor 1 balcony & portico (photos 1 & 3)
            float soffitZ = (BuildingSpec.FrontZMin + 3.8f) * 0.5f;
            float soffitLen = 3.8f - BuildingSpec.FrontZMin - 0.7f;
            MeshHelper.CreateBox("Portico_SoffitF1", front.transform,
                new Vector3(0f, BuildingSpec.FloorY(2) - 0.14f, soffitZ),
                new Vector3(BuildingSpec.BuildingWidth - 1.7f, 0.12f, soffitLen), _mats.CeilingWhite, false);
            MeshHelper.CreateBox("Portico_SoffitLight1", front.transform,
                new Vector3(0f, BuildingSpec.FloorY(2) - 0.21f, BuildingSpec.FrontZMin + 1.6f),
                new Vector3(0.55f, 0.04f, 0.55f), _mats.FluorescentGlow, false);
            MeshHelper.CreateBox("Portico_SoffitLight2", front.transform,
                new Vector3(0f, BuildingSpec.FloorY(1) - 0.28f, BuildingSpec.FrontZMin + 1.6f),
                new Vector3(0.55f, 0.04f, 0.55f), _mats.FluorescentGlow, false);

            // Bolivian flag on right portico column (photo 1)
            BuildFlag(front.transform, new Vector3(BuildingSpec.PorticoColumnX + 0.38f, 2.4f, porticoZ - 0.18f));

            // 2. Front ground entrance steps, wheelchair ramp, handrails, and hedges
            BuildFrontEntranceApproach(front.transform);

            // 3. Left outer ground-floor pier with architectural FICCT signage (photos 0, 7, 10)
            MeshHelper.CreateBox("MuralPier_Back", front.transform,
                new Vector3(-8.35f, 1.85f, BuildingSpec.FrontZMin + 0.65f),
                new Vector3(1.85f, 3.70f, 0.56f), _mats.MuralFront);
            MeshHelper.CreateTextSign("FicctMuralSign", front.transform,
                new Vector3(-8.35f, 2.35f, BuildingSpec.FrontZMin + 0.36f), Vector3.zero,
                "FICCT - UAGRM", _mats, new Color(0.06f, 0.12f, 0.28f), new Color(0.95f, 0.78f, 0.28f), 1.55f, 0.42f);

            // 4. Floor 1 open balcony railing spanning across all 3 front bays with closed corners (no gaps) (photos 15, 16)
            float balcY = BuildingSpec.FloorY(1);
            float balcFrontRailingZ = BuildingSpec.FrontZMin + 0.42f;
            float balcSideRailingStart = BuildingSpec.FrontZMin + 0.90f;
            BuildBalconyRailing(front.transform, new Vector3(-9.35f, balcY, balcFrontRailingZ), new Vector3(9.35f, balcY, balcFrontRailingZ), 1.05f);
            BuildBalconyRailing(front.transform, new Vector3(-9.85f, balcY, balcSideRailingStart), new Vector3(-9.85f, balcY, 3.75f), 1.05f);
            BuildBalconyRailing(front.transform, new Vector3(9.85f, balcY, balcSideRailingStart), new Vector3(9.85f, balcY, 3.75f), 1.05f);
            // Corner connections to eliminate gaps between front and side railings
            BuildBalconyRailing(front.transform, new Vector3(-9.35f, balcY, balcFrontRailingZ), new Vector3(-9.85f, balcY, balcSideRailingStart), 1.05f);
            BuildBalconyRailing(front.transform, new Vector3(9.35f, balcY, balcFrontRailingZ), new Vector3(9.85f, balcY, balcSideRailingStart), 1.05f);

            // 5. Floors 2, 3, 4 front facade bays
            float frontWallZ = BuildingSpec.FrontZMin + 0.65f;
            float outerBayStart = 2.55f;
            float outerBayEnd = 9.35f;
            float outerBayWidth = outerBayEnd - outerBayStart;
            float outerBayCenter = (outerBayStart + outerBayEnd) * 0.5f;

            for (int f = 2; f <= 4; f++)
            {
                float fy = BuildingSpec.FloorY(f);
                MeshHelper.CreateBox($"FrontSpandrel_F{f}", front.transform,
                    new Vector3(0f, fy + 0.16f, frontWallZ),
                    new Vector3(BuildingSpec.BuildingWidth - 1.7f, 0.48f, 0.45f), _mats.WhiteConcrete);
            }

            // Vertical mullions separating central shaft from outer bays (Floors 2..4)
            float shaftH = BuildingSpec.FloorHeight * 3f;
            float shaftBaseY = BuildingSpec.FloorY(2);
            MeshHelper.CreateBox("FrontShaftCol_L", front.transform,
                new Vector3(-2.35f, shaftBaseY + shaftH * 0.5f, frontWallZ),
                new Vector3(0.45f, shaftH, 0.50f), _mats.WhiteConcrete);
            MeshHelper.CreateBox("FrontShaftCol_R", front.transform,
                new Vector3(2.35f, shaftBaseY + shaftH * 0.5f, frontWallZ),
                new Vector3(0.45f, shaftH, 0.50f), _mats.WhiteConcrete);

            // Central louvered shaft on Floors 2, 3, 4
            for (int f = 2; f <= 4; f++)
                BuildFrontLouverPanel(front.transform, BuildingSpec.FloorY(f), frontWallZ, 4.25f, BuildingSpec.FloorHeight - 0.42f);

            // Floor 2: solid smooth white panels on left and right outer bays (photos 0, 1, 7, 10)
            float f2Y = BuildingSpec.FloorY(2);
            MeshHelper.CreateBox("FrontF2_LeftSolid", front.transform,
                new Vector3(-outerBayCenter, f2Y + BuildingSpec.FloorHeight * 0.5f, frontWallZ + 0.12f),
                new Vector3(outerBayWidth, BuildingSpec.FloorHeight - 0.35f, 0.24f), _mats.WarmWall);
            MeshHelper.CreateBox("FrontF2_RightSolid", front.transform,
                new Vector3(outerBayCenter, f2Y + BuildingSpec.FloorHeight * 0.5f, frontWallZ + 0.12f),
                new Vector3(outerBayWidth, BuildingSpec.FloorHeight - 0.35f, 0.24f), _mats.WarmWall);

            // Floors 3 & 4: 4-pane wide glass windows on left and right outer bays
            for (int f = 3; f <= 4; f++)
            {
                float fy = BuildingSpec.FloorY(f);
                BuildMultiPaneWindow(front.transform,
                    new Vector3(-outerBayCenter, fy + BuildingSpec.FloorHeight * 0.54f, frontWallZ + 0.12f),
                    outerBayWidth, 2.55f, 4, true);
                BuildMultiPaneWindow(front.transform,
                    new Vector3(outerBayCenter, fy + BuildingSpec.FloorHeight * 0.54f, frontWallZ + 0.12f),
                    outerBayWidth, 2.55f, 4, true);

                MeshHelper.CreateBox($"FrontSill_F{f}_L", front.transform,
                    new Vector3(-outerBayCenter, fy + 0.45f, frontWallZ + 0.12f),
                    new Vector3(outerBayWidth, 0.65f, 0.22f), _mats.WhiteConcrete);
                MeshHelper.CreateBox($"FrontSill_F{f}_R", front.transform,
                    new Vector3(outerBayCenter, fy + 0.45f, frontWallZ + 0.12f),
                    new Vector3(outerBayWidth, 0.65f, 0.22f), _mats.WhiteConcrete);
            }
        }

        private void BuildFrontEntranceApproach(Transform parent)
        {
            GameObject approach = MeshHelper.CreateGroup("FrontEntranceApproach", parent);

            float frontZ = BuildingSpec.FrontZMin;
            // Top portico porch slab from top of stairs/ramp into entrance doors
            MeshHelper.CreateBox("Walkway_Top", approach.transform,
                new Vector3(0f, -0.14f, (frontZ + 2.0f) * 0.5f), new Vector3(4.6f, 0.28f, 3.8f - frontZ), _mats.TileFloor);

            for (int s = 0; s < 3; s++)
            {
                float stepY = -0.22f + s * 0.08f;
                float stepZ = frontZ - 1.0f + s * 0.42f;
                MeshHelper.CreateBox($"EntryStep_{s}", approach.transform,
                    new Vector3(1.1f, stepY, stepZ), new Vector3(2.2f, 0.16f, 0.44f), _mats.TileFloor);
            }

            MeshHelper.CreateSlopedPanel("EntryRamp", approach.transform,
                new Vector3(-1.1f, -0.14f, frontZ - 0.8f), new Vector3(2.0f, 0.12f, 2.15f),
                new Vector3(-7.6f, 0f, 0f), _mats.TileFloor);

            // Anchor entrance railings down to ground pavement (-0.27f) with concrete curbs
            MeshHelper.CreateBox("ApproachCurb_L", approach.transform,
                new Vector3(-2.35f, -0.14f, frontZ - 2.65f), new Vector3(0.18f, 0.28f, 5.7f), _mats.LightGreyConcrete);
            MeshHelper.CreateBox("ApproachCurb_R", approach.transform,
                new Vector3(2.35f, -0.14f, frontZ - 2.65f), new Vector3(0.18f, 0.28f, 5.7f), _mats.LightGreyConcrete);

            BuildBalconyRailing(approach.transform, new Vector3(-2.35f, -0.27f, frontZ - 5.5f), new Vector3(-2.35f, -0.27f, frontZ + 0.2f), 1.17f);
            BuildBalconyRailing(approach.transform, new Vector3(2.35f, -0.27f, frontZ - 5.5f), new Vector3(2.35f, -0.27f, frontZ + 0.2f), 1.17f);

            BuildOrganicHedgeRow(approach.transform, "Hedge_Left", -3.3f, frontZ - 2.1f);
            BuildOrganicHedgeRow(approach.transform, "Hedge_Right", 3.3f, frontZ - 2.1f);
        }

        private void BuildOrganicHedgeRow(Transform parent, string name, float x, float centerZ)
        {
            GameObject hedge = MeshHelper.CreateGroup(name, parent, new Vector3(x, -0.27f, centerZ));
            MeshHelper.CreateBox("PlanterBorder", hedge.transform,
                new Vector3(0f, 0.12f, 0f), new Vector3(1.20f, 0.24f, 4.45f), _mats.LightGreyConcrete);

#if UNITY_EDITOR
            GameObject bushPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Art/External/Quaternius/Nature/Processed/QuaterniusBush1Visual.prefab");
#endif

            for (int i = 0; i < 6; i++)
            {
                float z = -1.65f + i * 0.66f;
                float xOff = ((i % 2 == 0) ? 0.06f : -0.06f);
                float scale = 0.68f + (i % 3) * 0.08f;

                GameObject shrub = null;
#if UNITY_EDITOR
                if (bushPrefab != null)
                {
                    shrub = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(bushPrefab, hedge.transform);
                    shrub.transform.localPosition = new Vector3(xOff, 0.24f, z);
                    shrub.transform.localRotation = Quaternion.Euler(0f, i * 57f, 0f);
                    shrub.transform.localScale = Vector3.one * scale;
                }
#endif
                if (shrub == null)
                {
                    shrub = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    shrub.transform.SetParent(hedge.transform, false);
                    shrub.transform.localPosition = new Vector3(xOff, 0.48f + (i % 2) * 0.06f, z);
                    shrub.transform.localScale = new Vector3(scale * 1.3f, scale * 1.0f, scale * 1.3f);
                    shrub.GetComponent<MeshRenderer>().sharedMaterial = i % 2 == 0 ? _mats.FoliageDark : _mats.FoliageGreen;
                }
                shrub.name = $"Shrub_{i}";
            }
        }

        private void BuildFrontLouverPanel(Transform parent, float floorY, float z, float width, float height)
        {
            GameObject group = MeshHelper.CreateGroup($"Louvers_{floorY:0}", parent);
            MeshHelper.CreateBox("LouverWindowBack", group.transform,
                new Vector3(0f, floorY + height * 0.5f + 0.15f, z + 0.28f),
                new Vector3(1.45f, 1.35f, 0.10f), _mats.ClearGlass, false);

            int slatCount = 16;
            float spacing = height / slatCount;
            for (int i = 0; i < slatCount; i++)
            {
                float y = floorY + 0.28f + i * spacing;
                MeshHelper.CreateBox($"Slat_{i}", group.transform,
                    new Vector3(0f, y, z + 0.04f),
                    new Vector3(width, 0.06f, 0.18f), _mats.AluminumMetal, false);
            }
        }

        private void BuildRearFacade(Transform parent)
        {
            GameObject rear = MeshHelper.CreateGroup("RearFacade", parent);
            float rearZ = BuildingSpec.BuildingLength - 0.35f;

            for (int f = 0; f < BuildingSpec.FloorCount; f++)
            {
                float fy = BuildingSpec.FloorY(f);
                MeshHelper.CreateBox($"RearWall_L_F{f}", rear.transform,
                    new Vector3(-5.65f, fy + BuildingSpec.FloorHeight * 0.5f, rearZ),
                    new Vector3(7.6f, BuildingSpec.FloorHeight, 0.24f), _mats.WarmWall);
                MeshHelper.CreateBox($"RearWall_R_F{f}", rear.transform,
                    new Vector3(5.65f, fy + BuildingSpec.FloorHeight * 0.5f, rearZ),
                    new Vector3(7.6f, BuildingSpec.FloorHeight, 0.24f), _mats.WarmWall);

                if (f == 0)
                {
                    MeshHelper.CreateBox("RearDoor_Solid", rear.transform,
                        new Vector3(0f, 1.15f, rearZ),
                        new Vector3(3.4f, 2.3f, 0.22f), _mats.WarmWall);
                    MeshHelper.CreateBox("RearDoor_Frame", rear.transform,
                        new Vector3(0f, 1.15f, rearZ - 0.05f),
                        new Vector3(1.5f, 2.25f, 0.14f), _mats.AluminumMetal);
                    MeshHelper.CreateBox("RearHeader_F0", rear.transform,
                        new Vector3(0f, 3.0f, rearZ),
                        new Vector3(3.4f, 1.4f, 0.24f), _mats.WarmWall);
                }
                else
                {
                    BuildMultiPaneWindow(rear.transform,
                        new Vector3(0f, fy + BuildingSpec.FloorHeight * 0.54f, rearZ),
                        3.2f, 2.1f, 3, true);
                    MeshHelper.CreateBox($"RearSill_F{f}", rear.transform,
                        new Vector3(0f, fy + 0.45f, rearZ),
                        new Vector3(3.4f, 0.90f, 0.22f), _mats.WhiteConcrete);
                }
            }
        }

        private void BuildSideFacades(Transform parent)
        {
            GameObject sides = MeshHelper.CreateGroup("SideFacades_BriseSoleil", parent);
            float hw = BuildingSpec.HalfWidth;
            float finCenterX = (BuildingSpec.OuterWindowPlaneX + hw) * 0.5f;
            float finW = hw - BuildingSpec.OuterWindowPlaneX;
            float totalLen = BuildingSpec.BuildingLength - BuildingSpec.FrontZMin;
            float totalCenterZ = (BuildingSpec.FrontZMin + BuildingSpec.BuildingLength) * 0.5f;
            float innerSpanLen = totalLen - BuildingSpec.RedFrameDepth * 2f;

            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "Left" : "Right";
                GameObject sideGroup = MeshHelper.CreateGroup($"Side_{tag}", sides.transform);

                // Raised concrete colonnade walkway plinth along ground floor (photo 9)
                // USER CORRECTION: Only the RIGHT (East / Parking) side has the exterior colonnade gallery!
                // The LEFT (West / Plaza) side has ground floor extending to OuterWindowPlaneX, so no external colonnade corridor.
                if (side > 0)
                {
                    MeshHelper.CreateBox($"ColonnadePlinth_{tag}", sideGroup.transform,
                        new Vector3(side * 8.85f, -0.14f, totalCenterZ),
                        new Vector3(2.85f, 0.26f, totalLen - 1.2f), _mats.TileFloor);
                }

                // Vertical pillars / concrete fins (from Bay 0 at Z=0 up to Bay 12 at Z=45.6m)
                for (int b = 0; b < BuildingSpec.BayCount; b++)
                {
                    float z = b * BuildingSpec.BayLength;
                    if (side > 0)
                    {
                        MeshHelper.CreateBox($"GroundCol_{b}", sideGroup.transform,
                            new Vector3(side * (hw - 0.30f), BuildingSpec.FloorHeight * 0.5f, z),
                            new Vector3(0.55f, BuildingSpec.FloorHeight, 0.55f), _mats.WhiteConcrete);
                    }
                    else
                    {
                        // Embedded column in flush West facade
                        MeshHelper.CreateBox($"GroundCol_{b}", sideGroup.transform,
                            new Vector3(-BuildingSpec.OuterWindowPlaneX, BuildingSpec.FloorHeight * 0.5f, z),
                            new Vector3(0.35f, BuildingSpec.FloorHeight, 0.35f), _mats.WhiteConcrete);
                    }

                    float upperH = BuildingSpec.FloorHeight * 4f;
                    float upperMidY = BuildingSpec.FloorY(1) + upperH * 0.5f;
                    MeshHelper.CreateBox($"UpperFin_{b}", sideGroup.transform,
                        new Vector3(side * finCenterX, upperMidY, z),
                        new Vector3(finW, upperH, 0.24f), _mats.WhiteConcrete);
                }

                // Horizontal slab overhangs on Floors 1..4 cleanly between front & rear red frames
                for (int f = 1; f <= 4; f++)
                {
                    float fy = BuildingSpec.FloorY(f);
                    MeshHelper.CreateBox($"SideSlabEdge_F{f}", sideGroup.transform,
                        new Vector3(side * finCenterX, fy, totalCenterZ),
                        new Vector3(finW + 0.04f, 0.26f, innerSpanLen), _mats.WhiteConcrete);
                }

                // Ground floor exterior facade for Left (West / Plaza) side (no exterior colonnade corridor)
                if (side < 0)
                {
                    float f0Y = BuildingSpec.FloorY(0);
                    for (int b = 0; b < BuildingSpec.BayCount; b++)
                    {
                        float bayCenterZ = (b + 0.5f) * BuildingSpec.BayLength;
                        MeshHelper.CreateBox($"Spandrel_F0_B{b}", sideGroup.transform,
                            new Vector3(side * BuildingSpec.OuterWindowPlaneX, f0Y + 0.52f, bayCenterZ),
                            new Vector3(0.20f, 0.85f, BuildingSpec.BayLength - 0.22f), _mats.WarmWall);

                        BuildMultiPaneWindow(sideGroup.transform,
                            new Vector3(side * BuildingSpec.OuterWindowPlaneX, f0Y + 2.28f, bayCenterZ),
                            BuildingSpec.BayLength - 0.24f, 2.55f, 2, false);
                    }
                }

                // Windows & recessed wall infill per bay (Floors 1..4)
                for (int f = 1; f <= 4; f++)
                {
                    float fy = BuildingSpec.FloorY(f);

                    // Front bay: between FrontZMin (-3.8m) and 0.0m
                    float frontBayCenterZ = (BuildingSpec.FrontZMin + 0f) * 0.5f;
                    float frontBayLen = BuildingSpec.BayLength;
                    if (f > 1)
                    {
                        MeshHelper.CreateBox($"Spandrel_F{f}_FrontBay", sideGroup.transform,
                            new Vector3(side * BuildingSpec.OuterWindowPlaneX, fy + 0.52f, frontBayCenterZ),
                            new Vector3(0.20f, 0.85f, frontBayLen - 0.22f), _mats.WarmWall);

                        BuildMultiPaneWindow(sideGroup.transform,
                            new Vector3(side * BuildingSpec.OuterWindowPlaneX, fy + 2.28f, frontBayCenterZ),
                            frontBayLen - 0.24f, 2.55f, 2, false);
                    }

                    for (int b = 0; b < BuildingSpec.BayCount; b++)
                    {
                        float bayCenterZ = (b + 0.5f) * BuildingSpec.BayLength;
                        if (f == 1 && b == 0) continue;

                        if (f == 4 && b == 0)
                        {
                            MeshHelper.CreateBox("Bay0_Solid_F4", sideGroup.transform,
                                new Vector3(side * BuildingSpec.OuterWindowPlaneX, fy + BuildingSpec.FloorHeight * 0.5f, bayCenterZ),
                                new Vector3(0.20f, BuildingSpec.FloorHeight - 0.26f, BuildingSpec.BayLength - 0.24f),
                                _mats.WarmWall);
                            continue;
                        }

                        MeshHelper.CreateBox($"Spandrel_F{f}_B{b}", sideGroup.transform,
                            new Vector3(side * BuildingSpec.OuterWindowPlaneX, fy + 0.52f, bayCenterZ),
                            new Vector3(0.20f, 0.85f, BuildingSpec.BayLength - 0.22f), _mats.WarmWall);

                        BuildMultiPaneWindow(sideGroup.transform,
                            new Vector3(side * BuildingSpec.OuterWindowPlaneX, fy + 2.28f, bayCenterZ),
                            BuildingSpec.BayLength - 0.24f, 2.55f, 2, false);

                        if ((f == 1 || f == 2 || f == 3) && (b == 3 || b == 6 || b == 9))
                        {
                            BuildAcUnit(sideGroup.transform,
                                new Vector3(side * (BuildingSpec.OuterWindowPlaneX + 0.28f), fy + 0.55f, bayCenterZ - 0.6f),
                                side > 0 ? 90f : -90f);
                        }
                    }
                }
            }
        }

        private void BuildRoofAndTowers(Transform parent)
        {
            GameObject roof = MeshHelper.CreateGroup("RoofAndTowers", parent);
            float baseRoofY = BuildingSpec.RoofEaveY;
            float halfW = BuildingSpec.HalfWidth - 0.70f;
            float len = BuildingSpec.BuildingLength - BuildingSpec.FrontZMin - 1.5f;
            float centerZ = (BuildingSpec.FrontZMin + BuildingSpec.BuildingLength) * 0.5f;

            float slopeAngle = 11.5f;
            float slopeWidth = halfW / Mathf.Cos(slopeAngle * Mathf.Deg2Rad) + 0.2f;
            float panelCenterY = baseRoofY + 0.90f;

            MeshHelper.CreateSlopedPanel("Roof_LeftSlope", roof.transform,
                new Vector3(-halfW * 0.5f, panelCenterY, centerZ),
                new Vector3(slopeWidth, 0.14f, len),
                new Vector3(0f, 0f, slopeAngle), _mats.CorrugatedRoof);

            MeshHelper.CreateSlopedPanel("Roof_RightSlope", roof.transform,
                new Vector3(halfW * 0.5f, panelCenterY, centerZ),
                new Vector3(slopeWidth, 0.14f, len),
                new Vector3(0f, 0f, -slopeAngle), _mats.CorrugatedRoof);

            // Ridge cap along center of roof
            MeshHelper.CreateBox("RoofRidgeCap", roof.transform,
                new Vector3(0f, baseRoofY + 1.88f, centerZ),
                new Vector3(0.45f, 0.14f, len), _mats.AluminumMetal, false);

            // Close front & rear parapet gable gaps behind the coral-red beams (photo 7)
            MeshHelper.CreateBox("FrontGableInfill", roof.transform,
                new Vector3(0f, baseRoofY + 0.55f, BuildingSpec.FrontZMin + BuildingSpec.RedFrameDepth + 0.15f),
                new Vector3(BuildingSpec.BuildingWidth - 1.4f, 1.4f, 0.30f), _mats.WhiteConcrete);
            MeshHelper.CreateBox("RearGableInfill", roof.transform,
                new Vector3(0f, baseRoofY + 0.55f, BuildingSpec.BuildingLength - BuildingSpec.RedFrameDepth - 0.15f),
                new Vector3(BuildingSpec.BuildingWidth - 1.4f, 1.4f, 0.30f), _mats.WhiteConcrete);

            // Concrete rooftop elevator machine room (photo 7) over elevators (X = 3.45..5.60, Z = 5.80..11.30)
            BuildRoofTower(roof.transform, "Tower_ElevatorMachineRoom",
                new Vector3(4.5f, baseRoofY + 1.85f, 8.55f), new Vector3(3.4f, 3.7f, 5.5f));
            // Note: Tower_MainStairBulkhead is built functionally by CirculationBuilder over the main stairs (X < 0)
            // with an interior stairway arrival, landing, and wooden access door onto the roof.
            BuildRoofTower(roof.transform, "Tower_RearBulkhead",
                new Vector3(0f, baseRoofY + 1.35f, 45.8f), new Vector3(3.4f, 2.7f, 5.0f));
        }

        private void BuildRoofTower(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            GameObject t = MeshHelper.CreateGroup(name, parent, pos);
            MeshHelper.CreateBox("Volume", t.transform, Vector3.zero, size, _mats.WhiteConcrete);
            MeshHelper.CreateBox("Cap", t.transform, new Vector3(0f, size.y * 0.5f + 0.08f, 0f),
                new Vector3(size.x + 0.18f, 0.16f, size.z + 0.18f), _mats.PorticoGray);
            MeshHelper.CreateBox("ServiceDoor", t.transform, new Vector3(0f, -size.y * 0.2f, size.z * 0.5f + 0.02f),
                new Vector3(0.95f, 1.95f, 0.05f), _mats.DarkMetal, false);
        }

        private void BuildMultiPaneWindow(Transform parent, Vector3 center, float width, float height, int panes, bool alignAlongX)
        {
            GameObject win = MeshHelper.CreateGroup("Window", parent, center);
            Vector3 glassSize = alignAlongX ? new Vector3(width, height, 0.05f) : new Vector3(0.05f, height, width);
            MeshHelper.CreateBox("Glass", win.transform, Vector3.zero, glassSize, _mats.ClearGlass, false);

            for (int i = 0; i <= panes; i++)
            {
                float offset = -width * 0.5f + i * (width / panes);
                Vector3 pos = alignAlongX ? new Vector3(offset, 0f, 0f) : new Vector3(0f, 0f, offset);
                Vector3 size = alignAlongX ? new Vector3(0.06f, height, 0.08f) : new Vector3(0.08f, height, 0.06f);
                MeshHelper.CreateBox($"Mullion_{i}", win.transform, pos, size, _mats.AluminumMetal, false);
            }

            Vector3 hSize = alignAlongX ? new Vector3(width, 0.06f, 0.08f) : new Vector3(0.08f, 0.06f, width);
            MeshHelper.CreateBox("Transom_Top", win.transform, new Vector3(0f, height * 0.5f, 0f), hSize, _mats.AluminumMetal, false);
            MeshHelper.CreateBox("Transom_Mid", win.transform, new Vector3(0f, height * 0.16f, 0f), hSize, _mats.AluminumMetal, false);
            MeshHelper.CreateBox("Transom_Bot", win.transform, new Vector3(0f, -height * 0.5f, 0f), hSize, _mats.AluminumMetal, false);
        }

        private void BuildBalconyRailing(Transform parent, Vector3 start, Vector3 end, float height)
        {
            Vector3 delta = end - start;
            float length = delta.magnitude;
            if (length < 0.1f) return;

            Vector3 mid = (start + end) * 0.5f;
            float angleY = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;

            GameObject rail = MeshHelper.CreateGroup("BalconyRailing", parent, mid);
            rail.transform.localEulerAngles = new Vector3(0f, angleY, 0f);

            MeshHelper.CreateBox("WoodTopRail", rail.transform,
                new Vector3(0f, height, 0f), new Vector3(0.09f, 0.08f, length), _mats.WoodBrown);

            for (int r = 1; r <= 3; r++)
            {
                MeshHelper.CreateBox($"MetalBar_{r}", rail.transform,
                    new Vector3(0f, height * (r * 0.24f), 0f), new Vector3(0.03f, 0.03f, length), _mats.BalconyRailingAluminum, false);
            }

            int posts = Mathf.Max(2, Mathf.CeilToInt(length / 1.4f) + 1);
            for (int p = 0; p < posts; p++)
            {
                float z = -length * 0.5f + p * (length / (posts - 1));
                MeshHelper.CreateBox($"Post_{p}", rail.transform,
                    new Vector3(0f, height * 0.5f, z), new Vector3(0.05f, height, 0.05f), _mats.BalconyRailingAluminum, false);
            }
        }

        private void BuildAcUnit(Transform parent, Vector3 pos, float rotY)
        {
            GameObject ac = MeshHelper.CreateGroup("AC_OutdoorUnit", parent, pos);
            ac.transform.localEulerAngles = new Vector3(0f, rotY, 0f);
            MeshHelper.CreateBox("Body", ac.transform, Vector3.zero, new Vector3(0.82f, 0.55f, 0.30f), _mats.WarmWall, false);
            MeshHelper.CreateCylinder("FanGrille", ac.transform, new Vector3(-0.14f, 0f, -0.15f),
                new Vector3(0.38f, 0.02f, 0.38f), _mats.CharcoalGray, false).transform.localEulerAngles = new Vector3(90f, 0f, 0f);
        }

        private void BuildFlag(Transform parent, Vector3 basePos)
        {
            MeshHelper.CreateTriBandFlag("BolivianFlag", parent, basePos,
                _mats.AluminumMetal, _mats.BolivianRed, _mats.BolivianYellow, _mats.BolivianGreen, ceremonialStand: false);
        }
    }
}
