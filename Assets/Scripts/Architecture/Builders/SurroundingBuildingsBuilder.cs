using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Constructs surrounding campus context structures around Módulo 236:
    /// adjacent old faculty building, rear plaza sports court fence, and opposite Building 225.
    /// </summary>
    public sealed class SurroundingBuildingsBuilder
    {
        private readonly MaterialLibrary _mats;

        public SurroundingBuildingsBuilder(MaterialLibrary mats)
        {
            _mats = mats;
        }

        public void BuildAdjacentOldBuilding(Transform parent)
        {
            GameObject oldBldg = MeshHelper.CreateGroup("OldCampusBuilding_PlazaWest", parent);
            float wallX = -33.5f;
            float startZ = 8.0f;
            float length = 44.0f;
            float height = 8.5f;
            float depth = 14.0f;

            MeshHelper.CreateBox("MainVolume", oldBldg.transform,
                new Vector3(wallX - depth * 0.5f, height * 0.5f - 0.34f, startZ + length * 0.5f),
                new Vector3(depth, height, length), _mats.OldBuildingWall);

            MeshHelper.CreateBox("Parapet", oldBldg.transform,
                new Vector3(wallX, height - 0.20f, startZ + length * 0.5f),
                new Vector3(0.50f, 0.40f, length + 0.5f), _mats.LightGreyConcrete);

            float[] stairZ = { 16.0f, 32.0f };
            for (int s = 0; s < stairZ.Length; s++)
            {
                float zCenter = stairZ[s];
                MeshHelper.CreateSlopedPanel($"StairDiagonal_{s}", oldBldg.transform,
                    new Vector3(wallX + 1.10f, 4.0f, zCenter),
                    new Vector3(2.20f, 0.40f, 8.5f), new Vector3(32f, 0f, 0f), _mats.OldBuildingWall);

                MeshHelper.CreateBox($"StairWall_{s}", oldBldg.transform,
                    new Vector3(wallX + 1.10f, 3.2f, zCenter),
                    new Vector3(2.20f, 4.2f, 7.5f), _mats.OldBuildingWall);

                MeshHelper.CreateBox($"StairWindow_{s}", oldBldg.transform,
                    new Vector3(wallX + 2.22f, 3.8f, zCenter),
                    new Vector3(0.06f, 2.8f, 6.2f), _mats.ClearGlass, false);

                MeshHelper.CreateBox($"AcCompressor_{s}", oldBldg.transform,
                    new Vector3(wallX + 0.45f, 6.2f, zCenter - 2.8f),
                    new Vector3(0.48f, 0.52f, 0.78f), _mats.WhiteConcrete);
            }
        }

        public void BuildRearPlazaAndSportsCourt(Transform parent)
        {
            GameObject rear = MeshHelper.CreateGroup("RearPlazaAndFutsalCourt", parent);

            GameObject dish = MeshHelper.CreateGroup("SatelliteDishGroup", rear.transform,
                new Vector3(-11.55f, 3.40f, 28.0f));
            MeshHelper.CreateBox("WallBracket", dish.transform,
                new Vector3(0f, 0f, 0f), new Vector3(0.35f, 0.08f, 0.08f), _mats.DarkMetal);
            GameObject reflector = MeshHelper.CreateCylinder("Reflector", dish.transform,
                new Vector3(-0.35f, 0.20f, 0f), new Vector3(0.95f, 0.08f, 0.95f), _mats.SatelliteDishBlue, false);
            reflector.transform.localEulerAngles = new Vector3(45f, 90f, 0f);

            MeshHelper.CreateBox("LowBenchWall_1", rear.transform,
                new Vector3(-13.5f, 0.10f, 42.0f), new Vector3(1.20f, 0.40f, 0.42f), _mats.LightGreyConcrete);
            MeshHelper.CreateBox("LowBenchSeat_1", rear.transform,
                new Vector3(-13.5f, 0.32f, 42.0f), new Vector3(1.26f, 0.05f, 0.46f), _mats.StudyTableTerracotta);

            MeshHelper.CreateBox("LowBenchWall_2", rear.transform,
                new Vector3(-13.5f, 0.10f, 48.0f), new Vector3(1.20f, 0.40f, 0.42f), _mats.LightGreyConcrete);
            MeshHelper.CreateBox("LowBenchSeat_2", rear.transform,
                new Vector3(-13.5f, 0.32f, 48.0f), new Vector3(1.26f, 0.05f, 0.46f), _mats.StudyTableTerracotta);
        }

        public void BuildOppositeBuilding225(Transform parent)
        {
            GameObject b225 = MeshHelper.CreateGroup("Building225_AcrossRoad", parent);
            float zPos = -27.0f;
            float height = 13.5f;
            float length = 56.0f;
            float depth = 12.0f;

            MeshHelper.CreateBox("Volume", b225.transform,
                new Vector3(2.0f, height * 0.5f - 0.40f, zPos - depth * 0.5f),
                new Vector3(length, height, depth), _mats.WhiteConcrete);

            MeshHelper.CreateBox("GreyTowerCorner", b225.transform,
                new Vector3(-20.0f, height * 0.5f - 0.40f, zPos + 0.15f),
                new Vector3(10.0f, height + 0.4f, 0.40f), _mats.Building225Grey);

            MeshHelper.CreateBox("Sign_225", b225.transform,
                new Vector3(-20.0f, 10.8f, zPos + 0.40f),
                new Vector3(3.2f, 2.0f, 0.08f), _mats.GetSignMaterial("225", new Color(0.25f, 0.27f, 0.30f), Color.white));

            for (float y = 5.0f; y <= 11.0f; y += 3.2f)
            {
                MeshHelper.CreateBox($"RibbonWindow_{y:0}", b225.transform,
                    new Vector3(5.0f, y, zPos + 0.10f),
                    new Vector3(length - 16.0f, 1.50f, 0.10f), _mats.ClearGlass, false);
            }

            MeshHelper.CreateBox("FulBanner", b225.transform,
                new Vector3(-10.5f, 2.80f, zPos + 0.25f),
                new Vector3(12.0f, 1.40f, 0.10f), _mats.GetSignMaterial("INTEGRACION ACADEMICA FUL", new Color(0.12f, 0.50f, 0.22f), new Color(0.96f, 0.81f, 0.14f)));
        }
    }
}
