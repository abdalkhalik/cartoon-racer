using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Shared real-look state, per-level photo surface Texture2DArrays, slot table, skies,
    /// leaf atlas, materials and road puddles across all worlds.
    /// Every world whose theme+kind is not ready (or Light tier / <c>-realOff</c>) leaves
    /// <see cref="Active"/> false and runs untouched.
    /// </summary>
    public static class RealLook
    {
        // All 57 global surface ids from REAL.md section 9.
        // Note: id 17 is named FallenLeaves in C# to avoid CS0102 clash with RealLook.Leaves()
        // (resource files remain Resources/CRReal/Surf/Leaves_C and Leaves_D).
        public const int None = 0,
            YellowBrick = 1, PaleBrick = 2, RedBrick = 3, WornPlaster = 4, Plaster = 5, Paving = 6,
            StoneBlock = 7, Planks = 8, SandyGround = 9, PalmBark = 10, Linen = 11, Leather = 12, RustMetal = 13,
            Grass = 14, DryGrass = 15, ForestFloor = 16, FallenLeaves = 17, Mud = 18, DirtRoad = 19, StonyDirt = 20,
            Rubble = 21, BeachSand = 22, DuneSand = 23, CrackedEarth = 24, RedRock = 25, Sandstone = 26,
            Cliff = 27, MossCliff = 28, MossyRock = 29, BurntGround = 30, Snow = 31, PatchySnow = 32,
            PineBark = 33, Bark = 34, Thatch = 35, Asphalt = 36, OldAsphalt = 37, SmoothAsphalt = 38,
            ConcreteFloor = 39, StainedWall = 40, TreadPlate = 41, PaintedSteel = 42, Corrugated = 43,
            Shutter = 44, RubberTile = 45, RoofTile = 46, Soil = 47, Rock = 48, Ice = 49,
            Chocolate = 50, Sponge = 51, Biscuit = 52, Sugar = 53, Icing = 54, Wafer = 55, HardCandy = 56, Meringue = 57;

        public const int LayerCount = 57;
        public const int MaxPuddles = 8;

        const int MaxSlotsPerLevel = 20;
        const int SlotTableSize = 64;

        const string SurfDir = "CRReal/Surf/";
        const string SkyPrefix = "CRReal/RealSky_";
        const string LeavesAtlasPath = "CRReal/RealLeaves";
        const string SurfaceTemplatePath = "CRMats/CR_SceneryReal";
        const string LeafTemplatePath = "CRMats/CR_LeafReal";
        const string RealShaderName = "CartoonRacer/SceneryReal";
        const string LeafShaderName = "CartoonRacer/LeafReal";

        static readonly int PropRealColor = Shader.PropertyToID("_CRRealColor");
        static readonly int PropRealDetail = Shader.PropertyToID("_CRRealDetail");
        static readonly int PropLayerSlot = Shader.PropertyToID("_CRLayerSlot");
        static readonly int PropRealSky = Shader.PropertyToID("_CRRealSky");
        static readonly int PropRealLeaves = Shader.PropertyToID("_CRRealLeaves");
        static readonly int PropPuddles = Shader.PropertyToID("_CRPuddles");
        static readonly int PropPuddleHit = Shader.PropertyToID("_CRPuddleHit");
        static readonly int PropPuddleCount = Shader.PropertyToID("_CRPuddleCount");
        static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly int PropRoadMode = Shader.PropertyToID("_RoadMode");
        static readonly int PropWorldLayer = Shader.PropertyToID("_WorldLayer");
        static readonly int PropWorldTile = Shader.PropertyToID("_WorldTile");

        enum WorldKind
        {
            Land = 0,
            Water = 1,
            Plane = 2
        }

        // Index = global surface id (0 = None, 1..57 = REAL.md section 9).
        static readonly string[] LayerNames =
        {
            "",              // 0: None
            "YellowBrick",   // 1
            "PaleBrick",     // 2
            "RedBrick",      // 3
            "WornPlaster",   // 4
            "Plaster",       // 5
            "Paving",        // 6
            "StoneBlock",    // 7
            "Planks",        // 8
            "SandyGround",   // 9
            "PalmBark",      // 10
            "Linen",         // 11
            "Leather",       // 12
            "RustMetal",     // 13
            "Grass",         // 14
            "DryGrass",      // 15
            "ForestFloor",   // 16
            "Leaves",        // 17 (FallenLeaves)
            "Mud",           // 18
            "DirtRoad",      // 19
            "StonyDirt",     // 20
            "Rubble",        // 21
            "BeachSand",     // 22
            "DuneSand",      // 23
            "CrackedEarth",  // 24
            "RedRock",       // 25
            "Sandstone",     // 26
            "Cliff",         // 27
            "MossCliff",     // 28
            "MossyRock",     // 29
            "BurntGround",   // 30
            "Snow",          // 31
            "PatchySnow",    // 32
            "PineBark",      // 33
            "Bark",          // 34
            "Thatch",        // 35
            "Asphalt",       // 36
            "OldAsphalt",    // 37
            "SmoothAsphalt", // 38
            "ConcreteFloor", // 39
            "StainedWall",   // 40
            "TreadPlate",    // 41
            "PaintedSteel",  // 42
            "Corrugated",    // 43
            "Shutter",       // 44
            "RubberTile",    // 45
            "RoofTile",      // 46
            "Soil",          // 47
            "Rock",          // 48
            "Ice",           // 49
            "Chocolate",     // 50
            "Sponge",        // 51
            "Biscuit",       // 52
            "Sugar",         // 53
            "Icing",         // 54
            "Wafer",         // 55
            "HardCandy",     // 56
            "Meringue"       // 57
        };

        static readonly float[] LayerTileMetres =
        {
            1.0f,  // 0: None
            2.0f,  // 1: YellowBrick
            2.0f,  // 2: PaleBrick
            1.2f,  // 3: RedBrick
            2.6f,  // 4: WornPlaster
            3.0f,  // 5: Plaster
            2.4f,  // 6: Paving
            2.2f,  // 7: StoneBlock
            1.8f,  // 8: Planks
            3.0f,  // 9: SandyGround
            0.9f,  // 10: PalmBark
            0.5f,  // 11: Linen
            0.4f,  // 12: Leather
            1.0f,  // 13: RustMetal
            2.4f,  // 14: Grass
            2.4f,  // 15: DryGrass
            2.4f,  // 16: ForestFloor
            2.0f,  // 17: Leaves
            1.8f,  // 18: Mud
            2.4f,  // 19: DirtRoad
            2.4f,  // 20: StonyDirt
            3.0f,  // 21: Rubble
            5.0f,  // 22: BeachSand
            3.0f,  // 23: DuneSand
            2.0f,  // 24: CrackedEarth
            2.6f,  // 25: RedRock
            3.0f,  // 26: Sandstone
            4.0f,  // 27: Cliff
            14.0f, // 28: MossCliff
            3.0f,  // 29: MossyRock
            1.8f,  // 30: BurntGround
            3.0f,  // 31: Snow
            2.6f,  // 32: PatchySnow
            1.2f,  // 33: PineBark
            1.1f,  // 34: Bark
            2.0f,  // 35: Thatch
            4.0f,  // 36: Asphalt
            4.0f,  // 37: OldAsphalt
            2.4f,  // 38: SmoothAsphalt
            3.0f,  // 39: ConcreteFloor
            3.0f,  // 40: StainedWall
            0.8f,  // 41: TreadPlate
            2.5f,  // 42: PaintedSteel
            2.4f,  // 43: Corrugated
            2.0f,  // 44: Shutter
            2.0f,  // 45: RubberTile
            2.6f,  // 46: RoofTile
            1.8f,  // 47: Soil
            2.4f,  // 48: Rock
            3.0f,  // 49: Ice
            3.0f,  // 50: Chocolate
            2.0f,  // 51: Sponge
            2.0f,  // 52: Biscuit
            1.4f,  // 53: Sugar
            3.0f,  // 54: Icing
            1.6f,  // 55: Wafer
            2.0f,  // 56: HardCandy
            2.4f   // 57: Meringue
        };

        static readonly Color[] LayerPhotoMeans =
        {
            Color.white,                        // 0: None
            new Color(0.661f, 0.557f, 0.449f),  // 1: YellowBrick
            new Color(0.669f, 0.605f, 0.507f),  // 2: PaleBrick
            new Color(0.700f, 0.562f, 0.414f),  // 3: RedBrick
            new Color(0.580f, 0.516f, 0.455f),  // 4: WornPlaster
            new Color(0.663f, 0.632f, 0.620f),  // 5: Plaster
            new Color(0.569f, 0.546f, 0.507f),  // 6: Paving
            new Color(0.520f, 0.449f, 0.364f),  // 7: StoneBlock
            new Color(0.378f, 0.299f, 0.231f),  // 8: Planks
            new Color(0.576f, 0.432f, 0.309f),  // 9: SandyGround
            new Color(0.603f, 0.559f, 0.509f),  // 10: PalmBark
            new Color(0.560f, 0.560f, 0.560f),  // 11: Linen
            new Color(0.307f, 0.173f, 0.063f),  // 12: Leather
            new Color(0.627f, 0.531f, 0.373f),  // 13: RustMetal
            new Color(0.553f, 0.480f, 0.329f),  // 14: Grass
            new Color(0.644f, 0.553f, 0.458f),  // 15: DryGrass
            new Color(0.481f, 0.444f, 0.317f),  // 16: ForestFloor
            new Color(0.512f, 0.407f, 0.233f),  // 17: Leaves
            new Color(0.316f, 0.280f, 0.226f),  // 18: Mud
            new Color(0.697f, 0.534f, 0.382f),  // 19: DirtRoad
            new Color(0.517f, 0.453f, 0.377f),  // 20: StonyDirt
            new Color(0.538f, 0.488f, 0.431f),  // 21: Rubble
            new Color(0.505f, 0.446f, 0.359f),  // 22: BeachSand
            new Color(0.625f, 0.565f, 0.421f),  // 23: DuneSand
            new Color(0.759f, 0.619f, 0.475f),  // 24: CrackedEarth
            new Color(0.517f, 0.393f, 0.278f),  // 25: RedRock
            new Color(0.751f, 0.579f, 0.419f),  // 26: Sandstone
            new Color(0.507f, 0.407f, 0.312f),  // 27: Cliff
            new Color(0.424f, 0.360f, 0.237f),  // 28: MossCliff
            new Color(0.422f, 0.413f, 0.337f),  // 29: MossyRock
            new Color(0.377f, 0.328f, 0.278f),  // 30: BurntGround
            new Color(0.555f, 0.554f, 0.561f),  // 31: Snow
            new Color(0.530f, 0.525f, 0.515f),  // 32: PatchySnow
            new Color(0.391f, 0.315f, 0.246f),  // 33: PineBark
            new Color(0.346f, 0.314f, 0.245f),  // 34: Bark
            new Color(0.526f, 0.455f, 0.352f),  // 35: Thatch
            new Color(0.334f, 0.332f, 0.313f),  // 36: Asphalt
            new Color(0.522f, 0.506f, 0.493f),  // 37: OldAsphalt
            new Color(0.261f, 0.266f, 0.267f),  // 38: SmoothAsphalt
            new Color(0.333f, 0.335f, 0.326f),  // 39: ConcreteFloor
            new Color(0.808f, 0.726f, 0.625f),  // 40: StainedWall
            new Color(0.236f, 0.194f, 0.109f),  // 41: TreadPlate
            new Color(0.165f, 0.246f, 0.301f),  // 42: PaintedSteel
            new Color(0.332f, 0.401f, 0.262f),  // 43: Corrugated
            new Color(0.486f, 0.500f, 0.511f),  // 44: Shutter
            new Color(0.124f, 0.128f, 0.143f),  // 45: RubberTile
            new Color(0.455f, 0.393f, 0.331f),  // 46: RoofTile
            new Color(0.418f, 0.333f, 0.230f),  // 47: Soil
            new Color(0.522f, 0.458f, 0.372f),  // 48: Rock
            new Color(0.628f, 0.770f, 0.854f),  // 49: Ice
            new Color(0.346f, 0.197f, 0.118f),  // 50: Chocolate
            new Color(0.869f, 0.687f, 0.385f),  // 51: Sponge
            new Color(0.760f, 0.548f, 0.290f),  // 52: Biscuit
            new Color(0.944f, 0.933f, 0.919f),  // 53: Sugar
            new Color(0.969f, 0.964f, 0.959f),  // 54: Icing
            new Color(0.882f, 0.663f, 0.372f),  // 55: Wafer
            new Color(0.863f, 0.863f, 0.873f),  // 56: HardCandy
            new Color(0.968f, 0.935f, 0.878f)   // 57: Meringue
        };

        // Always included first in every level (road objects, vehicles and podium use them).
        static readonly int[] CommonLayers =
        {
            WornPlaster, StoneBlock, Planks, SandyGround, Linen, Leather, RustMetal
        };

        // Menu (paddock, garage, podium) surface set: 20 surfaces including all 7 CommonLayers.
        static readonly int[] MenuLayers =
        {
            WornPlaster, StoneBlock, Planks, SandyGround, Linen, Leather, RustMetal,
            ConcreteFloor, RedBrick, Corrugated, PaintedSteel, TreadPlate, RubberTile,
            Grass, DryGrass, Soil, StonyDirt, OldAsphalt, Asphalt, Bark
        };

        static readonly int[] BoatExtraLayers = { BeachSand, MossyRock, MossCliff, PalmBark };
        static readonly int[] PlaneExtraLayers = { Grass, MossCliff, Rock, RoofTile };

        static readonly int[] SunnyMeadowLayers =
        {
            Grass, DryGrass, DirtRoad, StonyDirt, Asphalt, MossyRock, Bark, MossCliff,
            RoofTile, Plaster, PaleBrick, Thatch, RedBrick
        };
        static readonly int[] FarmLayers =
        {
            Grass, DryGrass, Soil, DirtRoad, StonyDirt, OldAsphalt, Bark, Thatch,
            Corrugated, RedBrick, RoofTile, MossyRock, MossCliff
        };
        static readonly int[] ForestLayers =
        {
            ForestFloor, FallenLeaves, Grass, Soil, StonyDirt, DirtRoad, PineBark, Bark,
            MossyRock, MossCliff, Rock, Thatch
        };
        static readonly int[] SwampLayers =
        {
            Mud, ForestFloor, FallenLeaves, Grass, Soil, StonyDirt, Bark, PineBark,
            MossyRock, MossCliff, Corrugated, Thatch
        };
        static readonly int[] DunesLayers =
        {
            DuneSand, Sandstone, CrackedEarth, YellowBrick, PaleBrick, Plaster, PalmBark,
            RedRock, Cliff, Paving, DirtRoad, StonyDirt, Thatch
        };
        static readonly int[] BeachLayers =
        {
            BeachSand, DuneSand, PalmBark, Grass, MossyRock, Rock, MossCliff, Thatch,
            Plaster, RoofTile, OldAsphalt, Paving, PaleBrick
        };
        static readonly int[] MesaLayers =
        {
            Cliff, RedRock, Sandstone, CrackedEarth, StonyDirt, DryGrass, DirtRoad,
            Bark, Rubble, Corrugated, Asphalt
        };
        static readonly int[] VolcanoLayers =
        {
            BurntGround, Rubble, Rock, StonyDirt, Cliff, RedRock, SmoothAsphalt,
            CrackedEarth, Bark, TreadPlate, MossyRock
        };
        static readonly int[] GlacierLayers =
        {
            Snow, PatchySnow, Ice, Rock, Cliff, MossyRock, PineBark, Bark,
            Rubble, Corrugated, StonyDirt, Plaster
        };
        static readonly int[] MineLayers =
        {
            Rock, Cliff, Rubble, StonyDirt, DirtRoad, Bark, TreadPlate,
            ConcreteFloor, MossyRock, Soil, Corrugated
        };
        static readonly int[] RobotFactoryLayers =
        {
            ConcreteFloor, SmoothAsphalt, Asphalt, OldAsphalt, StainedWall, TreadPlate,
            PaintedSteel, Corrugated, Shutter, RubberTile, RedBrick, Paving, Grass
        };
        static readonly int[] NeonCityLayers =
        {
            SmoothAsphalt, Asphalt, ConcreteFloor, StainedWall, PaintedSteel, Shutter,
            TreadPlate, RubberTile, Paving, RedBrick, Corrugated, Plaster, RoofTile
        };
        static readonly int[] CandyCanyonLayers =
        {
            Chocolate, Sponge, Biscuit, Sugar, Icing, Wafer, HardCandy, Meringue, Grass
        };
        static readonly int[] RiversideLayers =
        {
            YellowBrick, PaleBrick, RedBrick, Plaster, Paving, PalmBark
        };

        /// <summary>Master switch; command line <c>-realOff</c> turns it off.</summary>
        public static bool Enabled = true;

        /// <summary>Last active state resolved by <see cref="Begin"/>.</summary>
        public static bool Active { get; private set; }

        /// <summary>Sky texture of the current level (null if not loaded).</summary>
        public static Texture2D Sky { get { return _sky; } }

        static bool _argsChecked;
        static bool _realAll;
        static bool _assetsChecked;
        static bool _assetsOk;

        static int[] _builtLayers;
        static Texture2DArray _colorArray;
        static Texture2DArray _detailArray;
        static readonly float[] LayerSlots = CreateEmptySlotTable();

        static Texture2D _sky;
        static string _loadedSkyName;
        static Texture2D _leavesTex;

        static readonly Dictionary<int, Material> SurfaceCache = new Dictionary<int, Material>();
        static readonly Dictionary<string, Material> GlowCache = new Dictionary<string, Material>(StringComparer.Ordinal);
        static Material _roadMat;
        static Material _leavesMat;
        static readonly Dictionary<string, bool> CraftedCache = new Dictionary<string, bool>(StringComparer.Ordinal);

        static TrackDefinition _puddleOwnerDef;
        static Vector4[] _allPuddles = new Vector4[0];
        static float[] _splashTime = new float[0];
        static float[] _splashStrength = new float[0];
        static int _allPuddleCount; // 0 while a menu is open
        static int _ownPuddleCount; // of the track of _puddleOwnerDef

        static readonly Vector4[] ShaderPuddles = new Vector4[MaxPuddles];
        static readonly Vector4[] ShaderHits = new Vector4[MaxPuddles];
        static readonly int[] NearestIdx = new int[MaxPuddles];
        static readonly float[] NearestDistSq = new float[MaxPuddles];

        static float[] CreateEmptySlotTable()
        {
            var table = new float[SlotTableSize];
            for (int i = 0; i < SlotTableSize; i++) table[i] = -1f;
            return table;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Enabled = true;
            Active = false;
            _argsChecked = false;
            _realAll = false;
            _assetsChecked = false;
            _assetsOk = false;
            _builtLayers = null;
            _colorArray = null;
            _detailArray = null;
            for (int i = 0; i < SlotTableSize; i++) LayerSlots[i] = -1f;
            _sky = null;
            _loadedSkyName = null;
            _leavesTex = null;
            SurfaceCache.Clear();
            GlowCache.Clear();
            _roadMat = null;
            _leavesMat = null;
            _lightPoolMat = null;
            CraftedCache.Clear();
            _puddleOwnerDef = null;
            _allPuddleCount = _ownPuddleCount = 0;
            CheckCommandLineArgs();
        }

        static void CheckCommandLineArgs()
        {
            if (_argsChecked) return;
            _argsChecked = true;
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                if (args == null) return;
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "-realOff", StringComparison.OrdinalIgnoreCase))
                        Enabled = false;
                    else if (string.Equals(args[i], "-realAll", StringComparison.OrdinalIgnoreCase))
                        _realAll = true;
                }
            }
            catch
            {
                // Sandboxed platforms without command-line args keep defaults.
            }
        }

        static WorldKind KindOf(TrackDefinition def)
        {
            if (def.Vehicle.IsWater()) return WorldKind.Water;
            if (def.Vehicle == VehicleType.Plane) return WorldKind.Plane;
            return WorldKind.Land;
        }

        /// <summary>
        /// Readiness gate by <see cref="TrackTheme"/> plus level kind (land / water / plane).
        /// Command line <c>-realAll</c> makes every world ready.
        /// </summary>
        public static bool WorldReady(TrackDefinition def)
        {
            CheckCommandLineArgs();
            if (def == null) return false;
            if (_realAll) return true;

            // Every world is ready. To take one back to the drawn look, return false for its theme and KindOf(def) here.
            return true;
        }

        /// <summary>Sky asset suffix for <paramref name="def"/> (Clear, Afternoon, Mist, Sunset, Snow, Storm, Night).</summary>
        internal static string SkyNameFor(TrackDefinition def)
        {
            if (def == null) return "Afternoon";

            if (def.NightFactory || string.Equals(def.Name, "Neon Moto GP", StringComparison.Ordinal))
                return "Night";

            if (def.Vehicle.IsWater())
            {
                if (string.Equals(def.Name, "Thunder Bay", StringComparison.Ordinal) || def.Theme == TrackTheme.SunnyMeadow)
                    return "Storm";
                if (string.Equals(def.Name, "Candy Bay", StringComparison.Ordinal))
                    return "Clear";
                return "Afternoon";
            }

            if (def.Vehicle == VehicleType.Plane)
            {
                if (string.Equals(def.Name, "Sky Factory", StringComparison.Ordinal) || def.Theme == TrackTheme.RobotFactory)
                    return "Sunset";
                return "Clear";
            }

            switch (def.Theme)
            {
                case TrackTheme.SunnyMeadow:
                case TrackTheme.Beach:
                case TrackTheme.Mesa:
                    return "Clear";
                case TrackTheme.Riverside:
                case TrackTheme.Farm:
                case TrackTheme.CandyCanyon:
                case TrackTheme.Dunes:
                    return "Afternoon";
                case TrackTheme.Forest:
                case TrackTheme.Swamp:
                    return "Mist";
                case TrackTheme.Volcano:
                    return "Sunset";
                case TrackTheme.Glacier:
                    return "Snow";
                case TrackTheme.RobotFactory:
                    return "Storm";
                case TrackTheme.NeonCity:
                case TrackTheme.Mine:
                    return "Night";
                default:
                    return "Clear";
            }
        }

        /// <summary>
        /// Ordered, deduplicated list of global surface ids (at most 20) needed by <paramref name="def"/>.
        /// The 7 common surfaces come first; any extras beyond 20 are dropped from the end.
        /// </summary>
        public static int[] LayersFor(TrackDefinition def)
        {
            var list = new List<int>(MaxSlotsPerLevel);
            AppendLayers(list, CommonLayers);

            if (def != null)
            {
                AppendLayers(list, ThemeLayersFor(def.Theme));
                if (def.Vehicle.IsWater())
                    AppendLayers(list, BoatExtraLayers);
                else if (def.Vehicle == VehicleType.Plane)
                    AppendLayers(list, PlaneExtraLayers);
            }

            return list.ToArray();
        }

        static void AppendLayers(List<int> dst, int[] src)
        {
            if (src == null) return;
            for (int i = 0; i < src.Length && dst.Count < MaxSlotsPerLevel; i++)
            {
                int id = src[i];
                if (id < 1 || id > LayerCount) continue;
                if (!dst.Contains(id))
                    dst.Add(id);
            }
        }

        static int[] ThemeLayersFor(TrackTheme theme)
        {
            switch (theme)
            {
                case TrackTheme.SunnyMeadow:  return SunnyMeadowLayers;
                case TrackTheme.Farm:         return FarmLayers;
                case TrackTheme.Forest:       return ForestLayers;
                case TrackTheme.Swamp:        return SwampLayers;
                case TrackTheme.Dunes:        return DunesLayers;
                case TrackTheme.Beach:        return BeachLayers;
                case TrackTheme.Mesa:         return MesaLayers;
                case TrackTheme.Volcano:      return VolcanoLayers;
                case TrackTheme.Glacier:      return GlacierLayers;
                case TrackTheme.Mine:         return MineLayers;
                case TrackTheme.RobotFactory: return RobotFactoryLayers;
                case TrackTheme.NeonCity:     return NeonCityLayers;
                case TrackTheme.CandyCanyon:  return CandyCanyonLayers;
                case TrackTheme.Riverside:    return RiversideLayers;
                default:                      return SunnyMeadowLayers;
            }
        }

        /// <summary>
        /// Cheap check for whether the real look can run for <paramref name="def"/>.
        /// Never builds Texture2DArrays; probes a single compressed surface once and caches the result.
        /// </summary>
        public static bool ActiveFor(TrackDefinition def)
        {
            CheckCommandLineArgs();
            if (!Enabled || def == null) return false;
            if (!WorldReady(def)) return false;
            if (LookSettings.Current == LookTier.Classic) return false;
            return EnsureLoaded();
        }

        /// <summary>
        /// Cheaply verifies once that surface photos exist, are readable, and use a block-compressed
        /// GPU format (so per-level Texture2DArrays fit in mobile memory). Does not build arrays.
        /// </summary>
        public static bool EnsureLoaded()
        {
            if (_assetsChecked)
                return _assetsOk;

            Texture2D probeC = Resources.Load<Texture2D>(SurfDir + LayerNames[WornPlaster] + "_C");
            Texture2D probeD = Resources.Load<Texture2D>(SurfDir + LayerNames[WornPlaster] + "_D");

            bool ok = probeC != null && probeD != null
                   && probeC.isReadable && probeD.isReadable
                   && GraphicsFormatUtility.IsCompressedFormat(probeC.graphicsFormat)
                   && GraphicsFormatUtility.IsCompressedFormat(probeD.graphicsFormat);

            if (probeC != null) Resources.UnloadAsset(probeC);
            if (probeD != null) Resources.UnloadAsset(probeD);

            if (ok || Application.isPlaying)
            {
                _assetsChecked = true;
                _assetsOk = ok;
            }
            return ok;
        }

        /// <summary>
        /// Cheap check for whether the real look can run in menus (Balanced/Best, not <c>-realOff</c>).
        /// Never builds Texture2DArrays; probes a single compressed surface once and caches the result.
        /// </summary>
        public static bool ActiveForMenu()
        {
            CheckCommandLineArgs();
            if (!Enabled) return false;
            if (LookSettings.Current == LookTier.Classic) return false;
            return EnsureLoaded();
        }

        /// <summary>
        /// Switches the real look on for the menus (paddock &amp; garage) on Balanced and Best tiers
        /// using <see cref="MenuLayers"/>, the Clear photo sky, and the leaf atlas. Frees any race
        /// surface arrays when switching from a race world, and frees menu arrays on Classic / <c>-realOff</c>.
        /// </summary>
        public static void BeginMenu()
        {
            if (!ActiveForMenu())
            {
                Active = false;
                DestroyArrays();
                ClearSlotTable();
                HidePuddles();
                return;
            }

            if (!EnsureArraysFor(MenuLayers))
            {
                Active = false;
                ClearSlotTable();
                HidePuddles();
                return;
            }

            EnsureSkyByName("Clear");
            EnsureLeavesAtlas();

            for (int i = 0; i < SlotTableSize; i++) LayerSlots[i] = -1f;
            for (int s = 0; s < MenuLayers.Length; s++)
            {
                int id = MenuLayers[s];
                if (id > 0 && id < SlotTableSize)
                    LayerSlots[id] = s;
            }

            HidePuddles();

            PushGlobals();
            Active = true;
        }

        /// <summary>
        /// Called before building a race world (or starting a race on it), and with <c>null</c>
        /// on shutdown. Builds/keeps the per-level surface arrays, binds the slot table, loads the
        /// level sky and leaf atlas, and frees menu or previous-level arrays when switching.
        /// </summary>
        public static void Begin(TrackDefinition def)
        {
            if (def == null)
            {
                Active = false;
                DestroyArrays();
                ClearSlotTable();
                ForgetPuddles();
                return;
            }

            if (!ActiveFor(def))
            {
                Active = false;
                DestroyArrays();
                ClearSlotTable();
                ForgetPuddles();
                return;
            }

            int[] layers = LayersFor(def);
            if (!EnsureArraysFor(layers))
            {
                Active = false;
                ClearSlotTable();
                ForgetPuddles();
                return;
            }

            EnsureSkyFor(def);
            EnsureLeavesAtlas();

            for (int i = 0; i < SlotTableSize; i++) LayerSlots[i] = -1f;
            for (int s = 0; s < layers.Length; s++)
            {
                int id = layers[s];
                if (id > 0 && id < SlotTableSize)
                    LayerSlots[id] = s;
            }

            if (!ReferenceEquals(def, _puddleOwnerDef))
            {
                ForgetPuddles();
                _puddleOwnerDef = def;
            }
            else
            {
                _allPuddleCount = _ownPuddleCount; // back from the garage
            }

            PushGlobals();
            Active = true;
        }

        internal static void EnsureSkyFor(TrackDefinition def)
        {
            EnsureSkyByName(SkyNameFor(def));
        }

        internal static void EnsureSkyByName(string skyName)
        {
            if (string.IsNullOrEmpty(skyName)) skyName = "Clear";
            if (_sky != null && string.Equals(_loadedSkyName, skyName, StringComparison.Ordinal))
            {
                Shader.SetGlobalTexture(PropRealSky, _sky);
                return;
            }

            Texture2D nextSky = Resources.Load<Texture2D>(SkyPrefix + skyName);
            if (nextSky == null && !string.Equals(skyName, "Afternoon", StringComparison.Ordinal))
                nextSky = Resources.Load<Texture2D>(SkyPrefix + "Afternoon");

            if (_sky != null && _sky != nextSky)
                Resources.UnloadAsset(_sky);

            _sky = nextSky;
            _loadedSkyName = nextSky != null ? skyName : null;
            if (_sky != null)
                Shader.SetGlobalTexture(PropRealSky, _sky);
        }

        static void EnsureLeavesAtlas()
        {
            if (_leavesTex == null)
                _leavesTex = Resources.Load<Texture2D>(LeavesAtlasPath);
            if (_leavesTex != null)
                Shader.SetGlobalTexture(PropRealLeaves, _leavesTex);
        }

        static bool SameLayers(int[] a, int[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }

        static bool EnsureArraysFor(int[] layers)
        {
            if (layers == null || layers.Length == 0)
                return false;

            if (_colorArray != null && _detailArray != null && SameLayers(_builtLayers, layers))
                return true;

            DestroyArrays();

            Texture2DArray newColor = BuildSurfaceArray(layers, isColor: true);
            if (newColor == null)
                return false;

            Texture2DArray newDetail = BuildSurfaceArray(layers, isColor: false);
            if (newDetail == null)
            {
                Build.SafeDestroy(newColor);
                return false;
            }

            _colorArray = newColor;
            _detailArray = newDetail;
            _builtLayers = new int[layers.Length];
            Array.Copy(layers, _builtLayers, layers.Length);
            return true;
        }

        static Texture2DArray BuildSurfaceArray(int[] layers, bool isColor)
        {
            int count = layers.Length;
            string suffix = isColor ? "_C" : "_D";
            Texture2DArray array = null;
            int width = 0;
            int height = 0;
            int mipCount = 1;
            GraphicsFormat format = GraphicsFormat.None;

            for (int slice = 0; slice < count; slice++)
            {
                int id = layers[slice];
                string path = SurfDir + LayerNames[id] + suffix;
                Texture2D src = Resources.Load<Texture2D>(path);
                if (src == null)
                {
                    Debug.LogWarning("[RealLook] Missing surface texture: " + path);
                    if (array != null) Build.SafeDestroy(array);
                    return null;
                }

                try
                {
                    if (!src.isReadable)
                    {
                        Debug.LogWarning("[RealLook] Surface texture is not readable: " + path);
                        if (array != null) Build.SafeDestroy(array);
                        return null;
                    }

                    if (!GraphicsFormatUtility.IsCompressedFormat(src.graphicsFormat))
                    {
                        Debug.LogWarning("[RealLook] Surface texture is not block-compressed (" + src.graphicsFormat + "), disabling RealLook for session.");
                        _assetsChecked = true;
                        _assetsOk = false;
                        if (array != null) Build.SafeDestroy(array);
                        return null;
                    }

                    if (array == null)
                    {
                        width = src.width;
                        height = src.height;
                        mipCount = Mathf.Max(1, src.mipmapCount);
                        format = src.graphicsFormat;
                        TextureCreationFlags flags = mipCount > 1 ? TextureCreationFlags.MipChain : TextureCreationFlags.None;
                        array = new Texture2DArray(width, height, count, format, flags, mipCount);
                        array.name = isColor ? "CR_RealColorArray" : "CR_RealDetailArray";
                        array.hideFlags = HideFlags.DontSave;
                        array.wrapMode = TextureWrapMode.Repeat;
                        array.filterMode = FilterMode.Trilinear;
                        array.anisoLevel = 4;
                    }
                    else if (src.width != width || src.height != height || src.graphicsFormat != format || src.mipmapCount < mipCount)
                    {
                        Debug.LogWarning("[RealLook] Surface texture format/size mismatch on " + path
                            + " (" + src.width + "x" + src.height + " " + src.graphicsFormat + " mips=" + src.mipmapCount + ")");
                        Build.SafeDestroy(array);
                        return null;
                    }

                    for (int mip = 0; mip < mipCount; mip++)
                    {
                        NativeArray<byte> raw = src.GetPixelData<byte>(mip);
                        array.SetPixelData(raw, mip, slice);
                    }
                }
                finally
                {
                    Resources.UnloadAsset(src);
                }
            }

            if (array != null)
                array.Apply(false, true);

            return array;
        }

        static void DestroyArrays()
        {
            if (_colorArray != null)
            {
                Build.SafeDestroy(_colorArray);
                _colorArray = null;
            }
            if (_detailArray != null)
            {
                Build.SafeDestroy(_detailArray);
                _detailArray = null;
            }
            _builtLayers = null;
        }

        static void ClearSlotTable()
        {
            for (int i = 0; i < SlotTableSize; i++) LayerSlots[i] = -1f;
            Shader.SetGlobalFloatArray(PropLayerSlot, LayerSlots);
        }

        static void PushGlobals()
        {
            if (_colorArray != null) Shader.SetGlobalTexture(PropRealColor, _colorArray);
            if (_detailArray != null) Shader.SetGlobalTexture(PropRealDetail, _detailArray);
            Shader.SetGlobalFloatArray(PropLayerSlot, LayerSlots);
            if (_sky != null) Shader.SetGlobalTexture(PropRealSky, _sky);
            if (_leavesTex != null) Shader.SetGlobalTexture(PropRealLeaves, _leavesTex);
        }

        public static float TileMetres(int layer)
        {
            if (layer < 1 || layer > LayerCount) return 1.0f;
            return LayerTileMetres[layer];
        }

        /// <summary>Photo surface average colour in sRGB.</summary>
        public static Color PhotoMean(int layer)
        {
            if (layer < 1 || layer > LayerCount) return Color.white;
            return LayerPhotoMeans[layer];
        }

        /// <summary>
        /// Maps a crafted resource name such as <c>"Rider_layla_hi"</c> to
        /// <c>"Rider_layla_real_hi"</c> (or <c>"Machine_roadster"</c> to
        /// <c>"Machine_roadster_real"</c>) when <see cref="Active"/> and
        /// <c>Resources/Crafted/&lt;variant&gt;</c> exists; otherwise returns <paramref name="resource"/>.
        /// </summary>
        public static string CraftedVariant(string resource)
        {
            if (!Active || string.IsNullOrEmpty(resource))
                return resource;

            if (resource.EndsWith("_real", StringComparison.Ordinal)
                || resource.EndsWith("_real_hi", StringComparison.Ordinal)
                || resource.EndsWith("_real_lo", StringComparison.Ordinal))
            {
                return resource;
            }

            string candidate;
            if (resource.EndsWith("_hi", StringComparison.Ordinal))
                candidate = resource.Substring(0, resource.Length - 3) + "_real_hi";
            else if (resource.EndsWith("_lo", StringComparison.Ordinal))
                candidate = resource.Substring(0, resource.Length - 3) + "_real_lo";
            else
                candidate = resource + "_real";

            bool exists;
            if (!CraftedCache.TryGetValue(candidate, out exists))
            {
                exists = Resources.Load<UnityEngine.Object>("Crafted/" + candidate) != null;
                CraftedCache[candidate] = exists;
            }

            return exists ? candidate : resource;
        }

        static Material CreateMaterialFromTemplate(string templatePath, string shaderName)
        {
            Material template = Resources.Load<Material>(templatePath);
            Material m;
            if (template != null)
            {
                m = new Material(template);
            }
            else
            {
                Shader shader = Shader.Find(shaderName);
                if (shader == null) shader = Shader.Find(RealShaderName);
                if (shader == null) shader = Shader.Find("CartoonRacer/SceneryLit");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
                m = new Material(shader);
            }
            m.enableInstancing = true;
            return m;
        }

        /// <summary>Shared <c>CR_SceneryReal</c> material, cached per <paramref name="worldLayer"/>.</summary>
        public static Material Surface(float worldLayer = 0f)
        {
            int layerKey = Mathf.Clamp(Mathf.RoundToInt(worldLayer), 0, LayerCount);
            Material cached;
            if (SurfaceCache.TryGetValue(layerKey, out cached) && cached != null)
                return cached;

            Material m = CreateMaterialFromTemplate(SurfaceTemplatePath, RealShaderName);
            m.name = layerKey > 0 ? "CR_SceneryReal_L" + layerKey : "CR_SceneryReal";
            if (m.HasProperty(PropRoadMode)) m.SetFloat(PropRoadMode, 0f);
            if (m.HasProperty(PropWorldLayer)) m.SetFloat(PropWorldLayer, layerKey);
            if (m.HasProperty(PropWorldTile)) m.SetFloat(PropWorldTile, layerKey > 0 ? TileMetres(layerKey) : 3.0f);
            if (m.HasProperty(PropEmissionColor)) m.SetColor(PropEmissionColor, Color.clear);
            SurfaceCache[layerKey] = m;
            return m;
        }

        /// <summary>Shared <c>CR_SceneryReal</c> road material with <c>_RoadMode = 1</c>.</summary>
        public static Material Road()
        {
            if (_roadMat != null) return _roadMat;

            Material m = CreateMaterialFromTemplate(SurfaceTemplatePath, RealShaderName);
            m.name = "CR_SceneryReal_Road";
            if (m.HasProperty(PropRoadMode)) m.SetFloat(PropRoadMode, 1f);
            if (m.HasProperty(PropWorldLayer)) m.SetFloat(PropWorldLayer, 0f);
            if (m.HasProperty(PropWorldTile)) m.SetFloat(PropWorldTile, TileMetres(Paving));
            if (m.HasProperty(PropEmissionColor)) m.SetColor(PropEmissionColor, Color.clear);
            GroundPrograms.Add(m);
            _roadMat = m;
            return _roadMat;
        }

        /// <summary>Shared <c>LeafReal</c> material (template <c>CRMats/CR_LeafReal</c>).</summary>
        public static Material Leaves()
        {
            if (_leavesMat != null) return _leavesMat;

            EnsureLeavesAtlas();
            Material m = CreateMaterialFromTemplate(LeafTemplatePath, LeafShaderName);
            m.name = "CR_LeafReal";
            _leavesMat = m;
            return _leavesMat;
        }

        static Material _lightPoolMat;

        /// <summary>Shared <c>NightGlow</c> material for still light on the ground and walls (template <c>CRMats/CR_NightGlow</c>).</summary>
        public static Material LightPool()
        {
            if (_lightPoolMat != null) return _lightPoolMat;

            Material m = CreateMaterialFromTemplate("CRMats/CR_NightGlow", "CartoonRacer/NightGlow");
            m.name = "CR_NightGlow";
            _lightPoolMat = m;
            return _lightPoolMat;
        }

        /// <summary>Cached emissive <c>SceneryReal</c> material for lamps, neon, lava cracks and crystals.</summary>
        public static Material Glow(Color c, float strength)
        {
            float s = Mathf.Max(0f, strength);
            string key = string.Format("GL|{0:F3}|{1:F3}|{2:F3}|{3:F2}", c.r, c.g, c.b, s);
            Material cached;
            if (GlowCache.TryGetValue(key, out cached) && cached != null)
                return cached;

            Material m = CreateMaterialFromTemplate(SurfaceTemplatePath, RealShaderName);
            m.name = "CR_SceneryReal_Glow";
            if (m.HasProperty(PropBaseColor)) m.SetColor(PropBaseColor, new Color(c.r, c.g, c.b, 1f));
            if (m.HasProperty(PropEmissionColor)) m.SetColor(PropEmissionColor, new Color(c.r * s, c.g * s, c.b * s, 1f));
            if (m.HasProperty(PropRoadMode)) m.SetFloat(PropRoadMode, 0f);
            if (m.HasProperty(PropWorldLayer)) m.SetFloat(PropWorldLayer, 0f);
            GlowCache[key] = m;
            return m;
        }

        /// <summary>Registers all road puddles for the active track (<c>xyz</c> = centre, <c>w</c> = radius in metres).</summary>
        public static void SetPuddles(List<Vector4> all)
        {
            if (all == null || all.Count == 0)
            {
                _ownPuddleCount = 0;
                HidePuddles();
                return;
            }

            int count = all.Count;
            if (_allPuddles.Length < count)
            {
                _allPuddles = new Vector4[count];
                _splashTime = new float[count];
                _splashStrength = new float[count];
            }

            for (int i = 0; i < count; i++)
            {
                _allPuddles[i] = all[i];
                _splashTime[i] = -100f;
                _splashStrength[i] = 0f;
            }
            _allPuddleCount = _ownPuddleCount = count;

            if (Active)
                UpdatePuddles(all[0]);
        }

        // In the menus: no puddles, but the track behind them keeps its own.
        static void HidePuddles()
        {
            _allPuddleCount = 0;
            Shader.SetGlobalFloat(PropPuddleCount, 0f);
        }

        static void ForgetPuddles()
        {
            _puddleOwnerDef = null;
            _ownPuddleCount = 0;
            HidePuddles();
        }

        /// <summary>Sends the 8 nearest puddles to the shader without allocating.</summary>
        public static void UpdatePuddles(Vector3 cameraPos)
        {
            if (!Active || _allPuddleCount <= 0)
            {
                Shader.SetGlobalFloat(PropPuddleCount, 0f);
                return;
            }

            int picked = 0;
            for (int i = 0; i < _allPuddleCount; i++)
            {
                Vector4 p = _allPuddles[i];
                if (p.w <= 0.01f) continue;

                float dx = p.x - cameraPos.x;
                float dz = p.z - cameraPos.z;
                float d2 = dx * dx + dz * dz;

                if (picked < MaxPuddles)
                {
                    int pos = picked++;
                    while (pos > 0 && d2 < NearestDistSq[pos - 1])
                    {
                        NearestDistSq[pos] = NearestDistSq[pos - 1];
                        NearestIdx[pos] = NearestIdx[pos - 1];
                        pos--;
                    }
                    NearestDistSq[pos] = d2;
                    NearestIdx[pos] = i;
                }
                else if (d2 < NearestDistSq[MaxPuddles - 1])
                {
                    int pos = MaxPuddles - 1;
                    while (pos > 0 && d2 < NearestDistSq[pos - 1])
                    {
                        NearestDistSq[pos] = NearestDistSq[pos - 1];
                        NearestIdx[pos] = NearestIdx[pos - 1];
                        pos--;
                    }
                    NearestDistSq[pos] = d2;
                    NearestIdx[pos] = i;
                }
            }

            float now = Time.time;
            for (int j = 0; j < picked; j++)
            {
                int idx = NearestIdx[j];
                ShaderPuddles[j] = _allPuddles[idx];
                float age = Mathf.Clamp(now - _splashTime[idx], 0f, 10f); // phones cannot calculate with big numbers there
                float strength = age < 1.65f ? _splashStrength[idx] : 0f;
                ShaderHits[j] = new Vector4(age, strength, 0f, 0f);
            }
            for (int j = picked; j < MaxPuddles; j++)
            {
                ShaderPuddles[j] = Vector4.zero;
                ShaderHits[j] = Vector4.zero;
            }

            Shader.SetGlobalFloat(PropPuddleCount, picked);
            Shader.SetGlobalVectorArray(PropPuddles, ShaderPuddles);
            Shader.SetGlobalVectorArray(PropPuddleHit, ShaderHits);
        }

        /// <summary>Returns true when <paramref name="worldPos"/> lies inside a registered puddle.</summary>
        public static bool PuddleAt(Vector3 worldPos, out int index, out float depth01)
        {
            index = -1;
            depth01 = 0f;
            if (!Active || _allPuddleCount <= 0)
                return false;

            int bestIndex = -1;
            float bestDepth = 0f;

            for (int i = 0; i < _allPuddleCount; i++)
            {
                Vector4 p = _allPuddles[i];
                float r = p.w;
                if (r <= 0.01f) continue;
                if (Mathf.Abs(worldPos.y - p.y) > 2.5f) continue;

                float dx = worldPos.x - p.x;
                float dz = worldPos.z - p.z;
                float dSq = dx * dx + dz * dz;
                if (dSq >= r * r) continue;

                float depth = Mathf.Clamp01(1f - Mathf.Sqrt(dSq) / r);
                if (depth > bestDepth)
                {
                    bestDepth = depth;
                    bestIndex = i;
                }
            }

            if (bestIndex < 0)
                return false;

            index = bestIndex;
            depth01 = bestDepth;
            return true;
        }

        /// <summary>Triggers an expanding ripple wave on puddle <paramref name="index"/>.</summary>
        public static void SplashPuddle(int index, float strength01)
        {
            if (index < 0 || index >= _allPuddleCount) return;

            float s = Mathf.Clamp01(strength01);
            if (s <= 0.001f) return;

            float now = Time.time;
            float prevAge = now - _splashTime[index];
            if (prevAge >= 0.18f || s > _splashStrength[index] + 0.15f)
            {
                _splashTime[index] = now;
                _splashStrength[index] = s;
            }
        }
    }
}
