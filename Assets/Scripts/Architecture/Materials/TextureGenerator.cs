using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Generates architectural surface Texture2D assets (brick pavers, porcelain tiles,
    /// corrugated roof, pleated curtains, granite, grille) and delegates signage/prop textures
    /// to SignageTextureGenerator.
    /// </summary>
    public sealed class TextureGenerator
    {
        private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();
        private readonly SignageTextureGenerator _signage;

        public IReadOnlyDictionary<string, Texture2D> CachedTextures => _textures;

        public TextureGenerator()
        {
            _signage = new SignageTextureGenerator(_textures);
        }

        public Texture2D GetBrickPaverTexture()
        {
            const string key = "Tex_BrickPaver";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 256;
            var tex = ProceduralCanvas2D.NewTex(key, size, size);
            int brickW = 32;
            int brickH = 16;

            for (int y = 0; y < size; y++)
            {
                int row = y / brickH;
                int localY = y % brickH;
                int xOffset = (row % 2) * (brickW / 2);

                for (int x = 0; x < size; x++)
                {
                    int shiftedX = (x + xOffset) % size;
                    int col = shiftedX / brickW;
                    int localX = shiftedX % brickW;

                    if (localX == 0 || localY == 0)
                    {
                        tex.SetPixel(x, y, new Color(0.32f, 0.18f, 0.14f));
                    }
                    else
                    {
                        float hash = ProceduralCanvas2D.Hash01(col * 37 + row * 91);
                        float grain = (ProceduralCanvas2D.Hash01(x * 13 + y * 29) - 0.5f) * 0.05f;
                        tex.SetPixel(x, y, new Color(
                            Mathf.Clamp01(0.64f + (hash - 0.5f) * 0.14f + grain),
                            Mathf.Clamp01(0.28f + (hash - 0.5f) * 0.07f + grain * 0.6f),
                            Mathf.Clamp01(0.20f + (hash - 0.5f) * 0.05f + grain * 0.5f)));
                    }
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetPorcelainTileTexture()
        {
            const string key = "Tex_PorcelainTile";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 256;
            var tex = ProceduralCanvas2D.NewTex(key, size, size);
            int tile = 64;

            for (int y = 0; y < size; y++)
            {
                int ty = y / tile;
                int ly = y % tile;
                for (int x = 0; x < size; x++)
                {
                    int tx = x / tile;
                    int lx = x % tile;

                    if (lx <= 1 || ly <= 1)
                    {
                        tex.SetPixel(x, y, new Color(0.56f, 0.58f, 0.60f));
                    }
                    else
                    {
                        float tileVar = (ProceduralCanvas2D.Hash01(tx * 17 + ty * 43) - 0.5f) * 0.03f;
                        float speckle = (ProceduralCanvas2D.Hash01(x * 7 + y * 19) - 0.5f) * 0.02f;
                        float v = Mathf.Clamp01(0.79f + tileVar + speckle);
                        tex.SetPixel(x, y, new Color(v, v + 0.01f, v + 0.02f));
                    }
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetCorrugatedRoofTexture()
        {
            const string key = "Tex_CorrugatedRoof";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 256;
            var tex = ProceduralCanvas2D.NewTex(key, size, size);
            for (int y = 0; y < size; y++)
            {
                bool sheetSeam = (y % 64) == 0;
                for (int x = 0; x < size; x++)
                {
                    float wave = Mathf.Sin((x / 16f) * Mathf.PI * 2f) * 0.08f;
                    float baseV = sheetSeam ? 0.56f : 0.71f + wave;
                    float noise = (ProceduralCanvas2D.Hash01(x * 11 + y * 23) - 0.5f) * 0.03f;
                    float v = Mathf.Clamp01(baseV + noise);
                    tex.SetPixel(x, y, new Color(v, v, v - 0.01f));
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetCurtainPleatTexture()
        {
            const string key = "Tex_RoyalBlueCurtain";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 256;
            var tex = ProceduralCanvas2D.NewTex(key, size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float fold = Mathf.Sin((x / 24f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                    float shade = 0.55f + fold * 0.45f;
                    tex.SetPixel(x, y, new Color(0.08f * shade, 0.24f * shade, 0.64f * shade));
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetNoiseSurfaceTexture(string key, Color baseColor, float variance)
        {
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 128;
            var tex = ProceduralCanvas2D.NewTex(key, size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = (ProceduralCanvas2D.Hash01(x * 31 + y * 57) - 0.5f) * variance;
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(baseColor.r + n),
                        Mathf.Clamp01(baseColor.g + n),
                        Mathf.Clamp01(baseColor.b + n)));
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetMonitorScreenTexture()
        {
            const string key = "Tex_MonitorScreen";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 128;
            const int h = 96;
            var tex = ProceduralCanvas2D.NewTex(key, w, h);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = new Color(0.08f, 0.16f, 0.28f);
                    if (y < 10) c = new Color(0.05f, 0.08f, 0.14f);
                    else if (x > 16 && x < 110 && y > 18 && y < 82)
                    {
                        c = new Color(0.12f, 0.15f, 0.22f);
                        if (y % 8 == 0 && x > 24 && x < 92)
                            c = new Color(0.32f, 0.55f, 0.78f);
                    }
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetGraniteTexture()
        {
            const string key = "Tex_GraniteSpeckled";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 256;
            var tex = ProceduralCanvas2D.NewTex(key, size, size);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float h1 = ProceduralCanvas2D.Hash01(x * 19 + y * 73);
                    float h2 = ProceduralCanvas2D.Hash01(x * 47 + y * 31);
                    float h3 = ProceduralCanvas2D.Hash01((x / 2) * 53 + (y / 2) * 97);

                    Color c;
                    if (h1 > 0.88f) c = new Color(0.92f, 0.92f, 0.95f);
                    else if (h2 > 0.80f) c = new Color(0.12f, 0.12f, 0.14f);
                    else if (h3 > 0.70f) c = new Color(0.50f, 0.48f, 0.46f);
                    else c = new Color(0.34f, 0.35f, 0.37f);

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetMirrorTexture()
        {
            const string key = "Tex_BathroomMirror";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 256;
            var tex = ProceduralCanvas2D.NewTex(key, size, size);

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    // Soft diagonal reflection gradient resembling indoor architectural lighting
                    float diag = (nx * 0.45f + ny * 0.55f);
                    float sheen = Mathf.Sin(diag * Mathf.PI * 1.5f) * 0.08f;
                    bool isBorder = x <= 2 || x >= size - 3 || y <= 2 || y >= size - 3;
                    Color c;
                    if (isBorder)
                    {
                        c = new Color(0.70f, 0.76f, 0.82f);
                    }
                    else
                    {
                        float baseVal = 0.88f + sheen;
                        c = new Color(baseVal * 0.94f, baseVal * 0.98f, baseVal * 1.02f);
                    }
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetElevatorInteriorTexture()
        {
            const string key = "Tex_ElevatorInterior";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 256;
            var tex = ProceduralCanvas2D.NewTex(key, size, size);

            for (int y = 0; y < size; y++)
            {
                bool seam = (y % 64) == 0 || (y % 64) == 1;
                for (int x = 0; x < size; x++)
                {
                    float brushNoise = (ProceduralCanvas2D.Hash01(x * 3 + y * 101) - 0.5f) * 0.05f;
                    float baseV = seam ? 0.42f : 0.78f + brushNoise;
                    tex.SetPixel(x, y, new Color(baseV, baseV + 0.01f, baseV + 0.02f));
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetAccordionGrilleTexture()
        {
            const string key = "Tex_AccordionGrille";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 128;
            var tex = ProceduralCanvas2D.NewTex(key, size, size);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool barA = Mathf.Abs((x % 32) - (y % 32)) <= 2;
                    bool barB = Mathf.Abs((x % 32) + (y % 32) - 32) <= 2;
                    bool vertical = (x % 32) <= 2;

                    tex.SetPixel(x, y, (barA || barB || vertical)
                        ? new Color(0.85f, 0.86f, 0.88f, 1.0f)
                        : new Color(0f, 0f, 0f, 0f));
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetGrassTexture()
        {
            const string key = "Tex_GrassLawn";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 256;
            var tex = ProceduralCanvas2D.NewTex(key, size, size);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Seamless periodic macro lawn variation (exact multiples of 2*PI over texture size)
                    float u = (x / (float)size) * Mathf.PI * 2f;
                    float v = (y / (float)size) * Mathf.PI * 2f;
                    float patch = Mathf.Sin(u * 2f) * Mathf.Cos(v * 2f) * 0.08f;
                    float patch2 = Mathf.Sin(u * 3f + v * 2f) * 0.05f;

                    // Micro grass blades (fine angled streaks)
                    int bladeSeed = (x * 47 + (y * 3) * 89);
                    float bladeNoise = ProceduralCanvas2D.Hash01(bladeSeed) * 0.16f;

                    // Fine speckle
                    float speckle = (ProceduralCanvas2D.Hash01(x * 19 + y * 31) - 0.5f) * 0.06f;

                    float tone = Mathf.Clamp01(0.48f + patch + patch2 + bladeNoise + speckle);

                    // Blend between lush green, golden-green tip, and dark understory shadow
                    Color c = Color.Lerp(
                        new Color(0.12f, 0.24f, 0.08f), // Deep shadow
                        new Color(0.24f, 0.46f, 0.16f), // Lush lawn body
                        tone);

                    if (tone > 0.65f)
                    {
                        c = Color.Lerp(c, new Color(0.38f, 0.54f, 0.20f), (tone - 0.65f) * 2f); // Warm sunlit blades
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetFoliageTexture()
        {
            const string key = "Tex_OrganicFoliage";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 256;
            var tex = ProceduralCanvas2D.NewTex(key, size, size);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Leaf cell pattern (approx 16x16 px cells)
                    int cx = x / 16;
                    int cy = y / 16;
                    int lx = x % 16 - 8;
                    int ly = y % 16 - 8;
                    float cellDist = Mathf.Sqrt(lx * lx + ly * ly) / 8f;

                    float leafHash = ProceduralCanvas2D.Hash01(cx * 53 + cy * 79);
                    float leafGrain = (ProceduralCanvas2D.Hash01(x * 23 + y * 41) - 0.5f) * 0.08f;

                    float shade = Mathf.Clamp01(1.0f - cellDist * 0.45f + leafGrain);

                    Color baseCol = Color.Lerp(
                        new Color(0.10f, 0.24f, 0.08f), // Deep shadow
                        new Color(0.20f, 0.42f, 0.14f), // Mid foliage
                        shade);

                    // Sunlit highlights on leaf centers
                    if (leafHash > 0.55f && cellDist < 0.6f)
                    {
                        baseCol = Color.Lerp(baseCol, new Color(0.32f, 0.56f, 0.22f), 0.35f);
                    }

                    tex.SetPixel(x, y, baseCol);
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        /// <summary>
        /// Generates craggy, furrowed vertical bark texture for campus shade trees (Ficus / Tajibo) (Photos 55, 71).
        /// </summary>
        public Texture2D GetCraggyBarkTexture()
        {
            const string key = "Tex_CraggyBarkFurrows";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 128;
            const int h = 256;
            var tex = ProceduralCanvas2D.NewTex(key, w, h);

            for (int y = 0; y < h; y++)
            {
                float yNorm = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    // Vertical furrow channels with wandering sin-wave displacement
                    float furrowOffset = Mathf.Sin(yNorm * 28f + x * 0.12f) * 4.5f;
                    float fx = (x + furrowOffset) % 24f;
                    float furrowDepth = Mathf.Clamp01(Mathf.Abs(fx - 12f) / 12f);

                    float grain = (ProceduralCanvas2D.Hash01(x * 31 + y * 13) - 0.5f) * 0.08f;
                    float knotHash = ProceduralCanvas2D.Hash01((x / 16) * 41 + (y / 32) * 67);

                    // Deep furrow groove vs weathered ridge wood
                    Color ridge = new Color(0.36f, 0.28f, 0.20f); // Warm weathered bark
                    Color fissure = new Color(0.16f, 0.12f, 0.08f); // Deep fissure shadow
                    Color c = Color.Lerp(fissure, ridge, furrowDepth + grain);

                    // Occasional lichen / moss patch
                    if (knotHash > 0.88f && furrowDepth > 0.4f)
                    {
                        c = Color.Lerp(c, new Color(0.32f, 0.38f, 0.22f), 0.30f);
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetSoilBedTexture()
        {
            const string key = "Tex_SoilBed";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int size = 256;
            var tex = ProceduralCanvas2D.NewTex(key, size, size);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float mulchGrain = ProceduralCanvas2D.Hash01(x * 37 + y * 61);
                    float coarse = Mathf.Sin(x * 0.12f) * Mathf.Cos(y * 0.12f) * 0.06f;

                    // Dark damp organic compost
                    float lum = Mathf.Clamp01(0.12f + coarse + (mulchGrain - 0.5f) * 0.08f);

                    Color c = new Color(lum * 1.2f, lum * 0.85f, lum * 0.55f);
                    // Occasional dry peat moss speckle
                    if (mulchGrain > 0.94f)
                    {
                        c = new Color(0.24f, 0.18f, 0.12f);
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetMuralTexture() => _signage.GetMuralTexture();
        public Texture2D GetBronzePlaqueTexture() => _signage.GetBronzePlaqueTexture();
        public Texture2D GetStudentTvTexture() => _signage.GetStudentTvTexture();
        public Texture2D GetDrinkCoolerTexture() => _signage.GetDrinkCoolerTexture();
        public Texture2D GetFireCabinetTexture() => _signage.GetFireCabinetTexture();
        public Texture2D GetElevatorButtonsTexture() => _signage.GetElevatorButtonsTexture();
        public Texture2D GetLibrarySignTexture() => _signage.GetLibrarySignTexture();
        public Texture2D GetWhiteboardTexture() => _signage.GetWhiteboardTexture();
        public Texture2D GetSignTexture(string key, string text, Color background, Color foreground)
            => _signage.GetSignTexture(key, text, background, foreground);
    }
}
