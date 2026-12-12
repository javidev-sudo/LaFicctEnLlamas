using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Reusable builder for campus outdoor furniture, signage, waste stations, and street lamps.
    /// </summary>
    public sealed class CampusPropsBuilder
    {
        private readonly MaterialLibrary _mats;

        public CampusPropsBuilder(MaterialLibrary mats)
        {
            _mats = mats;
        }

        public void BuildWroughtIronBench(Transform parent, Vector3 pos, float rotY)
        {
            GameObject bench = MeshHelper.CreateGroup("IronWoodBench", parent, pos);
            bench.transform.localEulerAngles = new Vector3(0f, rotY, 0f);

            for (int s = 0; s < 4; s++)
            {
                MeshHelper.CreateBox($"SeatSlat_{s}", bench.transform,
                    new Vector3(0f, 0.44f, -0.15f + s * 0.10f), new Vector3(1.70f, 0.035f, 0.08f), _mats.WoodBrown);
            }
            for (int b = 0; b < 3; b++)
            {
                MeshHelper.CreateBox($"BackSlat_{b}", bench.transform,
                    new Vector3(0f, 0.62f + b * 0.10f, -0.20f), new Vector3(1.70f, 0.08f, 0.035f), _mats.WoodBrown);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.76f;
                MeshHelper.CreateBox($"IronLegA_{side}", bench.transform,
                    new Vector3(x, 0.22f, 0.10f), new Vector3(0.05f, 0.44f, 0.05f), _mats.WroughtIron);
                MeshHelper.CreateBox($"IronLegB_{side}", bench.transform,
                    new Vector3(x, 0.22f, -0.18f), new Vector3(0.05f, 0.44f, 0.05f), _mats.WroughtIron);
                MeshHelper.CreateBox($"IronBackPost_{side}", bench.transform,
                    new Vector3(x, 0.65f, -0.22f), new Vector3(0.05f, 0.48f, 0.05f), _mats.WroughtIron);
                MeshHelper.CreateBox($"IronArmrest_{side}", bench.transform,
                    new Vector3(x, 0.54f, -0.04f), new Vector3(0.05f, 0.04f, 0.36f), _mats.WroughtIron);
            }
        }

        public void BuildSpeedSign(Transform parent, Vector3 pos)
        {
            GameObject sign = MeshHelper.CreateGroup("SpeedLimitSign", parent, pos);
            MeshHelper.CreateCylinder("Post", sign.transform,
                new Vector3(0f, 1.25f, 0f), new Vector3(0.05f, 1.25f, 0.05f), _mats.AluminumMetal);

            GameObject disc = MeshHelper.CreateCylinder("Disc", sign.transform,
                new Vector3(0f, 2.30f, 0f), new Vector3(0.50f, 0.02f, 0.50f), _mats.GetSignMaterial("20", Color.white, Color.black));
            disc.transform.localEulerAngles = new Vector3(90f, 0f, 0f);

            GameObject ring = MeshHelper.CreateCylinder("RedBorder", sign.transform,
                new Vector3(0f, 2.30f, -0.01f), new Vector3(0.54f, 0.015f, 0.54f), _mats.BolivianRed);
            ring.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
        }

        public void BuildRecyclingStation(Transform parent, Vector3 pos)
        {
            GameObject station = MeshHelper.CreateGroup("RecyclingStation", parent, pos);
            MeshHelper.CreateBox("BlueBin_Papel", station.transform,
                new Vector3(0f, 0.42f, 0f), new Vector3(0.42f, 0.84f, 0.42f), _mats.RoyalBlue);
            MeshHelper.CreateBox("YellowBin_Plastico", station.transform,
                new Vector3(0f, 0.42f, 0.55f), new Vector3(0.42f, 0.84f, 0.42f), _mats.BolivianYellow);
            MeshHelper.CreateBox("GreenBin_Organico", station.transform,
                new Vector3(0f, 0.42f, 1.10f), new Vector3(0.42f, 0.84f, 0.42f), _mats.BolivianGreen);
        }

        public void BuildHeavyConcreteStudyTable(Transform parent, Vector3 pos)
        {
            GameObject group = MeshHelper.CreateGroup("HeavyStudyTable", parent, pos);

            MeshHelper.CreateBox("TableTop", group.transform,
                new Vector3(0f, 0.75f, 0f), new Vector3(2.05f, 0.12f, 1.05f), _mats.StudyTableTerracotta);

            MeshHelper.CreateBox("LegPedestal_L", group.transform,
                new Vector3(-0.65f, 0.35f, 0f), new Vector3(0.24f, 0.70f, 0.85f), _mats.StudyTableTerracotta);
            MeshHelper.CreateBox("LegPedestal_R", group.transform,
                new Vector3(0.65f, 0.35f, 0f), new Vector3(0.24f, 0.70f, 0.85f), _mats.StudyTableTerracotta);

            for (int s = -1; s <= 1; s += 2)
            {
                float z = s * 0.90f;
                MeshHelper.CreateBox($"BenchSeat_{s}", group.transform,
                    new Vector3(0f, 0.45f, z), new Vector3(2.05f, 0.10f, 0.42f), _mats.StudyTableTerracotta);
                MeshHelper.CreateBox($"BenchBlock_L_{s}", group.transform,
                    new Vector3(-0.65f, 0.20f, z), new Vector3(0.24f, 0.40f, 0.36f), _mats.StudyTableTerracotta);
                MeshHelper.CreateBox($"BenchBlock_R_{s}", group.transform,
                    new Vector3(0.65f, 0.20f, z), new Vector3(0.24f, 0.40f, 0.36f), _mats.StudyTableTerracotta);
            }
        }

        public void BuildStreetLamp(Transform parent, Vector3 basePos)
        {
            GameObject lamp = MeshHelper.CreateGroup("StreetLamp", parent, basePos);
            MeshHelper.CreateCylinder("Pole", lamp.transform,
                new Vector3(0f, 3.2f, 0f), new Vector3(0.10f, 3.2f, 0.10f), _mats.AluminumMetal);
            MeshHelper.CreateBox("Fixture", lamp.transform,
                new Vector3(0f, 6.45f, 0.35f), new Vector3(0.28f, 0.12f, 0.70f), _mats.CharcoalGray, false);
        }
    }
}
