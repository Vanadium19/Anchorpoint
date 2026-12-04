using UnityEngine;

namespace InventoryModule
{
    public static class ItemBorderSprites
    {
        private const int TextureSize = 8;
        private const int BorderWidth = 1;

        private static Sprite _sprite;

        public static Sprite Get()
        {
            if (_sprite != null)
                return _sprite;

            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                name = "ItemBorder",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.HideAndDontSave,
            };

            var colors = new Color[TextureSize * TextureSize];

            for (var y = 0; y < TextureSize; y++)
            {
                for (var x = 0; x < TextureSize; x++)
                {
                    var isBorder = x < BorderWidth || x >= TextureSize - BorderWidth ||
                                   y < BorderWidth || y >= TextureSize - BorderWidth;
                    colors[y * TextureSize + x] = isBorder ? Color.white : Color.clear;
                }
            }

            texture.SetPixels(colors);
            texture.Apply(false, true);

            var border = new Vector4(BorderWidth, BorderWidth, BorderWidth, BorderWidth);
            _sprite = Sprite.Create(texture, new Rect(0f, 0f, TextureSize, TextureSize),
                new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, border);
            _sprite.name = "ItemBorder";
            _sprite.hideFlags = HideFlags.HideAndDontSave;

            return _sprite;
        }
    }
}
