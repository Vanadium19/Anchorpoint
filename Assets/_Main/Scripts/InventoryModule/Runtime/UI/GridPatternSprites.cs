using System.Collections.Generic;
using UnityEngine;

namespace InventoryModule
{
    public static class GridPatternSprites
    {
        private static readonly int[,] Bayer4 =
        {
            { 0, 8, 2, 10 },
            { 12, 4, 14, 6 },
            { 3, 11, 1, 9 },
            { 15, 7, 13, 5 },
        };

        private static readonly Dictionary<(GridBackgroundPattern Pattern, Color Primary, Color Secondary), Sprite> Cache = new();

        public static Sprite Get(GridBackgroundPattern pattern, Color primary, Color secondary)
        {
            if (pattern == GridBackgroundPattern.Solid)
                return null;

            var key = (pattern, primary, secondary);

            if (Cache.TryGetValue(key, out var sprite) && sprite != null)
                return sprite;

            sprite = Create(pattern, primary, secondary);
            Cache[key] = sprite;
            return sprite;
        }

        private static Sprite Create(GridBackgroundPattern pattern, Color primary, Color secondary)
        {
            var size = pattern == GridBackgroundPattern.Checker ? 2 : 4;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"GridPattern_{pattern}",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.HideAndDontSave,
            };

            var colors = new Color[size * size];

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                    colors[y * size + x] = IsPatternPixel(pattern, x, y) ? secondary : primary;
            }

            texture.SetPixels(colors);
            texture.Apply(false, true);

            var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
            sprite.name = $"GridPattern_{pattern}";
            sprite.hideFlags = HideFlags.HideAndDontSave;

            return sprite;
        }

        private static bool IsPatternPixel(GridBackgroundPattern pattern, int x, int y)
        {
            return pattern switch
            {
                GridBackgroundPattern.Checker => ((x + y) & 1) == 0,
                GridBackgroundPattern.Dots => (x & 1) == 0 && (y & 1) == 0,
                GridBackgroundPattern.HorizontalStripes => (y & 1) == 0,
                GridBackgroundPattern.DiagonalStripes => (x + y) % 4 == 0,
                GridBackgroundPattern.Crosshatch => (x + y) % 4 == 0 || ((x - y) & 3) == 0,
                GridBackgroundPattern.Bayer => Bayer4[y & 3, x & 3] < 8,
                _ => false,
            };
        }
    }
}
