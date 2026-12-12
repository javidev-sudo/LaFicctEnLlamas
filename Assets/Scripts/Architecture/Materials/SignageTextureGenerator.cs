using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Generates domain-specific signage, plaques, screens, and prop textures using ProceduralCanvas2D.
    /// </summary>
    public sealed class SignageTextureGenerator
    {
        private readonly Dictionary<string, Texture2D> _textures;

        public SignageTextureGenerator(Dictionary<string, Texture2D> sharedCache)
        {
            _textures = sharedCache;
        }

        public Texture2D GetMuralTexture()
        {
            const string key = "Tex_MuralFront";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 128;
            const int h = 256;
            var tex = ProceduralCanvas2D.NewTex(key, w, h);

            Color deepNavy = new Color(0.06f, 0.12f, 0.28f);
            Color midSlate = new Color(0.10f, 0.22f, 0.46f);
            Color goldAccent = new Color(0.86f, 0.68f, 0.24f);

            for (int y = 0; y < h; y++)
            {
                float tY = y / (float)(h - 1);
                Color rowColor = Color.Lerp(deepNavy, midSlate, tY * 0.6f);
                for (int x = 0; x < w; x++)
                {
                    Color c = rowColor;
                    // Subtle architectural vertical trim lines near edges
                    if (x == 8 || x == w - 9)
                        c = goldAccent;
                    else if (x < 6 || x >= w - 6)
                        c = deepNavy;
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetBronzePlaqueTexture()
        {
            const string key = "Tex_BronzePlaque";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 256;
            const int h = 160;
            var tex = ProceduralCanvas2D.NewTex(key, w, h);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool border = x < 8 || x >= w - 8 || y < 8 || y >= h - 8;
                    bool innerBevel = (x >= 6 && x <= 9) || (x >= w - 10 && x <= w - 7) ||
                                      (y >= 6 && y <= 9) || (y >= h - 10 && y <= h - 7);
                    float noise = (ProceduralCanvas2D.Hash01(x * 17 + y * 41) - 0.5f) * 0.04f;

                    if (border || innerBevel)
                    {
                        float g = 0.68f + noise;
                        tex.SetPixel(x, y, new Color(g + 0.15f, g, g * 0.35f));
                    }
                    else
                    {
                        float b = 0.22f + noise;
                        Color bg = new Color(b + 0.08f, b + 0.02f, b * 0.4f);

                        bool isTextLine = (y >= 115 && y <= 122) || (y >= 92 && y <= 97) ||
                                          (y >= 75 && y <= 80) || (y >= 58 && y <= 63) ||
                                          (y >= 35 && y <= 40);
                        if (isTextLine && x > 28 && x < w - 28 && ((x / 3) % 2 == 0))
                            tex.SetPixel(x, y, new Color(0.82f, 0.70f, 0.28f));
                        else
                            tex.SetPixel(x, y, bg);
                    }
                }
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetStudentTvTexture()
        {
            const string key = "Tex_StudentTv";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 512;
            const int h = 288;
            var tex = ProceduralCanvas2D.NewTex(key, w, h);

            Color topBannerCol = new Color(0.08f, 0.24f, 0.65f); // UAGRM dark blue
            Color redAccentCol = new Color(0.85f, 0.12f, 0.15f); // Institutional red
            Color cardBgCol = new Color(0.06f, 0.10f, 0.20f);
            Color darkBgCol = new Color(0.02f, 0.04f, 0.08f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (y >= 244)
                        tex.SetPixel(x, y, topBannerCol);
                    else if (y >= 238)
                        tex.SetPixel(x, y, redAccentCol);
                    else if (y <= 36)
                        tex.SetPixel(x, y, new Color(0.05f, 0.14f, 0.38f));
                    else
                    {
                        bool isLeftBox = x >= 24 && x <= 244 && y >= 50 && y <= 224;
                        bool isRightBox = x >= 268 && x <= 488 && y >= 50 && y <= 224;
                        if (isLeftBox || isRightBox)
                        {
                            bool border = (x == 24 || x == 244 || x == 268 || x == 488 || y == 50 || y == 224);
                            tex.SetPixel(x, y, border ? new Color(0.24f, 0.54f, 0.94f) : cardBgCol);
                        }
                        else
                        {
                            tex.SetPixel(x, y, darkBgCol);
                        }
                    }
                }
            }

            // Top Header: Institutional title
            ProceduralCanvas2D.DrawSimpleText(tex, 24, 258, "FICCT - ATENCION AL ESTUDIANTE", Color.white, 2);

            // Left Card: TURNO ACTUAL
            ProceduralCanvas2D.DrawSimpleText(tex, 68, 185, "TURNO ACTUAL", new Color(0.45f, 0.75f, 1f), 2);
            ProceduralCanvas2D.DrawSimpleText(tex, 62, 95, "A-24", Color.yellow, 6);

            // Right Card: VENTANILLA
            ProceduralCanvas2D.DrawSimpleText(tex, 310, 185, "VENTANILLA", new Color(0.45f, 0.75f, 1f), 2);
            ProceduralCanvas2D.DrawSimpleText(tex, 342, 95, "01", Color.green, 6);

            // Bottom Footer
            ProceduralCanvas2D.DrawSimpleText(tex, 32, 14, "SISTEMA DE GESTION DE TRAMITES - MODULO 236", Color.white, 1);

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetDrinkCoolerTexture()
        {
            const string key = "Tex_DrinkCooler";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 128;
            const int h = 256;
            var tex = ProceduralCanvas2D.NewTex(key, w, h);

            Color[] bottleColors =
            {
                new Color(0.85f, 0.12f, 0.14f),
                new Color(0.12f, 0.28f, 0.75f),
                new Color(0.18f, 0.65f, 0.22f),
                new Color(0.92f, 0.55f, 0.10f),
                new Color(0.88f, 0.88f, 0.92f),
                new Color(0.15f, 0.15f, 0.18f),
            };

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool frame = x < 6 || x >= w - 6 || y < 6 || y >= h - 6;
                    if (frame)
                        tex.SetPixel(x, y, new Color(0.78f, 0.10f, 0.12f));
                    else if (y > 224)
                        tex.SetPixel(x, y, new Color(0.92f, 0.15f, 0.18f));
                    else
                    {
                        int shelf = (y - 10) / 42;
                        int shelfY = (y - 10) % 42;
                        if (shelfY < 3)
                            tex.SetPixel(x, y, new Color(0.7f, 0.7f, 0.72f));
                        else
                        {
                            int col = (x - 8) / 16;
                            int colX = (x - 8) % 16;
                            if (colX >= 2 && colX <= 13 && shelfY < 36)
                            {
                                int cIdx = (col + shelf * 2) % bottleColors.Length;
                                float bottleShade = (colX == 2 || colX == 13) ? 0.65f : (colX >= 5 && colX <= 7 ? 1.25f : 1.0f);
                                Color bc = bottleColors[cIdx] * bottleShade;
                                bc.a = 1.0f;
                                tex.SetPixel(x, y, bc);
                            }
                            else
                            {
                                tex.SetPixel(x, y, new Color(0.12f, 0.16f, 0.20f));
                            }
                        }
                    }
                }
            }

            ProceduralCanvas2D.DrawSimpleText(tex, 24, 235, "BEBIDAS", Color.white, 1);

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetFireCabinetTexture()
        {
            const string key = "Tex_FireCabinet";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 128;
            const int h = 160;
            var tex = ProceduralCanvas2D.NewTex(key, w, h);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool redFrame = x < 12 || x >= w - 12 || y < 12 || y >= h - 12 ||
                                    (x >= 12 && x <= 16) || (x >= w - 16 && x <= w - 12) ||
                                    (y >= 12 && y <= 16) || (y >= h - 16 && y <= h - 12);
                    if (redFrame)
                        tex.SetPixel(x, y, new Color(0.78f, 0.12f, 0.12f));
                    else
                    {
                        float distCenter = Vector2.Distance(new Vector2(x, y), new Vector2(64, 75));
                        if (distCenter >= 20 && distCenter <= 38)
                        {
                            float rAngle = Mathf.Sin(distCenter * 0.8f) * 0.1f;
                            tex.SetPixel(x, y, new Color(0.85f + rAngle, 0.84f, 0.82f));
                        }
                        else if (distCenter < 20)
                            tex.SetPixel(x, y, new Color(0.82f, 0.65f, 0.22f));
                        else
                            tex.SetPixel(x, y, new Color(0.18f, 0.22f, 0.26f));
                    }
                }
            }

            ProceduralCanvas2D.DrawSimpleText(tex, 22, 138, "INCENDIO", Color.white, 1);
            ProceduralCanvas2D.DrawSimpleText(tex, 32, 22, "MANGUERA", Color.white, 1);

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetElevatorButtonsTexture()
        {
            const string key = "Tex_ElevatorButtons";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 96;
            const int h = 256;
            var tex = ProceduralCanvas2D.NewTex(key, w, h);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float n = (ProceduralCanvas2D.Hash01(x * 7 + y * 37) - 0.5f) * 0.04f;
                    float v = 0.72f + n;
                    tex.SetPixel(x, y, new Color(v, v, v));
                }
            }

            for (int y = 212; y <= 244; y++)
            {
                for (int x = 16; x <= 80; x++)
                    tex.SetPixel(x, y, (x == 16 || x == 80 || y == 212 || y == 244) ? Color.black : new Color(0.04f, 0.04f, 0.06f));
            }
            ProceduralCanvas2D.DrawSimpleText(tex, 40, 222, "PB", new Color(0.1f, 0.8f, 1f), 2);

            string[] buttonLabels = { "4", "3", "2", "1", "PB", "-1" };
            for (int i = 0; i < buttonLabels.Length; i++)
            {
                ProceduralCanvas2D.DrawSimpleText(tex, 40, 180 - i * 28, buttonLabels[i], Color.black, 1);
            }

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetLibrarySignTexture()
        {
            const string key = "Tex_LibrarySign";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 512;
            const int h = 128;
            var tex = ProceduralCanvas2D.NewTex(key, w, h);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float n = (ProceduralCanvas2D.Hash01(x * 19 + y * 43) - 0.5f) * 0.02f;
                    tex.SetPixel(x, y, new Color(0.93f + n, 0.93f + n, 0.91f + n));
                }
            }

            ProceduralCanvas2D.DrawSimpleText(tex, 60, 84, "BIBLIOTECA ESPECIALIZADA", new Color(0.24f, 0.28f, 0.35f), 2);
            ProceduralCanvas2D.DrawSimpleText(tex, 24, 52, "LIC. MARIO GOMBER ZEBALLOS CRUZ", new Color(0.12f, 0.16f, 0.22f), 2);
            ProceduralCanvas2D.DrawSimpleText(tex, 160, 20, "F.I.C.C.T. - U.A.G.R.M.", new Color(0.18f, 0.38f, 0.72f), 2);

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetWhiteboardTexture()
        {
            const string key = "Tex_WhiteboardDrawn";
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            const int w = 256;
            const int h = 128;
            var tex = ProceduralCanvas2D.NewTex(key, w, h);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool frame = x < 4 || x >= w - 4 || y < 4 || y >= h - 4;
                    tex.SetPixel(x, y, frame ? new Color(0.72f, 0.74f, 0.76f) : new Color(0.97f, 0.98f, 0.99f));
                }
            }

            ProceduralCanvas2D.DrawSimpleText(tex, 18, 98, "ARQUITECTURA DE SOFTWARE", new Color(0.10f, 0.25f, 0.65f), 1);
            ProceduralCanvas2D.DrawSimpleText(tex, 18, 76, "PATRONES Y MICROSERVICIOS", new Color(0.15f, 0.15f, 0.18f), 1);
            ProceduralCanvas2D.DrawSimpleText(tex, 18, 54, "1. DOMAIN MODEL", new Color(0.75f, 0.15f, 0.15f), 1);
            ProceduralCanvas2D.DrawSimpleText(tex, 18, 36, "2. CLEAN ARCHITECTURE", new Color(0.10f, 0.55f, 0.20f), 1);
            ProceduralCanvas2D.DrawSimpleText(tex, 18, 18, "3. CONTINUOUS DELIVERY", new Color(0.10f, 0.25f, 0.65f), 1);

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }

        public Texture2D GetSignTexture(string key, string text, Color background, Color foreground)
        {
            if (_textures.TryGetValue(key, out Texture2D existing)) return existing;

            string clean = text.ToUpperInvariant();
            int charCount = Mathf.Max(1, clean.Length);
            int w = charCount > 14 ? 512 : 256;
            const int h = 128;
            var tex = ProceduralCanvas2D.NewTex(key, w, h);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool border = x < 4 || x >= w - 4 || y < 4 || y >= h - 4;
                    tex.SetPixel(x, y, border ? Color.Lerp(background, foreground, 0.25f) : background);
                }
            }

            int scale = Mathf.Clamp((w - 32) / (charCount * 6), 1, 14);
            int totalTextW = charCount * 6 * scale - scale;
            int startX = Mathf.Max(4, (w - totalTextW) / 2);
            int startY = Mathf.Max(4, (h - 7 * scale) / 2);

            ProceduralCanvas2D.DrawSimpleText(tex, startX, startY, clean, foreground, scale);

            tex.Apply();
            _textures[key] = tex;
            return tex;
        }
    }
}
