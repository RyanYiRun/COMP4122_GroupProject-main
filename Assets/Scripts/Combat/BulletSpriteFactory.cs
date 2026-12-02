using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// Draws the round bullet sprites in code so both sides share one look (coloured core,
    /// black rim) without shipping extra textures.
    /// </summary>
    public static class BulletSpriteFactory
    {
        private const int Size = 32;
        private const float OutlineWidth = 4f;

        /// <summary>A soft filled disc, used for the ground slam warning.</summary>
        public static Sprite CreateDisc(Color fill)
        {
            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float radius = Size * 0.5f;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = x + 0.5f - radius;
                    float dy = y + 0.5f - radius;
                    float distance = Mathf.Sqrt((dx * dx) + (dy * dy));
                    Color pixel = distance > radius - 1f ? Color.clear : fill;
                    if (pixel.a > 0f && distance > radius - 3f)
                    {
                        pixel.a *= 0.6f;
                    }

                    texture.SetPixel(x, y, pixel);
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }

        /// <summary>A thin annulus, used for the slam shock ring.</summary>
        public static Sprite CreateRing(Color fill)
        {
            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float radius = Size * 0.5f;
            float inner = radius - 4f;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = x + 0.5f - radius;
                    float dy = y + 0.5f - radius;
                    float distance = Mathf.Sqrt((dx * dx) + (dy * dy));
                    bool inside = distance <= radius && distance >= inner;
                    texture.SetPixel(x, y, inside ? fill : Color.clear);
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }
        public static Sprite CreateCircle(Color fill)
        {
            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float radius = Size * 0.5f;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = x + 0.5f - radius;
                    float dy = y + 0.5f - radius;
                    float distance = Mathf.Sqrt((dx * dx) + (dy * dy));

                    Color pixel;
                    if (distance > radius - 0.5f)
                    {
                        pixel = Color.clear;
                    }
                    else if (distance > radius - OutlineWidth)
                    {
                        pixel = Color.black;
                    }
                    else
                    {
                        pixel = fill;
                    }

                    texture.SetPixel(x, y, pixel);
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }
    }
}
