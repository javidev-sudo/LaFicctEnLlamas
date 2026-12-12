using UnityEngine;
using UnityEngine.UI;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Shared procedural uGUI builder for responsive Screen-Space Overlay HUDs.
    /// Generates high-fidelity procedural 9-slice sprites for cinematic rounded panels,
    /// buttons, borders, and subtle gradient lines with zero external asset dependencies.
    /// </summary>
    public static class CanvasHUDBuilder
    {
        private static Font _cachedFont;
        private static Sprite _cachedPanelSprite;
        private static Sprite _cachedButtonSprite;
        private static Sprite _cachedBorderCardSprite;
        private static Sprite _cachedPillSprite;
        private static Sprite _cachedGradientLineSprite;
        private static Sprite _cachedGrungeIdleButtonSprite;
        private static Sprite _cachedGrungeActiveButtonSprite;
        private static Sprite _cachedGrungePanelSprite;
        private static Sprite _cachedGrungeCardSprite;

        public static void ResetCache()
        {
            _cachedPanelSprite = null;
            _cachedButtonSprite = null;
            _cachedBorderCardSprite = null;
            _cachedPillSprite = null;
            _cachedGradientLineSprite = null;
            _cachedGrungeIdleButtonSprite = null;
            _cachedGrungeActiveButtonSprite = null;
            _cachedGrungePanelSprite = null;
            _cachedGrungeCardSprite = null;
            _cachedScanlineSprite = null;
            _cachedVignetteSprite = null;
            _cachedChamferCardSprite = null;
        }

        public static Font GetDefaultFont()
        {
            if (_cachedFont != null) return _cachedFont;

            _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_cachedFont == null)
                _cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return _cachedFont;
        }

        public static Sprite GetGrungeIdleButtonSprite()
        {
            if (_cachedGrungeIdleButtonSprite != null) return _cachedGrungeIdleButtonSprite;
            _cachedGrungeIdleButtonSprite = CreateGrungeSlabSprite("ProcGrungeIdleButton", 256, 64, 24, 12, GrungeTheme.StoneIron);
            return _cachedGrungeIdleButtonSprite;
        }

        public static Sprite GetGrungeActiveButtonSprite()
        {
            if (_cachedGrungeActiveButtonSprite != null) return _cachedGrungeActiveButtonSprite;
            _cachedGrungeActiveButtonSprite = CreateGrungeSlabSprite("ProcGrungeActiveButton", 256, 64, 24, 12, GrungeTheme.BloodCrimson);
            return _cachedGrungeActiveButtonSprite;
        }

        public static Sprite GetGrungePanelSprite()
        {
            if (_cachedGrungePanelSprite != null) return _cachedGrungePanelSprite;
            _cachedGrungePanelSprite = CreateGrungeSlabSprite("ProcGrungePanel", 128, 256, 16, 16, GrungeTheme.ChassisGraphite);
            return _cachedGrungePanelSprite;
        }

        public static Sprite GetGrungeCardSprite()
        {
            if (_cachedGrungeCardSprite != null) return _cachedGrungeCardSprite;
            _cachedGrungeCardSprite = CreateGrungeSlabSprite("ProcGrungeCard", 128, 128, 16, 16, GrungeTheme.CardDark);
            return _cachedGrungeCardSprite;
        }

        public static Sprite GetRoundedPanelSprite()
        {
            return GetGrungePanelSprite();
        }

        public static Sprite GetRoundedButtonSprite()
        {
            return GetGrungeIdleButtonSprite();
        }

        public static Sprite GetBorderCardSprite()
        {
            return GetGrungeCardSprite();
        }

        public static Sprite GetPillSprite()
        {
            if (_cachedPillSprite != null) return _cachedPillSprite;
            _cachedPillSprite = CreateSlicedRoundedSprite("ProcPillSprite", 32, 15, 1, 0.90f);
            return _cachedPillSprite;
        }

        public static Sprite GetGradientLineSprite()
        {
            if (_cachedGradientLineSprite != null) return _cachedGradientLineSprite;

            const int width = 128;
            const int height = 4;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "ProcGradientLineTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float t = (float)x / (width - 1);
                    float alpha = Mathf.Sin(t * Mathf.PI); // 0 at edges, 1 in center
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            _cachedGradientLineSprite = Sprite.Create(
                tex,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(16, 1, 16, 1));
            return _cachedGradientLineSprite;
        }

        private static Sprite _cachedScanlineSprite;
        public static Sprite GetScanlineSprite()
        {
            if (_cachedScanlineSprite != null) return _cachedScanlineSprite;

            const int width = 4;
            const int height = 4;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "ProcScanlineTex",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };

            for (int x = 0; x < width; x++)
            {
                tex.SetPixel(x, 0, new Color(0f, 0f, 0f, 0f));
                tex.SetPixel(x, 1, new Color(0f, 0f, 0f, 0.45f));
                tex.SetPixel(x, 2, new Color(0f, 0f, 0f, 0f));
                tex.SetPixel(x, 3, new Color(0f, 0f, 0f, 0.45f));
            }
            tex.Apply();

            _cachedScanlineSprite = Sprite.Create(
                tex,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect);
            return _cachedScanlineSprite;
        }

        private static Sprite _cachedVignetteSprite;
        public static Sprite GetVignetteSprite()
        {
            if (_cachedVignetteSprite != null) return _cachedVignetteSprite;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ProcVignetteTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float maxDist = size * 0.707f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center) / maxDist;
                    float alpha = Mathf.SmoothStep(0.15f, 0.95f, dist);
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, alpha));
                }
            }
            tex.Apply();

            _cachedVignetteSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect);
            return _cachedVignetteSprite;
        }

        private static Sprite _cachedChamferCardSprite;
        public static Sprite GetChamferCardSprite()
        {
            if (_cachedChamferCardSprite != null) return _cachedChamferCardSprite;

            const int size = 32;
            const int cut = 7;
            const int border = 2;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ProcChamferCardTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool inTopRightCut = (x >= size - cut) && (y >= size - cut) && ((x - (size - cut)) + (y - (size - cut)) >= cut);
                    bool inBottomLeftCut = (x < cut) && (y < cut) && ((cut - 1 - x) + (cut - 1 - y) >= cut);

                    if (inTopRightCut || inBottomLeftCut)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    bool isBorder = (x < border || x >= size - border || y < border || y >= size - border);
                    if (!isBorder && (x >= size - cut - border) && (y >= size - cut - border))
                    {
                        if ((x - (size - cut)) + (y - (size - cut)) >= cut - border * 1.4f)
                            isBorder = true;
                    }
                    if (!isBorder && (x < cut + border) && (y < cut + border))
                    {
                        if ((cut - 1 - x) + (cut - 1 - y) >= cut - border * 1.4f)
                            isBorder = true;
                    }

                    float a = isBorder ? 1f : 0.82f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();

            _cachedChamferCardSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(cut + 2, cut + 2, cut + 2, cut + 2));
            return _cachedChamferCardSprite;
        }

        private enum GrungeTheme
        {
            StoneIron,
            BloodCrimson,
            ChassisGraphite,
            CardDark
        }

        private static Sprite CreateGrungeSlabSprite(string name, int width, int height, int borderX, int borderY, GrungeTheme theme)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name + "_Tex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float seed = (theme == GrungeTheme.BloodCrimson) ? 54.12f : (theme == GrungeTheme.StoneIron ? 19.84f : 81.33f);

            for (int y = 0; y < height; y++)
            {
                float distBottom = y;
                float distTop = (height - 1) - y;
                float normY = (float)y / (height - 1);

                for (int x = 0; x < width; x++)
                {
                    float distLeft = x;
                    float distRight = (width - 1) - x;
                    float minDist = Mathf.Min(Mathf.Min(distLeft, distRight), Mathf.Min(distBottom, distTop));

                    // Micro-grain hash for fine tactile grit
                    float hash = Mathf.Sin(x * 12.9898f + y * 78.233f + seed) * 43758.5453f;
                    hash = hash - Mathf.Floor(hash);
                    float grain = (hash - 0.5f) * 0.08f;

                    // Procedural jagged edge & corner displacement for chipped rock / cast iron silhouette
                    float edgeNoise1 = Mathf.PerlinNoise(x * 0.12f + seed, y * 0.12f + seed);
                    float edgeNoise2 = Mathf.PerlinNoise(x * 0.32f + seed * 2.0f, y * 0.32f + seed * 2.0f);
                    float edgeWarp = (edgeNoise1 - 0.5f) * 3.5f + (edgeNoise2 - 0.5f) * 2.0f;

                    // Chipped corner rounding (subtle 5px bevel)
                    float cornerRadius = 5.0f;
                    float cornerMod = 0f;
                    if (distLeft < cornerRadius && distBottom < cornerRadius)
                    {
                        float d = Vector2.Distance(new Vector2(distLeft, distBottom), new Vector2(cornerRadius, cornerRadius));
                        cornerMod = -(d - cornerRadius);
                    }
                    else if (distRight < cornerRadius && distBottom < cornerRadius)
                    {
                        float d = Vector2.Distance(new Vector2(distRight, distBottom), new Vector2(cornerRadius, cornerRadius));
                        cornerMod = -(d - cornerRadius);
                    }
                    else if (distLeft < cornerRadius && distTop < cornerRadius)
                    {
                        float d = Vector2.Distance(new Vector2(distLeft, distTop), new Vector2(cornerRadius, cornerRadius));
                        cornerMod = -(d - cornerRadius);
                    }
                    else if (distRight < cornerRadius && distTop < cornerRadius)
                    {
                        float d = Vector2.Distance(new Vector2(distRight, distTop), new Vector2(cornerRadius, cornerRadius));
                        cornerMod = -(d - cornerRadius);
                    }

                    // Occasional perimeter notch / chip
                    float notchHash = Mathf.Sin(x * 47.19f + y * 83.41f + seed) * 43758.5453f;
                    notchHash = notchHash - Mathf.Floor(notchHash);
                    float notch = (minDist < 5.0f && notchHash > 0.95f) ? -2.2f : 0f;

                    float effectiveDist = minDist + edgeWarp + cornerMod + notch;

                    Color pixelColor;

                    switch (theme)
                    {
                        case GrungeTheme.BloodCrimson:
                        {
                            if (effectiveDist < 0.8f)
                            {
                                pixelColor = Color.clear;
                            }
                            else if (effectiveDist < 3.2f)
                            {
                                // Dark coagulated / burnt chipped rim
                                pixelColor = new Color(0.10f, 0.02f, 0.02f, 1f);
                            }
                            else if (effectiveDist < 5.5f)
                            {
                                // Bevel crevice
                                if (distTop < 6.0f)
                                {
                                    // Top edge catch highlight
                                    pixelColor = new Color(Mathf.Clamp01(0.72f + grain), 0.19f, 0.16f, 1f);
                                }
                                else if (distBottom < 6.0f)
                                {
                                    // Bottom shadow bevel
                                    pixelColor = new Color(0.12f, 0.02f, 0.02f, 1f);
                                }
                                else
                                {
                                    pixelColor = new Color(0.30f, 0.07f, 0.06f, 1f);
                                }
                            }
                            else
                            {
                                // Organic multi-scale noise
                                float n1 = Mathf.PerlinNoise(x * 0.035f + seed, y * 0.035f + seed) * 0.5f;
                                float n2 = Mathf.PerlinNoise(x * 0.12f + seed * 1.5f, y * 0.12f + seed * 1.5f) * 0.35f;
                                float n3 = Mathf.PerlinNoise(x * 0.25f + seed * 2.8f, y * 0.25f + seed * 2.8f) * 0.15f;
                                float ns = n1 + n2 + n3;

                                float topGrad = (distTop / (float)height) * 0.06f;
                                float baseR = 0.54f + (ns - 0.5f) * 0.20f + grain * 0.5f + topGrad;

                                // Perimeter darkening toward charred rim
                                if (effectiveDist < 10.0f)
                                {
                                    float t = (effectiveDist - 5.5f) / 4.5f;
                                    baseR *= Mathf.Lerp(0.58f, 1.0f, t);
                                }

                                float g = Mathf.Clamp01(0.10f + (ns - 0.5f) * 0.04f);
                                float b = Mathf.Clamp01(0.08f + (ns - 0.5f) * 0.03f);
                                pixelColor = new Color(Mathf.Clamp01(baseR), g, b, 1f);
                            }
                            break;
                        }

                        case GrungeTheme.StoneIron:
                        {
                            if (effectiveDist < 0.8f)
                            {
                                pixelColor = Color.clear;
                            }
                            else if (effectiveDist < 3.2f)
                            {
                                // Dark stone perimeter / shadow rim
                                pixelColor = new Color(0.06f, 0.06f, 0.07f, 1f);
                            }
                            else if (effectiveDist < 5.5f)
                            {
                                // Bevel rim
                                if (distTop < 6.0f)
                                {
                                    // Top edge catch highlight
                                    float val = Mathf.Clamp01(0.52f + grain);
                                    pixelColor = new Color(val, val, Mathf.Clamp01(val * 1.05f), 1f);
                                }
                                else if (distBottom < 6.0f)
                                {
                                    // Bottom shadow bevel
                                    pixelColor = new Color(0.10f, 0.10f, 0.11f, 1f);
                                }
                                else
                                {
                                    pixelColor = new Color(0.25f, 0.25f, 0.27f, 1f);
                                }
                            }
                            else
                            {
                                // Organic multi-scale noise
                                float n1 = Mathf.PerlinNoise(x * 0.035f + seed, y * 0.035f + seed) * 0.5f;
                                float n2 = Mathf.PerlinNoise(x * 0.12f + seed * 1.5f, y * 0.12f + seed * 1.5f) * 0.35f;
                                float n3 = Mathf.PerlinNoise(x * 0.25f + seed * 2.8f, y * 0.25f + seed * 2.8f) * 0.15f;
                                float ns = n1 + n2 + n3;

                                float topGrad = (distTop / (float)height) * 0.05f;
                                float baseLum = 0.38f + (ns - 0.5f) * 0.16f + grain + topGrad;

                                // Perimeter darkening
                                if (effectiveDist < 10.0f)
                                {
                                    float t = (effectiveDist - 5.5f) / 4.5f;
                                    baseLum *= Mathf.Lerp(0.65f, 1.0f, t);
                                }

                                float lum = Mathf.Clamp01(baseLum);
                                pixelColor = new Color(lum * 0.97f, lum * 0.99f, Mathf.Clamp01(lum * 1.03f), 1f);
                            }
                            break;
                        }

                        case GrungeTheme.ChassisGraphite:
                        {
                            // Left sidebar column background (monolithic dark slate column)
                            if (minDist < 1.5f)
                            {
                                pixelColor = new Color(0.02f, 0.02f, 0.025f, 0.94f);
                            }
                            else
                            {
                                float n1 = Mathf.PerlinNoise(x * 0.04f + seed, y * 0.04f + seed);
                                float baseLum = Mathf.Clamp01(0.045f + (n1 - 0.5f) * 0.020f + grain * 0.25f);
                                pixelColor = new Color(baseLum, baseLum, baseLum * 1.04f, 0.88f);
                            }
                            break;
                        }

                        default: // CardDark
                        {
                            // Semi-transparent matte dark card for options content
                            if (minDist < 1.5f)
                            {
                                pixelColor = new Color(0.02f, 0.02f, 0.025f, 0.92f);
                            }
                            else
                            {
                                float n1 = Mathf.PerlinNoise(x * 0.05f + seed, y * 0.05f + seed);
                                float baseLum = Mathf.Clamp01(0.038f + (n1 - 0.5f) * 0.018f + grain * 0.25f);
                                pixelColor = new Color(baseLum, baseLum, baseLum * 1.03f, 0.85f);
                            }
                            break;
                        }
                    }

                    tex.SetPixel(x, y, pixelColor);
                }
            }
            tex.Apply();

            return Sprite.Create(
                tex,
                new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(borderX, borderY, borderX, borderY));
        }

        private static Sprite CreateSlicedRoundedSprite(string name, int size, int radius, int borderWidth, float fillAlpha)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name + "_Tex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int cx = x < radius ? radius - 1 - x : (x >= size - radius ? x - (size - radius) : 0);
                    int cy = y < radius ? radius - 1 - y : (y >= size - radius ? y - (size - radius) : 0);
                    float dist = Mathf.Sqrt(cx * cx + cy * cy);

                    float outerDist = dist - (radius - 1);
                    float outerAlpha = Mathf.Clamp01(1f - outerDist);

                    if (outerAlpha <= 0.01f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else
                    {
                        bool isBorder = (cx > 0 || cy > 0)
                            ? (dist >= radius - 1 - borderWidth)
                            : (x < borderWidth || x >= size - borderWidth || y < borderWidth || y >= size - borderWidth);

                        float a = isBorder ? outerAlpha : (outerAlpha * fillAlpha);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
            }
            tex.Apply();

            int inset = radius + 2;
            return Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(inset, inset, inset, inset));
        }

        public static Canvas CreateOverlayCanvas(Transform parent, string name, int sortingOrder = 10)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            return canvas;
        }

        public static Image CreatePanel(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 sizeDelta,
            Color backgroundColor,
            Sprite sprite = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = sizeDelta;

            var img = go.AddComponent<Image>();
            img.color = backgroundColor;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }
            img.raycastTarget = false;
            return img;
        }

        public static Text CreateText(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            int fontSize,
            TextAnchor alignment,
            Color color,
            FontStyle fontStyle = FontStyle.Normal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            var text = go.AddComponent<Text>();
            text.font = GetDefaultFont();
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.fontStyle = fontStyle;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            if (fontSize >= 24)
            {
                var outline = go.AddComponent<Outline>();
                outline.effectColor = new Color(0.01f, 0.01f, 0.01f, 0.98f);
                outline.effectDistance = new Vector2(2.0f, -2.0f);

                var shadow = go.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.98f);
                shadow.effectDistance = new Vector2(2.0f, -5.5f);
            }
            else if (fontSize >= 14)
            {
                var outline = go.AddComponent<Outline>();
                outline.effectColor = new Color(0.01f, 0.01f, 0.01f, 0.98f);
                outline.effectDistance = new Vector2(1.2f, -1.2f);

                var shadow = go.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.95f);
                shadow.effectDistance = new Vector2(1.8f, -2.5f);
            }
            else
            {
                // Fine captions and subtitles: subtle shadow only to preserve glyph clarity
                var shadow = go.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.90f);
                shadow.effectDistance = new Vector2(1.0f, -1.0f);
            }

            return text;
        }

        public static void EnsureEventSystem()
        {
            var es = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (es == null)
            {
                var esGo = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
                es = esGo.GetComponent<UnityEngine.EventSystems.EventSystem>();
            }
            var inputSysType = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSysType != null)
            {
                var module = es.GetComponent(inputSysType) ?? es.gameObject.AddComponent(inputSysType);
                var assignMethod = inputSysType.GetMethod("AssignDefaultActions", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                assignMethod?.Invoke(module, null);

                var legacy = es.GetComponent<UnityEngine.EventSystems.StandaloneInputModule>();
                if (legacy != null)
                {
                    if (Application.isPlaying) Object.Destroy(legacy);
                    else Object.DestroyImmediate(legacy);
                }
            }
            else if (es.GetComponent<UnityEngine.EventSystems.StandaloneInputModule>() == null)
            {
                es.gameObject.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }
        }

        public static Button CreateButton(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 sizeDelta,
            Color backgroundColor,
            string label,
            int fontSize = 13,
            Sprite sprite = null)
        {
            EnsureEventSystem();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = sizeDelta;

            var img = go.AddComponent<Image>();
            img.color = backgroundColor;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }
            img.raycastTarget = true;

            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.22f, 1.22f, 1.25f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.78f, 1f);
            colors.selectedColor = Color.white;
            colors.colorMultiplier = 1f;
            btn.colors = colors;

            var text = CreateText(
                go.transform,
                "Label",
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                fontSize,
                TextAnchor.MiddleCenter,
                Color.white,
                FontStyle.Bold);
            text.text = label;
            text.raycastTarget = false;
            if (text.font != null && !string.IsNullOrEmpty(label))
            {
                text.font.RequestCharactersInTexture(label, fontSize, FontStyle.Bold);
            }

            return btn;
        }
    }
}
