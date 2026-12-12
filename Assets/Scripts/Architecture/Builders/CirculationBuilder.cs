using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Specialized builder responsible for vertical circulation: dual elevators (with interior cabs,
    /// button panels, call panels, and signs) and double-flight granite staircases with guardrails.
    /// </summary>
    public sealed class CirculationBuilder
    {
        private readonly MaterialLibrary _mats;
        private readonly float _clearHeight = BuildingSpec.FloorHeight - BuildingSpec.SlabThickness;

        public CirculationBuilder(MaterialLibrary mats)
        {
            _mats = mats;
        }

        // ── Elevator core geometry (all symmetric about the core centre line Z = 8.55) ──
        private const float CoreZ0 = 5.80f;            // lobby wall start (matches 03_Ascensores_Lobby zone)
        private const float CoreZ1 = 11.30f;           // lobby wall end
        private const float CoreMidZ = (CoreZ0 + CoreZ1) * 0.5f; // 8.55
        private const float WallT = 0.20f;
        private const float DividerT = 0.16f;
        private const float CabWidth = 1.86f;          // along Z
        private const float CabDepth = 1.80f;          // along X
        private const float CabHeight = 2.50f;
        private const float FrameW = 0.08f;            // stainless door surround width

        public void BuildElevators(Transform parent) => BuildElevators(parent, true);

        /// <summary>
        /// Builds the twin-elevator core. Everything is mirrored about Z = 8.55 so both cars,
        /// portals and call stations are identical. <paramref name="buildSigns"/> = false lets
        /// in-scene tools keep the existing text signs.
        /// </summary>
        public void BuildElevators(Transform parent, bool buildSigns)
        {
            GameObject elevGroup = MeshHelper.CreateGroup("ElevatorCore", parent);
            float totalH = BuildingSpec.FloorCount * BuildingSpec.FloorHeight;
            float wx = BuildingSpec.ElevatorWallX;
            float depth = BuildingSpec.ElevatorShaftDepth;
            float coreLen = CoreZ1 - CoreZ0;

            // Shaft enclosure aligned exactly with the lobby wall (no overhang into the classrooms)
            MeshHelper.CreateBox("ShaftBackWall", elevGroup.transform,
                new Vector3(wx + depth, totalH * 0.5f, CoreMidZ),
                new Vector3(WallT, totalH, coreLen), _mats.CharcoalGray);
            MeshHelper.CreateBox("ShaftSideWall_Front", elevGroup.transform,
                new Vector3(wx + depth * 0.5f, totalH * 0.5f, CoreZ0 + WallT * 0.5f),
                new Vector3(depth, totalH, WallT), _mats.CharcoalGray);
            MeshHelper.CreateBox("ShaftSideWall_Rear", elevGroup.transform,
                new Vector3(wx + depth * 0.5f, totalH * 0.5f, CoreZ1 - WallT * 0.5f),
                new Vector3(depth, totalH, WallT), _mats.CharcoalGray);
            MeshHelper.CreateBox("ShaftDivider", elevGroup.transform,
                new Vector3(wx + depth * 0.5f, totalH * 0.5f, CoreMidZ),
                new Vector3(depth, totalH, DividerT), _mats.CharcoalGray);
            // Machine-room cap on top of the shaft
            MeshHelper.CreateBox("ShaftCap", elevGroup.transform,
                new Vector3(wx + depth * 0.5f, totalH + 0.10f, CoreMidZ),
                new Vector3(depth + WallT * 0.5f, 0.20f, coreLen), _mats.CharcoalGray);

            for (int idx = 0; idx < BuildingSpec.ElevatorCentersZ.Length; idx++)
            {
                float cz = BuildingSpec.ElevatorCentersZ[idx];
                // +1 for the car on the far side of the centre line: mirrors side-specific parts
                float side = cz >= CoreMidZ ? 1f : -1f;

                GameObject ctrlObj = MeshHelper.CreateGroup($"Elevator_{idx + 1}", elevGroup.transform);
                var anchor = ctrlObj.AddComponent<ElevatorShaftAnchor>();
                anchor.elevatorIndex = idx;

                GameObject cab = BuildCab(ctrlObj.transform, new Vector3(wx + 0.06f + CabDepth * 0.5f + 0.05f, 0f, cz),
                    side, out GameObject cabDoorL, out GameObject cabDoorR, out GameObject cabPanel);
                anchor.cabButtonPanel = cabPanel;

                for (int f = 0; f < BuildingSpec.FloorCount; f++)
                {
                    float fy = BuildingSpec.FloorY(f);
                    BuildElevatorDoorWall(ctrlObj.transform, fy, cz, out Transform sL, out Transform sR);
                    anchor.shaftDoors.Add(new ShaftDoorPair { left = sL, right = sR });

                    // Call station: mirrored pair, each 0.30 m from the centre line, on the pier between the doors
                    float panelZ = CoreMidZ + Mathf.Sign(cz - CoreMidZ) * 0.30f;
                    MeshHelper.CreateBox($"CallPlate_F{f}", ctrlObj.transform,
                        new Vector3(wx - WallT * 0.5f - 0.006f, fy + 1.15f, panelZ),
                        new Vector3(0.012f, 0.34f, 0.14f), _mats.AluminumMetal, false);
                    GameObject callBtn = MeshHelper.CreateBox($"CallPanel_F{f}", ctrlObj.transform,
                        new Vector3(wx - WallT * 0.5f - 0.02f, fy + 1.15f, panelZ),
                        new Vector3(0.025f, 0.18f, 0.07f), _mats.ElevatorButtons);
                    anchor.callPanels.Add(new FloorButtonAnchor { floor = f, buttonPanel = callBtn });

                    if (buildSigns && idx == 0)
                    {
                        MeshHelper.CreateTextSign($"CareSign_F{f}", ctrlObj.transform,
                            new Vector3(wx - 0.115f, fy + 1.58f, CoreMidZ),
                            new Vector3(0f, 90f, 0f),
                            "ASCENSOR", _mats, new Color(0.12f, 0.34f, 0.72f), Color.white, 0.48f, 0.24f);

                        if (f == 1)
                        {
                            MeshHelper.CreateTextSign("BienestarSign", ctrlObj.transform,
                                new Vector3(wx - 0.115f, fy + 2.45f, CoreMidZ),
                                new Vector3(0f, 90f, 0f),
                                "BIENESTAR ESTUDIANTIL", _mats, new Color(0.08f, 0.45f, 0.22f), Color.white, 1.4f, 0.28f);
                        }
                    }
                }

                anchor.cab = cab.transform;
                anchor.cabDoorL = cabDoorL.transform;
                anchor.cabDoorR = cabDoorR.transform;
            }

            // Lobby wall piers between/around the two openings, derived from the door positions
            float half = BuildingSpec.ElevatorDoorWidth * 0.5f;
            float d0 = BuildingSpec.ElevatorCentersZ[0], d1 = BuildingSpec.ElevatorCentersZ[1];
            for (int f = 0; f < BuildingSpec.FloorCount; f++)
            {
                float fy = BuildingSpec.FloorY(f);
                CreatePier($"CoreGapFront_F{f}", elevGroup.transform, fy, CoreZ0, d0 - half);
                CreatePier($"CoreGapMid_F{f}", elevGroup.transform, fy, d0 + half, d1 - half);
                CreatePier($"CoreGapRear_F{f}", elevGroup.transform, fy, d1 + half, CoreZ1);

                // Continuous stainless skirting along the lobby face
                MeshHelper.CreateBox($"CoreSkirting_F{f}", elevGroup.transform,
                    new Vector3(wx - WallT * 0.5f - 0.008f, fy + 0.06f, CoreMidZ),
                    new Vector3(0.016f, 0.12f, coreLen), _mats.AluminumMetal, false);
            }
        }

        private void CreatePier(string name, Transform parent, float fy, float z0, float z1)
        {
            MeshHelper.CreateBox(name, parent,
                new Vector3(BuildingSpec.ElevatorWallX, fy + _clearHeight * 0.5f, (z0 + z1) * 0.5f),
                new Vector3(WallT, _clearHeight, z1 - z0), _mats.CharcoalGray);
        }

        private GameObject BuildCab(Transform parent, Vector3 pos, float side,
            out GameObject cabDoorL, out GameObject cabDoorR, out GameObject cabPanel)
        {
            GameObject cab = MeshHelper.CreateGroup("Cab", parent, pos);
            float hx = CabDepth * 0.5f;           // 0.90
            float hz = CabWidth * 0.5f;           // 0.93
            float t = 0.06f;
            float doorHalf = BuildingSpec.ElevatorDoorWidth * 0.5f;

            MeshHelper.CreateBox("CabFloor", cab.transform, new Vector3(0f, -0.05f, 0f), new Vector3(CabDepth, 0.10f, CabWidth), _mats.DarkMetal);
            MeshHelper.CreateBox("CabCeiling", cab.transform, new Vector3(0f, CabHeight + 0.05f, 0f), new Vector3(CabDepth, 0.10f, CabWidth), _mats.CeilingWhite);
            MeshHelper.CreateBox("CabLight", cab.transform, new Vector3(0f, CabHeight - 0.02f, 0f), new Vector3(0.90f, 0.03f, 0.90f), _mats.FluorescentGlow, false);

            // Walls: back + two identical sides. Sides stop short of the front so the doors can slide past.
            MeshHelper.CreateBox("CabWallBack", cab.transform, new Vector3(hx - t * 0.5f, CabHeight * 0.5f, 0f), new Vector3(t, CabHeight, CabWidth), _mats.ElevatorInterior);
            float sideLen = CabDepth - 0.10f;
            float sideX = hx - sideLen * 0.5f;
            MeshHelper.CreateBox("CabWallLeft", cab.transform, new Vector3(sideX, CabHeight * 0.5f, -hz + t * 0.5f), new Vector3(sideLen, CabHeight, t), _mats.ElevatorInterior);
            MeshHelper.CreateBox("CabWallRight", cab.transform, new Vector3(sideX, CabHeight * 0.5f, hz - t * 0.5f), new Vector3(sideLen, CabHeight, t), _mats.ElevatorInterior);

            // Front: two equal return panels beside the opening + header above it
            float frontX = -hx + 0.10f;
            float returnW = hz - doorHalf;
            MeshHelper.CreateBox("CabFrontReturn_L", cab.transform, new Vector3(frontX, CabHeight * 0.5f, -(doorHalf + returnW * 0.5f)), new Vector3(t, CabHeight, returnW), _mats.AluminumMetal);
            MeshHelper.CreateBox("CabFrontReturn_R", cab.transform, new Vector3(frontX, CabHeight * 0.5f, doorHalf + returnW * 0.5f), new Vector3(t, CabHeight, returnW), _mats.AluminumMetal);
            float headerH = CabHeight - BuildingSpec.ElevatorDoorHeight;
            MeshHelper.CreateBox("CabFrontHeader", cab.transform, new Vector3(frontX, BuildingSpec.ElevatorDoorHeight + headerH * 0.5f, 0f), new Vector3(t, headerH, BuildingSpec.ElevatorDoorWidth), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("CabSill", cab.transform, new Vector3(-hx + 0.04f, 0.005f, 0f), new Vector3(0.10f, 0.012f, BuildingSpec.ElevatorDoorWidth + 0.10f), _mats.AluminumMetal, false);

            // Centred mirror on the back wall
            MeshHelper.CreateBox("CabMirrorFrame", cab.transform, new Vector3(hx - t - 0.006f, 1.55f, 0f), new Vector3(0.012f, 1.21f, 1.31f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("CabMirror", cab.transform, new Vector3(hx - t - 0.014f, 1.55f, 0f), new Vector3(0.008f, 1.15f, 1.25f), _mats.Mirror, false);

            // Handrails on all three walls at the same height
            float railY = 0.92f, railOff = 0.05f;
            MeshHelper.CreateBox("CabHandrail_Back", cab.transform, new Vector3(hx - t - railOff, railY, 0f), new Vector3(0.04f, 0.04f, CabWidth - 0.40f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("CabHandrail_L", cab.transform, new Vector3(sideX + 0.10f, railY, -hz + t + railOff), new Vector3(sideLen - 0.50f, 0.04f, 0.04f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox("CabHandrail_R", cab.transform, new Vector3(sideX + 0.10f, railY, hz - t - railOff), new Vector3(sideLen - 0.50f, 0.04f, 0.04f), _mats.AluminumMetal, false);

            // Car operating panel on the front return nearest the centre line (mirrored between the two cars)
            float copZ = -side * (doorHalf + returnW * 0.5f);
            cabPanel = MeshHelper.CreateBox("CabButtonPanel", cab.transform,
                new Vector3(frontX + t * 0.5f + 0.012f, 1.20f, copZ), new Vector3(0.024f, 0.52f, Mathf.Min(0.18f, returnW - 0.08f)), _mats.ElevatorButtons);

            GameObject probeGo = new GameObject("CabReflectionProbe");
            probeGo.transform.SetParent(cab.transform, false);
            probeGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
            probe.resolution = 128;
            probe.boxProjection = true;
            probe.size = new Vector3(2.2f, 2.8f, 2.2f);

            // Sliding car doors (positions must match ElevatorController: ±0.275 closed)
            cabDoorL = MeshHelper.CreateBox("CabDoor_L", cab.transform,
                new Vector3(-hx + 0.03f, BuildingSpec.ElevatorDoorHeight * 0.5f, -0.275f), new Vector3(0.04f, BuildingSpec.ElevatorDoorHeight, 0.55f), _mats.CreamElevatorDoor);
            cabDoorR = MeshHelper.CreateBox("CabDoor_R", cab.transform,
                new Vector3(-hx + 0.03f, BuildingSpec.ElevatorDoorHeight * 0.5f, 0.275f), new Vector3(0.04f, BuildingSpec.ElevatorDoorHeight, 0.55f), _mats.CreamElevatorDoor);
            return cab;
        }

        private void BuildElevatorDoorWall(Transform parent, float fy, float cz, out Transform doorL, out Transform doorR)
        {
            float wx = BuildingSpec.ElevatorWallX;
            float doorH = BuildingSpec.ElevatorDoorHeight;
            float half = BuildingSpec.ElevatorDoorWidth * 0.5f;
            float topH = _clearHeight - doorH;
            float face = -WallT * 0.5f;           // lobby face of the wall, local X
            int floorIndex = Mathf.RoundToInt(fy / BuildingSpec.FloorHeight);
            GameObject portal = MeshHelper.CreateGroup($"ShaftPortal_F{floorIndex}", parent, new Vector3(wx, fy, cz));

            MeshHelper.CreateBox($"ElevHeader_{floorIndex}", portal.transform,
                new Vector3(0f, doorH + topH * 0.5f, 0f),
                new Vector3(WallT, topH, BuildingSpec.ElevatorDoorWidth), _mats.CharcoalGray);

            // Stainless surround: two identical jambs + head, framing the opening on the lobby face
            MeshHelper.CreateBox($"ElevJambL_{floorIndex}", portal.transform,
                new Vector3(face - 0.012f, (doorH + FrameW) * 0.5f, -(half + FrameW * 0.5f)),
                new Vector3(0.024f, doorH + FrameW, FrameW), _mats.AluminumMetal, false);
            MeshHelper.CreateBox($"ElevJambR_{floorIndex}", portal.transform,
                new Vector3(face - 0.012f, (doorH + FrameW) * 0.5f, half + FrameW * 0.5f),
                new Vector3(0.024f, doorH + FrameW, FrameW), _mats.AluminumMetal, false);
            MeshHelper.CreateBox($"ElevHeadTrim_{floorIndex}", portal.transform,
                new Vector3(face - 0.012f, doorH + FrameW * 0.5f, 0f),
                new Vector3(0.024f, FrameW, BuildingSpec.ElevatorDoorWidth + FrameW * 2f), _mats.AluminumMetal, false);
            // Jamb returns lining the opening through the wall thickness
            MeshHelper.CreateBox($"ElevReveal_L_{floorIndex}", portal.transform,
                new Vector3(0f, doorH * 0.5f, -half + 0.01f), new Vector3(WallT, doorH, 0.02f), _mats.AluminumMetal, false);
            MeshHelper.CreateBox($"ElevReveal_R_{floorIndex}", portal.transform,
                new Vector3(0f, doorH * 0.5f, half - 0.01f), new Vector3(WallT, doorH, 0.02f), _mats.AluminumMetal, false);
            // Threshold sill
            MeshHelper.CreateBox($"ElevSill_{floorIndex}", portal.transform,
                new Vector3(face + 0.04f, 0.006f, 0f),
                new Vector3(WallT + 0.12f, 0.012f, BuildingSpec.ElevatorDoorWidth), _mats.AluminumMetal, false);
            // Hall lantern / floor indicator centred above the door
            MeshHelper.CreateBox($"ElevIndicator_{floorIndex}", portal.transform,
                new Vector3(face - 0.015f, doorH + FrameW + 0.17f, 0f),
                new Vector3(0.03f, 0.14f, 0.40f), _mats.DarkMetal, false);
            MeshHelper.CreateBox($"ElevIndicatorLight_{floorIndex}", portal.transform,
                new Vector3(face - 0.032f, doorH + FrameW + 0.17f, 0f),
                new Vector3(0.006f, 0.06f, 0.22f), _mats.FluorescentGlow, false);

            // Landing doors (positions must match ElevatorController: ±0.275 closed)
            GameObject dL = MeshHelper.CreateBox($"ShaftDoorL_{floorIndex}", portal.transform,
                new Vector3(0.02f, doorH * 0.5f, -0.275f),
                new Vector3(0.04f, doorH, 0.55f), _mats.CreamElevatorDoor);
            GameObject dR = MeshHelper.CreateBox($"ShaftDoorR_{floorIndex}", portal.transform,
                new Vector3(0.02f, doorH * 0.5f, 0.275f),
                new Vector3(0.04f, doorH, 0.55f), _mats.CreamElevatorDoor);

            doorL = dL.transform;
            doorR = dR.transform;
        }

        public void BuildStaircases(Transform parent)
        {
            GameObject stairs = MeshHelper.CreateGroup("Staircases", parent);

            for (int f = 0; f < BuildingSpec.FloorCount - 1; f++)
            {
                BuildStairFlightPair(stairs.transform, $"MainStair_F{f}",
                    BuildingSpec.FloorY(f),
                    BuildingSpec.MainStairMinX, BuildingSpec.MainStairMaxX,
                    BuildingSpec.MainStairMinZ, BuildingSpec.MainStairMaxZ,
                    f == BuildingSpec.FloorCount - 2);
            }

            // Floor 4 to Roof access staircase with turn and rooftop caseta with interactive wooden door
            BuildRoofAccessStaircase(stairs.transform);
        }

        private void BuildStairFlightPair(Transform parent, string name, float baseY, float minX, float maxX, float minZ, float maxZ, bool isTopFlight)
        {
            GameObject group = MeshHelper.CreateGroup(name, parent);
            float midY = baseY + BuildingSpec.FloorHeight * 0.5f;
            float topY = baseY + BuildingSpec.FloorHeight;
            float widthX = maxX - minX;
            float lengthZ = maxZ - minZ;
            float laneW = lengthZ * 0.5f;
            float landingDepth = 1.45f;
            float runLength = widthX - landingDepth;
            float midZ = (minZ + maxZ) * 0.5f;
            float runMidX = (minX + landingDepth + maxX) * 0.5f;

            // Outer left landing wall with notice board (photos 14, 19, 29, 31)
            MeshHelper.CreateBox("StairOuterWall", group.transform,
                new Vector3(minX, baseY + BuildingSpec.FloorHeight * 0.5f, midZ),
                new Vector3(BuildingSpec.WallThickness, BuildingSpec.FloorHeight, lengthZ), _mats.WarmWall);

            // Intermediate mid-flight resting landing on the left side (X = minX..minX+landingDepth)
            // Monolithic reinforced concrete landing slab with polished granite finish
            MeshHelper.CreateBox("MidLanding", group.transform,
                new Vector3(minX + landingDepth * 0.5f, midY - 0.10f, midZ),
                new Vector3(landingDepth, 0.20f, lengthZ), _mats.GraniteSpeckled);

            // Concrete underside soffit of intermediate landing
            MeshHelper.CreateBox("MidLanding_Soffit", group.transform,
                new Vector3(minX + landingDepth * 0.5f, midY - 0.22f, midZ),
                new Vector3(landingDepth, 0.04f, lengthZ), _mats.WhiteConcrete);

            // Structural concrete support columns under intermediate landing
            float colH = (midY - 0.24f) - baseY;
            float colCenterY = baseY + colH * 0.5f;
            if (colH > 0.30f)
            {
                MeshHelper.CreateBox("LandingColumn_Front", group.transform,
                    new Vector3(minX + 0.25f, colCenterY, minZ + 0.25f),
                    new Vector3(0.35f, colH, 0.35f), _mats.WhiteConcrete);
                MeshHelper.CreateBox("LandingColumn_Rear", group.transform,
                    new Vector3(minX + 0.25f, colCenterY, maxZ - 0.25f),
                    new Vector3(0.35f, colH, 0.35f), _mats.WhiteConcrete);
                MeshHelper.CreateBox("LandingColumn_Center", group.transform,
                    new Vector3(minX + landingDepth - 0.20f, colCenterY, midZ),
                    new Vector3(0.35f, colH, 0.35f), _mats.WhiteConcrete);
            }

            int stepsPerFlight = 10;
            float stepRise = (BuildingSpec.FloorHeight * 0.5f) / stepsPerFlight;
            float stepRun = runLength / stepsPerFlight;

            float flightAngle = Mathf.Atan2(BuildingSpec.FloorHeight * 0.5f, runLength) * Mathf.Rad2Deg;
            float flightHyp = Mathf.Sqrt(Mathf.Pow(BuildingSpec.FloorHeight * 0.5f, 2) + runLength * runLength);

            // Flight 1: Upward flight from corridor (maxX) toward left landing (minX + landingDepth) on front lane
            float lane1Z = minZ + laneW * 0.5f;
            GameObject rampUp = MeshHelper.CreateSlopedPanel("SmoothRampUp", group.transform,
                new Vector3(runMidX, baseY + BuildingSpec.FloorHeight * 0.25f, lane1Z),
                new Vector3(laneW - 0.05f, 0.08f, flightHyp),
                new Vector3(-flightAngle, -90f, 0f), _mats.GraniteSpeckled);
            var rendUp = rampUp.GetComponent<MeshRenderer>();
            if (rendUp != null) rendUp.enabled = false;

            // Monolithic reinforced concrete waist slab (intradós continuo de hormigón)
            MeshHelper.CreateSlopedPanel("Flight1Soffit", group.transform,
                new Vector3(runMidX, baseY + BuildingSpec.FloorHeight * 0.25f - 0.12f, lane1Z),
                new Vector3(laneW - 0.06f, 0.24f, flightHyp),
                new Vector3(-flightAngle, -90f, 0f), _mats.WhiteConcrete);

            for (int s = 0; s < stepsPerFlight; s++)
            {
                float sy = baseY + (s + 0.5f) * stepRise;
                float sx = maxX - (s + 0.5f) * stepRun;
                MeshHelper.CreateBox($"StepUp_{s}", group.transform,
                    new Vector3(sx, sy, lane1Z), new Vector3(stepRun + 0.04f, stepRise, laneW - 0.04f), _mats.GraniteSpeckled, false);
            }

            // Flight 2: Return flight from left landing (minX + landingDepth) back toward corridor/elevators (maxX)
            float lane2Z = maxZ - laneW * 0.5f;
            GameObject rampRet = MeshHelper.CreateSlopedPanel("SmoothRampReturn", group.transform,
                new Vector3(runMidX, midY + BuildingSpec.FloorHeight * 0.25f, lane2Z),
                new Vector3(laneW - 0.05f, 0.08f, flightHyp),
                new Vector3(flightAngle, -90f, 0f), _mats.GraniteSpeckled);
            var rendRet = rampRet.GetComponent<MeshRenderer>();
            if (rendRet != null) rendRet.enabled = false;

            // Monolithic reinforced concrete waist slab (intradós continuo de hormigón)
            MeshHelper.CreateSlopedPanel("Flight2Soffit", group.transform,
                new Vector3(runMidX, midY + BuildingSpec.FloorHeight * 0.25f - 0.12f, lane2Z),
                new Vector3(laneW - 0.06f, 0.24f, flightHyp),
                new Vector3(flightAngle, -90f, 0f), _mats.WhiteConcrete);

            for (int s = 0; s < stepsPerFlight; s++)
            {
                float sy = midY + (s + 0.5f) * stepRise;
                float sx = (minX + landingDepth) + (s + 0.5f) * stepRun;
                MeshHelper.CreateBox($"StepReturn_{s}", group.transform,
                    new Vector3(sx, sy, lane2Z), new Vector3(stepRun + 0.04f, stepRise, laneW - 0.04f), _mats.GraniteSpeckled, false);
            }

            // Sloped handrails with varnished wood caps & aluminum balusters along X flights
            BuildSlopedHandrailX(group.transform, "CenterRail_F1", runMidX, baseY + BuildingSpec.FloorHeight * 0.25f + 0.92f, midZ, flightHyp, -flightAngle);
            BuildSlopedHandrailX(group.transform, "CenterRail_F2", runMidX, midY + BuildingSpec.FloorHeight * 0.25f + 0.92f, midZ, flightHyp, flightAngle);
            BuildSlopedHandrailX(group.transform, "FrontRail_F1", runMidX, baseY + BuildingSpec.FloorHeight * 0.25f + 0.92f, minZ + 0.06f, flightHyp, -flightAngle);
            BuildSlopedHandrailX(group.transform, "RearRail_F2", runMidX, midY + BuildingSpec.FloorHeight * 0.25f + 0.92f, maxZ - 0.06f, flightHyp, flightAngle);

            for (int p = 0; p <= 3; p++)
            {
                float t = p / 3f;
                float px = Mathf.Lerp(maxX, minX + landingDepth, t);
                float py1 = Mathf.Lerp(baseY, midY, t) + 0.48f;
                float py2 = Mathf.Lerp(topY, midY, t) + 0.48f;
                MeshHelper.CreateBox($"PostC1_{p}", group.transform, new Vector3(px, py1, midZ), new Vector3(0.05f, 0.96f, 0.05f), _mats.AluminumMetal, false);
                if (p > 0)
                {
                    MeshHelper.CreateBox($"PostC2_{p}", group.transform, new Vector3(px, py2, midZ), new Vector3(0.05f, 0.96f, 0.05f), _mats.AluminumMetal, false);
                }
                MeshHelper.CreateBox($"PostF1_{p}", group.transform, new Vector3(px, py1, minZ + 0.06f), new Vector3(0.05f, 0.96f, 0.05f), _mats.AluminumMetal, false);
                MeshHelper.CreateBox($"PostR2_{p}", group.transform, new Vector3(px, py2, maxZ - 0.06f), new Vector3(0.05f, 0.96f, 0.05f), _mats.AluminumMetal, false);
            }

            // Safety guardrail corner section along maxX on Floor 4, protecting the corner while leaving the passage into the roof stair clear
            if (isTopFlight)
            {
                MeshHelper.CreateBox("UpperFlight1GuardRail", group.transform,
                    new Vector3(maxX, topY + 0.52f, minZ + 0.35f),
                    new Vector3(0.08f, 1.05f, 0.70f), _mats.AluminumMetal, true);
                MeshHelper.CreateBox("UpperFlight1WoodCap", group.transform,
                    new Vector3(maxX, topY + 1.06f, minZ + 0.35f),
                    new Vector3(0.12f, 0.06f, 0.70f), _mats.WoodBrown, false);
            }
        }

        public void BuildRoofAccessStaircase(Transform parent)
        {
            GameObject roofStair = MeshHelper.CreateGroup("RoofAccessStaircase", parent);

            float f4Y = BuildingSpec.FloorY(4); // 15.20m
            float roofY = BuildingSpec.FloorY(5); // 19.00m
            float midY = f4Y + (roofY - f4Y) * 0.5f; // 17.10m
            float minX = BuildingSpec.MainStairMinX; // -7.45m
            float maxX = BuildingSpec.MainStairMaxX; // -2.65m
            float landingDepth = 1.40f;
            float landingX = minX + landingDepth; // -6.05m
            float runLength = Mathf.Abs(maxX - landingX); // 3.40m

            float stairLaneW = 1.10f; // Narrower service stair (user spec: "menos angosta que la usual")
            float lane1Z = 6.65f; // Center of Flight 1
            float lane2Z = 7.85f; // Center of Flight 2
            float landingMidZ = (lane1Z + lane2Z) * 0.5f; // 7.25f
            float landingLenZ = (lane2Z + stairLaneW * 0.5f) - (lane1Z - stairLaneW * 0.5f); // 2.30m

            int stepsPerFlight = 10;
            float stepRise = (roofY - f4Y) * 0.5f / stepsPerFlight; // 0.19m
            float stepRun = runLength / stepsPerFlight; // 0.34m
            float flightAngle = Mathf.Atan2((roofY - f4Y) * 0.5f, runLength) * Mathf.Rad2Deg;
            float flightHyp = Mathf.Sqrt(Mathf.Pow((roofY - f4Y) * 0.5f, 2) + runLength * runLength);
            float runMidX = (landingX + maxX) * 0.5f;

            // Intermediate resting landing with 180-degree turn ("da un giro") at Y = 17.10m
            MeshHelper.CreateBox("RoofStair_MidLanding", roofStair.transform,
                new Vector3(minX + landingDepth * 0.5f, midY - 0.10f, landingMidZ),
                new Vector3(landingDepth, 0.20f, landingLenZ + 0.20f), _mats.GraniteSpeckled);
            MeshHelper.CreateBox("RoofStair_MidLanding_Soffit", roofStair.transform,
                new Vector3(minX + landingDepth * 0.5f, midY - 0.22f, landingMidZ),
                new Vector3(landingDepth, 0.04f, landingLenZ + 0.20f), _mats.WhiteConcrete);

            // Concrete columns supporting intermediate landing
            float colH = midY - 0.24f - f4Y;
            MeshHelper.CreateBox("RoofStair_Col_Front", roofStair.transform,
                new Vector3(minX + 0.20f, f4Y + colH * 0.5f, lane1Z - stairLaneW * 0.5f + 0.20f),
                new Vector3(0.30f, colH, 0.30f), _mats.WhiteConcrete);
            MeshHelper.CreateBox("RoofStair_Col_Rear", roofStair.transform,
                new Vector3(minX + 0.20f, f4Y + colH * 0.5f, lane2Z + stairLaneW * 0.5f - 0.20f),
                new Vector3(0.30f, colH, 0.30f), _mats.WhiteConcrete);

            // Flight 1: Upward from Floor 4 corridor (maxX = -2.65m) toward landing (minX + landingDepth)
            GameObject ramp1 = MeshHelper.CreateSlopedPanel("RoofStair_RampUp", roofStair.transform,
                new Vector3(runMidX, f4Y + (roofY - f4Y) * 0.25f, lane1Z),
                new Vector3(stairLaneW - 0.04f, 0.08f, flightHyp),
                new Vector3(-flightAngle, -90f, 0f), _mats.GraniteSpeckled);
            var r1 = ramp1.GetComponent<MeshRenderer>();
            if (r1 != null) r1.enabled = false;

            MeshHelper.CreateSlopedPanel("RoofStair_Flight1_Soffit", roofStair.transform,
                new Vector3(runMidX, f4Y + (roofY - f4Y) * 0.25f - 0.12f, lane1Z),
                new Vector3(stairLaneW - 0.04f, 0.20f, flightHyp),
                new Vector3(-flightAngle, -90f, 0f), _mats.WhiteConcrete);

            for (int s = 0; s < stepsPerFlight; s++)
            {
                float sy = f4Y + (s + 0.5f) * stepRise;
                float sx = maxX - (s + 0.5f) * stepRun;
                MeshHelper.CreateBox($"RoofStepUp_{s}", roofStair.transform,
                    new Vector3(sx, sy, lane1Z), new Vector3(stepRun + 0.03f, stepRise, stairLaneW - 0.04f), _mats.GraniteSpeckled, false);
            }

            // Flight 2: Return flight from landing (minX + landingDepth) toward roof level (maxX)
            GameObject ramp2 = MeshHelper.CreateSlopedPanel("RoofStair_RampReturn", roofStair.transform,
                new Vector3(runMidX, midY + (roofY - f4Y) * 0.25f, lane2Z),
                new Vector3(stairLaneW - 0.04f, 0.08f, flightHyp),
                new Vector3(flightAngle, -90f, 0f), _mats.GraniteSpeckled);
            var r2 = ramp2.GetComponent<MeshRenderer>();
            if (r2 != null) r2.enabled = false;

            MeshHelper.CreateSlopedPanel("RoofStair_Flight2_Soffit", roofStair.transform,
                new Vector3(runMidX, midY + (roofY - f4Y) * 0.25f - 0.12f, lane2Z),
                new Vector3(stairLaneW - 0.04f, 0.20f, flightHyp),
                new Vector3(flightAngle, -90f, 0f), _mats.WhiteConcrete);

            for (int s = 0; s < stepsPerFlight; s++)
            {
                float sy = midY + (s + 0.5f) * stepRise;
                float sx = landingX + (s + 0.5f) * stepRun;
                MeshHelper.CreateBox($"RoofStepReturn_{s}", roofStair.transform,
                    new Vector3(sx, sy, lane2Z), new Vector3(stepRun + 0.03f, stepRise, stairLaneW - 0.04f), _mats.GraniteSpeckled, false);
            }

            // Handrails for Flight 1 and Flight 2
            BuildSlopedHandrailX(roofStair.transform, "RoofRail_Flight1", runMidX, f4Y + (roofY - f4Y) * 0.25f + 0.90f, lane1Z - stairLaneW * 0.5f + 0.05f, flightHyp, -flightAngle);
            BuildSlopedHandrailX(roofStair.transform, "RoofRail_Flight2", runMidX, midY + (roofY - f4Y) * 0.25f + 0.90f, lane2Z + stairLaneW * 0.5f - 0.05f, flightHyp, flightAngle);
            BuildSlopedHandrailX(roofStair.transform, "RoofRail_Center1", runMidX, f4Y + (roofY - f4Y) * 0.25f + 0.90f, (lane1Z + lane2Z) * 0.5f, flightHyp, -flightAngle);
            BuildSlopedHandrailX(roofStair.transform, "RoofRail_Center2", runMidX, midY + (roofY - f4Y) * 0.25f + 0.90f, (lane1Z + lane2Z) * 0.5f, flightHyp, flightAngle);

            // Floor 4 approach walkway slab (connecting Floor 4 lobby to Flight 1)
            MeshHelper.CreateBox("RoofStair_F4_Walkway", roofStair.transform,
                new Vector3(maxX + 0.45f, f4Y - 0.08f, lane1Z),
                new Vector3(1.10f, 0.16f, stairLaneW + 0.20f), _mats.GraniteSpeckled);

            // Top arrival landing at roof level inside bulkhead (Y = 19.00m)
            float topLandingLenX = 1.80f;
            float topLandingCenterX = maxX + topLandingLenX * 0.5f; // -1.75f
            MeshHelper.CreateBox("RoofStair_TopLanding", roofStair.transform,
                new Vector3(topLandingCenterX, roofY - 0.10f, lane2Z),
                new Vector3(topLandingLenX, 0.20f, stairLaneW + 0.40f), _mats.GraniteSpeckled);

            // =========================================================================
            // ROOFTOP BULKHEAD CASETA WITH INTERACTIVE WOODEN DOOR (Tower_MainStairBulkhead)
            // =========================================================================
            GameObject bulkhead = MeshHelper.CreateGroup("Tower_MainStairBulkhead", roofStair.transform);
            float bhBaseY = roofY;
            float bhHeight = 2.80f;
            float bhMidY = bhBaseY + bhHeight * 0.5f;

            float bhMinX = minX - 0.15f; // -7.60m
            float bhMaxX = -0.75f;        // -0.75m
            float bhMinZ = BuildingSpec.MainStairMinZ - 0.15f; // 5.65m
            float bhMaxZ = BuildingSpec.MainStairMaxZ + 0.15f; // 11.45m
            float bhWidthX = bhMaxX - bhMinX;
            float bhLenZ = bhMaxZ - bhMinZ;
            float bhMidX = (bhMinX + bhMaxX) * 0.5f;
            float bhMidZ = (bhMinZ + bhMaxZ) * 0.5f;

            // Enclosure walls:
            MeshHelper.CreateBox("BH_Wall_West", bulkhead.transform,
                new Vector3(bhMinX, bhMidY, bhMidZ), new Vector3(0.25f, bhHeight, bhLenZ), _mats.WhiteConcrete);
            MeshHelper.CreateBox("BH_Wall_South", bulkhead.transform,
                new Vector3(bhMidX, bhMidY, bhMinZ), new Vector3(bhWidthX, bhHeight, 0.25f), _mats.WhiteConcrete);
            MeshHelper.CreateBox("BH_Wall_North", bulkhead.transform,
                new Vector3(bhMidX, bhMidY, bhMaxZ), new Vector3(bhWidthX, bhHeight, 0.25f), _mats.WhiteConcrete);

            // East wall facing open roof deck - contains doorway at lane2Z
            float doorZ = lane2Z;
            float doorW = 1.05f;
            float doorH = 2.20f;
            float wallEastS_Len = (doorZ - doorW * 0.5f) - bhMinZ;
            float wallEastN_Len = bhMaxZ - (doorZ + doorW * 0.5f);

            MeshHelper.CreateBox("BH_Wall_East_S", bulkhead.transform,
                new Vector3(bhMaxX, bhMidY, bhMinZ + wallEastS_Len * 0.5f),
                new Vector3(0.25f, bhHeight, wallEastS_Len), _mats.WhiteConcrete);
            MeshHelper.CreateBox("BH_Wall_East_N", bulkhead.transform,
                new Vector3(bhMaxX, bhMidY, bhMaxZ - wallEastN_Len * 0.5f),
                new Vector3(0.25f, bhHeight, wallEastN_Len), _mats.WhiteConcrete);

            float headH = bhHeight - doorH;
            MeshHelper.CreateBox("BH_Wall_East_Header", bulkhead.transform,
                new Vector3(bhMaxX, bhBaseY + doorH + headH * 0.5f, doorZ),
                new Vector3(0.25f, headH, doorW), _mats.WhiteConcrete);

            // Concrete roof cap slab with coping over caseta
            MeshHelper.CreateBox("BH_RoofCap", bulkhead.transform,
                new Vector3(bhMidX, bhBaseY + bhHeight + 0.10f, bhMidZ),
                new Vector3(bhWidthX + 0.35f, 0.20f, bhLenZ + 0.35f), _mats.PorticoGray);

            // Door frame reveals
            MeshHelper.CreateBox("RoofDoor_FrameL", bulkhead.transform,
                new Vector3(bhMaxX, bhBaseY + doorH * 0.5f, doorZ - doorW * 0.5f + 0.03f),
                new Vector3(0.28f, doorH, 0.08f), _mats.WoodBrown);
            MeshHelper.CreateBox("RoofDoor_FrameR", bulkhead.transform,
                new Vector3(bhMaxX, bhBaseY + doorH * 0.5f, doorZ + doorW * 0.5f - 0.03f),
                new Vector3(0.28f, doorH, 0.08f), _mats.WoodBrown);
            MeshHelper.CreateBox("RoofDoor_FrameTop", bulkhead.transform,
                new Vector3(bhMaxX, bhBaseY + doorH - 0.03f, doorZ),
                new Vector3(0.28f, 0.06f, doorW), _mats.WoodBrown);

            // Interactive wooden roof door (USER SPECIFICATION: puerta de madera que abriendola puede subir al techo)
            GameObject doorPivot = MeshHelper.CreateGroup("RoofDoorPivot", bulkhead.transform,
                new Vector3(bhMaxX, bhBaseY, doorZ - doorW * 0.5f + 0.06f));
            doorPivot.AddComponent<DoorHingeAnchor>().openAngle = -90f; // swings outward onto roof deck

            MeshHelper.CreateBox("DoorLeaf", doorPivot.transform,
                new Vector3(0f, doorH * 0.5f, (doorW - 0.10f) * 0.5f),
                new Vector3(0.06f, doorH - 0.04f, doorW - 0.10f), _mats.DarkWoodDoor);

            // Wooden plank battens
            MeshHelper.CreateBox("DoorBatten_Top", doorPivot.transform,
                new Vector3(0.04f, doorH * 0.82f, (doorW - 0.10f) * 0.5f),
                new Vector3(0.02f, 0.14f, doorW - 0.14f), _mats.WoodBrown, false);
            MeshHelper.CreateBox("DoorBatten_Mid", doorPivot.transform,
                new Vector3(0.04f, doorH * 0.50f, (doorW - 0.10f) * 0.5f),
                new Vector3(0.02f, 0.14f, doorW - 0.14f), _mats.WoodBrown, false);
            MeshHelper.CreateBox("DoorBatten_Bot", doorPivot.transform,
                new Vector3(0.04f, doorH * 0.18f, (doorW - 0.10f) * 0.5f),
                new Vector3(0.02f, 0.14f, doorW - 0.14f), _mats.WoodBrown, false);

            // Door handle with latch
            MeshHelper.CreateBox("DoorHandle", doorPivot.transform,
                new Vector3(0.05f, 1.05f, doorW - 0.22f),
                new Vector3(0.06f, 0.16f, 0.04f), _mats.AluminumMetal, false);

            // Interior light inside the stair caseta
            InteriorLightingHelper.AddCeilingLight(bulkhead.transform,
                new Vector3(bhMidX, bhBaseY + bhHeight - 0.15f, landingMidZ), _mats.FluorescentGlow, true, true);
        }

        private void BuildSlopedHandrailX(Transform parent, string name, float midX, float midY, float z, float length, float pitchDeg)
        {
            MeshHelper.CreateSlopedPanel($"{name}_Bar", parent,
                new Vector3(midX, midY - 0.10f, z),
                new Vector3(0.05f, 0.05f, length),
                new Vector3(pitchDeg, -90f, 0f), _mats.AluminumMetal);
            MeshHelper.CreateSlopedPanel($"{name}_Cap", parent,
                new Vector3(midX, midY + 0.02f, z),
                new Vector3(0.09f, 0.05f, length),
                new Vector3(pitchDeg, -90f, 0f), _mats.WoodBrown);
        }
    }
}
