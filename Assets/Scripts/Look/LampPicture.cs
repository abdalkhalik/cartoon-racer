using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Where the lamps of a track shine, as a small picture of the track seen from above, and the beam of the
    /// head lights as another one. The Medium graphics look at them once per pixel instead of calculating
    /// every lamp there (Shaders/MidLevel.hlsl). Lamps never move, so the picture is painted once per track,
    /// and only when Medium is on.
    /// </summary>
    public static class LampPicture
    {
        const int Size = 256;       // about two metres each: what is stored changes slowly, the shader does the rest
        const float Reach = 13f;    // metres above and below a lamp that it lights, about as far as to the side
        const float Most = 2f;      // brightest value in the picture
        const int BeamSize = 64;
        const float BeamLength = 56f;

        static readonly int PictureId = Shader.PropertyToID("_CRLampMap");
        static readonly int PlaceId = Shader.PropertyToID("_CRLampMapPlace");
        static readonly int HeightId = Shader.PropertyToID("_CRLampMapHeight");
        static readonly int BeamId = Shader.PropertyToID("_CRBeamMap");

        static readonly List<HeadLights.LampEntry> Lamps = new List<HeadLights.LampEntry>();
        static Texture2D _picture;
        static Texture2D _beam;
        static bool _painted;
        static Vector4 _place, _height;

        struct Dot
        {
            public Vector3 Light;   // on the ground
            public Vector3 Hue;     // of the lamps above, also when their light does not reach the ground
            public float Near;      // 1 below a lamp, 0 where the nearest one ends
            public float Weight, Height;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Lamps.Clear();
            _painted = false;
        }

        /// <summary>The lamps of a new track, or null for none.</summary>
        internal static void SetLamps(List<HeadLights.LampEntry> lamps)
        {
            Lamps.Clear();
            if (lamps != null) Lamps.AddRange(lamps);
            _painted = false;
            Show();
        }

        /// <summary>Paints what is missing and hands it to the shaders, if they look at it.</summary>
        internal static void Show()
        {
            if (GraphicsQuality.Applied != GraphicsLevel.Medium) return;

            if (_beam == null) _beam = PaintBeam();
            Shader.SetGlobalTexture(BeamId, _beam);

            if (Lamps.Count > 0 && (!_painted || _picture == null)) Paint();
            if (_picture != null) Shader.SetGlobalTexture(PictureId, _picture);
            Shader.SetGlobalVector(PlaceId, Lamps.Count > 0 ? _place : Vector4.zero);
            Shader.SetGlobalVector(HeightId, _height);
        }

        /// <summary>No lamps until the next <see cref="Show"/>.</summary>
        internal static void Hide()
        {
            Shader.SetGlobalVector(PlaceId, Vector4.zero);
        }

        static void Paint()
        {
            Vector3 low = Lamps[0].Position, high = low;
            float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
            for (int i = 0; i < Lamps.Count; i++)
            {
                Vector3 p = Lamps[i].Position;
                float r = Lamps[i].Radius;
                low = Vector3.Min(low, p);
                high = Vector3.Max(high, p);
                x0 = Mathf.Min(x0, p.x - r);
                x1 = Mathf.Max(x1, p.x + r);
                z0 = Mathf.Min(z0, p.z - r);
                z1 = Mathf.Max(z1, p.z + r);
            }

            // Two dark dots on every side: what lies outside reads them.
            float stepX = (x1 - x0) / (Size - 5), stepZ = (z1 - z0) / (Size - 5);
            x0 -= 2f * stepX;
            z0 -= 2f * stepZ;
            float heights = Mathf.Max(1f, high.y - low.y);

            var dots = new Dot[Size * Size];
            for (int i = 0; i < Lamps.Count; i++) AddLamp(dots, Lamps[i], x0, z0, stepX, stepZ);

            var pixels = new Color32[Size * Size];
            for (int z = 0; z < Size; z++)
            {
                for (int x = 0; x < Size; x++)
                {
                    int at = z * Size + x;
                    Dot d = dots[at];
                    if (d.Weight <= 0f) continue;

                    // What is stored is the light at the height of the lamp: the shader takes away what is lost
                    // on the way down (or up), and comes to exactly this light on the ground.
                    float lamp = d.Height / d.Weight;
                    float way = (lamp - Ground(x0 + x * stepX, z0 + z * stepZ)) / Reach;
                    float light = Mathf.Max(d.Light.x, Mathf.Max(d.Light.y, d.Light.z));
                    float value = light > 0f ? Mathf.Pow(light, 1f / 3f) + way * way : Mathf.Min(d.Near, way * way);
                    Vector3 hue = light > 0f ? d.Light : d.Hue;
                    hue /= Mathf.Max(1e-6f, Mathf.Max(hue.x, Mathf.Max(hue.y, hue.z)));
                    float scale = Mathf.Min(value, Most) / Most;
                    pixels[at] = new Color(hue.x * scale, hue.y * scale, hue.z * scale, (lamp - low.y) / heights);
                }
            }

            if (_picture == null) _picture = Make("CR_LampPicture", Size, TextureFormat.RGBA32);
            _picture.SetPixels32(pixels);
            _picture.Apply(false, false);
            _place = new Vector4(1f / (Size * stepX), 1f / (Size * stepZ),
                (0.5f - x0 / stepX) / Size, (0.5f - z0 / stepZ) / Size);
            _height = new Vector4(1f / Reach, low.y, heights, 0f);
            _painted = true;
        }

        static void AddLamp(Dot[] dots, HeadLights.LampEntry lamp, float x0, float z0, float stepX, float stepZ)
        {
            float r = lamp.Radius;
            Vector3 p = lamp.Position;
            float strongest = Mathf.Max(lamp.LinearColor.x, Mathf.Max(lamp.LinearColor.y, lamp.LinearColor.z));
            int left = Mathf.Max(0, Mathf.FloorToInt((p.x - r - x0) / stepX) - 1), right = Mathf.Min(Size - 1, Mathf.CeilToInt((p.x + r - x0) / stepX) + 1);
            int front = Mathf.Max(0, Mathf.FloorToInt((p.z - r - z0) / stepZ) - 1), back = Mathf.Min(Size - 1, Mathf.CeilToInt((p.z + r - z0) / stepZ) + 1);
            for (int z = front; z <= back; z++)
            {
                for (int x = left; x <= right; x++)
                {
                    int at = z * Size + x;
                    float wx = x0 + x * stepX, wz = z0 + z * stepZ;
                    float aside = (wx - p.x) * (wx - p.x) + (wz - p.z) * (wz - p.z);
                    float near = Mathf.Max(0f, 1f - aside / (r * r)) * Mathf.Min(1f, strongest);

                    // The heights of several lamps are mixed smoothly, or a line would show between them.
                    float weight = near * near + 1e-4f;
                    dots[at].Weight += weight;
                    dots[at].Height += weight * p.y;
                    dots[at].Near = Mathf.Max(dots[at].Near, near);
                    if (near <= 0f) continue;
                    dots[at].Hue += lamp.LinearColor * (near * near);

                    // The same light as in the full shaders (HeadLights.hlsl), on flat ground.
                    float down = p.y - Ground(wx, wz);
                    float far = Mathf.Sqrt(aside + down * down);
                    float u = 1f - far / r;
                    if (u <= 0f) continue;
                    float fall = u * u * u * (3f - 2f * u) * Mathf.Clamp01((down / Mathf.Max(far, 0.01f) + 0.35f) / 1.35f);
                    dots[at].Light += lamp.LinearColor * fall;
                }
            }
        }

        static float Ground(float x, float z)
        {
            return TrackTerrain.SampleHeight(x, z);
        }

        // Across: from the middle of the beam to its edge. Up: the root of the way in front of the vehicle.
        static Texture2D PaintBeam()
        {
            var bytes = new byte[BeamSize * BeamSize];
            for (int y = 0; y < BeamSize; y++)
            {
                float v = y / (BeamSize - 1f), z = v * v * BeamLength;
                float range = Soft(0.35f, 5.2f, z) * Mathf.Clamp01(1f - (z - 14f) * 0.0244f) / (1f + 0.0010f * z * z);
                float bright = Soft(3f, 7.5f, z) * (1f - Soft(19f, 31f, z));
                for (int x = 0; x < BeamSize; x++)
                {
                    float side = x / (BeamSize - 1f);
                    float light = (1f - Soft(0.42f, 1f, side)) * range * (0.62f + 0.62f * bright * (1f - Soft(0f, 0.58f, side)));
                    bytes[y * BeamSize + x] = (byte)Mathf.RoundToInt(Mathf.Clamp01(light / 1.25f) * 255f);
                }
            }
            Texture2D picture = Make("CR_BeamPicture", BeamSize, TextureFormat.R8);
            picture.SetPixelData(bytes, 0);
            picture.Apply(false, false);
            return picture;
        }

        static float Soft(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        // Stays readable: Android can lose what is on the graphics chip and Unity then loads it again.
        static Texture2D Make(string name, int size, TextureFormat format)
        {
            return new Texture2D(size, size, format, false, true)
            {
                name = name,
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 0
            };
        }
    }
}
