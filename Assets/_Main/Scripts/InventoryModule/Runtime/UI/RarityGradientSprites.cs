using System.Collections.Generic;
using UnityEngine;

namespace InventoryModule
{
    public static class RarityGradientSprites
    {
        private const int TextureHeight = 64;

        private static readonly Dictionary<Gradient, Sprite> Cache = new();

        public static Sprite Get(Gradient gradient)
        {
            if (gradient == null)
                return null;

            if (Cache.TryGetValue(gradient, out var sprite) && sprite != null)
                return sprite;

            sprite = Create(gradient);
            Cache[gradient] = sprite;
            return sprite;
        }

        private static Sprite Create(Gradient gradient)
        {
            var texture = new Texture2D(1, TextureHeight, TextureFormat.RGBA32, false)
            {
                name = "RarityGradient",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };

            var colors = new Color[TextureHeight];

            for (var y = 0; y < TextureHeight; y++)
                colors[y] = gradient.Evaluate(y / (TextureHeight - 1f));

            texture.SetPixels(colors);
            texture.Apply(false, true);

            var sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, TextureHeight),
                new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
            sprite.name = "RarityGradient";
            sprite.hideFlags = HideFlags.HideAndDontSave;

            return sprite;
        }
    }
}
