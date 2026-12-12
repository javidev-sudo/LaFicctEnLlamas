using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Shared geometric primitive and mesh-combining helpers to avoid duplication
    /// across ExteriorBuilder, InteriorBuilder, and CampusSiteBuilder.
    /// </summary>
    public static class MeshHelper
    {
        public static GameObject CreateGroup(string name, Transform parent, Vector3 localPos = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        public static GameObject CreateBox(
            string name,
            Transform parent,
            Vector3 centerPos,
            Vector3 size,
            Material material,
            bool addCollider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = centerPos;
            go.transform.localScale = size;

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null && material != null)
                renderer.sharedMaterial = material;

            if (!addCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }

            return go;
        }

        public static GameObject CreateCylinder(
            string name,
            Transform parent,
            Vector3 centerPos,
            Vector3 scale,
            Material material,
            bool addCollider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = centerPos;
            go.transform.localScale = scale;

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null && material != null)
                renderer.sharedMaterial = material;

            if (!addCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }

            return go;
        }

        /// <summary>
        /// Builds a horizontal rectangular slab with optional rectangular openings (for stairs/elevators).
        /// </summary>
        public static void CreateSlabWithOpenings(
            string name,
            Transform parent,
            float minX,
            float maxX,
            float minZ,
            float maxZ,
            float topY,
            float thickness,
            Material mat,
            params Rect[] openings)
        {
            float centerY = topY - thickness * 0.5f;
            if (openings == null || openings.Length == 0)
            {
                CreateBox(name, parent,
                    new Vector3((minX + maxX) * 0.5f, centerY, (minZ + maxZ) * 0.5f),
                    new Vector3(maxX - minX, thickness, maxZ - minZ),
                    mat);
                return;
            }

            // Collect unique sorted X and Z split lines from outer bounds and opening rectangles
            var xs = new SortedSet<float> { minX, maxX };
            var zs = new SortedSet<float> { minZ, maxZ };
            foreach (Rect r in openings)
            {
                xs.Add(Mathf.Clamp(r.xMin, minX, maxX));
                xs.Add(Mathf.Clamp(r.xMax, minX, maxX));
                zs.Add(Mathf.Clamp(r.yMin, minZ, maxZ));
                zs.Add(Mathf.Clamp(r.yMax, minZ, maxZ));
            }

            var xList = new List<float>(xs);
            var zList = new List<float>(zs);
            int part = 0;

            for (int ix = 0; ix < xList.Count - 1; ix++)
            {
                float x0 = xList[ix];
                float x1 = xList[ix + 1];
                if (x1 - x0 < 0.01f) continue;

                for (int iz = 0; iz < zList.Count - 1; iz++)
                {
                    float z0 = zList[iz];
                    float z1 = zList[iz + 1];
                    if (z1 - z0 < 0.01f) continue;

                    Vector2 cellCenter = new Vector2((x0 + x1) * 0.5f, (z0 + z1) * 0.5f);
                    bool insideOpening = false;
                    foreach (Rect r in openings)
                    {
                        if (r.Contains(cellCenter))
                        {
                            insideOpening = true;
                            break;
                        }
                    }

                    if (!insideOpening)
                    {
                        CreateBox($"{name}_{part++}", parent,
                            new Vector3(cellCenter.x, centerY, cellCenter.y),
                            new Vector3(x1 - x0, thickness, z1 - z0),
                            mat);
                    }
                }
            }
        }

        /// <summary>
        /// Builds a sloped roof panel oriented along local X (tilt around Z or X).
        /// </summary>
        public static GameObject CreateSlopedPanel(
            string name,
            Transform parent,
            Vector3 centerPos,
            Vector3 size,
            Vector3 eulerAngles,
            Material material)
        {
            GameObject go = CreateBox(name, parent, centerPos, size, material, true);
            go.transform.localEulerAngles = eulerAngles;
            return go;
        }

        /// <summary>
        /// Combines static child MeshFilters grouped by shared material to keep draw calls low
        /// (critical for 6 labs x 40 PCs = 240 workstations).
        /// </summary>
        public static void CombineStaticChildren(GameObject root, bool keepColliders = false)
        {
            var filters = root.GetComponentsInChildren<MeshFilter>();
            var byMaterial = new Dictionary<Material, List<CombineInstance>>();

            Matrix4x4 rootWorldToLocal = root.transform.worldToLocalMatrix;

            foreach (MeshFilter mf in filters)
            {
                if (mf.gameObject == root) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || mr.sharedMaterial == null || mf.sharedMesh == null) continue;

                if (!byMaterial.TryGetValue(mr.sharedMaterial, out var list))
                {
                    list = new List<CombineInstance>();
                    byMaterial[mr.sharedMaterial] = list;
                }

                list.Add(new CombineInstance
                {
                    mesh = mf.sharedMesh,
                    transform = rootWorldToLocal * mf.transform.localToWorldMatrix
                });
            }

            if (byMaterial.Count == 0) return;

            // Remove old child meshes (keep colliders only if requested via separate pass)
            var toDestroy = new List<GameObject>();
            foreach (MeshFilter mf in filters)
            {
                if (mf.gameObject != root)
                    toDestroy.Add(mf.gameObject);
            }

            foreach (var kvp in byMaterial)
            {
                var combinedObj = new GameObject($"Combined_{kvp.Key.name}");
                combinedObj.transform.SetParent(root.transform, false);

                var mesh = new Mesh
                {
                    name = $"{root.name}_{kvp.Key.name}",
                    indexFormat = UnityEngine.Rendering.IndexFormat.UInt32
                };
                mesh.CombineMeshes(kvp.Value.ToArray(), true, true);
                mesh.RecalculateBounds();

                var mf = combinedObj.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;

                var mr = combinedObj.AddComponent<MeshRenderer>();
                mr.sharedMaterial = kvp.Key;

                if (keepColliders)
                {
                    var mc = combinedObj.AddComponent<MeshCollider>();
                    mc.sharedMesh = mesh;
                }
            }

            foreach (GameObject old in toDestroy)
                Object.DestroyImmediate(old);
        }

        /// <summary>
        /// Creates a crisp, single-sided sign quad using Standard textured material
        /// so signs never bleed through walls or mirror backwards.
        /// Facing direction is local -Z (Unity Quad default front face).
        /// </summary>
        public static GameObject CreateTextSign(
            string name,
            Transform parent,
            Vector3 localPos,
            Vector3 eulerAngles,
            string text,
            MaterialLibrary mats,
            Color bgColor,
            Color textColor,
            float width = 0.65f,
            float height = 0.32f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = eulerAngles;
            go.transform.localScale = new Vector3(width, height, 1f);

            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mats != null)
                mr.sharedMaterial = mats.GetSignMaterial(text, bgColor, textColor);

            return go;
        }

        /// <summary>
        /// Creates a single-sided textured quad (facing local -Z by default in Unity).
        /// </summary>
        public static GameObject CreateQuad(
            string name,
            Transform parent,
            Vector3 localPos,
            Vector3 eulerAngles,
            Vector2 size,
            Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = eulerAngles;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && material != null)
                mr.sharedMaterial = material;

            return go;
        }

        /// <summary>
        /// Builds a reusable three-band flag (angled facade banner or standing ceremonial staff).
        /// </summary>
        public static GameObject CreateTriBandFlag(
            string name,
            Transform parent,
            Vector3 basePos,
            Material poleMat,
            Material topBand,
            Material midBand,
            Material botBand,
            bool ceremonialStand)
        {
            GameObject flag = CreateGroup(name, parent, basePos);

            if (ceremonialStand)
            {
                CreateCylinder("BasePedestal", flag.transform, new Vector3(0f, 0.08f, 0f), new Vector3(0.35f, 0.08f, 0.35f), poleMat, false);
                CreateCylinder("Staff", flag.transform, new Vector3(0f, 1.25f, 0f), new Vector3(0.04f, 1.25f, 0.04f), poleMat, false);
                CreateCylinder("Finial", flag.transform, new Vector3(0f, 2.52f, 0f), new Vector3(0.06f, 0.06f, 0.06f), poleMat, false);

                Material[] bands = { topBand, midBand, botBand };
                for (int i = 0; i < bands.Length; i++)
                {
                    CreateBox($"Stripe_{i}", flag.transform, new Vector3(0.32f, 2.15f - i * 0.25f, 0f), new Vector3(0.60f, 0.25f, 0.02f), bands[i], false);
                }
            }
            else
            {
                CreateCylinder("Pole", flag.transform, new Vector3(0f, 0.85f, -0.25f),
                    new Vector3(0.04f, 1.0f, 0.04f), poleMat, false).transform.localEulerAngles = new Vector3(-28f, 0f, 0f);

                Material[] bands = { topBand, midBand, botBand };
                for (int i = 0; i < bands.Length; i++)
                {
                    CreateBox($"Band_{i}", flag.transform, new Vector3(0f, 1.55f - i * 0.16f, -0.58f), new Vector3(0.02f, 0.16f, 0.65f), bands[i], false);
                }
            }

            return flag;
        }
    }
}
