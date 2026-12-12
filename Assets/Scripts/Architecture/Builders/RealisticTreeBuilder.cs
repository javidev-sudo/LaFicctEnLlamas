using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Procedural broadleaf shade tree (Ficus / Tajibo style) built as real meshes:
    /// - Bark: one mesh of curved, tapered branches grown recursively from a flared trunk,
    ///   textured with the photo-scanned Bark_Brown_02 maps.
    /// - Canopy: one mesh of alpha-clipped leaf cards (LeafSet018 photo texture) clustered on the twigs,
    ///   with spherical normals so the crown shades softly like a real tree.
    /// Deterministic: the same position always produces the same tree.
    /// </summary>
    public static class RealisticTreeBuilder
    {
        private const string BarkMaterialPath = "Assets/Generated/Materials/ShadeTreeBark.mat";
        private const string LeafMaterialPath = "Assets/Generated/Materials/ShadeTreeLeaves.mat";
        private const int BarkSides = 9;
        private const int MaxDepth = 3;

        private static Material _runtimeBark;
        private static Material _runtimeLeaves;

        private sealed class MeshData
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                if (Vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(Vertices);
                mesh.SetNormals(Normals);
                mesh.SetUVs(0, Uvs);
                mesh.SetTriangles(Triangles, 0);
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                return mesh;
            }
        }

        private sealed class TreeContext
        {
            public System.Random Rng;
            public MeshData Bark = new MeshData();
            public MeshData Leaves = new MeshData();
            public Vector3 CrownCenter;
            public float CrownRadius;
            public float Height;
            public float LeafCardSize;

            public float Range(float min, float max) => min + (float)Rng.NextDouble() * (max - min);
        }

        /// <summary>Builds the tree under <paramref name="parent"/> at <paramref name="basePos"/> (local).</summary>
        public static GameObject Build(Transform parent, string name, Vector3 basePos, float height, float crownRadius,
            Material barkFallback, Material leafFallback)
        {
            int seed = Mathf.RoundToInt(basePos.x * 73.13f + basePos.z * 191.7f + height * 31f);
            var ctx = new TreeContext
            {
                Rng = new System.Random(seed),
                Height = height,
                CrownRadius = crownRadius,
                CrownCenter = new Vector3(0f, height * 0.70f, 0f),
                LeafCardSize = Mathf.Clamp(crownRadius * 0.42f, 0.75f, 1.35f)
            };

            // Trunk: slight lean, flared base, forks at ~45% of the height
            float trunkLen = height * 0.46f;
            float trunkRadius = 0.14f + height * 0.032f;
            Vector3 lean = new Vector3(ctx.Range(-0.08f, 0.08f), 1f, ctx.Range(-0.08f, 0.08f)).normalized;

            AddRootFlare(ctx, trunkRadius);
            GrowBranch(ctx, Vector3.zero, lean, trunkLen, trunkRadius, trunkRadius * 0.72f, 0, 0f);

            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = basePos;
            root.transform.localRotation = Quaternion.Euler(0f, ctx.Range(0f, 360f), 0f);

            var barkGo = new GameObject("Bark");
            barkGo.transform.SetParent(root.transform, false);
            barkGo.AddComponent<MeshFilter>().sharedMesh = ctx.Bark.ToMesh($"ShadeTreeBark_{seed}");
            barkGo.AddComponent<MeshRenderer>().sharedMaterial = GetBarkMaterial(barkFallback);

            var leafGo = new GameObject("Canopy");
            leafGo.transform.SetParent(root.transform, false);
            leafGo.AddComponent<MeshFilter>().sharedMesh = ctx.Leaves.ToMesh($"ShadeTreeLeaves_{seed}");
            leafGo.AddComponent<MeshRenderer>().sharedMaterial = GetLeafMaterial(leafFallback);

            // Only the trunk blocks the player; branches and leaves are walk-through-free above head height
            var col = root.AddComponent<CapsuleCollider>();
            col.radius = trunkRadius * 1.1f;
            col.height = trunkLen;
            col.center = new Vector3(0f, trunkLen * 0.5f, 0f);

            return root;
        }

        #region Branch growth

        private static void GrowBranch(TreeContext ctx, Vector3 start, Vector3 dir, float length,
            float radiusStart, float radiusEnd, int depth, float vOffset)
        {
            int segments = depth == 0 ? 6 : 4;
            var points = new List<Vector3>(segments + 1);
            var radii = new List<float>(segments + 1);

            Vector3 p = start;
            Vector3 d = dir.normalized;
            points.Add(p);
            radii.Add(radiusStart);

            float segLen = length / segments;
            for (int i = 1; i <= segments; i++)
            {
                // Gentle random wander + phototropism (up) + outward reach for limbs
                Vector3 wander = new Vector3(ctx.Range(-1f, 1f), ctx.Range(-0.3f, 0.6f), ctx.Range(-1f, 1f)) * (depth == 0 ? 0.06f : 0.16f);
                Vector3 outward = new Vector3(p.x, 0f, p.z).normalized * (depth == 0 ? 0f : 0.05f);
                Vector3 up = Vector3.up * (depth == 0 ? 0.04f : 0.07f);
                d = (d + wander + outward + up).normalized;
                p += d * segLen;
                points.Add(p);
                radii.Add(Mathf.Lerp(radiusStart, radiusEnd, i / (float)segments));
            }

            AddTube(ctx.Bark, points, radii, vOffset);

            if (depth >= MaxDepth)
            {
                AddLeafCluster(ctx, points[points.Count - 1], d, 1f);
                AddLeafCluster(ctx, Vector3.Lerp(points[points.Count - 2], points[points.Count - 1], 0.3f), d, 0.75f);
                return;
            }

            // Children
            int children;
            float minT, maxT, minAngle, maxAngle, lengthFactor;
            switch (depth)
            {
                case 0: children = 5; minT = 0.78f; maxT = 1.0f; minAngle = 38f; maxAngle = 58f; lengthFactor = 0.0f; break;
                case 1: children = 3; minT = 0.45f; maxT = 1.0f; minAngle = 25f; maxAngle = 45f; lengthFactor = 0.62f; break;
                default: children = 3; minT = 0.35f; maxT = 1.0f; minAngle = 25f; maxAngle = 50f; lengthFactor = 0.58f; break;
            }

            float azimuth0 = ctx.Range(0f, 360f);
            for (int c = 0; c < children; c++)
            {
                float t = children == 1 ? maxT : Mathf.Lerp(minT, maxT, c / (float)(children - 1));
                t = Mathf.Clamp01(t + ctx.Range(-0.05f, 0.05f));
                Vector3 at = PointOnPath(points, t, out Vector3 parentDir);
                float parentRadius = Mathf.Lerp(radiusStart, radiusEnd, t);

                float azimuth = azimuth0 + c * (360f / children) + ctx.Range(-25f, 25f);
                float tilt = ctx.Range(minAngle, maxAngle);
                Vector3 childDir = Quaternion.AngleAxis(azimuth, parentDir) * (Quaternion.AngleAxis(tilt, Perpendicular(parentDir)) * parentDir);

                float childLength;
                if (depth == 0)
                {
                    // Main limbs reach out to the crown radius and up into the crown
                    childLength = ctx.CrownRadius * ctx.Range(0.85f, 1.1f) + ctx.Height * 0.12f;
                }
                else
                {
                    childLength = length * lengthFactor * ctx.Range(0.85f, 1.15f);
                }

                float childRadius = parentRadius * (depth == 0 ? 0.62f : 0.6f);
                GrowBranch(ctx, at - parentDir * parentRadius * 0.5f, childDir, childLength,
                    childRadius, childRadius * 0.45f, depth + 1, vOffset + t * length);
            }

            // Fill the inner crown on secondary branches
            if (depth == 2)
                AddLeafCluster(ctx, PointOnPath(points, 0.6f, out Vector3 midDir), midDir, 0.7f);
        }

        private static void AddRootFlare(TreeContext ctx, float trunkRadius)
        {
            // Short, wide tube that sinks into the ground to read as buttress roots
            var points = new List<Vector3> { new Vector3(0f, -0.15f, 0f), new Vector3(0f, 0.12f, 0f), new Vector3(0f, 0.45f, 0f) };
            var radii = new List<float> { trunkRadius * 1.9f, trunkRadius * 1.35f, trunkRadius * 1.02f };
            AddTube(ctx.Bark, points, radii, 0f, flareNoise: ctx);
        }

        private static Vector3 PointOnPath(List<Vector3> points, float t, out Vector3 dir)
        {
            float f = t * (points.Count - 1);
            int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, points.Count - 2);
            float local = f - i;
            dir = (points[i + 1] - points[i]).normalized;
            return Vector3.Lerp(points[i], points[i + 1], local);
        }

        private static Vector3 Perpendicular(Vector3 v)
        {
            Vector3 p = Vector3.Cross(v, Vector3.up);
            if (p.sqrMagnitude < 1e-4f) p = Vector3.Cross(v, Vector3.right);
            return p.normalized;
        }

        #endregion

        #region Mesh primitives

        private static void AddTube(MeshData mesh, List<Vector3> points, List<float> radii, float vOffset, TreeContext flareNoise = null)
        {
            int baseIndex = mesh.Vertices.Count;
            int rings = points.Count;
            Vector3 side = Perpendicular((points[1] - points[0]).normalized);
            float v = vOffset;

            for (int r = 0; r < rings; r++)
            {
                Vector3 dir = r < rings - 1 ? (points[r + 1] - points[r]).normalized : (points[r] - points[r - 1]).normalized;
                // Parallel transport keeps the ring frame from twisting along the branch
                side = (side - dir * Vector3.Dot(side, dir)).normalized;
                Vector3 binormal = Vector3.Cross(dir, side);
                if (r > 0) v += Vector3.Distance(points[r], points[r - 1]) / 1.4f;

                for (int s = 0; s <= BarkSides; s++)
                {
                    float a = s / (float)BarkSides * Mathf.PI * 2f;
                    Vector3 n = side * Mathf.Cos(a) + binormal * Mathf.Sin(a);
                    float radius = radii[r];
                    if (flareNoise != null && r == 0)
                        radius *= 1f + 0.35f * Mathf.Max(0f, Mathf.Sin(a * 5f)); // buttress ridges
                    mesh.Vertices.Add(points[r] + n * radius);
                    mesh.Normals.Add(n);
                    mesh.Uvs.Add(new Vector2(s / (float)BarkSides * 2f, v));
                }
            }

            int stride = BarkSides + 1;
            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < BarkSides; s++)
                {
                    int a = baseIndex + r * stride + s;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    mesh.Triangles.Add(a); mesh.Triangles.Add(c); mesh.Triangles.Add(b);
                    mesh.Triangles.Add(b); mesh.Triangles.Add(c); mesh.Triangles.Add(d);
                }
            }
        }

        private static void AddLeafCluster(TreeContext ctx, Vector3 center, Vector3 branchDir, float density)
        {
            int cards = Mathf.RoundToInt(26 * density);
            float spread = ctx.LeafCardSize * 0.85f;

            for (int i = 0; i < cards; i++)
            {
                Vector3 offset = new Vector3(ctx.Range(-1f, 1f), ctx.Range(-0.6f, 0.8f), ctx.Range(-1f, 1f)) * spread;
                Vector3 c = center + offset + branchDir * ctx.Range(0f, spread * 0.5f);

                // Cards face mostly outward/up from the crown, with random roll
                Vector3 outward = (c - ctx.CrownCenter);
                outward.y *= 0.6f;
                outward = (outward.normalized + Vector3.up * 0.5f + Random3(ctx) * 0.6f).normalized;
                Vector3 right = Perpendicular(outward);
                right = Quaternion.AngleAxis(ctx.Range(0f, 360f), outward) * right;
                Vector3 up = Vector3.Cross(outward, right);

                float w = ctx.LeafCardSize * ctx.Range(0.8f, 1.2f);
                float h = w * 0.5f; // LeafSet018 texture is 2:1

                // Spherical normal: smooth, volumetric crown lighting
                Vector3 sphereNormal = ((c - ctx.CrownCenter).normalized + Vector3.up * 0.35f).normalized;

                int baseIndex = ctx.Leaves.Vertices.Count;
                ctx.Leaves.Vertices.Add(c - right * w * 0.5f - up * h * 0.5f);
                ctx.Leaves.Vertices.Add(c + right * w * 0.5f - up * h * 0.5f);
                ctx.Leaves.Vertices.Add(c - right * w * 0.5f + up * h * 0.5f);
                ctx.Leaves.Vertices.Add(c + right * w * 0.5f + up * h * 0.5f);
                for (int k = 0; k < 4; k++) ctx.Leaves.Normals.Add(sphereNormal);
                ctx.Leaves.Uvs.Add(new Vector2(0f, 0f));
                ctx.Leaves.Uvs.Add(new Vector2(1f, 0f));
                ctx.Leaves.Uvs.Add(new Vector2(0f, 1f));
                ctx.Leaves.Uvs.Add(new Vector2(1f, 1f));
                ctx.Leaves.Triangles.Add(baseIndex); ctx.Leaves.Triangles.Add(baseIndex + 2); ctx.Leaves.Triangles.Add(baseIndex + 1);
                ctx.Leaves.Triangles.Add(baseIndex + 1); ctx.Leaves.Triangles.Add(baseIndex + 2); ctx.Leaves.Triangles.Add(baseIndex + 3);
            }
        }

        private static Vector3 Random3(TreeContext ctx) =>
            new Vector3(ctx.Range(-1f, 1f), ctx.Range(-1f, 1f), ctx.Range(-1f, 1f));

        #endregion

        #region Materials

        private static Material GetBarkMaterial(Material fallback)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                var existing = AssetDatabase.LoadAssetAtPath<Material>(BarkMaterialPath);
                if (existing != null) return existing;
                var created = CreateBarkMaterial(fallback);
                if (created == null) return fallback;
                System.IO.Directory.CreateDirectory("Assets/Generated/Materials");
                AssetDatabase.CreateAsset(created, BarkMaterialPath);
                return created;
            }
