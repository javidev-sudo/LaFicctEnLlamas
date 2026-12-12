using UnityEngine;

namespace FicctModulo236.Architecture
{
    public sealed partial class CampusSiteBuilder
    {
    private void BuildGroundPlanes(Transform parent, Transform worldRoot)
            {
                GameObject ground = MeshHelper.CreateGroup("GroundPlanes", parent);

                // West Study Plaza: Large open brick paved area (Photos 34, 36, 66, 67)
                MeshHelper.CreateBox("MainBrickPlaza", ground.transform,
                    new Vector3(-20.0f, -0.335f, 28.05f), new Vector3(22.0f, 0.14f, 61.9f), _mats.RedBrickPlaza);

                // Dedicated Raised Turf Beds (Photos 66, 68, 71)
                // 1. West Garden Lawn (flanking west edge of study plaza)

                // 2. Rear Building Corridor Lawn Strip (Photo 68, between west facade and study plaza)
                MeshHelper.CreateBox("RearCorridorLawn", ground.transform,
                    new Vector3(-10.25f, -0.325f, 28.0f), new Vector3(2.5f, 0.16f, 44.0f), _mats.GrassGreen);

                // 3. Front Entrance Green Lawns (raised garden beds with concrete curbs to prevent z-fighting)
                MeshHelper.CreateBox("FrontWestLawn", ground.transform,
                    new Vector3(-18.30f, -0.30f, -7.76f), new Vector3(25.4f, 0.14f, 9.25f), _mats.GrassGreen);
                MeshHelper.CreateBox("FrontEastLawn", ground.transform,
                    new Vector3(13.68f, -0.30f, -8.10f), new Vector3(16.15f, 0.14f, 8.60f), _mats.GrassGreen);

                // 4. East Covered Walkway Green Belt
                MeshHelper.CreateBox("EastWalkwayLawn", ground.transform,
                    new Vector3(22.0f, -0.34f, 20.0f), new Vector3(2.5f, 0.14f, 52.0f), _mats.GrassGreen);

                // Front entrance checkered apron (Photos 02, 58) - central pedestrian access without overlapping lawns
                MeshHelper.CreateBox("FrontCheckeredApron", ground.transform,
                    new Vector3(0f, -0.33f, -8.10f), new Vector3(10.8f, 0.14f, 8.60f), _mats.TileFloor);

                // Curbs flanking the central checkered walkway
                MeshHelper.CreateBox("FrontWalkwayWestCurb", ground.transform,
                    new Vector3(-5.50f, -0.25f, -8.10f), new Vector3(0.20f, 0.22f, 8.60f), _mats.LightGreyConcrete);
                MeshHelper.CreateBox("FrontWalkwayEastCurb", ground.transform,
                    new Vector3(5.50f, -0.25f, -8.10f), new Vector3(0.20f, 0.22f, 8.60f), _mats.LightGreyConcrete);

                // Concrete curbs enclosing the study plaza (West, North, and South boundary)
                MeshHelper.CreateBox("PlazaWestCurb", ground.transform,
                    new Vector3(-31.0f, -0.28f, 25.0f), new Vector3(0.35f, 0.18f, 68.0f), _mats.LightGreyConcrete);
                MeshHelper.CreateBox("PlazaNorthCurb", ground.transform,
                    new Vector3(-20.0f, -0.28f, 59.0f), new Vector3(22.0f, 0.18f, 0.35f), _mats.LightGreyConcrete);
                MeshHelper.CreateBox("PlazaSouthCurb", ground.transform,
                    new Vector3(-20.0f, -0.26f, -2.95f), new Vector3(22.0f, 0.20f, 0.35f), _mats.LightGreyConcrete);

                // Front drainage ditch and yellow safety curb (Photos 58, 64)

                // Front Campus Road (Photos 55, 58)

                // East Campus Road (runs north-south past the walkway canopy, Photos 53, 54)

                // Gallery transition concrete curb along PB_06 right arcade
                MeshHelper.CreateBox("GalleryEastCurb", ground.transform,
                    new Vector3(10.2f, -0.26f, 28.0f), new Vector3(0.25f, 0.22f, 52.0f), _mats.LightGreyConcrete);

                // Concrete manholes in the plaza
                Vector3[] manholePos =
                {
                    new Vector3(-16.0f, -0.265f, 2.0f),
                    new Vector3(-8.5f, -0.265f, -5.5f),
                    new Vector3(-18.5f, -0.265f, 30.0f)
                };
                for (int i = 0; i < manholePos.Length; i++)
                {
                    MeshHelper.CreateBox($"Manhole_{i}", ground.transform,
                        manholePos[i], new Vector3(0.85f, 0.02f, 0.85f), _mats.LightGreyConcrete);
                }

                MeshHelper.CreateBox("StormGrate_Rear", ground.transform,
                    new Vector3(-11.5f, -0.265f, 22.0f), new Vector3(0.60f, 0.02f, 0.60f), _mats.MetalGrate);
                MeshHelper.CreateBox("StormGrate_Front", ground.transform,
                    new Vector3(-11.5f, -0.265f, 6.0f), new Vector3(0.60f, 0.02f, 0.60f), _mats.MetalGrate);
            }

