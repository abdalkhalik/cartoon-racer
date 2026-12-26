using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// At Medium every kind of ground is drawn by its own short program (Shaders/GroundMid.hlsl): the road,
    /// plain terrain, the paved grounds of factory and city, and the wild ones of mine, volcano and candy
    /// land. So is the street of the riverside town (Shaders/SceneryMid.hlsl). The graphics chips of phones
    /// are slowed down by every part of a program, also by those that never run. The other levels have one
    /// program for all of them (Editor/GroundVariants.cs leaves the rest out of the game).
    /// </summary>
    public static class GroundPrograms
    {
        public const string Road = "_GROUND_ROAD", Plain = "_GROUND_PLAIN", Slabs = "_GROUND_SLABS", Wild = "_GROUND_WILD",
            Street = "_GROUND_STREET";
        static readonly string[] All = { Road, Plain, Slabs, Wild, Street };

        static readonly int ModeId = Shader.PropertyToID("_GroundMode");
        static readonly int StreetId = Shader.PropertyToID("_RoadMode");
        static readonly int NearId = Shader.PropertyToID("_LayerNear");
        static readonly int MainId = Shader.PropertyToID("_LayerMain");
        // Never emptied on purpose: MatFactory keeps its materials as long.
        static readonly List<Material> Grounds = new List<Material>();

        /// <summary>A road, street or terrain material whose layers are set.</summary>
        internal static void Add(Material ground)
        {
            if (ground == null || !(ground.HasProperty(ModeId) || ground.HasProperty(StreetId))) return;
            if (!Grounds.Contains(ground)) Grounds.Add(ground);
            Set(ground, GraphicsQuality.Applied == GraphicsLevel.Medium);
        }

        internal static void Apply(GraphicsLevel level)
        {
            Grounds.RemoveAll(m => m == null);
            for (int i = 0; i < Grounds.Count; i++) Set(Grounds[i], level == GraphicsLevel.Medium);
        }

        /// <summary>The program that has everything this ground needs. GroundMid.hlsl asks for the same layers.</summary>
        public static string For(Material ground)
        {
            if (!ground.HasProperty(ModeId)) return ground.GetFloat(StreetId) > 0.5f ? Street : null;
            if (ground.GetFloat(ModeId) < 0.5f) return Road;
            int near = Mathf.RoundToInt(ground.GetFloat(NearId)), main = Mathf.RoundToInt(ground.GetFloat(MainId));
            if (main == 39 && (near == 37 || near == 6)) return Slabs;
            if ((near == 21 && main == 20) || (near == 30 && main == 21) || (near == 53 && main == 51)) return Wild;
            return Plain;
        }

        static void Set(Material ground, bool medium)
        {
            string own = medium ? For(ground) : null;
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i] == own) ground.EnableKeyword(All[i]);
                else ground.DisableKeyword(All[i]);
            }
        }
    }
}
