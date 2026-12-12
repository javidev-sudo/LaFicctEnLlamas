using UnityEngine;

namespace FicctModulo236.Architecture
{
    public sealed partial class CampusSiteBuilder
    {
    private void BuildOutdoorStudyArea(Transform parent)
            {
                GameObject study = MeshHelper.CreateGroup("StudyArea", parent);

                // 6 Heavy monolithic concrete study tables with terracotta tops and benches (Photos 66, 67)
                Vector3[] tablePositions =
                {
                    new Vector3(-15.5f, -0.27f, 11.0f),
                    new Vector3(-22.0f, -0.27f, 16.0f),
                    new Vector3(-15.0f, -0.27f, 23.5f),
                    new Vector3(-22.5f, -0.27f, 29.0f),
                    new Vector3(-15.5f, -0.27f, 36.5f),
                    new Vector3(-22.0f, -0.27f, 43.0f)
                };
                for (int i = 0; i < tablePositions.Length; i++)
                {
                    _propsBuilder.BuildHeavyConcreteStudyTable(study.transform, tablePositions[i]);
                }

                // Low rectangular perimeter concrete seat walls with terracotta caps (Photo 66)
                MeshHelper.CreateBox("LowSeatWall_1", study.transform,
                    new Vector3(-26.0f, -0.10f, 18.0f), new Vector3(0.50f, 0.40f, 3.50f), _mats.LightGreyConcrete);
                MeshHelper.CreateBox("LowSeatCap_1", study.transform,
                    new Vector3(-26.0f, 0.12f, 18.0f), new Vector3(0.60f, 0.05f, 3.60f), _mats.StudyTableTerracotta);

                MeshHelper.CreateBox("LowSeatWall_2", study.transform,
                    new Vector3(-26.0f, -0.10f, 32.0f), new Vector3(0.50f, 0.40f, 3.50f), _mats.LightGreyConcrete);
                MeshHelper.CreateBox("LowSeatCap_2", study.transform,
                    new Vector3(-26.0f, 0.12f, 32.0f), new Vector3(0.60f, 0.05f, 3.60f), _mats.StudyTableTerracotta);

                // Tropical ornamental garden bushes along the west perimeter
                _foliageBuilder.BuildGardenBush(study.transform, new Vector3(-26.0f, -0.27f, 14.5f), 0.75f, 0.85f, 1); // Variegated Croton
                _foliageBuilder.BuildGardenBush(study.transform, new Vector3(-26.0f, -0.27f, 21.5f), 0.80f, 0.90f, 2); // Flowering Ixora
                _foliageBuilder.BuildGardenBush(study.transform, new Vector3(-26.0f, -0.27f, 28.5f), 0.75f, 0.85f, 1); // Variegated Croton
                _foliageBuilder.BuildGardenBush(study.transform, new Vector3(-26.0f, -0.27f, 35.5f), 0.80f, 0.90f, 2); // Flowering Ixora
            }
    }
}