            /// <summary>Margin of lawn (meters) added around the outermost site element.</summary>
            public const float CompactGroundMargin = 3f;
            public const float BaseGroundY = -0.58f;
            private const float GroundUvMetersPerTile = 420f; // keeps the same grass texel density as the old 420 m terrain

            /// <summary>
            /// Builds a flat grass base that only covers the building and its immediate surroundings
            /// (bounds of every renderer under <paramref name="site"/> plus the building groups, plus a margin).
            /// </summary>
            private void BuildCompactBaseGround(Transform site, Transform campusContent)
            {
                if (!TryGetLocalFootprint(site, campusContent, out float minX, out float maxX, out float minZ, out float maxZ))
                    return;

                var go = new GameObject("CampusBaseGround");
                go.transform.SetParent(site, false);
                ApplyFlatGround(go,
                    minX - CompactGroundMargin, maxX + CompactGroundMargin,
                    minZ - CompactGroundMargin, maxZ + CompactGroundMargin,
                    BaseGroundY, _mats.GrassGreen);
            }

            /// <summary>
            /// Footprint (in <paramref name="space"/> local X/Z) of all renderers under <paramref name="content"/>,
            /// ignoring the base ground itself.
            /// </summary>
            public static bool TryGetLocalFootprint(Transform space, Transform content,
                out float minX, out float maxX, out float minZ, out float maxZ)
            {
                minX = minZ = float.MaxValue;
                maxX = maxZ = float.MinValue;
                bool any = false;
                foreach (Renderer r in content.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.gameObject.name == "CampusBaseGround") continue;
                    if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                    Bounds b = r.bounds;
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 corner = new Vector3(
                            (i & 1) == 0 ? b.min.x : b.max.x,
                            b.center.y,
                            (i & 2) == 0 ? b.min.z : b.max.z);
                        Vector3 local = space.InverseTransformPoint(corner);
                        minX = Mathf.Min(minX, local.x); maxX = Mathf.Max(maxX, local.x);
                        minZ = Mathf.Min(minZ, local.z); maxZ = Mathf.Max(maxZ, local.z);
                    }
                    any = true;
                }
                return any;
            }

            /// <summary>Assigns a flat, collidable grass rectangle mesh to <paramref name="go"/> (local coordinates).</summary>
            public static Mesh ApplyFlatGround(GameObject go, float minX, float maxX, float minZ, float maxZ, float y, Material material)
            {
                const int seg = 16;
                int cols = seg + 1;
                var verts = new Vector3[cols * cols];
                var uvs = new Vector2[cols * cols];
                var tris = new int[seg * seg * 6];

                for (int r = 0; r < cols; r++)
                {
                    float z = Mathf.Lerp(minZ, maxZ, r / (float)seg);
                    for (int c = 0; c < cols; c++)
                    {
                        float x = Mathf.Lerp(minX, maxX, c / (float)seg);
                        int idx = r * cols + c;
                        verts[idx] = new Vector3(x, y, z);
                        uvs[idx] = new Vector2(x / GroundUvMetersPerTile, z / GroundUvMetersPerTile);
                    }
                }

                int t = 0;
                for (int r = 0; r < seg; r++)
                {
                    for (int c = 0; c < seg; c++)
                    {
                        int a = r * cols + c;
                        int b = a + 1;
                        int d = (r + 1) * cols + c;
                        int e = d + 1;
                        tris[t++] = a; tris[t++] = d; tris[t++] = e;
                        tris[t++] = a; tris[t++] = e; tris[t++] = b;
                    }
                }

                var mesh = new Mesh { name = "CampusBaseGroundMesh" };
                mesh.vertices = verts;
                mesh.uv = uvs;
                mesh.triangles = tris;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();

                if (!go.TryGetComponent(out MeshFilter mf)) mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                if (!go.TryGetComponent(out MeshRenderer mr)) mr = go.AddComponent<MeshRenderer>();
                if (material != null) mr.sharedMaterial = material;
                if (!go.TryGetComponent(out MeshCollider mc)) mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = null; // force collider refresh
                mc.sharedMesh = mesh;
                return mesh;
            }
    }
}