#endif
            return _runtimeBark != null ? _runtimeBark : (_runtimeBark = CreateBarkMaterial(fallback) ?? fallback);
        }

        private static Material GetLeafMaterial(Material fallback)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                var existing = AssetDatabase.LoadAssetAtPath<Material>(LeafMaterialPath);
                if (existing != null) return existing;
                var created = CreateLeafMaterial(fallback);
                if (created == null) return fallback;
                System.IO.Directory.CreateDirectory("Assets/Generated/Materials");
                AssetDatabase.CreateAsset(created, LeafMaterialPath);
                return created;
            }
#endif
            return _runtimeLeaves != null ? _runtimeLeaves : (_runtimeLeaves = CreateLeafMaterial(fallback) ?? fallback);
        }

        private static Material CreateBarkMaterial(Material fallback)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            var albedo = Resources.Load<Texture2D>("PBR/Bark_Brown_02_PolyHaven/albedo");
            if (lit == null || albedo == null) return null;

            var mat = new Material(lit) { name = "ShadeTreeBark" };
            mat.SetTexture("_BaseMap", albedo);
            mat.SetColor("_BaseColor", new Color(0.78f, 0.70f, 0.62f));
            mat.SetTextureScale("_BaseMap", new Vector2(1f, 1f));
            var normal = Resources.Load<Texture2D>("PBR/Bark_Brown_02_PolyHaven/normal");
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", 1.2f);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Smoothness", 0.12f);
            mat.SetFloat("_Metallic", 0f);
            return mat;
        }

        private static Material CreateLeafMaterial(Material fallback)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            var albedo = Resources.Load<Texture2D>("PBR/LeafSet018_AmbientCG/albedo");
            if (lit == null || albedo == null) return null;

            var mat = new Material(lit) { name = "ShadeTreeLeaves" };
            mat.SetTexture("_BaseMap", albedo);
            mat.SetColor("_BaseColor", new Color(0.50f, 0.66f, 0.42f));
            var normal = Resources.Load<Texture2D>("PBR/LeafSet018_AmbientCG/normal");
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }

            // Alpha-clipped, double-sided foliage
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.45f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetFloat("_Cull", 0f);
            mat.SetFloat("_Smoothness", 0.25f);
            mat.SetFloat("_Metallic", 0f);
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            return mat;
        }

        #endregion
    }
}
