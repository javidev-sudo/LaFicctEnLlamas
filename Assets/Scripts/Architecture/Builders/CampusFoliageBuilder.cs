using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Reusable builder for campus landscaping:
    /// ornamental garden shrubs, manicured hedges, and 3D grass tufts.
    /// Matches the Santa Cruz de la Sierra UAGRM campus botanical landscape (Photos 34, 36, 53, 58, 64, 66, 67).
    /// </summary>
    public sealed class CampusFoliageBuilder
    {
        private readonly MaterialLibrary _mats;

        public CampusFoliageBuilder(MaterialLibrary mats)
        {
            _mats = mats;
        }

        private static bool TryInstantiateNaturePrefab(
            string assetPath,
            string instanceName,
            Transform parent,
            Vector3 basePos,
            float targetHeight,
            float nativeHeight)
        {
#if UNITY_EDITOR
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) return false;

            var inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (inst == null) return false;

            inst.name = instanceName;
            inst.transform.localPosition = basePos;
            float yaw = Mathf.Abs(basePos.x * 37.1f + basePos.z * 73.7f) % 360f;
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            float scale = Mathf.Clamp(targetHeight / Mathf.Max(0.1f, nativeHeight), 0.5f, 4.0f);
            inst.transform.localScale = Vector3.one * scale;
            return true;
#else
            return false;
#endif
        }

        #region Campus Shade Trees

        /// <summary>
        /// Builds a realistic broadleaf campus shade tree (procedural branching bark mesh + photo leaf cards).
        /// The root is named "CampusShadeTree" so scene tools can find it.
        /// </summary>
        public GameObject BuildCampusShadeTree(Transform parent, Vector3 basePos, float height, float crownRadius)
        {
            return RealisticTreeBuilder.Build(parent, "CampusShadeTree", basePos, height, crownRadius,
                _mats.TreeTrunk, _mats.FoliageGreen);
        }

        #endregion

        #region Garden Bushes & Manicured Hedges

        /// <summary>
        /// Builds an ornamental tropical shrub / garden bush:
        /// Style 0: Lush Green Ficus mound (FoliageGreen)
        /// Style 1: Variegated Gold/Green Croton (GardenBushVariegated)
        /// Style 2: Flowering Ixora / Bougainvillea (GardenBushFlowering)
        /// </summary>
        public void BuildGardenBush(Transform parent, Vector3 pos, float radius, float height, int style = 0)
        {
            if (TryInstantiateNaturePrefab(
                "Assets/Art/External/Quaternius/Nature/Processed/QuaterniusBush1Visual.prefab",
                "GardenBush",
                parent,
                pos,
                height,
                1.242f))
            {
                return;
            }

            GameObject bush = MeshHelper.CreateGroup("GardenBush", parent, pos);

            Material mat;
            switch (style)
            {
                case 1: mat = _mats.GardenBushVariegated; break;
                case 2: mat = _mats.GardenBushFlowering; break;
                default: mat = _mats.FoliageGreen; break;
            }

            // Central core mound
            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "BushCore";
            core.transform.SetParent(bush.transform, false);
            core.transform.localPosition = new Vector3(0f, height * 0.45f, 0f);
            core.transform.localScale = new Vector3(radius * 1.6f, height * 0.90f, radius * 1.6f);
            core.GetComponent<MeshRenderer>().sharedMaterial = mat;

            // 4 Surrounding organic satellite mounds
            for (int p = 0; p < 4; p++)
            {
                float angle = p * 90f * Mathf.Deg2Rad;
                Vector3 puffPos = new Vector3(Mathf.Cos(angle) * radius * 0.45f, height * 0.38f, Mathf.Sin(angle) * radius * 0.45f);

                GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                puff.name = $"BushPuff_{p}";
                puff.transform.SetParent(bush.transform, false);
                puff.transform.localPosition = puffPos;
                puff.transform.localScale = new Vector3(radius * 1.15f, height * 0.75f, radius * 1.15f);
                puff.GetComponent<MeshRenderer>().sharedMaterial = (p % 2 == 0) ? mat : _mats.FoliageDark;
            }

            // Lower small stem
            MeshHelper.CreateCylinder("Stem", bush.transform,
                new Vector3(0f, height * 0.15f, 0f), new Vector3(0.08f, height * 0.15f, 0.08f), _mats.TreeTrunk, false);
        }

        /// <summary>
        /// Builds a manicured trimmed hedge along a linear boundary (walkways, plaza curbs, building foundations).
        /// </summary>
        public void BuildGardenHedge(Transform parent, Vector3 startPos, Vector3 endPos, float height, float width, Material mat = null)
        {
            if (mat == null) mat = _mats.FoliageDark;

            Vector3 delta = endPos - startPos;
            float length = delta.magnitude;
            if (length < 0.1f) return;

            Vector3 center = (startPos + endPos) * 0.5f + new Vector3(0f, height * 0.5f, 0f);
            Quaternion rot = Quaternion.LookRotation(delta.normalized);

            GameObject hedge = MeshHelper.CreateGroup("GardenHedge", parent, center);
            hedge.transform.rotation = rot;

            // Main hedge body
            MeshHelper.CreateBox("HedgeBody", hedge.transform,
                Vector3.zero, new Vector3(width, height, length), mat);

            // Bevelled manicured top cap
            MeshHelper.CreateBox("HedgeTopCap", hedge.transform,
                new Vector3(0f, height * 0.50f, 0f), new Vector3(width * 0.85f, 0.06f, length), _mats.FoliageGreen, false);
        }

        #endregion

        #region 3D Grass Tufts & Lawn Fields

        /// <summary>
        /// Builds an organic 3D grass tuft clump composed of interlocking crossed blades with outward splay
        /// and occasional tropical wildflower heads (dandelion yellow / clover white) (Photos 55, 68, 71).
        /// </summary>
        public void BuildGrassTuft(Transform parent, Vector3 pos, float scale = 1.0f, bool allowFlower = true)
        {
#if UNITY_EDITOR
            var grassPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Pine Trees/Prefabs/grass_1.prefab");
            if (grassPrefab != null)
            {
                var gObj = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(grassPrefab, parent);
                gObj.name = "GrassTuft_3D";
                gObj.transform.localPosition = pos;
                gObj.transform.localRotation = Quaternion.Euler(0f, (pos.x * 37f + pos.z * 73f) % 360f, 0f);
                gObj.transform.localScale = Vector3.one * (0.95f * scale);
                return;
            }
#endif
            GameObject tuft = MeshHelper.CreateGroup("GrassTuft", parent, pos);

            float bladeH = 0.22f * scale;
            float bladeW = 0.18f * scale;
            float bladeT = 0.012f * scale;

            // 6 radial interlocking blade angles with outward splay
            float[] bladeAngles = { 0f, 30f, 60f, 90f, 120f, 150f };
            for (int i = 0; i < bladeAngles.Length; i++)
            {
                float splay = ((i % 2 == 0) ? 9f : -9f) + ((i % 3 == 0) ? 4f : -3f);
                float hJitter = bladeH * (0.85f + (i % 3) * 0.12f);

                GameObject bladeGroup = MeshHelper.CreateGroup($"BladeGroup_{i}", tuft.transform, new Vector3(0f, hJitter * 0.5f, 0f));
                bladeGroup.transform.localEulerAngles = new Vector3(splay, bladeAngles[i], (i % 2 == 0) ? 5f : -5f);

                MeshHelper.CreateBox($"Blade_{i}", bladeGroup.transform,
                    Vector3.zero, new Vector3(bladeW, hJitter, bladeT), _mats.GrassGreen, false);
            }

            // Occasional tropical weed / wildflower head (clover white or tropical dandelion yellow)
            if (allowFlower && (Mathf.Abs(pos.x * 17.3f + pos.z * 31.7f) % 1.0f) > 0.78f)
            {
                bool isYellow = (Mathf.Abs(pos.x * 43.1f + pos.z * 11.9f) % 1.0f) > 0.5f;
                Material flowerMat = isYellow ? _mats.WildflowerYellow : _mats.WildflowerWhite;

                Vector3 flowerOffset = new Vector3(
                    (Mathf.Sin(pos.x * 5f) - 0.5f) * 0.06f,
                    bladeH * 1.05f,
                    (Mathf.Cos(pos.z * 5f) - 0.5f) * 0.06f);

                GameObject flower = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                flower.name = "FlowerHead";
                flower.transform.SetParent(tuft.transform, false);
                flower.transform.localPosition = flowerOffset;
                flower.transform.localScale = new Vector3(0.045f, 0.040f, 0.045f) * scale;
                flower.GetComponent<MeshRenderer>().sharedMaterial = flowerMat;
            }
        }

        /// <summary>
        /// Distributes a 2D field of 3D grass tufts across a campus lawn area with natural density variation (Photos 68, 71).
        /// </summary>
        public void BuildGrassField(Transform parent, Vector3 center, Vector2 size, int count, float minScale = 0.85f, float maxScale = 1.35f)
        {
            GameObject field = MeshHelper.CreateGroup("GrassField", parent, center);
            float halfW = size.x * 0.5f;
            float halfL = size.y * 0.5f;

            for (int i = 0; i < count; i++)
            {
                // Pseudo-random 2D jitter with golden ratio distribution
                float u = ((i * 0.6180339887f) % 1.0f) * 2f - 1f;
                float v = ((i * 0.4142135623f) % 1.0f) * 2f - 1f;

                Vector3 localPos = new Vector3(u * halfW, 0f, v * halfL);
                float s = Mathf.Lerp(minScale, maxScale, Mathf.Abs(Mathf.Sin(i * 13.7f)));

                BuildGrassTuft(field.transform, localPos, s);
            }
        }

        /// <summary>
        /// Spawns low weed/grass sprouts emerging from brick paving seams (Photos 55, 71).
        /// </summary>
        public void BuildBrickSeamWeeds(Transform parent, Vector3 startPos, Vector3 endPos, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Mathf.Max(1, count - 1);
                Vector3 baseP = Vector3.Lerp(startPos, endPos, t);
                float jitter = (Mathf.Sin(i * 19.3f) - 0.5f) * 0.15f;
                Vector3 pos = baseP + new Vector3(jitter, 0.01f, jitter * 0.5f);

                BuildGrassTuft(parent, pos, 0.45f + (i % 3) * 0.10f, false);
            }
        }

        /// <summary>
        /// Distributes 3D grass tufts along a linear border (e.g. curb edge or walkway boundary).
        /// </summary>
        public void BuildGrassBorder(Transform parent, Vector3 startPos, Vector3 endPos, int count, float spread = 0.25f)
        {
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Mathf.Max(1, count - 1);
                Vector3 baseP = Vector3.Lerp(startPos, endPos, t);
                // Slight pseudo-random jitter
                float jitter = (Mathf.Sin(i * 12.3f) - 0.5f) * spread;
                Vector3 pos = baseP + new Vector3(jitter, 0f, jitter * 0.5f);
                float s = 0.8f + Mathf.Abs(Mathf.Cos(i * 7.1f)) * 0.4f;

                BuildGrassTuft(parent, pos, s);
            }
        }

        #endregion
    }
}
