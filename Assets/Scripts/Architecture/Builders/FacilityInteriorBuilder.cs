using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Specialized builder responsible for common building facilities and amenities:
    /// Restroom wings (damas/varones with granite vanities, urinals, and cubicles),
    /// Student Service Counter (with queue management TV), Snack Kiosk (with coolers and shelves),
    /// corridor water fountains, fire hose cabinets, and student waiting benches.
    /// </summary>
    public sealed class FacilityInteriorBuilder
    {
        private readonly MaterialLibrary _mats;
        private readonly float _clearHeight = BuildingSpec.FloorHeight - BuildingSpec.SlabThickness;

        public FacilityInteriorBuilder(MaterialLibrary mats)
        {
            _mats = mats;
        }

        public void BuildRearBathrooms(Transform parent, int floor, float fy, float wallLimitX, RoomInteriorBuilder roomBuilder)
        {
            float z0 = BuildingSpec.RearZoneStartZ;
            float z1 = BuildingSpec.RearZoneEndZ - 0.4f;

            // Left = Men's restroom (with urinals), Right = Women's restroom (no urinals); no signs on doors
            BuildBathroomWing(parent, $"Bathroom_Left_F{floor}", fy, -wallLimitX, -BuildingSpec.CorridorHalfWidth, z0, z1, true, true);

            if (floor <= 3)
            {
                BuildBathroomWing(parent, $"Bathroom_Right_F{floor}", fy, BuildingSpec.CorridorHalfWidth, wallLimitX, z0, z1, false, false);
            }
            else
            {
                roomBuilder.BuildServerRoomWing(parent, fy, BuildingSpec.CorridorHalfWidth, wallLimitX, z0, z1);
            }
        }

        public void BuildBathroomWing(Transform parent, string name, float fy, float minX, float maxX, float z0, float z1, bool leftSide, bool isMens)
        {
            GameObject bath = MeshHelper.CreateGroup(name, parent);
            float dir = leftSide ? -1f : 1f;
            float wallX = leftSide ? -BuildingSpec.CorridorHalfWidth : BuildingSpec.CorridorHalfWidth;
            float doorZ = z0 + 1.25f;
            float doorHalfW = 0.55f;
            float wingW = Mathf.Abs(maxX - minX);
            float wingMidX = (minX + maxX) * 0.5f;

            // 1. Full perimeter ceramic wall tiling (white square ceramic tile from floor to ceiling, photos 22, 23)
            // Front partition wall against adjacent classroom (Z = z0)
            MeshHelper.CreateBox("BathFrontWall", bath.transform,
                new Vector3(wingMidX, fy + _clearHeight * 0.5f, z0 + 0.02f),
                new Vector3(wingW, _clearHeight, 0.04f), _mats.BathroomTile);

            // Rear exterior wall lining (Z = z1) framed around exterior jalousie window (photo 22)
            float winCenterX = wingMidX;
            float winW = 1.60f;
            float winH = 1.40f;
            float winBotY = fy + 1.35f;
            float winTopY = winBotY + winH; // fy + 2.75f
            float winCenterY = (winBotY + winTopY) * 0.5f;

            // Wall below window
            MeshHelper.CreateBox("BathRearWall_Bottom", bath.transform,
                new Vector3(wingMidX, fy + 1.35f * 0.5f, z1 - 0.10f),
                new Vector3(wingW, 1.35f, 0.04f), _mats.BathroomTile);
            // Wall above window (header)
            MeshHelper.CreateBox("BathRearWall_Top", bath.transform,
                new Vector3(wingMidX, winTopY + (_clearHeight - 2.75f) * 0.5f, z1 - 0.10f),
                new Vector3(wingW, _clearHeight - 2.75f, 0.04f), _mats.BathroomTile);
            // Left jamb
            float leftJambW = Mathf.Abs((winCenterX - winW * 0.5f) - minX);
            MeshHelper.CreateBox("BathRearWall_Left", bath.transform,
                new Vector3(minX + leftJambW * 0.5f, winCenterY, z1 - 0.10f),
                new Vector3(leftJambW, winH, 0.04f), _mats.BathroomTile);
            // Right jamb
            float rightJambW = Mathf.Abs(maxX - (winCenterX + winW * 0.5f));
            MeshHelper.CreateBox("BathRearWall_Right", bath.transform,
                new Vector3(maxX - rightJambW * 0.5f, winCenterY, z1 - 0.10f),
                new Vector3(rightJambW, winH, 0.04f), _mats.BathroomTile);

            // Exterior jalousie window at rear wall letting daylight into restroom (photo 22)
            MeshHelper.CreateBox("BathJalousieWindow", bath.transform,
                new Vector3(winCenterX, winCenterY, z1 - 0.11f),
                new Vector3(winW, winH, 0.03f), _mats.ClearGlass, false);
            MeshHelper.CreateBox("BathJalousieFrame", bath.transform,
                new Vector3(winCenterX, winCenterY, z1 - 0.10f),
                new Vector3(winW + 0.08f, winH + 0.08f, 0.05f), _mats.AluminumMetal, false);
            for (int l = 0; l < 4; l++)
            {
                MeshHelper.CreateBox($"BathJalousieLouver_{l}", bath.transform,
                    new Vector3(winCenterX, winBotY + 0.18f + l * 0.32f, z1 - 0.105f),
                    new Vector3(winW - 0.02f, 0.04f, 0.04f), _mats.AluminumMetal, false);
            }

            // Outer building side wall lining
            float outerWallX = leftSide ? minX + 0.02f : maxX - 0.02f;
            MeshHelper.CreateBox("BathOuterWall", bath.transform,
                new Vector3(outerWallX, fy + _clearHeight * 0.5f, (z0 + z1) * 0.5f),
                new Vector3(0.04f, _clearHeight, z1 - z0), _mats.BathroomTile);

            // Complete corridor-side tiled wall (pre-door, header, post-door) so door sits flush in frame
            MeshHelper.CreateBox("BathWallPre", bath.transform,
                new Vector3(wallX, fy + _clearHeight * 0.5f, (z0 + (doorZ - doorHalfW)) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, _clearHeight, (doorZ - doorHalfW) - z0), _mats.BathroomTile);
            MeshHelper.CreateBox("BathDoorHeader", bath.transform,
                new Vector3(wallX, fy + 2.85f, doorZ),
                new Vector3(BuildingSpec.WallThickness, _clearHeight - 2.25f, doorHalfW * 2f), _mats.BathroomTile);
            MeshHelper.CreateBox("BathCorrWall", bath.transform,
                new Vector3(wallX, fy + _clearHeight * 0.5f, ((doorZ + doorHalfW) + z1) * 0.5f),
                new Vector3(BuildingSpec.WallThickness, _clearHeight, z1 - (doorZ + doorHalfW)), _mats.BathroomTile);

            // Flush interior-swinging door (no corridor sign; men's vs women's distinguished by urinals)
            GameObject pivot = MeshHelper.CreateGroup("BathDoorPivot", bath.transform, new Vector3(wallX, fy, doorZ - doorHalfW));
            pivot.AddComponent<DoorHingeAnchor>().openAngle = (dir < 0 ? 85f : -85f);
            MeshHelper.CreateBox("BathDoor", pivot.transform,
                new Vector3(0f, 1.10f, doorHalfW), new Vector3(0.06f, 2.20f, doorHalfW * 2f), _mats.DarkWoodDoor);

            // Sanitary baseboard tile along perimeter (0.10m height)
            MeshHelper.CreateBox("SanitaryBaseboard_Outer", bath.transform,
                new Vector3(outerWallX + dir * 0.02f, fy + 0.05f, (z0 + z1) * 0.5f),
                new Vector3(0.02f, 0.10f, z1 - z0), _mats.TileFloor, false);
            MeshHelper.CreateBox("SanitaryBaseboard_Rear", bath.transform,
                new Vector3(wingMidX, fy + 0.05f, z1 - 0.11f),
                new Vector3(wingW, 0.10f, 0.02f), _mats.TileFloor, false);

            // 2. Suspended Modular Drop Ceiling & Recessed Troffer Lights (Photos 22, 23)
            float dropCeilingY = fy + 2.85f;
            MeshHelper.CreateBox("BathDropCeiling", bath.transform,
                new Vector3(wingMidX, dropCeilingY, (z0 + z1) * 0.5f),
                new Vector3(wingW - 0.04f, 0.03f, (z1 - z0) - 0.12f), _mats.CeilingWhite, false);

            // 3. Floating Polished Speckled Granite Vanity Counter along corridor wall (Photo 22)
            float innerCorridorWallX = wallX + dir * (BuildingSpec.WallThickness * 0.5f);
            float counterDepth = 0.66f;
            float sinkX = innerCorridorWallX + dir * (counterDepth * 0.5f);
            float sinkZ = z0 + 3.45f;
            float counterLen = 2.90f;
            float counterTopY = fy + 0.84f;

            // Granite backsplash along tiled corridor wall behind counter (Photo 22)
            MeshHelper.CreateBox("GraniteVanityBacksplash", bath.transform,
                new Vector3(innerCorridorWallX + dir * 0.015f, counterTopY + 0.06f, sinkZ),
                new Vector3(0.03f, 0.12f, counterLen), _mats.GraniteSpeckled, false);

            // Master collider box for FicctSanityTest detection
            var counterColliderObj = MeshHelper.CreateBox("GraniteVanityCounter", bath.transform,
                new Vector3(sinkX, counterTopY, sinkZ),
                new Vector3(counterDepth, 0.06f, counterLen), _mats.GraniteSpeckled, true);
            // Hide the solid master renderer so the cutout geometry below is visible without z-fighting
            var counterRend = counterColliderObj.GetComponent<MeshRenderer>();
            if (counterRend != null) counterRend.enabled = false;

            // Countertop segmented slabs creating cutouts for 3 undermount basins (Photo 22)
            // Rear faucet deck strip along wall (runs full counter length)
            MeshHelper.CreateBox("GraniteCounter_Deck", bath.transform,
                new Vector3(innerCorridorWallX + dir * 0.07f, counterTopY, sinkZ),
                new Vector3(0.14f, 0.06f, counterLen), _mats.GraniteSpeckled, false);

            // Front edge deck strip (runs full counter length)
            MeshHelper.CreateBox("GraniteCounter_FrontEdge", bath.transform,
                new Vector3(innerCorridorWallX + dir * (counterDepth - 0.06f), counterTopY, sinkZ),
                new Vector3(0.12f, 0.06f, counterLen), _mats.GraniteSpeckled, false);

            // Granite bridges and end slabs between the 3 undermount basin cutouts
            float bz0 = sinkZ - 0.88f;
            float bz1 = sinkZ;
            float bz2 = sinkZ + 0.88f;
            float cutoutHalfZ = 0.26f;
            float midBridgeWidth = counterDepth - 0.26f; // 0.40m between front and back strips

            // Front end slab
            float frontEndLen = (bz0 - cutoutHalfZ) - (sinkZ - counterLen * 0.5f);
            MeshHelper.CreateBox("GraniteCounter_EndFront", bath.transform,
                new Vector3(sinkX, counterTopY, sinkZ - counterLen * 0.5f + frontEndLen * 0.5f),
                new Vector3(midBridgeWidth, 0.06f, frontEndLen), _mats.GraniteSpeckled, false);

            // Bridge between basin 0 and basin 1
            MeshHelper.CreateBox("GraniteCounter_Bridge01", bath.transform,
                new Vector3(sinkX, counterTopY, (bz0 + bz1) * 0.5f),
                new Vector3(midBridgeWidth, 0.06f, (bz1 - cutoutHalfZ) - (bz0 + cutoutHalfZ)), _mats.GraniteSpeckled, false);

            // Bridge between basin 1 and basin 2
            MeshHelper.CreateBox("GraniteCounter_Bridge12", bath.transform,
                new Vector3(sinkX, counterTopY, (bz1 + bz2) * 0.5f),
                new Vector3(midBridgeWidth, 0.06f, (bz2 - cutoutHalfZ) - (bz1 + cutoutHalfZ)), _mats.GraniteSpeckled, false);

            // Rear end slab
            float rearEndLen = (sinkZ + counterLen * 0.5f) - (bz2 + cutoutHalfZ);
            MeshHelper.CreateBox("GraniteCounter_EndRear", bath.transform,
                new Vector3(sinkX, counterTopY, sinkZ + counterLen * 0.5f - rearEndLen * 0.5f),
                new Vector3(midBridgeWidth, 0.06f, rearEndLen), _mats.GraniteSpeckled, false);

            // Substantial front stone apron / fascia drop (Photo 22: heavy monolithic profile)
            MeshHelper.CreateBox("GraniteVanityFascia", bath.transform,
                new Vector3(innerCorridorWallX + dir * (counterDepth - 0.02f), counterTopY - 0.06f, sinkZ),
                new Vector3(0.04f, 0.12f, counterLen), _mats.GraniteSpeckled, false);

            // End stone returns
            MeshHelper.CreateBox("GraniteVanityReturn_Front", bath.transform,
                new Vector3(sinkX, counterTopY - 0.06f, sinkZ - counterLen * 0.5f + 0.02f),
                new Vector3(counterDepth, 0.12f, 0.04f), _mats.GraniteSpeckled, false);
            MeshHelper.CreateBox("GraniteVanityReturn_Back", bath.transform,
                new Vector3(sinkX, counterTopY - 0.06f, sinkZ + counterLen * 0.5f - 0.02f),
                new Vector3(counterDepth, 0.12f, 0.04f), _mats.GraniteSpeckled, false);

            // Under-counter cantilever steel support brackets
            for (int k = 0; k < 3; k++)
            {
                float bzk = sinkZ - counterLen * 0.5f + 0.35f + k * ((counterLen - 0.70f) * 0.5f);
                MeshHelper.CreateBox($"VanityBracket_{k}", bath.transform,
                    new Vector3(innerCorridorWallX + dir * (counterDepth * 0.45f), counterTopY - 0.14f, bzk),
                    new Vector3(counterDepth * 0.85f, 0.04f, 0.04f), _mats.DarkMetal, false);
            }

            // 3 Undermount White Vitreous China Oval Basins with Chrome Goosenecks & Mirrors (Photo 22)
            for (int b = 0; b < 3; b++)
            {
                float bz = sinkZ - 0.88f + b * 0.88f;

                // Oval basin porcelain rim seated flush into underside of granite countertop cutout
                MeshHelper.CreateCylinder($"PorcelainBasin_{b}", bath.transform,
                    new Vector3(sinkX, counterTopY - 0.035f, bz),
                    new Vector3(0.40f, 0.015f, 0.50f), _mats.CeramicWhite, false);

                // Recessed oval inner bowl cavity (vitreous china white, smoothly contoured)
                MeshHelper.CreateCylinder($"BasinCavity_{b}", bath.transform,
                    new Vector3(sinkX, counterTopY - 0.08f, bz),
                    new Vector3(0.36f, 0.07f, 0.44f), _mats.CeramicWhite, false);

                // Chrome pop-up drain strainer in bowl center
                MeshHelper.CreateCylinder($"BasinDrain_{b}", bath.transform,
                    new Vector3(sinkX, counterTopY - 0.115f, bz),
                    new Vector3(0.08f, 0.012f, 0.08f), _mats.ChromeMetal, false);

                // Modern chrome gooseneck lever faucet mounted on granite deck behind bowl
                float faucetX = innerCorridorWallX + dir * 0.08f;
                MeshHelper.CreateCylinder($"Faucet_{b}", bath.transform,
                    new Vector3(faucetX, counterTopY + 0.04f, bz),
                    new Vector3(0.04f, 0.04f, 0.04f), _mats.ChromeMetal, false);
                MeshHelper.CreateCylinder($"FaucetStem_{b}", bath.transform,
                    new Vector3(faucetX, counterTopY + 0.10f, bz),
                    new Vector3(0.026f, 0.08f, 0.026f), _mats.ChromeMetal, false);
                MeshHelper.CreateBox($"FaucetSpout_{b}", bath.transform,
                    new Vector3(faucetX + dir * 0.07f, counterTopY + 0.15f, bz),
                    new Vector3(0.14f, 0.022f, 0.026f), _mats.ChromeMetal, false);
                MeshHelper.CreateCylinder($"FaucetNozzle_{b}", bath.transform,
                    new Vector3(faucetX + dir * 0.13f, counterTopY + 0.125f, bz),
                    new Vector3(0.022f, 0.035f, 0.022f), _mats.ChromeMetal, false);
                MeshHelper.CreateBox($"FaucetLever_{b}", bath.transform,
                    new Vector3(faucetX - dir * 0.015f, counterTopY + 0.165f, bz),
                    new Vector3(0.06f, 0.012f, 0.022f), _mats.ChromeMetal, false);

                // Exposed under-counter plumbing (Photo 22): White vertical tailpiece, curved P-trap siphon & wall connection
                MeshHelper.CreateCylinder($"DrainPipe_{b}", bath.transform,
                    new Vector3(sinkX, counterTopY - 0.20f, bz),
                    new Vector3(0.038f, 0.10f, 0.038f), _mats.CeramicWhite, false);
                // P-trap siphon curve hanging visibly below granite apron (apron ends at counterTopY - 0.12f)
                MeshHelper.CreateCylinder($"DrainTrap_{b}", bath.transform,
                    new Vector3(sinkX, counterTopY - 0.28f, bz),
                    new Vector3(0.075f, 0.06f, 0.075f), _mats.CeramicWhite, false);
                // Horizontal exit pipe going into tiled wall with chrome escutcheon
                MeshHelper.CreateBox($"DrainWallPipe_{b}", bath.transform,
                    new Vector3((sinkX + innerCorridorWallX) * 0.5f, counterTopY - 0.26f, bz),
                    new Vector3(Mathf.Abs(sinkX - innerCorridorWallX), 0.035f, 0.035f), _mats.CeramicWhite, false);
                MeshHelper.CreateCylinder($"DrainWallEscutcheon_{b}", bath.transform,
                    new Vector3(innerCorridorWallX + dir * 0.02f, counterTopY - 0.26f, bz),
                    new Vector3(0.08f, 0.015f, 0.08f), _mats.ChromeMetal, false);

                // Individual tall vertical rectangular mirror aligned with washbasin (Photo 22)
                float mirrorCenterY = fy + 1.62f;
                MeshHelper.CreateBox($"MirrorFrame_{b}", bath.transform,
                    new Vector3(innerCorridorWallX + dir * 0.015f, mirrorCenterY, bz),
                    new Vector3(0.024f, 1.18f, 0.72f), _mats.AluminumMetal, false);
                MeshHelper.CreateBox($"VanityMirror_{b}", bath.transform,
                    new Vector3(innerCorridorWallX + dir * 0.018f, mirrorCenterY, bz),
                    new Vector3(0.014f, 1.14f, 0.68f), _mats.Mirror, false);
            }

            // Floor drain strainer grate in circulation aisle (Photo 22)
            MeshHelper.CreateBox("FloorDrain", bath.transform,
                new Vector3(sinkX + dir * 0.85f, fy + 0.005f, sinkZ + 0.80f),
                new Vector3(0.24f, 0.01f, 0.24f), _mats.DarkMetal, false);

            // Sunlight floor illumination patch streaming from rear window (Photo 22)
            MeshHelper.CreateBox("SunlightPatch", bath.transform,
                new Vector3(sinkX + dir * 0.90f, fy + 0.003f, sinkZ + 1.80f),
                new Vector3(1.20f, 0.002f, 1.40f), _mats.FluorescentGlow, false);

            // Local reflection probe so vanity mirrors reflect the tiled bathroom interior
            GameObject probeGo = new GameObject("BathroomReflectionProbe");
            probeGo.transform.SetParent(bath.transform, false);
            probeGo.transform.localPosition = new Vector3(innerCorridorWallX + dir * 1.50f, fy + 1.55f, sinkZ);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
            probe.resolution = 128;
            probe.boxProjection = true;
            probe.size = new Vector3(4.5f, 3.6f, 5.5f);
            probe.intensity = 1.0f;

            // 4. Wall-Mounted Ceramic Urinals past vanity counter along same tiled wall (Men's left wing only, Photo 22)
            if (isMens)
            {
                float urinalX = innerCorridorWallX + dir * 0.20f;
                float divX = innerCorridorWallX + dir * 0.22f;
                for (int u = 0; u < 3; u++)
                {
                    float uz = sinkZ + counterLen * 0.5f + 0.55f + u * 0.78f;

                    // Urinal porcelain backplate
                    MeshHelper.CreateBox($"UrinalBack_{u}", bath.transform,
                        new Vector3(innerCorridorWallX + dir * 0.03f, fy + 0.80f, uz),
                        new Vector3(0.04f, 0.72f, 0.38f), _mats.CeramicWhite, false);

                    // Urinal main contoured catchment basin (with BoxCollider for tests)
                    MeshHelper.CreateBox($"UrinalBody_{u}", bath.transform,
                        new Vector3(urinalX, fy + 0.65f, uz),
                        new Vector3(0.30f, 0.46f, 0.36f), _mats.CeramicWhite, true);

                    // Inner bowl cavity
                    MeshHelper.CreateBox($"UrinalCavity_{u}", bath.transform,
                        new Vector3(urinalX, fy + 0.68f, uz),
                        new Vector3(0.24f, 0.38f, 0.28f), _mats.CeramicWhite, false);
                    MeshHelper.CreateCylinder($"UrinalDrain_{u}", bath.transform,
                        new Vector3(urinalX, fy + 0.48f, uz),
                        new Vector3(0.06f, 0.015f, 0.06f), _mats.DarkMetal, false);

                    // Top chrome flushometer valve: pipe, valve body, actuator lever
                    MeshHelper.CreateCylinder($"UrinalPipe_{u}", bath.transform,
                        new Vector3(innerCorridorWallX + dir * 0.12f, fy + 1.15f, uz),
                        new Vector3(0.024f, 0.26f, 0.024f), _mats.ChromeMetal, false);
                    MeshHelper.CreateCylinder($"UrinalValve_{u}", bath.transform,
                        new Vector3(innerCorridorWallX + dir * 0.12f, fy + 1.25f, uz),
                        new Vector3(0.06f, 0.08f, 0.06f), _mats.ChromeMetal, false);
                    MeshHelper.CreateBox($"UrinalHandle_{u}", bath.transform,
                        new Vector3(innerCorridorWallX + dir * 0.08f, fy + 1.25f, uz),
                        new Vector3(0.08f, 0.018f, 0.018f), _mats.ChromeMetal, false);

                    // Ceramic privacy dividers flanking urinals (Photo 22)
                    MeshHelper.CreateBox($"UrinalDiv_{u}", bath.transform,
                        new Vector3(divX, fy + 0.86f, uz + 0.39f),
                        new Vector3(0.42f, 0.88f, 0.035f), _mats.CeramicWhite, true);
                    // Stainless steel wall mounting standoff brackets
                    MeshHelper.CreateCylinder($"UrinalDivBracketA_{u}", bath.transform,
                        new Vector3(innerCorridorWallX + dir * 0.03f, fy + 0.65f, uz + 0.39f),
                        new Vector3(0.03f, 0.06f, 0.03f), _mats.ChromeMetal, false);
                    MeshHelper.CreateCylinder($"UrinalDivBracketB_{u}", bath.transform,
                        new Vector3(innerCorridorWallX + dir * 0.03f, fy + 1.05f, uz + 0.39f),
                        new Vector3(0.03f, 0.06f, 0.03f), _mats.ChromeMetal, false);
                }

                // Initial ceramic privacy divider before first urinal
                MeshHelper.CreateBox("UrinalDiv_Front", bath.transform,
                    new Vector3(divX, fy + 0.86f, sinkZ + counterLen * 0.5f + 0.16f),
                    new Vector3(0.42f, 0.88f, 0.035f), _mats.CeramicWhite, true);
            }

            // 5. Elevated White Toilet Cubicles with Aluminum Framing, Headrail & Sanitary Fixtures (Photos 23, 26)
            float innerOuterWallX = leftSide ? minX + 0.04f : maxX - 0.04f;
            float cubInDir = leftSide ? 1.0f : -1.0f;
            int cubicleCount = isMens ? 3 : 5;
            float cubicleSpacing = isMens ? 1.25f : 0.95f;
            float cubicleDepth = isMens ? 1.45f : 1.40f;
            float outerX = innerOuterWallX + cubInDir * (cubicleDepth * 0.5f);
            float doorX = innerOuterWallX + cubInDir * cubicleDepth;
            float zStart = z0 + 1.60f;
            float footClearance = 0.15f; // 15cm floor clearance as seen in Photo 23
            float panelHeight = 1.90f;
            float headrailY = fy + footClearance + panelHeight;

            // Continuous top aluminum stabilizing headrail connecting all cubicle tops (Photo 23)
            float totalCubicleRun = cubicleCount * cubicleSpacing;
            MeshHelper.CreateBox("CubicleHeadrail", bath.transform,
                new Vector3(doorX, headrailY, zStart + totalCubicleRun * 0.5f),
                new Vector3(0.06f, 0.06f, totalCubicleRun + 0.08f), _mats.AluminumMetal, false);

            for (int c = 0; c < cubicleCount; c++)
            {
                float cz0 = zStart + c * cubicleSpacing;
                float cz1 = cz0 + cubicleSpacing;
                float czMid = (cz0 + cz1) * 0.5f;

                // Partition dividing panel (elevated 0.15m off floor, photo 23)
                MeshHelper.CreateBox($"CubicleDiv_{c}", bath.transform,
                    new Vector3(outerX, fy + footClearance + panelHeight * 0.5f, cz1),
                    new Vector3(cubicleDepth, panelHeight, 0.035f), _mats.Whiteboard, true);

                // Aluminum edge channel trims on divider panel
                MeshHelper.CreateBox($"CubicleDivTrimTop_{c}", bath.transform,
                    new Vector3(outerX, fy + footClearance + panelHeight, cz1),
                    new Vector3(cubicleDepth, 0.025f, 0.045f), _mats.AluminumMetal, false);
                MeshHelper.CreateBox($"CubicleDivTrimBot_{c}", bath.transform,
                    new Vector3(outerX, fy + footClearance, cz1),
                    new Vector3(cubicleDepth, 0.025f, 0.045f), _mats.AluminumMetal, false);

                // Elevated stainless steel support post leg (Photo 23)
                MeshHelper.CreateCylinder($"CubicleLeg_{c}", bath.transform,
                    new Vector3(doorX, fy + footClearance * 0.5f, cz1),
                    new Vector3(0.045f, footClearance, 0.045f), _mats.ChromeMetal, false);
                MeshHelper.CreateCylinder($"CubicleFootCollar_{c}", bath.transform,
                    new Vector3(doorX, fy + 0.025f, cz1),
                    new Vector3(0.08f, 0.035f, 0.08f), _mats.AluminumMetal, false);

                // Full-height vertical aluminum pilaster post
                MeshHelper.CreateBox($"CubiclePost_{c}", bath.transform,
                    new Vector3(doorX, fy + (footClearance + panelHeight) * 0.5f, cz1),
                    new Vector3(0.06f, footClearance + panelHeight, 0.06f), _mats.AluminumMetal, false);

                // Swinging cubicle door with aluminum trim, mid-rail divide & occupancy latch (Photo 23)
                float doorW = cubicleSpacing - 0.08f;
                bool isOpen = (c == 0); // Leave first cubicle open to reveal interior (Photo 23, 26)

                if (isOpen)
                {
                    // Ajar door hinged at cz1 post swinging inside cubicle at 72 degrees (Photos 23, 26)
                    float openAngle = leftSide ? 72f : -72f;
                    GameObject doorPivot = MeshHelper.CreateGroup($"CubicleDoorPivot_{c}", bath.transform,
                        new Vector3(doorX, fy + footClearance, cz1 - 0.04f));
                    doorPivot.transform.localRotation = Quaternion.Euler(0f, openAngle, 0f);

                    MeshHelper.CreateBox($"CubicleDoor_{c}", doorPivot.transform,
                        new Vector3(0f, panelHeight * 0.5f, -doorW * 0.5f),
                        new Vector3(0.035f, panelHeight - 0.05f, doorW), _mats.Whiteboard, true);
                    // Aluminum perimeter channel
                    MeshHelper.CreateBox($"CubicleDoorFrame_{c}", doorPivot.transform,
                        new Vector3(0f, panelHeight * 0.5f, -doorW * 0.5f),
                        new Vector3(0.04f, panelHeight, doorW + 0.02f), _mats.AluminumMetal, false);
                    // Horizontal mid-rail aluminum accent (Photos 23, 26)
                    MeshHelper.CreateBox($"CubicleDoorMidRail_{c}", doorPivot.transform,
                        new Vector3(0f, panelHeight * 0.50f, -doorW * 0.5f),
                        new Vector3(0.045f, 0.03f, doorW), _mats.AluminumMetal, false);
                    // Turn-latch knob handle
                    MeshHelper.CreateCylinder($"CubicleDoorLatch_{c}", doorPivot.transform,
                        new Vector3(0f, panelHeight * 0.50f, -doorW + 0.06f),
                        new Vector3(0.05f, 0.06f, 0.05f), _mats.ChromeMetal, false);
                }
                else
                {
                    // Closed cubicle door
                    MeshHelper.CreateBox($"CubicleDoor_{c}", bath.transform,
                        new Vector3(doorX, fy + footClearance + (panelHeight - 0.05f) * 0.5f, czMid),
                        new Vector3(0.035f, panelHeight - 0.05f, doorW), _mats.Whiteboard, true);
                    // Aluminum perimeter channel
                    MeshHelper.CreateBox($"CubicleDoorFrame_{c}", bath.transform,
                        new Vector3(doorX, fy + footClearance + panelHeight * 0.5f, czMid),
                        new Vector3(0.04f, panelHeight, doorW + 0.02f), _mats.AluminumMetal, false);
                    // Horizontal mid-rail accent (Photo 23)
                    MeshHelper.CreateBox($"CubicleDoorMidRail_{c}", bath.transform,
                        new Vector3(doorX, fy + footClearance + panelHeight * 0.50f, czMid),
                        new Vector3(0.045f, 0.03f, doorW), _mats.AluminumMetal, false);
                    // Exterior occupancy indicator latch (Photo 23: circular status disc & handle)
                    MeshHelper.CreateCylinder($"CubicleDoorLatch_{c}", bath.transform,
                        new Vector3(doorX + cubInDir * 0.025f, fy + footClearance + panelHeight * 0.50f, cz1 - 0.10f),
                        new Vector3(0.05f, 0.025f, 0.05f), _mats.ChromeMetal, false);
                }

                // Upper aluminum ventilation register above cubicle on tiled wall (Photo 23)
                MeshHelper.CreateBox($"CubicleVent_{c}", bath.transform,
                    new Vector3(innerOuterWallX + cubInDir * 0.02f, fy + 2.55f, czMid),
                    new Vector3(0.04f, 0.36f, 0.60f), _mats.AluminumMetal, false);
                for (int vl = 0; vl < 3; vl++)
                {
                    MeshHelper.CreateBox($"CubicleVentBlade_{c}_{vl}", bath.transform,
                        new Vector3(innerOuterWallX + cubInDir * 0.035f, fy + 2.45f + vl * 0.10f, czMid),
                        new Vector3(0.025f, 0.02f, 0.55f), _mats.AluminumMetal, false);
                }

                // Modern Commercial White Vitreous China Toilet Fixture & Fittings (Photo 26)
                float toiletX = innerOuterWallX + cubInDir * 0.46f;
                // Flared porcelain pedestal base foot at floor (waisted pedestal)
                MeshHelper.CreateCylinder($"ToiletPedestal_{c}", bath.transform,
                    new Vector3(toiletX, fy + 0.04f, czMid),
                    new Vector3(0.26f, 0.04f, 0.32f), _mats.CeramicWhite, false);
                // Narrow waist neck connecting foot to bowl
                MeshHelper.CreateCylinder($"ToiletWaist_{c}", bath.transform,
                    new Vector3(toiletX, fy + 0.16f, czMid),
                    new Vector3(0.18f, 0.10f, 0.22f), _mats.CeramicWhite, false);
                // Bowl flare widening upward
                MeshHelper.CreateCylinder($"ToiletBowlBase_{c}", bath.transform,
                    new Vector3(toiletX, fy + 0.28f, czMid),
                    new Vector3(0.30f, 0.08f, 0.38f), _mats.CeramicWhite, false);
                // Sculpted oval ceramic bowl rim (with BoxCollider for tests)
                MeshHelper.CreateCylinder($"ToiletBowl_{c}", bath.transform,
                    new Vector3(toiletX, fy + 0.38f, czMid),
                    new Vector3(0.36f, 0.06f, 0.48f), _mats.CeramicWhite, true);
                // Inner bowl cavity (smooth white vitreous china porcelain)
                MeshHelper.CreateCylinder($"ToiletCavity_{c}", bath.transform,
                    new Vector3(toiletX, fy + 0.36f, czMid),
                    new Vector3(0.26f, 0.04f, 0.36f), _mats.CeramicWhite, false);
                // Water surface at bottom of bowl well
                MeshHelper.CreateCylinder($"ToiletWater_{c}", bath.transform,
                    new Vector3(toiletX, fy + 0.33f, czMid),
                    new Vector3(0.20f, 0.008f, 0.26f), _mats.ClearGlass, false);
                // Dual rear hinge mounting bolt caps (white ceramic plugs)
                MeshHelper.CreateCylinder($"ToiletHingeA_{c}", bath.transform,
                    new Vector3(toiletX - cubInDir * 0.15f, fy + 0.415f, czMid - 0.08f),
                    new Vector3(0.04f, 0.015f, 0.04f), _mats.CeramicWhite, false);
                MeshHelper.CreateCylinder($"ToiletHingeB_{c}", bath.transform,
                    new Vector3(toiletX - cubInDir * 0.15f, fy + 0.415f, czMid + 0.08f),
                    new Vector3(0.04f, 0.015f, 0.04f), _mats.CeramicWhite, false);

                // Rear water supply pipe entering wall with chrome escutcheon (Photo 26)
                MeshHelper.CreateCylinder($"ToiletFlushPipe_{c}", bath.transform,
                    new Vector3(innerOuterWallX + cubInDir * 0.11f, fy + 0.36f, czMid),
                    new Vector3(0.032f, 0.11f, 0.032f), _mats.ChromeMetal, false);
                MeshHelper.CreateCylinder($"ToiletEscutcheon_{c}", bath.transform,
                    new Vector3(innerOuterWallX + cubInDir * 0.02f, fy + 0.36f, czMid),
                    new Vector3(0.08f, 0.015f, 0.08f), _mats.ChromeMetal, false);

                // Chrome dual-flush wall actuator plate on tiled back wall (Photo 26)
                MeshHelper.CreateBox($"FlushPlate_{c}", bath.transform,
                    new Vector3(innerOuterWallX + cubInDir * 0.015f, fy + 1.05f, czMid),
                    new Vector3(0.015f, 0.16f, 0.22f), _mats.ChromeMetal, false);
                MeshHelper.CreateBox($"FlushButtonA_{c}", bath.transform,
                    new Vector3(innerOuterWallX + cubInDir * 0.022f, fy + 1.05f, czMid - 0.045f),
                    new Vector3(0.012f, 0.08f, 0.06f), _mats.AluminumMetal, false);
                MeshHelper.CreateBox($"FlushButtonB_{c}", bath.transform,
                    new Vector3(innerOuterWallX + cubInDir * 0.022f, fy + 1.05f, czMid + 0.045f),
                    new Vector3(0.012f, 0.08f, 0.08f), _mats.AluminumMetal, false);

                // Stainless steel toilet paper dispenser mounted on divider panel (Photo 26)
                MeshHelper.CreateBox($"PaperDispenser_{c}", bath.transform,
                    new Vector3(toiletX, fy + 0.70f, cz1 - 0.03f),
                    new Vector3(0.14f, 0.16f, 0.08f), _mats.ChromeMetal, false);
            }

            // Initial front divider panel closing the cubicle bank at zStart
            MeshHelper.CreateBox("CubicleDiv_Front", bath.transform,
                new Vector3(outerX, fy + footClearance + panelHeight * 0.5f, zStart),
                new Vector3(cubicleDepth, panelHeight, 0.035f), _mats.Whiteboard, true);
            MeshHelper.CreateBox("CubiclePost_Front", bath.transform,
                new Vector3(doorX, fy + (footClearance + panelHeight) * 0.5f, zStart),
                new Vector3(0.06f, footClearance + panelHeight, 0.06f), _mats.AluminumMetal, false);
            MeshHelper.CreateCylinder("CubicleLeg_Front", bath.transform,
                new Vector3(doorX, fy + footClearance * 0.5f, zStart),
                new Vector3(0.045f, footClearance, 0.045f), _mats.ChromeMetal, false);

            // 6. Professional Institutional Drop-Ceiling Lighting (Photos 22, 23)
            // Recessed 60x120cm troffers along vanity aisle and cubicle aisle
            float aisleX = (doorX + sinkX) * 0.5f;
            Vector3[] trofferPositions = new Vector3[]
            {
                new Vector3(sinkX, dropCeilingY - 0.015f, sinkZ - 0.60f),
                new Vector3(sinkX, dropCeilingY - 0.015f, sinkZ + 1.50f),
                new Vector3(aisleX, dropCeilingY - 0.015f, zStart + 0.90f),
                new Vector3(aisleX, dropCeilingY - 0.015f, zStart + 3.20f)
            };

            for (int t = 0; t < trofferPositions.Length; t++)
            {
                Vector3 tpos = trofferPositions[t];
                MeshHelper.CreateBox($"TrofferFrame_{t}", bath.transform,
                    tpos, new Vector3(0.66f, 0.02f, 1.26f), _mats.AluminumMetal, false);
                MeshHelper.CreateBox($"TrofferDiffuser_{t}", bath.transform,
                    tpos - new Vector3(0f, 0.005f, 0f), new Vector3(0.60f, 0.01f, 1.20f), _mats.FluorescentGlow, false);
            }

            // Balanced neutral-white point lights providing bright, even illumination (4500K)
            AddRestroomLight(bath.transform, new Vector3(aisleX, fy + 2.05f, sinkZ - 0.40f), 1.35f, 14f);
            AddRestroomLight(bath.transform, new Vector3(aisleX, fy + 2.05f, sinkZ + 1.80f), 1.35f, 14f);
            AddRestroomLight(bath.transform, new Vector3(aisleX, fy + 1.35f, (z0 + z1) * 0.5f), 1.00f, 14f);
            AddRestroomLight(bath.transform, new Vector3(doorX + cubInDir * 0.45f, fy + 1.50f, zStart + 0.80f), 0.85f, 8f);

            // Soft daylight fill from rear louvered window
            var dayLightObj = new GameObject("RestroomDaylightFill");
            dayLightObj.transform.SetParent(bath.transform, false);
            dayLightObj.transform.localPosition = new Vector3(winCenterX, fy + 1.80f, z1 - 0.60f);
            var dayLight = dayLightObj.AddComponent<Light>();
            dayLight.type = LightType.Point;
            dayLight.color = new Color(1.0f, 0.98f, 0.90f);
            dayLight.intensity = 2.2f;
            dayLight.range = 16f;

            // Fire event zone: only the 4th-floor restroom. Gameplay is bound later by SceneGameplayBinder.
            if (name.EndsWith("_F4"))
            {
                var fireZone = new GameObject("FireZone_F4");
                fireZone.transform.SetParent(bath.transform, false);
                fireZone.transform.localPosition = new Vector3(wingMidX, fy + _clearHeight * 0.5f, (z0 + z1) * 0.5f);
                var anchor = fireZone.AddComponent<FireZoneAnchor>();
                anchor.floor = 4;
                anchor.triggerSize = new Vector3(Mathf.Max(0.5f, wingW - 0.2f), _clearHeight, Mathf.Max(0.5f, (z1 - z0) - 0.2f));
                anchor.floorOffsetY = -_clearHeight * 0.5f + 0.05f;
            }
        }

        private static void AddRestroomLight(Transform parent, Vector3 localPos, float intensity = 0.65f, float range = 10f)
        {
            var lightObj = new GameObject("RestroomCeilingLight");
            lightObj.transform.SetParent(parent, false);
            lightObj.transform.localPosition = localPos;
            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.95f, 0.97f, 1.0f); // Clean 4500K neutral white
            light.intensity = intensity;
            light.range = range;
        }

        public void BuildStudentServiceCounter(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            // Zona 04: Atención al Estudiante (Z = 13.5 .. 19.0, X = -7.45 .. 7.45).
            // Facing -Z toward open lobby & elevators (photos 30, 32, 35, 37).
            // Structural walls are built by GroundFloorPlanner (Wall_PB_FrontBoundary_Z13.5 and Wall_PB_Interior_Galeria_Divider_X_right).
            GameObject srv = MeshHelper.CreateGroup("StudentServiceCounter", parent);
            float frontZ = zStart;
            float clearH = _clearHeight;
            float wallFaceZ = frontZ - BuildingSpec.WallThickness * 0.5f;

            float winX0 = -1.60f;
            float winX1 = 3.20f;
            float winMidX = (winX0 + winX1) * 0.5f;
            float winW = winX1 - winX0;
            float doorX = 5.80f;

            // 1. Granite Service Ledge / Countertop (1.00m height, 0.50m depth protruding 0.20m toward vestíbulo)
            MeshHelper.CreateBox("CounterLedge_Granite", srv.transform,
                new Vector3(winMidX, fy + 1.00f, wallFaceZ + 0.06f),
                new Vector3(winW + 0.12f, 0.06f, 0.50f), _mats.GraniteSpeckled, true);

            // 2. Laminated Glass Service Window with Aluminum Frame, Horizontal Transom & Vertical Dividers
            // Lower service glass (h = 1.03m to 1.85m)
            MeshHelper.CreateBox("GlassWindow_Lower", srv.transform,
                new Vector3(winMidX, fy + 1.44f, frontZ),
                new Vector3(winW, 0.82f, 0.04f), _mats.ClearGlass, false);
            // Upper fixed transom glass (h = 1.85m to 2.38m)
            MeshHelper.CreateBox("GlassWindow_Upper", srv.transform,
                new Vector3(winMidX, fy + 2.12f, frontZ),
                new Vector3(winW, 0.50f, 0.04f), _mats.ClearGlass, false);

            // Perimeter and horizontal aluminum mullions
            MeshHelper.CreateBox("Mullion_Left", srv.transform,
                new Vector3(winX0 + 0.03f, fy + 1.70f, frontZ),
                new Vector3(0.06f, 1.36f, 0.08f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("Mullion_Right", srv.transform,
                new Vector3(winX1 - 0.03f, fy + 1.70f, frontZ),
                new Vector3(0.06f, 1.36f, 0.08f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("Mullion_Bottom", srv.transform,
                new Vector3(winMidX, fy + 1.03f, frontZ),
                new Vector3(winW, 0.04f, 0.08f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("Mullion_Transom", srv.transform,
                new Vector3(winMidX, fy + 1.85f, frontZ),
                new Vector3(winW, 0.05f, 0.08f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("Mullion_Top", srv.transform,
                new Vector3(winMidX, fy + 2.38f, frontZ),
                new Vector3(winW, 0.06f, 0.08f), _mats.AluminumMetal, false);

            // Vertical dividers dividing into 3 teller stations (Photos 35, 37)
            float station1X = winX0 + winW * 0.333f;
            float station2X = winX0 + winW * 0.666f;
            MeshHelper.CreateBox("Mullion_Div1", srv.transform,
                new Vector3(station1X, fy + 1.70f, frontZ),
                new Vector3(0.05f, 1.34f, 0.07f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("Mullion_Div2", srv.transform,
                new Vector3(station2X, fy + 1.70f, frontZ),
                new Vector3(0.05f, 1.34f, 0.07f), _mats.AluminumMetal, false);

            // Document pass-through cutout slots and circular intercoms at 3 stations (Photo 37)
            float[] tellerXs = { winX0 + winW * 0.166f, winX0 + winW * 0.50f, winX0 + winW * 0.833f };
            for (int t = 0; t < tellerXs.Length; t++)
            {
                float tx = tellerXs[t];
                // Pass-through slot
                MeshHelper.CreateBox($"PassSlot_{t + 1}", srv.transform,
                    new Vector3(tx, fy + 1.06f, frontZ),
                    new Vector3(0.40f, 0.07f, 0.09f), _mats.AluminumMetal, false);
                // Circular intercom speaker grille on glass
                GameObject intercom = MeshHelper.CreateCylinder($"Intercom_{t + 1}", srv.transform,
                    new Vector3(tx, fy + 1.50f, frontZ - 0.025f),
                    new Vector3(0.10f, 0.015f, 0.10f), _mats.AluminumMetal, false);
                intercom.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            }

            // 3. Blue institutional suggestions / requests mailbox on the wall to the left (photo 41)
            MeshHelper.CreateBox("SrvBlueMailbox", srv.transform,
                new Vector3(winX0 - 1.20f, fy + 1.45f, wallFaceZ - 0.05f),
                new Vector3(0.42f, 0.48f, 0.10f), _mats.RoyalBlue, false);
            MeshHelper.CreateBox("MailboxSlot", srv.transform,
                new Vector3(winX0 - 1.20f, fy + 1.58f, wallFaceZ - 0.105f),
                new Vector3(0.25f, 0.03f, 0.02f), _mats.DarkMetal, false);

            // 4. Large corkboard to the right of window (photo 37)
            MeshHelper.CreateBox("SrvCorkBoard", srv.transform,
                new Vector3(4.25f, fy + 1.60f, wallFaceZ - 0.02f),
                new Vector3(1.40f, 1.20f, 0.04f), _mats.CorkBoard, false);

            // 5. Staff wooden door with structural frame, door handle, and aluminum louvers/celosias above door (Photo 30)
            GameObject srvDoorPivot = MeshHelper.CreateGroup("SrvDoorPivot", srv.transform, new Vector3(doorX - 0.55f, fy, frontZ));
            srvDoorPivot.AddComponent<DoorHingeAnchor>().openAngle = -85f;
            MeshHelper.CreateBox("SrvDoorLeaf", srvDoorPivot.transform,
                new Vector3(0.55f, 1.05f, 0f), new Vector3(1.08f, 2.10f, 0.05f), _mats.DarkWoodDoor);
            MeshHelper.CreateBox("DoorHandle_Outer", srvDoorPivot.transform,
                new Vector3(0.98f, 1.00f, -0.04f), new Vector3(0.04f, 0.14f, 0.06f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("DoorHandle_Inner", srvDoorPivot.transform,
                new Vector3(0.98f, 1.00f, 0.04f), new Vector3(0.04f, 0.14f, 0.06f), _mats.AluminumMetal, false);

            // Structural door frame (jambs + lintel header) with recess
            MeshHelper.CreateBox("SrvDoorFrame_JambL", srv.transform,
                new Vector3(doorX - 0.58f, fy + 1.125f, frontZ),
                new Vector3(0.08f, 2.25f, 0.12f), _mats.DarkWoodDoor);
            MeshHelper.CreateBox("SrvDoorFrame_JambR", srv.transform,
                new Vector3(doorX + 0.58f, fy + 1.125f, frontZ),
                new Vector3(0.08f, 2.25f, 0.12f), _mats.DarkWoodDoor);
            MeshHelper.CreateBox("SrvDoorFrame_Header", srv.transform,
                new Vector3(doorX, fy + 2.20f, frontZ),
                new Vector3(1.24f, 0.10f, 0.12f), _mats.DarkWoodDoor);

            // Baseboards along front boundary wall facing lobby
            MeshHelper.CreateBox("Baseboard_Srv_L", srv.transform,
                new Vector3((minX + winX0) * 0.5f, fy + 0.04f, wallFaceZ - 0.02f),
                new Vector3(winX0 - minX, 0.08f, 0.04f), _mats.PorticoGray);
            MeshHelper.CreateBox("Baseboard_Srv_Mid", srv.transform,
                new Vector3((winX1 + (doorX - 0.62f)) * 0.5f, fy + 0.04f, wallFaceZ - 0.02f),
                new Vector3((doorX - 0.62f) - winX1, 0.08f, 0.04f), _mats.PorticoGray);
            MeshHelper.CreateBox("Baseboard_Srv_R", srv.transform,
                new Vector3(((doorX + 0.62f) + maxX) * 0.5f, fy + 0.04f, wallFaceZ - 0.02f),
                new Vector3(maxX - (doorX + 0.62f), 0.08f, 0.04f), _mats.PorticoGray);

            // Upper ventilation louvers (celosía superior) between 2.15m and 2.75m inside door cutout
            GameObject louvers = MeshHelper.CreateGroup("DoorLouvers", srv.transform, new Vector3(doorX, fy + 2.45f, frontZ));
            MeshHelper.CreateBox("LouverFrame", louvers.transform, Vector3.zero, new Vector3(1.10f, 0.60f, 0.06f), _mats.AluminumMetal, false);
            for (int l = -4; l <= 4; l++)
            {
                MeshHelper.CreateBox($"LouverBlade_{l}", louvers.transform,
                    new Vector3(0f, l * 0.06f, 0f), new Vector3(1.04f, 0.02f, 0.04f), _mats.AluminumMetal, false);
            }

            // 6. Queue Management TV (Pantalla de turnos LCD) facing -Z (photos 30, 37)
            // Mounted on metal bracket protruding from wall, with dark casing and high-res screen quad tilted towards students
            GameObject tvGroup = MeshHelper.CreateGroup("QueueTv", srv.transform, new Vector3(winMidX, fy + 2.72f, wallFaceZ - 0.18f));
            tvGroup.transform.localEulerAngles = new Vector3(-8f, 0f, 0f);
            MeshHelper.CreateBox("QueueTv_Mount", tvGroup.transform,
                new Vector3(0f, 0f, 0.10f), new Vector3(0.30f, 0.25f, 0.18f), _mats.DarkMetal, false);
            MeshHelper.CreateBox("QueueTv_Casing", tvGroup.transform,
                Vector3.zero, new Vector3(1.36f, 0.79f, 0.04f), _mats.DarkMetal, false);
            MeshHelper.CreateQuad("QueueTv_Screen", tvGroup.transform,
                new Vector3(0f, 0f, -0.025f), Vector3.zero, new Vector2(1.32f, 0.75f), _mats.StudentTv);

            // Institutional Relief Sign "ATENCIÓN AL ESTUDIANTE"
            MeshHelper.CreateTextSign("ServiceSign", srv.transform,
                new Vector3(winMidX, fy + 3.32f, wallFaceZ - 0.025f), Vector3.zero,
                "ATENCION AL ESTUDIANTE", _mats, new Color(0.10f, 0.28f, 0.66f), Color.white, 3.40f, 0.38f);

            // 7. Interior Office Workstations (behind the counter)
            float deskZ = frontZ + 1.60f;
            float[] deskXPositions = { winX0 + winW * 0.25f, winX0 + winW * 0.75f };
            for (int i = 0; i < deskXPositions.Length; i++)
            {
                float dx = deskXPositions[i];
                MeshHelper.CreateBox($"Desk_{i}", srv.transform,
                    new Vector3(dx, fy + 0.38f, deskZ), new Vector3(1.50f, 0.75f, 0.80f), _mats.DeskWhite);
                MeshHelper.CreateBox($"Monitor_{i}", srv.transform,
                    new Vector3(dx, fy + 0.98f, deskZ - 0.22f), new Vector3(0.50f, 0.32f, 0.04f), _mats.MonitorScreen, false);
                MeshHelper.CreateBox($"Cpu_{i}", srv.transform,
                    new Vector3(dx + 0.60f, fy + 0.25f, deskZ - 0.10f), new Vector3(0.22f, 0.45f, 0.45f), _mats.DarkMetal, false);
                MeshHelper.CreateBox($"Chair_{i}", srv.transform,
                    new Vector3(dx, fy + 0.45f, deskZ + 0.55f), new Vector3(0.48f, 0.85f, 0.48f), _mats.RoyalBlue, false);
            }

            // 4-Drawer Metal Archive Cabinet
            MeshHelper.CreateBox("ArchiveCabinet", srv.transform,
                new Vector3(-4.80f, fy + 0.75f, frontZ + 2.50f),
                new Vector3(0.55f, 1.45f, 0.65f), _mats.AluminumMetal);

            // Printer / Copier credenza
            MeshHelper.CreateBox("PrinterCredenza", srv.transform,
                new Vector3(-4.80f, fy + 0.40f, frontZ + 4.20f),
                new Vector3(0.60f, 0.80f, 1.20f), _mats.DeskWhite);
            MeshHelper.CreateBox("LaserPrinter", srv.transform,
                new Vector3(-4.80f, fy + 0.95f, frontZ + 4.20f),
                new Vector3(0.48f, 0.30f, 0.45f), _mats.CharcoalGray, false);

            InteriorLightingHelper.AddCeilingLight(srv.transform, new Vector3(winMidX, fy + clearH - 0.03f, frontZ + 2.50f), _mats.FluorescentGlow, true);
            InteriorLightingHelper.AddCeilingLight(srv.transform, new Vector3(-3.50f, fy + clearH - 0.03f, frontZ + 2.50f), _mats.FluorescentGlow, false);
        }

        public void BuildSnackKiosk(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            // Zona 08: Tienda / Snack FICCT behind Library (Z = 39.0..45.4, X = -1.00..7.45)
            // Facing +Z into rear mini-hallway (photo 63).
            // Structural walls are built by GroundFloorPlanner.
            GameObject kiosk = MeshHelper.CreateGroup("SnackKioskPB", parent);
            float rearZ = zEnd;
            float clearH = _clearHeight;
            float midX = (minX + maxX) * 0.5f;

            // Glass storefront along rear mini-hallway (Z = 45.4, facing +Z, photo 63)
            float glassW = (maxX - minX) - 1.40f;
            float glassCenterX = minX + glassW * 0.5f;

            // Lower counter wall & glass service window facing rear mini-hallway
            MeshHelper.CreateBox("KioskFrontLow", kiosk.transform,
                new Vector3(glassCenterX, fy + 0.50f, rearZ),
                new Vector3(glassW, 1.00f, 0.08f), _mats.Whiteboard);
            MeshHelper.CreateBox("KioskFrontWindow", kiosk.transform,
                new Vector3(glassCenterX, fy + 1.65f, rearZ),
                new Vector3(glassW, 1.30f, 0.06f), _mats.ClearGlass, false);
            MeshHelper.CreateBox("KioskFrontMullion", kiosk.transform,
                new Vector3(glassCenterX, fy + 1.02f, rearZ),
                new Vector3(glassW, 0.06f, 0.10f), _mats.AluminumMetal, false);

            // Service counter ledge
            MeshHelper.CreateBox("KioskCounterLedge", kiosk.transform,
                new Vector3(glassCenterX, fy + 1.02f, rearZ + 0.10f),
                new Vector3(glassW + 0.10f, 0.05f, 0.35f), _mats.GraniteSpeckled, true);

            // Glass entrance door on the right side of storefront
            GameObject kioskDoor = MeshHelper.CreateGroup("KioskDoorPivot", kiosk.transform, new Vector3(maxX - 1.30f, fy, rearZ));
            kioskDoor.AddComponent<DoorHingeAnchor>().openAngle = 85f;
            MeshHelper.CreateBox("KioskGlassDoor", kioskDoor.transform,
                new Vector3(0.60f, 1.15f, 0f), new Vector3(1.20f, 2.30f, 0.06f), _mats.ClearGlass);

            // Interior equipment (photo 63):
            // 1. Vertical Glass Refrigerated Drink Cooler (gaseosas / jugos)
            MeshHelper.CreateBox("DrinkCooler", kiosk.transform,
                new Vector3(minX + 1.20f, fy + 1.05f, zStart + 2.20f),
                new Vector3(0.90f, 2.10f, 0.70f), _mats.DrinkCooler, false);

            // 2. Multi-tier Snack and Pastry Rack (cuñapés, empanadas, papas fritas) along west wall
            MeshHelper.CreateBox("SnackShelfRack", kiosk.transform,
                new Vector3(minX + 0.60f, fy + 0.90f, zStart + 3.60f),
                new Vector3(0.50f, 1.80f, 1.40f), _mats.DarkMetal, false);
            for (int s = 0; s < 4; s++)
            {
                MeshHelper.CreateBox($"SnackTier_{s}", kiosk.transform,
                    new Vector3(minX + 0.75f, fy + 0.40f + s * 0.38f, zStart + 3.60f),
                    new Vector3(0.40f, 0.18f, 1.30f), _mats.GetSignMaterial($"SNACK_{s}", Color.yellow, Color.red), false);
            }

            // 3. Preparation Counter with Microwave & Coffee Maker
            MeshHelper.CreateBox("PrepCounter", kiosk.transform,
                new Vector3(minX + 2.60f, fy + 0.45f, zStart + 1.20f),
                new Vector3(1.80f, 0.90f, 0.65f), _mats.AluminumMetal);
            MeshHelper.CreateBox("Microwave", kiosk.transform,
                new Vector3(minX + 2.20f, fy + 1.05f, zStart + 1.20f),
                new Vector3(0.55f, 0.35f, 0.40f), _mats.CharcoalGray, false);
            MeshHelper.CreateBox("CoffeeMaker", kiosk.transform,
                new Vector3(minX + 3.00f, fy + 1.10f, zStart + 1.20f),
                new Vector3(0.35f, 0.45f, 0.35f), _mats.DarkMetal, false);

            // Institutional Sign "SNACK FICCT" facing rear mini-hallway (+Z)
            MeshHelper.CreateTextSign("KioskSign", kiosk.transform,
                new Vector3(midX, fy + 2.85f, rearZ + 0.08f), new Vector3(0f, 180f, 0f),
                "SNACK FICCT", _mats, new Color(0.85f, 0.15f, 0.15f), Color.white, 2.40f, 0.35f);

            InteriorLightingHelper.AddCeilingLight(kiosk.transform, new Vector3(midX, fy + clearH - 0.03f, (zStart + zEnd) * 0.5f), _mats.FluorescentGlow, true);
        }

        public void BuildRightGalleryPB(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            // Zona 06: Galería Abierta Derecha (Z = 13.5 .. 45.4, X = 7.45 .. 10.95)
            // Exterior covered colonnade open to outside parking & trees (photos 18, 34, 36, 56, 65).
            // Structural facade columns along X = 9.90m (hw - 0.30m) are generated by ExteriorBuilder at bay intervals.
            GameObject gal = MeshHelper.CreateGroup("RightGalleryPB", parent);
            float clearH = _clearHeight;
            float innerWallX = minX; // 7.45m
            float colX = 9.90f;      // Structural column line (hw - 0.30m)
            float outerColX = maxX;  // 10.95m

            // 0. Structural Portal Grid: Transverse tie beams & architrave beam (photos 18, 34, 56)
            // Tie beams connect inner library wall (X = 7.45m) with exterior columns (X = 9.90m) at each bay
            float beamMidX = (innerWallX + colX) * 0.5f;
            float beamLenX = colX - innerWallX;
            for (int b = 4; b <= 11; b++)
            {
                float bz = b * BuildingSpec.BayLength;
                if (bz >= zStart && bz <= zEnd)
                {
                    MeshHelper.CreateBox($"GalleryTieBeam_{b}", gal.transform,
                        new Vector3(beamMidX, fy + clearH - 0.175f, bz),
                        new Vector3(beamLenX, 0.35f, 0.32f), _mats.WhiteConcrete);
                }
            }

            // Continuous longitudinal architrave beam spanning column tops
            MeshHelper.CreateBox("GalleryArchitraveBeam", gal.transform,
                new Vector3(colX, fy + clearH - 0.175f, (zStart + zEnd) * 0.5f),
                new Vector3(0.40f, 0.35f, zEnd - zStart), _mats.WhiteConcrete);

            // Continuous baseboard along inner gallery wall (X = 7.45m)
            MeshHelper.CreateBox("GalleryBaseboard", gal.transform,
                new Vector3(innerWallX + 0.02f, fy + 0.04f, (zStart + zEnd) * 0.5f),
                new Vector3(0.04f, 0.08f, zEnd - zStart), _mats.PorticoGray);

            // 1. Concrete & Wood Student Waiting Benches along inner wall (photos 18, 34, 35)
            for (float bz = zStart + 4.0f; bz < zEnd - 3.0f; bz += 8.0f)
            {
                // White structural support legs
                MeshHelper.CreateBox($"BenchBase_L_{bz:F0}", gal.transform,
                    new Vector3(innerWallX + 0.42f, fy + 0.22f, bz - 0.70f),
                    new Vector3(0.48f, 0.44f, 0.12f), _mats.WhiteConcrete, true);
                MeshHelper.CreateBox($"BenchBase_R_{bz:F0}", gal.transform,
                    new Vector3(innerWallX + 0.42f, fy + 0.22f, bz + 0.70f),
                    new Vector3(0.48f, 0.44f, 0.12f), _mats.WhiteConcrete, true);

                // Hardwood seating planks
                MeshHelper.CreateBox($"BenchWoodPlank_{bz:F0}", gal.transform,
                    new Vector3(innerWallX + 0.42f, fy + 0.46f, bz),
                    new Vector3(0.52f, 0.05f, 1.80f), _mats.WoodBrown, true);
            }

            // 2. Cork Bulletin Boards for Student Announcements along inner wall (photo 36)
            float[] boardZ = { zStart + 8.0f, zStart + 28.0f };
            for (int i = 0; i < boardZ.Length; i++)
            {
                MeshHelper.CreateBox($"GalNoticeBoard_{i}", gal.transform,
                    new Vector3(innerWallX + 0.06f, fy + 1.65f, boardZ[i]),
                    new Vector3(0.04f, 1.20f, 2.00f), _mats.CorkBoard, false);
                MeshHelper.CreateBox($"GalNoticeFrame_{i}", gal.transform,
                    new Vector3(innerWallX + 0.055f, fy + 1.65f, boardZ[i]),
                    new Vector3(0.035f, 1.26f, 2.06f), _mats.AluminumMetal, false);

                // Academic announcement banner above board facing East (+X) into gallery
                MeshHelper.CreateTextSign($"GalNoticeSign_{i}", gal.transform,
                    new Vector3(innerWallX + 0.09f, fy + 2.38f, boardZ[i]), new Vector3(0f, -90f, 0f),
                    "AVISOS ACADEMICOS FICCT", _mats, new Color(0.12f, 0.35f, 0.65f), Color.white, 1.80f, 0.24f);
            }

            // 3. Waste & Recycling Bins (Blue = paper/plastic, Green = organic, Yellow = general)
            MeshHelper.CreateBox("RecycleBin_Paper", gal.transform,
                new Vector3(innerWallX + 0.35f, fy + 0.45f, zStart + 15.0f),
                new Vector3(0.38f, 0.90f, 0.38f), _mats.RoyalBlue, false);
            MeshHelper.CreateBox("RecycleBin_Organic", gal.transform,
                new Vector3(innerWallX + 0.35f, fy + 0.45f, zStart + 15.50f),
                new Vector3(0.38f, 0.90f, 0.38f), _mats.BolivianGreen, false);
            MeshHelper.CreateBox("RecycleBin_General", gal.transform,
                new Vector3(innerWallX + 0.35f, fy + 0.45f, zStart + 16.00f),
                new Vector3(0.38f, 0.90f, 0.38f), _mats.BolivianYellow, false);

            // Ceiling Luminaires along the gallery soffit
            for (float lz = zStart + 3.0f; lz < zEnd; lz += 6.0f)
            {
                InteriorLightingHelper.AddCeilingLight(gal.transform,
                    new Vector3((innerWallX + outerColX) * 0.5f, fy + clearH - 0.03f, lz), _mats.FluorescentGlow, false);
            }
        }

        public void BuildRearMiniHallwayPB(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            // Zona 09: Mini-Pasillo Trasero (Z = 45.4 .. 49.0, X = -7.45 .. 10.95)
            // Rear circulation pass-through tunnel connecting the sports plaza (West) with parking (East) (photos 68, 69, 70).
            // USER CORRECTION: Free open circulation without blocking doors.
            GameObject hall = MeshHelper.CreateGroup("RearMiniHallwayPB", parent);
            float clearH = _clearHeight;
            float midZ = (zStart + zEnd) * 0.5f;

            // Structural archway frame jambs and header framing the open threshold to the west plaza
            MeshHelper.CreateBox("ExitDoorFrame_JambL", hall.transform,
                new Vector3(minX, fy + 1.15f, midZ - 0.58f),
                new Vector3(0.12f, 2.30f, 0.08f), _mats.DarkMetal);
            MeshHelper.CreateBox("ExitDoorFrame_JambR", hall.transform,
                new Vector3(minX, fy + 1.15f, midZ + 0.58f),
                new Vector3(0.12f, 2.30f, 0.08f), _mats.DarkMetal);
            MeshHelper.CreateBox("ExitDoorFrame_Header", hall.transform,
                new Vector3(minX, fy + 2.30f, midZ),
                new Vector3(0.12f, 0.10f, 1.24f), _mats.DarkMetal);

            // Perimeter baseboard along rear hallway wall
            MeshHelper.CreateBox("RearHallwayBaseboard", hall.transform,
                new Vector3((minX + maxX) * 0.5f, fy + 0.04f, zEnd - 0.02f),
                new Vector3(maxX - minX, 0.08f, 0.04f), _mats.PorticoGray);

            // Upper ventilation louvers above emergency exit (photo 69)
            for (int l = 0; l < 4; l++)
            {
                MeshHelper.CreateBox($"ExitLouver_{l}", hall.transform,
                    new Vector3(minX + 0.03f, fy + 2.45f + l * 0.16f, midZ),
                    new Vector3(0.04f, 0.08f, 1.10f), _mats.AluminumMetal, false);
            }

            // Illuminated "SALIDA DE EMERGENCIA" Sign above door facing East (+X) into hallway
            MeshHelper.CreateTextSign("ExitSign_PB", hall.transform,
                new Vector3(minX + 0.12f, fy + 3.15f, midZ), new Vector3(0f, -90f, 0f),
                "SALIDA DE EMERGENCIA", _mats, new Color(0.10f, 0.65f, 0.25f), Color.white, 1.40f, 0.35f);

            // 2. Fire Protection: Hose Cabinet & 10kg ABC Extinguisher along rear solid wall
            MeshHelper.CreateBox("RearFireCabinet", hall.transform,
                new Vector3(0.0f, fy + 1.35f, zEnd - 0.11f),
                new Vector3(0.85f, 1.05f, 0.20f), _mats.FireCabinet, false);
            MeshHelper.CreateBox("RearExtinguisher", hall.transform,
                new Vector3(1.20f, fy + 1.15f, zEnd - 0.15f),
                new Vector3(0.22f, 0.65f, 0.22f), _mats.BolivianRed, false);

            // 3. Secondary Electrical Distribution Panel (Breaker Board) along rear solid wall
            MeshHelper.CreateBox("ElectricalPanel", hall.transform,
                new Vector3(3.50f, fy + 1.50f, zEnd - 0.08f),
                new Vector3(0.90f, 1.20f, 0.15f), _mats.AluminumMetal, false);

            // 4. Data network rack cabinet in rear hallway (photo 69)
            MeshHelper.CreateBox("RearNetworkRack", hall.transform,
                new Vector3(-1.80f, fy + 1.10f, zStart + 0.45f),
                new Vector3(0.70f, 2.10f, 0.70f), _mats.DarkMetal, true);
            MeshHelper.CreateBox("RearRackPatchPanel", hall.transform,
                new Vector3(-1.80f, fy + 1.50f, zStart + 0.12f),
                new Vector3(0.60f, 0.25f, 0.05f), _mats.FluorescentGlow, false);

            // 5. Wooden Storage Table & Metal Lockers (photo 69)
            MeshHelper.CreateBox("RearWoodTable", hall.transform,
                new Vector3(-4.50f, fy + 0.38f, zStart + 0.90f),
                new Vector3(1.60f, 0.75f, 0.75f), _mats.WoodBrown, true);
            MeshHelper.CreateBox("RearMetalLocker", hall.transform,
                new Vector3(-3.20f, fy + 0.95f, zStart + 2.40f),
                new Vector3(0.95f, 1.90f, 0.65f), _mats.AluminumMetal, true);

            // Ceiling Luminaires
            InteriorLightingHelper.AddCeilingLight(hall.transform, new Vector3(-3.0f, fy + clearH - 0.03f, midZ), _mats.FluorescentGlow, true);
            InteriorLightingHelper.AddCeilingLight(hall.transform, new Vector3(4.0f, fy + clearH - 0.03f, midZ), _mats.FluorescentGlow, false);
        }

        public void BuildEntranceHall(Transform parent, float fy, float minX, float maxX, float zStart, float zEnd)
        {
            GameObject hall = MeshHelper.CreateGroup("EntranceHall_PB01", parent);

            // Student Waiting Benches oriented horizontally with respect to the building facade (rotY = 0f)
            // Symmetrically placed leaving clear central circulation towards elevator & stairs
            BuildStudentBench(hall.transform, new Vector3(-1.40f, fy, zStart + 2.20f), 0f);
            BuildStudentBench(hall.transform, new Vector3(-1.40f, fy, zStart + 4.20f), 0f);
            BuildStudentBench(hall.transform, new Vector3(-3.60f, fy, zStart + 2.20f), 0f);
            BuildStudentBench(hall.transform, new Vector3(-3.60f, fy, zStart + 4.20f), 0f);
            BuildStudentBench(hall.transform, new Vector3(1.80f, fy, zStart + 2.20f), 0f);
            BuildStudentBench(hall.transform, new Vector3(1.80f, fy, zStart + 4.20f), 0f);

            // Ceiling Strip Fluorescent Lights with Atmosphere
            GameObject lightsGroup = MeshHelper.CreateGroup("Luminarias_Cenitales", hall.transform);
            float[] lightZs = new float[] { zStart + 2.50f, zStart + 6.00f, zStart + 9.50f, zStart + 12.50f };
            for (int i = 0; i < lightZs.Length; i++)
            {
                float lz = lightZs[i];
                MeshHelper.CreateBox($"Tubo_Fluorescente_{i}", lightsGroup.transform,
                    new Vector3(0.40f, fy + _clearHeight - 0.06f, lz),
                    new Vector3(1.60f, 0.08f, 0.20f), _mats.FluorescentGlow);

                var lightObj = new GameObject($"Luz_Cenital_{i}");
                lightObj.transform.SetParent(lightsGroup.transform);
                lightObj.transform.position = new Vector3(0.40f, fy + _clearHeight - 0.20f, lz);
                var l = lightObj.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 6.0f;
                l.intensity = 1.2f;
                l.color = new Color(0.82f, 0.88f, 0.95f);
                l.shadows = LightShadows.None;
            }
        }

        public void BuildStudentBench(Transform parent, Vector3 pos, float rotY)
        {
            GameObject bench = MeshHelper.CreateGroup("StudentBench", parent, pos);
            bench.transform.localEulerAngles = new Vector3(0f, rotY, 0f);

            MeshHelper.CreateBox("Seat", bench.transform,
                new Vector3(0f, 0.44f, 0f), new Vector3(1.80f, 0.06f, 0.55f), _mats.WoodBrown);
            MeshHelper.CreateBox("LegL", bench.transform,
                new Vector3(-0.75f, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.50f), _mats.CharcoalGray);
            MeshHelper.CreateBox("LegR", bench.transform,
                new Vector3(0.75f, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.50f), _mats.CharcoalGray);
        }

        public void BuildWaterFountain(Transform parent, Vector3 pos, float rotY)
        {
            GameObject fountain = MeshHelper.CreateGroup("WaterFountain", parent, pos);
            fountain.transform.localEulerAngles = new Vector3(0f, rotY, 0f);

            MeshHelper.CreateBox("Cabinet", fountain.transform,
                new Vector3(0f, 0.85f, 0f), new Vector3(0.48f, 0.80f, 0.32f), _mats.WaterFountainSteel, false);
            MeshHelper.CreateBox("BasinUpper", fountain.transform,
                new Vector3(0f, 1.05f, 0.12f), new Vector3(0.42f, 0.12f, 0.36f), _mats.WaterFountainSteel, false);
            MeshHelper.CreateBox("BasinLower", fountain.transform,
                new Vector3(0f, 0.80f, 0.12f), new Vector3(0.40f, 0.10f, 0.34f), _mats.WaterFountainSteel, false);
            MeshHelper.CreateCylinder("SpoutUpper", fountain.transform,
                new Vector3(0f, 1.14f, 0.20f), new Vector3(0.04f, 0.08f, 0.04f), _mats.AluminumMetal, false);
            MeshHelper.CreateCylinder("SpoutLower", fountain.transform,
                new Vector3(0f, 0.88f, 0.20f), new Vector3(0.04f, 0.08f, 0.04f), _mats.AluminumMetal, false);
        }

        public void BuildFireCabinet(Transform parent, Vector3 pos, float rotY)
        {
            GameObject cabinet = MeshHelper.CreateGroup("FireCabinet", parent, pos);
            cabinet.transform.localEulerAngles = new Vector3(0f, rotY, 0f);

            MeshHelper.CreateBox("RedHousing", cabinet.transform,
                new Vector3(0f, 1.25f, 0f), new Vector3(0.12f, 0.95f, 0.75f), _mats.FireCabinet, false);
        }

        public void BuildStairsAndOfficePB(Transform parent, float fy, float minX, float maxX, float minZ, float maxZ)
        {
            GameObject group = MeshHelper.CreateGroup("StairsAndOfficePB", parent);

            // The structural monolithic staircase (concrete ramps, granite steps, columns, railings)
            // is generated continuously for all floors by CirculationBuilder.BuildStaircases.
            // USER CORRECTION: Ground floor staircase zone is completely open and unobstructed
            // without intersecting office partitions or phantom doors that penetrate the steps (photos 14, 45).
            float midZ = (minZ + maxZ) * 0.5f;

            // Student waiting bench in open foyer corner
            BuildStudentBench(group.transform, new Vector3(maxX - 0.65f, fy, midZ + 1.2f), -90f);

            // Ambient ceiling lighting for the open ground floor stairwell
            InteriorLightingHelper.AddCeilingLight(group.transform,
                new Vector3((minX + maxX) * 0.5f, fy + _clearHeight - 0.03f, midZ), _mats.FluorescentGlow, true, false);
        }

        public void BuildElevatorLobbyPB(Transform parent, float fy, float minX, float maxX, float minZ, float maxZ)
        {
            GameObject group = MeshHelper.CreateGroup("ElevatorLobbyPB", parent);

            // Building Floor Directory Sign
            MeshHelper.CreateTextSign("Directorio_Pisos_Edificio", group.transform,
                new Vector3(minX + 0.08f, fy + 1.65f, (minZ + maxZ) * 0.5f),
                new Vector3(0f, 90f, 0f),
                "FICCT - MÓDULO 236\nPB: BIBLIOTECA / CAJA\nP1..P3: AULAS 11..36\nP4: LABORATORIOS",
                _mats, new Color(0.10f, 0.25f, 0.50f), Color.white, 2.2f, 0.60f);

            // 5. Fluorescent Lighting
            GameObject lights = MeshHelper.CreateGroup("Luminarias_Zona03", group.transform);
            float[] lightZs = { minZ + 1.5f, minZ + 4.0f };
            for (int i = 0; i < lightZs.Length; i++)
            {
                float lz = lightZs[i];
                MeshHelper.CreateBox($"Tubo_Fluorescente_{i}", lights.transform,
                    new Vector3((minX + maxX) * 0.5f, fy + _clearHeight - 0.06f, lz),
                    new Vector3(1.60f, 0.08f, 0.20f), _mats.FluorescentGlow);

                var lightObj = new GameObject($"Luz_Zona03_{i}");
                lightObj.transform.SetParent(lights.transform);
                lightObj.transform.position = new Vector3((minX + maxX) * 0.5f, fy + _clearHeight - 0.20f, lz);
                var l = lightObj.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 6.0f;
                l.intensity = 1.1f;
                l.color = new Color(0.85f, 0.90f, 0.96f);
                l.shadows = LightShadows.None;
            }
        }
    }
}
