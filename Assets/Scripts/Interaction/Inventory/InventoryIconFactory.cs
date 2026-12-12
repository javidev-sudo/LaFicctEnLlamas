using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Generates crisp procedural 64x64 fallback sprites for inventory items
    /// so every item has a distinct UI icon before final 2D art is supplied.
    /// </summary>
    public static class InventoryIconFactory
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite GetOrCreateIcon(string itemId, Color accent)
        {
            string key = $"{itemId}_{ColorUtility.ToHtmlStringRGBA(accent)}";
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color bg = new Color(0.10f, 0.11f, 0.13f, 0.95f);
            Color border = new Color(accent.r, accent.g, accent.b, 0.75f);
            Color fg = Color.Lerp(accent, Color.white, 0.45f);
            Color hi = new Color(1f, 0.96f, 0.85f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBorder = x < 2 || x >= size - 2 || y < 2 || y >= size - 2;
                    tex.SetPixel(x, y, isBorder ? border : bg);
                }
            }

            string id = (itemId ?? string.Empty).ToLowerInvariant();
            if (id.Contains("llave"))
            {
                DrawCircle(tex, 20, 40, 10, fg);
                DrawCircle(tex, 20, 40, 5, bg);
                DrawRect(tex, 28, 37, 24, 6, fg);
                DrawRect(tex, 42, 30, 4, 8, fg);
                DrawRect(tex, 48, 32, 4, 6, fg);
            }
            else if (id.Contains("tranquil"))
            {
                DrawRect(tex, 18, 28, 26, 10, fg);
                DrawRect(tex, 44, 32, 10, 2, hi);
                DrawRect(tex, 12, 31, 6, 4, hi);
                DrawRect(tex, 24, 30, 12, 6, accent);
            }
            else if (id.Contains("encendedor"))
            {
                DrawRect(tex, 22, 12, 20, 26, fg);
                DrawRect(tex, 26, 38, 12, 4, hi);
                DrawCircle(tex, 32, 49, 6, new Color(1f, 0.55f, 0.15f, 1f));
                DrawCircle(tex, 32, 48, 3, hi);
            }
            else if (id.Contains("material"))
            {
                DrawRect(tex, 18, 14, 28, 32, accent);
                DrawRect(tex, 22, 46, 10, 6, fg);
                DrawRect(tex, 24, 24, 16, 12, hi);
            }
            else if (id.Contains("celular"))
            {
                DrawRect(tex, 21, 10, 22, 44, fg);
                DrawRect(tex, 24, 16, 16, 32, new Color(0.22f, 0.55f, 0.85f, 1f));
                DrawCircle(tex, 32, 13, 2, hi);
            }
            else if (id.Contains("linterna"))
            {
                DrawRect(tex, 14, 26, 24, 12, fg);
                DrawRect(tex, 38, 22, 10, 20, hi);
                DrawRect(tex, 48, 25, 6, 14, new Color(1f, 0.92f, 0.55f, 0.7f));
            }
            else if (id.Contains("extintor"))
            {
                DrawRect(tex, 23, 12, 18, 32, new Color(0.85f, 0.14f, 0.14f, 1f));
                DrawRect(tex, 28, 44, 8, 6, hi);
                DrawRect(tex, 36, 42, 10, 4, fg);
                DrawRect(tex, 26, 22, 12, 10, hi);
            }
            else
            {
                DrawCircle(tex, 32, 32, 14, fg);
                DrawCircle(tex, 32, 32, 7, hi);
            }

            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            Cache[key] = sprite;
            return sprite;
        }

        private static void DrawRect(Texture2D tex, int x0, int y0, int w, int h, Color c)
        {
            for (int y = y0; y < y0 + h; y++)
            {
                if (y < 0 || y >= tex.height) continue;
                for (int x = x0; x < x0 + w; x++)
                {
                    if (x < 0 || x >= tex.width) continue;
                    tex.SetPixel(x, y, c);
                }
            }
        }

        private static void DrawCircle(Texture2D tex, int cx, int cy, int r, Color c)
        {
            int r2 = r * r;
            for (int y = cy - r; y <= cy + r; y++)
            {
                if (y < 0 || y >= tex.height) continue;
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x < 0 || x >= tex.width) continue;
                    int dx = x - cx, dy = y - cy;
                    if (dx * dx + dy * dy <= r2) tex.SetPixel(x, y, c);
                }
            }
        }
    }
}
