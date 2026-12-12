using UnityEngine;

namespace FicctModulo236.Architecture
{
    public sealed partial class CampusSiteBuilder
    {
    private void BuildCoveredWalkway(Transform parent)
            {
                GameObject walkway = MeshHelper.CreateGroup("EastWalkwayCanopy", parent);
                float centerX = 20.2f;
                float startZ = -5.0f;
                float endZ = 46.0f;
                float width = 3.0f;
                float postRadius = 0.045f;
                float postHeight = 2.45f;

                // Structural bays
                for (float z = startZ; z <= endZ; z += 4.25f)
                {
                    float leftX = centerX - width * 0.5f;
                    float rightX = centerX + width * 0.5f;

                    // Concrete plinths at post bases
                    MeshHelper.CreateBox($"Plinth_L_{z:0}", walkway.transform,
                        new Vector3(leftX, -0.06f, z), new Vector3(0.32f, 0.42f, 0.32f), _mats.LightGreyConcrete);
                    MeshHelper.CreateBox($"Plinth_R_{z:0}", walkway.transform,
                        new Vector3(rightX, -0.06f, z), new Vector3(0.32f, 0.42f, 0.32f), _mats.LightGreyConcrete);

                    // Round tubular steel columns
                    MeshHelper.CreateCylinder($"Post_L_{z:0}", walkway.transform,
                        new Vector3(leftX, 1.30f, z), new Vector3(postRadius * 2f, postHeight * 0.5f, postRadius * 2f), _mats.AluminumMetal);
                    MeshHelper.CreateCylinder($"Post_R_{z:0}", walkway.transform,
                        new Vector3(rightX, 1.30f, z), new Vector3(postRadius * 2f, postHeight * 0.5f, postRadius * 2f), _mats.AluminumMetal);

                    // Transverse tie beam
                    MeshHelper.CreateBox($"TieBeam_{z:0}", walkway.transform,
                        new Vector3(centerX, postHeight + 0.05f, z), new Vector3(width, 0.06f, 0.06f), _mats.DarkMetal);

                    // Center vertical truss strut
                    MeshHelper.CreateBox($"TrussStrut_{z:0}", walkway.transform,
                        new Vector3(centerX, postHeight + 0.28f, z), new Vector3(0.05f, 0.40f, 0.05f), _mats.DarkMetal);

                    // Diagonal truss rafters
                    MeshHelper.CreateSlopedPanel($"Rafter_L_{z:0}", walkway.transform,
                        new Vector3(centerX - width * 0.25f, postHeight + 0.26f, z),
                        new Vector3(width * 0.52f, 0.05f, 0.05f), new Vector3(0f, 0f, 15f), _mats.DarkMetal);
                    MeshHelper.CreateSlopedPanel($"Rafter_R_{z:0}", walkway.transform,
                        new Vector3(centerX + width * 0.25f, postHeight + 0.26f, z),
                        new Vector3(width * 0.52f, 0.05f, 0.05f), new Vector3(0f, 0f, -15f), _mats.DarkMetal);
                }

                float len = endZ - startZ + 1.2f;
                float midZ = (startZ + endZ) * 0.5f;
                float slopeWidth = (width * 0.5f) + 0.20f; // overhang

                // Longitudinal roof purlins (correas)
                MeshHelper.CreateBox("Purlin_Apex", walkway.transform,
                    new Vector3(centerX, postHeight + 0.48f, midZ), new Vector3(0.06f, 0.06f, len), _mats.DarkMetal);
                MeshHelper.CreateBox("Purlin_Eaves_L", walkway.transform,
                    new Vector3(centerX - width * 0.5f, postHeight + 0.10f, midZ), new Vector3(0.06f, 0.06f, len), _mats.DarkMetal);
                MeshHelper.CreateBox("Purlin_Eaves_R", walkway.transform,
                    new Vector3(centerX + width * 0.5f, postHeight + 0.10f, midZ), new Vector3(0.06f, 0.06f, len), _mats.DarkMetal);

                // Gabled Galvanized Corrugated Metal Roof (Fotos 53, 54, 64)
                MeshHelper.CreateSlopedPanel("Roof_Slope_West", walkway.transform,
                    new Vector3(centerX - slopeWidth * 0.48f, postHeight + 0.32f, midZ),
                    new Vector3(slopeWidth, 0.04f, len), new Vector3(0f, 0f, 15f), _mats.CorrugatedRoof);

                MeshHelper.CreateSlopedPanel("Roof_Slope_East", walkway.transform,
                    new Vector3(centerX + slopeWidth * 0.48f, postHeight + 0.32f, midZ),
                    new Vector3(slopeWidth, 0.04f, len), new Vector3(0f, 0f, -15f), _mats.CorrugatedRoof);

                MeshHelper.CreateBox("Roof_RidgeCap", walkway.transform,
                    new Vector3(centerX, postHeight + 0.52f, midZ), new Vector3(0.32f, 0.03f, len), _mats.CorrugatedRoof);

                // Walkway Benches along the path
                for (float z = startZ + 6.0f; z <= endZ - 6.0f; z += 12.0f)
                {
                    _propsBuilder.BuildWroughtIronBench(walkway.transform, new Vector3(centerX + 0.95f, -0.27f, z), -90f);
                }

                // Campus signs and recycling station along the walkway
                _propsBuilder.BuildSpeedSign(walkway.transform, new Vector3(centerX + 1.70f, -0.27f, -3.5f));
                _propsBuilder.BuildRecyclingStation(walkway.transform, new Vector3(centerX + 1.80f, -0.27f, 1.0f));
            }
    }
}
