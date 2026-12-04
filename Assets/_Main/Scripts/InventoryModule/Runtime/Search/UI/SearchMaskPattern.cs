using System.Collections.Generic;
using UnityEngine;

namespace InventoryModule
{
    public static class SearchMaskPattern
    {
        private const int PatternSize = 256;

        private static readonly Dictionary<(Color Background, Color Stripe, float Spacing, float Angle, float Noise), Sprite> PatternCache = new();

        public static Sprite GetPattern(Color background, Color stripe, float spacing, float angle, float noise)
        {
            var key = (background, stripe, spacing, angle, noise);

            if (PatternCache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            var sprite = CreatePattern(background, stripe, spacing, angle, noise);
            PatternCache[key] = sprite;

            return sprite;
        }

        private static Sprite CreatePattern(Color background, Color stripe, float spacing, float angle, float noise)
        {
            var texture = new Texture2D(PatternSize, PatternSize, TextureFormat.RGBA32, false)
            {
                name = "SearchMaskPattern",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };

            var radians = angle * Mathf.Deg2Rad;
            var directionX = Mathf.Cos(radians);
            var directionY = Mathf.Sin(radians);
            var safeSpacing = Mathf.Max(1f, spacing);
            var pixels = new Color[PatternSize * PatternSize];

            for (var y = 0; y < PatternSize; y++)
            {
                for (var x = 0; x < PatternSize; x++)
                {
                    var projection = (x * directionX + y * directionY) / safeSpacing;
                    var wave = Mathf.Sin(projection * Mathf.PI * 2f);
                    var blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.35f, 0.35f, wave));
                    var color = Color.Lerp(background, stripe, blend);

                    if (noise > 0f)
                    {
                        var noiseValue = (Mathf.PerlinNoise(x * 0.07f, y * 0.07f) - 0.5f) * noise;
                        color.r = Mathf.Clamp01(color.r + noiseValue);
                        color.g = Mathf.Clamp01(color.g + noiseValue);
                        color.b = Mathf.Clamp01(color.b + noiseValue);
                    }

                    pixels[y * PatternSize + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);

            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, PatternSize, PatternSize),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect);
            sprite.name = "SearchMaskPattern";
            sprite.hideFlags = HideFlags.DontSave;

            return sprite;
        }
    }
}

