using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// The small pictures of random greys that NoisePicture.hlsl reads for all smooth noise
    /// (ground patches, cracks, dust, water). Two pictures for the whole game, 80 KB together:
    /// the greys themselves, and the same with the three neighbours of every grey for wave slopes.
    /// </summary>
    public static class NoisePicture
    {
        public const int Size = 128;

        static readonly int PropNoiseTex = Shader.PropertyToID("_CRNoiseTex");
        static readonly int PropCornersTex = Shader.PropertyToID("_CRNoiseCornersTex");
        static Texture2D _picture;
        static Texture2D _corners;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void MakeBeforeFirstScene()
        {
            Ensure();
        }

        /// <summary>Makes the pictures if they are missing and hands them to all shaders.</summary>
        public static void Ensure()
        {
            if (_picture == null || _corners == null)
            {
                var greys = new byte[Size * Size];
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                        greys[y * Size + x] = (byte)Mathf.Clamp(Mathf.FloorToInt(Hash(x, y) * 256f), 0, 255);

                if (_picture == null)
                    _picture = Make("CR_NoisePicture", TextureFormat.R8, FilterMode.Bilinear, greys);

                if (_corners == null)
                {
                    // Red = this grey, green = the one to the right, blue = above, alpha = above right.
                    var four = new byte[Size * Size * 4];
                    for (int y = 0; y < Size; y++)
                    {
                        int above = (y + 1) % Size;
                        for (int x = 0; x < Size; x++)
                        {
                            int right = (x + 1) % Size;
                            int at = (y * Size + x) * 4;
                            four[at] = greys[y * Size + x];
                            four[at + 1] = greys[y * Size + right];
                            four[at + 2] = greys[above * Size + x];
                            four[at + 3] = greys[above * Size + right];
                        }
                    }
                    _corners = Make("CR_NoiseCorners", TextureFormat.RGBA32, FilterMode.Point, four);
                }
            }
            Shader.SetGlobalTexture(PropNoiseTex, _picture);
            Shader.SetGlobalTexture(PropCornersTex, _corners);
        }

        // Stays readable: Android can lose what is on the graphics chip and Unity then loads it again.
        static Texture2D Make(string name, TextureFormat format, FilterMode filter, byte[] data)
        {
            var picture = new Texture2D(Size, Size, format, false, true)
            {
                name = name,
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = filter,
                anisoLevel = 0
            };
            picture.SetPixelData(data, 0);
            picture.Apply(false, false);
            return picture;
        }

        // The same random number as Hash21 in the shaders.
        static float Hash(float x, float y)
        {
            float a = Frac(x * 0.1031f), b = Frac(y * 0.1031f), c = a;
            float d = a * (b + 33.33f) + b * (c + 33.33f) + c * (a + 33.33f);
            a += d; b += d; c += d;
            return Frac((a + b) * c);
        }

        static float Frac(float v)
        {
            return v - Mathf.Floor(v);
        }
    }
}
