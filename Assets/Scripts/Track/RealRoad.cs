using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Builds photographic real-look roads, kerbs, paint-line styling and deterministic puddles
    /// for all ready land tracks other than Tigris Riverside (REAL.md PART 2, sections 12 &amp; 14).
    /// Leaves every physics collider, MeshFilter, trigger and UnityEngine.Random sequence untouched.
    /// </summary>
    public static class RealRoad
    {
        /// <summary>
        /// Global surface id 17 (Leaves) from REAL.md section 9, stored here as a constant so
        /// surface tables stay unambiguous alongside <see cref="RealLook.Leaves"/>.
        /// </summary>
        internal const int LayerLeaves = 17;

        const int ColumnsAcross = 9; // 8 quads across, denser near edges for smooth verge creep
        const float MinLiftMetres = 0.002f;
        const float MaxLiftMetres = 0.025f;

        static readonly float[] ColFracs =
        {
            0.00f, 0.07f, 0.17f, 0.30f, 0.50f, 0.70f, 0.83f, 0.93f, 1.00f
        };

        static readonly int PropGroundMode     = Shader.PropertyToID("_GroundMode");
        static readonly int PropLayerNear      = Shader.PropertyToID("_LayerNear");
        static readonly int PropLayerMain      = Shader.PropertyToID("_LayerMain");
        static readonly int PropLayerSteep     = Shader.PropertyToID("_LayerSteep");
        static readonly int PropLayerPatch     = Shader.PropertyToID("_LayerPatch");
        static readonly int PropTileNear       = Shader.PropertyToID("_TileNear");
        static readonly int PropTileMain       = Shader.PropertyToID("_TileMain");
        static readonly int PropTileSteep      = Shader.PropertyToID("_TileSteep");
        static readonly int PropTilePatch      = Shader.PropertyToID("_TilePatch");
        static readonly int PropTintNear       = Shader.PropertyToID("_TintNear");
        static readonly int PropTintMain       = Shader.PropertyToID("_TintMain");
        static readonly int PropTintSteep      = Shader.PropertyToID("_TintSteep");
        static readonly int PropTintPatch      = Shader.PropertyToID("_TintPatch");
        static readonly int PropDustColor      = Shader.PropertyToID("_DustColor");
        static readonly int PropTintKeep       = Shader.PropertyToID("_TintKeep");
        static readonly int PropNormalStrength = Shader.PropertyToID("_NormalStrength");
        static readonly int PropMacroStrength  = Shader.PropertyToID("_MacroStrength");
        static readonly int PropWetResponse    = Shader.PropertyToID("_WetResponse");
        static readonly int PropSnowResponse   = Shader.PropertyToID("_SnowResponse");
        static readonly int PropBaseWet        = Shader.PropertyToID("_BaseWet");
        static readonly int PropCityNight      = Shader.PropertyToID("_CityNight");
        static readonly int PropSunGloss       = Shader.PropertyToID("_SunGloss");

        internal struct RoadConfig
        {
            public int LayerA;
            public int LayerB;
            public Color TintA;
            public Color TintB;
            public Color DustTint;
            public float CrownHeight;
            public float RoughAmp;
            public float RutDepth;
            public float EdgeCreepMin;
            public float EdgeCreepMax;
            public float CenterCreep;
            public float TrackClear;
            public float DustEdge;
            public bool InvertTrackShareB; // Glacier: Snow edges, slick blue Ice in tracks
            public bool HasPaintedLines;
            public bool AsphaltTyreMarks;
            public float WetResponse;
            public float SnowResponse;
            public float BaseWet;
            public float CityNight;
            public float NormalStrength;
            public int PuddleCount;
            public int KerbLayer;
            public Color KerbBaseColor;
            public Color KerbCornerColor;
            public Color KerbCornerAlt;
            public float KerbHeight;
            public float KerbWidth;
            public bool KerbTimber;
            public bool KerbSnow;
            public int ShortcutLayer;
            public Color ShortcutColor;
        }

        internal struct TerrainConfig
        {
            public int LayerNear;
            public int LayerMain;
            public int LayerSteep;
            public int LayerPatch;
            public Color TintNear;
            public Color TintMain;
            public Color TintSteep;
            public Color TintPatch;
            public float TintKeep;
            public float NormalStrength;
            public float MacroStrength;
            public float WetResponse;
            public float SnowResponse;
            public float BaseWet;
            public float CityNight;
        }

        /// <summary>Per-world and per-level road surface configuration matching REAL.md sections 9, 12 and 14.</summary>
        internal static RoadConfig GetRoadConfig(TrackDefinition def)
        {
            var cfg = new RoadConfig
            {
                LayerA = RealLook.Asphalt,
                LayerB = RealLook.DryGrass,
                TintA = new Color(0.36f, 0.36f, 0.35f),
                TintB = new Color(0.62f, 0.56f, 0.43f),
                DustTint = new Color(0.50f, 0.44f, 0.34f),
                CrownHeight = 0.014f,
                RoughAmp = 0.003f,
                RutDepth = 0.0f,
                EdgeCreepMin = 0.35f,
                EdgeCreepMax = 1.35f,
                CenterCreep = 0.06f,
                TrackClear = 0.55f,
                DustEdge = 0.38f,
                InvertTrackShareB = false,
                HasPaintedLines = true,
                AsphaltTyreMarks = true,
                WetResponse = 1.0f,
                SnowResponse = 1.0f,
                BaseWet = 0.0f,
                CityNight = 0.0f,
                NormalStrength = 1.0f,
                PuddleCount = 0,
                KerbLayer = RealLook.StoneBlock,
                KerbBaseColor = new Color(0.56f, 0.54f, 0.49f),
                KerbCornerColor = new Color(0.74f, 0.24f, 0.20f),
                KerbCornerAlt = new Color(0.84f, 0.82f, 0.76f),
                KerbHeight = 0.12f,
                KerbWidth = 0.88f,
                KerbTimber = false,
                KerbSnow = false,
                ShortcutLayer = RealLook.DirtRoad,
                ShortcutColor = new Color(0.56f, 0.44f, 0.31f)
            };

            if (def == null) return cfg;

            string name = def.Name ?? string.Empty;
            bool isDirtRally = string.Equals(name, "Dirt Rally", StringComparison.OrdinalIgnoreCase);
            bool isIronValley = string.Equals(name, "Iron Valley", StringComparison.OrdinalIgnoreCase);
            bool isNeonMoto = string.Equals(name, "Neon Moto GP", StringComparison.OrdinalIgnoreCase);
            bool isSteelYard = string.Equals(name, "Steel Yard", StringComparison.OrdinalIgnoreCase);
            bool isAshBattalion = string.Equals(name, "Ash Battalion", StringComparison.OrdinalIgnoreCase);

            switch (def.Theme)
            {
                case TrackTheme.SunnyMeadow:
                    if (isDirtRally || isIronValley || def.Surface == SurfaceType.Dirt)
                    {
                        cfg.LayerA = RealLook.DirtRoad;
                        cfg.LayerB = RealLook.StonyDirt;
                        cfg.TintA = isIronValley
                            ? new Color(0.54f, 0.46f, 0.34f)
                            : new Color(0.64f, 0.50f, 0.36f);
                        cfg.TintB = new Color(0.52f, 0.46f, 0.37f);
                        cfg.DustTint = new Color(0.58f, 0.48f, 0.36f);
                        cfg.CrownHeight = 0.013f;
                        cfg.RoughAmp = 0.008f;
                        cfg.RutDepth = 0.005f;
                        cfg.EdgeCreepMin = 0.65f;
                        cfg.EdgeCreepMax = 2.40f;
                        cfg.CenterCreep = 0.34f;
                        cfg.TrackClear = 0.72f;
                        cfg.DustEdge = 0.52f;
                        cfg.HasPaintedLines = false;
                        cfg.AsphaltTyreMarks = false;
                        cfg.PuddleCount = isDirtRally ? 8 : 0;
                        cfg.KerbLayer = RealLook.StoneBlock;
                        cfg.KerbBaseColor = new Color(0.54f, 0.49f, 0.41f);
                        cfg.KerbCornerColor = isIronValley
                            ? new Color(0.76f, 0.62f, 0.24f)
                            : new Color(0.78f, 0.34f, 0.20f);
                        cfg.KerbCornerAlt = new Color(0.80f, 0.76f, 0.66f);
                        cfg.KerbHeight = 0.14f;
                    }
                    else
                    {
                        // English country lane tarmac with dry verge grass creeping at edges.
                        cfg.LayerA = RealLook.Asphalt;
                        cfg.LayerB = RealLook.DryGrass;
                        cfg.TintA = new Color(0.36f, 0.36f, 0.35f);
                        cfg.TintB = new Color(0.60f, 0.54f, 0.40f);
                        cfg.DustTint = new Color(0.52f, 0.47f, 0.36f);
                        cfg.EdgeCreepMin = 0.35f;
                        cfg.EdgeCreepMax = 1.35f;
                        cfg.CenterCreep = 0.04f;
                        cfg.HasPaintedLines = true;
                        cfg.AsphaltTyreMarks = true;
                        cfg.PuddleCount = 0;
                    }
                    break;

                case TrackTheme.Farm:
                    cfg.LayerA = RealLook.DirtRoad;
                    cfg.LayerB = RealLook.Grass;
                    cfg.TintA = new Color(0.66f, 0.54f, 0.38f);
                    cfg.TintB = new Color(0.49f, 0.51f, 0.31f);
                    cfg.DustTint = new Color(0.62f, 0.53f, 0.38f);
                    cfg.CrownHeight = 0.013f;
                    cfg.RoughAmp = 0.008f;
                    cfg.RutDepth = 0.005f;
                    cfg.EdgeCreepMin = 0.75f;
                    cfg.EdgeCreepMax = 2.60f;
                    cfg.CenterCreep = 0.38f;
                    cfg.TrackClear = 0.78f;
                    cfg.DustEdge = 0.46f;
                    cfg.HasPaintedLines = false;
                    cfg.AsphaltTyreMarks = false;
                    cfg.KerbLayer = RealLook.Planks;
                    cfg.KerbBaseColor = new Color(0.46f, 0.37f, 0.27f);
                    cfg.KerbCornerColor = new Color(0.76f, 0.28f, 0.22f);
                    cfg.KerbCornerAlt = new Color(0.84f, 0.80f, 0.70f);
                    cfg.KerbHeight = 0.13f;
                    cfg.KerbTimber = true;
                    cfg.ShortcutLayer = RealLook.Soil;
                    cfg.ShortcutColor = new Color(0.44f, 0.34f, 0.24f);
                    break;

                case TrackTheme.Forest:
                    cfg.LayerA = RealLook.DirtRoad;
                    cfg.LayerB = LayerLeaves;
                    cfg.TintA = new Color(0.52f, 0.41f, 0.30f);
                    cfg.TintB = new Color(0.49f, 0.38f, 0.23f);
                    cfg.DustTint = new Color(0.44f, 0.35f, 0.24f);
                    cfg.CrownHeight = 0.012f;
                    cfg.RoughAmp = 0.008f;
                    cfg.RutDepth = 0.005f;
                    cfg.EdgeCreepMin = 0.85f;
                    cfg.EdgeCreepMax = 2.85f;
                    cfg.CenterCreep = 0.40f;
                    cfg.TrackClear = 0.76f;
                    cfg.DustEdge = 0.35f;
                    cfg.HasPaintedLines = false;
                    cfg.AsphaltTyreMarks = false;
                    cfg.BaseWet = 0.08f;
                    cfg.PuddleCount = 10;
                    cfg.KerbLayer = RealLook.Bark;
                    cfg.KerbBaseColor = new Color(0.38f, 0.32f, 0.25f);
                    cfg.KerbCornerColor = new Color(0.80f, 0.64f, 0.26f);
                    cfg.KerbCornerAlt = new Color(0.76f, 0.74f, 0.66f);
                    cfg.KerbHeight = 0.15f;
                    cfg.KerbTimber = true;
                    cfg.ShortcutLayer = RealLook.DirtRoad;
                    cfg.ShortcutColor = new Color(0.45f, 0.35f, 0.24f);
                    break;

                case TrackTheme.Swamp:
                    cfg.LayerA = RealLook.Mud;
                    cfg.LayerB = RealLook.StonyDirt;
                    cfg.TintA = new Color(0.38f, 0.32f, 0.25f);
                    cfg.TintB = new Color(0.49f, 0.40f, 0.30f);
                    cfg.DustTint = new Color(0.32f, 0.28f, 0.21f);
                    cfg.CrownHeight = 0.011f;
                    cfg.RoughAmp = 0.009f;
                    cfg.RutDepth = 0.016f;
                    cfg.EdgeCreepMin = 0.80f;
                    cfg.EdgeCreepMax = 2.60f;
                    cfg.CenterCreep = 0.36f;
                    cfg.TrackClear = 0.82f;
                    cfg.DustEdge = 0.22f;
                    cfg.HasPaintedLines = false;
                    cfg.AsphaltTyreMarks = false;
                    cfg.BaseWet = 0.41f;
                    cfg.PuddleCount = 18;
                    cfg.KerbLayer = RealLook.Planks;
                    cfg.KerbBaseColor = new Color(0.34f, 0.30f, 0.23f);
                    cfg.KerbCornerColor = new Color(0.43f, 0.35f, 0.22f);
                    cfg.KerbCornerAlt = new Color(0.32f, 0.29f, 0.19f);
                    cfg.KerbHeight = 0.14f;
                    cfg.KerbTimber = true;
                    cfg.ShortcutLayer = RealLook.Mud;
                    cfg.ShortcutColor = new Color(0.28f, 0.24f, 0.18f);
                    break;

                case TrackTheme.Dunes:
                    cfg.LayerA = RealLook.DirtRoad;
                    cfg.LayerB = RealLook.DuneSand;
                    cfg.TintA = new Color(0.76f, 0.64f, 0.44f);
                    cfg.TintB = new Color(0.81f, 0.69f, 0.47f);
                    cfg.DustTint = new Color(0.80f, 0.68f, 0.46f);
                    cfg.CrownHeight = 0.012f;
                    cfg.RoughAmp = 0.008f;
                    cfg.RutDepth = 0.005f;
                    cfg.EdgeCreepMin = 1.00f;
                    cfg.EdgeCreepMax = 3.20f;
                    cfg.CenterCreep = 0.44f;
                    cfg.TrackClear = 0.72f;
                    cfg.DustEdge = 0.68f;
                    cfg.HasPaintedLines = false;
                    cfg.AsphaltTyreMarks = false;
                    cfg.KerbLayer = RealLook.Sandstone;
                    cfg.KerbBaseColor = new Color(0.74f, 0.59f, 0.40f);
                    cfg.KerbCornerColor = new Color(0.82f, 0.42f, 0.20f);
                    cfg.KerbCornerAlt = new Color(0.88f, 0.79f, 0.60f);
                    cfg.KerbHeight = 0.14f;
                    cfg.ShortcutLayer = RealLook.DuneSand;
                    cfg.ShortcutColor = new Color(0.74f, 0.60f, 0.38f);
                    break;

                case TrackTheme.Beach:
                    cfg.LayerA = RealLook.BeachSand;
                    cfg.LayerB = RealLook.DuneSand;
                    cfg.TintA = new Color(0.68f, 0.59f, 0.46f);
                    cfg.TintB = new Color(0.78f, 0.70f, 0.54f);
                    cfg.DustTint = new Color(0.78f, 0.71f, 0.56f);
                    cfg.CrownHeight = 0.011f;
                    cfg.RoughAmp = 0.007f;
                    cfg.RutDepth = 0.005f;
                    cfg.EdgeCreepMin = 0.90f;
                    cfg.EdgeCreepMax = 2.90f;
                    cfg.CenterCreep = 0.36f;
                    cfg.TrackClear = 0.70f;
                    cfg.DustEdge = 0.55f;
                    cfg.HasPaintedLines = false;
                    cfg.AsphaltTyreMarks = false;
                    cfg.KerbLayer = RealLook.Planks;
                    cfg.KerbBaseColor = new Color(0.64f, 0.58f, 0.48f);
                    cfg.KerbCornerColor = new Color(0.24f, 0.64f, 0.74f);
                    cfg.KerbCornerAlt = new Color(0.88f, 0.84f, 0.74f);
                    cfg.KerbHeight = 0.13f;
                    cfg.KerbTimber = true;
                    cfg.ShortcutLayer = RealLook.DuneSand;
                    cfg.ShortcutColor = new Color(0.70f, 0.61f, 0.45f);
                    break;

                case TrackTheme.Mesa:
                    cfg.LayerA = RealLook.StonyDirt;
                    cfg.LayerB = RealLook.DirtRoad;
                    cfg.TintA = new Color(0.64f, 0.46f, 0.34f);
                    cfg.TintB = new Color(0.72f, 0.52f, 0.36f);
                    cfg.DustTint = new Color(0.72f, 0.51f, 0.35f);
                    cfg.CrownHeight = 0.012f;
                    cfg.RoughAmp = 0.008f;
                    cfg.RutDepth = 0.005f;
                    cfg.EdgeCreepMin = 0.70f;
                    cfg.EdgeCreepMax = 2.45f;
                    cfg.CenterCreep = 0.32f;
                    cfg.TrackClear = 0.70f;
                    cfg.DustEdge = 0.60f;
                    cfg.HasPaintedLines = false;
                    cfg.AsphaltTyreMarks = false;
                    cfg.KerbLayer = RealLook.RedRock;
                    cfg.KerbBaseColor = new Color(0.60f, 0.38f, 0.26f);
                    cfg.KerbCornerColor = new Color(0.84f, 0.36f, 0.18f);
                    cfg.KerbCornerAlt = new Color(0.88f, 0.78f, 0.60f);
                    cfg.KerbHeight = 0.15f;
                    cfg.ShortcutLayer = RealLook.DirtRoad;
                    cfg.ShortcutColor = new Color(0.60f, 0.42f, 0.29f);
                    break;

                case TrackTheme.Volcano:
                    cfg.LayerA = RealLook.SmoothAsphalt;
                    cfg.LayerB = RealLook.BurntGround;
                    cfg.TintA = new Color(0.25f, 0.23f, 0.24f);
                    cfg.TintB = new Color(0.32f, 0.28f, 0.25f);
                    cfg.DustTint = new Color(0.28f, 0.25f, 0.24f);
                    cfg.CrownHeight = 0.012f;
                    cfg.RoughAmp = isAshBattalion ? 0.007f : 0.005f;
                    cfg.RutDepth = 0.002f;
                    cfg.EdgeCreepMin = 0.70f;
                    cfg.EdgeCreepMax = 2.35f;
                    cfg.CenterCreep = 0.22f;
                    cfg.TrackClear = 0.72f;
                    cfg.DustEdge = 0.45f;
                    cfg.HasPaintedLines = false;
                    cfg.AsphaltTyreMarks = true;
                    cfg.SnowResponse = 0.0f;
                    cfg.KerbLayer = RealLook.Rock;
                    cfg.KerbBaseColor = new Color(0.26f, 0.24f, 0.25f);
                    cfg.KerbCornerColor = new Color(0.92f, 0.36f, 0.12f);
                    cfg.KerbCornerAlt = new Color(0.38f, 0.32f, 0.30f);
                    cfg.KerbHeight = 0.15f;
                    cfg.ShortcutLayer = RealLook.BurntGround;
                    cfg.ShortcutColor = new Color(0.28f, 0.24f, 0.22f);
                    break;

                case TrackTheme.Glacier:
                    cfg.LayerA = RealLook.Snow;
                    cfg.LayerB = RealLook.Ice;
                    cfg.TintA = new Color(0.76f, 0.81f, 0.87f);
                    cfg.TintB = new Color(0.56f, 0.74f, 0.88f);
                    cfg.DustTint = new Color(0.84f, 0.89f, 0.94f);
                    cfg.CrownHeight = 0.008f;
                    cfg.RoughAmp = 0.005f;
                    cfg.RutDepth = 0.004f;
                    cfg.EdgeCreepMin = 0.80f;
                    cfg.EdgeCreepMax = 2.40f;
                    cfg.CenterCreep = 0.22f;
                    cfg.TrackClear = 0.0f;
                    cfg.InvertTrackShareB = true; // slick blue glacier ice along wheel lines, snow berms on edges
                    cfg.DustEdge = 0.28f;
                    cfg.HasPaintedLines = false;
                    cfg.AsphaltTyreMarks = false;
                    cfg.WetResponse = 0.45f;
                    cfg.SnowResponse = 0.40f;
                    cfg.KerbLayer = RealLook.Snow;
                    cfg.KerbBaseColor = new Color(0.80f, 0.86f, 0.92f);
                    cfg.KerbCornerColor = new Color(0.20f, 0.56f, 0.84f);
                    cfg.KerbCornerAlt = new Color(0.86f, 0.30f, 0.26f);
                    cfg.KerbHeight = 0.16f;
                    cfg.KerbWidth = 0.96f;
                    cfg.KerbSnow = true;
                    cfg.ShortcutLayer = RealLook.PatchySnow;
                    cfg.ShortcutColor = new Color(0.68f, 0.74f, 0.80f);
                    break;

                case TrackTheme.Mine:
                    cfg.LayerA = RealLook.StonyDirt;
                    cfg.LayerB = RealLook.Rock;
                    cfg.TintA = new Color(0.38f, 0.36f, 0.39f);
                    cfg.TintB = new Color(0.42f, 0.41f, 0.45f);
                    cfg.DustTint = new Color(0.34f, 0.32f, 0.35f);
                    cfg.CrownHeight = 0.011f;
                    cfg.RoughAmp = 0.008f;
                    cfg.RutDepth = 0.004f;
                    cfg.EdgeCreepMin = 0.65f;
                    cfg.EdgeCreepMax = 2.25f;
                    cfg.CenterCreep = 0.28f;
                    cfg.TrackClear = 0.70f;
                    cfg.DustEdge = 0.38f;
                    cfg.HasPaintedLines = false;
                    cfg.AsphaltTyreMarks = false;
                    cfg.WetResponse = 0.25f;
                    cfg.SnowResponse = 0.0f;
                    cfg.BaseWet = 0.18f;
                    cfg.KerbLayer = RealLook.Rock;
                    cfg.KerbBaseColor = new Color(0.36f, 0.35f, 0.38f);
                    cfg.KerbCornerColor = new Color(0.32f, 0.72f, 0.84f);
                    cfg.KerbCornerAlt = new Color(0.68f, 0.54f, 0.32f);
                    cfg.KerbHeight = 0.15f;
                    cfg.ShortcutLayer = RealLook.StonyDirt;
                    cfg.ShortcutColor = new Color(0.34f, 0.32f, 0.35f);
                    break;

                case TrackTheme.RobotFactory:
                    cfg.LayerA = RealLook.ConcreteFloor;
                    cfg.LayerB = RealLook.Asphalt;
                    cfg.TintA = isSteelYard
                        ? new Color(0.36f, 0.38f, 0.41f)
                        : new Color(0.42f, 0.43f, 0.44f);
                    cfg.TintB = new Color(0.28f, 0.29f, 0.30f);
                    cfg.DustTint = new Color(0.35f, 0.34f, 0.32f);
                    cfg.CrownHeight = 0.012f;
                    cfg.RoughAmp = 0.003f;
                    cfg.EdgeCreepMin = 0.40f;
                    cfg.EdgeCreepMax = 1.60f;
                    cfg.CenterCreep = 0.14f;
                    cfg.TrackClear = 0.45f;
                    cfg.DustEdge = 0.28f;
                    cfg.HasPaintedLines = true;
                    cfg.AsphaltTyreMarks = true;
                    cfg.BaseWet = isNeonMoto ? 0.26f : 0.06f;
                    cfg.CityNight = isNeonMoto ? 0.55f : 0.0f;
                    cfg.PuddleCount = isNeonMoto ? 12 : 9;
                    cfg.KerbLayer = RealLook.ConcreteFloor;
                    cfg.KerbBaseColor = new Color(0.44f, 0.45f, 0.47f);
                    cfg.KerbCornerColor = isNeonMoto
                        ? new Color(0.22f, 0.76f, 0.88f)
                        : new Color(0.86f, 0.62f, 0.14f);
                    cfg.KerbCornerAlt = new Color(0.20f, 0.21f, 0.24f);
                    cfg.KerbHeight = 0.13f;
                    cfg.ShortcutLayer = RealLook.OldAsphalt;
                    cfg.ShortcutColor = new Color(0.36f, 0.35f, 0.34f);
                    break;

                case TrackTheme.NeonCity:
                    cfg.LayerA = RealLook.SmoothAsphalt;
                    cfg.LayerB = RealLook.Asphalt;
                    cfg.TintA = new Color(0.24f, 0.25f, 0.28f);
                    cfg.TintB = new Color(0.30f, 0.31f, 0.35f);
                    cfg.DustTint = new Color(0.22f, 0.23f, 0.27f);
                    cfg.CrownHeight = 0.013f;
                    cfg.RoughAmp = 0.0025f;
                    cfg.EdgeCreepMin = 0.35f;
                    cfg.EdgeCreepMax = 1.45f;
                    cfg.CenterCreep = 0.12f;
                    cfg.TrackClear = 0.50f;
                    cfg.DustEdge = 0.18f;
                    cfg.HasPaintedLines = true;
                    cfg.AsphaltTyreMarks = true;
                    cfg.BaseWet = 0.44f;
                    cfg.CityNight = 1.0f;
                    cfg.PuddleCount = 18;
                    cfg.KerbLayer = RealLook.ConcreteFloor;
                    cfg.KerbBaseColor = new Color(0.32f, 0.34f, 0.39f);
                    cfg.KerbCornerColor = new Color(0.86f, 0.26f, 0.62f);
                    cfg.KerbCornerAlt = new Color(0.24f, 0.76f, 0.86f);
                    cfg.KerbHeight = 0.13f;
                    cfg.ShortcutLayer = RealLook.Asphalt;
                    cfg.ShortcutColor = new Color(0.28f, 0.29f, 0.33f);
                    break;

                case TrackTheme.CandyCanyon:
                    cfg.LayerA = RealLook.Biscuit;
                    cfg.LayerB = RealLook.Chocolate;
                    cfg.TintA = new Color(0.78f, 0.58f, 0.34f);
                    cfg.TintB = new Color(0.34f, 0.19f, 0.11f);
                    cfg.DustTint = new Color(0.90f, 0.86f, 0.80f);
                    cfg.CrownHeight = 0.010f;
                    cfg.RoughAmp = 0.004f;
                    cfg.RutDepth = 0.002f;
                    cfg.EdgeCreepMin = 0.45f;
                    cfg.EdgeCreepMax = 1.85f;
                    cfg.CenterCreep = 0.12f;
                    cfg.TrackClear = 0.65f;
                    cfg.DustEdge = 0.34f;
                    cfg.HasPaintedLines = false;
                    cfg.AsphaltTyreMarks = false;
                    cfg.KerbLayer = RealLook.Wafer;
                    cfg.KerbBaseColor = new Color(0.84f, 0.66f, 0.40f);
                    cfg.KerbCornerColor = new Color(0.88f, 0.38f, 0.54f);
                    cfg.KerbCornerAlt = new Color(0.94f, 0.90f, 0.84f);
                    cfg.KerbHeight = 0.13f;
                    cfg.ShortcutLayer = RealLook.Chocolate;
                    cfg.ShortcutColor = new Color(0.36f, 0.21f, 0.12f);
                    break;
            }

            return cfg;
        }

        /// <summary>Per-world terrain layer and tint configuration matching REAL.md sections 9, 12 and 14.</summary>
        internal static TerrainConfig GetTerrainConfig(TrackDefinition def)
        {
            var cfg = new TerrainConfig
            {
                LayerNear = RealLook.DryGrass,
                LayerMain = RealLook.Grass,
                LayerSteep = RealLook.MossCliff,
                LayerPatch = RealLook.DirtRoad,
                TintNear = new Color(0.62f, 0.55f, 0.43f),
                TintMain = new Color(0.46f, 0.52f, 0.30f),
                TintSteep = new Color(0.44f, 0.39f, 0.29f),
                TintPatch = new Color(0.60f, 0.48f, 0.34f),
                TintKeep = 0.35f,
                NormalStrength = 0.95f,
                MacroStrength = 1.0f,
                WetResponse = 1.0f,
                SnowResponse = 1.0f,
                BaseWet = 0.0f,
                CityNight = 0.0f
            };

            if (def == null) return cfg;

            switch (def.Theme)
            {
                case TrackTheme.SunnyMeadow:
                    cfg.LayerNear  = RealLook.DryGrass;
                    cfg.LayerMain  = RealLook.Grass;
                    cfg.LayerSteep = RealLook.MossCliff;
                    cfg.LayerPatch = RealLook.DirtRoad;
                    cfg.TintNear   = new Color(0.60f, 0.54f, 0.40f);
                    cfg.TintMain   = new Color(0.44f, 0.51f, 0.28f);
                    cfg.TintSteep  = new Color(0.44f, 0.39f, 0.28f);
                    cfg.TintPatch  = new Color(0.60f, 0.48f, 0.35f);
                    break;

                case TrackTheme.Farm:
                    cfg.LayerNear  = RealLook.Soil;
                    cfg.LayerMain  = RealLook.Grass;
                    cfg.LayerSteep = RealLook.MossCliff;
                    cfg.LayerPatch = RealLook.DryGrass;
                    cfg.TintNear   = new Color(0.45f, 0.36f, 0.26f);
                    cfg.TintMain   = new Color(0.47f, 0.51f, 0.29f);
                    cfg.TintSteep  = new Color(0.44f, 0.39f, 0.28f);
                    cfg.TintPatch  = new Color(0.68f, 0.58f, 0.36f);
                    break;

                case TrackTheme.Forest:
                    cfg.LayerNear  = LayerLeaves;
                    cfg.LayerMain  = RealLook.ForestFloor;
                    cfg.LayerSteep = RealLook.MossCliff;
                    cfg.LayerPatch = RealLook.Grass;
                    cfg.TintNear   = new Color(0.49f, 0.39f, 0.24f);
                    cfg.TintMain   = new Color(0.40f, 0.38f, 0.26f);
                    cfg.TintSteep  = new Color(0.40f, 0.37f, 0.27f);
                    cfg.TintPatch  = new Color(0.40f, 0.47f, 0.26f);
                    break;

                case TrackTheme.Swamp:
                    cfg.LayerNear  = RealLook.Mud;
                    cfg.LayerMain  = RealLook.ForestFloor;
                    cfg.LayerSteep = RealLook.MossyRock;
                    cfg.LayerPatch = RealLook.Grass;
                    cfg.TintNear   = new Color(0.32f, 0.28f, 0.22f);
                    cfg.TintMain   = new Color(0.38f, 0.39f, 0.26f);
                    cfg.TintSteep  = new Color(0.40f, 0.40f, 0.32f);
                    cfg.TintPatch  = new Color(0.39f, 0.46f, 0.27f);
                    cfg.BaseWet    = 0.18f;
                    break;

                case TrackTheme.Dunes:
                    cfg.LayerNear  = RealLook.DuneSand;
                    cfg.LayerMain  = RealLook.DuneSand;
                    cfg.LayerSteep = RealLook.Sandstone;
                    cfg.LayerPatch = RealLook.CrackedEarth;
                    cfg.TintNear   = new Color(0.79f, 0.67f, 0.46f);
                    cfg.TintMain   = new Color(0.77f, 0.65f, 0.44f);
                    cfg.TintSteep  = new Color(0.74f, 0.58f, 0.41f);
                    cfg.TintPatch  = new Color(0.70f, 0.58f, 0.43f);
                    break;

                case TrackTheme.Beach:
                    cfg.LayerNear  = RealLook.BeachSand;
                    cfg.LayerMain  = RealLook.BeachSand;
                    cfg.LayerSteep = RealLook.MossyRock;
                    cfg.LayerPatch = RealLook.Grass;
                    cfg.TintNear   = new Color(0.76f, 0.68f, 0.52f);
                    cfg.TintMain   = new Color(0.78f, 0.70f, 0.54f);
                    cfg.TintSteep  = new Color(0.42f, 0.41f, 0.34f);
                    cfg.TintPatch  = new Color(0.45f, 0.52f, 0.30f);
                    break;

                case TrackTheme.Mesa:
                    cfg.LayerNear  = RealLook.DirtRoad;
                    cfg.LayerMain  = RealLook.CrackedEarth;
                    cfg.LayerSteep = RealLook.Cliff;
                    cfg.LayerPatch = RealLook.RedRock;
                    cfg.TintNear   = new Color(0.68f, 0.50f, 0.36f);
                    cfg.TintMain   = new Color(0.73f, 0.56f, 0.41f);
                    cfg.TintSteep  = new Color(0.56f, 0.39f, 0.28f);
                    cfg.TintPatch  = new Color(0.58f, 0.39f, 0.27f);
                    break;

                case TrackTheme.Volcano:
                    cfg.LayerNear  = RealLook.BurntGround;
                    cfg.LayerMain  = RealLook.Rubble;
                    cfg.LayerSteep = RealLook.Rock;
                    cfg.LayerPatch = RealLook.CrackedEarth;
                    cfg.TintNear   = new Color(0.32f, 0.28f, 0.26f);
                    cfg.TintMain   = new Color(0.28f, 0.26f, 0.27f);
                    cfg.TintSteep  = new Color(0.25f, 0.24f, 0.26f);
                    cfg.TintPatch  = new Color(0.31f, 0.26f, 0.21f);
                    cfg.SnowResponse = 0.0f;
                    break;

                case TrackTheme.Glacier:
                    cfg.LayerNear  = RealLook.PatchySnow;
                    cfg.LayerMain  = RealLook.Snow;
                    cfg.LayerSteep = RealLook.Rock;
                    cfg.LayerPatch = RealLook.Ice;
                    cfg.TintNear   = new Color(0.74f, 0.79f, 0.84f);
                    cfg.TintMain   = new Color(0.84f, 0.88f, 0.92f);
                    cfg.TintSteep  = new Color(0.43f, 0.47f, 0.53f);
                    cfg.TintPatch  = new Color(0.54f, 0.73f, 0.86f);
                    break;

                case TrackTheme.Mine:
                    cfg.LayerNear  = RealLook.Rubble;
                    cfg.LayerMain  = RealLook.StonyDirt;
                    cfg.LayerSteep = RealLook.Cliff;
                    cfg.LayerPatch = RealLook.Rock;
                    cfg.TintNear   = new Color(0.37f, 0.36f, 0.40f);
                    cfg.TintMain   = new Color(0.33f, 0.32f, 0.36f);
                    cfg.TintSteep  = new Color(0.31f, 0.31f, 0.36f);
                    cfg.TintPatch  = new Color(0.36f, 0.37f, 0.42f);
                    cfg.WetResponse  = 0.25f;
                    cfg.SnowResponse = 0.0f;
                    cfg.BaseWet      = 0.16f;
                    break;

                case TrackTheme.RobotFactory:
                    cfg.LayerNear  = RealLook.OldAsphalt;
                    cfg.LayerMain  = RealLook.ConcreteFloor;
                    cfg.LayerSteep = RealLook.StainedWall;
                    cfg.LayerPatch = RealLook.Asphalt;
                    cfg.TintNear   = new Color(0.44f, 0.45f, 0.46f);
                    cfg.TintMain   = new Color(0.42f, 0.43f, 0.45f);
                    cfg.TintSteep  = new Color(0.52f, 0.51f, 0.49f);
                    cfg.TintPatch  = new Color(0.28f, 0.29f, 0.31f);
                    break;

                case TrackTheme.NeonCity:
                    cfg.LayerNear  = RealLook.Paving;
                    cfg.LayerMain  = RealLook.ConcreteFloor;
                    cfg.LayerSteep = RealLook.StainedWall;
                    cfg.LayerPatch = RealLook.Asphalt;
                    cfg.TintNear   = new Color(0.34f, 0.35f, 0.40f);
                    cfg.TintMain   = new Color(0.26f, 0.27f, 0.33f);
                    cfg.TintSteep  = new Color(0.34f, 0.35f, 0.41f);
                    cfg.TintPatch  = new Color(0.20f, 0.21f, 0.26f);
                    cfg.CityNight  = 0.85f;
                    cfg.BaseWet    = 0.34f;
                    break;

                case TrackTheme.CandyCanyon:
                    cfg.LayerNear  = RealLook.Sugar;
                    cfg.LayerMain  = RealLook.Sponge;
                    cfg.LayerSteep = RealLook.Chocolate;
                    cfg.LayerPatch = RealLook.Icing;
                    // Sugar in full sun: any lighter and it turns plain white, without its grains and folds.
                    cfg.TintNear   = new Color(0.77f, 0.74f, 0.73f);
                    cfg.TintMain   = new Color(0.86f, 0.70f, 0.46f);
                    cfg.TintSteep  = new Color(0.35f, 0.20f, 0.12f);
                    cfg.TintPatch  = new Color(0.80f, 0.70f, 0.73f);
                    break;
            }

            return cfg;
        }

        /// <summary>
        /// How strongly dry ground throws the sun back. Under the factory's cloudy sky the full
        /// amount turned the far yard white, like snow.
        /// </summary>
        static float SunGlossFor(TrackDefinition def)
        {
            return def != null && def.Theme == TrackTheme.RobotFactory ? 0.30f : 1f;
        }

        internal static void ApplyRoadMaterialProps(Material m, TrackDefinition def)
        {
            if (m == null) return;
            RoadConfig cfg = GetRoadConfig(def);
            if (m.HasProperty(PropGroundMode))     m.SetFloat(PropGroundMode, 0f);
            if (m.HasProperty(PropLayerNear))      m.SetFloat(PropLayerNear, cfg.LayerA);
            if (m.HasProperty(PropLayerMain))      m.SetFloat(PropLayerMain, cfg.LayerB);
            if (m.HasProperty(PropLayerSteep))     m.SetFloat(PropLayerSteep, 0f);
            if (m.HasProperty(PropLayerPatch))     m.SetFloat(PropLayerPatch, 0f);
            if (m.HasProperty(PropTileNear))       m.SetFloat(PropTileNear, RealLook.TileMetres(cfg.LayerA));
            if (m.HasProperty(PropTileMain))       m.SetFloat(PropTileMain, RealLook.TileMetres(cfg.LayerB));
            if (m.HasProperty(PropTileSteep))      m.SetFloat(PropTileSteep, 3.0f);
            if (m.HasProperty(PropTilePatch))      m.SetFloat(PropTilePatch, 2.4f);
            if (m.HasProperty(PropTintNear))       m.SetColor(PropTintNear, cfg.TintA);
            if (m.HasProperty(PropTintMain))       m.SetColor(PropTintMain, cfg.TintB);
            if (m.HasProperty(PropTintSteep))      m.SetColor(PropTintSteep, cfg.TintB);
            if (m.HasProperty(PropTintPatch))      m.SetColor(PropTintPatch, cfg.TintB);
            if (m.HasProperty(PropDustColor))      m.SetColor(PropDustColor, cfg.DustTint);
            if (m.HasProperty(PropTintKeep))       m.SetFloat(PropTintKeep, 0f);
            if (m.HasProperty(PropNormalStrength)) m.SetFloat(PropNormalStrength, cfg.NormalStrength);
            if (m.HasProperty(PropMacroStrength))  m.SetFloat(PropMacroStrength, 0.90f);
            if (m.HasProperty(PropWetResponse))    m.SetFloat(PropWetResponse, cfg.WetResponse);
            if (m.HasProperty(PropSnowResponse))   m.SetFloat(PropSnowResponse, cfg.SnowResponse);
            if (m.HasProperty(PropBaseWet))        m.SetFloat(PropBaseWet, cfg.BaseWet);
            if (m.HasProperty(PropCityNight))      m.SetFloat(PropCityNight, cfg.CityNight);
            if (m.HasProperty(PropSunGloss))       m.SetFloat(PropSunGloss, SunGlossFor(def));
            GroundPrograms.Add(m);
        }

        internal static void ApplyTerrainMaterialProps(Material m, TrackDefinition def)
        {
            if (m == null) return;
            TerrainConfig cfg = GetTerrainConfig(def);
            if (m.HasProperty(PropGroundMode))     m.SetFloat(PropGroundMode, 1f);
            if (m.HasProperty(PropLayerNear))      m.SetFloat(PropLayerNear, cfg.LayerNear);
            if (m.HasProperty(PropLayerMain))      m.SetFloat(PropLayerMain, cfg.LayerMain);
            if (m.HasProperty(PropLayerSteep))     m.SetFloat(PropLayerSteep, cfg.LayerSteep);
            if (m.HasProperty(PropLayerPatch))     m.SetFloat(PropLayerPatch, cfg.LayerPatch);
            if (m.HasProperty(PropTileNear))       m.SetFloat(PropTileNear, RealLook.TileMetres(cfg.LayerNear));
            if (m.HasProperty(PropTileMain))       m.SetFloat(PropTileMain, RealLook.TileMetres(cfg.LayerMain));
            if (m.HasProperty(PropTileSteep))      m.SetFloat(PropTileSteep, RealLook.TileMetres(cfg.LayerSteep));
            if (m.HasProperty(PropTilePatch))      m.SetFloat(PropTilePatch, RealLook.TileMetres(cfg.LayerPatch));
            if (m.HasProperty(PropTintNear))       m.SetColor(PropTintNear, cfg.TintNear);
            if (m.HasProperty(PropTintMain))       m.SetColor(PropTintMain, cfg.TintMain);
            if (m.HasProperty(PropTintSteep))      m.SetColor(PropTintSteep, cfg.TintSteep);
            if (m.HasProperty(PropTintPatch))      m.SetColor(PropTintPatch, cfg.TintPatch);
            if (m.HasProperty(PropDustColor))      m.SetColor(PropDustColor, cfg.TintNear);
            if (m.HasProperty(PropTintKeep))       m.SetFloat(PropTintKeep, cfg.TintKeep);
            if (m.HasProperty(PropNormalStrength)) m.SetFloat(PropNormalStrength, cfg.NormalStrength);
            if (m.HasProperty(PropMacroStrength))  m.SetFloat(PropMacroStrength, cfg.MacroStrength);
            if (m.HasProperty(PropWetResponse))    m.SetFloat(PropWetResponse, cfg.WetResponse);
            if (m.HasProperty(PropSnowResponse))   m.SetFloat(PropSnowResponse, cfg.SnowResponse);
            if (m.HasProperty(PropBaseWet))        m.SetFloat(PropBaseWet, cfg.BaseWet);
            if (m.HasProperty(PropCityNight))      m.SetFloat(PropCityNight, cfg.CityNight);
            if (m.HasProperty(PropSunGloss))       m.SetFloat(PropSunGloss, SunGlossFor(def));
            GroundPrograms.Add(m);
        }

        /// <summary>
        /// Builds the chunked real-look visual road over the existing road collider, restyles or hides
        /// road lines and kerbs, upgrades the shortcut visual surface, and registers deterministic puddles.
        /// </summary>
        public static void Build(Transform surfacesRoot, TrackDefinition def,
                                 List<Vector3> centers, List<Vector3> rights = null,
                                 List<Vector3> shortcutPoints = null)
        {
            if (surfacesRoot == null || def == null || centers == null || centers.Count < 4)
                return;
            if (def.Vehicle == VehicleType.Plane || def.Vehicle.IsWater() || def.Theme == TrackTheme.Riverside)
                return;
            if (!RealLook.ActiveFor(def))
                return;

            Transform roadTr = surfacesRoot.Find("Road");
            if (roadTr == null) return;
            var roadMf = roadTr.GetComponent<MeshFilter>();
            if (roadMf == null || roadMf.sharedMesh == null) return;

            int n = centers.Count;
            Vector3[] srcVerts = roadMf.sharedMesh.vertices;
            if (srcVerts == null || srcVerts.Length != n * 2) return;

            var roadLeft = new Vector3[n];
            var roadRight = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                roadLeft[i] = srcVerts[i * 2];
                roadRight[i] = srcVerts[i * 2 + 1];
            }

            // Hide ONLY the old Road renderer; collider, MeshFilter and triggers stay 100% untouched.
            var oldRoadMr = roadTr.GetComponent<MeshRenderer>();
            if (oldRoadMr != null) oldRoadMr.enabled = false;

            int seed = ((def.Name != null ? def.Name.GetHashCode() : 17) ^ ((int)def.Theme * 7919)) & 0x7FFFFFFF;
            RoadConfig cfg = GetRoadConfig(def);

            // Compute cumulative lap distance and local corner curvature for apex wander & tyre marks.
            var cumDist = new float[n + 1];
            var turnDeg = new float[n];
            var turnSign = new float[n];
            for (int i = 0; i < n; i++)
            {
                int iPrev = (i - 1 + n) % n;
                int iNext = (i + 1) % n;
                Vector3 cPrev = (roadLeft[iPrev] + roadRight[iPrev]) * 0.5f;
                Vector3 cCur  = (roadLeft[i] + roadRight[i]) * 0.5f;
                Vector3 cNext = (roadLeft[iNext] + roadRight[iNext]) * 0.5f;
                cumDist[i + 1] = cumDist[i] + Vector3.Distance(cCur, cNext);

                Vector3 a = cCur - cPrev; a.y = 0f;
                Vector3 b = cNext - cCur; b.y = 0f;
                if (a.sqrMagnitude > 1e-6f && b.sqrMagnitude > 1e-6f)
                {
                    turnDeg[i] = Vector3.Angle(a, b);
                    turnSign[i] = Vector3.Cross(a, b).y >= 0f ? 1f : -1f;
                }
            }

            float totalLen = Mathf.Max(1f, cumDist[n]);

            // Smoothed corner intensity and braking-zone tyre mark build-up before sharp bends.
            var cornerWeight = new float[n];
            var apexShift = new float[n];
            var brakeMark = new float[n];
            for (int i = 0; i < n; i++)
            {
                float sumTurn = 0f;
                float signedTurn = 0f;
                for (int k = -3; k <= 3; k++)
                {
                    int idx = (i + k + n) % n;
                    float w = 1f - Mathf.Abs(k) * 0.20f;
                    sumTurn += turnDeg[idx] * w;
                    signedTurn += turnDeg[idx] * turnSign[idx] * w;
                }
                cornerWeight[i] = Mathf.Clamp01(Mathf.InverseLerp(8f, 36f, sumTurn));
                apexShift[i] = Mathf.Clamp(signedTurn / 45f, -1f, 1f);

                // Braking marks lead into sharp corners (looking 2..9 waypoints ahead).
                float aheadTurn = 0f;
                for (int k = 1; k <= 9; k++)
                {
                    int idx = (i + k) % n;
                    float peak = 1f - Mathf.Abs(k - 4.5f) / 5.5f;
                    aheadTurn += turnDeg[idx] * Mathf.Max(0f, peak);
                }
                float localApex = Mathf.Clamp01(Mathf.InverseLerp(6f, 16f, turnDeg[i])) * 0.55f;
                brakeMark[i] = Mathf.Clamp01(Mathf.Max(Mathf.InverseLerp(18f, 54f, aheadTurn), localApex));
            }

            // Build 9-column slightly crowned, slightly uneven visual road split into 8..12 culling chunks.
            BuildRoadChunks(surfacesRoot, def, cfg, roadLeft, roadRight, cumDist, totalLen, apexShift, brakeMark, seed);

            // Style or hide painted lane/edge lines, restyle kerbs in place, polish shortcut visual.
            StyleRoadLines(surfacesRoot, def, cfg);
            RestyleKerbs(surfacesRoot, def, cfg, roadLeft, roadRight, cornerWeight, seed + 211);
            StyleShortcutSurface(surfacesRoot.parent, cfg);

            // Register deterministic puddles through RealLook.SetPuddles.
            PlacePuddles(def, cfg, roadLeft, roadRight, cumDist, totalLen, seed ^ 0x50DD1E);
        }

        static void BuildRoadChunks(Transform surfacesRoot, TrackDefinition def, RoadConfig cfg,
                                    Vector3[] roadLeft, Vector3[] roadRight, float[] cumDist, float totalLen,
                                    float[] apexShift, float[] brakeMark, int seed)
        {
            int n = roadLeft.Length;
            float tileA = Mathf.Max(0.1f, RealLook.TileMetres(cfg.LayerA));
            float invTileA = 1f / tileA;
            float totalTiles = Mathf.Max(1f, Mathf.Round(totalLen * invTileA));
            float vScale = totalTiles / totalLen;

            bool isTank = def.Vehicle == VehicleType.Tank;
            float seedPhase = (seed & 1023) * 0.0061359f;

            var posGrid   = new Vector3[n, ColumnsAcross];
            var shareGrid = new float[n, ColumnsAcross];
            var trackGrid = new float[n, ColumnsAcross];
            var edgeGrid  = new float[n, ColumnsAcross];
            var dustGrid  = new float[n, ColumnsAcross];

            for (int i = 0; i < n; i++)
            {
                Vector3 l = roadLeft[i];
                Vector3 r = roadRight[i];
                float roadW = Mathf.Max(4f, Vector3.Distance(l, r));
                float theta = (2f * Mathf.PI * i) / n;

                // Gentle periodic wander + slight apex bias so wheel lines look naturally driven.
                float wander = 0.030f * Mathf.Sin(theta * 5f + seedPhase)
                             + 0.020f * Mathf.Cos(theta * 11f - seedPhase * 1.7f)
                             + apexShift[i] * 0.10f;
                wander = Mathf.Clamp(wander, -0.11f, 0.11f);

                float lEdgeNoise = SceneryNoise.Fbm2D(l.x * 0.042f + 7.1f, l.z * 0.042f - 11.3f, 2, seed + 193);
                float rEdgeNoise = SceneryNoise.Fbm2D(r.x * 0.042f - 17.9f, r.z * 0.042f + 13.7f, 2, seed + 227);
                float lReach = Mathf.Lerp(cfg.EdgeCreepMin, cfg.EdgeCreepMax, SceneryNoise.SmoothStep(0.18f, 0.82f, lEdgeNoise));
                float rReach = Mathf.Lerp(cfg.EdgeCreepMin, cfg.EdgeCreepMax, SceneryNoise.SmoothStep(0.18f, 0.82f, rEdgeNoise));

                for (int j = 0; j < ColumnsAcross; j++)
                {
                    float frac = ColFracs[j];
                    Vector3 basePos = Vector3.Lerp(l, r, frac);

                    float distL = frac * roadW;
                    float distR = (1f - frac) * roadW;
                    float minEdgeDist = Mathf.Min(distL, distR);

                    // Natural wheel tracks (3 broad lanes on Tank levels, 2 wandering lines on Car/Bike).
                    float wheelTrack;
                    float betweenTracks;
                    if (isTank)
                    {
                        float t1 = Mathf.Exp(-Mathf.Pow((frac - (0.19f + wander * 0.45f)) / 0.085f, 2f));
                        float t2 = Mathf.Exp(-Mathf.Pow((frac - (0.50f + wander * 0.45f)) / 0.085f, 2f));
                        float t3 = Mathf.Exp(-Mathf.Pow((frac - (0.81f + wander * 0.45f)) / 0.085f, 2f));
                        wheelTrack = Mathf.Clamp01(t1 + t2 + t3);
                        betweenTracks = Mathf.Clamp01(1f - wheelTrack) * (1f - Mathf.Abs(frac * 2f - 1f));
                    }
                    else
                    {
                        float cL = Mathf.Clamp(0.30f + wander, 0.16f, 0.42f);
                        float cR = Mathf.Clamp(0.70f + wander, 0.58f, 0.84f);
                        float tL = Mathf.Exp(-Mathf.Pow((frac - cL) / 0.105f, 2f));
                        float tR = Mathf.Exp(-Mathf.Pow((frac - cR) / 0.105f, 2f));
                        wheelTrack = Mathf.Clamp01(tL + tR);
                        float midDist = Mathf.Abs(frac - (cL + cR) * 0.5f);
                        betweenTracks = (1f - SceneryNoise.SmoothStep(0.04f, 0.18f, midDist)) * (1f - wheelTrack * 0.65f);
                    }

                    // Slight track widening & intensity under braking before sharp bends.
                    wheelTrack = Mathf.Clamp01(wheelTrack * (1f + brakeMark[i] * 0.25f));

                    float edge = 1f - SceneryNoise.SmoothStep(0f, Mathf.Max(1.2f, cfg.EdgeCreepMax * 0.85f), minEdgeDist);

                    float patchN = SceneryNoise.Fbm2D(basePos.x * 0.036f + 13.7f, basePos.z * 0.036f - 9.1f, 2, seed + 53);
                    float shareB;
                    if (cfg.InvertTrackShareB)
                    {
                        // Glacier: snow along edges & crown, exposed slick blue glacier ice in driving lanes & corners.
                        float iceExpose = wheelTrack * 0.78f + brakeMark[i] * 0.18f + SceneryNoise.SmoothStep(0.50f, 0.84f, patchN) * 0.34f;
                        shareB = Mathf.Clamp01(iceExpose * (1f - edge * 0.82f));
                    }
                    else
                    {
                        float creepL = 1f - SceneryNoise.SmoothStep(0f, lReach, distL);
                        float creepR = 1f - SceneryNoise.SmoothStep(0f, rReach, distR);
                        float edgeCreep = Mathf.Max(creepL, creepR) * 0.92f;
                        float centerFill = betweenTracks * cfg.CenterCreep * (0.55f + 0.45f * patchN);
                        float scatter = SceneryNoise.SmoothStep(0.56f, 0.88f, patchN) * (cfg.HasPaintedLines ? 0.22f : 0.32f);
                        shareB = Mathf.Clamp01(Mathf.Max(edgeCreep, centerFill) + scatter - wheelTrack * cfg.TrackClear);
                    }

                    float dustN = SceneryNoise.Fbm2D(basePos.x * 0.045f - 23.1f, basePos.z * 0.045f + 17.5f, 2, seed + 97);
                    float dust = Mathf.Clamp01(edge * cfg.DustEdge * (0.65f + 0.35f * dustN)
                                             + SceneryNoise.SmoothStep(0.52f, 0.86f, dustN) * cfg.DustEdge * 0.30f
                                             - wheelTrack * 0.18f);

                    // Gently crowned, slightly uneven surface: strictly [0.002 m, 0.025 m] above collider.
                    float xSym = frac * 2f - 1f;
                    float crown = (1f - xSym * xSym) * cfg.CrownHeight;
                    float rut = -cfg.RutDepth * wheelTrack;
                    float uneven = (SceneryNoise.Fbm2D(basePos.x * 0.075f + 5.2f, basePos.z * 0.075f - 3.8f, 2, seed + 41) - 0.35f) * cfg.RoughAmp;
                    float edgeTaper = 1f - Mathf.Pow(Mathf.Abs(xSym), 4f);
                    float lift = Mathf.Clamp(0.003f + (crown + rut + uneven) * (0.25f + 0.75f * edgeTaper), MinLiftMetres, MaxLiftMetres);

                    posGrid[i, j]   = basePos + Vector3.up * lift;
                    shareGrid[i, j] = shareB;
                    trackGrid[i, j] = wheelTrack;
                    edgeGrid[i, j]  = edge;
                    dustGrid[i, j]  = dust;
                }
            }

            RelaxGrid(shareGrid, n, ColumnsAcross, 0.30f, 3);
            RelaxGrid(dustGrid,  n, ColumnsAcross, 0.30f, 2);

            // Compute smooth displaced normals so crown and wheel ruts catch low sunlight naturally.
            var normGrid = new Vector3[n, ColumnsAcross];
            for (int i = 0; i < n; i++)
            {
                int iPrev = (i - 1 + n) % n;
                int iNext = (i + 1) % n;
                Vector3 roadAcross = roadRight[i] - roadLeft[i];
                Vector3 cPrev = (roadLeft[iPrev] + roadRight[iPrev]) * 0.5f;
                Vector3 cNext = (roadLeft[iNext] + roadRight[iNext]) * 0.5f;
                Vector3 baseN = Vector3.Cross(cNext - cPrev, roadAcross);
                baseN = (baseN.sqrMagnitude > 1e-8f && baseN.y > 0f) ? baseN.normalized : Vector3.up;

                for (int j = 0; j < ColumnsAcross; j++)
                {
                    int jL = j > 0 ? j - 1 : 0;
                    int jR = j < ColumnsAcross - 1 ? j + 1 : ColumnsAcross - 1;
                    Vector3 dAcross = posGrid[i, jR] - posGrid[i, jL];
                    Vector3 dAlong  = posGrid[iNext, j] - posGrid[iPrev, j];
                    Vector3 dispN = Vector3.Cross(dAlong, dAcross);
                    dispN = (dispN.sqrMagnitude > 1e-8f && dispN.y > 0f) ? dispN.normalized : baseN;
                    normGrid[i, j] = Vector3.Lerp(baseN, dispN, 0.45f).normalized;
                }
            }

            // Split into 8..12 frustum-cullable chunks along the lap.
            int chunkCount = Mathf.Clamp(Mathf.RoundToInt(totalLen / 115f), 8, 12);
            var roadRoot = CartoonRacer.Build.Empty("RealRoad", surfacesRoot).transform;
            Material roadMat = MatFactory.TrackRoad(def);

            for (int c = 0; c < chunkCount; c++)
            {
                int wpStart = (c * n) / chunkCount;
                int wpEnd   = ((c + 1) * n) / chunkCount;
                int segs = wpEnd - wpStart;
                if (segs <= 0) continue;

                int rows = segs + 1;
                int vertCount = rows * ColumnsAcross;
                int triCount = segs * (ColumnsAcross - 1) * 6;

                var verts  = new Vector3[vertCount];
                var norms  = new Vector3[vertCount];
                var colors = new Color32[vertCount];
                var uv0s   = new List<Vector4>(vertCount);
                var uv1s   = new List<Vector4>(vertCount);
                var tris   = new int[triCount];

                for (int rIdx = 0; rIdx < rows; rIdx++)
                {
                    int distIdx = wpStart + rIdx;
                    int wp = distIdx % n;
                    float roadW = Mathf.Max(4f, Vector3.Distance(roadLeft[wp], roadRight[wp]));
                    float vCoord = cumDist[distIdx] * vScale;
                    float bm = brakeMark[wp];
                    int rowBase = rIdx * ColumnsAcross;

                    for (int j = 0; j < ColumnsAcross; j++)
                    {
                        Vector3 p = posGrid[wp, j];
                        float frac = ColFracs[j];
                        float wt = trackGrid[wp, j];

                        float colNoise = SceneryNoise.Fbm2D(p.x * 0.028f - 17.3f, p.z * 0.028f + 23.9f, 2, seed + 71);
                        float mul = 1f + (colNoise * 2f - 1f) * 0.055f;

                        // Heavy braking rubber marks ahead of sharp bends on asphalt / concrete roads.
                        if (cfg.AsphaltTyreMarks && bm > 0.01f)
                            mul *= 1f - 0.25f * bm * Mathf.Clamp01(wt * 1.15f);

                        byte cByte = (byte)Mathf.Clamp(Mathf.RoundToInt(mul * 255f), 115, 255);
                        int vIdx = rowBase + j;
                        verts[vIdx]  = p;
                        norms[vIdx]  = normGrid[wp, j];
                        colors[vIdx] = new Color32(cByte, cByte, cByte, 255);
                        uv0s.Add(new Vector4(frac * roadW * invTileA, vCoord, cfg.LayerA, dustGrid[wp, j]));
                        uv1s.Add(new Vector4(cfg.LayerB, shareGrid[wp, j], wt, edgeGrid[wp, j]));
                    }
                }

                int t = 0;
                for (int rIdx = 0; rIdx < segs; rIdx++)
                {
                    int r0 = rIdx * ColumnsAcross;
                    int r1 = (rIdx + 1) * ColumnsAcross;
                    for (int j = 0; j < ColumnsAcross - 1; j++)
                    {
                        int p00 = r0 + j;
                        int p01 = p00 + 1;
                        int p10 = r1 + j;
                        int p11 = p10 + 1;
                        // Same upward (+Y) winding as TrackBuilder.Ribbon / RiversideMeshes.
                        tris[t++] = p00; tris[t++] = p10; tris[t++] = p11;
                        tris[t++] = p00; tris[t++] = p11; tris[t++] = p01;
                    }
                }

                var mesh = new Mesh { name = "RealRoadChunk_" + c };
                mesh.indexFormat = vertCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(verts);
                mesh.SetNormals(norms);
                mesh.SetColors(colors);
                mesh.SetUVs(0, uv0s);
                mesh.SetUVs(1, uv1s);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();

                var go = CartoonRacer.Build.MeshObject(mesh.name, roadRoot, mesh, roadMat, false);
                go.isStatic = true;
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                }
            }
        }

        static void RelaxGrid(float[,] grid, int rows, int cols, float maxStep, int passes)
        {
            float halfStep = maxStep * 0.5f;
            for (int p = 0; p < passes; p++)
            {
                for (int i = 0; i < rows; i++)
                {
                    for (int j = 0; j < cols - 1; j++)
                    {
                        float a = grid[i, j];
                        float b = grid[i, j + 1];
                        float diff = a - b;
                        if (diff > maxStep)
                        {
                            float mid = (a + b) * 0.5f;
                            grid[i, j] = mid + halfStep;
                            grid[i, j + 1] = mid - halfStep;
                        }
                        else if (diff < -maxStep)
                        {
                            float mid = (a + b) * 0.5f;
                            grid[i, j] = mid - halfStep;
                            grid[i, j + 1] = mid + halfStep;
                        }
                    }
                }
                for (int i = 0; i < rows; i++)
                {
                    int iNext = (i + 1) % rows;
                    for (int j = 0; j < cols; j++)
                    {
                        float a = grid[i, j];
                        float b = grid[iNext, j];
                        float diff = a - b;
                        if (diff > maxStep)
                        {
                            float mid = (a + b) * 0.5f;
                            grid[i, j] = mid + halfStep;
                            grid[iNext, j] = mid - halfStep;
                        }
                        else if (diff < -maxStep)
                        {
                            float mid = (a + b) * 0.5f;
                            grid[i, j] = mid - halfStep;
                            grid[iNext, j] = mid + halfStep;
                        }
                    }
                }
            }
        }

        static void StyleRoadLines(Transform surfacesRoot, TrackDefinition def, RoadConfig cfg)
        {
            string[] lineNames = { "EdgeLine_L", "EdgeLine_R", "CentreDashes", "LaneDash_L", "LaneDash_R" };
            Material paintMat = cfg.HasPaintedLines ? MatFactory.TrackPaint(def, def.EdgeLine, false) : null;

            for (int k = 0; k < lineNames.Length; k++)
            {
                Transform tr = surfacesRoot.Find(lineNames[k]);
                if (tr == null) continue;
                var mr = tr.GetComponent<MeshRenderer>();
                if (mr == null) continue;

                if (!cfg.HasPaintedLines)
                {
                    mr.enabled = false;
                }
                else
                {
                    mr.enabled = true;
                    if (paintMat != null) mr.sharedMaterial = paintMat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                }
            }
        }

        /// <summary>
        /// Replaces Curb_A and Curb_B visual meshes in place with low-poly bevelled photo-surfaced
        /// stone, timber, packed-snow, concrete or wafer kerbs. Keeps vivid readable corner colours
        /// where bends approach, with zero extra colliders.
        /// </summary>
        static void RestyleKerbs(Transform surfacesRoot, TrackDefinition def, RoadConfig cfg,
                                 Vector3[] roadLeft, Vector3[] roadRight, float[] cornerWeight, int seed)
        {
            Transform curbA = surfacesRoot.Find("Curb_A");
            Transform curbB = surfacesRoot.Find("Curb_B");
            if (curbA == null && curbB == null) return;

            bool prevBake = SceneryMeshBuilder.BakeSurfaces;
            SceneryMeshBuilder.BakeSurfaces = true;
            try
            {
                Material kerbMat = RealLook.Surface();
                if (curbA != null)
                {
                    Mesh mL = BuildKerbSideMesh(roadLeft, roadRight, cornerWeight, cfg, leftSide: true, seed);
                    ApplyKerbVisual(curbA, mL, kerbMat);
                }
                if (curbB != null)
                {
                    Mesh mR = BuildKerbSideMesh(roadLeft, roadRight, cornerWeight, cfg, leftSide: false, seed + 37);
                    ApplyKerbVisual(curbB, mR, kerbMat);
                }
            }
            finally
            {
                SceneryMeshBuilder.BakeSurfaces = prevBake;
            }
        }

        static void ApplyKerbVisual(Transform curbTr, Mesh mesh, Material mat)
        {
            var mf = curbTr.GetComponent<MeshFilter>();
            var mr = curbTr.GetComponent<MeshRenderer>();
            if (mf == null || mr == null) return;
            mf.sharedMesh = mesh;
            mr.sharedMaterial = mat;
            mr.enabled = true;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        static Mesh BuildKerbSideMesh(Vector3[] roadLeft, Vector3[] roadRight, float[] cornerWeight,
                                      RoadConfig cfg, bool leftSide, int seed)
        {
            var b = new SceneryMeshBuilder();
            int n = roadLeft.Length;
            float baseH = cfg.KerbHeight;
            float width = cfg.KerbWidth;

            b.Surface = cfg.KerbLayer;
            b.SurfaceTurn = false;
            b.SurfaceShade = 0.08f;

            for (int i = 0; i < n; i++)
            {
                float cw = cornerWeight[i];
                bool strongCorner = cw > 0.22f;

                // Continuous kerbing through corners so the bend reads crisply; intermittent natural
                // blocks along straights (matching TrackBuilder's 2-on / 2-off curb rhythm).
                if (!strongCorner && (i % 4) >= 2)
                    continue;

                int j = (i + 1) % n;
                Vector3 p0 = leftSide ? roadLeft[i] : roadRight[i];
                Vector3 p1 = leftSide ? roadLeft[j] : roadRight[j];

                Vector3 across0 = roadRight[i] - roadLeft[i]; across0.y = 0f;
                Vector3 across1 = roadRight[j] - roadLeft[j]; across1.y = 0f;
                Vector3 out0 = across0.sqrMagnitude > 1e-6f ? across0.normalized * (leftSide ? -1f : 1f) : Vector3.right;
                Vector3 out1 = across1.sqrMagnitude > 1e-6f ? across1.normalized * (leftSide ? -1f : 1f) : Vector3.right;

                float hJitter = (SceneryNoise.Hash(i, leftSide ? 3 : 7, seed) - 0.5f) * (cfg.KerbSnow ? 0.045f : 0.024f);
                float shadeMul = 0.90f + SceneryNoise.Hash(i, leftSide ? 11 : 17, seed + 13) * 0.20f;
                float h = Mathf.Max(0.06f, baseH + hJitter);

                // Keep strong vivid corner sight colours on bends, natural weathered kerb on straights.
                Color col;
                if (strongCorner)
                {
                    bool alt = ((i / 2) & 1) == 1;
                    Color sightCol = alt ? cfg.KerbCornerAlt : cfg.KerbCornerColor;
                    float mix = Mathf.Clamp01((cw - 0.22f) / 0.35f);
                    col = Color.Lerp(cfg.KerbBaseColor, sightCol, 0.55f + 0.45f * mix);
                    b.SurfaceTint = 0.22f; // preserve crisp corner-sight colour over real texture
                }
                else
                {
                    col = cfg.KerbBaseColor;
                    b.SurfaceTint = 0.55f;
                }

                Color topCol = new Color(
                    Mathf.Clamp01(col.r * shadeMul * 1.06f),
                    Mathf.Clamp01(col.g * shadeMul * 1.06f),
                    Mathf.Clamp01(col.b * shadeMul * 1.06f), 1f);
                Color sideCol = new Color(
                    Mathf.Clamp01(col.r * shadeMul * 0.84f),
                    Mathf.Clamp01(col.g * shadeMul * 0.84f),
                    Mathf.Clamp01(col.b * shadeMul * 0.84f), 1f);
                Color footCol = new Color(
                    Mathf.Clamp01(col.r * shadeMul * 0.68f),
                    Mathf.Clamp01(col.g * shadeMul * 0.68f),
                    Mathf.Clamp01(col.b * shadeMul * 0.68f), 1f);

                float bevelW = cfg.KerbSnow ? width * 0.34f : (cfg.KerbTimber ? 0.08f : 0.12f);
                float outerH = cfg.KerbSnow ? h * 0.32f : h * 0.78f;

                Vector3 inBot0  = p0 + out0 * 0.02f - Vector3.up * 0.015f;
                Vector3 inBot1  = p1 + out1 * 0.02f - Vector3.up * 0.015f;
                Vector3 inTop0  = p0 + out0 * bevelW + Vector3.up * h;
                Vector3 inTop1  = p1 + out1 * bevelW + Vector3.up * h;
                Vector3 outTop0 = p0 + out0 * (width * 0.82f) + Vector3.up * outerH;
                Vector3 outTop1 = p1 + out1 * (width * 0.82f) + Vector3.up * outerH;
                Vector3 outBot0 = p0 + out0 * width - Vector3.up * 0.02f;
                Vector3 outBot1 = p1 + out1 * width - Vector3.up * 0.02f;

                if (leftSide)
                {
                    // Left kerb sits at -right; outward top normal = +Y, road-facing normal = +right.
                    b.AddFlatQuad(inBot0, inTop0, inTop1, inBot1, footCol, topCol, topCol, footCol);
                    b.AddFlatQuad(outTop0, outTop1, inTop1, inTop0, sideCol, sideCol, topCol, topCol);
                    b.AddFlatQuad(outBot0, outBot1, outTop1, outTop0, footCol, footCol, sideCol, sideCol);
                }
                else
                {
                    // Right kerb sits at +right; outward top normal = +Y, road-facing normal = -right.
                    b.AddFlatQuad(inBot1, inTop1, inTop0, inBot0, footCol, topCol, topCol, footCol);
                    b.AddFlatQuad(inTop0, inTop1, outTop1, outTop0, topCol, topCol, sideCol, sideCol);
                    b.AddFlatQuad(outTop0, outTop1, outBot1, outBot0, sideCol, sideCol, footCol, footCol);
                }
            }

            return b.ToMesh(leftSide ? "RealCurb_A" : "RealCurb_B");
        }

        /// <summary>
        /// Upgrades the visual MeshRenderer on Shortcut/DirtPath to real photo coordinates while
        /// leaving its MeshCollider, OffRoadSurface and glowing ShortcutMarker pillars untouched.
        /// </summary>
        static void StyleShortcutSurface(Transform trackRoot, RoadConfig cfg)
        {
            if (trackRoot == null) return;
            Transform dirtTr = trackRoot.Find("Shortcut/DirtPath");
            if (dirtTr == null) return;
            var mf = dirtTr.GetComponent<MeshFilter>();
            var mr = dirtTr.GetComponent<MeshRenderer>();
            if (mf == null || mf.sharedMesh == null || mr == null) return;

            Mesh src = mf.sharedMesh;
            Vector3[] verts = src.vertices;
            Vector2[] srcUv = src.uv;
            if (verts == null || verts.Length < 4) return;

            float invTile = 1f / Mathf.Max(0.1f, RealLook.TileMetres(cfg.ShortcutLayer));
            int vCount = verts.Length;
            var uv0 = new List<Vector4>(vCount);
            var cols = new Color32[vCount];
            Color32 c = cfg.ShortcutColor;

            for (int i = 0; i < vCount; i++)
            {
                float u = (srcUv != null && i < srcUv.Length) ? (srcUv[i].x * 7.2f * invTile) : (verts[i].x * invTile);
                float v = (srcUv != null && i < srcUv.Length) ? (srcUv[i].y * 5.0f * invTile) : (verts[i].z * invTile);
                uv0.Add(new Vector4(u, v, cfg.ShortcutLayer, 0.08f));
                cols[i] = c;
            }

            // Clone mesh for visuals so the MeshCollider keeps its original mesh reference untouched.
            var visMesh = UnityEngine.Object.Instantiate(src);
            visMesh.name = "ShortcutDirt_Real";
            visMesh.SetColors(cols);
            visMesh.SetUVs(0, uv0);
            mf.sharedMesh = visMesh;

            mr.sharedMaterial = RealLook.Surface();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        /// <summary>
        /// Deterministically places road puddles matching REAL.md section 12:
        /// many in Swamp and Neon, some in Forest, RobotFactory and Dirt Rally, none elsewhere.
        /// Every puddle lies strictly inside the road and never spans more than half the road width.
        /// </summary>
        static void PlacePuddles(TrackDefinition def, RoadConfig cfg,
                                 Vector3[] roadLeft, Vector3[] roadRight,
                                 float[] cumDist, float totalLen, int seed)
        {
            if (cfg.PuddleCount <= 0 || totalLen < 180f)
            {
                RealLook.SetPuddles(null);
                return;
            }

            int n = roadLeft.Length;
            int targetCount = cfg.PuddleCount;
            float minStartDist = 58f;
            float maxLapDist = totalLen - 58f;
            if (maxLapDist <= minStartDist + 80f)
                maxLapDist = totalLen - 20f;

            float minSpacing = Mathf.Clamp(totalLen / (targetCount * 1.45f), 26f, 45f);
            var rng = new System.Random(seed);

            var puddles = new List<Vector4>(targetCount);
            var puddleDists = new List<float>(targetCount);
            float usableSpan = Mathf.Max(60f, maxLapDist - minStartDist);
            float binW = usableSpan / targetCount;

            for (int slot = 0; slot < targetCount; slot++)
            {
                float binMin = minStartDist + slot * binW + 2f;
                float binMax = minStartDist + (slot + 1) * binW - 2f;
                if (binMax <= binMin) binMax = binMin + 1f;

                bool placed = false;
                for (int attempt = 0; attempt < 24 && !placed; attempt++)
                {
                    float d = (attempt < 14)
                        ? SceneryNoise.Range(rng, binMin, binMax)
                        : SceneryNoise.Range(rng, minStartDist, maxLapDist);

                    int seg = 0;
                    while (seg < n - 1 && cumDist[seg + 1] < d) seg++;
                    int segNext = (seg + 1) % n;
                    float segLen = Mathf.Max(0.001f, cumDist[seg + 1] - cumDist[seg]);
                    float frac = Mathf.Clamp01((d - cumDist[seg]) / segLen);

                    Vector3 l = Vector3.Lerp(roadLeft[seg], roadLeft[segNext], frac);
                    Vector3 r = Vector3.Lerp(roadRight[seg], roadRight[segNext], frac);
                    float roadW = Vector3.Distance(l, r);
                    if (roadW < 6f) continue;

                    // Diameter strictly <= 42% of road width so a puddle NEVER blocks > half the racing line.
                    float maxR = Mathf.Min(2.25f, roadW * 0.21f);
                    float minR = Mathf.Min(0.95f, maxR * 0.65f);
                    float radius = SceneryNoise.Range(rng, minR, maxR);

                    // Strictly inside the road edges, biased to left/right sides (leaves >= half road dry).
                    float safeMargin = radius + 0.45f;
                    float maxSideOffset = Mathf.Max(safeMargin + 0.1f, roadW * 0.34f);
                    bool leftBias = ((slot + rng.Next(2)) & 1) == 0;
                    float fromEdge = SceneryNoise.Range(rng, safeMargin, Mathf.Min(maxSideOffset, roadW * 0.44f));
                    float latFrac = leftBias ? (fromEdge / roadW) : (1f - fromEdge / roadW);
                    latFrac = Mathf.Clamp(latFrac, safeMargin / roadW, 1f - safeMargin / roadW);

                    Vector3 pos = Vector3.Lerp(l, r, latFrac);
                    pos.y += 0.010f;

                    bool tooClose = false;
                    for (int k = 0; k < puddles.Count; k++)
                    {
                        float ad = Mathf.Abs(d - puddleDists[k]);
                        ad = Mathf.Min(ad, totalLen - ad);
                        if (ad < minSpacing) { tooClose = true; break; }

                        float dx = pos.x - puddles[k].x;
                        float dz = pos.z - puddles[k].z;
                        if (dx * dx + dz * dz < minSpacing * minSpacing) { tooClose = true; break; }
                    }
                    if (tooClose) continue;

                    puddles.Add(new Vector4(pos.x, pos.y, pos.z, radius));
                    puddleDists.Add(d);
                    placed = true;
                }
            }

            RealLook.SetPuddles(puddles);
        }
    }
}
