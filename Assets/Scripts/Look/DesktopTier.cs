using System;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// The first graphics level of a computer while the setting is Automatic. Real graphics cards get Ultra, the
    /// ones inside the processor High or Medium, a computer without a driver Low, and anything not known High.
    /// Only a first level: <see cref="FrameTimeWatch"/> corrects it by the frame times of the races.
    /// </summary>
    public static class DesktopTier
    {
        const int LowMemoryMB = 3400;
        const int FewProcessors = 2;
        const int UltraProcessors = 5;  // Ultra builds the fullest world: more than two cores with two threads each
        const int UltraVideoMB = 2800;
        const int MinShaderLevel = 45;  // shader model 4.5: older ones cannot draw the real world

        // Computer screens go from 1 to 8 million pixels. Up to these sizes a level draws the full screen.
        const float LowPixels = 1.35e6f;
        const float MediumPixels = 2.10e6f; // 1920 x 1080
        const float HighPixels = 3.70e6f;   // 2560 x 1440

        public static GraphicsLevel LevelFor(string gpu, int videoMB, int memoryMB, int processors, int shaderLevel, out string reason)
        {
            if (memoryMB > 0 && memoryMB < LowMemoryMB)
            {
                reason = "little memory";
                return GraphicsLevel.Low;
            }
            if (shaderLevel < MinShaderLevel)
            {
                reason = "old graphics driver";
                return GraphicsLevel.Low;
            }
            if (processors > 0 && processors <= FewProcessors)
            {
                reason = "few processor cores";
                return GraphicsLevel.Low;
            }

            GraphicsLevel? level = LevelOfCard(gpu);
            if (!level.HasValue)
            {
                reason = "graphics card not known";
                return GraphicsLevel.High;
            }
            reason = "graphics card";
            if (level.Value == GraphicsLevel.Ultra
                && ((processors > 0 && processors < UltraProcessors) || (videoMB > 0 && videoMB < UltraVideoMB)))
            {
                reason = "graphics card with a small processor or memory";
                return GraphicsLevel.High;
            }
            return level.Value;
        }

        /// <summary>The picture size to start with on a computer screen of so many pixels.</summary>
        public static float RenderScale(GraphicsLevel level, float screenPixels, float normal)
        {
            if (level == GraphicsLevel.Ultra || screenPixels < 1f) return normal;
            float pixels = level == GraphicsLevel.Low ? LowPixels : level == GraphicsLevel.Medium ? MediumPixels : HighPixels;
            float scale = Mathf.Min(normal, Mathf.Sqrt(pixels / screenPixels));
            return Mathf.Round(Mathf.Clamp(scale, GraphicsQuality.MinRenderScale, 1f) * 100f) * 0.01f;
        }

        // "NVIDIA GeForce RTX 3070 Laptop GPU", "Intel(R) UHD Graphics 620", "AMD Radeon(TM) Graphics",
        // "AMD Radeon RX 580", "AMD Radeon 780M Graphics", "Intel(R) Arc(TM) A750 Graphics"
        static GraphicsLevel? LevelOfCard(string gpu)
        {
            if (string.IsNullOrEmpty(gpu)) return null;
            string s = gpu.ToLowerInvariant().Replace("(r)", "").Replace("(tm)", "");

            // Drawn by the processor: Windows without a graphics driver, or a remote desktop.
            if (Has(s, "basic render") || Has(s, "basic display") || Has(s, "swiftshader") || Has(s, "llvmpipe") || Has(s, "warp"))
                return GraphicsLevel.Low;

            if (Has(s, "intel")) return Intel(s);
            if (Has(s, "nvidia") || Has(s, "geforce")) return Nvidia(s);
            if (Has(s, "radeon") || Has(s, "amd")) return Amd(s);
            if (Has(s, "adreno")) return Has(s, " x1") || Has(s, " x2") ? GraphicsLevel.High : GraphicsLevel.Medium;
            return null;
        }

        static GraphicsLevel? Intel(string s)
        {
            int model;
            if (Has(s, "arc"))
            {
                // A card has its number behind the letter; "Arc Graphics" and "Arc 140V" sit in the processor.
                model = Mathf.Max(After(s, " a"), After(s, " b"));
                return model >= 500 ? GraphicsLevel.Ultra : GraphicsLevel.High;
            }
            if (Has(s, "iris xe")) return GraphicsLevel.High;
            if (Has(s, "iris") || Has(s, "uhd")) return GraphicsLevel.Medium;
            model = After(s, "hd graphics ");
            // HD 500 and 505 are in the smallest processors, HD 2000 to 4600 in those of 2011 to 2014.
            if (model == 500 || model == 505 || (model >= 2000 && model < 5000)) return GraphicsLevel.Low;
            if (Has(s, "hd graphics")) return model > 0 ? GraphicsLevel.Medium : GraphicsLevel.Low;
            return null;
        }

        static GraphicsLevel? Nvidia(string s)
        {
            if (Has(s, "rtx")) return GraphicsLevel.Ultra;
            int model = After(s, "gtx ");
            if (model >= 1000)
                return model == 1050 ? GraphicsLevel.High : GraphicsLevel.Ultra;
            if (model >= 400)
            {
                int place = model % 100; // 970: 70
                bool laptop = Has(s, model + "m");
                if (model >= 900 && place >= 70 && !laptop) return GraphicsLevel.Ultra;
                return place >= 60 && model >= 700 ? GraphicsLevel.High : GraphicsLevel.Medium;
            }
            model = After(s, " mx");
            if (model > 0) return model >= 450 ? GraphicsLevel.High : GraphicsLevel.Medium;
            model = After(s, "geforce gt ");
            if (model > 0) return model >= 1000 ? GraphicsLevel.Medium : GraphicsLevel.Low;
            if (After(s, "geforce ") > 0) return After(s, "geforce ") >= 800 ? GraphicsLevel.Medium : GraphicsLevel.Low; // GeForce 940MX, 210
            return null;
        }

        static GraphicsLevel? Amd(string s)
        {
            int model = After(s, " rx ");
            if (model >= 1000 || Has(s, "rx vega")) return GraphicsLevel.Ultra;
            if (model > 0) return model % 100 >= 70 || model >= 900 ? GraphicsLevel.Ultra : GraphicsLevel.High; // RX 460, 560
            if (Has(s, "radeon vii") || Has(s, " r9 ")) return GraphicsLevel.Ultra;

            // In the processor: "Radeon 780M Graphics", "Radeon Vega 8 Graphics", "Radeon Graphics".
            model = After(s, "radeon ");
            if (model > 0 && Has(s, model + "m")) return model % 100 >= 40 ? GraphicsLevel.High : GraphicsLevel.Medium;
            if (Has(s, "graphics")) return GraphicsLevel.Medium;
            return null;
        }

        static bool Has(string s, string part)
        {
            return s.IndexOf(part, StringComparison.Ordinal) >= 0;
        }

        // The number right behind these letters, or -1.
        static int After(string s, string part)
        {
            for (int at = s.IndexOf(part, StringComparison.Ordinal); at >= 0; at = s.IndexOf(part, at + 1, StringComparison.Ordinal))
            {
                int i = at + part.Length, value = 0, digits = 0;
                while (i < s.Length && s[i] >= '0' && s[i] <= '9' && digits < 6)
                {
                    value = value * 10 + (s[i++] - '0');
                    digits++;
                }
                if (digits > 0) return value;
            }
            return -1;
        }
    }
}
