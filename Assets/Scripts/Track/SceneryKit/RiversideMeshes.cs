using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Shared river-channel layout for Tigris Riverside so TrackTerrain, EnvironmentDecorator
    /// and SceneryHorizon agree on the exact near bank, water elevation and far riverbank.
    /// </summary>
    public static class RiversideLayout
    {
        public const float RiverWaterY = -1.85f;
        public const float RiverBedY = -4.20f;

        /// <summary>
        /// Z coordinate of the Tigris near (north) riverbank as a function of world X.
        /// Hugs the south embankment straight (-115..+110) just outside Wall_R (Z = -64.75),
        /// then bends gently northeast and northwest clear of the inland old-town lanes.
        /// </summary>
        public static float NearBankZ(float x)
        {
            float eastT = SceneryNoise.SmoothStep(102f, 280f, x);
            float eastWave = Mathf.Sin((x - 105f) * 0.0065f) * SceneryNoise.SmoothStep(180f, 380f, x);
            float westT = 1f - SceneryNoise.SmoothStep(-265f, -112f, x);
            float westWave = Mathf.Sin((x + 115f) * 0.0070f) * (1f - SceneryNoise.SmoothStep(-390f, -185f, x));
            return -67.0f + 22f * eastT + 10f * eastWave + 14f * westT - 8f * westWave;
        }

        public static float RiverWidth(float x)
        {
            return 116f + 10f * Mathf.Sin(x * 0.0080f + 0.5f);
        }

        public static float FarBankZ(float x)
        {
            return NearBankZ(x) - RiverWidth(x);
        }

        /// <summary>True when a roadside point sits along the south Tigris river embankment.</summary>
        public static bool IsEmbankmentZone(float x, float z)
        {
            return x > -145f && x < 212f && z < NearBankZ(x) + 17.5f;
        }
    }

    /// <summary>
    /// Cached procedural vertex-coloured meshes for the Tigris Riverside (old Baghdad) world:
    /// varied 1-3 storey hand-made brick houses (pale cream through honey and ochre to light tan)
    /// with coursing, patches, damp base, decorative brick friezes, dark-wood shanasheel bays,
    /// studded wooden double doors and shuttered shop fronts; multi-wing courtyard compounds;
    /// walled courtyard gaps; 6-arch brick bridge; ringed date palms; gufa &amp; balam boats;
    /// bustling bazaar market clusters; warm stone-paved road &amp; brick kerbs; and water ripples.
    /// All props share the single SceneryLit material except the reflective river water ribbon.
    /// </summary>
    public static class RiversideMeshes
    {
        public struct HouseSpec
        {
            public float Width;
            public float Depth;
            public float Height;
            public int Storeys;
            public int ParapetStyle; // 0 = plain, 1 = stepped, 2 = perforated brick
        }

        public struct CourtyardSpec
        {
            public float Width;
            public float Depth;
            public float MaxHeight;
            public float InnerOffsetX;
            public float InnerOffsetZ;
        }

        // 10 varied 1-3 storey street-facing house modules with diverse heights, widths and parapets.
        public static readonly HouseSpec[] HouseSpecs =
        {
            new HouseSpec { Width =  8.4f, Depth = 7.8f, Height =  4.6f, Storeys = 1, ParapetStyle = 1 }, // 0: 1-storey cream shop house, stepped parapet
            new HouseSpec { Width = 10.2f, Depth = 8.4f, Height =  8.2f, Storeys = 2, ParapetStyle = 2 }, // 1: 2-storey honey shanasheel house, perforated parapet
            new HouseSpec { Width = 11.8f, Depth = 9.0f, Height = 11.4f, Storeys = 3, ParapetStyle = 0 }, // 2: 3-storey buff merchant house w/ 3rd-floor setback terrace
            new HouseSpec { Width =  9.2f, Depth = 8.0f, Height =  7.6f, Storeys = 2, ParapetStyle = 1 }, // 3: 2-storey rich ochre asymmetric shanasheel, stepped parapet
            new HouseSpec { Width =  9.6f, Depth = 8.4f, Height =  5.0f, Storeys = 1, ParapetStyle = 2 }, // 4: 1-storey light-tan + rear rooftop setback room
            new HouseSpec { Width = 12.2f, Depth = 9.0f, Height = 10.8f, Storeys = 3, ParapetStyle = 0 }, // 5: 3-storey pale-cream twin-shanasheel & double shop bays
            new HouseSpec { Width =  8.2f, Depth = 8.2f, Height =  8.8f, Storeys = 2, ParapetStyle = 2 }, // 6: 2-storey narrow sandy-tan townhouse, perforated parapet
            new HouseSpec { Width = 11.0f, Depth = 8.8f, Height = 11.8f, Storeys = 3, ParapetStyle = 1 }, // 7: 3-storey weathered ochre half-width 3rd-floor setback wing
            new HouseSpec { Width =  9.0f, Depth = 7.6f, Height =  4.4f, Storeys = 1, ParapetStyle = 0 }, // 8: 1-storey terracotta-tan double bazaar shop
            new HouseSpec { Width = 10.8f, Depth = 8.6f, Height =  9.2f, Storeys = 2, ParapetStyle = 2 }  // 9: 2-storey sunlit honey grand shanasheel + open shop
        };

        // 6 dense multi-wing courtyard house compounds (U-shaped & hollow-square) for authentic aerial fabric.
        public static readonly CourtyardSpec[] CourtyardSpecs =
        {
            new CourtyardSpec { Width = 24.0f, Depth = 22.0f, MaxHeight = 10.4f, InnerOffsetX =  0.0f, InnerOffsetZ =  0.2f },
            new CourtyardSpec { Width = 26.0f, Depth = 21.0f, MaxHeight = 11.2f, InnerOffsetX = -0.8f, InnerOffsetZ = -0.4f },
            new CourtyardSpec { Width = 22.0f, Depth = 22.0f, MaxHeight =  8.8f, InnerOffsetX =  0.5f, InnerOffsetZ =  0.5f },
            new CourtyardSpec { Width = 25.0f, Depth = 23.0f, MaxHeight = 10.8f, InnerOffsetX = -0.4f, InnerOffsetZ =  0.8f },
            new CourtyardSpec { Width = 23.0f, Depth = 20.0f, MaxHeight =  9.6f, InnerOffsetX =  0.6f, InnerOffsetZ = -0.5f },
            new CourtyardSpec { Width = 26.5f, Depth = 23.5f, MaxHeight = 11.4f, InnerOffsetX =  0.0f, InnerOffsetZ =  0.0f }
        };

        public const float CourtyardGapWidth = 6.6f;
        public const float BridgeSpan = 126f;
        public const float BridgeDeckWidth = 9.2f;
        public static readonly float[] BridgePierLocalZs = { -60f, -40f, -20f, 0f, 20f, 40f, 60f };

        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();
        static SceneryMeshBuilder _activeDetail;

        static Mesh GetOrCreateDetail(string key, Func<Mesh> ensureMain)
        {
            if (!SceneryMeshBuilder.BakeSurfaces) return null;
            string detailKey = key + "_Detail_R";
            Mesh mesh;
            if (Cache.TryGetValue(detailKey, out mesh) && mesh != null)
                return mesh;
            ensureMain();
            Cache.TryGetValue(detailKey, out mesh);
            return mesh;
        }

        static Mesh FinishSplitMeshes(string baseKey, SceneryMeshBuilder mainBuilder, SceneryMeshBuilder detailBuilder)
        {
            if (detailBuilder != null)
            {
                string detailKey = baseKey + "_Detail_R";
                Mesh dm = detailBuilder.TriangleCount > 0 ? detailBuilder.ToMesh("Riverside_" + detailKey) : null;
                Cache[detailKey] = dm;
            }
            return mainBuilder.ToMesh(baseKey);
        }

        // ---- Old Baghdad hand-made brick palette: pale cream -> honey -> ochre -> light tan ----
        static readonly Color[] FacadePalette =
        {
            new Color(0.915f, 0.855f, 0.720f), // 0: pale sun-washed cream limewash
            new Color(0.865f, 0.725f, 0.460f), // 1: classic golden honey brick
            new Color(0.885f, 0.790f, 0.600f), // 2: warm cream-buff brick
            new Color(0.795f, 0.610f, 0.365f), // 3: rich weathered ochre brick
            new Color(0.760f, 0.575f, 0.385f), // 4: toasted light tan brick
            new Color(0.905f, 0.835f, 0.680f), // 5: chalky pale plaster-over-brick
            new Color(0.825f, 0.690f, 0.505f), // 6: warm sandy tan brick
            new Color(0.745f, 0.575f, 0.360f), // 7: aged deep ochre-tan brick
            new Color(0.785f, 0.585f, 0.405f), // 8: warm baked terracotta-tan brick
            new Color(0.855f, 0.745f, 0.505f)  // 9: sunlit honey-straw brick
        };

        static readonly Color BrickSunA   = new Color(0.870f, 0.735f, 0.480f);
        static readonly Color BrickSunB   = new Color(0.815f, 0.665f, 0.415f);
        static readonly Color BrickPale   = new Color(0.925f, 0.845f, 0.675f); // pale cream capstone & plaster
        static readonly Color BrickWarm   = new Color(0.760f, 0.585f, 0.365f);
        static readonly Color BrickDark   = new Color(0.605f, 0.455f, 0.285f); // darker weathered brick patch
        static readonly Color BrickMortar = new Color(0.625f, 0.490f, 0.315f); // brick course seam tint
        static readonly Color DampBaseCol = new Color(0.470f, 0.380f, 0.255f); // damp & splash weathering band
        static readonly Color PlasterCol  = new Color(0.920f, 0.865f, 0.745f); // lime-plaster patch
        static readonly Color RoofDeckCol = new Color(0.765f, 0.660f, 0.485f); // packed clay roof terrace
        static readonly Color CourtyardFloorCol = new Color(0.820f, 0.735f, 0.565f);

        static readonly Color WoodDark    = new Color(0.240f, 0.140f, 0.085f); // dark carved shanasheel teak
        static readonly Color WoodMid     = new Color(0.360f, 0.215f, 0.125f); // warm walnut timber
        static readonly Color WoodLight   = new Color(0.485f, 0.315f, 0.185f); // sunlit carved wood edge
        static readonly Color ShutterTeal = new Color(0.240f, 0.465f, 0.470f); // weathered turquoise-teal wood shutter
        static readonly Color ShutterOlive = new Color(0.345f, 0.455f, 0.305f); // olive painted wooden shutter
        static readonly Color ShutterCedar = new Color(0.510f, 0.315f, 0.175f); // warm cedar wooden shutter
        static readonly Color MetalLight  = new Color(0.585f, 0.610f, 0.630f); // rolled steel shutter highlight
        static readonly Color MetalDark   = new Color(0.365f, 0.390f, 0.415f); // rolled steel shutter shadow
        static readonly Color TankLight   = new Color(0.740f, 0.765f, 0.775f); // galvanized rooftop water tank
        static readonly Color TankShadow  = new Color(0.515f, 0.545f, 0.565f);

        static readonly Color RecessDark  = new Color(0.125f, 0.090f, 0.068f); // shadowed doorway/window interior
        static readonly Color RecessWarm  = new Color(0.230f, 0.160f, 0.102f); // warm shadowed interior window
        static readonly Color IronDark    = new Color(0.175f, 0.175f, 0.180f); // wrought-iron grilles & lamps
        static readonly Color BrassSun    = new Color(0.895f, 0.700f, 0.250f); // gleaming brass studs/samovar/trays
        static readonly Color BrassDark   = new Color(0.565f, 0.400f, 0.130f);

        static readonly Color PalmBarkSun = new Color(0.565f, 0.430f, 0.275f);
        static readonly Color PalmBarkShd = new Color(0.315f, 0.225f, 0.140f);
        static readonly Color PalmLeafDk  = new Color(0.195f, 0.405f, 0.165f);
        static readonly Color PalmLeafMid = new Color(0.275f, 0.515f, 0.205f);
        static readonly Color PalmLeafSun = new Color(0.395f, 0.635f, 0.255f);
        static readonly Color DateOrange  = new Color(0.915f, 0.525f, 0.115f);
        static readonly Color DateDark    = new Color(0.640f, 0.310f, 0.065f);
        static readonly Color FringeCream = new Color(0.935f, 0.890f, 0.775f);

        static readonly Color[] AwningMain =
        {
            new Color(0.790f, 0.245f, 0.185f), // warm crimson-terracotta
            new Color(0.865f, 0.555f, 0.155f), // warm saffron-ochre
            new Color(0.765f, 0.335f, 0.165f)  // burnt spice-rust
        };
        static readonly Color[] AwningAlt =
        {
            new Color(0.940f, 0.885f, 0.760f), // sun-bleached cream
            new Color(0.950f, 0.900f, 0.780f), // warm linen
            new Color(0.915f, 0.855f, 0.720f)  // woven cream
        };
        static readonly Color[] AwningTrim =
        {
            new Color(0.840f, 0.560f, 0.175f), // golden ochre accent
            new Color(0.745f, 0.260f, 0.180f), // terracotta accent
            new Color(0.205f, 0.485f, 0.465f)  // muted Tigris teal accent
        };

        public static void ClearCache()
        {
            Cache.Clear();
        }

        static Mesh GetOrCreate(string key, Func<Mesh> builder)
        {
            string cacheKey = SceneryMeshBuilder.BakeSurfaces ? (key + "_R") : key;
            Mesh mesh;
            if (Cache.TryGetValue(cacheKey, out mesh) && mesh != null)
                return mesh;

            mesh = builder();
            if (mesh != null)
            {
                mesh.name = "Riverside_" + cacheKey;
                Cache[cacheKey] = mesh;
            }
            return mesh;
        }

        static void SetSurf(SceneryMeshBuilder b, int surface, float tint = 0.55f, bool turn = false, float shade = 0f)
        {
            b.Surface = surface;
            b.SurfaceTint = tint;
            b.SurfaceTurn = turn;
            b.SurfaceShade = shade;
        }

        /// <summary>Pulls saturation down ~35% and darkens slightly in real mode so props never look candy-bright.</summary>
        static Color RealMute(Color c, float satKeep = 0.65f, float valMul = 0.88f)
        {
            if (!SceneryMeshBuilder.BakeSurfaces) return c;
            float luma = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
            return new Color(
                Mathf.Clamp01(Mathf.Lerp(luma, c.r, satKeep) * valMul),
                Mathf.Clamp01(Mathf.Lerp(luma, c.g, satKeep) * valMul),
                Mathf.Clamp01(Mathf.Lerp(luma, c.b, satKeep) * valMul),
                c.a);
        }

        /// <summary>Weathered cedar tones (#7a5636 mid, sun-bleached lower edge) in real mode; original dark wood when unbaked.</summary>
        static void RealWoodColors(out Color dark, out Color mid, out Color lit, out Color bleach)
        {
            if (!SceneryMeshBuilder.BakeSurfaces)
            {
                dark = WoodDark;
                mid = WoodMid;
                lit = WoodLight;
                bleach = WoodLight;
                return;
            }
            dark   = new Color(0.41f, 0.29f, 0.18f);
            mid    = new Color(0.54f, 0.39f, 0.25f); // reads right near #7a5636 weathered cedar
            lit    = new Color(0.65f, 0.50f, 0.35f);
            bleach = new Color(0.72f, 0.60f, 0.45f); // sun-bleached weathered cedar edge
        }

        static Color WithFoliageAlpha(Color c, float sway01)
        {
            float a = Mathf.Clamp(0.90f - 0.82f * Mathf.Clamp01(sway01), 0.08f, 0.90f);
            return new Color(c.r, c.g, c.b, a);
        }

        static void GetHouseWallSurfaces(int paletteIdx, out int groundSurf, out int upperSurf)
        {
            switch (Mod(paletteIdx, 10))
            {
                case 0: // 0: pale sun-washed cream limewash
                    groundSurf = RealLook.WornPlaster;
                    upperSurf = RealLook.WornPlaster;
                    break;
                case 2: // 2: warm cream-buff brick
                    groundSurf = RealLook.PaleBrick;
                    upperSurf = RealLook.PaleBrick;
                    break;
                case 4: // 4: toasted light-tan plastered house + rear penthouse
                    groundSurf = RealLook.WornPlaster;
                    upperSurf = RealLook.Plaster;
                    break;
                case 5: // 5: chalky pale plaster-over-brick
                    groundSurf = RealLook.WornPlaster;
                    upperSurf = RealLook.Plaster;
                    break;
                case 6: // 6: warm sandy-tan plastered townhouse
                    groundSurf = RealLook.WornPlaster;
                    upperSurf = RealLook.Plaster;
                    break;
                case 7: // 7: aged deep ochre-tan brick
                case 8: // 8: warm baked terracotta-tan brick
                    groundSurf = RealLook.RedBrick;
                    upperSurf = RealLook.RedBrick;
                    break;
                default: // 1, 3, 9: honey and ochre brick
                    groundSurf = RealLook.YellowBrick;
                    upperSurf = RealLook.YellowBrick;
                    break;
            }
        }

        static int Mod(int v, int m) => ((v % m) + m) % m;

        // =====================================================================================
        //  PUBLIC ACCESSORS
        // =====================================================================================

        public static Mesh BaghdadiHouse(int variant)
        {
            int v = Mod(variant, HouseSpecs.Length);
            return GetOrCreate("BaghdadiHouse_" + v, () => BuildBaghdadiHouse(v));
        }

        public static Mesh BaghdadiHouseDetail(int variant)
        {
            int v = Mod(variant, HouseSpecs.Length);
            return GetOrCreateDetail("BaghdadiHouse_" + v, () => BaghdadiHouse(v));
        }

        public static Mesh CourtyardWallGap(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("CourtyardWallGap_" + v, () => BuildCourtyardWallGap(v));
        }

        public static Mesh CourtyardBlock(int variant)
        {
            int v = Mod(variant, CourtyardSpecs.Length);
            return GetOrCreate("CourtyardBlock_" + v, () => BuildCourtyardBlock(v));
        }

        public static Mesh CourtyardBlockDetail(int variant)
        {
            int v = Mod(variant, CourtyardSpecs.Length);
            return GetOrCreateDetail("CourtyardBlock_" + v, () => CourtyardBlock(v));
        }

        public static Mesh SimpleTownHouse(int variant)
        {
            int v = Mod(variant, 6);
            return GetOrCreate("SimpleTownHouse_" + v, () => BuildSimpleTownHouse(v));
        }

        public static Mesh SimpleTownHouseDetail(int variant)
        {
            int v = Mod(variant, 6);
            return GetOrCreateDetail("SimpleTownHouse_" + v, () => SimpleTownHouse(v));
        }

        public static Mesh ArchedBridge()
        {
            return GetOrCreate("ArchedBridge", BuildArchedBridge);
        }

        public static Mesh DatePalm(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("DatePalm_" + v, () => BuildDatePalm(v));
        }

        public static Mesh DatePalmFar(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("DatePalmFar_" + v, () => BuildRealDatePalm(v, farLod: true));
        }

        public static Mesh GufaBoat(int variant)
        {
            int v = Mod(variant, 4);
            return GetOrCreate("GufaBoat_" + v, () => BuildGufaBoat(v));
        }

        public static Mesh BalamCanoe(int variant)
        {
            int v = Mod(variant, 2);
            return GetOrCreate("BalamCanoe_" + v, () => BuildBalamCanoe(v));
        }

        public static Mesh MarketStall(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("MarketStall_" + v, () => BuildMarketStall(v));
        }

        public static Mesh MarketStallDetail(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreateDetail("MarketStall_" + v, () => MarketStall(v));
        }

        public static Mesh TeaStall(int variant)
        {
            int v = Mod(variant, 2);
            return GetOrCreate("TeaStall_" + v, () => BuildTeaStall(v));
        }

        public static Mesh TeaStallDetail(int variant)
        {
            int v = Mod(variant, 2);
            return GetOrCreateDetail("TeaStall_" + v, () => TeaStall(v));
        }

        public static Mesh CarpetRack(int variant)
        {
            int v = Mod(variant, 2);
            return GetOrCreate("CarpetRack_" + v, () => BuildCarpetDisplay(v));
        }

        public static Mesh CarpetRackDetail(int variant)
        {
            int v = Mod(variant, 2);
            return GetOrCreateDetail("CarpetRack_" + v, () => CarpetRack(v));
        }

        public static Mesh FruitCrateCluster(int variant)
        {
            int v = Mod(variant, 3);
            return GetOrCreate("FruitCrateCluster_" + v, () => BuildFruitCrateCluster(v));
        }

        public static Mesh WoodenCart(int variant)
        {
            int v = Mod(variant, 2);
            return GetOrCreate("WoodenCart_" + v, () => BuildWoodenCart(v));
        }

        public static Mesh WoodenCartDetail(int variant)
        {
            int v = Mod(variant, 2);
            return GetOrCreateDetail("WoodenCart_" + v, () => WoodenCart(v));
        }

        public static Mesh PottedPlantCluster(int variant)
        {
            int v = Mod(variant, 2);
            return GetOrCreate("PottedPlantCluster_" + v, () => BuildPottedPlantCluster(v));
        }

        public static Mesh StreetLamp(int variant)
        {
            int v = Mod(variant, 2);
            return GetOrCreate("StreetLamp_" + v, () => BuildStreetLamp(v));
        }

        public static Mesh HangingLanterns(int variant)
        {
            int v = Mod(variant, 2);
            return GetOrCreate("HangingLanterns_" + v, () => BuildHangingLanterns(v));
        }

        // =====================================================================================
        //  0. RIVER WATER SURFACE, EMBANKMENT SHALLOWS & BOAT/PIER RIPPLES, STONE ROAD & KERBS
        // =====================================================================================

        /// <summary>
        /// Subdivided river water surface ribbon spanning the entire world length along the Tigris,
        /// tucked slightly under both riverbanks so no gap appears along curves.
        /// </summary>
        public static Mesh BuildRiverSurfaceMesh(float xMin, float xMax)
        {
            bool real = SceneryMeshBuilder.BakeSurfaces;
            int lenSegs = real ? 84 : 76;
            int widthSegs = real ? 10 : 4;
            int cols = lenSegs + 1;
            int rows = widthSegs + 1;
            int vCount = cols * rows;

            var verts = new Vector3[vCount];
            var norms = new Vector3[vCount];
            var uvs = new Vector2[vCount];
            var colors = real ? new Color[vCount] : null;
            var tris = new int[lenSegs * widthSegs * 6];

            for (int ix = 0; ix < cols; ix++)
            {
                float u = ix / (float)lenSegs;
                float x = Mathf.Lerp(xMin, xMax, u);
                float zNear = RiversideLayout.NearBankZ(x) + 3.8f;
                float zFar = RiversideLayout.FarBankZ(x) - 4.2f;
                float riverW = Mathf.Max(10f, Mathf.Abs(zNear - zFar));

                for (int iz = 0; iz < rows; iz++)
                {
                    float v = iz / (float)widthSegs;
                    float z = Mathf.Lerp(zNear, zFar, v);
                    int idx = ix * rows + iz;

                    verts[idx] = new Vector3(x, RiversideLayout.RiverWaterY, z);
                    if (real)
                    {
                        norms[idx] = Vector3.up;
                        float bankDist = Mathf.Min(v, 1f - v) * riverW;
                        float swirl = (SceneryNoise.Fbm2D(x * 0.015f, z * 0.030f, 2, 71) - 0.5f) * 0.16f;
                        float depth = Mathf.Clamp01(SceneryNoise.SmoothStep(1.4f, 14.5f, bankDist) + swirl * SceneryNoise.SmoothStep(0.5f, 5.0f, bankDist));
                        // R = depth (0 shallow #7c7a58 -> 1 deep #5b6046), G = near-zero bank foam,
                        // B = accent mask compensating CRWater's deep teal tint (eases on last far-bank strip
                        // so only the far edge opens slightly paler sky mirror), A = 0 calm river (no ocean waves).
                        float foam = (1f - SceneryNoise.SmoothStep(0.0f, 1.3f, bankDist)) * 0.14f;
                        float farPale = SceneryNoise.SmoothStep(0.76f, 0.98f, v);
                        float accentB = depth * Mathf.Lerp(0.72f, 0.24f, farPale);
                        colors[idx] = new Color(depth, foam, accentB, 0f);
                    }
                    else
                    {
                        float nx = Mathf.Sin(x * 0.11f + z * 0.08f) * 0.018f;
                        float nz = Mathf.Cos(x * 0.09f - z * 0.13f) * 0.018f;
                        norms[idx] = new Vector3(nx, 1f, nz).normalized;
                    }
                    uvs[idx] = new Vector2(u * 24f, v * 4f);
                }
            }

            int t = 0;
            for (int ix = 0; ix < lenSegs; ix++)
            {
                for (int iz = 0; iz < widthSegs; iz++)
                {
                    int p00 = ix * rows + iz;
                    int p01 = p00 + 1;
                    int p10 = (ix + 1) * rows + iz;
                    int p11 = p10 + 1;

                    tris[t++] = p00; tris[t++] = p10; tris[t++] = p11;
                    tris[t++] = p00; tris[t++] = p11; tris[t++] = p01;
                }
            }

            var mesh = new Mesh { name = real ? "TigrisRiverSurface_R" : "TigrisRiverSurface" };
            mesh.indexFormat = vCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            if (colors != null)
                mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Decorative meshes slightly above the Tigris water plane: a subtle lighter sunlit aqua band
        /// hugging the stone embankment and stairs, plus delicate ripple &amp; foam patches around all
        /// bridge piers, gufa boats and balam canoes.
        /// </summary>
        public static Mesh BuildWaterDetailsMesh(float xMin, float xMax, float[] stepXs,
                                                 Vector3[] pierWorldPositions, Vector3 bridgeFlowDir,
                                                 Vector4[] gufaPosRadius, Vector4[] balamPosYaw)
        {
            var b = new SceneryMeshBuilder();
            if (SceneryMeshBuilder.BakeSurfaces)
                return b.ToMesh("RiversideWaterDetails");
            float yBand = RiversideLayout.RiverWaterY + 0.022f;
            float yFoam = RiversideLayout.RiverWaterY + 0.030f;

            // Subtle sunlit Tigris shallow-edge & soft foam tints (restrained, natural against teal water).
            Color edgeLight  = new Color(0.455f, 0.675f, 0.665f); // pale sunlit aqua along embankment
            Color edgeFade   = new Color(0.245f, 0.515f, 0.545f); // deeper river-teal transition
            Color foamSoft   = new Color(0.750f, 0.855f, 0.835f); // subtle white-aqua ripple highlight
            Color rippleAqua = new Color(0.520f, 0.725f, 0.715f);

            // 1. Subtle lighter water band where the river meets the near embankment masonry.
            const int bankSegs = 88;
            float bxMin = Mathf.Max(xMin, -220f);
            float bxMax = Mathf.Min(xMax, 310f);
            for (int i = 0; i < bankSegs; i++)
            {
                float u0 = i / (float)bankSegs;
                float u1 = (i + 1) / (float)bankSegs;
                float x0 = Mathf.Lerp(bxMin, bxMax, u0);
                float x1 = Mathf.Lerp(bxMin, bxMax, u1);

                // Near quay face sits near NearBankZ(x) + 0.25 .. -0.35; run the lighter band right out from it.
                float zIn0 = RiversideLayout.NearBankZ(x0) + 1.15f;
                float zIn1 = RiversideLayout.NearBankZ(x1) + 1.15f;
                float w0 = 2.05f + 0.72f * Mathf.Sin(x0 * 0.075f) + 0.35f * Mathf.Cos(x0 * 0.19f);
                float w1 = 2.05f + 0.72f * Mathf.Sin(x1 * 0.075f) + 0.35f * Mathf.Cos(x1 * 0.19f);
                float zOut0 = zIn0 - w0;
                float zOut1 = zIn1 - w1;

                // +Y upward winding: a=(x0,zOut0), b=(x0,zIn0), c=(x1,zIn1), d=(x1,zOut1)
                // b-a = +Z, c-a = +X+Z => Cross(+Z, +X+Z) = +Y!
                b.AddFlatQuad(
                    new Vector3(x0, yBand, zOut0),
                    new Vector3(x0, yBand, zIn0),
                    new Vector3(x1, yBand, zIn1),
                    new Vector3(x1, yBand, zOut1),
                    edgeFade, edgeLight, edgeLight, edgeFade);

                // Broken delicate lap-foam streaks right along the masonry edge & mid-band.
                if ((i % 2) == 0)
                {
                    float fx0 = Mathf.Lerp(x0, x1, 0.12f);
                    float fx1 = Mathf.Lerp(x0, x1, 0.86f);
                    float fz0 = RiversideLayout.NearBankZ(fx0) - 0.18f - (i % 3) * 0.22f;
                    float fz1 = RiversideLayout.NearBankZ(fx1) - 0.18f - (i % 3) * 0.22f;
                    AddWaterStreak(b, new Vector3(fx0, yFoam, fz0), new Vector3(fx1, yFoam, fz1),
                        0.16f, foamSoft, edgeLight);
                }
            }

            // Extra gentle shallow-lap streaks around the 4 brick embankment staircases.
            if (stepXs != null)
            {
                for (int s = 0; s < stepXs.Length; s++)
                {
                    float sx = stepXs[s];
                    float sz = RiversideLayout.NearBankZ(sx) - 3.6f;
                    AddWaterStreak(b, new Vector3(sx - 3.2f, yFoam, sz), new Vector3(sx + 3.2f, yFoam, sz - 0.15f),
                        0.22f, foamSoft, rippleAqua);
                    AddWaterStreak(b, new Vector3(sx - 2.3f, yFoam, sz - 0.95f), new Vector3(sx + 2.5f, yFoam, sz - 0.85f),
                        0.14f, rippleAqua, edgeFade);
                }
            }

            // 2. Ripple & foam wake collars around all bridge piers (chevron wakes streaming with current).
            Vector3 flow = new Vector3(bridgeFlowDir.x, 0f, bridgeFlowDir.z);
            if (flow.sqrMagnitude < 0.001f) flow = Vector3.right;
            flow.Normalize();
            Vector3 across = Vector3.Cross(Vector3.up, flow).normalized;

            if (pierWorldPositions != null)
            {
                // Wrap ripples only around the intermediate piers standing in the river (skip bank abutments 0 and last).
                for (int p = 1; p < pierWorldPositions.Length - 1; p++)
                {
                    Vector3 pc = new Vector3(pierWorldPositions[p].x, yFoam, pierWorldPositions[p].z);
                    // Tight foam collar hugging the pier cutwaters & flanks (broken into natural arcs).
                    AddRippleArc(b, pc, rx: 7.4f, rz: 2.35f, flow, across, startDeg: -58f, endDeg: 58f, width: 0.34f, segs: 5, foamSoft, rippleAqua);
                    AddRippleArc(b, pc, rx: 7.4f, rz: 2.35f, flow, across, startDeg: 122f, endDeg: 238f, width: 0.30f, segs: 5, foamSoft, rippleAqua);
                    // Outer wider current ripple ring + downstream V-wake streaks.
                    AddRippleArc(b, pc, rx: 8.6f, rz: 3.15f, flow, across, startDeg: -45f, endDeg: 45f, width: 0.18f, segs: 4, rippleAqua, edgeFade);
                    AddRippleArc(b, pc, rx: 8.6f, rz: 3.15f, flow, across, startDeg: 135f, endDeg: 225f, width: 0.18f, segs: 4, rippleAqua, edgeFade);

                    Vector3 tailBase = pc + flow * 6.8f;
                    AddWaterStreak(b, tailBase + across * 1.4f, tailBase + flow * 5.2f + across * 2.5f, 0.22f, rippleAqua, edgeFade);
                    AddWaterStreak(b, tailBase - across * 1.4f, tailBase + flow * 5.2f - across * 2.5f, 0.22f, rippleAqua, edgeFade);
                }
            }

            // 3. Concentric circular ripples around every round gufa boat.
            if (gufaPosRadius != null)
            {
                for (int g = 0; g < gufaPosRadius.Length; g++)
                {
                    Vector4 gp = gufaPosRadius[g];
                    Vector3 center = new Vector3(gp.x, yFoam, gp.z);
                    float r = gp.w;
                    float phase = (g * 47f) % 360f;
                    // Inner sunlit foam-ripple arc hugging the circular wicker hull.
                    AddRippleArc(b, center, r + 0.32f, r + 0.28f, Vector3.right, Vector3.forward,
                        phase, phase + 250f, width: 0.16f, segs: 8, foamSoft, rippleAqua);
                    // Outer broken ripple ring.
                    AddRippleArc(b, center, r + 0.88f, r + 0.78f, Vector3.right, Vector3.forward,
                        phase + 40f, phase + 175f, width: 0.11f, segs: 5, rippleAqua, edgeFade);
                    AddRippleArc(b, center, r + 0.88f, r + 0.78f, Vector3.right, Vector3.forward,
                        phase + 225f, phase + 335f, width: 0.11f, segs: 4, rippleAqua, edgeFade);
                }
            }

            // 4. Sleek bow & stern current ripples around every slim balam canoe.
            if (balamPosYaw != null)
            {
                for (int k = 0; k < balamPosYaw.Length; k++)
                {
                    Vector4 bp = balamPosYaw[k];
                    Vector3 center = new Vector3(bp.x, yFoam, bp.z);
                    float rad = bp.w * Mathf.Deg2Rad;
                    Vector3 fwd = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
                    Vector3 side = Vector3.Cross(Vector3.up, fwd).normalized;

                    // Sleek V-wake from both pointed ends + side hull ripple lines.
                    AddWaterStreak(b, center + fwd * 3.5f, center + fwd * 0.6f + side * 1.15f, 0.14f, foamSoft, rippleAqua);
                    AddWaterStreak(b, center + fwd * 3.5f, center + fwd * 0.6f - side * 1.15f, 0.14f, foamSoft, rippleAqua);
                    AddWaterStreak(b, center - fwd * 3.5f, center - fwd * 5.8f + side * 0.85f, 0.12f, rippleAqua, edgeFade);
                    AddWaterStreak(b, center - fwd * 3.5f, center - fwd * 5.8f - side * 0.85f, 0.12f, rippleAqua, edgeFade);
                }
            }

            return b.ToMesh("RiversideWaterDetails");
        }

        static void AddWaterStreak(SceneryMeshBuilder b, Vector3 a, Vector3 end, float halfW, Color colCore, Color colTip)
        {
            Vector3 d = end - a;
            d.y = 0f;
            float len = d.magnitude;
            if (len < 0.05f) return;
            Vector3 fwd = d / len;
            Vector3 r = Vector3.Cross(Vector3.up, fwd).normalized; // Cross(fwd, r) = +Y
            Vector3 mid = (a + end) * 0.5f;

            Vector3 mL = mid - r * halfW;
            Vector3 mR = mid + r * halfW;
            // Two elongated diamond triangles facing +Y:
            // Cross(mR - a, mL - a) => Wait: let's verify! mR - a = +fwd*L/2 + r*w, mL - a = +fwd*L/2 - r*w
            // Cross(fwd + r, fwd - r) = -2 * Cross(fwd, r) = -2 * up! So flip to (a, mL, mR) => Cross(fwd-r, fwd+r) = +2*up!
            b.AddFlatTriangle(a, mL, mR, colTip, colCore, colCore);
            b.AddFlatTriangle(end, mR, mL, colTip, colCore, colCore);
        }

        static void AddRippleArc(SceneryMeshBuilder b, Vector3 center, float rx, float rz,
                                 Vector3 axisX, Vector3 axisZ, float startDeg, float endDeg,
                                 float width, int segs, Color colInner, Color colOuter)
        {
            float halfW = width * 0.5f;
            // Ensure (axisX, axisZ) forms a right-handed +Y frame: Cross(axisZ, axisX) = +Y?
            // Check: if axisX = +X, axisZ = +Z, Cross(+Z, +X) = +Y.
            // If Cross(axisZ, axisX).y < 0, negate axisZ so winding is always +Y upward!
            Vector3 ax = axisX;
            Vector3 az = Vector3.Cross(axisZ, axisX).y >= 0f ? axisZ : -axisZ;

            for (int i = 0; i < segs; i++)
            {
                float t0 = i / (float)segs;
                float t1 = (i + 1) / (float)segs;
                float a0 = Mathf.Lerp(startDeg, endDeg, t0) * Mathf.Deg2Rad;
                float a1 = Mathf.Lerp(startDeg, endDeg, t1) * Mathf.Deg2Rad;

                // Taper width gently to pointed ends of each arc.
                float w0 = halfW * Mathf.Sin(Mathf.Clamp01(t0) * Mathf.PI);
                float w1 = halfW * Mathf.Sin(Mathf.Clamp01(t1) * Mathf.PI);
                w0 = Mathf.Max(w0, halfW * 0.18f);
                w1 = Mathf.Max(w1, halfW * 0.18f);

                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);

                Vector3 p0 = center + ax * (c0 * rx) + az * (s0 * rz);
                Vector3 p1 = center + ax * (c1 * rx) + az * (s1 * rz);
                Vector3 n0 = (ax * c0 + az * s0).normalized;
                Vector3 n1 = (ax * c1 + az * s1).normalized;

                Vector3 in0  = p0 - n0 * w0;
                Vector3 out0 = p0 + n0 * w0;
                Vector3 in1  = p1 - n1 * w1;
                Vector3 out1 = p1 + n1 * w1;

                // At a=0: in1-in0 = +az, out1-in0 = +az + ax => Cross(+az, +ax) = +Y!
                b.AddFlatQuad(in0, in1, out1, out0, colInner, colInner, colOuter, colOuter);
            }
        }

        /// <summary>
        /// Warm grey-beige running-bond stone paving matching the exact road edges extracted from
        /// TrackBuilder's Road mesh, with darker mortar joint lines baked into vertex colours.
        /// </summary>
        public static Mesh BuildStoneRoadMesh(Vector3[] roadLeft, Vector3[] roadRight, int seed)
        {
            var b = new SceneryMeshBuilder();
            int n = roadLeft.Length;
            if (n < 4 || roadRight.Length != n) return b.ToMesh("RiversideStoneRoad");

            // Warm grey-beige Baghdad stone paving tints + darker warm-stone mortar joints.
            Color stoneBase   = new Color(0.675f, 0.618f, 0.515f); // warm grey-beige paving stone
            Color stoneLight  = new Color(0.745f, 0.688f, 0.580f); // sunlit limestone block
            Color stoneWarm   = new Color(0.640f, 0.572f, 0.465f); // warm sandy-beige block
            Color stoneCool   = new Color(0.610f, 0.570f, 0.495f); // cool grey-stone block
            Color edgeDust    = new Color(0.755f, 0.675f, 0.525f); // dusty sandy kerbside wash
            Color jointDark   = new Color(0.455f, 0.405f, 0.330f); // crisp darker stone joint line
            Color jointEdge   = new Color(0.515f, 0.455f, 0.365f);

            // Group every 2 waypoints (~6.0 m) into 3 crisp 2.0 m running-bond paving courses.
            // Each course = 1 narrow dark transverse joint strip (2 tris) + 4 staggered stones with
            // 3 narrow dark longitudinal joints (14 tris) => 16 tris/course (~9,700 tris for full 1.2 km lap!).
            const int wpStep = 2;
            const int subRows = 3;
            const int stonesAcross = 4;
            const float jointFracLong = 0.068f;  // ~0.14 m dark transverse mortar line
            const float jointFracLat = 0.0095f;  // ~0.15 m dark longitudinal joint line

            int rowCounter = 0;
            for (int i = 0; i < n; i += wpStep)
            {
                int iNext = (i + wpStep < n) ? (i + wpStep) : 0;
                Vector3 lStart = roadLeft[i];
                Vector3 rStart = roadRight[i];
                Vector3 lEnd = roadLeft[iNext];
                Vector3 rEnd = roadRight[iNext];

                // Handle wrap-around cleanly when n isn't divisible by wpStep.
                int subCount = (i + wpStep <= n) ? subRows : Mathf.Max(1, Mathf.RoundToInt(subRows * (n - i) / (float)wpStep));

                for (int sr = 0; sr < subCount; sr++)
                {
                    float u0 = sr / (float)subCount;
                    float uJoint = Mathf.Lerp(u0, (sr + 1) / (float)subCount, jointFracLong);
                    float u1 = (sr + 1) / (float)subCount;

                    Vector3 l0 = Vector3.Lerp(lStart, lEnd, u0);
                    Vector3 r0 = Vector3.Lerp(rStart, rEnd, u0);
                    Vector3 lJ = Vector3.Lerp(lStart, lEnd, uJoint);
                    Vector3 rJ = Vector3.Lerp(rStart, rEnd, uJoint);
                    Vector3 l1 = Vector3.Lerp(lStart, lEnd, u1);
                    Vector3 r1 = Vector3.Lerp(rStart, rEnd, u1);

                    // Slight 2 mm lift above Road Y (Road renderer is hidden; still below EdgeLine at +0.06).
                    l0.y += 0.002f; r0.y += 0.002f;
                    lJ.y += 0.002f; rJ.y += 0.002f;
                    l1.y += 0.002f; r1.y += 0.002f;

                    // 1. Continuous narrow darker transverse joint line across the road (+Y upward winding).
                    b.AddFlatQuad(l0, lJ, rJ, r0, jointEdge, jointEdge, jointDark, jointDark);

                    // 2. Staggered half-stone running-bond paving blocks separated by narrow dark longitudinal joints.
                    bool staggered = (rowCounter & 1) == 1;
                    float prevV = 0f;
                    for (int s = 0; s < stonesAcross; s++)
                    {
                        float nextBoundary = (s == stonesAcross - 1)
                            ? 1f
                            : (staggered ? ((s + 0.5f) / stonesAcross) : ((s + 1f) / stonesAcross));
                        float stoneEnd = (s == stonesAcross - 1) ? 1f : (nextBoundary - jointFracLat);

                        float hCol = SceneryNoise.Hash(rowCounter * 13 + s, s * 29 + rowCounter, seed);
                        Color sc = hCol < 0.25f ? stoneLight
                            : (hCol < 0.52f ? stoneBase : (hCol < 0.78f ? stoneWarm : stoneCool));

                        // Warm sandy dust blends gently along the outer gutter edges.
                        Color cL = (s == 0) ? Color.Lerp(sc, edgeDust, 0.42f) : sc;
                        Color cR = (s == stonesAcross - 1) ? Color.Lerp(sc, edgeDust, 0.42f) : sc;
                        // Subtle longitudinal shading variation per stone so blocks catch sun individually.
                        Color cL1 = Color.Lerp(cL, stoneLight, (SceneryNoise.Hash(rowCounter, s, seed + 7) - 0.5f) * 0.12f);
                        Color cR1 = Color.Lerp(cR, stoneLight, (SceneryNoise.Hash(rowCounter, s + 3, seed + 11) - 0.5f) * 0.12f);

                        Vector3 sL0 = Vector3.Lerp(lJ, rJ, prevV);
                        Vector3 sR0 = Vector3.Lerp(lJ, rJ, stoneEnd);
                        Vector3 sL1 = Vector3.Lerp(l1, r1, prevV);
                        Vector3 sR1 = Vector3.Lerp(l1, r1, stoneEnd);
                        b.AddFlatQuad(sL0, sL1, sR1, sR0, cL, cL1, cR1, cR);

                        if (s < stonesAcross - 1)
                        {
                            Vector3 jR0 = Vector3.Lerp(lJ, rJ, nextBoundary);
                            Vector3 jR1 = Vector3.Lerp(l1, r1, nextBoundary);
                            b.AddFlatQuad(sR0, sR1, jR1, jR0, jointDark, jointDark, jointDark, jointDark);
                        }
                        prevV = nextBoundary;
                    }

                    rowCounter++;
                }
            }

            return b.ToMesh("RiversideStoneRoad");
        }

        /// <summary>
        /// Warm weathered Baghdadi brick kerbs running cleanly along both edges of the stone road
        /// (replacing flat monochrome Curb_A / Curb_B renderers while leaving colliders untouched).
        /// </summary>
        public static Mesh BuildBrickKerbsMesh(Vector3[] roadLeft, Vector3[] roadRight, int seed)
        {
            var b = new SceneryMeshBuilder();
            int n = roadLeft.Length;
            if (n < 4 || roadRight.Length != n) return b.ToMesh("RiversideBrickKerbs");

            Color[] kerbBricks =
            {
                new Color(0.810f, 0.635f, 0.395f), // honey-ochre kerb brick
                new Color(0.755f, 0.570f, 0.355f), // warm tan kerb brick
                new Color(0.845f, 0.705f, 0.485f), // sunlit buff kerb brick
                new Color(0.715f, 0.530f, 0.335f)  // weathered terracotta-tan kerb
            };
            Color kerbGutter = new Color(0.490f, 0.390f, 0.265f); // shadowed gutter lip

            const float kerbWidth = 1.18f;
            const float kerbH = 0.135f;

            for (int i = 0; i < n; i++)
            {
                int iNext = (i + 1) % n;
                Vector3 l0 = roadLeft[i];
                Vector3 r0 = roadRight[i];
                Vector3 l1 = roadLeft[iNext];
                Vector3 r1 = roadRight[iNext];

                Vector3 across0 = r0 - l0; across0.y = 0f;
                Vector3 across1 = r1 - l1; across1.y = 0f;
                if (across0.sqrMagnitude < 0.01f || across1.sqrMagnitude < 0.01f) continue;
                Vector3 right0 = across0.normalized;
                Vector3 right1 = across1.normalized;

                // Left brick kerb (extends outward along -right from l0/l1).
                Color colL = kerbBricks[Mod(i * 7 + (int)(SceneryNoise.Hash(i, 3, seed) * 11f), kerbBricks.Length)];
                Color topL = Palette.Lighter(colL, 0.10f);
                Vector3 liB0 = l0 - Vector3.up * 0.01f;
                Vector3 liB1 = l1 - Vector3.up * 0.01f;
                Vector3 liT0 = l0 + Vector3.up * kerbH - right0 * 0.04f;
                Vector3 liT1 = l1 + Vector3.up * kerbH - right1 * 0.04f;
                Vector3 loT0 = l0 + Vector3.up * (kerbH - 0.02f) - right0 * kerbWidth;
                Vector3 loT1 = l1 + Vector3.up * (kerbH - 0.02f) - right1 * kerbWidth;

                // Top (+Y): loT0 -> loT1 -> liT1 -> liT0 (Cross(fwd, +right) = +Y!)
                b.AddFlatQuad(loT0, loT1, liT1, liT0, colL, colL, topL, topL);
                // Inner road-facing bevel (+right): liB0 -> liT0 -> liT1 -> liB1
                // Check: b-a = +up, c-a = +up + fwd => Cross(+up, +fwd) = +right!
                b.AddFlatQuad(liB0, liT0, liT1, liB1, kerbGutter, topL, topL, kerbGutter);

                // Right brick kerb (extends outward along +right from r0/r1).
                Color colR = kerbBricks[Mod(i * 11 + 2 + (int)(SceneryNoise.Hash(i, 9, seed) * 11f), kerbBricks.Length)];
                Color topR = Palette.Lighter(colR, 0.10f);
                Vector3 riB0 = r0 - Vector3.up * 0.01f;
                Vector3 riB1 = r1 - Vector3.up * 0.01f;
                Vector3 riT0 = r0 + Vector3.up * kerbH + right0 * 0.04f;
                Vector3 riT1 = r1 + Vector3.up * kerbH + right1 * 0.04f;
                Vector3 roT0 = r0 + Vector3.up * (kerbH - 0.02f) + right0 * kerbWidth;
                Vector3 roT1 = r1 + Vector3.up * (kerbH - 0.02f) + right1 * kerbWidth;

                // Top (+Y): riT0 -> riT1 -> roT1 -> roT0 (Cross(fwd, +right) = +Y!)
                b.AddFlatQuad(riT0, riT1, roT1, roT0, topR, topR, colR, colR);
                // Inner road-facing bevel (-right): riB1 -> riT1 -> riT0 -> riB0
                // Check: b-a = +up, c-a = +up - fwd => Cross(+up, -fwd) = -right!
                b.AddFlatQuad(riB1, riT1, riT0, riB0, kerbGutter, topR, topR, kerbGutter);
            }

            return b.ToMesh("RiversideBrickKerbs");
        }

        /// <summary>
        /// Real-look photo-textured limestone road strip matching the exact road edges and winding of
        /// <see cref="BuildStoneRoadMesh"/>: 10 quads across, one row per waypoint (last row duplicated
        /// so the lap closes seamlessly on a whole tile), UV0.z = Paving, UV0.w = sand dust.
        /// </summary>
        public static Mesh BuildRealStoneRoadMesh(Vector3[] roadLeft, Vector3[] roadRight, int seed)
        {
            int n = roadLeft != null ? roadLeft.Length : 0;
            if (n < 4 || roadRight == null || roadRight.Length != n)
                return new Mesh { name = "RiversideRealStoneRoad" };

            var cumDist = new float[n + 1];
            cumDist[0] = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 c0 = (roadLeft[i] + roadRight[i]) * 0.5f;
                int iNext = (i + 1) % n;
                Vector3 c1 = (roadLeft[iNext] + roadRight[iNext]) * 0.5f;
                cumDist[i + 1] = cumDist[i] + Vector3.Distance(c0, c1);
            }

            float totalLen = Mathf.Max(0.01f, cumDist[n]);
            float tile = Mathf.Max(0.01f, RealLook.TileMetres(RealLook.Paving));
            float invTile = 1f / tile;
            float totalTiles = Mathf.Max(1f, Mathf.Round(totalLen * invTile));
            float vScale = totalTiles / totalLen;

            const int quadsAcross = 14;
            const int cols = quadsAcross + 1;
            int rows = n + 1;
            int vertCount = rows * cols;
            int triCount = n * quadsAcross * 6;

            var verts = new Vector3[vertCount];
            var norms = new Vector3[vertCount];
            var colors = new Color32[vertCount];
            var uvs = new List<Vector4>(vertCount);
            var tris = new int[triCount];
            var colFracs = new float[cols];

            // Precompute road sand-dust field (uv.w) with 2 extra columns near each kerb so long
            // irregular soft kerb sand patches (0.2..0.9 m wide, fading to 0) never jump > 0.35.
            var dustGrid = new float[n, cols];
            for (int i = 0; i < n; i++)
            {
                Vector3 l = roadLeft[i];
                Vector3 r = roadRight[i];
                float roadW = (r - l).magnitude;
                float invW = 1f / Mathf.Max(4f, roadW);
                float f022 = Mathf.Clamp(0.22f * invW, 0.012f, 0.035f);
                float f052 = Mathf.Clamp(0.52f * invW, f022 + 0.015f, 0.075f);
                float f090 = Mathf.Clamp(0.90f * invW, f052 + 0.018f, 0.130f);
                float f155 = Mathf.Clamp(1.55f * invW, f090 + 0.025f, 0.220f);
                colFracs[0]  = 0.0f;
                colFracs[1]  = f022;
                colFracs[2]  = f052;
                colFracs[3]  = f090;
                colFracs[4]  = f155;
                colFracs[5]  = 0.30f;
                colFracs[6]  = 0.40f;
                colFracs[7]  = 0.50f;
                colFracs[8]  = 0.60f;
                colFracs[9]  = 0.70f;
                colFracs[10] = 1f - f155;
                colFracs[11] = 1f - f090;
                colFracs[12] = 1f - f052;
                colFracs[13] = 1f - f022;
                colFracs[14] = 1.0f;

                float lNoiseW = SceneryNoise.Fbm2D(l.x * 0.048f + 7.3f, l.z * 0.048f - 11.7f, 2, seed + 193);
                float lNoiseA = SceneryNoise.Fbm2D(l.x * 0.062f + 29.4f, l.z * 0.062f + 5.9f, 2, seed + 227);
                float lPatchW = Mathf.Lerp(0.20f, 0.90f, SceneryNoise.SmoothStep(0.16f, 0.84f, lNoiseW));
                float lStr    = Mathf.Lerp(0.32f, 0.88f, SceneryNoise.SmoothStep(0.18f, 0.82f, lNoiseA));

                float rNoiseW = SceneryNoise.Fbm2D(r.x * 0.048f - 19.1f, r.z * 0.048f + 14.3f, 2, seed + 193);
                float rNoiseA = SceneryNoise.Fbm2D(r.x * 0.062f - 13.7f, r.z * 0.062f - 23.1f, 2, seed + 227);
                float rPatchW = Mathf.Lerp(0.20f, 0.90f, SceneryNoise.SmoothStep(0.16f, 0.84f, rNoiseW));
                float rStr    = Mathf.Lerp(0.32f, 0.88f, SceneryNoise.SmoothStep(0.18f, 0.82f, rNoiseA));

                for (int j = 0; j < cols; j++)
                {
                    float frac = colFracs[j];
                    Vector3 p = Vector3.Lerp(l, r, frac);

                    float distL = frac * roadW;
                    float distR = (1f - frac) * roadW;
                    float kerbL = lStr * (1f - SceneryNoise.SmoothStep(0.0f, lPatchW + 0.55f, distL));
                    float kerbR = rStr * (1f - SceneryNoise.SmoothStep(0.0f, rPatchW + 0.55f, distR));
                    float edgeDist = Mathf.Min(distL, distR);
                    float baseGutter = 0.22f * (1f - SceneryNoise.SmoothStep(0.0f, 1.45f, edgeDist));
                    float edgeDust = Mathf.Max(Mathf.Max(kerbL, kerbR), baseGutter);

                    float dLine = Mathf.Min(Mathf.Abs(frac - 0.30f), Mathf.Abs(frac - 0.70f));
                    float driveLine = 1f - SceneryNoise.SmoothStep(0.02f, 0.11f, dLine);

                    float dustNoise = SceneryNoise.Fbm2D(p.x * 0.045f + 13.1f, p.z * 0.045f - 7.3f, 3, seed + 17);
                    float dustPatch = SceneryNoise.SmoothStep(0.46f, 0.86f, dustNoise) * 0.36f;
                    dustGrid[i, j] = Mathf.Clamp(edgeDust + dustPatch - 0.15f * driveLine, 0f, 0.92f);
                }
            }

            // Relax neighbours so |uv.w[a] - uv.w[b]| never exceeds 0.30 (< 0.35) across width or length.
            const float maxDustStep = 0.30f;
            for (int pass = 0; pass < 6; pass++)
            {
                for (int i = 0; i < n; i++)
                {
                    for (int j = 0; j < cols - 1; j++)
                    {
                        float a = dustGrid[i, j];
                        float bVal = dustGrid[i, j + 1];
                        float diff = a - bVal;
                        if (diff > maxDustStep)
                        {
                            float mid = (a + bVal) * 0.5f;
                            dustGrid[i, j] = mid + maxDustStep * 0.5f;
                            dustGrid[i, j + 1] = mid - maxDustStep * 0.5f;
                        }
                        else if (diff < -maxDustStep)
                        {
                            float mid = (a + bVal) * 0.5f;
                            dustGrid[i, j] = mid - maxDustStep * 0.5f;
                            dustGrid[i, j + 1] = mid + maxDustStep * 0.5f;
                        }
                    }
                }
                for (int i = 0; i < n; i++)
                {
                    int iNext = (i + 1) % n;
                    for (int j = 0; j < cols; j++)
                    {
                        float a = dustGrid[i, j];
                        float bVal = dustGrid[iNext, j];
                        float diff = a - bVal;
                        if (diff > maxDustStep)
                        {
                            float mid = (a + bVal) * 0.5f;
                            dustGrid[i, j] = mid + maxDustStep * 0.5f;
                            dustGrid[iNext, j] = mid - maxDustStep * 0.5f;
                        }
                        else if (diff < -maxDustStep)
                        {
                            float mid = (a + bVal) * 0.5f;
                            dustGrid[i, j] = mid - maxDustStep * 0.5f;
                            dustGrid[iNext, j] = mid + maxDustStep * 0.5f;
                        }
                    }
                }
            }

            for (int i = 0; i < rows; i++)
            {
                int wp = i % n;
                int wpPrev = (wp - 1 + n) % n;
                int wpNext = (wp + 1) % n;

                Vector3 l = roadLeft[wp];
                Vector3 r = roadRight[wp];
                Vector3 across = r - l;
                float roadW = across.magnitude;

                Vector3 cPrev = (roadLeft[wpPrev] + roadRight[wpPrev]) * 0.5f;
                Vector3 cNext = (roadLeft[wpNext] + roadRight[wpNext]) * 0.5f;
                Vector3 fwd = cNext - cPrev;
                Vector3 smoothN = Vector3.Cross(fwd, across);
                smoothN = (smoothN.sqrMagnitude > 1e-8f && smoothN.y > 0f) ? smoothN.normalized : Vector3.up;

                float invW = 1f / Mathf.Max(4f, roadW);
                float f022 = Mathf.Clamp(0.22f * invW, 0.012f, 0.035f);
                float f052 = Mathf.Clamp(0.52f * invW, f022 + 0.015f, 0.075f);
                float f090 = Mathf.Clamp(0.90f * invW, f052 + 0.018f, 0.130f);
                float f155 = Mathf.Clamp(1.55f * invW, f090 + 0.025f, 0.220f);
                colFracs[0]  = 0.0f;
                colFracs[1]  = f022;
                colFracs[2]  = f052;
                colFracs[3]  = f090;
                colFracs[4]  = f155;
                colFracs[5]  = 0.30f;
                colFracs[6]  = 0.40f;
                colFracs[7]  = 0.50f;
                colFracs[8]  = 0.60f;
                colFracs[9]  = 0.70f;
                colFracs[10] = 1f - f155;
                colFracs[11] = 1f - f090;
                colFracs[12] = 1f - f052;
                colFracs[13] = 1f - f022;
                colFracs[14] = 1.0f;

                float vCoord = cumDist[i] * vScale;
                int rowBase = i * cols;

                for (int j = 0; j < cols; j++)
                {
                    float frac = colFracs[j];
                    Vector3 p = Vector3.Lerp(l, r, frac);
                    p.y += 0.002f;

                    float distFromLeft = frac * roadW;
                    float dLine = Mathf.Min(Mathf.Abs(frac - 0.30f), Mathf.Abs(frac - 0.70f));
                    float driveLine = 1f - SceneryNoise.SmoothStep(0.02f, 0.11f, dLine);

                    float dustW = Mathf.Clamp01(dustGrid[wp, j]);

                    float colNoise = SceneryNoise.Fbm2D(p.x * 0.032f - 19.7f, p.z * 0.032f + 27.4f, 2, seed + 53);
                    float varMul = 1f + (colNoise * 2f - 1f) * 0.06f;
                    float rubberMul = 1f - 0.12f * driveLine;
                    float mul = varMul * rubberMul;

                    int vIdx = rowBase + j;
                    verts[vIdx] = p;
                    norms[vIdx] = smoothN;
                    colors[vIdx] = new Color(
                        Mathf.Clamp01(0.66f * mul),
                        Mathf.Clamp01(0.60f * mul),
                        Mathf.Clamp01(0.51f * mul),
                        1f);
                    uvs.Add(new Vector4(distFromLeft * invTile, vCoord, RealLook.Paving, dustW));
                }
            }

            int t = 0;
            for (int i = 0; i < n; i++)
            {
                int r0 = i * cols;
                int r1 = (i + 1) * cols;
                for (int j = 0; j < quadsAcross; j++)
                {
                    int p00 = r0 + j;
                    int p01 = p00 + 1;
                    int p10 = r1 + j;
                    int p11 = p10 + 1;
                    tris[t++] = p00; tris[t++] = p10; tris[t++] = p11;
                    tris[t++] = p00; tris[t++] = p11; tris[t++] = p01;
                }
            }

            var mesh = new Mesh { name = "RiversideRealStoneRoad" };
            mesh.indexFormat = vertCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Real-look individual cut kerb stones along both road edges: ~0.9 m blocks with narrow gaps,
        /// 0.14 m nominal height (+-1.5 cm variation), single worn bevel along the road-facing top edge,
        /// StoneBlock photo surface and per-stone shade variation. Buried outer back faces omitted.
        /// Colliders stay untouched.
        /// </summary>
        public static Mesh BuildRealKerbsMesh(Vector3[] roadLeft, Vector3[] roadRight, int seed)
        {
            var b = new SceneryMeshBuilder();
            int n = roadLeft != null ? roadLeft.Length : 0;
            if (n < 4 || roadRight == null || roadRight.Length != n)
                return b.ToMesh("RiversideRealKerbs");

            AddRealKerbsRange(b, roadLeft, roadRight, 0, n, seed);
            SetSurf(b, 0);
            return b.ToMesh("RiversideRealKerbs");
        }

        /// <summary>Builds one frustum-cullable road-range chunk of real kerb stones.</summary>
        public static Mesh BuildRealKerbsChunk(Vector3[] roadLeft, Vector3[] roadRight, int startWp, int endWp, int seed)
        {
            var b = new SceneryMeshBuilder();
            int n = roadLeft != null ? roadLeft.Length : 0;
            if (n < 4 || roadRight == null || roadRight.Length != n)
                return b.ToMesh("RiversideRealKerbsChunk");

            AddRealKerbsRange(b, roadLeft, roadRight, startWp, endWp, seed);
            SetSurf(b, 0);
            return b.ToMesh("RiversideRealKerbs_" + startWp);
        }

        static void AddRealKerbsRange(SceneryMeshBuilder b, Vector3[] roadLeft, Vector3[] roadRight,
                                      int startWp, int endWp, int seed)
        {
            int n = roadLeft.Length;
            int iStart = Mathf.Clamp(startWp, 0, n);
            int iEnd = Mathf.Clamp(endWp, iStart, n);

            Color baseStone = new Color(0.755f, 0.675f, 0.555f);
            const float kerbW = 0.46f;
            const float bevel = 0.032f;
            const float stonePitch = 0.96f;

            for (int i = iStart; i < iEnd; i++)
            {
                int iNext = (i + 1) % n;
                Vector3 l0 = roadLeft[i];
                Vector3 r0 = roadRight[i];
                Vector3 l1 = roadLeft[iNext];
                Vector3 r1 = roadRight[iNext];

                Vector3 across0 = r0 - l0; across0.y = 0f;
                Vector3 across1 = r1 - l1; across1.y = 0f;
                if (across0.sqrMagnitude < 0.01f || across1.sqrMagnitude < 0.01f) continue;
                Vector3 right0 = across0.normalized;
                Vector3 right1 = across1.normalized;

                for (int sideIdx = 0; sideIdx < 2; sideIdx++)
                {
                    bool isLeft = (sideIdx == 0);
                    Vector3 e0 = isLeft ? l0 : r0;
                    Vector3 e1 = isLeft ? l1 : r1;
                    float segLen = Vector3.Distance(e0, e1);
                    int blocks = Mathf.Max(1, Mathf.RoundToInt(segLen / stonePitch));

                    for (int k = 0; k < blocks; k++)
                    {
                        float u0 = (k + 0.025f) / blocks;
                        float u1 = (k + 0.975f) / blocks;
                        Vector3 s0 = Vector3.Lerp(e0, e1, u0);
                        Vector3 s1 = Vector3.Lerp(e0, e1, u1);
                        Vector3 rt0 = Vector3.Lerp(right0, right1, u0).normalized;
                        Vector3 rt1 = Vector3.Lerp(right0, right1, u1).normalized;

                        int stoneId = i * 8 + k;
                        float hJit = (SceneryNoise.Hash(stoneId, sideIdx * 17 + 3, seed + 19) * 2f - 1f) * 0.015f;
                        float stoneH = 0.14f + hJit;
                        float shadeMul = 0.87f + 0.24f * SceneryNoise.Hash(stoneId, sideIdx * 31 + 9, seed + 43);

                        Color sideC = new Color(
                            Mathf.Clamp01(baseStone.r * shadeMul),
                            Mathf.Clamp01(baseStone.g * shadeMul),
                            Mathf.Clamp01(baseStone.b * shadeMul), 1f);
                        Color topC = Palette.Lighter(sideC, 0.08f);
                        Color gutC = Palette.Darker(sideC, 0.28f);

                        if (isLeft)
                        {
                            Vector3 ib0 = s0 - Vector3.up * 0.02f;
                            Vector3 ib1 = s1 - Vector3.up * 0.02f;
                            Vector3 ir0 = s0 + Vector3.up * (stoneH - bevel);
                            Vector3 ir1 = s1 + Vector3.up * (stoneH - bevel);
                            Vector3 bt0 = s0 + Vector3.up * stoneH - rt0 * bevel;
                            Vector3 bt1 = s1 + Vector3.up * stoneH - rt1 * bevel;
                            Vector3 ot0 = s0 + Vector3.up * (stoneH - 0.015f) - rt0 * kerbW;
                            Vector3 ot1 = s1 + Vector3.up * (stoneH - 0.015f) - rt1 * kerbW;
                            Vector3 ob0 = s0 - Vector3.up * 0.04f - rt0 * kerbW;
                            Vector3 ob1 = s1 - Vector3.up * 0.04f - rt1 * kerbW;

                            // Omit buried outer back face (shoulder/dust hides it) & tiny bevel corner sliver.
                            SetSurf(b, RealLook.StoneBlock, 0.55f, false, 0.30f);
                            b.AddFlatQuad(ib0, ir0, ir1, ib1, gutC, sideC, sideC, gutC);
                            b.AddFlatQuad(ib0, ob0, ot0, bt0, gutC, gutC, sideC, sideC);
                            b.AddFlatQuad(ob1, ib1, bt1, ot1, gutC, gutC, sideC, sideC);

                            SetSurf(b, RealLook.StoneBlock, 0.55f, false, 0f);
                            b.AddFlatQuad(ir0, bt0, bt1, ir1, sideC, topC, topC, sideC);
                            b.AddFlatQuad(ot0, ot1, bt1, bt0, sideC, sideC, topC, topC);
                        }
                        else
                        {
                            Vector3 ib0 = s0 - Vector3.up * 0.02f;
                            Vector3 ib1 = s1 - Vector3.up * 0.02f;
                            Vector3 ir0 = s0 + Vector3.up * (stoneH - bevel);
                            Vector3 ir1 = s1 + Vector3.up * (stoneH - bevel);
                            Vector3 bt0 = s0 + Vector3.up * stoneH + rt0 * bevel;
                            Vector3 bt1 = s1 + Vector3.up * stoneH + rt1 * bevel;
                            Vector3 ot0 = s0 + Vector3.up * (stoneH - 0.015f) + rt0 * kerbW;
                            Vector3 ot1 = s1 + Vector3.up * (stoneH - 0.015f) + rt1 * kerbW;
                            Vector3 ob0 = s0 - Vector3.up * 0.04f + rt0 * kerbW;
                            Vector3 ob1 = s1 - Vector3.up * 0.04f + rt1 * kerbW;

                            SetSurf(b, RealLook.StoneBlock, 0.55f, false, 0.30f);
                            b.AddFlatQuad(ib1, ir1, ir0, ib0, gutC, sideC, sideC, gutC);
                            b.AddFlatQuad(ob0, ib0, bt0, ot0, gutC, gutC, sideC, sideC);
                            b.AddFlatQuad(ib1, ob1, ot1, bt1, gutC, gutC, sideC, sideC);

                            SetSurf(b, RealLook.StoneBlock, 0.55f, false, 0f);
                            b.AddFlatQuad(ir1, bt1, bt0, ir0, sideC, topC, topC, sideC);
                            b.AddFlatQuad(bt0, bt1, ot1, ot0, topC, topC, sideC, sideC);
                        }
                    }
                }
            }
        }

        // =====================================================================================
        //  1. BAGHDADI HOUSE KIT (10 varied 1-3 storey hand-made houses)
        //     Pale cream -> honey -> ochre -> light tan, coursed walls, darker brick & plaster
        //     patches, damp base, brick frieze, studded double doors, shuttered shop fronts,
        //     shanasheel bays, plain/stepped/perforated parapets, setbacks & rooftop life.
        //     Front facade always faces +Z.
        // =====================================================================================

        static Mesh BuildBaghdadiHouse(int variant)
        {
            var b = new SceneryMeshBuilder();
            SceneryMeshBuilder detail = SceneryMeshBuilder.BakeSurfaces ? new SceneryMeshBuilder() : null;
            SceneryMeshBuilder db = detail ?? b;
            SceneryMeshBuilder prevDetail = _activeDetail;
            _activeDetail = detail;
            try
            {
            HouseSpec spec = HouseSpecs[variant];
            int seed = 31000 + variant * 733;
            var rng = new System.Random(seed);

            float w = spec.Width;
            float d = spec.Depth;
            float h = spec.Height;
            float hw = w * 0.5f;
            float hd = d * 0.5f;

            // Distinct per-house colour ranging from pale cream through honey and ochre to light tan brick.
            Color baseBrick = SceneryNoise.JitterColor(FacadePalette[variant % FacadePalette.Length], 0.018f, rng);
            Color paleBrick = Color.Lerp(baseBrick, BrickPale, 0.52f);
            Color darkBrick = Color.Lerp(baseBrick, BrickMortar, 0.48f);
            Color dampBase  = Color.Lerp(baseBrick, DampBaseCol, 0.68f);

            // Determine main front-facade body height (for setback variants, upper storey steps back!).
            bool hasFrontSetback = (variant == 2); // 3rd storey stepped back 1.9 m from front
            bool hasRearPenthouse = (variant == 4); // 1-storey front with 2nd-storey setback room at back
            bool hasHalfThirdSetback = (variant == 7); // 3-storey with right-half setback terrace

            float frontH = hasFrontSetback ? 7.6f : (hasHalfThirdSetback ? 7.7f : h);
            float mainRoofY = frontH;

            // ---- A. Hand-made coursed brick body with damp base & subtle vertex-colour banding ----
            int groundSurf, upperSurf;
            GetHouseWallSurfaces(variant, out groundSurf, out upperSurf);
            int frontCourses = frontH < 5.5f ? 5 : (frontH < 9.5f ? 8 : 10);
            SetSurf(b, groundSurf, 0.55f);
            AddCoursedBrickBody(b, w, d, frontH, frontCourses, baseBrick, paleBrick, darkBrick, dampBase, seed);

            // Darker weathered brick patches & pale lime-plaster patches on front & upper sides.
            AddFacadeWeatheringPatches(b, hw, hd, frontH, baseBrick, seed + 19);

            // Projecting brick stringcourse between ground & 2nd floor (multi-storey houses).
            float firstFloorY = 3.65f;
            if (frontH > 6.2f)
            {
                SetSurf(b, RealLook.PaleBrick, 0.55f);
                AddFacadeBar(b, -hw - 0.08f, hw + 0.08f, firstFloorY - 0.11f, firstFloorY + 0.07f, hd - 0.02f, hd + 0.11f,
                    darkBrick, paleBrick);
            }

            // Decorative dentil brick frieze right under the main roof line!
            AddDecorativeBrickFrieze(b, -hw, hw, frontH - 0.46f, hd, baseBrick, paleBrick, darkBrick);

            // ---- B. Main flat roof deck & varied parapet (plain, stepped, or perforated brick) ----
            float parapetH = 0.78f + (variant % 3) * 0.09f;
            SetSurf(b, upperSurf, 0.55f);
            AddHouseRoofAndParapet(b, -hw, hw, -hd, hd, mainRoofY, parapetH, spec.ParapetStyle,
                baseBrick, paleBrick, darkBrick);

            // ---- C. Setback upper volumes (variants 2, 4, 7) ----
            if (hasFrontSetback)
            {
                // 3rd storey stepped back 1.85 m from front edge, leaving a sunlit 2nd-floor terrace.
                float sbZMin = -hd;
                float sbZMax = hd - 1.85f;
                SetSurf(b, upperSurf, 0.55f);
                AddSetbackVolume(b, -hw + 0.35f, hw - 0.35f, frontH, h, sbZMin, sbZMax,
                    baseBrick, paleBrick, darkBrick);
                AddDecorativeBrickFrieze(b, -hw + 0.35f, hw - 0.35f, h - 0.42f, sbZMax, baseBrick, paleBrick, darkBrick);
                SetSurf(b, upperSurf, 0.55f);
                AddHouseRoofAndParapet(b, -hw + 0.35f, hw - 0.35f, sbZMin, sbZMax, h, 0.74f, 0,
                    baseBrick, paleBrick, darkBrick);

                // 3rd-floor arched windows overlooking the terrace.
                AddArchedWindow(b, -hw * 0.42f, frontH + 0.85f, sbZMax, 1.10f, 1.65f, paleBrick, darkBrick, withGrille: false);
                AddArchedWindow(b,  0.0f,       frontH + 0.85f, sbZMax, 1.15f, 1.70f, paleBrick, darkBrick, withGrille: false);
                AddArchedWindow(b,  hw * 0.42f, frontH + 0.85f, sbZMax, 1.10f, 1.65f, paleBrick, darkBrick, withGrille: false);

                // Wooden terrace railing along the 2nd-floor setback ledge + potted plants!
                AddWoodenTerraceRailing(b, -hw + 0.45f, hw - 0.45f, mainRoofY + parapetH + 0.08f, hd - 0.16f);
                AddRooftopPlantPot(db, new Vector3(-hw * 0.48f, mainRoofY, hd - 0.92f), 1.05f);
                AddRooftopPlantPot(db, new Vector3( hw * 0.45f, mainRoofY, hd - 0.88f), 0.95f);

                // Small rooftop stair hut on top roof.
                SetSurf(b, upperSurf, 0.55f);
                AddRooftopStairHut(b, new Vector3(hw * 0.28f, h, -hd * 0.30f), baseBrick, paleBrick, darkBrick);
            }
            else if (hasRearPenthouse)
            {
                // Low 1-storey front with a recessed 2nd-storey living room perched on the rear half.
                float sbZMin = -hd;
                float sbZMax = -0.35f;
                float sbTop = frontH + 2.95f;
                SetSurf(b, upperSurf, 0.55f);
                AddSetbackVolume(b, -hw + 0.6f, hw * 0.65f, frontH, sbTop, sbZMin, sbZMax,
                    Color.Lerp(baseBrick, BrickPale, 0.15f), paleBrick, darkBrick);
                SetSurf(b, upperSurf, 0.55f);
                AddHouseRoofAndParapet(b, -hw + 0.6f, hw * 0.65f, sbZMin, sbZMax, sbTop, 0.62f, 0,
                    baseBrick, paleBrick, darkBrick);
                AddArchedWindow(b, -hw * 0.25f, frontH + 0.65f, sbZMax, 1.05f, 1.45f, paleBrick, darkBrick, withGrille: true);
                AddArchedWindow(b,  hw * 0.22f, frontH + 0.65f, sbZMax, 1.05f, 1.45f, paleBrick, darkBrick, withGrille: true);
                AddRooftopPlantPot(db, new Vector3(hw * 0.42f, frontH, hd * 0.40f), 1.05f);
            }
            else if (hasHalfThirdSetback)
            {
                // Left-side 3rd-floor tower wing rising above an open right-side 2nd-floor terrace!
                float sbXMin = -hw;
                float sbXMax = 0.55f;
                SetSurf(b, upperSurf, 0.55f);
                AddSetbackVolume(b, sbXMin, sbXMax, frontH, h, -hd, hd - 0.45f,
                    baseBrick, paleBrick, darkBrick);
                AddDecorativeBrickFrieze(b, sbXMin, sbXMax, h - 0.42f, hd - 0.45f, baseBrick, paleBrick, darkBrick);
                SetSurf(b, upperSurf, 0.55f);
                AddHouseRoofAndParapet(b, sbXMin, sbXMax, -hd, hd - 0.45f, h, 0.78f, 1,
                    baseBrick, paleBrick, darkBrick);
                AddShanasheelBay(b, (sbXMin + sbXMax) * 0.5f, frontH + 0.22f, hd - 0.45f,
                    (sbXMax - sbXMin) * 0.64f, 2.55f, 1.05f, panes: 3);

                // Right-side open roof terrace gets a water tank, potted plant & draped parapet rug
                // seated cleanly on the flat right-side section clear of the central stepped merlon!
                AddRooftopWaterTank(b, new Vector3(hw * 0.56f, frontH, -hd * 0.22f));
                AddRooftopPlantPot(db, new Vector3(hw * 0.42f, frontH, hd * 0.35f), 1.05f);
                AddParapetRug(db, hw * 0.68f, frontH + parapetH + 0.11f, hd, 1.65f, 1.65f, variant: 1, corniceClear: 0.19f);
            }

            // ---- D. Ground-floor diversity: studded wooden double doors, rolled-up metal shutters,
            //         open painted wooden shutter shop fronts & small barred window grilles ----
            switch (variant)
            {
                case 0: // 1-storey bazaar workshop: open teal wooden shutter shop + small barred window
                    AddShopFrontOpenShutters(b, -hw * 0.22f, 0f, hd, 2.75f, 2.48f, ShutterTeal, paleBrick, darkBrick);
                    AddArchedWindow(b, hw * 0.56f, 1.05f, hd, 1.05f, 1.45f, paleBrick, darkBrick, withGrille: true);
                    break;
                case 1: // 2-storey residential: studded wooden double door + 2 small barred windows
                    AddStuddedDoubleDoor(b, -hw * 0.36f, 0f, hd, 1.65f, 2.68f, paleBrick, darkBrick);
                    AddArchedWindow(b, hw * 0.06f, 1.08f, hd, 1.08f, 1.52f, paleBrick, darkBrick, withGrille: true);
                    AddArchedWindow(b, hw * 0.50f, 1.08f, hd, 1.08f, 1.52f, paleBrick, darkBrick, withGrille: true);
                    break;
                case 2: // 3-storey merchant: rolled-up metal shutter shop + studded double door + small grille
                    AddShopFrontRolledShutter(b, -hw * 0.36f, 0f, hd, 3.05f, 2.58f, paleBrick, darkBrick, halfDown: false);
                    AddStuddedDoubleDoor(b, hw * 0.20f, 0f, hd, 1.58f, 2.65f, paleBrick, darkBrick);
                    AddArchedWindow(b, hw * 0.64f, 1.12f, hd, 0.96f, 1.40f, paleBrick, darkBrick, withGrille: true);
                    break;
                case 3: // 2-storey ochre residence: studded double door + 2 barred windows
                    AddStuddedDoubleDoor(b, hw * 0.34f, 0f, hd, 1.58f, 2.62f, paleBrick, darkBrick);
                    AddArchedWindow(b, -hw * 0.08f, 1.06f, hd, 1.06f, 1.50f, paleBrick, darkBrick, withGrille: true);
                    AddArchedWindow(b, -hw * 0.54f, 1.06f, hd, 1.06f, 1.50f, paleBrick, darkBrick, withGrille: true);
                    break;
                case 4: // 1-storey courtyard house: open cedar shutter shop + studded side door
                    AddShopFrontOpenShutters(b, hw * 0.24f, 0f, hd, 2.65f, 2.48f, ShutterCedar, paleBrick, darkBrick);
                    AddStuddedDoubleDoor(b, -hw * 0.44f, 0f, hd, 1.52f, 2.55f, paleBrick, darkBrick);
                    break;
                case 5: // 3-storey twin-shop grand house: rolled metal shutter + open olive wooden shutter shop
                    AddShopFrontRolledShutter(b, -hw * 0.44f, 0f, hd, 3.05f, 2.58f, paleBrick, darkBrick, halfDown: true);
                    AddStuddedDoubleDoor(b, 0.0f, 0f, hd, 1.50f, 2.62f, paleBrick, darkBrick);
                    AddShopFrontOpenShutters(b, hw * 0.45f, 0f, hd, 2.75f, 2.52f, ShutterOlive, paleBrick, darkBrick);
                    break;
                case 6: // 2-storey narrow townhouse: studded door + barred window
                    AddStuddedDoubleDoor(b, -hw * 0.28f, 0f, hd, 1.52f, 2.60f, paleBrick, darkBrick);
                    AddArchedWindow(b, hw * 0.36f, 1.08f, hd, 1.08f, 1.52f, paleBrick, darkBrick, withGrille: true);
                    break;
                case 7: // 3-storey ochre shop & residence: rolled-up shutter + barred window + studded door
                    AddShopFrontRolledShutter(b, -hw * 0.36f, 0f, hd, 2.95f, 2.56f, paleBrick, darkBrick, halfDown: false);
                    AddArchedWindow(b, hw * 0.14f, 1.08f, hd, 1.05f, 1.48f, paleBrick, darkBrick, withGrille: true);
                    AddStuddedDoubleDoor(b, hw * 0.56f, 0f, hd, 1.50f, 2.58f, paleBrick, darkBrick);
                    break;
                case 8: // 1-storey double bazaar row-shop: open teal shutters + rolled metal shutter
                    AddShopFrontOpenShutters(b, -hw * 0.42f, 0f, hd, 2.50f, 2.42f, ShutterTeal, paleBrick, darkBrick);
                    AddShopFrontRolledShutter(b, hw * 0.40f, 0f, hd, 2.65f, 2.44f, paleBrick, darkBrick, halfDown: true);
                    break;
                default: // 9: 2-storey grand house: studded double door + open cedar shutter shop + barred window
                    AddStuddedDoubleDoor(b, -hw * 0.48f, 0f, hd, 1.62f, 2.66f, paleBrick, darkBrick);
                    AddShopFrontOpenShutters(b, hw * 0.08f, 0f, hd, 2.65f, 2.50f, ShutterCedar, paleBrick, darkBrick);
                    AddArchedWindow(b, hw * 0.62f, 1.08f, hd, 0.98f, 1.46f, paleBrick, darkBrick, withGrille: true);
                    break;
            }

            // ---- E. Upper-storey Dark-Wood Shanasheel projecting bay windows & arched windows ----
            if (variant == 1)
            {
                AddShanasheelBay(b, 0f, firstFloorY + 0.12f, hd, w * 0.62f, 2.75f, 1.28f, panes: 4);
            }
            else if (variant == 2)
            {
                AddShanasheelBay(b, 0f, firstFloorY + 0.12f, hd, w * 0.66f, 2.82f, 1.35f, panes: 5);
            }
            else if (variant == 3)
            {
                AddShanasheelBay(b, -hw * 0.24f, firstFloorY + 0.12f, hd, w * 0.48f, 2.65f, 1.22f, panes: 3);
                AddArchedWindow(b, hw * 0.46f, firstFloorY + 0.88f, hd, 1.10f, 1.68f, paleBrick, darkBrick, withGrille: true);
            }
            else if (variant == 5)
            {
                float bayW = w * 0.35f;
                AddShanasheelBay(b, -hw * 0.44f, firstFloorY + 0.12f, hd, bayW, 2.70f, 1.24f, panes: 3);
                AddShanasheelBay(b,  hw * 0.44f, firstFloorY + 0.12f, hd, bayW, 2.70f, 1.24f, panes: 3);
                AddArchedWindow(b, -hw * 0.44f, 7.50f, hd, 1.12f, 1.72f, paleBrick, darkBrick, withGrille: false);
                AddArchedWindow(b,  0.0f,       7.50f, hd, 1.20f, 1.78f, paleBrick, darkBrick, withGrille: false);
                AddArchedWindow(b,  hw * 0.44f, 7.50f, hd, 1.12f, 1.72f, paleBrick, darkBrick, withGrille: false);
            }
            else if (variant == 6)
            {
                AddShanasheelBay(b, 0.15f, firstFloorY + 0.12f, hd, w * 0.56f, 2.72f, 1.20f, panes: 3);
            }
            else if (variant == 7)
            {
                AddShanasheelBay(b, hw * 0.12f, firstFloorY + 0.12f, hd, w * 0.56f, 2.76f, 1.30f, panes: 4);
                AddArchedWindow(b, -hw * 0.58f, firstFloorY + 0.88f, hd, 1.05f, 1.62f, paleBrick, darkBrick, withGrille: true);
            }
            else if (variant == 9)
            {
                AddShanasheelBay(b, -hw * 0.14f, firstFloorY + 0.12f, hd, w * 0.58f, 2.82f, 1.32f, panes: 4);
                AddArchedWindow(b,  hw * 0.56f, firstFloorY + 0.90f, hd, 1.08f, 1.65f, paleBrick, darkBrick, withGrille: true);
            }

            // ---- F. Rooftop details (water tanks, stair huts, draped parapet rugs, potted plants) ----
            // Strictly ZERO flags or upright hanging clothes on roofs! Every rug sits flush on the exact
            // parapet cap (never overlapping raised stepped merlons or clipping the brick cornice below).
            switch (variant)
            {
                case 0: // Stepped parapet: drape rug cleanly over the flat raised central merlon!
                    AddParapetRug(db, 0.0f, mainRoofY + parapetH + 0.48f, hd, 1.75f, 1.70f, variant: 0, corniceClear: 0.19f);
                    AddRooftopPlantPot(db, new Vector3(hw * 0.38f, mainRoofY, hd * 0.30f), 1.0f);
                    break;
                case 1:
                    AddRooftopWaterTank(b, new Vector3(-hw * 0.42f, mainRoofY, -hd * 0.22f));
                    AddRooftopPlantPot(db, new Vector3(hw * 0.42f, mainRoofY, hd * 0.32f), 1.05f);
                    break;
                case 3: // Stepped parapet: drape rug cleanly over the flat raised central merlon!
                    AddParapetRug(db, 0.0f, mainRoofY + parapetH + 0.48f, hd, 1.85f, 1.85f, variant: 1, corniceClear: 0.19f);
                    AddRooftopPlantPot(db, new Vector3(-hw * 0.42f, mainRoofY, hd * 0.28f), 1.0f);
                    break;
                case 5:
                    AddWoodenTerraceRailing(b, -hw + 0.50f, hw - 0.50f, mainRoofY + parapetH + 0.08f, hd - 0.16f);
                    SetSurf(b, upperSurf, 0.55f);
                    AddRooftopStairHut(b, new Vector3(-hw * 0.36f, mainRoofY, -hd * 0.22f), baseBrick, paleBrick, darkBrick);
                    AddRooftopWaterTank(b, new Vector3(hw * 0.44f, mainRoofY, -hd * 0.25f));
                    AddRooftopPlantPot(db, new Vector3(hw * 0.35f, mainRoofY, hd * 0.34f), 1.05f);
                    break;
                case 6: // Perforated parapet: drape rug cleanly over its top coping bar!
                    AddParapetRug(db, -hw * 0.16f, mainRoofY + parapetH + 0.10f, hd, 1.75f, 1.65f, variant: 0, corniceClear: 0.19f);
                    AddRooftopWaterTank(b, new Vector3(hw * 0.22f, mainRoofY, -hd * 0.24f));
                    break;
                case 8: // Plain parapet: drape rug cleanly over front coping!
                    AddParapetRug(db, hw * 0.24f, mainRoofY + parapetH + 0.11f, hd, 1.85f, 1.50f, variant: 1, corniceClear: 0.19f);
                    AddRooftopPlantPot(db, new Vector3(-hw * 0.38f, mainRoofY, hd * 0.25f), 0.95f);
                    break;
                case 9:
                    SetSurf(b, upperSurf, 0.55f);
                    AddRooftopStairHut(b, new Vector3(hw * 0.30f, mainRoofY, -hd * 0.24f), baseBrick, paleBrick, darkBrick);
                    AddRooftopWaterTank(b, new Vector3(-hw * 0.44f, mainRoofY, -hd * 0.26f));
                    AddRooftopPlantPot(db, new Vector3(-hw * 0.35f, mainRoofY, hd * 0.34f), 1.0f);
                    break;
            }

            SetSurf(b, 0);
            if (detail != null) SetSurf(detail, 0);
            return FinishSplitMeshes("BaghdadiHouse_" + variant, b, detail);
            }
            finally
            {
                _activeDetail = prevDetail;
            }
        }

        /// <summary>
        /// Weathered coursed brick courtyard garden wall (6.6 m wide, 2.85 m tall) with studded
        /// arched wooden gate and stone coping — fills terrace gaps with date palms rising behind.
        /// </summary>
        static Mesh BuildCourtyardWallGap(int variant)
        {
            var b = new SceneryMeshBuilder();
            int seed = 32500 + variant * 311;
            float hw = CourtyardGapWidth * 0.5f;
            float hd = 0.38f;
            float wallH = 2.65f + (variant % 2) * 0.28f;

            int palIdx = (variant * 3 + 1) % FacadePalette.Length;
            Color baseBrick = FacadePalette[palIdx];
            Color paleBrick = Color.Lerp(baseBrick, BrickPale, 0.55f);
            Color darkBrick = Color.Lerp(baseBrick, BrickMortar, 0.48f);
            Color dampBase  = Color.Lerp(baseBrick, DampBaseCol, 0.68f);

            int groundSurf, upperSurf;
            GetHouseWallSurfaces(palIdx, out groundSurf, out upperSurf);

            // 4-course brick wall body with damp weathered base.
            SetSurf(b, groundSurf, 0.55f);
            AddCoursedBrickBody(b, CourtyardGapWidth, hd * 2f, wallH, 4, baseBrick, paleBrick, darkBrick, dampBase, seed);

            // Pale plaster patch on one flank + overhanging stone coping + corner brick piers.
            SetSurf(b, RealLook.WornPlaster, 0.55f);
            AddFacadeQuad(b, -hw + 0.45f, -1.15f, 1.05f, 2.05f, hd + 0.025f, PlasterCol, Color.Lerp(PlasterCol, baseBrick, 0.35f));
            SetSurf(b, RealLook.StoneBlock, 0.55f);
            AddAxisBox(b, -hw - 0.06f, hw + 0.06f, wallH, wallH + 0.16f, -hd - 0.06f, hd + 0.07f, darkBrick, paleBrick, BrickPale);
            SetSurf(b, groundSurf, 0.55f);
            AddAxisBox(b, -hw - 0.08f, -hw + 0.52f, -0.35f, wallH + 0.38f, -hd - 0.08f, hd + 0.08f, dampBase, baseBrick, BrickPale);
            AddAxisBox(b,  hw - 0.52f,  hw + 0.08f, -0.35f, wallH + 0.38f, -hd - 0.08f, hd + 0.08f, dampBase, baseBrick, BrickPale);

            // Central arched wooden courtyard gate with brass/iron studs!
            AddStuddedDoubleDoor(b, 0f, 0f, hd, 1.55f, 2.25f, paleBrick, darkBrick);

            SetSurf(b, 0);
            return b.ToMesh("CourtyardWallGap_" + variant);
        }

        /// <summary>
        /// Dense multi-wing Baghdadi courtyard compound (U-shaped / hollow-square around a paved
        /// inner courtyard) with varied 1-3 storey wing heights, pale-cream to tan brick tints,
        /// projecting shanasheel bays, and rooftop details (water tank, stair hut, draped parapet rug,
        /// potted plants). Designed for authentic old-Baghdad density from aerial &amp; elevated views.
        /// </summary>
        static Mesh BuildCourtyardBlock(int variant)
        {
            var b = new SceneryMeshBuilder();
            SceneryMeshBuilder detail = SceneryMeshBuilder.BakeSurfaces ? new SceneryMeshBuilder() : null;
            SceneryMeshBuilder db = detail ?? b;
            CourtyardSpec spec = CourtyardSpecs[variant];
            int seed = 36000 + variant * 617;

            float hw = spec.Width * 0.5f;
            float hd = spec.Depth * 0.5f;

            // Define inner courtyard opening (~9-11 m square) offset slightly for organic urban rhythm.
            float cw = spec.Width * 0.42f;
            float cd = spec.Depth * 0.42f;
            float cx = spec.InnerOffsetX;
            float cz = spec.InnerOffsetZ;
            float cMinX = cx - cw * 0.5f;
            float cMaxX = cx + cw * 0.5f;
            float cMinZ = cz - cd * 0.5f;
            float cMaxZ = cz + cd * 0.5f;

            // Warm paved courtyard floor sitting inside the walled compound.
            SetSurf(b, RealLook.SandyGround, 0.4f);
            b.AddFlatQuad(
                new Vector3(cMinX - 0.2f, 0.04f, cMinZ - 0.2f),
                new Vector3(cMinX - 0.2f, 0.04f, cMaxZ + 0.2f),
                new Vector3(cMaxX + 0.2f, 0.04f, cMaxZ + 0.2f),
                new Vector3(cMaxX + 0.2f, 0.04f, cMinZ - 0.2f),
                CourtyardFloorCol, CourtyardFloorCol, Color.Lerp(CourtyardFloorCol, BrickPale, 0.22f), CourtyardFloorCol);

            // Pick 4 distinct but harmonious facade tints and 4 varied wing heights (1 to 3 storeys!).
            int idxNorth = (variant * 2 + 0) % FacadePalette.Length;
            int idxSouth = (variant * 2 + 3) % FacadePalette.Length;
            int idxWest  = (variant * 2 + 6) % FacadePalette.Length;
            int idxEast  = (variant * 2 + 8) % FacadePalette.Length;

            Color cNorth = FacadePalette[idxNorth];
            Color cSouth = FacadePalette[idxSouth];
            Color cWest  = FacadePalette[idxWest];
            Color cEast  = FacadePalette[idxEast];

            int gNorth, uNorth, gSouth, uSouth, gWest, uWest, gEast, uEast;
            GetHouseWallSurfaces(idxNorth, out gNorth, out uNorth);
            GetHouseWallSurfaces(idxSouth, out gSouth, out uSouth);
            GetHouseWallSurfaces(idxWest, out gWest, out uWest);
            GetHouseWallSurfaces(idxEast, out gEast, out uEast);

            float hNorth = variant % 2 == 0 ? spec.MaxHeight : spec.MaxHeight * 0.78f;         // 2.5-3 storeys
            float hSouth = variant % 3 == 0 ? 4.8f : (variant % 3 == 1 ? 8.2f : 7.4f);         // 1-2 storeys
            float hWest  = variant % 2 == 0 ? 7.6f : spec.MaxHeight;                           // 2-3 storeys
            float hEast  = (variant == 1 || variant == 4) ? 3.1f : (variant % 2 == 0 ? 8.8f : 5.2f); // low wall or 1-2 storeys

            // Wing 1: North (+Z) wing spanning full width.
            SetSurf(b, gNorth, 0.55f);
            AddCompoundWing(b, -hw, hw, cMaxZ, hd, hNorth, cNorth, seed + 11,
                withShanasheelFront: true, shanasheelFaceDir: 1, parapetStyle: variant % 3);

            // Wing 2: South (-Z) wing spanning full width.
            SetSurf(b, gSouth, 0.55f);
            AddCompoundWing(b, -hw, hw, -hd, cMinZ, hSouth, cSouth, seed + 23,
                withShanasheelFront: hSouth > 6.5f, shanasheelFaceDir: -1, parapetStyle: (variant + 1) % 3);

            // Wing 3: West (-X) wing bridging between South and North wings.
            SetSurf(b, gWest, 0.55f);
            AddCompoundWing(b, -hw, cMinX, cMinZ, cMaxZ, hWest, cWest, seed + 37,
                withShanasheelFront: false, shanasheelFaceDir: 0, parapetStyle: (variant + 2) % 3);

            // Wing 4: East (+X) wing (either full house wing or lower courtyard wall creating U-shape!).
            if (hEast > 4.0f)
            {
                SetSurf(b, gEast, 0.55f);
                AddCompoundWing(b, cMaxX, hw, cMinZ, cMaxZ, hEast, cEast, seed + 53,
                    withShanasheelFront: false, shanasheelFaceDir: 0, parapetStyle: 0);
            }
            else
            {
                // Low enclosing courtyard wall on East side (U-shaped courtyard compound!).
                Color pEast = Color.Lerp(cEast, BrickPale, 0.45f);
                SetSurf(b, gEast, 0.55f);
                AddAxisBox(b, hw - 0.85f, hw, -0.35f, hEast, cMinZ, cMaxZ, DampBaseCol, cEast, pEast);
                SetSurf(b, RealLook.StoneBlock, 0.55f);
                AddAxisBox(b, hw - 0.92f, hw + 0.08f, hEast, hEast + 0.14f, cMinZ, cMaxZ, cEast, pEast, BrickPale);
            }

            // Rooftop details across the compound wings (super readable from View 4 aerial camera!).
            // 1. Brick stair hut on the tallest wing.
            float hutX = (variant % 2 == 0) ? (-hw * 0.46f) : (hw * 0.42f);
            float hutZ = (cMaxZ + hd) * 0.5f;
            SetSurf(b, uNorth, 0.55f);
            AddRooftopStairHut(b, new Vector3(hutX, hNorth, hutZ), cNorth, Color.Lerp(cNorth, BrickPale, 0.5f), Color.Lerp(cNorth, BrickDark, 0.5f));

            // 2. Rooftop galvanized water tank on West or South wing.
            AddRooftopWaterTank(b, new Vector3((-hw + cMinX) * 0.5f, hWest, cz));

            // 3. Draped parapet rug seated flush on the north wing parapet cap (clear of stepped merlon!).
            float northParapetH = 0.72f + ((variant % 3) == 1 ? 0.12f : 0f);
            float rugX = (variant % 2 == 0) ? (hw * 0.62f) : (-hw * 0.62f);
            AddParapetRug(db, rugX, hNorth + northParapetH, hd, 2.05f, 1.75f, variant & 1, corniceClear: 0.06f);

            // 4. Potted terrace plants on South & North roofs.
            AddRooftopPlantPot(db, new Vector3(-hw * 0.32f, hSouth, (-hd + cMinZ) * 0.5f), 1.05f);
            AddRooftopPlantPot(db, new Vector3( hw * 0.25f, hNorth, (cMaxZ + hd) * 0.5f), 0.95f);

            SetSurf(b, 0);
            if (detail != null) SetSurf(detail, 0);
            return FinishSplitMeshes("CourtyardBlock_" + variant, b, detail);
        }

        static void AddCompoundWing(SceneryMeshBuilder b, float x0, float x1, float z0, float z1, float h,
                                    Color baseBrick, int seed, bool withShanasheelFront, int shanasheelFaceDir,
                                    int parapetStyle)
        {
            int groundSurf = b.Surface > 0 ? b.Surface : RealLook.YellowBrick;
            int upperSurf = (groundSurf == RealLook.WornPlaster && h > 5.2f) ? RealLook.Plaster : groundSurf;
            Color pale = Color.Lerp(baseBrick, BrickPale, 0.50f);
            Color dark = Color.Lerp(baseBrick, BrickMortar, 0.45f);
            Color damp = Color.Lerp(baseBrick, DampBaseCol, 0.65f);

            // Lean coursed brick volume with damp-to-brick gradient + flat roof terrace (skip hidden 0.4 m split on 2nd-row wings in real mode).
            bool bake = SceneryMeshBuilder.BakeSurfaces;
            AddWalledRoofBox(b, x0, x1, -0.45f, h, z0, z1, damp, baseBrick, RoofDeckCol, groundSurf, upperSurf, RealLook.SandyGround, 0.4f, groundSplit: !bake);

            // Lean perimeter parapet rim (omits hidden inner faces and unseen top coping on 2nd-row wings in real mode).
            float ph = 0.72f + (parapetStyle == 1 ? 0.12f : 0f);
            SetSurf(b, upperSurf, 0.55f);
            AddLeanParapetRim(b, x0, x1, z0, z1, h, ph, 0.34f, dark, baseBrick, pale, omitTopCoping: bake);

            if (parapetStyle == 1)
            {
                float midX = (x0 + x1) * 0.5f;
                float stepHW = (x1 - x0) * 0.22f;
                SetSurf(b, upperSurf, 0.55f);
                AddAxisBox(b, midX - stepHW, midX + stepHW, h + ph, h + ph + 0.34f, z1 - 0.34f, z1 + 0.02f, baseBrick, pale, BrickPale);
            }

            // Simple dark-wood projecting shanasheel + dark window recesses on outer faces.
            float w = x1 - x0;
            float cx = (x0 + x1) * 0.5f;
            if (withShanasheelFront && shanasheelFaceDir != 0 && h > 6.2f)
            {
                Color wDark, wMid, wLit, wBleach;
                RealWoodColors(out wDark, out wMid, out wLit, out wBleach);
                float bayW = Mathf.Clamp(w * 0.30f, 3.2f, 5.8f);
                float bayY = 3.85f;
                float fz0 = shanasheelFaceDir > 0 ? z1 - 0.06f : z0 - 1.05f;
                float fz1 = shanasheelFaceDir > 0 ? z1 + 1.05f : z0 + 0.06f;
                SetSurf(b, RealLook.Planks, SceneryMeshBuilder.BakeSurfaces ? 0.35f : 0.25f);
                AddAxisBox(b, cx - bayW * 0.5f, cx + bayW * 0.5f, bayY, bayY + 2.35f, fz0, fz1,
                    SceneryMeshBuilder.BakeSurfaces ? wBleach : wDark, wMid, wLit, includeBottom: true);
                if (shanasheelFaceDir > 0)
                {
                    SetSurf(b, 0, 0f, false, 0.35f);
                    AddFacadeQuad(b, cx - w * 0.38f, cx - w * 0.26f, 1.3f, 2.7f, z1 + 0.03f, RecessDark, RecessWarm);
                    AddFacadeQuad(b, cx + w * 0.26f, cx + w * 0.38f, 1.3f, 2.7f, z1 + 0.03f, RecessDark, RecessWarm);
                }
            }
        }

        /// <summary>
        /// Varied 1-3 storey Baghdadi town house (~95-120 tris) for dense second-row infill and
        /// far Tigris riverbank terraces, with distinct facade colour, coursing and rooftop details.
        /// </summary>
        static Mesh BuildSimpleTownHouse(int variant)
        {
            var b = new SceneryMeshBuilder();
            bool bake = SceneryMeshBuilder.BakeSurfaces;
            SceneryMeshBuilder detail = bake ? new SceneryMeshBuilder() : null;
            SceneryMeshBuilder db = detail ?? b;

            float[] ws = { 10.6f, 13.6f,  8.8f, 12.0f,  9.6f, 11.4f };
            float[] ds = {  8.4f,  9.8f,  7.8f,  9.0f,  8.2f,  8.8f };
            float[] hs = {  7.6f, 10.6f,  4.8f,  9.0f,  6.8f, 11.4f };

            float w = ws[variant];
            float d = ds[variant];
            float h = hs[variant];
            float hw = w * 0.5f;
            float hd = d * 0.5f;

            int palIdx = (variant * 2 + 1) % FacadePalette.Length;
            Color brick = FacadePalette[palIdx];
            Color pale  = Color.Lerp(brick, BrickPale, 0.50f);
            Color dark  = Color.Lerp(brick, BrickMortar, 0.45f);
            Color damp  = Color.Lerp(brick, DampBaseCol, 0.65f);

            int groundSurf, upperSurf;
            GetHouseWallSurfaces(palIdx, out groundSurf, out upperSurf);
            if (variant == 4) { groundSurf = RealLook.WornPlaster; upperSurf = RealLook.Plaster; }

            // Lean brick body with damp base gradient + flat roof terrace (skip unseen 0.4 m split on 2nd-row infill).
            AddWalledRoofBox(b, -hw, hw, -0.45f, h, -hd, hd, damp, brick, RoofDeckCol, groundSurf, upperSurf, RealLook.SandyGround, 0.4f, groundSplit: !bake);

            // Subtle plaster patch & brick frieze line on front (+Z).
            SetSurf(b, RealLook.WornPlaster, 0.55f);
            AddFacadeQuad(b, -hw * 0.72f, -hw * 0.34f, h * 0.34f, h * 0.56f, hd + 0.025f, PlasterCol, Color.Lerp(PlasterCol, brick, 0.4f));
            SetSurf(b, RealLook.PaleBrick, 0.55f);
            AddFacadeQuad(b, -hw, hw, h - 0.34f, h - 0.12f, hd + 0.02f, dark, dark);

            // Lean flat roof parapet rim (varied plain/stepped; omit unseen parapet tops on 2nd-row houses in real mode).
            float ph = 0.74f;
            SetSurf(b, upperSurf, 0.55f);
            AddLeanParapetRim(b, -hw, hw, -hd, hd, h, ph, 0.34f, dark, brick, pale, omitTopCoping: bake);
            if (variant % 2 == 1)
                AddAxisBox(b, -hw * 0.34f, hw * 0.34f, h + ph, h + ph + 0.32f, hd - 0.34f, hd + 0.04f, brick, pale, BrickPale);

            // Projecting dark-wood shanasheel box on 2-3 storey variants + front dark windows.
            if (h > 6.0f)
            {
                Color wDark, wMid, wLit, wBleach;
                RealWoodColors(out wDark, out wMid, out wLit, out wBleach);
                float bayW = w * 0.44f;
                SetSurf(b, RealLook.Planks, bake ? 0.35f : 0.25f);
                AddAxisBox(b, -bayW * 0.5f, bayW * 0.5f, h * 0.48f, h * 0.48f + 2.25f, hd - 0.05f, hd + 1.00f,
                    bake ? wBleach : wDark, wMid, wLit, includeBottom: true);
            }
            SetSurf(b, 0, 0f, false, 0.35f);
            AddFacadeQuad(b, -hw * 0.62f, -hw * 0.36f, 1.15f, 2.65f, hd + 0.03f, RecessDark, RecessWarm);
            AddFacadeQuad(b,  hw * 0.36f,  hw * 0.62f, 1.15f, 2.65f, hd + 0.03f, RecessDark, RecessWarm);

            // Rooftop details so every far-bank & second-row roof feels lived-in from the air!
            if (variant == 0 || variant == 3)
                AddRooftopWaterTank(b, new Vector3(hw * 0.32f, h, -hd * 0.20f));
            if (variant == 1 || variant == 5)
            {
                SetSurf(b, upperSurf, 0.55f);
                AddRooftopStairHut(b, new Vector3(-hw * 0.30f, h, -hd * 0.18f), brick, pale, dark);
            }
            if (variant == 2 || variant == 4)
                AddParapetRug(db, -hw * 0.15f, h + ph, hd, 1.95f, 1.60f, variant & 1, corniceClear: 0.06f);
            AddRooftopPlantPot(db, new Vector3(hw * 0.36f, h, hd * 0.24f), 0.92f);

            SetSurf(b, 0);
            if (detail != null) SetSurf(detail, 0);
            return FinishSplitMeshes("SimpleTownHouse_" + variant, b, detail);
        }

        // ---- Architectural Detail Sub-Builders ----------------------------------------------

        static void AddWalledRoofBox(SceneryMeshBuilder b, float x0, float x1, float y0, float y1, float z0, float z1,
                                     Color sideBot, Color sideTop, Color topCol,
                                     int groundSurf, int upperSurf, int roofSurf, float roofTint, bool groundSplit)
        {
            if (!SceneryMeshBuilder.BakeSurfaces)
            {
                AddAxisBox(b, x0, x1, y0, y1, z0, z1, sideBot, sideTop, topCol);
                return;
            }

            // Roof deck top (+Y)
            SetSurf(b, roofSurf, roofTint);
            b.AddFlatQuad(
                new Vector3(x0, y1, z0), new Vector3(x0, y1, z1),
                new Vector3(x1, y1, z1), new Vector3(x1, y1, z0),
                topCol, topCol, topCol, topCol);

            // Split walls vertically for ground occlusion (<= 0.4 m) and ground/upper surface transition (~3.5 m).
            float[] splits = new float[4];
            int count = 0;
            splits[count++] = y0;
            if (groundSplit && y0 < 0.40f && y1 > 0.45f)
                splits[count++] = 0.40f;
            if (groundSurf != upperSurf && y0 < 3.45f && y1 > 3.85f)
                splits[count++] = 3.55f;
            splits[count++] = y1;

            float invSpan = 1f / Mathf.Max(0.01f, y1 - y0);
            for (int s = 0; s < count - 1; s++)
            {
                float sy0 = splits[s];
                float sy1 = splits[s + 1];
                float t0 = Mathf.Clamp01((sy0 - y0) * invSpan);
                float t1 = Mathf.Clamp01((sy1 - y0) * invSpan);
                Color c0 = Color.Lerp(sideBot, sideTop, t0);
                Color c1 = Color.Lerp(sideBot, sideTop, t1);

                int surf = (sy0 >= 3.45f) ? upperSurf : groundSurf;
                float shade = (groundSplit && sy1 <= 0.42f) ? 0.35f : 0f;
                SetSurf(b, surf, 0.55f, false, shade);

                b.AddFlatQuad(new Vector3(x1, sy0, z0), new Vector3(x1, sy1, z0), new Vector3(x1, sy1, z1), new Vector3(x1, sy0, z1), c0, c1, c1, c0);
                b.AddFlatQuad(new Vector3(x0, sy0, z1), new Vector3(x0, sy1, z1), new Vector3(x0, sy1, z0), new Vector3(x0, sy0, z0), c0, c1, c1, c0);
                b.AddFlatQuad(new Vector3(x1, sy0, z1), new Vector3(x1, sy1, z1), new Vector3(x0, sy1, z1), new Vector3(x0, sy0, z1), c0, c1, c1, c0);
                b.AddFlatQuad(new Vector3(x0, sy0, z0), new Vector3(x0, sy1, z0), new Vector3(x1, sy1, z0), new Vector3(x1, sy0, z0), c0, c1, c1, c0);
            }
        }

        static void AddCoursedBrickBody(SceneryMeshBuilder b, float w, float d, float h, int courses,
                                        Color baseBrick, Color paleBrick, Color darkBrick, Color dampBase, int seed)
        {
            int groundSurf = b.Surface > 0 ? b.Surface : RealLook.YellowBrick;
            int upperSurf = (groundSurf == RealLook.WornPlaster && h > 5.2f) ? RealLook.Plaster : groundSurf;
            float hw = w * 0.5f;
            float hd = d * 0.5f;
            const int frontCols = 3;

            if (SceneryMeshBuilder.BakeSurfaces)
            {
                // Photo surfaces carry the brick coursing: use lean flat vertical bands so adjacent quads weld cleanly,
                // keeping the 0.40 m ground occlusion band, irregular damp base, ground/upper transition & 1-quad rear silhouette.
                float[] ys = new float[5];
                int yCount = 0;
                ys[yCount++] = -0.45f;
                if (h > 0.50f) ys[yCount++] = 0.40f;
                if (h > 2.25f) ys[yCount++] = 1.95f;
                if (groundSurf != upperSurf && h > 4.00f) ys[yCount++] = 3.55f;
                ys[yCount++] = h;

                // Front (+Z): 3 columns x 3..4 flat bands with irregular damp dark base.
                for (int s = 0; s < yCount - 1; s++)
                {
                    float y0 = ys[s];
                    float y1 = ys[s + 1];
                    int surf = (y0 >= 3.45f) ? upperSurf : groundSurf;
                    float shade = (y1 <= 0.42f) ? 0.35f : 0f;
                    SetSurf(b, surf, 0.55f, false, shade);

                    Color bandBot = (s % 2 == 0) ? Color.Lerp(baseBrick, darkBrick, 0.08f) : baseBrick;
                    Color bandTop = (s % 2 == 0) ? baseBrick : Color.Lerp(baseBrick, paleBrick, 0.06f);

                    for (int col = 0; col < frontCols; col++)
                    {
                        float fx0 = Mathf.Lerp(-hw, hw, col / (float)frontCols);
                        float fx1 = Mathf.Lerp(-hw, hw, (col + 1) / (float)frontCols);

                        float dampTopL = 1.05f + 0.85f * SceneryNoise.Fbm2D(fx0 * 0.55f + seed * 0.13f, seed * 0.07f, 2, seed + 83);
                        float dampTopR = 1.05f + 0.85f * SceneryNoise.Fbm2D(fx1 * 0.55f + seed * 0.13f, seed * 0.07f, 2, seed + 83);

                        float d0L = 1f - SceneryNoise.SmoothStep(0.15f, dampTopL, y0);
                        float d0R = 1f - SceneryNoise.SmoothStep(0.15f, dampTopR, y0);
                        float d1L = 1f - SceneryNoise.SmoothStep(0.15f, dampTopL, y1);
                        float d1R = 1f - SceneryNoise.SmoothStep(0.15f, dampTopR, y1);

                        Color cBotL = d0L > 0.01f ? Color.Lerp(bandBot, dampBase, d0L * 0.85f) : bandBot;
                        Color cBotR = d0R > 0.01f ? Color.Lerp(bandBot, dampBase, d0R * 0.85f) : bandBot;
                        Color cTopL = d1L > 0.01f ? Color.Lerp(bandTop, dampBase, d1L * 0.72f) : bandTop;
                        Color cTopR = d1R > 0.01f ? Color.Lerp(bandTop, dampBase, d1R * 0.72f) : bandTop;

                        b.AddFlatQuad(
                            new Vector3(fx1, y0, hd), new Vector3(fx1, y1, hd),
                            new Vector3(fx0, y1, hd), new Vector3(fx0, y0, hd),
                            cBotR, cTopR, cTopL, cBotL);
                    }
                }

                // Sides (+X, -X): same lean bands with irregular damp base.
                float dampTopA = 1.05f + 0.80f * SceneryNoise.Fbm2D(seed * 0.11f, -hd * 0.45f, 2, seed + 97);
                float dampTopB = 1.05f + 0.80f * SceneryNoise.Fbm2D(seed * 0.11f,  hd * 0.45f, 2, seed + 97);
                for (int s = 0; s < yCount - 1; s++)
                {
                    float y0 = ys[s];
                    float y1 = ys[s + 1];
                    int surf = (y0 >= 3.45f) ? upperSurf : groundSurf;
                    float shade = (y1 <= 0.42f) ? 0.35f : 0f;
                    SetSurf(b, surf, 0.55f, false, shade);

                    Color cBot = Color.Lerp(baseBrick, darkBrick, 0.06f);
                    Color cTop = baseBrick;
                    Color bA = Color.Lerp(cBot, dampBase, (1f - SceneryNoise.SmoothStep(0.15f, dampTopA, y0)) * 0.85f);
                    Color bB = Color.Lerp(cBot, dampBase, (1f - SceneryNoise.SmoothStep(0.15f, dampTopB, y0)) * 0.85f);
                    Color tA = Color.Lerp(cTop, dampBase, (1f - SceneryNoise.SmoothStep(0.15f, dampTopA, y1)) * 0.72f);
                    Color tB = Color.Lerp(cTop, dampBase, (1f - SceneryNoise.SmoothStep(0.15f, dampTopB, y1)) * 0.72f);

                    b.AddFlatQuad(new Vector3(hw, y0, -hd), new Vector3(hw, y1, -hd), new Vector3(hw, y1, hd), new Vector3(hw, y0, hd), bA, tA, tB, bB);
                    b.AddFlatQuad(new Vector3(-hw, y0, hd), new Vector3(-hw, y1, hd), new Vector3(-hw, y1, -hd), new Vector3(-hw, y0, -hd), bB, tB, tA, bA);
                }

                // Back (-Z): single 2-tri, 4-vert shadow-silhouette quad (unseen from road, prevents shadow leaks).
                SetSurf(b, upperSurf, 0.55f, false, 0f);
                b.AddFlatQuad(
                    new Vector3(-hw, -0.45f, -hd), new Vector3(-hw, h, -hd),
                    new Vector3( hw, h, -hd), new Vector3( hw, -0.45f, -hd),
                    dampBase, baseBrick, baseBrick, dampBase);
                return;
            }

            float bandH = h / courses;

            // Front (+Z): coursed horizontal bands x 3 columns for rich vertex-colour brick texture & damp base (exact unbaked path).
            for (int c = 0; c < courses; c++)
            {
                float y0 = (c == 0) ? -0.45f : (c * bandH);
                float y1 = (c + 1) * bandH;

                float j0 = (SceneryNoise.Hash(seed, c, 3) - 0.5f) * 0.042f;
                float j1 = (SceneryNoise.Hash(seed, c + 1, 3) - 0.5f) * 0.042f;
                float z0 = hd + j0;
                float z1 = hd + j1;

                float hCourse = SceneryNoise.Hash(seed, c, 19);
                Color courseCol = (c % 2 == 0)
                    ? Color.Lerp(baseBrick, paleBrick, 0.12f + hCourse * 0.18f)
                    : Color.Lerp(baseBrick, darkBrick, 0.16f + (1f - hCourse) * 0.18f);

                for (int col = 0; col < frontCols; col++)
                {
                    float fx0 = Mathf.Lerp(-hw, hw, col / (float)frontCols);
                    float fx1 = Mathf.Lerp(-hw, hw, (col + 1) / (float)frontCols);

                    float patchRoll = SceneryNoise.Hash(seed + col * 31, c, 47);
                    Color cellCol = patchRoll < 0.22f
                        ? Color.Lerp(courseCol, darkBrick, 0.34f)
                        : (patchRoll > 0.78f ? Color.Lerp(courseCol, paleBrick, 0.32f) : courseCol);

                    Color baseBot = Color.Lerp(cellCol, darkBrick, 0.28f);
                    Color baseTop = cellCol;

                    float damp0 = 1f - SceneryNoise.SmoothStep(0.15f, 1.55f, y0);
                    float damp1 = 1f - SceneryNoise.SmoothStep(0.15f, 1.55f, y1);
                    Color cBot = baseBot;
                    Color cTop = baseTop;
                    if (damp0 > 0.01f) cBot = Color.Lerp(cBot, dampBase, damp0 * 0.85f);
                    if (damp1 > 0.01f) cTop = Color.Lerp(cTop, dampBase, damp1 * 0.72f);

                    b.AddFlatQuad(
                        new Vector3(fx1, y0, z0), new Vector3(fx1, y1, z1),
                        new Vector3(fx0, y1, z1), new Vector3(fx0, y0, z0),
                        cBot, cTop, cTop, cBot);
                }
            }

            // Sides (+X, -X): fewer horizontal bands (still coursed + damp base, lean tri count).
            int sideCourses = Mathf.Max(3, (courses + 1) / 2);
            float sideBandH = h / sideCourses;
            for (int c = 0; c < sideCourses; c++)
            {
                float y0 = (c == 0) ? -0.45f : (c * sideBandH);
                float y1 = (c + 1) * sideBandH;
                Color bandCol = (c % 2 == 0) ? baseBrick : Color.Lerp(baseBrick, darkBrick, 0.22f);
                Color cBot = Color.Lerp(bandCol, darkBrick, 0.24f);
                Color cTop = bandCol;

                float damp0 = 1f - SceneryNoise.SmoothStep(0.15f, 1.55f, y0);
                float damp1 = 1f - SceneryNoise.SmoothStep(0.15f, 1.55f, y1);
                if (damp0 > 0.01f) cBot = Color.Lerp(cBot, dampBase, damp0 * 0.85f);
                if (damp1 > 0.01f) cTop = Color.Lerp(cTop, dampBase, damp1 * 0.72f);

                // Right (+X)
                b.AddFlatQuad(
                    new Vector3(hw, y0, -hd), new Vector3(hw, y1, -hd),
                    new Vector3(hw, y1,  hd), new Vector3(hw, y0,  hd),
                    cBot, cTop, cTop, cBot);
                // Left (-X)
                b.AddFlatQuad(
                    new Vector3(-hw, y0,  hd), new Vector3(-hw, y1,  hd),
                    new Vector3(-hw, y1, -hd), new Vector3(-hw, y0, -hd),
                    cBot, cTop, cTop, cBot);
            }

            // Back (-Z): 2 bands (damp base + upper wall) to keep triangle count lean.
            float backSplit = Mathf.Min(1.55f, h * 0.32f);
            Color backMid = Color.Lerp(baseBrick, darkBrick, 0.22f);
            Color backUpperBot = Color.Lerp(baseBrick, darkBrick, 0.16f);
            SetSurf(b, groundSurf, 0.55f, false, 0f);
            b.AddFlatQuad(
                new Vector3(-hw, -0.45f, -hd), new Vector3(-hw, backSplit, -hd),
                new Vector3( hw, backSplit, -hd), new Vector3( hw, -0.45f, -hd),
                dampBase, backMid, backMid, dampBase);
            SetSurf(b, upperSurf, 0.55f, false, 0f);
            b.AddFlatQuad(
                new Vector3(-hw, backSplit, -hd), new Vector3(-hw, h, -hd),
                new Vector3( hw, h, -hd), new Vector3( hw, backSplit, -hd),
                backUpperBot, baseBrick, baseBrick, backUpperBot);
        }

        static void AddFacadeWeatheringPatches(SceneryMeshBuilder b, float hw, float hd, float h,
                                               Color baseBrick, int seed)
        {
            Color darkPatchCol = Color.Lerp(baseBrick, BrickDark, 0.56f);
            Color plasterPatch = Color.Lerp(baseBrick, PlasterCol, 0.62f);

            // 2 darker weathered brick patches (RedBrick) + 2 pale lime-plaster patches (WornPlaster).
            float zP = hd + 0.036f;
            float p1X = -hw + 0.35f + SceneryNoise.Hash(seed, 1, 5) * 0.7f;
            float p1Y = 2.65f + SceneryNoise.Hash(seed, 2, 7) * 0.65f;
            if (p1Y + 0.72f < h - 0.55f)
            {
                SetSurf(b, RealLook.RedBrick, 0.55f);
                AddFacadeQuad(b, p1X, p1X + 1.45f, p1Y, p1Y + 0.68f, zP, darkPatchCol, Color.Lerp(darkPatchCol, baseBrick, 0.35f));
            }

            float p2X = hw - 1.85f - SceneryNoise.Hash(seed, 3, 11) * 0.6f;
            float p2Y = 1.95f + SceneryNoise.Hash(seed, 4, 13) * 0.85f;
            if (p2Y + 0.85f < h - 0.55f)
            {
                SetSurf(b, RealLook.WornPlaster, 0.55f);
                AddFacadeQuad(b, p2X, p2X + 1.50f, p2Y, p2Y + 0.82f, zP, plasterPatch, Color.Lerp(plasterPatch, baseBrick, 0.25f));
            }

            if (h > 6.5f)
            {
                float p3X = -hw + 0.45f + SceneryNoise.Hash(seed, 5, 17) * 1.1f;
                float p3Y = h - 2.05f;
                SetSurf(b, RealLook.WornPlaster, 0.55f);
                AddFacadeQuad(b, p3X, p3X + 1.55f, p3Y, p3Y + 0.75f, zP, plasterPatch, Color.Lerp(plasterPatch, baseBrick, 0.30f));

                float p4X = hw - 1.90f;
                float p4Y = h - 1.65f;
                SetSurf(b, RealLook.RedBrick, 0.55f);
                AddFacadeQuad(b, p4X, p4X + 1.35f, p4Y, p4Y + 0.60f, zP, darkPatchCol, Color.Lerp(darkPatchCol, baseBrick, 0.25f));
            }
        }

        static void AddDecorativeBrickFrieze(SceneryMeshBuilder b, float minX, float maxX, float yBot, float faceZ,
                                             Color baseBrick, Color paleBrick, Color darkBrick)
        {
            float span = maxX - minX;
            // Recessed dark shadow channel running under the cornice (under eaves -> SurfaceShade 0.35).
            SetSurf(b, RealLook.PaleBrick, 0.55f, false, 0.35f);
            AddFacadeQuad(b, minX, maxX, yBot, yBot + 0.22f, faceZ + 0.032f, darkBrick, Color.Lerp(darkBrick, BrickDark, 0.35f));

            // Projecting dentil / corbelled sawtooth brick teeth across the roofline (lean 4-6 dentils).
            SetSurf(b, RealLook.PaleBrick, 0.55f, false, 0f);
            int dentils = Mathf.Clamp(Mathf.RoundToInt(span / 1.85f), 4, 6);
            float step = (span - 0.50f) / dentils;
            for (int i = 0; i < dentils; i++)
            {
                float cx = minX + 0.25f + (i + 0.5f) * step;
                AddFacadeBar(b, cx - 0.28f, cx + 0.28f, yBot + 0.04f, yBot + 0.28f, faceZ + 0.01f, faceZ + 0.14f,
                    darkBrick, paleBrick);
            }

            // Crisp continuous overhanging cornice band crowning the frieze.
            SetSurf(b, RealLook.StoneBlock, 0.55f, false, 0f);
            AddFacadeBar(b, minX - 0.06f, maxX + 0.06f, yBot + 0.28f, yBot + 0.46f, faceZ, faceZ + 0.17f,
                baseBrick, BrickPale);
        }

        static void AddSetbackVolume(SceneryMeshBuilder b, float x0, float x1, float y0, float y1, float z0, float z1,
                                     Color baseBrick, Color paleBrick, Color darkBrick)
        {
            int wallSurf = b.Surface > 0 ? b.Surface : RealLook.YellowBrick;
            AddWalledRoofBox(b, x0, x1, y0 - 0.06f, y1, z0, z1, Color.Lerp(baseBrick, darkBrick, 0.24f),
                Color.Lerp(baseBrick, paleBrick, 0.16f), RoofDeckCol, wallSurf, wallSurf, RealLook.SandyGround, 0.4f, groundSplit: false);
        }

        /// <summary>Lean perimeter parapet rim (outer faces + optional top coping strips; omits hidden interior faces).</summary>
        static void AddLeanParapetRim(SceneryMeshBuilder b, float x0, float x1, float z0, float z1,
                                      float roofY, float parapetH, float pt,
                                      Color darkBrick, Color baseBrick, Color topCol, bool omitTopCoping = false)
        {
            float y0 = roofY - 0.04f;
            float y1 = roofY + parapetH;
            // 4 outer faces (front +Z, back -Z, right +X, left -X)
            b.AddFlatQuad(new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), new Vector3(x0, y0, z1), darkBrick, baseBrick, baseBrick, darkBrick);
            b.AddFlatQuad(new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0), darkBrick, baseBrick, baseBrick, darkBrick);
            b.AddFlatQuad(new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1), darkBrick, baseBrick, baseBrick, darkBrick);
            b.AddFlatQuad(new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), new Vector3(x0, y0, z0), darkBrick, baseBrick, baseBrick, darkBrick);
            if (omitTopCoping) return;
            // 4 top coping faces (+Y)
            b.AddFlatQuad(new Vector3(x0, y1, z1 - pt), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z1 - pt), topCol, topCol, topCol, topCol);
            b.AddFlatQuad(new Vector3(x0, y1, z0), new Vector3(x0, y1, z0 + pt), new Vector3(x1, y1, z0 + pt), new Vector3(x1, y1, z0), topCol, topCol, topCol, topCol);
            b.AddFlatQuad(new Vector3(x0, y1, z0 + pt), new Vector3(x0, y1, z1 - pt), new Vector3(x0 + pt, y1, z1 - pt), new Vector3(x0 + pt, y1, z0 + pt), topCol, topCol, topCol, topCol);
            b.AddFlatQuad(new Vector3(x1 - pt, y1, z0 + pt), new Vector3(x1 - pt, y1, z1 - pt), new Vector3(x1, y1, z1 - pt), new Vector3(x1, y1, z0 + pt), topCol, topCol, topCol, topCol);
        }

        static void AddHouseRoofAndParapet(SceneryMeshBuilder b, float x0, float x1, float z0, float z1,
                                           float roofY, float parapetH, int parapetStyle,
                                           Color baseBrick, Color paleBrick, Color darkBrick)
        {
            int parapetSurf = b.Surface > 0 ? b.Surface : RealLook.YellowBrick;
            bool bake = SceneryMeshBuilder.BakeSurfaces;
            float pt = 0.34f;
            // Recessed packed-clay flat roof terrace.
            SetSurf(b, RealLook.SandyGround, 0.4f);
            b.AddFlatQuad(
                new Vector3(x0 + pt, roofY - 0.03f, z0 + pt),
                new Vector3(x0 + pt, roofY - 0.03f, z1 - pt),
                new Vector3(x1 - pt, roofY - 0.03f, z1 - pt),
                new Vector3(x1 - pt, roofY - 0.03f, z0 + pt),
                RoofDeckCol, RoofDeckCol, RoofDeckCol, RoofDeckCol);

            if (parapetStyle == 2)
            {
                // Perforated brick parapet: lean lower rim + rhythmic open brick screen piers + overhanging top rail!
                float lowerH = parapetH * 0.48f;
                SetSurf(b, parapetSurf, 0.55f);
                AddLeanParapetRim(b, x0, x1, z0, z1, roofY, lowerH, pt, darkBrick, baseBrick, paleBrick, omitTopCoping: bake);
                // Side & back full height outer walls (keep perforated openings on the street-facing front!).
                float yLow = roofY + lowerH;
                float yTop = roofY + parapetH;
                b.AddFlatQuad(new Vector3(x0, yLow, z0), new Vector3(x0, yTop, z0), new Vector3(x1, yTop, z0), new Vector3(x1, yLow, z0), darkBrick, baseBrick, baseBrick, darkBrick);
                b.AddFlatQuad(new Vector3(x1, yLow, z0), new Vector3(x1, yTop, z0), new Vector3(x1, yTop, z1), new Vector3(x1, yLow, z1), darkBrick, baseBrick, baseBrick, darkBrick);
                b.AddFlatQuad(new Vector3(x0, yLow, z1), new Vector3(x0, yTop, z1), new Vector3(x0, yTop, z0), new Vector3(x0, yLow, z0), darkBrick, baseBrick, baseBrick, darkBrick);

                SetSurf(b, RealLook.StoneBlock, 0.55f);
                AddAxisBox(b, x0 - 0.05f, x1 + 0.05f, yTop - 0.08f, yTop + 0.10f, z1 - pt - 0.03f, z1 + 0.06f,
                    baseBrick, paleBrick, BrickPale);
                SetSurf(b, parapetSurf, 0.55f);
                int openings = Mathf.Clamp(Mathf.RoundToInt((x1 - x0) / 1.75f), 4, 6);
                for (int i = 0; i <= openings; i++)
                {
                    float px = Mathf.Lerp(x0 + 0.24f, x1 - 0.24f, i / (float)openings);
                    float pw = (i == 0 || i == openings) ? 0.24f : 0.16f;
                    AddFacadeBar(b, px - pw, px + pw, yLow, yTop - 0.08f, z1 - pt + 0.02f, z1, darkBrick, baseBrick);
                }
            }
            else
            {
                // Lean solid parapet perimeter + overhanging pale front coping bar.
                SetSurf(b, parapetSurf, 0.55f);
                AddLeanParapetRim(b, x0, x1, z0, z1, roofY, parapetH, pt, darkBrick, baseBrick, paleBrick, omitTopCoping: bake);
                SetSurf(b, RealLook.StoneBlock, 0.55f);
                AddAxisBox(b, x0 - 0.05f, x1 + 0.05f, roofY + parapetH, roofY + parapetH + 0.11f, z1 - pt - 0.03f, z1 + 0.06f,
                    baseBrick, paleBrick, BrickPale);

                if (parapetStyle == 1)
                {
                    // Stepped front parapet: raised central brick merlon + stepped corner piers!
                    float midX = (x0 + x1) * 0.5f;
                    float stepHW = (x1 - x0) * 0.24f;
                    SetSurf(b, parapetSurf, 0.55f);
                    AddAxisBox(b, midX - stepHW, midX + stepHW, roofY + parapetH + 0.06f, roofY + parapetH + 0.48f,
                        z1 - pt, z1 + 0.02f, baseBrick, paleBrick, BrickPale);
                    AddAxisBox(b, x0 - 0.04f, x0 + 0.58f, roofY + parapetH + 0.06f, roofY + parapetH + 0.32f,
                        z1 - pt, z1 + 0.04f, baseBrick, paleBrick, BrickPale);
                    AddAxisBox(b, x1 - 0.58f, x1 + 0.04f, roofY + parapetH + 0.06f, roofY + parapetH + 0.32f,
                        z1 - pt, z1 + 0.04f, baseBrick, paleBrick, BrickPale);
                }
            }
        }

        static void AddWoodenTerraceRailing(SceneryMeshBuilder b, float x0, float x1, float baseY, float zPos)
        {
            Color wDark, wMid, wLit, wBleach;
            RealWoodColors(out wDark, out wMid, out wLit, out wBleach);
            float tint = SceneryMeshBuilder.BakeSurfaces ? 0.35f : 0.25f;
            SetSurf(b, RealLook.Planks, tint, turn: false);
            AddAxisBox(b, x0, x1, baseY + 0.68f, baseY + 0.78f, zPos - 0.06f, zPos + 0.06f, wDark, wMid, wLit);
            SetSurf(b, RealLook.Planks, tint, turn: true);
            int posts = Mathf.Clamp(Mathf.RoundToInt((x1 - x0) / 1.15f), 5, 10);
            for (int i = 0; i < posts; i++)
            {
                float px = Mathf.Lerp(x0 + 0.10f, x1 - 0.10f, i / (float)(posts - 1));
                AddFacadeBar(b, px - 0.045f, px + 0.045f, baseY, baseY + 0.70f, zPos - 0.04f, zPos + 0.04f, wDark, wLit);
            }
        }

        /// <summary>Heavy wooden double door with arched brick surround, timber cross-rails and brass/iron studs.</summary>
        static void AddStuddedDoubleDoor(SceneryMeshBuilder b, float cx, float baseY, float faceZ,
                                         float width, float height, Color trimCol, Color darkBrick)
        {
            Color wDark, wMid, wLit, wBleach;
            RealWoodColors(out wDark, out wMid, out wLit, out wBleach);
            float woodTint = SceneryMeshBuilder.BakeSurfaces ? 0.35f : 0.25f;
            float hw = width * 0.5f;
            float springY = baseY + height * 0.68f;
            float jambW = 0.20f;
            float proj = 0.15f;

            // Stone threshold step + projecting brick jambs + 3-segment arch voussoirs.
            SetSurf(b, RealLook.StoneBlock, 0.55f, false, 0.35f);
            AddAxisBox(b, cx - hw - 0.24f, cx + hw + 0.24f, baseY - 0.12f, baseY + 0.15f, faceZ, faceZ + 0.32f,
                darkBrick, trimCol, BrickPale);
            SetSurf(b, RealLook.StoneBlock, 0.55f, false, 0f);
            AddFacadeBar(b, cx - hw - jambW, cx - hw, baseY, springY, faceZ - 0.02f, faceZ + proj, darkBrick, trimCol);
            AddFacadeBar(b, cx + hw, cx + hw + jambW, baseY, springY, faceZ - 0.02f, faceZ + proj, darkBrick, trimCol);
            AddFlatArchTrim(b, cx, springY, faceZ + proj * 0.5f, hw, hw + jambW, proj, 3, trimCol, darkBrick);

            // Heavy weathered-cedar double door panel + central vertical meeting stile + 2 cross-rails (inside reveal).
            float doorTop = springY + hw * 0.78f;
            float doorZ = faceZ + 0.048f;
            SetSurf(b, RealLook.Planks, woodTint, turn: true, shade: 0.35f);
            AddFacadeQuad(b, cx - hw, cx + hw, baseY + 0.14f, doorTop, doorZ, wDark, wMid);
            AddFacadeBar(b, cx - 0.055f, cx + 0.055f, baseY + 0.14f, doorTop, doorZ, doorZ + 0.045f, wDark, wLit);
            SetSurf(b, RealLook.Planks, woodTint, turn: false, shade: 0.35f);
            AddFacadeQuad(b, cx - hw + 0.04f, cx + hw - 0.04f, baseY + 0.85f, baseY + 1.00f, doorZ + 0.018f, wLit, wMid);
            AddFacadeQuad(b, cx - hw + 0.04f, cx + hw - 0.04f, baseY + 1.65f, baseY + 1.80f, doorZ + 0.018f, wLit, wMid);

            // 2 horizontal rows of bright brass/iron door studs (no photo on brass; non-shadow detail in real mode).
            SceneryMeshBuilder db = _activeDetail ?? b;
            SetSurf(db, 0, 0f, false, 0.20f);
            Color studDark = RealMute(BrassDark, 0.72f, 0.90f);
            Color studSun = RealMute(BrassSun, 0.72f, 0.90f);
            float studZ = doorZ + 0.032f;
            float[] studYs = { baseY + 0.92f, baseY + 1.72f };
            float[] studXs = { -hw * 0.68f, -hw * 0.30f, hw * 0.30f, hw * 0.68f };
            for (int r = 0; r < studYs.Length; r++)
            {
                for (int s = 0; s < studXs.Length; s++)
                {
                    float sx = cx + studXs[s];
                    float sy = studYs[r];
                    AddFacadeQuad(db, sx - 0.055f, sx + 0.055f, sy - 0.055f, sy + 0.055f, studZ, studDark, studSun);
                }
            }
        }

        /// <summary>Traditional ground-floor shop bay with corrugated rolled-up metal shutter box and steel slats.</summary>
        static void AddShopFrontRolledShutter(SceneryMeshBuilder b, float cx, float baseY, float faceZ,
                                              float width, float height, Color trimCol, Color darkBrick, bool halfDown)
        {
            float hw = width * 0.5f;
            float jambW = 0.18f;
            float proj = 0.15f;

            // Brick piers & lintel framing the shop bay + low stone sill.
            SetSurf(b, RealLook.StoneBlock, 0.55f, false, 0.35f);
            AddAxisBox(b, cx - hw - 0.18f, cx + hw + 0.18f, baseY - 0.10f, baseY + 0.14f, faceZ, faceZ + 0.28f,
                darkBrick, trimCol, BrickPale);
            SetSurf(b, RealLook.PaleBrick, 0.55f, false, 0f);
            AddFacadeBar(b, cx - hw - jambW, cx - hw, baseY, baseY + height, faceZ - 0.02f, faceZ + proj, darkBrick, trimCol);
            AddFacadeBar(b, cx + hw, cx + hw + jambW, baseY, baseY + height, faceZ - 0.02f, faceZ + proj, darkBrick, trimCol);
            AddFacadeBar(b, cx - hw - jambW, cx + hw + jambW, baseY + height, baseY + height + 0.22f, faceZ - 0.02f, faceZ + proj + 0.04f,
                darkBrick, trimCol);

            // Recessed dark shop interior + hint of warm wooden counter inside.
            float inZ = faceZ + 0.042f;
            SetSurf(b, 0, 0f, false, 0.35f);
            AddFacadeQuad(b, cx - hw, cx + hw, baseY + 0.14f, baseY + height, inZ, RecessDark, RecessWarm);
            if (!halfDown)
            {
                SetSurf(b, RealLook.Planks, 0.25f, false, 0.35f);
                AddFacadeBar(b, cx - hw + 0.15f, cx + hw - 0.15f, baseY + 0.14f, baseY + 0.88f, inZ, inZ + 0.09f, WoodDark, WoodMid);
            }

            // Projecting cylindrical/boxed rolled-up metal shutter housing drum at top of bay.
            SetSurf(b, RealLook.RustMetal, 0.35f, false, 0f);
            AddFacadeBar(b, cx - hw - 0.02f, cx + hw + 0.02f, baseY + height - 0.34f, baseY + height + 0.04f,
                faceZ + 0.04f, faceZ + 0.26f, MetalDark, MetalLight);

            // Partially lowered corrugated metal shutter curtain with ribbed horizontal steel bands!
            SetSurf(b, RealLook.RustMetal, 0.35f, false, 0.20f);
            float shutterDrop = halfDown ? (height * 0.62f) : (height * 0.24f);
            int ribs = halfDown ? 5 : 2;
            float ribTop = baseY + height - 0.34f;
            float ribH = shutterDrop / ribs;
            for (int r = 0; r < ribs; r++)
            {
                float ry1 = ribTop - r * ribH;
                float ry0 = ry1 - ribH;
                Color cBot = (r % 2 == 0) ? MetalDark : Color.Lerp(MetalDark, MetalLight, 0.35f);
                Color cTop = (r % 2 == 0) ? MetalLight : Color.Lerp(MetalLight, BrickPale, 0.22f);
                AddFacadeQuad(b, cx - hw + 0.02f, cx + hw - 0.02f, ry0, ry1, faceZ + 0.095f, cBot, cTop);
            }
        }

        /// <summary>Traditional bazaar shop front with open painted wooden shutters folded back against the brick.</summary>
        static void AddShopFrontOpenShutters(SceneryMeshBuilder b, float cx, float baseY, float faceZ,
                                             float width, float height, Color shutterCol, Color trimCol, Color darkBrick)
        {
            Color wDark, wMid, wLit, wBleach;
            RealWoodColors(out wDark, out wMid, out wLit, out wBleach);
            Color useShutter = RealMute(shutterCol, 0.58f, 0.84f);
            float hw = width * 0.5f;
            float proj = 0.14f;
            Color shutterDark = Palette.Darker(useShutter, 0.30f);
            Color shutterSun  = Palette.Lighter(useShutter, 0.12f);

            // Timber lintel beam + low stone shop step + shadowed shop interior.
            SetSurf(b, RealLook.StoneBlock, 0.55f, false, 0.35f);
            AddAxisBox(b, cx - hw - 0.16f, cx + hw + 0.16f, baseY - 0.10f, baseY + 0.14f, faceZ, faceZ + 0.28f,
                darkBrick, trimCol, BrickPale);
            SetSurf(b, RealLook.Planks, SceneryMeshBuilder.BakeSurfaces ? 0.35f : 0.25f, false, 0f);
            AddFacadeBar(b, cx - hw - 0.22f, cx + hw + 0.22f, baseY + height, baseY + height + 0.24f,
                faceZ - 0.02f, faceZ + proj + 0.05f, wDark, wLit);
            SetSurf(b, 0, 0f, false, 0.35f);
            AddFacadeQuad(b, cx - hw, cx + hw, baseY + 0.14f, baseY + height, faceZ + 0.042f, RecessDark, RecessWarm);

            // Wooden counter inside opening + warm brass/clay wares hint on the sill.
            SetSurf(b, RealLook.Planks, SceneryMeshBuilder.BakeSurfaces ? 0.35f : 0.25f, false, 0.35f);
            AddFacadeBar(b, cx - hw + 0.08f, cx + hw - 0.08f, baseY + 0.14f, baseY + 0.92f,
                faceZ + 0.04f, faceZ + 0.16f, wDark, wLit);

            // Two open wooden shutter leaves folded outward against the brick wall on left & right!
            float leafW = Mathf.Min(0.86f, hw * 0.68f);
            float shY0 = baseY + 0.22f;
            float shY1 = baseY + height - 0.04f;
            // Left open shutter
            SetSurf(b, RealLook.Planks, 0.25f, turn: true, shade: 0f);
            AddFacadeBar(b, cx - hw - leafW, cx - hw, shY0, shY1, faceZ + 0.02f, faceZ + 0.14f, shutterDark, useShutter);
            SetSurf(b, RealLook.Planks, 0.25f, turn: false, shade: 0f);
            AddFacadeQuad(b, cx - hw - leafW + 0.06f, cx - hw - 0.06f, Mathf.Lerp(shY0, shY1, 0.45f), Mathf.Lerp(shY0, shY1, 0.53f),
                faceZ + 0.15f, wDark, shutterSun);
            // Right open shutter
            SetSurf(b, RealLook.Planks, 0.25f, turn: true, shade: 0f);
            AddFacadeBar(b, cx + hw, cx + hw + leafW, shY0, shY1, faceZ + 0.02f, faceZ + 0.14f, shutterDark, useShutter);
            SetSurf(b, RealLook.Planks, 0.25f, turn: false, shade: 0f);
            AddFacadeQuad(b, cx + hw + 0.06f, cx + hw + leafW - 0.06f, Mathf.Lerp(shY0, shY1, 0.45f), Mathf.Lerp(shY0, shY1, 0.53f),
                faceZ + 0.15f, wDark, shutterSun);
        }

        static void AddArchedWindow(SceneryMeshBuilder b, float cx, float sillY, float faceZ,
                                    float width, float height, Color trimCol, Color darkBrick, bool withGrille)
        {
            float hw = width * 0.5f;
            float springY = sillY + height * 0.65f;
            float jambW = 0.14f;
            float proj = 0.12f;

            // Projecting stone sill + lean jambs + 3-segment arch surround.
            SetSurf(b, RealLook.StoneBlock, 0.55f);
            AddFacadeBar(b, cx - hw - jambW - 0.05f, cx + hw + jambW + 0.05f, sillY - 0.11f, sillY, faceZ - 0.02f, faceZ + proj + 0.07f,
                darkBrick, BrickPale);
            SetSurf(b, RealLook.PaleBrick, 0.55f);
            AddFacadeBar(b, cx - hw - jambW, cx - hw, sillY, springY, faceZ - 0.02f, faceZ + proj, darkBrick, trimCol);
            AddFacadeBar(b, cx + hw, cx + hw + jambW, sillY, springY, faceZ - 0.02f, faceZ + proj, darkBrick, trimCol);
            AddFlatArchTrim(b, cx, springY, faceZ + proj * 0.5f, hw, hw + jambW, proj, 3, trimCol, darkBrick);

            // Recessed dark window backing (no photo, inside reveal).
            SetSurf(b, 0, 0f, false, 0.35f);
            AddFacadeQuad(b, cx - hw, cx + hw, sillY, springY + hw * 0.76f, faceZ + 0.042f, RecessDark, RecessWarm);

            // Wrought-iron window grille bars (crisp front-facing quads; non-shadow detail in real mode).
            if (withGrille)
            {
                SceneryMeshBuilder db = _activeDetail ?? b;
                SetSurf(db, RealLook.RustMetal, 0.1f, false, 0.35f);
                float gz = faceZ + 0.075f;
                for (int g = -1; g <= 1; g++)
                {
                    float gx = cx + g * (hw * 0.52f);
                    AddFacadeQuad(db, gx - 0.032f, gx + 0.032f, sillY + 0.02f, springY + hw * 0.52f, gz, IronDark, IronDark);
                }
                float midY = Mathf.Lerp(sillY, springY, 0.55f);
                AddFacadeQuad(db, cx - hw + 0.02f, cx + hw - 0.02f, midY - 0.032f, midY + 0.032f, gz, IronDark, IronDark);
            }
        }

        static void AddFlatArchTrim(SceneryMeshBuilder b, float cx, float springY, float zMid,
                                    float rIn, float rOut, float depth, int segs, Color colLight, Color colDark)
        {
            float hz = depth * 0.5f;
            float prevShade = b.SurfaceShade;
            for (int i = 0; i < segs; i++)
            {
                float a0 = (i / (float)segs) * Mathf.PI;
                float a1 = ((i + 1) / (float)segs) * Mathf.PI;
                Vector3 in0 = new Vector3(cx + Mathf.Cos(a0) * rIn, springY + Mathf.Sin(a0) * rIn, zMid);
                Vector3 in1 = new Vector3(cx + Mathf.Cos(a1) * rIn, springY + Mathf.Sin(a1) * rIn, zMid);
                Vector3 out0 = new Vector3(cx + Mathf.Cos(a0) * rOut, springY + Mathf.Sin(a0) * rOut, zMid);
                Vector3 out1 = new Vector3(cx + Mathf.Cos(a1) * rOut, springY + Mathf.Sin(a1) * rOut, zMid);

                Color c = (i % 2 == 0) ? colLight : Color.Lerp(colLight, colDark, 0.35f);
                Color cShd = Palette.Darker(c, 0.25f);

                Vector3 fz = Vector3.forward * hz;
                b.SurfaceShade = prevShade;
                b.AddFlatQuad(in0 + fz, out0 + fz, out1 + fz, in1 + fz, c, c, c, c);
                b.AddFlatQuad(out1 - fz, out1 + fz, out0 + fz, out0 - fz, cShd, c, c, cShd);
                b.SurfaceShade = Mathf.Max(prevShade, 0.35f);
                b.AddFlatQuad(in0 - fz, in0 + fz, in1 + fz, in1 - fz, cShd, cShd, cShd, cShd);
            }
            b.SurfaceShade = prevShade;
        }

        /// <summary>
        /// Signature Baghdadi dark-wood shanasheel projecting bay window: carved corbel brackets,
        /// panelled lower apron, vertical mashrabiya latticework slats &amp; mullions over dark shadow core,
        /// and overhanging carved wooden cornice eaves.
        /// </summary>
        static void AddShanasheelBay(SceneryMeshBuilder b, float cx, float baseY, float wallZ,
                                     float width, float height, float projection, int panes)
        {
            bool real = SceneryMeshBuilder.BakeSurfaces;
            Color wDark, wMid, wLit, wBleach;
            RealWoodColors(out wDark, out wMid, out wLit, out wBleach);
            float plankTint = real ? 0.35f : 0.25f;
            float hw = width * 0.5f;
            float z0 = wallZ - 0.06f;
            float z1 = wallZ + projection;

            // 1. Carved wooden corbel brackets underneath supporting the projecting bay.
            SetSurf(b, RealLook.Planks, plankTint, turn: false, shade: real ? 0.22f : 0.35f);
            int bracketCount = Mathf.Clamp(panes, 3, 4);
            for (int i = 0; i < bracketCount; i++)
            {
                float bx = Mathf.Lerp(cx - hw + 0.24f, cx + hw - 0.24f, i / (float)(bracketCount - 1));
                float bw = 0.09f;
                Vector3 wBotL = new Vector3(bx - bw, baseY - 0.84f, wallZ + 0.02f);
                Vector3 wBotR = new Vector3(bx + bw, baseY - 0.84f, wallZ + 0.02f);
                Vector3 wTopL = new Vector3(bx - bw, baseY + 0.02f, wallZ + 0.02f);
                Vector3 wTopR = new Vector3(bx + bw, baseY + 0.02f, wallZ + 0.02f);
                Vector3 tipL  = new Vector3(bx - bw, baseY + 0.02f, z1 - 0.06f);
                Vector3 tipR  = new Vector3(bx + bw, baseY + 0.02f, z1 - 0.06f);
                // Right (+X), Left (-X), and diagonal underside face
                b.AddFlatTriangle(wBotR, wTopR, tipR, wDark, wMid, real ? wBleach : wMid);
                b.AddFlatTriangle(wBotL, tipL, wTopL, wDark, real ? wBleach : wMid, wMid);
                b.AddFlatQuad(wBotR, tipR, tipL, wBotL, wDark, real ? wMid : wDark, real ? wMid : wDark, wDark);
            }

            // 2. Underside floor board & lower solid panelled wooden apron (sun-bleached lower edge in real mode).
            float apronTop = baseY + 0.94f;
            SetSurf(b, RealLook.Planks, plankTint, turn: false, shade: 0f);
            AddAxisBox(b, cx - hw, cx + hw, baseY, apronTop, z0, z1, real ? wBleach : wDark, wMid, wLit, includeBottom: true);
            if (real)
            {
                // Crisp sun-bleached lower cedar skirting trim along bottom edge of the projecting bay.
                AddFacadeBar(b, cx - hw - 0.04f, cx + hw + 0.04f, baseY - 0.02f, baseY + 0.14f, z0, z1 + 0.05f,
                    wMid, wBleach);
            }
            AddFacadeBar(b, cx - hw - 0.05f, cx + hw + 0.05f, apronTop - 0.08f, apronTop + 0.05f, z0, z1 + 0.06f,
                wDark, real ? wBleach : wLit);
            SetSurf(b, RealLook.Planks, plankTint, turn: true, shade: 0f);
            float paneW = width / panes;
            for (int p = 0; p < panes; p++)
            {
                float px0 = cx - hw + p * paneW + 0.14f;
                float px1 = cx - hw + (p + 1) * paneW - 0.14f;
                AddFacadeQuad(b, px0, px1, baseY + 0.22f, apronTop - 0.14f, z1 + 0.03f, real ? wBleach : wDark, wLit);
            }

            // 3. Upper latticework window zone.
            float topY = baseY + height;
            float winBot = apronTop + 0.05f;
            float winTop = topY - 0.24f;

            // Recessed dark interior shadow core behind the latticework (no photo).
            SetSurf(b, 0, 0f, false, 0.35f);
            AddAxisBox(b, cx - hw + 0.06f, cx + hw - 0.06f, winBot, winTop, z0, z1 - 0.08f,
                RecessDark, RecessWarm, wDark);

            // Projecting vertical bay mullions & transom crossbar.
            SetSurf(b, RealLook.Planks, plankTint, turn: true, shade: 0f);
            for (int p = 0; p <= panes; p++)
            {
                float mx = cx - hw + p * paneW;
                float mHalf = (p == 0 || p == panes) ? 0.105f : 0.068f;
                AddFacadeBar(b, mx - mHalf, mx + mHalf, winBot, winTop, z1 - 0.10f, z1 + 0.04f, wDark, wLit);
            }
            float transomY = Mathf.Lerp(winBot, winTop, 0.66f);
            SetSurf(b, RealLook.Planks, plankTint, turn: false, shade: 0f);
            AddFacadeBar(b, cx - hw - 0.02f, cx + hw + 0.02f, transomY - 0.048f, transomY + 0.048f, z1 - 0.08f, z1 + 0.032f,
                wDark, wLit);

            // Crisp mashrabiya vertical & horizontal lattice slats inside each pane (non-shadow detail in real mode).
            SceneryMeshBuilder db = _activeDetail ?? b;
            float slatHalf = real ? 0.040f : 0.034f;
            for (int p = 0; p < panes; p++)
            {
                float bx0 = cx - hw + p * paneW + 0.09f;
                float bx1 = cx - hw + (p + 1) * paneW - 0.09f;
                SetSurf(db, RealLook.Planks, plankTint, turn: true, shade: 0f);
                for (int sl = 1; sl <= 2; sl++)
                {
                    float slX = Mathf.Lerp(bx0, bx1, sl / 3f);
                    AddFacadeQuad(db, slX - slatHalf, slX + slatHalf, winBot + 0.02f, winTop - 0.02f, z1 + 0.015f,
                        real ? wMid : wDark, real ? wLit : wMid);
                }
                SetSurf(db, RealLook.Planks, plankTint, turn: false, shade: 0f);
                float midSlatY = Mathf.Lerp(winBot, transomY, 0.5f);
                AddFacadeQuad(db, bx0, bx1, midSlatY - 0.034f, midSlatY + 0.034f, z1 + 0.015f, wMid, wLit);
                if (real)
                {
                    float upperSlatY = Mathf.Lerp(transomY, winTop, 0.5f);
                    AddFacadeQuad(db, bx0, bx1, upperSlatY - 0.032f, upperSlatY + 0.032f, z1 + 0.015f, wMid, wLit);
                }
            }

            // 4. Overhanging carved wooden cornice eaves casting a crisp top shadow.
            SetSurf(b, RealLook.Planks, plankTint, turn: false, shade: 0f);
            AddAxisBox(b, cx - hw - 0.16f, cx + hw + 0.16f, winTop, topY + 0.08f, z0, z1 + 0.20f,
                wDark, wMid, wLit, includeBottom: true);
        }

        /// <summary>
        /// Woven carpet clearly DRAPED DOWN over a parapet wall (strictly flush with cap top — never
        /// standing upright like a flag!), stepping cleanly over any projecting cornice with cream bottom fringe.
        /// </summary>
        static void AddParapetRug(SceneryMeshBuilder b, float cx, float capTopY, float wallFrontZ,
                                  float width, float dropH, int variant, float corniceClear = 0.10f)
        {
            SetSurf(b, RealLook.Linen, 0.0f);
            float hw = width * 0.5f;
            float zInner = wallFrontZ - 0.34f;
            float zCapEdge = wallFrontZ + 0.08f;
            float zDrape = wallFrontZ + Mathf.Max(0.08f, corniceClear);

            if (SceneryMeshBuilder.BakeSurfaces)
            {
                AddRealWovenParapetRug(b, cx, capTopY, zInner, zCapEdge, zDrape, width, dropH, variant);
                return;
            }

            Color border = variant == 0 ? new Color(0.71f, 0.19f, 0.16f) : new Color(0.19f, 0.41f, 0.44f);
            Color field  = variant == 0 ? new Color(0.84f, 0.59f, 0.21f) : new Color(0.75f, 0.25f, 0.18f);
            Color accent = new Color(0.92f, 0.86f, 0.72f);

            // 1. Flat cloth fold resting ON TOP of the parapet coping (only 2 cm above stone, NEVER upright!).
            b.AddFlatQuad(
                new Vector3(cx - hw, capTopY + 0.02f, zInner),
                new Vector3(cx - hw, capTopY + 0.02f, zCapEdge),
                new Vector3(cx + hw, capTopY + 0.02f, zCapEdge),
                new Vector3(cx + hw, capTopY + 0.02f, zInner),
                Palette.Darker(border, 0.15f), border, border, Palette.Darker(border, 0.15f));

            // 2. Smoothly draped cascade hanging DOWN over the parapet & clearing the brick cornice!
            float yBand1 = capTopY - dropH * 0.30f;
            float yBand2 = capTopY - dropH * 0.72f;
            float yBot = capTopY - dropH;

            // Upper border band curving gently out from coping lip to clear the cornice below.
            b.AddFlatQuad(
                new Vector3(cx + hw, yBand1, zDrape), new Vector3(cx + hw, capTopY + 0.02f, zCapEdge),
                new Vector3(cx - hw, capTopY + 0.02f, zCapEdge), new Vector3(cx - hw, yBand1, zDrape),
                Palette.Darker(border, 0.14f), border, border, Palette.Darker(border, 0.14f));
            // Woven center field band (with warm cream geometric center band)
            AddFacadeQuad(b, cx - hw, cx + hw, yBand2, yBand1, zDrape, Palette.Darker(field, 0.12f), field);
            AddFacadeQuad(b, cx - hw * 0.60f, cx + hw * 0.60f, Mathf.Lerp(yBand2, yBand1, 0.25f), Mathf.Lerp(yBand2, yBand1, 0.75f),
                zDrape + 0.015f, accent, accent);
            // Lower border band
            AddFacadeQuad(b, cx - hw, cx + hw, yBot, yBand2, zDrape, Palette.Darker(border, 0.24f), border);

            // 3. Cream woven fringe tassels along the bottom hem!
            const int tassels = 5;
            float tw = width / tassels;
            for (int t = 0; t < tassels; t++)
            {
                float tx0 = cx - hw + t * tw + tw * 0.18f;
                float tx1 = tx0 + tw * 0.64f;
                AddFacadeQuad(b, tx0, tx1, yBot - 0.18f, yBot, zDrape, Palette.Darker(FringeCream, 0.15f), FringeCream);
            }
        }

        /// <summary>
        /// Dusty woven Baghdadi/Persian parapet rug with a full 4-sided border, inner guard frame,
        /// stacked geometric diamond medallions and muted cream fringe (zero flag-like horizontal stripes).
        /// </summary>
        static void AddRealWovenParapetRug(SceneryMeshBuilder b, float cx, float capTopY,
                                           float zInner, float zCapEdge, float zDrape,
                                           float width, float dropH, int variant)
        {
            SetSurf(b, RealLook.Linen, 0.0f);

            // Dusty woven natural-dye palettes: deep madder red, indigo, dusty cream & walnut brown.
            int style = Mod(variant, 3);
            Color outerBorder = style == 0 ? new Color(0.28f, 0.20f, 0.15f) : (style == 1 ? new Color(0.18f, 0.23f, 0.30f) : new Color(0.42f, 0.19f, 0.16f));
            Color innerGuard  = style == 0 ? new Color(0.67f, 0.60f, 0.48f) : (style == 1 ? new Color(0.55f, 0.44f, 0.31f) : new Color(0.68f, 0.62f, 0.50f));
            Color fieldCol    = style == 0 ? new Color(0.45f, 0.20f, 0.17f) : (style == 1 ? new Color(0.46f, 0.22f, 0.18f) : new Color(0.36f, 0.27f, 0.19f));
            Color diamondOut  = style == 0 ? new Color(0.18f, 0.23f, 0.31f) : (style == 1 ? new Color(0.69f, 0.62f, 0.50f) : new Color(0.19f, 0.24f, 0.31f));
            Color diamondIn   = style == 0 ? new Color(0.70f, 0.63f, 0.50f) : (style == 1 ? new Color(0.21f, 0.25f, 0.32f) : new Color(0.69f, 0.62f, 0.50f));
            Color fringeCol   = new Color(0.67f, 0.61f, 0.49f);

            float hw = width * 0.5f;
            float yCurve = capTopY - Mathf.Min(0.24f, dropH * 0.18f);
            float yBot = capTopY - dropH;

            // 1. Flat fold resting on parapet coping.
            b.AddFlatQuad(
                new Vector3(cx - hw, capTopY + 0.02f, zInner),
                new Vector3(cx - hw, capTopY + 0.02f, zCapEdge),
                new Vector3(cx + hw, capTopY + 0.02f, zCapEdge),
                new Vector3(cx + hw, capTopY + 0.02f, zInner),
                Palette.Darker(outerBorder, 0.12f), outerBorder, outerBorder, Palette.Darker(outerBorder, 0.12f));

            // 2. Curved top shoulder stepping over coping lip to zDrape.
            b.AddFlatQuad(
                new Vector3(cx + hw, yCurve, zDrape), new Vector3(cx + hw, capTopY + 0.02f, zCapEdge),
                new Vector3(cx - hw, capTopY + 0.02f, zCapEdge), new Vector3(cx - hw, yCurve, zDrape),
                Palette.Darker(outerBorder, 0.15f), outerBorder, outerBorder, Palette.Darker(outerBorder, 0.15f));

            // 3. Full-height woven backing rectangle (outer 4-sided border colour).
            AddFacadeQuad(b, cx - hw, cx + hw, yBot, yCurve, zDrape, Palette.Darker(outerBorder, 0.18f), outerBorder);

            // 4. Inner guard frame inset on ALL 4 sides (creates authentic rug border, never flag stripes!).
            float bwX = width * 0.14f;
            float bwY = (yCurve - yBot) * 0.11f;
            AddFacadeQuad(b, cx - hw + bwX, cx + hw - bwX, yBot + bwY, yCurve - bwY, zDrape + 0.008f,
                Palette.Darker(innerGuard, 0.12f), innerGuard);

            // 5. Central woven madder/earth field inset inside the guard frame.
            float gwX = width * 0.21f;
            float gwY = (yCurve - yBot) * 0.17f;
            float fY0 = yBot + gwY;
            float fY1 = yCurve - gwY;
            AddFacadeQuad(b, cx - hw + gwX, cx + hw - gwX, fY0, fY1, zDrape + 0.014f,
                Palette.Darker(fieldCol, 0.14f), fieldCol);

            // 6. 3 stacked woven geometric diamond medallions down the central axis.
            float fieldH = Mathf.Max(0.15f, fY1 - fY0);
            float fieldW = Mathf.Max(0.15f, (width - 2f * gwX));
            const int diamonds = 3;
            float dHalfW = fieldW * 0.34f;
            float dHalfH = fieldH / (diamonds * 2.25f);
            for (int d = 0; d < diamonds; d++)
            {
                float dy = Mathf.Lerp(fY0 + dHalfH * 1.15f, fY1 - dHalfH * 1.15f, d / (float)(diamonds - 1));
                AddFacadeDiamond(b, cx, dy, zDrape + 0.020f, dHalfW, dHalfH, diamondOut);
                AddFacadeDiamond(b, cx, dy, zDrape + 0.025f, dHalfW * 0.46f, dHalfH * 0.46f, diamondIn);
            }

            // 7. Dusty woven fringe tassels along the bottom edge.
            const int tassels = 6;
            float tw = width / tassels;
            for (int t = 0; t < tassels; t++)
            {
                float tx0 = cx - hw + t * tw + tw * 0.20f;
                float tx1 = tx0 + tw * 0.58f;
                AddFacadeQuad(b, tx0, tx1, yBot - 0.14f, yBot, zDrape, Palette.Darker(fringeCol, 0.16f), fringeCol);
            }
        }

        static void AddFacadeDiamond(SceneryMeshBuilder b, float cx, float cy, float z, float rx, float ry, Color col)
        {
            Color colBot = Palette.Darker(col, 0.14f);
            Vector3 top = new Vector3(cx, cy + ry, z);
            Vector3 bot = new Vector3(cx, cy - ry, z);
            Vector3 left = new Vector3(cx - rx, cy, z);
            Vector3 right = new Vector3(cx + rx, cy, z);
            // Facing +Z: Cross(top - right, left - right) = Cross((-rx, +ry, 0), (-2rx, 0, 0)) = (0, 0, +2rx*ry) = +Z!
            b.AddFlatTriangle(right, top, left, col, col, col);
            b.AddFlatTriangle(left, bot, right, col, colBot, col);
        }

        static void AddRooftopWaterTank(SceneryMeshBuilder b, Vector3 pos)
        {
            // Galvanized rooftop cylindrical water tank raised on a compact dark-iron frame pedestal (25 tris).
            const float legH = 0.52f;
            const float tankH = 1.15f;
            const float r = 0.58f;
            SetSurf(b, RealLook.RustMetal, 0.1f, false, 0.35f);
            AddAxisBox(b, pos.x - 0.36f, pos.x + 0.36f, pos.y, pos.y + legH, pos.z - 0.36f, pos.z + 0.36f,
                IronDark, IronDark, IronDark);
            SetSurf(b, RealLook.RustMetal, 0.35f, false, 0f);
            AddCylinder(b, pos + Vector3.up * legH, pos + Vector3.up * (legH + tankH), r, r, 5,
                TankShadow, TankLight, capTop: true, capBot: false);
        }

        static void AddRooftopStairHut(SceneryMeshBuilder b, Vector3 pos, Color brickCol, Color paleCol, Color darkCol)
        {
            int wallSurf = b.Surface > 0 ? b.Surface : RealLook.PaleBrick;
            const float hw = 1.25f;
            const float hd = 1.10f;
            const float h = 2.15f;
            AddWalledRoofBox(b, pos.x - hw, pos.x + hw, pos.y - 0.04f, pos.y + h, pos.z - hd, pos.z + hd,
                darkCol, brickCol, RoofDeckCol, wallSurf, wallSurf, RealLook.SandyGround, 0.4f, groundSplit: false);
            SetSurf(b, RealLook.StoneBlock, 0.55f);
            AddAxisBox(b, pos.x - hw - 0.06f, pos.x + hw + 0.06f, pos.y + h, pos.y + h + 0.16f, pos.z - hd - 0.06f, pos.z + hd + 0.06f,
                brickCol, paleCol, BrickPale);
            SetSurf(b, RealLook.Planks, 0.25f, turn: true, shade: 0.35f);
            AddFacadeQuad(b, pos.x - 0.44f, pos.x + 0.44f, pos.y + 0.06f, pos.y + 1.78f, pos.z + hd + 0.03f, WoodDark, WoodMid);
        }

        static void AddRooftopPlantPot(SceneryMeshBuilder b, Vector3 pos, float scale)
        {
            bool real = SceneryMeshBuilder.BakeSurfaces;
            Color clay = real ? new Color(0.58f, 0.41f, 0.30f) : new Color(0.76f, 0.42f, 0.24f);
            Color clayDark = Palette.Darker(clay, 0.32f);
            SetSurf(b, RealLook.Plaster, 0.1f, false, 0.35f);
            if (real)
                AddSmoothWrappedCylinder(b, pos, pos + Vector3.up * (0.56f * scale), 0.25f * scale, 0.35f * scale, 6,
                    clayDark, clay, capTop: false, capBot: false, vOffset: 0f);
            else
                FoliageMeshes.AddSmoothCylinder(b, pos, pos + Vector3.up * (0.56f * scale), 0.25f * scale, 0.35f * scale, 6,
                    clayDark, clay, capTop: true, capBot: false);

            int potSeed = Mathf.RoundToInt((pos.x * 37f + pos.z * 53f + scale * 100f) * 10f) ^ 0x451;
            if (real)
            {
                AddRealPottedFoliage(b, pos + Vector3.up * (0.54f * scale), 0.32f * scale, scale, potSeed, withBlooms: false);
                return;
            }

            SetSurf(b, 0);
            Vector3 bushC = pos + Vector3.up * (0.92f * scale);
            Vector3 bushR = new Vector3(0.56f, 0.48f, 0.54f) * scale;
            FoliageMeshes.AddSmoothCrownLobe(b, bushC, bushR,
                highDetail: false, scallopAmp: 0.16f, seed: potSeed,
                bushC, bushR * 1.15f,
                minY: pos.y + 0.45f * scale, maxY: pos.y + 1.48f * scale,
                swayMinY: pos.y + 0.45f * scale, swayMaxY: pos.y + 1.48f * scale, maxSwayWeight: 0.32f,
                PalmLeafDk, PalmLeafMid, PalmLeafSun);
        }

        /// <summary>
        /// Real-look potted shrub built from 24 small angled two-sided dusty-olive leaf quads
        /// radiating from a dark soil disc (replaces cartoon round green spheres).
        /// </summary>
        static void AddRealPottedFoliage(SceneryMeshBuilder b, Vector3 potTop, float soilRadius, float scale,
                                         int seed, bool withBlooms)
        {
            var rng = new System.Random(seed);

            // Dark dusty potting soil disc inside the rim.
            SetSurf(b, RealLook.SandyGround, 0.45f, false, 0.35f);
            Color soilC = new Color(0.32f, 0.26f, 0.19f);
            const int soilSegs = 6;
            for (int j = 0; j < soilSegs; j++)
            {
                float a0 = (j / (float)soilSegs) * Mathf.PI * 2f;
                float a1 = ((j + 1) / (float)soilSegs) * Mathf.PI * 2f;
                Vector3 p0 = potTop + new Vector3(Mathf.Cos(a0) * soilRadius, 0f, Mathf.Sin(a0) * soilRadius);
                Vector3 p1 = potTop + new Vector3(Mathf.Cos(a1) * soilRadius, 0f, Mathf.Sin(a1) * soilRadius);
                b.AddFlatTriangle(potTop, p1, p0, soilC, soilC, soilC);
            }

            // 24 small radiating leaf quads in 3 tiers (6 upright inner, 10 arching mid, 8 outer drooping).
            SetSurf(b, 0);
            Color leafDark = new Color(0.30f, 0.35f, 0.20f); // muted Mediterranean olive shadow
            Color leafMid  = new Color(0.38f, 0.44f, 0.26f); // dusty olive leaf
            Color leafLit  = new Color(0.49f, 0.52f, 0.33f); // sunlit dusty sage tip

            int[] tierCounts = { 6, 10, 8 };
            for (int tier = 0; tier < 3; tier++)
            {
                int count = tierCounts[tier];
                for (int k = 0; k < count; k++)
                {
                    float az = (k / (float)count) * (Mathf.PI * 2f) + tier * 0.55f + SceneryNoise.Range(rng, -0.22f, 0.22f);
                    Vector3 radial = new Vector3(Mathf.Cos(az), 0f, Mathf.Sin(az));
                    Vector3 side = new Vector3(-radial.z, 0f, radial.x);

                    float baseR = (tier == 0 ? 0.06f : (tier == 1 ? 0.13f : 0.19f)) * scale;
                    float baseY = (tier == 0 ? 0.12f : (tier == 1 ? 0.08f : 0.03f)) * scale;
                    float len = (tier == 0 ? SceneryNoise.Range(rng, 0.42f, 0.58f)
                               : (tier == 1 ? SceneryNoise.Range(rng, 0.48f, 0.68f)
                               : SceneryNoise.Range(rng, 0.38f, 0.56f))) * scale;
                    float pitchDeg = tier == 0 ? SceneryNoise.Range(rng, 58f, 76f)
                                   : (tier == 1 ? SceneryNoise.Range(rng, 26f, 48f)
                                   : SceneryNoise.Range(rng, -6f, 18f));
                    float pitchRad = pitchDeg * Mathf.Deg2Rad;
                    float halfW = (0.075f + 0.035f * (float)rng.NextDouble()) * scale;

                    Vector3 dir = radial * Mathf.Cos(pitchRad) + Vector3.up * Mathf.Sin(pitchRad);
                    Vector3 pBase = potTop + radial * baseR + Vector3.up * baseY;
                    Vector3 pMid = pBase + dir * (len * 0.52f) + Vector3.up * (0.04f * scale);
                    Vector3 pTip = pBase + dir * len - Vector3.up * ((tier == 2 ? 0.10f : 0.04f) * scale);
                    Vector3 pL = pMid - side * halfW;
                    Vector3 pR = pMid + side * halfW;

                    Color cBase = WithFoliageAlpha(SceneryNoise.JitterColor(tier == 2 ? leafDark : leafMid, 0.03f, rng), 0.14f);
                    Color cTip  = WithFoliageAlpha(SceneryNoise.JitterColor(tier == 0 ? leafLit : leafMid, 0.04f, rng), 0.34f);
                    Color cUnder = WithFoliageAlpha(Palette.Darker(cBase, 0.24f), 0.24f);

                    Vector3 upHint = (Vector3.up * 0.85f + radial * 0.45f).normalized;
                    AddTwoSidedLeafQuad(b, pBase, pL, pTip, pR, upHint, cBase, cTip, cUnder);
                }
            }

            if (withBlooms)
            {
                // 4 subtle muted terracotta-rose buds nestled among the upper olive leaves.
                Color budMid = new Color(0.60f, 0.29f, 0.24f);
                Color budDark = Palette.Darker(budMid, 0.28f);
                Color budLit = Palette.Lighter(budMid, 0.16f);
                for (int fl = 0; fl < 4; fl++)
                {
                    float fa = fl * (Mathf.PI * 0.5f) + 0.35f;
                    Vector3 fp = potTop + new Vector3(Mathf.Cos(fa) * 0.20f * scale, (0.46f + (fl & 1) * 0.10f) * scale, Mathf.Sin(fa) * 0.20f * scale);
                    FoliageMeshes.AddSmoothBerryOrNut(b, fp, new Vector3(0.065f, 0.060f, 0.065f) * scale,
                        budDark, budMid, budLit, sway01: 0.28f);
                }
            }
        }

        static void AddTwoSidedLeafQuad(SceneryMeshBuilder b, Vector3 pBase, Vector3 pL, Vector3 pTip, Vector3 pR,
                                        Vector3 upHint, Color cBase, Color cTip, Color cUnder)
        {
            Color cMid = Color.Lerp(cBase, cTip, 0.55f);
            Color cUnderTip = Color.Lerp(cUnder, cTip, 0.25f);
            AddTwoSidedLeafTri(b, pBase, pL, pTip, upHint, cBase, cMid, cTip, cUnder, cUnder, cUnderTip);
            AddTwoSidedLeafTri(b, pBase, pTip, pR, upHint, cBase, cTip, cMid, cUnder, cUnderTip, cUnder);
        }

        static void AddTwoSidedLeafTri(SceneryMeshBuilder b, Vector3 a, Vector3 p1, Vector3 p2, Vector3 upHint,
                                       Color topA, Color top1, Color top2, Color botA, Color bot1, Color bot2)
        {
            Vector3 n = Vector3.Cross(p1 - a, p2 - a);
            float magSq = n.sqrMagnitude;
            if (magSq < 1e-10f) return;
            if (Vector3.Dot(n, upHint) < 0f)
            {
                Vector3 tv = p1; p1 = p2; p2 = tv;
                Color tc = top1; top1 = top2; top2 = tc;
                Color bc = bot1; bot1 = bot2; bot2 = bc;
                n = -n;
            }
            n /= Mathf.Sqrt(magSq);
            Vector3 off = n * 0.004f;
            b.AddFlatTriangle(a, p1, p2, topA, top1, top2, normalUpBias: 0.28f);
            // Soft upward normal wrap on leaf undersides mimics sunlit translucency so palm crowns never read black against sky.
            b.AddFlatTriangle(a - off, p2 - off, p1 - off, botA, bot2, bot1, normalUpBias: 0.38f);
        }

        // =====================================================================================
        //  2. LANDMARK: 6-ARCH YELLOW-BRICK BRIDGE SPANNING THE TIGRIS (kept strong!)
        // =====================================================================================

        static Mesh BuildArchedBridge()
        {
            var b = new SceneryMeshBuilder();
            const int archCount = 6;
            const float bayLen = 20.0f;
            const float pierHalfZ = 1.55f;
            const float archClearSpan = bayLen - pierHalfZ * 2f;
            const float archRadius = archClearSpan * 0.5f;
            const float hw = BridgeDeckWidth * 0.5f;

            const float pierBotY = -4.6f;
            const float waterLineY = RiversideLayout.RiverWaterY + 0.28f;
            const float springY = 1.4f;
            const float crownY = 7.2f;
            const float deckY = 8.45f;
            const float parapetTopY = 9.75f;

            Color dampStone = new Color(0.45f, 0.39f, 0.30f);
            Color pierBrick = BrickWarm;
            Color archLight = BrickSunA;
            Color archCream = BrickPale;
            Color vaultShd  = new Color(0.50f, 0.39f, 0.25f);
            Color deckRoad  = new Color(0.65f, 0.59f, 0.49f);

            for (int p = 0; p < BridgePierLocalZs.Length; p++)
            {
                float pz = BridgePierLocalZs[p];
                bool isEndAbutment = (p == 0 || p == BridgePierLocalZs.Length - 1);
                float pHalfZ = isEndAbutment ? 3.2f : pierHalfZ;
                float pHalfX = hw + 0.35f;

                SetSurf(b, RealLook.StoneBlock, 0.55f);
                AddAxisBox(b, -pHalfX - 0.22f, pHalfX + 0.22f, pierBotY, waterLineY, pz - pHalfZ - 0.18f, pz + pHalfZ + 0.18f,
                    dampStone, dampStone, pierBrick);
                AddAxisBox(b, -pHalfX, pHalfX, waterLineY, springY + 0.35f, pz - pHalfZ, pz + pHalfZ,
                    dampStone, pierBrick, archCream);

                if (!isEndAbutment)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float xBase = side * pHalfX;
                        float xTip = side * (pHalfX + 1.85f);
                        Vector3 bA = new Vector3(xBase, pierBotY, pz - pHalfZ);
                        Vector3 bB = new Vector3(xBase, pierBotY, pz + pHalfZ);
                        Vector3 bT = new Vector3(xTip,  pierBotY, pz);
                        Vector3 tA = new Vector3(xBase, springY + 0.15f, pz - pHalfZ);
                        Vector3 tB = new Vector3(xBase, springY + 0.15f, pz + pHalfZ);
                        Vector3 tT = new Vector3(xTip,  springY + 0.15f, pz);

                        if (side > 0)
                        {
                            b.AddFlatQuad(bA, tA, tT, bT, dampStone, pierBrick, pierBrick, dampStone);
                            b.AddFlatQuad(bT, tT, tB, bB, dampStone, pierBrick, pierBrick, dampStone);
                            b.AddFlatTriangle(tA, tB, tT, archCream, archCream, archCream);
                        }
                        else
                        {
                            b.AddFlatQuad(bT, tT, tA, bA, dampStone, pierBrick, pierBrick, dampStone);
                            b.AddFlatQuad(bB, tB, tT, bT, dampStone, pierBrick, pierBrick, dampStone);
                            b.AddFlatTriangle(tB, tA, tT, archCream, archCream, archCream);
                        }
                    }
                }

                SetSurf(b, RealLook.PaleBrick, 0.55f);
                AddAxisBox(b, -hw - 0.24f, -hw + 0.45f, springY, parapetTopY + 0.16f, pz - 0.85f, pz + 0.85f,
                    pierBrick, archLight, archCream);
                AddAxisBox(b,  hw - 0.45f,  hw + 0.24f, springY, parapetTopY + 0.16f, pz - 0.85f, pz + 0.85f,
                    pierBrick, archLight, archCream);
            }

            const int archSegs = 10;
            for (int a = 0; a < archCount; a++)
            {
                float zCenter = -50f + a * bayLen;
                float archRise = crownY - springY;

                for (int s = 0; s < archSegs; s++)
                {
                    float ang0 = (s / (float)archSegs) * Mathf.PI;
                    float ang1 = ((s + 1) / (float)archSegs) * Mathf.PI;

                    float z0 = zCenter - Mathf.Cos(ang0) * archRadius;
                    float z1 = zCenter - Mathf.Cos(ang1) * archRadius;
                    float y0 = springY + Mathf.Sin(ang0) * archRise;
                    float y1 = springY + Mathf.Sin(ang1) * archRise;

                    Color spandrelCol = (s % 2 == 0) ? archLight : Color.Lerp(archLight, pierBrick, 0.35f);
                    Color ringCol = (s == 4 || s == 5) ? archCream : Color.Lerp(archLight, archCream, 0.35f);

                    SetSurf(b, RealLook.PaleBrick, 0.55f);
                    b.AddFlatQuad(
                        new Vector3(-hw, y1, z1), new Vector3(-hw, deckY, z1),
                        new Vector3(-hw, deckY, z0), new Vector3(-hw, y0, z0),
                        spandrelCol, archCream, archCream, spandrelCol);
                    b.AddFlatQuad(
                        new Vector3(hw, y0, z0), new Vector3(hw, deckY, z0),
                        new Vector3(hw, deckY, z1), new Vector3(hw, y1, z1),
                        spandrelCol, archCream, archCream, spandrelCol);

                    SetSurf(b, RealLook.StoneBlock, 0.55f, false, 0.35f);
                    b.AddFlatQuad(
                        new Vector3(-hw, y0, z0), new Vector3( hw, y0, z0),
                        new Vector3( hw, y1, z1), new Vector3(-hw, y1, z1),
                        vaultShd, vaultShd, vaultShd, vaultShd);

                    SetSurf(b, RealLook.StoneBlock, 0.55f, false, 0f);
                    float ringH = 0.42f;
                    b.AddFlatQuad(
                        new Vector3(-hw - 0.10f, y1, z1), new Vector3(-hw - 0.10f, y1 + ringH, z1),
                        new Vector3(-hw - 0.10f, y0 + ringH, z0), new Vector3(-hw - 0.10f, y0, z0),
                        ringCol, ringCol, ringCol, ringCol);
                    b.AddFlatQuad(
                        new Vector3(hw + 0.10f, y0, z0), new Vector3(hw + 0.10f, y0 + ringH, z0),
                        new Vector3(hw + 0.10f, y1 + ringH, z1), new Vector3(hw + 0.10f, y1, z1),
                        ringCol, ringCol, ringCol, ringCol);
                }
            }

            float zStart = -63.2f;
            float zEnd = 63.2f;
            AddWalledRoofBox(b, -hw - 0.20f, hw + 0.20f, deckY - 0.35f, deckY, zStart, zEnd,
                pierBrick, archCream, deckRoad, RealLook.StoneBlock, RealLook.StoneBlock, RealLook.Paving, 0.55f, groundSplit: false);

            SetSurf(b, RealLook.PaleBrick, 0.55f);
            AddAxisBox(b, -hw, -hw + 0.55f, deckY, parapetTopY, zStart, zEnd, pierBrick, archLight, archCream);
            AddAxisBox(b,  hw - 0.55f, hw,  deckY, parapetTopY, zStart, zEnd, pierBrick, archLight, archCream);
            SetSurf(b, RealLook.StoneBlock, 0.55f);
            AddAxisBox(b, -hw - 0.08f, -hw + 0.63f, parapetTopY, parapetTopY + 0.16f, zStart - 0.05f, zEnd + 0.05f,
                archLight, archCream, BrickPale);
            AddAxisBox(b,  hw - 0.63f,  hw + 0.08f, parapetTopY, parapetTopY + 0.16f, zStart - 0.05f, zEnd + 0.05f,
                archLight, archCream, BrickPale);

            AddWalledRoofBox(b, -hw - 0.35f, hw + 0.35f, pierBotY, deckY, zStart - 3.5f, zStart,
                dampStone, pierBrick, deckRoad, RealLook.StoneBlock, RealLook.StoneBlock, RealLook.Paving, 0.55f, groundSplit: false);
            AddWalledRoofBox(b, -hw - 0.35f, hw + 0.35f, pierBotY, deckY, zEnd, zEnd + 3.5f,
                dampStone, pierBrick, deckRoad, RealLook.StoneBlock, RealLook.StoneBlock, RealLook.Paving, 0.55f, groundSplit: false);

            SetSurf(b, 0);
            return b.ToMesh("ArchedBridge");
        }

        // =====================================================================================
        //  3. DATE PALMS — curved ringed trunk, lush notched arching fronds, orange dates
        // =====================================================================================

        static Mesh BuildDatePalm(int variant)
        {
            if (SceneryMeshBuilder.BakeSurfaces)
                return BuildRealDatePalm(variant, farLod: false);

            var b = new SceneryMeshBuilder();
            int seed = 41000 + variant * 577;
            var rng = new System.Random(seed);

            float height = variant == 0 ? 10.4f : (variant == 1 ? 12.2f : (variant == 2 ? 13.6f : 11.2f));
            float leanAmt = variant == 0 ? 1.15f : (variant == 1 ? 0.75f : (variant == 2 ? 1.40f : 0.95f));
            float leanAz = variant * 1.65f + 0.35f;
            Vector3 leanDir = new Vector3(Mathf.Cos(leanAz), 0f, Mathf.Sin(leanAz));

            // 1. Smooth curved ringed trunk (7 stepped leaf-scar rings x 6 sides -> 90 tris, alpha = 1).
            const int rings = 7;
            const int segs = 6;
            Vector3 crownPos = Vector3.zero;
            float trunkV = 0f;
            for (int r = 0; r < rings; r++)
            {
                float u0 = r / (float)rings;
                float u1 = (r + 1) / (float)rings;
                float y0 = Mathf.Lerp(-0.45f, height, u0);
                float y1 = Mathf.Lerp(-0.45f, height, u1);

                float b0 = Mathf.Sin(u0 * Mathf.PI * 0.65f) * leanAmt;
                float b1 = Mathf.Sin(u1 * Mathf.PI * 0.65f) * leanAmt;
                Vector3 p0 = leanDir * b0 + Vector3.up * y0;
                Vector3 p1 = leanDir * b1 + Vector3.up * y1;

                float baseR = Mathf.Lerp(0.41f, 0.24f, Mathf.Pow(u0, 0.65f));
                if (r == 0) baseR *= 1.24f;
                float rBot = baseR * 0.89f;
                float rTop = baseR * 1.09f;

                Color cBot = Color.Lerp(PalmBarkShd, PalmBarkSun, u0 * 0.35f);
                Color cTop = Color.Lerp(PalmBarkSun, BrickPale, 0.14f);
                float ringShade = (r == 0) ? 0.35f : (r == rings - 1 ? 0.25f : 0f);
                SetSurf(b, RealLook.PalmBark, 0.55f, false, ringShade);
                if (SceneryMeshBuilder.BakeSurfaces)
                {
                    AddSmoothWrappedCylinder(b, p0, p1, rBot, rTop, segs, cBot, cTop,
                        capTop: (r == rings - 1), capBot: false, vOffset: trunkV);
                    trunkV += Vector3.Distance(p0, p1);
                }
                else
                {
                    FoliageMeshes.AddSmoothCylinder(b, p0, p1, rBot, rTop, segs, cBot, cTop, capTop: (r == rings - 1), capBot: false);
                }
                crownPos = p1;
            }

            // Smooth rounded palm crown heart (20 tris, alpha = 1).
            SetSurf(b, RealLook.PalmBark, 0.55f, false, 0.35f);
            FoliageMeshes.AddSmoothBerryOrNut(b, crownPos + Vector3.up * 0.15f, new Vector3(0.42f, 0.44f, 0.42f),
                WoodDark, PalmBarkShd, PalmBarkSun, sway01: -1f);

            // 2. Smooth hanging golden-orange date clusters beneath the lower fronds (no photo on fruit).
            SetSurf(b, 0);
            if (variant != 2)
            {
                const int bunches = 3;
                for (int d = 0; d < bunches; d++)
                {
                    float a = d * (Mathf.PI * 2f / bunches) + variant * 0.7f;
                    Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 stalkEnd = crownPos + outDir * 0.64f - Vector3.up * 0.45f;
                    FoliageMeshes.AddSmoothBerryOrNut(b, stalkEnd - Vector3.up * 0.32f, new Vector3(0.25f, 0.42f, 0.25f),
                        DateDark, DateOrange, new Color(0.98f, 0.68f, 0.18f), sway01: 0.14f);
                }
            }

            // 3. Crown of 11 smooth 5-segment arching ribbed fronds (no photo on leaves).
            const int upperFronds = 5;
            const int lowerFronds = 6;
            Vector3 crownCenter = crownPos + Vector3.up * 0.40f;
            Color underUpper = Palette.Darker(PalmLeafMid, 0.26f);
            Color underLower = Palette.Darker(PalmLeafDk, 0.26f);

            for (int f = 0; f < upperFronds; f++)
            {
                float az = (f / (float)upperFronds) * (Mathf.PI * 2f) + SceneryNoise.Range(rng, -0.18f, 0.18f);
                float len = SceneryNoise.Range(rng, 2.85f, 3.55f);
                float lift = SceneryNoise.Range(rng, 1.35f, 1.85f);
                float droop = SceneryNoise.Range(rng, -0.15f, 0.30f);
                Color tipC = SceneryNoise.JitterColor(PalmLeafSun, 0.04f, rng);
                FoliageMeshes.AddSmoothPalmFrond(b, crownPos + Vector3.up * 0.25f, az, len, lift, droop, 0.76f,
                    segs: 5, baseSway: 0.14f, tipSway: 0.86f, PalmLeafMid, tipC, underUpper, crownCenter);
            }

            for (int f = 0; f < lowerFronds; f++)
            {
                float az = (f / (float)lowerFronds) * (Mathf.PI * 2f) + 0.35f + SceneryNoise.Range(rng, -0.16f, 0.16f);
                float len = SceneryNoise.Range(rng, 3.45f, 4.35f);
                float lift = SceneryNoise.Range(rng, 0.72f, 1.15f);
                float droop = SceneryNoise.Range(rng, -1.28f, -0.68f);
                Color tipC = SceneryNoise.JitterColor(PalmLeafMid, 0.04f, rng);
                FoliageMeshes.AddSmoothPalmFrond(b, crownPos + Vector3.up * 0.08f, az, len, lift, droop, 0.90f,
                    segs: 5, baseSway: 0.14f, tipSway: 0.90f, PalmLeafDk, tipC, underLower, crownCenter);
            }

            return b.ToMesh("DatePalm_" + variant);
        }

        /// <summary>
        /// Real-look Baghdad date palm (Phoenix dactylifera):
        /// - Near mesh (~2,476 tris <= 2,600): slightly bent 0.28..0.36 m trunk widening at foot with
        ///   stepped diamond leaf-base relief and sunlit grey-brown PalmBark; 28 green fronds in 3 rings
        ///   (7 upright young, 12 arching mid, 9 hanging old) x 14 V-angled two-sided leaflet pairs +
        ///   5 dry brown hanging fronds + muted orange-brown date bunches on 3 of 4 variants.
        /// - Far/background mesh (377 tris <= 400): same silhouette with 13 fronds x 5 wide pairs.
        /// Foliage keeps wind weights (alpha &lt; 0.95) on all fronds and leaflets.
        /// </summary>
        static Mesh BuildRealDatePalm(int variant, bool farLod)
        {
            var b = new SceneryMeshBuilder();
            int seed = 42100 + variant * 631 + (farLod ? 97 : 0);
            var rng = new System.Random(seed);

            float height = variant == 0 ? 10.4f : (variant == 1 ? 12.2f : (variant == 2 ? 13.6f : 11.2f));
            float leanAmt = variant == 0 ? 1.05f : (variant == 1 ? 0.72f : (variant == 2 ? 1.32f : 0.90f));
            float leanAz = variant * 1.65f + 0.35f;
            Vector3 leanDir = new Vector3(Mathf.Cos(leanAz), 0f, Mathf.Sin(leanAz));

            // Shaft diameter 0.28..0.36 m (radius 0.14..0.18 m), flaring naturally at the root foot.
            float shaftR = 0.145f + (variant % 3) * 0.014f; // 0.29..0.35 m diameter
            float footR = shaftR * 1.62f;

            // Sunlit dusty grey-brown palm bark (never black — PhotoMean of PalmBark is 0.60, 0.56, 0.51).
            Color barkLit     = new Color(0.76f, 0.70f, 0.61f);
            Color barkMid     = new Color(0.65f, 0.58f, 0.49f);
            Color barkRecess  = new Color(0.52f, 0.45f, 0.37f);

            // 1. Curved trunk with stepped diamond leaf-base rows (real 3D bumps) and wrapped PalmBark UVs.
            int rings = farLod ? 6 : 14;
            int segs = farLod ? 5 : 8;
            Vector3 crownPos = Vector3.zero;
            float trunkV = 0f;

            for (int r = 0; r < rings; r++)
            {
                float u0 = r / (float)rings;
                float u1 = (r + 1) / (float)rings;
                float y0 = Mathf.Lerp(-0.45f, height, u0);
                float y1 = Mathf.Lerp(-0.45f, height, u1);

                float bend0 = Mathf.Sin(u0 * Mathf.PI * 0.68f) * leanAmt;
                float bend1 = Mathf.Sin(u1 * Mathf.PI * 0.68f) * leanAmt;
                Vector3 p0 = leanDir * bend0 + Vector3.up * y0;
                Vector3 p1 = leanDir * bend1 + Vector3.up * y1;

                // Smooth root-foot widening over lower 18% of trunk, gentle taper upward.
                float flare0 = 1f - SceneryNoise.SmoothStep(0.0f, 0.18f, u0);
                float flare1 = 1f - SceneryNoise.SmoothStep(0.0f, 0.18f, u1);
                float radBase0 = Mathf.Lerp(shaftR * 1.06f, shaftR * 0.88f, u0) + (footR - shaftR) * flare0 * flare0;
                float radBase1 = Mathf.Lerp(shaftR * 1.06f, shaftR * 0.88f, u1) + (footR - shaftR) * flare1 * flare1;

                // Stepped collar flare: each leaf-base row steps slightly out toward its upper lip.
                float rBot = radBase0 * (farLod ? 0.96f : 0.92f);
                float rTop = radBase1 * (farLod ? 1.04f : 1.08f);

                float ringShade = (r == 0) ? 0.18f : (r == rings - 1 ? 0.15f : 0f);
                SetSurf(b, RealLook.PalmBark, 0.55f, false, ringShade);

                Vector3 segAxis = p1 - p0;
                float segLen = Mathf.Max(0.01f, segAxis.magnitude);
                Vector3 up = segAxis / segLen;
                Vector3 refAxis = Mathf.Abs(up.y) < 0.92f ? Vector3.up : Vector3.forward;
                Vector3 right = Vector3.Cross(refAxis, up).normalized;
                Vector3 fwd = Vector3.Cross(right, up).normalized;

                float rMid = 0.5f * (rBot + rTop);
                float v0 = trunkV;
                float v1 = trunkV + segLen;
                trunkV = v1;

                var botPts = new Vector3[segs];
                var topPts = new Vector3[segs];
                for (int j = 0; j < segs; j++)
                {
                    float ang = (j / (float)segs) * (Mathf.PI * 2f) + (farLod ? 0f : (r & 1) * (Mathf.PI / segs));
                    Vector3 dir = right * Mathf.Cos(ang) + fwd * Mathf.Sin(ang);
                    // Alternating diamond leaf-base bumps on near trunk so sunlight catches each scar!
                    float bumpBot = farLod ? 1f : ((((r + j) & 1) == 0) ? 1.07f : 0.94f);
                    float bumpTop = farLod ? 1f : ((((r + 1 + j) & 1) == 0) ? 1.09f : 0.95f);
                    botPts[j] = p0 + dir * (rBot * bumpBot);
                    topPts[j] = p1 + dir * (rTop * bumpTop);
                }

                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    float uA = (j / (float)segs) * (Mathf.PI * 2f) * rMid;
                    float uB = ((j + 1) / (float)segs) * (Mathf.PI * 2f) * rMid;
                    bool scarRidge = !farLod && (((r + j) & 1) == 0);
                    Color cBot = scarRidge ? barkMid : barkRecess;
                    Color cTop = scarRidge ? barkLit : barkMid;
                    b.AddQuadWithUV(botPts[j], topPts[j], topPts[jNext], botPts[jNext],
                        cBot, cTop, cTop, cBot,
                        new Vector2(uA, v0), new Vector2(uA, v1), new Vector2(uB, v1), new Vector2(uB, v0));
                    if (r == rings - 1)
                        b.AddFlatTriangle(p1, topPts[jNext], topPts[j], barkMid, barkMid, barkMid);
                }

                crownPos = p1;
            }

            // Crown heart & muted orange-brown date bunches on near palms (kept on 3 of 4 variants).
            if (!farLod)
            {
                SetSurf(b, RealLook.PalmBark, 0.55f, false, 0.18f);
                FoliageMeshes.AddSmoothBerryOrNut(b, crownPos + Vector3.up * 0.10f, new Vector3(0.28f, 0.30f, 0.28f),
                    barkRecess, barkMid, barkLit, sway01: -1f);

                SetSurf(b, 0);
                if (variant != 2)
                {
                    Color dateMutedMid  = new Color(0.60f, 0.38f, 0.17f);
                    Color dateMutedDark = new Color(0.41f, 0.24f, 0.10f);
                    Color dateMutedLit  = new Color(0.71f, 0.48f, 0.22f);
                    const int bunches = 3;
                    for (int d = 0; d < bunches; d++)
                    {
                        float a = d * (Mathf.PI * 2f / bunches) + variant * 0.75f;
                        Vector3 outDir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        Vector3 bunchCenter = crownPos + outDir * 0.48f - Vector3.up * 0.42f;
                        AddFacetedBlob(b, bunchCenter, new Vector3(0.18f, 0.32f, 0.18f),
                            dateMutedMid, dateMutedDark, dateMutedLit, 6);
                        // Short amber date stalk connecting cluster into the crown heart.
                        Vector3 stalkA = crownPos + outDir * 0.18f - Vector3.up * 0.04f;
                        Vector3 stalkB = bunchCenter + Vector3.up * 0.22f;
                        Vector3 sSide = new Vector3(-outDir.z, 0f, outDir.x) * 0.025f;
                        b.AddFlatQuad(stalkA - sSide, stalkB - sSide, stalkB + sSide, stalkA + sSide,
                            dateMutedDark, dateMutedMid, dateMutedMid, dateMutedDark);
                        b.AddFlatQuad(stalkB - sSide, stalkA - sSide, stalkA + sSide, stalkB + sSide,
                            dateMutedDark, dateMutedMid, dateMutedMid, dateMutedDark);
                    }
                }
            }

            // Lighter dusty grey-green to olive date-palm foliage (transmits sky light, never black against sky).
            SetSurf(b, 0);
            Color oliveDeep   = new Color(0.420f, 0.480f, 0.300f);
            Color oliveMid    = new Color(0.505f, 0.555f, 0.355f);
            Color oliveDusty  = new Color(0.595f, 0.625f, 0.420f);
            Color oliveTip    = new Color(0.655f, 0.645f, 0.415f); // slightly yellower sun-baked tip
            Color oliveUnder  = Color.Lerp(oliveDeep, oliveMid, 0.38f);
            Color dryBase     = new Color(0.530f, 0.440f, 0.310f); // dry hanging dead frond base
            Color dryTip      = new Color(0.620f, 0.525f, 0.375f); // dry straw-brown tip
            Color dryUnder    = Color.Lerp(dryBase, dryTip, 0.22f);

            int dryCount   = farLod ? 2 : 5;
            int ring1Count = farLod ? 3 : 7;  // young upright fronds
            int ring2Count = farLod ? 6 : 12; // middle arching fronds (far: 3+6+5 = 14 green fronds x 9 narrow pairs = 665 tris)
            int ring3Count = farLod ? 5 : 9;  // older hanging fronds
            int leafletPairs = farLod ? 9 : 14;

            // 2. Dry brown hanging fronds tucked beneath the green crown (4..6 on near palms).
            for (int f = 0; f < dryCount; f++)
            {
                float az = (f / (float)dryCount) * (Mathf.PI * 2f) + variant * 0.45f + SceneryNoise.Range(rng, -0.22f, 0.22f);
                float len = SceneryNoise.Range(rng, 1.55f, 2.25f);
                float lift = SceneryNoise.Range(rng, 0.05f, 0.22f);
                float droop = SceneryNoise.Range(rng, -2.05f, -1.45f);
                AddRealPalmFrond(b, crownPos - Vector3.up * 0.06f, az, len, lift, droop,
                    farLod ? 4 : 5, farLod ? 1 : 3, farLod ? 0.48f : 0.44f, farLod ? 0.095f : 0.085f,
                    dryBase, dryTip, dryUnder,
                    baseSway: 0.08f, tipSway: 0.48f, farLod, rng);
            }

            // 3. Ring 1: young upright fronds rising from the heart of the crown.
            for (int f = 0; f < ring1Count; f++)
            {
                float az = (f / (float)ring1Count) * (Mathf.PI * 2f) + variant * 0.31f + SceneryNoise.Range(rng, -0.18f, 0.18f);
                float len = SceneryNoise.Range(rng, 2.05f, 2.65f);
                float lift = SceneryNoise.Range(rng, 1.85f, 2.45f);
                float droop = SceneryNoise.Range(rng, 0.15f, 0.65f);
                Color bCol = SceneryNoise.JitterColor(oliveMid, 0.03f, rng);
                Color tCol = SceneryNoise.JitterColor(oliveDusty, 0.03f, rng);
                AddRealPalmFrond(b, crownPos + Vector3.up * 0.22f, az, len, lift, droop,
                    leafletPairs, farLod ? 1 : 4, farLod ? 0.56f : 0.54f, farLod ? 0.098f : 0.090f,
                    bCol, Color.Lerp(tCol, oliveTip, 0.45f), oliveUnder,
                    baseSway: 0.12f, tipSway: 0.78f, farLod, rng);
            }

            // 4. Ring 2: full middle arching fronds forming the main feathery canopy.
            for (int f = 0; f < ring2Count; f++)
            {
                float az = (f / (float)ring2Count) * (Mathf.PI * 2f) + 0.24f + variant * 0.52f + SceneryNoise.Range(rng, -0.15f, 0.15f);
                float len = SceneryNoise.Range(rng, 2.95f, 3.70f);
                float lift = SceneryNoise.Range(rng, 1.15f, 1.65f);
                float droop = SceneryNoise.Range(rng, -0.75f, -0.15f);
                Color bCol = SceneryNoise.JitterColor((f & 1) == 0 ? oliveMid : oliveDeep, 0.03f, rng);
                Color tCol = SceneryNoise.JitterColor((f & 1) == 0 ? oliveDusty : oliveTip, 0.03f, rng);
                AddRealPalmFrond(b, crownPos + Vector3.up * 0.14f, az, len, lift, droop,
                    leafletPairs, farLod ? 1 : 4, farLod ? 0.72f : 0.68f, farLod ? 0.112f : 0.095f,
                    bCol, tCol, oliveUnder,
                    baseSway: 0.14f, tipSway: 0.86f, farLod, rng);
            }

            // 5. Ring 3: older lower arching & hanging fronds framing the crown underside.
            for (int f = 0; f < ring3Count; f++)
            {
                float az = (f / (float)ring3Count) * (Mathf.PI * 2f) + 0.48f + variant * 0.19f + SceneryNoise.Range(rng, -0.17f, 0.17f);
                float len = SceneryNoise.Range(rng, 2.75f, 3.45f);
                float lift = SceneryNoise.Range(rng, 0.45f, 0.85f);
                float droop = SceneryNoise.Range(rng, -1.65f, -1.00f);
                Color bCol = SceneryNoise.JitterColor(oliveDeep, 0.03f, rng);
                Color tCol = SceneryNoise.JitterColor(Color.Lerp(oliveMid, oliveTip, 0.55f), 0.03f, rng);
                AddRealPalmFrond(b, crownPos + Vector3.up * 0.04f, az, len, lift, droop,
                    leafletPairs, farLod ? 1 : 4, farLod ? 0.68f : 0.64f, farLod ? 0.108f : 0.095f,
                    bCol, tCol, oliveUnder,
                    baseSway: 0.14f, tipSway: 0.90f, farLod, rng);
            }

            return b.ToMesh((farLod ? "DatePalmFar_" : "DatePalm_") + variant);
        }

        static void AddRealPalmFrond(SceneryMeshBuilder b, Vector3 origin, float azRad,
                                     float len, float lift, float droop,
                                     int leafletPairs, int ribSegs, float maxLeafLen, float leafBaseW,
                                     Color baseCol, Color tipCol, Color underCol,
                                     float baseSway, float tipSway, bool farLod, System.Random rng)
        {
            Vector3 fwd = new Vector3(Mathf.Cos(azRad), 0f, Mathf.Sin(azRad));
            Vector3 side = new Vector3(-fwd.z, 0f, fwd.x); // Cross(up, fwd) = -side; Cross(fwd, side) = -up

            // Cubic-like quadratic Bezier arch: P0 = origin, P1 = mid-lift, P2 = arching drooping tip.
            Vector3 p0 = origin;
            Vector3 p1 = origin + fwd * (len * 0.48f) + Vector3.up * lift;
            Vector3 p2 = origin + fwd * len + Vector3.up * droop;

            Color ribBase = Color.Lerp(baseCol, new Color(0.55f, 0.50f, 0.34f), 0.35f);
            Color ribTip  = Color.Lerp(tipCol, new Color(0.62f, 0.56f, 0.36f), 0.30f);

            // 1. Curved thin midrib (two-sided tapered spine).
            if (farLod)
            {
                // Single 2-sided slender tapered spine quad (4 tris) keeping far palms <= 700 tris.
                Vector3 m = 0.25f * p0 + 0.5f * p1 + 0.25f * p2;
                float rw = 0.038f;
                Color c0 = WithFoliageAlpha(ribBase, baseSway);
                Color c1 = WithFoliageAlpha(ribTip, tipSway);
                Color cu = WithFoliageAlpha(underCol, (baseSway + tipSway) * 0.5f);
                AddTwoSidedLeafQuad(b, p0, m - side * rw, p2, m + side * rw, Vector3.up, c0, c1, cu);
            }
            else
            {
                for (int s = 0; s < ribSegs; s++)
                {
                    float u0 = s / (float)ribSegs;
                    float u1 = (s + 1) / (float)ribSegs;
                    Vector3 a = EvalQuadBezier(p0, p1, p2, u0);
                    Vector3 c = EvalQuadBezier(p0, p1, p2, u1);
                    float w0 = Mathf.Lerp(0.048f, 0.012f, u0);
                    float w1 = Mathf.Lerp(0.048f, 0.012f, u1);
                    float sw0 = Mathf.Lerp(baseSway, tipSway, u0);
                    float sw1 = Mathf.Lerp(baseSway, tipSway, u1);

                    Color ca = WithFoliageAlpha(Color.Lerp(ribBase, ribTip, u0), sw0);
                    Color cb = WithFoliageAlpha(Color.Lerp(ribBase, ribTip, u1), sw1);
                    Color cua = WithFoliageAlpha(underCol, sw0);
                    Color cub = WithFoliageAlpha(underCol, sw1);

                    Vector3 aL = a - side * w0;
                    Vector3 aR = a + side * w0;
                    Vector3 cL = c - side * w1;
                    Vector3 cR = c + side * w1;
                    AddTwoSidedLeafTri(b, aL, cL, cR, Vector3.up, ca, cb, cb, cua, cub, cub);
                    AddTwoSidedLeafTri(b, aL, cR, aR, Vector3.up, ca, cb, ca, cua, cub, cua);
                }
            }

            // 2. Narrow pointed leaflets on both sides of the midrib, angled in a V with natural randomness.
            for (int i = 0; i < leafletPairs; i++)
            {
                float tPair = leafletPairs > 1 ? (i / (float)(leafletPairs - 1)) : 0.5f;
                float u = Mathf.Lerp(0.14f, 0.96f, tPair);

                Vector3 spinePos = EvalQuadBezier(p0, p1, p2, u);
                Vector3 tang = EvalQuadBezierTangent(p0, p1, p2, u);
                float tLen = tang.magnitude;
                Vector3 tanDir = tLen > 1e-4f ? (tang / tLen) : fwd;
                Vector3 frondUp = Vector3.Cross(side, tanDir);
                if (frondUp.sqrMagnitude < 1e-5f) frondUp = Vector3.up;
                else frondUp.Normalize();
                if (frondUp.y < -0.2f) frondUp = -frondUp;

                // Bell-shaped leaflet length profile: shorter near base and tip, fullest along mid-frond.
                float env = Mathf.Sin(Mathf.Pow(Mathf.Clamp01(tPair * 0.90f + 0.08f), 0.85f) * Mathf.PI);
                float baseLeafLen = maxLeafLen * Mathf.Clamp(env, 0.32f, 1.0f);
                float halfBase = leafBaseW * (0.65f + 0.45f * env);
                float sway = Mathf.Lerp(baseSway, tipSway, Mathf.Pow(u, 1.1f));

                Color cBase = WithFoliageAlpha(Color.Lerp(baseCol, tipCol, u * 0.65f), sway * 0.92f);
                Color cTip  = WithFoliageAlpha(Color.Lerp(baseCol, tipCol, Mathf.Clamp01(u * 0.85f + 0.22f)), sway);
                Color cUnderBase = WithFoliageAlpha(Color.Lerp(underCol, baseCol, u * 0.30f), sway * 0.92f);
                Color cUnderTip  = WithFoliageAlpha(Color.Lerp(underCol, tipCol, u * 0.35f), sway);

                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    float lenJit = baseLeafLen * SceneryNoise.Range(rng, 0.86f, 1.14f);
                    float fwdSweep = SceneryNoise.Range(rng, 0.42f, 0.66f);
                    // V-dihedral angle lifting leaflets upward into a crisp V along the frond, slightly drooping near tips.
                    float vLift = Mathf.Lerp(0.46f, 0.16f, tPair) + SceneryNoise.Range(rng, -0.14f, 0.16f);
                    float gravityDip = (tPair > 0.55f ? -0.14f * (tPair - 0.55f) : 0f) + SceneryNoise.Range(rng, -0.04f, 0.03f);

                    Vector3 leafDir = (side * sgn + tanDir * fwdSweep + frondUp * vLift + Vector3.up * gravityDip).normalized;
                    Vector3 b0 = spinePos - tanDir * halfBase;
                    Vector3 b1 = spinePos + tanDir * halfBase;
                    Vector3 tip = spinePos + leafDir * lenJit - Vector3.up * (lenJit * (0.14f + 0.18f * tPair));

                    Vector3 upHint = (frondUp * 0.75f + Vector3.up * 0.40f + side * (sgn * 0.25f)).normalized;
                    AddTwoSidedLeafTri(b, b0, b1, tip, upHint, cBase, cBase, cTip, cUnderBase, cUnderBase, cUnderTip);
                }
            }
        }

        static Vector3 EvalQuadBezier(Vector3 p0, Vector3 p1, Vector3 p2, float t)
        {
            float it = 1f - t;
            return (it * it) * p0 + (2f * it * t) * p1 + (t * t) * p2;
        }

        static Vector3 EvalQuadBezierTangent(Vector3 p0, Vector3 p1, Vector3 p2, float t)
        {
            return 2f * (1f - t) * (p1 - p0) + 2f * t * (p2 - p1);
        }

        // =====================================================================================
        //  4. TIGRIS BOATS — round woven-reed gufa boats & slim wooden balam canoe
        // =====================================================================================

        static Mesh BuildGufaBoat(int variant)
        {
            var b = new SceneryMeshBuilder();
            bool hasFigure = variant >= 2;
            float radius = (variant % 2 == 0) ? 1.55f : 1.32f;
            float height = 0.96f;

            Color reedSun = new Color(0.685f, 0.545f, 0.335f);
            Color reedMid = new Color(0.540f, 0.415f, 0.245f);
            Color pitchDark = new Color(0.220f, 0.185f, 0.145f);
            Color rimCol = new Color(0.760f, 0.625f, 0.405f);

            const int segs = 12;
            float[] ys   = { -0.22f, 0.04f, 0.30f, 0.56f, 0.80f, height };
            float[] rads = { radius * 0.72f, radius * 0.96f, radius * 1.03f, radius * 1.00f, radius * 0.96f, radius * 0.89f };
            Color[] cols = { pitchDark, pitchDark, reedMid, reedSun, reedMid, rimCol };

            int ringCount = ys.Length;
            var ringVerts = new Vector3[ringCount * segs];
            for (int r = 0; r < ringCount; r++)
            {
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * (Mathf.PI * 2f);
                    float weave = 1f + (((r + j) & 1) == 0 ? 0.025f : -0.025f);
                    ringVerts[r * segs + j] = new Vector3(Mathf.Cos(a) * rads[r] * weave, ys[r], Mathf.Sin(a) * rads[r] * weave);
                }
            }

            int strips = ringCount - 1;
            var botCols = new Color[strips * segs];
            var topCols = new Color[strips * segs];
            for (int s = 0; s < strips; s++)
            {
                for (int j = 0; j < segs; j++)
                {
                    botCols[s * segs + j] = cols[s];
                    topCols[s * segs + j] = cols[s + 1];
                }
            }

            SetSurf(b, RealLook.Linen, 0.0f);
            b.AddStratifiedLoft(ringVerts, ringCount, segs, botCols, topCols,
                capTop: false, Vector3.zero, rimCol, rimCol, creaseCos: 0.70f);

            float innerR = radius * 0.76f;
            float floorY = 0.24f;
            Vector3 floorCenter = new Vector3(0f, floorY, 0f);
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                float a0 = (j / (float)segs) * (Mathf.PI * 2f);
                float a1 = (jNext / (float)segs) * (Mathf.PI * 2f);

                Vector3 out0 = ringVerts[(ringCount - 1) * segs + j];
                Vector3 out1 = ringVerts[(ringCount - 1) * segs + jNext];
                Vector3 in0 = new Vector3(Mathf.Cos(a0) * innerR, height - 0.02f, Mathf.Sin(a0) * innerR);
                Vector3 in1 = new Vector3(Mathf.Cos(a1) * innerR, height - 0.02f, Mathf.Sin(a1) * innerR);
                Vector3 fl0 = new Vector3(Mathf.Cos(a0) * (innerR * 0.92f), floorY, Mathf.Sin(a0) * (innerR * 0.92f));
                Vector3 fl1 = new Vector3(Mathf.Cos(a1) * (innerR * 0.92f), floorY, Mathf.Sin(a1) * (innerR * 0.92f));

                SetSurf(b, RealLook.Linen, 0.0f, false, 0f);
                b.AddFlatQuad(in0, in1, out1, out0, rimCol, rimCol, rimCol, rimCol);
                SetSurf(b, RealLook.Linen, 0.0f, false, 0.35f);
                b.AddFlatQuad(in0, fl0, fl1, in1, reedMid, pitchDark, pitchDark, reedMid);
                b.AddFlatTriangle(floorCenter, fl1, fl0, pitchDark, pitchDark, pitchDark);
            }

            SetSurf(b, RealLook.Planks, 0.25f);
            AddAxisBox(b, -innerR * 0.92f, innerR * 0.92f, 0.42f, 0.52f, -0.22f, 0.22f, WoodDark, WoodMid, WoodLight);

            if (hasFigure)
            {
                Color tunic = variant == 2 ? new Color(0.86f, 0.80f, 0.66f) : new Color(0.32f, 0.48f, 0.56f);
                Color tunicShd = Palette.Darker(tunic, 0.28f);
                Color skin = new Color(0.76f, 0.56f, 0.40f);
                Color clothWrap = new Color(0.78f, 0.66f, 0.48f);

                SetSurf(b, RealLook.Linen, 0.0f);
                AddCylinder(b, new Vector3(0f, 0.52f, -0.04f), new Vector3(0f, 1.24f, 0.04f),
                    0.26f, 0.22f, 6, tunicShd, tunic, capTop: true, capBot: false);
                SetSurf(b, 0);
                AddFacetedBlob(b, new Vector3(0f, 1.46f, 0.06f), new Vector3(0.18f, 0.21f, 0.19f),
                    skin, Palette.Darker(skin, 0.22f), clothWrap, 5);
                SetSurf(b, RealLook.Linen, 0.0f);
                AddFacetedBlob(b, new Vector3(0f, 1.56f, 0.04f), new Vector3(0.21f, 0.14f, 0.21f),
                    clothWrap, Palette.Darker(clothWrap, 0.22f), BrickPale, 5);

                SetSurf(b, RealLook.Planks, 0.25f);
                AddOrientedBeam(b,
                    new Vector3(-0.30f, 1.10f, 0.18f),
                    new Vector3(radius * 1.28f, -0.22f, 0.34f),
                    0.036f, 0.036f, WoodDark, WoodLight, Vector3.up);
                AddOrientedBeam(b,
                    new Vector3(radius * 1.05f, 0.05f, 0.32f),
                    new Vector3(radius * 1.42f, -0.35f, 0.36f),
                    0.095f, 0.024f, WoodDark, WoodMid, Vector3.up);
            }

            SetSurf(b, 0);
            return b.ToMesh("GufaBoat_" + variant);
        }

        static Mesh BuildBalamCanoe(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color hullDark = new Color(0.27f, 0.17f, 0.10f);
            Color hullMid  = new Color(0.42f, 0.27f, 0.16f);
            Color gunwale  = new Color(0.58f, 0.40f, 0.24f);

            const int stations = 9;
            float[] zs =     { -3.85f, -3.10f, -2.15f, -1.05f,  0.00f,  1.05f,  2.15f,  3.10f,  3.85f };
            float[] beams =  {  0.04f,  0.26f,  0.52f,  0.66f,  0.70f,  0.66f,  0.52f,  0.26f,  0.04f };
            float[] keelYs = {  0.86f,  0.10f, -0.18f, -0.24f, -0.26f, -0.24f, -0.18f,  0.10f,  0.86f };
            float[] railYs = {  1.10f,  0.68f,  0.48f,  0.42f,  0.40f,  0.42f,  0.48f,  0.68f,  1.10f };

            for (int i = 0; i < stations - 1; i++)
            {
                Vector3 k0 = new Vector3(0f, keelYs[i], zs[i]);
                Vector3 k1 = new Vector3(0f, keelYs[i + 1], zs[i + 1]);
                Vector3 rL0 = new Vector3(-beams[i],     railYs[i],     zs[i]);
                Vector3 rL1 = new Vector3(-beams[i + 1], railYs[i + 1], zs[i + 1]);
                Vector3 rR0 = new Vector3( beams[i],     railYs[i],     zs[i]);
                Vector3 rR1 = new Vector3( beams[i + 1], railYs[i + 1], zs[i + 1]);

                SetSurf(b, RealLook.Planks, 0.25f, false, 0f);
                b.AddFlatQuad(k1, rL1, rL0, k0, hullDark, hullMid, hullMid, hullDark);
                b.AddFlatQuad(k0, rR0, rR1, k1, hullDark, hullMid, hullMid, hullDark);
                SetSurf(b, RealLook.Planks, 0.25f, false, 0.25f);
                b.AddFlatQuad(k0, rL0, rL1, k1, hullDark, gunwale, gunwale, hullDark);
                b.AddFlatQuad(k1, rR1, rR0, k0, hullDark, gunwale, gunwale, hullDark);
            }

            SetSurf(b, RealLook.Planks, 0.25f);
            AddAxisBox(b, -0.58f, 0.58f, 0.24f, 0.34f, -1.25f, -0.90f, hullDark, gunwale, gunwale);
            AddAxisBox(b, -0.64f, 0.64f, 0.24f, 0.34f, -0.18f,  0.18f, hullDark, gunwale, gunwale);
            AddAxisBox(b, -0.58f, 0.58f, 0.24f, 0.34f,  0.90f,  1.25f, hullDark, gunwale, gunwale);

            if (variant == 1)
            {
                Color sack = new Color(0.76f, 0.65f, 0.44f);
                SetSurf(b, RealLook.Linen, 0.0f);
                AddFacetedBlob(b, new Vector3(0f, 0.42f, -0.55f), new Vector3(0.36f, 0.26f, 0.46f),
                    sack, Palette.Darker(sack, 0.28f), BrickPale, 5);
                AddFacetedBlob(b, new Vector3(0.08f, 0.40f, 0.52f), new Vector3(0.32f, 0.24f, 0.40f),
                    Palette.Darker(sack, 0.12f), Palette.Darker(sack, 0.35f), sack, 5);
                SetSurf(b, RealLook.Planks, 0.25f);
                AddOrientedBeam(b, new Vector3(0.42f, 0.52f, -2.2f), new Vector3(0.48f, 0.56f, 2.4f),
                    0.032f, 0.032f, WoodDark, WoodLight, Vector3.up);
            }

            SetSurf(b, 0);
            return b.ToMesh("BalamCanoe_" + variant);
        }

        // =====================================================================================
        //  5. MARKET & STREET LIFE — clearly visible from chase camera over the lane walls!
        //     Warm-striped fruit stalls (oranges, pomegranates, watermelons, dates), tea stalls
        //     with gleaming samovars & stools, draped carpet benches (no upright flags!), stacked
        //     crates, spice sacks, parked wooden carts, potted plants & hanging lanterns.
        //     All street-facing props face +Z.
        // =====================================================================================

        static Mesh BuildMarketStall(int variant)
        {
            var b = new SceneryMeshBuilder();
            bool real = SceneryMeshBuilder.BakeSurfaces;
            SceneryMeshBuilder detail = real ? new SceneryMeshBuilder() : null;
            SceneryMeshBuilder db = detail ?? b;
            Color wDark, wMid, wLit, wBleach;
            RealWoodColors(out wDark, out wMid, out wLit, out wBleach);
            float woodTint = real ? 0.35f : 0.25f;

            Color stripeA = RealMute(AwningMain[variant], 0.56f, 0.82f);
            Color stripeB = RealMute(AwningAlt[variant], 0.58f, 0.84f);
            Color stripeC = RealMute(AwningTrim[variant], 0.54f, 0.82f);
            Color glassWarm = RealMute(new Color(1.00f, 0.89f, 0.54f), 0.72f, 0.90f);

            const float w = 4.1f;
            const float d = 2.15f;
            const float hw = w * 0.5f;
            const float hd = d * 0.5f;

            // 4 sturdy timber posts supporting the sloped awning.
            float backH = 3.28f;
            float frontH = 2.55f;
            SetSurf(b, RealLook.Planks, woodTint, turn: true);
            AddAxisBox(b, -hw, -hw + 0.13f, -0.20f, backH, -hd, -hd + 0.13f, wDark, wMid, wLit);
            AddAxisBox(b,  hw - 0.13f,  hw, -0.20f, backH, -hd, -hd + 0.13f, wDark, wMid, wLit);
            AddAxisBox(b, -hw, -hw + 0.13f, -0.20f, frontH, hd - 0.13f, hd, wDark, wMid, wLit);
            AddAxisBox(b,  hw - 0.13f,  hw, -0.20f, frontH, hd - 0.13f, hd, wDark, wMid, wLit);

            if (real)
            {
                // Sun-faded woven awning with 4 cm catenary sag between poles and slightly torn uneven front hem.
                Color[] realStripes = { stripeA, stripeB, stripeC };
                AddRealAwningCanopy(b, -(w + 0.52f) * 0.5f, (w + 0.52f) * 0.5f,
                    backH + 0.08f, frontH + 0.04f, -hd - 0.18f, hd + 0.42f,
                    realStripes, stripes: 8, sagAmount: 0.045f, seed: 5100 + variant * 131);
            }
            else
            {
                // Bold warm-striped cloth canopy overhanging slightly toward the road (+Z) with valance.
                const int stripes = 6;
                float sw = (w + 0.52f) / stripes;
                for (int s = 0; s < stripes; s++)
                {
                    float x0 = -(w + 0.52f) * 0.5f + s * sw;
                    float x1 = x0 + sw;
                    Color c = (s % 3 == 0) ? stripeA : ((s % 3 == 1) ? stripeB : stripeC);
                    Color cDark = Palette.Darker(c, 0.28f);

                    Vector3 bL = new Vector3(x0, backH + 0.08f, -hd - 0.18f);
                    Vector3 bR = new Vector3(x1, backH + 0.08f, -hd - 0.18f);
                    Vector3 fL = new Vector3(x0, frontH + 0.04f, hd + 0.42f);
                    Vector3 fR = new Vector3(x1, frontH + 0.04f, hd + 0.42f);

                    SetSurf(b, RealLook.Linen, 0.0f, false, 0f);
                    b.AddFlatQuad(bL, fL, fR, bR, c, c, c, c);
                    SetSurf(b, RealLook.Linen, 0.0f, false, 0.35f);
                    b.AddFlatQuad(bR, fR, fL, bL, cDark, cDark, cDark, cDark);

                    float drop = (s % 2 == 0) ? 0.36f : 0.29f;
                    Vector3 vL = fL - Vector3.up * drop;
                    Vector3 vR = fR - Vector3.up * drop;
                    SetSurf(b, RealLook.Linen, 0.0f, false, 0f);
                    b.AddFlatQuad(fL, vL, vR, fR, c, cDark, cDark, c);
                    SetSurf(b, RealLook.Linen, 0.0f, false, 0.35f);
                    b.AddFlatQuad(fR, vR, vL, fL, cDark, cDark, cDark, cDark);
                }
            }

            // Hanging warm brass lantern suspended under front awning eaves (non-shadow detail in real mode).
            AddLanternHead(db, new Vector3(0.0f, frontH - 0.52f, hd + 0.14f), 0.84f, RealMute(BrassDark, 0.72f, 0.90f), glassWarm);

            // Raised tiered wooden produce stand under awning (SurfaceShade 0.35).
            SetSurf(b, RealLook.Planks, woodTint, false, 0.35f);
            AddAxisBox(b, -hw + 0.10f, hw - 0.10f, 0.0f, 0.98f, -hd + 0.14f, hd - 0.05f, wDark, wMid, wLit);
            AddAxisBox(b, -hw + 0.16f, hw - 0.16f, 0.98f, 1.32f, -hd + 0.16f, 0.05f, wDark, wMid, wLit);

            // 4 overflowing produce displays under awning: oranges, pomegranates, watermelons, AND golden-amber dates!
            db.SurfaceShade = 0.35f;
            AddFruitCrate(db, new Vector3(-1.38f, 1.32f, -0.35f), 0.95f, 0.36f, 0.78f, fruitKind: 0); // oranges
            AddFruitCrate(db, new Vector3(-0.44f, 1.32f, -0.35f), 0.95f, 0.36f, 0.78f, fruitKind: 1); // pomegranates
            AddFruitCrate(db, new Vector3( 0.48f, 1.32f, -0.35f), 0.95f, 0.36f, 0.78f, fruitKind: 3); // golden/amber dates!
            AddFruitCrate(db, new Vector3( 1.40f, 1.32f, -0.35f), 0.98f, 0.38f, 0.80f, fruitKind: 2); // watermelons

            // Lower front-tier sacks & brimming produce crate toward the street!
            AddFruitCrate(db, new Vector3(-0.92f, 0.98f, 0.54f), 1.02f, 0.34f, 0.72f, fruitKind: (variant + 0) % 4);
            AddSpiceSack(db, new Vector3(0.18f, 0.92f, 0.56f), new Color(0.90f, 0.64f, 0.12f), 0.82f); // turmeric gold
            AddSpiceSack(db, new Vector3(1.12f, 0.92f, 0.56f), new Color(0.76f, 0.20f, 0.14f), 0.82f); // crimson sumac
            db.SurfaceShade = 0f;
            AddSpiceSack(db, new Vector3(-1.55f, 0.0f, hd + 0.24f), new Color(0.62f, 0.34f, 0.12f), 1.00f); // dates sack

            SetSurf(b, 0);
            if (detail != null) SetSurf(detail, 0);
            return FinishSplitMeshes("MarketStall_" + variant, b, detail);
        }

        static Mesh BuildTeaStall(int variant)
        {
            var b = new SceneryMeshBuilder();
            bool real = SceneryMeshBuilder.BakeSurfaces;
            SceneryMeshBuilder detail = real ? new SceneryMeshBuilder() : null;
            SceneryMeshBuilder db = detail ?? b;
            Color wDark, wMid, wLit, wBleach;
            RealWoodColors(out wDark, out wMid, out wLit, out wBleach);
            float woodTint = real ? 0.35f : 0.25f;

            Color stripeA = RealMute(variant == 0 ? new Color(0.78f, 0.28f, 0.18f) : new Color(0.84f, 0.54f, 0.16f), 0.56f, 0.82f);
            Color stripeB = RealMute(new Color(0.94f, 0.89f, 0.77f), 0.58f, 0.84f);
            Color glassWarm = RealMute(new Color(1.00f, 0.89f, 0.54f), 0.72f, 0.90f);

            const float w = 4.4f;
            const float hw = w * 0.5f;
            float backH = 3.22f;
            float frontH = 2.60f;

            // Timber canopy frame.
            SetSurf(b, RealLook.Planks, woodTint, turn: true);
            AddAxisBox(b, -hw, -hw + 0.13f, -0.20f, backH, -1.55f, -1.42f, wDark, wMid, wLit);
            AddAxisBox(b,  hw - 0.13f,  hw, -0.20f, backH, -1.55f, -1.42f, wDark, wMid, wLit);
            AddAxisBox(b, -hw, -hw + 0.13f, -0.20f, frontH,  0.96f,  1.09f, wDark, wMid, wLit);
            AddAxisBox(b,  hw - 0.13f,  hw, -0.20f, frontH,  0.96f,  1.09f, wDark, wMid, wLit);

            if (real)
            {
                Color[] realStripes = { stripeA, stripeB };
                AddRealAwningCanopy(b, -(w + 0.48f) * 0.5f, (w + 0.48f) * 0.5f,
                    backH + 0.06f, frontH + 0.04f, -1.68f, 1.32f,
                    realStripes, stripes: 8, sagAmount: 0.042f, seed: 5700 + variant * 157);
            }
            else
            {
                // Warm striped tea-house awning + hanging valance.
                const int stripes = 6;
                float sw = (w + 0.48f) / stripes;
                for (int s = 0; s < stripes; s++)
                {
                    float x0 = -(w + 0.48f) * 0.5f + s * sw;
                    float x1 = x0 + sw;
                    Color c = (s % 2 == 0) ? stripeA : stripeB;
                    Color cShd = Palette.Darker(c, 0.26f);
                    Vector3 bL = new Vector3(x0, backH + 0.06f, -1.68f);
                    Vector3 bR = new Vector3(x1, backH + 0.06f, -1.68f);
                    Vector3 fL = new Vector3(x0, frontH + 0.04f, 1.32f);
                    Vector3 fR = new Vector3(x1, frontH + 0.04f, 1.32f);
                    SetSurf(b, RealLook.Linen, 0.0f, false, 0f);
                    b.AddFlatQuad(bL, fL, fR, bR, c, c, c, c);
                    SetSurf(b, RealLook.Linen, 0.0f, false, 0.35f);
                    b.AddFlatQuad(bR, fR, fL, bL, cShd, cShd, cShd, cShd);

                    Vector3 vL = fL - Vector3.up * 0.30f;
                    Vector3 vR = fR - Vector3.up * 0.30f;
                    SetSurf(b, RealLook.Linen, 0.0f, false, 0f);
                    b.AddFlatQuad(fL, vL, vR, fR, c, cShd, cShd, c);
                }
            }

            // Hanging brass tea-house lantern under front canopy (non-shadow detail in real mode).
            Color brassDk = RealMute(BrassDark, 0.70f, 0.90f);
            Color brassLt = RealMute(BrassSun, 0.70f, 0.88f);
            AddLanternHead(db, new Vector3(0.0f, frontH - 0.54f, 1.05f), 0.85f, brassDk, glassWarm);

            // Raised wooden serving counter under awning + gleaming brass SAMOVAR centerpiece (no photo on brass/glass!).
            SetSurf(b, RealLook.Planks, woodTint, false, 0.35f);
            AddAxisBox(b, -1.85f, 1.85f, 0.0f, 1.02f, -1.40f, -0.50f, wDark, wMid, wLit);

            SetSurf(db, 0);
            Vector3 samPos = new Vector3(-0.55f, 1.02f, -0.92f);
            AddCylinder(db, samPos, samPos + Vector3.up * 0.22f, 0.28f, 0.16f, 6, brassDk, brassLt, true, false);
            AddCylinder(db, samPos + Vector3.up * 0.22f, samPos + Vector3.up * 0.76f, 0.24f, 0.34f, 6, brassDk, brassLt, true, false);
            AddCylinder(db, samPos + Vector3.up * 0.76f, samPos + Vector3.up * 1.02f, 0.32f, 0.15f, 6, brassLt, brassDk, true, false);
            AddCylinder(db, samPos + Vector3.up * 1.02f, samPos + Vector3.up * 1.24f, 0.16f, 0.18f, 6, brassDk, brassLt, true, false);
            AddFacetedBlob(db, samPos + Vector3.up * 1.38f, new Vector3(0.18f, 0.15f, 0.18f), brassLt, brassDk, BrickPale, 5);
            AddAxisBox(db, samPos.x - 0.045f, samPos.x + 0.045f, samPos.y + 0.44f, samPos.y + 0.53f,
                samPos.z + 0.28f, samPos.z + 0.48f, brassDk, brassLt, brassLt);

            // Gleaming brass tea tray with amber tea glasses beside the samovar.
            AddCylinder(db, new Vector3(0.75f, 1.02f, -0.92f), new Vector3(0.75f, 1.08f, -0.92f),
                0.42f, 0.45f, 6, brassDk, brassLt, true, false);
            Color teaAmber = RealMute(new Color(0.80f, 0.36f, 0.10f), 0.70f, 0.88f);
            for (int g = 0; g < 3; g++)
            {
                float a = g * 2.1f;
                Vector3 gp = new Vector3(0.75f + Mathf.Cos(a) * 0.18f, 1.08f, -0.92f + Mathf.Sin(a) * 0.18f);
                AddCylinder(db, gp, gp + Vector3.up * 0.16f, 0.05f, 0.06f, 5, teaAmber, BrickPale, true, false);
            }

            // Two small round wooden tea tables & 4 low woven-seat stools out front + flanking potted plant!
            Vector3 tabL = new Vector3(-0.98f, 0f, 0.46f);
            Vector3 tabR = new Vector3( 0.96f, 0f, 0.52f);
            AddTeaTable(db, tabL);
            AddTeaTable(db, tabR);

            AddWoodenStool(db, tabL + new Vector3(-0.68f, 0f,  0.10f));
            AddWoodenStool(db, tabL + new Vector3( 0.52f, 0f,  0.52f));
            AddWoodenStool(db, tabR + new Vector3(-0.54f, 0f,  0.48f));
            AddWoodenStool(db, tabR + new Vector3( 0.66f, 0f, -0.05f));

            AddRooftopPlantPot(db, new Vector3(-hw - 0.15f, 0f, 0.85f), 1.05f);
            AddRooftopPlantPot(db, new Vector3( hw + 0.15f, 0f, 0.85f), 0.95f);

            SetSurf(b, 0);
            if (detail != null) SetSurf(detail, 0);
            return FinishSplitMeshes("TeaStall_" + variant, b, detail);
        }

        /// <summary>
        /// Sun-bleached cloth market awning with 3..5 cm catenary sag between poles and an uneven,
        /// slightly torn front hanging edge (Linen photo surface, shaded underside).
        /// </summary>
        static void AddRealAwningCanopy(SceneryMeshBuilder b, float xMin, float xMax,
                                        float backY, float frontY, float backZ, float frontZ,
                                        Color[] stripeCols, int stripes, float sagAmount, int seed)
        {
            const int slopeSegs = 2;
            float spanX = xMax - xMin;
            float sw = spanX / stripes;

            for (int s = 0; s < stripes; s++)
            {
                float u0 = s / (float)stripes;
                float u1 = (s + 1) / (float)stripes;
                float x0 = xMin + s * sw;
                float x1 = x0 + sw;

                // Subtle sun-fade bleaching near the top & slight per-strip age variation.
                Color baseC = stripeCols[s % stripeCols.Length];
                float fade = 0.08f + 0.10f * SceneryNoise.Hash(seed, s, 7);
                Color topC = Color.Lerp(baseC, new Color(0.76f, 0.72f, 0.62f), fade);
                Color frontC = Palette.Darker(topC, 0.08f);
                Color underC = Palette.Darker(topC, 0.30f);

                for (int r = 0; r < slopeSegs; r++)
                {
                    float v0 = r / (float)slopeSegs;
                    float v1 = (r + 1) / (float)slopeSegs;

                    float sag00 = sagAmount * (Mathf.Sin(u0 * Mathf.PI) * 0.65f + Mathf.Sin(v0 * Mathf.PI) * 0.55f);
                    float sag10 = sagAmount * (Mathf.Sin(u1 * Mathf.PI) * 0.65f + Mathf.Sin(v0 * Mathf.PI) * 0.55f);
                    float sag01 = sagAmount * (Mathf.Sin(u0 * Mathf.PI) * 0.65f + Mathf.Sin(v1 * Mathf.PI) * 0.55f);
                    float sag11 = sagAmount * (Mathf.Sin(u1 * Mathf.PI) * 0.65f + Mathf.Sin(v1 * Mathf.PI) * 0.55f);

                    Vector3 p00 = new Vector3(x0, Mathf.Lerp(backY, frontY, v0) - sag00, Mathf.Lerp(backZ, frontZ, v0));
                    Vector3 p10 = new Vector3(x1, Mathf.Lerp(backY, frontY, v0) - sag10, Mathf.Lerp(backZ, frontZ, v0));
                    Vector3 p01 = new Vector3(x0, Mathf.Lerp(backY, frontY, v1) - sag01, Mathf.Lerp(backZ, frontZ, v1));
                    Vector3 p11 = new Vector3(x1, Mathf.Lerp(backY, frontY, v1) - sag11, Mathf.Lerp(backZ, frontZ, v1));

                    Color cRow0 = Color.Lerp(topC, frontC, v0);
                    Color cRow1 = Color.Lerp(topC, frontC, v1);

                    SetSurf(b, RealLook.Linen, 0.0f, false, 0f);
                    b.AddFlatQuad(p00, p01, p11, p10, cRow0, cRow1, cRow1, cRow0);
                    SetSurf(b, RealLook.Linen, 0.0f, false, 0.35f);
                    b.AddFlatQuad(p10, p11, p01, p00, underC, underC, underC, underC);
                }

                // Slightly torn, uneven ragged front hanging valance edge.
                float fSag0 = sagAmount * Mathf.Sin(u0 * Mathf.PI) * 0.65f;
                float fSag1 = sagAmount * Mathf.Sin(u1 * Mathf.PI) * 0.65f;
                Vector3 fL = new Vector3(x0, frontY - fSag0, frontZ);
                Vector3 fR = new Vector3(x1, frontY - fSag1, frontZ);

                float dropL = 0.21f + 0.16f * SceneryNoise.Hash(seed, s * 3 + 1, 19);
                float dropR = 0.21f + 0.16f * SceneryNoise.Hash(seed, (s + 1) * 3 + 1, 19);
                // Occasional subtle tear notch on a flap so the front cloth hem looks worn and hand-cut.
                bool tornNotch = SceneryNoise.Hash(seed, s, 43) < 0.28f;
                float swayZ0 = (SceneryNoise.Hash(seed, s, 61) - 0.5f) * 0.05f;
                float swayZ1 = (SceneryNoise.Hash(seed, s + 1, 61) - 0.5f) * 0.05f;

                Vector3 vL = fL - Vector3.up * dropL + Vector3.forward * swayZ0;
                Vector3 vR = fR - Vector3.up * dropR + Vector3.forward * swayZ1;
                Color hemC = Palette.Darker(frontC, 0.24f);

                if (tornNotch)
                {
                    Vector3 vMid = Vector3.Lerp(fL, fR, 0.52f) - Vector3.up * (Mathf.Min(dropL, dropR) * 0.52f) + Vector3.forward * (swayZ0 * 0.5f);
                    SetSurf(b, RealLook.Linen, 0.0f, false, 0f);
                    b.AddFlatTriangle(fL, vL, vMid, frontC, hemC, hemC);
                    b.AddFlatTriangle(fL, vMid, fR, frontC, hemC, frontC);
                    b.AddFlatTriangle(fR, vMid, vR, frontC, hemC, hemC);
                    SetSurf(b, RealLook.Linen, 0.0f, false, 0.35f);
                    b.AddFlatTriangle(vMid, vL, fL, underC, underC, underC);
                    b.AddFlatTriangle(fR, vMid, fL, underC, underC, underC);
                    b.AddFlatTriangle(vR, vMid, fR, underC, underC, underC);
                }
                else
                {
                    SetSurf(b, RealLook.Linen, 0.0f, false, 0f);
                    b.AddFlatQuad(fL, vL, vR, fR, frontC, hemC, hemC, frontC);
                    SetSurf(b, RealLook.Linen, 0.0f, false, 0.35f);
                    b.AddFlatQuad(fR, vR, vL, fL, underC, underC, underC, underC);
                }
            }
            b.SurfaceShade = 0f;
        }

        static void AddTeaTable(SceneryMeshBuilder b, Vector3 pos)
        {
            SetSurf(b, RealLook.Planks, 0.25f, turn: true, shade: 0.35f);
            AddCylinder(b, pos, pos + Vector3.up * 0.70f, 0.13f, 0.08f, 5, WoodDark, WoodMid, false, false);
            SetSurf(b, RealLook.Planks, 0.25f, turn: false, shade: 0f);
            AddCylinder(b, pos + Vector3.up * 0.68f, pos + Vector3.up * 0.76f, 0.46f, 0.48f, 6, WoodDark, WoodLight, true, false);
            SetSurf(b, 0);
            AddCylinder(b, pos + Vector3.up * 0.76f, pos + Vector3.up * 0.80f, 0.25f, 0.27f, 6, BrassDark, BrassSun, true, false);
        }

        static void AddWoodenStool(SceneryMeshBuilder b, Vector3 pos)
        {
            // Lean 20-tri Baghdadi low woven-reed stool (tapered wooden leg frame + woven cushion seat).
            Color reedSeat = new Color(0.84f, 0.72f, 0.48f);
            SetSurf(b, RealLook.Planks, 0.25f, turn: true, shade: 0.35f);
            AddCylinder(b, pos, pos + Vector3.up * 0.42f, 0.21f, 0.18f, 4, WoodDark, WoodMid, capTop: false, capBot: false);
            SetSurf(b, RealLook.Linen, 0.0f, false, 0f);
            AddAxisBox(b, pos.x - 0.22f, pos.x + 0.22f, 0.42f, 0.51f, pos.z - 0.22f, pos.z + 0.22f,
                WoodMid, reedSeat, reedSeat, includeBottom: false);
        }

        /// <summary>
        /// Low wooden bazaar carpet display table &amp; low rail: carpets clearly DRAPE DOWN over the
        /// wooden table edge/rail with cream bottom fringes, accompanied by rolled-up cylindrical rugs.
        /// Never stands upright like a flag!
        /// </summary>
        static Mesh BuildCarpetDisplay(int variant)
        {
            var b = new SceneryMeshBuilder();
            bool real = SceneryMeshBuilder.BakeSurfaces;
            const float w = 3.2f;
            const float hw = w * 0.5f;
            const float benchY = 1.18f;

            // Sturdy wooden bazaar display bench (y=0..1.18 m).
            SetSurf(b, RealLook.Planks, 0.25f, turn: false);
            AddAxisBox(b, -hw, hw, benchY - 0.12f, benchY, -0.58f, 0.58f, WoodDark, WoodMid, WoodLight, includeBottom: !real);
            SetSurf(b, RealLook.Planks, 0.25f, turn: true, shade: 0.35f);
            AddAxisBox(b, -hw + 0.10f, -hw + 0.24f, -0.15f, benchY - 0.10f, -0.50f, -0.36f, WoodDark, WoodMid, WoodMid);
            AddAxisBox(b,  hw - 0.24f,  hw - 0.10f, -0.15f, benchY - 0.10f, -0.50f, -0.36f, WoodDark, WoodMid, WoodMid);
            AddAxisBox(b, -hw + 0.10f, -hw + 0.24f, -0.15f, benchY - 0.10f,  0.36f,  0.50f, WoodDark, WoodMid, WoodMid);
            AddAxisBox(b,  hw - 0.24f,  hw - 0.10f, -0.15f, benchY - 0.10f,  0.36f,  0.50f, WoodDark, WoodMid, WoodMid);

            // Two richly patterned carpets clearly folded across the tabletop and DRAPING DOWN the front (+Z)
            // edge at a soft natural slope with visible cream bottom fringes!
            if (real)
            {
                var detail = new SceneryMeshBuilder();
                SetSurf(detail, RealLook.Linen, 0.0f);
                for (int k = 0; k < 2; k++)
                {
                    float cx = k == 0 ? -0.78f : 0.62f;
                    AddRealWovenParapetRug(detail, cx, benchY, -0.45f, 0.60f, 0.72f, 1.05f, 0.98f, k + variant);
                }
                // 3 rolled-up dusty cylindrical rugs stacked horizontally on top of the bench.
                AddCylinder(detail, new Vector3(-1.35f, benchY + 0.18f, -0.22f), new Vector3(-0.10f, benchY + 0.18f, -0.22f),
                    0.17f, 0.17f, 6, new Color(0.44f, 0.20f, 0.17f), new Color(0.66f, 0.58f, 0.45f), true, true);
                AddCylinder(detail, new Vector3(0.05f, benchY + 0.18f, -0.26f), new Vector3(1.38f, benchY + 0.18f, -0.26f),
                    0.17f, 0.17f, 6, new Color(0.19f, 0.24f, 0.31f), new Color(0.48f, 0.25f, 0.19f), true, true);
                AddCylinder(detail, new Vector3(-0.65f, benchY + 0.45f, -0.24f), new Vector3(0.65f, benchY + 0.45f, -0.24f),
                    0.16f, 0.16f, 6, new Color(0.46f, 0.35f, 0.24f), new Color(0.68f, 0.62f, 0.50f), true, true);

                SetSurf(b, 0);
                SetSurf(detail, 0);
                return FinishSplitMeshes("CarpetRack_" + variant, b, detail);
            }
            SetSurf(b, RealLook.Linen, 0.0f);

            Color[] borders = { new Color(0.72f, 0.18f, 0.16f), new Color(0.18f, 0.42f, 0.46f) };
            Color[] fields  = { new Color(0.84f, 0.58f, 0.20f), new Color(0.76f, 0.24f, 0.18f) };

            for (int k = 0; k < 2; k++)
            {
                int idx = (k + variant) & 1;
                float cx = k == 0 ? -0.78f : 0.62f;
                float cw = 1.05f;
                float rugHW = cw * 0.5f;
                Color cOut = borders[idx];
                Color cMid = fields[idx];

                // Flat fold resting atop the bench.
                b.AddFlatQuad(
                    new Vector3(cx - rugHW, benchY + 0.025f, -0.45f),
                    new Vector3(cx - rugHW, benchY + 0.025f,  0.60f),
                    new Vector3(cx + rugHW, benchY + 0.025f,  0.60f),
                    new Vector3(cx + rugHW, benchY + 0.025f, -0.45f),
                    Palette.Darker(cOut, 0.15f), cOut, cOut, Palette.Darker(cOut, 0.15f));

                // Draped front cascade hanging DOWN from tabletop (+Z=0.60, y=1.18) down to (+Z=0.72, y=0.22)!
                float yTop = benchY + 0.025f;
                float yMid1 = 0.88f;
                float yMid2 = 0.44f;
                float yBot = 0.20f;
                b.AddFlatQuad(
                    new Vector3(cx + rugHW, yMid1, 0.65f), new Vector3(cx + rugHW, yTop, 0.60f),
                    new Vector3(cx - rugHW, yTop, 0.60f), new Vector3(cx - rugHW, yMid1, 0.65f),
                    Palette.Darker(cOut, 0.15f), cOut, cOut, Palette.Darker(cOut, 0.15f));
                b.AddFlatQuad(
                    new Vector3(cx + rugHW, yMid2, 0.69f), new Vector3(cx + rugHW, yMid1, 0.65f),
                    new Vector3(cx - rugHW, yMid1, 0.65f), new Vector3(cx - rugHW, yMid2, 0.69f),
                    Palette.Darker(cMid, 0.15f), cMid, cMid, Palette.Darker(cMid, 0.15f));
                b.AddFlatQuad(
                    new Vector3(cx + rugHW, yBot, 0.72f), new Vector3(cx + rugHW, yMid2, 0.69f),
                    new Vector3(cx - rugHW, yMid2, 0.69f), new Vector3(cx - rugHW, yBot, 0.72f),
                    Palette.Darker(cOut, 0.25f), cOut, cOut, Palette.Darker(cOut, 0.25f));

                // Cream woven fringe along the bottom edge!
                for (int f = 0; f < 5; f++)
                {
                    float fx0 = cx - rugHW + f * (cw / 5f) + 0.03f;
                    float fx1 = fx0 + (cw / 5f) - 0.06f;
                    b.AddFlatQuad(
                        new Vector3(fx1, yBot - 0.13f, 0.73f), new Vector3(fx1, yBot, 0.72f),
                        new Vector3(fx0, yBot, 0.72f), new Vector3(fx0, yBot - 0.13f, 0.73f),
                        Palette.Darker(FringeCream, 0.15f), FringeCream, FringeCream, Palette.Darker(FringeCream, 0.15f));
                }
            }

            // 3 rolled-up cylindrical rugs stacked horizontally on top of the bench (authentic carpet souq!).
            AddCylinder(b, new Vector3(-1.35f, benchY + 0.18f, -0.22f), new Vector3(-0.10f, benchY + 0.18f, -0.22f),
                0.17f, 0.17f, 6, new Color(0.68f, 0.18f, 0.16f), new Color(0.84f, 0.60f, 0.22f), true, true);
            AddCylinder(b, new Vector3(0.05f, benchY + 0.18f, -0.26f), new Vector3(1.38f, benchY + 0.18f, -0.26f),
                0.17f, 0.17f, 6, new Color(0.18f, 0.42f, 0.45f), new Color(0.78f, 0.28f, 0.18f), true, true);
            AddCylinder(b, new Vector3(-0.65f, benchY + 0.45f, -0.24f), new Vector3(0.65f, benchY + 0.45f, -0.24f),
                0.16f, 0.16f, 6, new Color(0.82f, 0.56f, 0.18f), FringeCream, true, true);

            SetSurf(b, 0);
            return b.ToMesh("CarpetDisplay_" + variant);
        }

        static Mesh BuildFruitCrateCluster(int variant)
        {
            var b = new SceneryMeshBuilder();
            // Tall stacked produce pyramid clearly visible above the 0.88 m roadside lane wall!
            AddFruitCrate(b, new Vector3(-0.62f, 0.00f,  0.14f), 1.00f, 0.48f, 0.80f, fruitKind: variant % 4);
            AddFruitCrate(b, new Vector3( 0.46f, 0.00f, -0.10f), 0.96f, 0.48f, 0.78f, fruitKind: (variant + 1) % 4);
            AddFruitCrate(b, new Vector3(-0.10f, 0.48f, -0.06f), 0.94f, 0.46f, 0.74f, fruitKind: (variant + 2) % 4);
            AddFruitCrate(b, new Vector3(-0.08f, 0.94f, -0.12f), 0.86f, 0.40f, 0.68f, fruitKind: (variant + 3) % 4);

            AddSpiceSack(b, new Vector3(1.24f, 0f, 0.24f),
                variant == 0 ? new Color(0.90f, 0.64f, 0.12f) : new Color(0.74f, 0.20f, 0.14f), 1.05f);

            // Round terracotta water jar + tall leafy potted plant framing the cluster!
            Color clay = RealMute(new Color(0.76f, 0.54f, 0.34f), 0.62f, 0.84f);
            Color clayDark = Palette.Darker(clay, 0.32f);
            Vector3 jarPos = new Vector3(-1.38f, 0f, 0.10f);
            SetSurf(b, RealLook.Plaster, 0.1f, false, 0.35f);
            AddCylinder(b, jarPos, jarPos + Vector3.up * 0.40f, 0.20f, 0.36f, 5, clayDark, clay, false, false);
            SetSurf(b, RealLook.Plaster, 0.1f, false, 0f);
            AddCylinder(b, jarPos + Vector3.up * 0.40f, jarPos + Vector3.up * 0.84f, 0.36f, 0.18f, 5, clay, RealMute(BrickPale, 0.65f, 0.88f), true, false);

            AddRooftopPlantPot(b, new Vector3(1.36f, 0f, -0.42f), 1.18f);

            SetSurf(b, 0);
            return b.ToMesh("FruitCrateCluster_" + variant);
        }

        static Mesh BuildPottedPlantCluster(int variant)
        {
            var b = new SceneryMeshBuilder();
            AddRooftopPlantPot(b, new Vector3(-0.55f, 0f,  0.10f), 1.25f);
            AddRooftopPlantPot(b, new Vector3( 0.45f, 0f, -0.12f), 0.95f);
            if (variant == 1)
            {
                bool real = SceneryMeshBuilder.BakeSurfaces;
                Vector3 p = new Vector3(0.02f, 0f, 0.48f);
                Color clay = real ? new Color(0.56f, 0.39f, 0.28f) : new Color(0.74f, 0.40f, 0.22f);
                SetSurf(b, RealLook.Plaster, 0.1f, false, 0.35f);
                if (real)
                {
                    AddSmoothWrappedCylinder(b, p, p + Vector3.up * 0.48f, 0.20f, 0.28f, 6,
                        Palette.Darker(clay, 0.3f), clay, capTop: false, capBot: false, vOffset: 0f);
                    AddRealPottedFoliage(b, p + Vector3.up * 0.46f, 0.26f, 0.92f, 47311, withBlooms: true);
                }
                else
                {
                    FoliageMeshes.AddSmoothCylinder(b, p, p + Vector3.up * 0.48f, 0.20f, 0.28f, 6,
                        Palette.Darker(clay, 0.3f), clay, capTop: true, capBot: false);

                    SetSurf(b, 0);
                    Vector3 bc = p + Vector3.up * 0.80f;
                    Vector3 br = new Vector3(0.46f, 0.40f, 0.46f);
                    FoliageMeshes.AddSmoothCrownLobe(b, bc, br,
                        highDetail: false, scallopAmp: 0.16f, seed: 47311,
                        bc, br * 1.15f, minY: 0.42f, maxY: 1.24f,
                        swayMinY: 0.42f, swayMaxY: 1.24f, maxSwayWeight: 0.32f,
                        PalmLeafDk, PalmLeafMid, PalmLeafSun);
                    Color bloomCol = new Color(0.86f, 0.32f, 0.26f);
                    for (int fl = 0; fl < 3; fl++)
                    {
                        float fa = fl * 2.1f + 0.4f;
                        Vector3 fp = bc + new Vector3(Mathf.Cos(fa) * 0.28f, 0.24f, Mathf.Sin(fa) * 0.28f);
                        FoliageMeshes.AddSmoothBerryOrNut(b, fp, new Vector3(0.11f, 0.10f, 0.11f),
                            Palette.Darker(bloomCol, 0.25f), bloomCol, Palette.Lighter(bloomCol, 0.22f), sway01: 0.30f);
                    }
                }
            }
            SetSurf(b, 0);
            return b.ToMesh("PottedPlantCluster_" + variant);
        }

        static Mesh BuildWoodenCart(int variant)
        {
            var b = new SceneryMeshBuilder();
            bool real = SceneryMeshBuilder.BakeSurfaces;
            SceneryMeshBuilder detail = real ? new SceneryMeshBuilder() : null;
            SceneryMeshBuilder db = detail ?? b;
            Color cartWood = RealMute(new Color(0.56f, 0.38f, 0.22f), 0.65f, 0.90f);
            Color cartDark = Palette.Darker(cartWood, 0.40f);
            Color cartSun  = Palette.Lighter(cartWood, 0.14f);

            const float bedW = 1.52f;
            const float bedL = 2.20f;
            const float bedY = 0.74f;
            SetSurf(b, RealLook.Planks, 0.25f, turn: false);
            AddAxisBox(b, -bedW * 0.5f, bedW * 0.5f, bedY, bedY + 0.14f, -bedL * 0.5f, bedL * 0.5f,
                cartDark, cartWood, cartSun, includeBottom: !real);
            AddAxisBox(b, -bedW * 0.5f, -bedW * 0.5f + 0.09f, bedY + 0.14f, bedY + 0.58f, -bedL * 0.5f, bedL * 0.5f, cartDark, cartWood, cartSun);
            AddAxisBox(b,  bedW * 0.5f - 0.09f, bedW * 0.5f,  bedY + 0.14f, bedY + 0.58f, -bedL * 0.5f, bedL * 0.5f, cartDark, cartWood, cartSun);
            AddAxisBox(b, -bedW * 0.5f, bedW * 0.5f, bedY + 0.14f, bedY + 0.58f, -bedL * 0.5f, -bedL * 0.5f + 0.09f, cartDark, cartWood, cartSun);
            AddAxisBox(b, -bedW * 0.5f, bedW * 0.5f, bedY + 0.14f, bedY + 0.58f,  bedL * 0.5f - 0.09f, bedL * 0.5f, cartDark, cartWood, cartSun);

            AddOrientedBeam(b, new Vector3(-0.54f, bedY + 0.05f, bedL * 0.5f), new Vector3(-0.46f, 0.08f, bedL * 0.5f + 1.25f),
                0.048f, 0.048f, cartDark, cartSun, Vector3.up);
            AddOrientedBeam(b, new Vector3( 0.54f, bedY + 0.05f, bedL * 0.5f), new Vector3( 0.46f, 0.08f, bedL * 0.5f + 1.25f),
                0.048f, 0.048f, cartDark, cartSun, Vector3.up);
            SetSurf(b, RealLook.Planks, 0.25f, turn: true, shade: 0.35f);
            AddAxisBox(b, -0.58f, -0.48f, 0f, bedY, -0.82f, -0.72f, cartDark, cartWood, cartWood);
            AddAxisBox(b,  0.48f,  0.58f, 0f, bedY, -0.82f, -0.72f, cartDark, cartWood, cartWood);

            SetSurf(b, RealLook.Planks, 0.25f, turn: false, shade: 0.25f);
            AddAxisBox(b, -bedW * 0.5f - 0.24f, bedW * 0.5f + 0.24f, 0.58f, 0.68f, -0.05f, 0.05f, cartDark, cartWood, cartWood);
            SetSurf(b, RealLook.Planks, 0.25f, turn: false, shade: 0f);
            for (int side = -1; side <= 1; side += 2)
                AddSpokedWheel(b, new Vector3(side * (bedW * 0.5f + 0.14f), 0.62f, 0f), 0.62f, cartWood, cartDark);

            // Piled-high cargo so fruit crates & sacks clearly show over the lane wall (non-shadow detail in real mode)!
            if (variant == 0)
            {
                AddFruitCrate(db, new Vector3(-0.30f, bedY + 0.14f, -0.44f), 0.76f, 0.42f, 0.80f, fruitKind: 0);
                AddFruitCrate(db, new Vector3( 0.34f, bedY + 0.14f,  0.36f), 0.76f, 0.42f, 0.80f, fruitKind: 2);
                AddFruitCrate(db, new Vector3( 0.00f, bedY + 0.56f, -0.10f), 0.84f, 0.40f, 0.76f, fruitKind: 3); // stacked dates
                AddSpiceSack(db, new Vector3(-0.24f, bedY + 0.14f,  0.52f), new Color(0.88f, 0.64f, 0.16f), 0.96f);
            }
            else
            {
                AddSpiceSack(db, new Vector3(-0.28f, bedY + 0.14f, -0.35f), new Color(0.84f, 0.66f, 0.32f), 1.08f);
                AddSpiceSack(db, new Vector3( 0.30f, bedY + 0.14f, -0.25f), new Color(0.76f, 0.22f, 0.16f), 1.00f);
                AddFruitCrate(db, new Vector3( 0.00f, bedY + 0.14f,  0.46f), 1.08f, 0.44f, 0.78f, fruitKind: 1);
                AddFruitCrate(db, new Vector3(-0.04f, bedY + 0.58f,  0.34f), 0.86f, 0.38f, 0.70f, fruitKind: 0);
            }

            SetSurf(b, 0);
            if (detail != null) SetSurf(detail, 0);
            return FinishSplitMeshes("WoodenCart_" + variant, b, detail);
        }

        static void AddSpokedWheel(SceneryMeshBuilder b, Vector3 center, float radius, Color woodCol, Color darkCol)
        {
            // Lean 38-tri wooden cart wheel (thick 6-sided rim band + hub + 2 crossed spoke bars).
            const float halfT = 0.055f;
            SetSurf(b, RealLook.Planks, 0.25f);
            AddCylinder(b, center - Vector3.right * halfT, center + Vector3.right * halfT,
                radius, radius, 6, darkCol, woodCol, capTop: false, capBot: false);
            AddCylinder(b, center - Vector3.right * (halfT * 1.15f), center + Vector3.right * (halfT * 1.15f),
                radius * 0.24f, radius * 0.24f, 5, darkCol, woodCol, capTop: true, capBot: true);
            // Two bold crossed timber spokes spanning the wheel diameter.
            AddAxisBox(b, center.x - 0.032f, center.x + 0.032f, center.y - radius * 0.92f, center.y + radius * 0.92f,
                center.z - 0.045f, center.z + 0.045f, darkCol, woodCol, woodCol);
            AddAxisBox(b, center.x - 0.032f, center.x + 0.032f, center.y - 0.045f, center.y + 0.045f,
                center.z - radius * 0.92f, center.z + radius * 0.92f, darkCol, woodCol, woodCol);
        }

        static Mesh BuildStreetLamp(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color ironMid = new Color(0.24f, 0.24f, 0.25f);
            Color glassWarm = new Color(0.98f, 0.88f, 0.58f);

            SetSurf(b, RealLook.RustMetal, 0.1f, false, 0.25f);
            AddCylinder(b, new Vector3(0f, -0.25f, 0f), new Vector3(0f, 0.90f, 0f), 0.22f, 0.12f, 5, IronDark, ironMid, true, false);
            SetSurf(b, RealLook.RustMetal, 0.1f, false, 0f);
            AddCylinder(b, new Vector3(0f, 0.90f, 0f), new Vector3(0f, 4.35f, 0f), 0.09f, 0.065f, 5, IronDark, ironMid, true, false);

            if (variant == 0)
            {
                AddOrientedBeam(b, new Vector3(0f, 4.15f, 0f), new Vector3(0f, 4.48f, 0.72f), 0.042f, 0.042f, IronDark, ironMid, Vector3.up);
                if (SceneryMeshBuilder.BakeSurfaces)
                {
                    // Curved iron stay under the arm, and a ring that holds the lantern.
                    Vector3 last = new Vector3(0f, 3.62f, 0.06f);
                    for (int i = 1; i <= 5; i++)
                    {
                        float a = i / 5f * Mathf.PI * 0.5f;
                        Vector3 next = new Vector3(0f, 3.62f + Mathf.Sin(a) * 0.70f, 0.06f + (1f - Mathf.Cos(a)) * 0.44f);
                        AddOrientedBeam(b, last, next, 0.022f, 0.022f, IronDark, ironMid, Vector3.right);
                        last = next;
                    }
                }
                AddLanternHead(b, new Vector3(0f, 3.92f, 0.70f), 1.0f, IronDark, glassWarm);
            }
            else
            {
                // No ladder bar under the lantern: a bar across the post looks like a cross from far away.
                AddLanternHead(b, new Vector3(0f, 4.35f, 0f), 1.12f, IronDark, glassWarm);
                if (SceneryMeshBuilder.BakeSurfaces)
                {
                    SetSurf(b, RealLook.RustMetal, 0.1f);
                    AddCylinder(b, new Vector3(0f, 4.18f, 0f), new Vector3(0f, 4.36f, 0f), 0.066f, 0.150f, 6, IronDark, ironMid, true, false);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("StreetLamp_" + variant);
        }

        static Mesh BuildHangingLanterns(int variant)
        {
            var b = new SceneryMeshBuilder();
            Color glassWarm = new Color(1.00f, 0.89f, 0.55f);
            Color ropeCol = new Color(0.42f, 0.33f, 0.22f);

            if (variant == 0)
            {
                SetSurf(b, RealLook.Planks, 0.25f, turn: true);
                AddAxisBox(b, -0.07f, 0.07f, -0.20f, 3.85f, -0.07f, 0.07f, WoodDark, WoodMid, WoodLight);
                SetSurf(b, RealLook.Planks, 0.25f, turn: false);
                AddOrientedBeam(b, new Vector3(0f, 3.62f, 0f), new Vector3(0f, 3.76f, 1.05f), 0.04f, 0.04f, WoodDark, WoodLight, Vector3.up);
                AddLanternHead(b, new Vector3(0f, 3.10f, 0.96f), 0.96f, BrassDark, glassWarm);
                AddLanternHead(b, new Vector3(0f, 2.90f, 0.46f), 0.80f, BrassDark, glassWarm);
            }
            else
            {
                const float halfSpan = 14.4f;
                const int segs = 6;
                for (int i = 0; i < segs; i++)
                {
                    float u0 = i / (float)segs;
                    float u1 = (i + 1) / (float)segs;
                    float x0 = Mathf.Lerp(-halfSpan, halfSpan, u0);
                    float x1 = Mathf.Lerp(-halfSpan, halfSpan, u1);
                    float y0 = 7.45f - Mathf.Sin(u0 * Mathf.PI) * 1.15f;
                    float y1 = 7.45f - Mathf.Sin(u1 * Mathf.PI) * 1.15f;
                    SetSurf(b, RealLook.Linen, 0.0f);
                    AddOrientedBeam(b, new Vector3(x0, y0, 0f), new Vector3(x1, y1, 0f), 0.028f, 0.028f, ropeCol, ropeCol, Vector3.up);

                    if (i > 0)
                        AddLanternHead(b, new Vector3(x0, y0 - 0.58f, 0f), 0.88f, BrassDark, glassWarm);
                }
            }

            SetSurf(b, 0);
            return b.ToMesh("HangingLanterns_" + variant);
        }

        static void AddLanternHead(SceneryMeshBuilder b, Vector3 basePos, float scale, Color frameCol, Color glassCol)
        {
            // Lean 16-tri warm glowing lantern (no photo on glass or brass; RustMetal on iron streetlamp hood).
            float r = 0.20f * scale;
            float h = 0.44f * scale;
            bool ironHood = (frameCol == IronDark);
            SetSurf(b, 0);
            AddCylinder(b, basePos + Vector3.up * (0.04f * scale), basePos + Vector3.up * (h + 0.04f * scale),
                r * 0.72f, r, 4, Palette.Darker(glassCol, 0.12f), glassCol, capTop: false, capBot: false);
            if (ironHood)
                SetSurf(b, RealLook.RustMetal, 0.1f);
            AddCylinder(b, basePos + Vector3.up * (h + 0.03f * scale), basePos + Vector3.up * (h + 0.24f * scale),
                r * 1.28f, 0.02f * scale, 4, frameCol, frameCol, capTop: false, capBot: false);
            if (SceneryMeshBuilder.BakeSurfaces)
            {
                // Metal floor, four corner bars and a knob, so the glass sits in a frame.
                AddCylinder(b, basePos, basePos + Vector3.up * (0.045f * scale), r * 0.80f, r * 0.84f, 4, frameCol, frameCol, true, true);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 corner = new Vector3(i == 0 ? 1f : (i == 1 ? -1f : 0f), 0f, i == 2 ? 1f : (i == 3 ? -1f : 0f));
                    AddOrientedBeam(b, basePos + corner * (r * 0.74f) + Vector3.up * (0.03f * scale),
                        basePos + corner * (r * 1.03f) + Vector3.up * (h + 0.05f * scale), 0.013f * scale, 0.013f * scale, frameCol, frameCol, Vector3.forward);
                }
                AddCylinder(b, basePos + Vector3.up * (h + 0.21f * scale), basePos + Vector3.up * (h + 0.30f * scale),
                    0.034f * scale, 0.016f * scale, 5, frameCol, frameCol, true, true);
            }
            SetSurf(b, 0);
        }

        static void AddFruitCrate(SceneryMeshBuilder b, Vector3 pos, float w, float h, float d, int fruitKind)
        {
            bool real = SceneryMeshBuilder.BakeSurfaces;
            float baseShade = b.SurfaceShade;
            Color crateWood = RealMute(new Color(0.66f, 0.49f, 0.29f), 0.62f, 0.86f);
            Color crateDark = Palette.Darker(crateWood, 0.35f);
            float hw = w * 0.5f;
            float hd = d * 0.5f;

            SetSurf(b, RealLook.Planks, real ? 0.35f : 0.25f, false, Mathf.Max(baseShade, pos.y < 0.25f ? 0.35f : 0f));
            AddAxisBox(b, pos.x - hw, pos.x + hw, pos.y, pos.y + h, pos.z - hd, pos.z + hd, crateDark, crateWood, crateDark);

            // Lean overflowing fruit pyramids (no photo on fruit!): 0=oranges, 1=pomegranates, 2=watermelons, 3=dates!
            SetSurf(b, 0, 0f, false, baseShade * 0.45f);
            if (fruitKind == 0)
            {
                Color orange = RealMute(new Color(0.96f, 0.52f, 0.08f), 0.64f, 0.84f);
                Color orangeDark = RealMute(new Color(0.74f, 0.32f, 0.04f), 0.64f, 0.84f);
                Color orangeLit = RealMute(new Color(1.0f, 0.72f, 0.26f), 0.64f, 0.86f);
                AddFacetedBlob(b, new Vector3(pos.x - hw * 0.32f, pos.y + h + 0.14f, pos.z + 0.04f),
                    new Vector3(hw * 0.55f, 0.22f, hd * 0.72f), orange, orangeDark, orangeLit, 4);
                AddFacetedBlob(b, new Vector3(pos.x + hw * 0.30f, pos.y + h + 0.18f, pos.z - 0.04f),
                    new Vector3(hw * 0.52f, 0.24f, hd * 0.68f), orange, orangeDark, RealMute(BrickPale, 0.65f, 0.88f), 4);
            }
            else if (fruitKind == 1)
            {
                Color pom = RealMute(new Color(0.78f, 0.13f, 0.17f), 0.62f, 0.82f);
                Color pomDark = RealMute(new Color(0.48f, 0.07f, 0.10f), 0.62f, 0.82f);
                Color pomLit = RealMute(new Color(0.94f, 0.30f, 0.24f), 0.62f, 0.82f);
                AddFacetedBlob(b, new Vector3(pos.x - hw * 0.30f, pos.y + h + 0.15f, pos.z - 0.03f),
                    new Vector3(hw * 0.55f, 0.22f, hd * 0.70f), pom, pomDark, pomLit, 4);
                AddFacetedBlob(b, new Vector3(pos.x + hw * 0.30f, pos.y + h + 0.18f, pos.z + 0.04f),
                    new Vector3(hw * 0.52f, 0.24f, hd * 0.68f), pom, pomDark, pomLit, 4);
            }
            else if (fruitKind == 2)
            {
                if (real)
                {
                    // Striped dark-green elongated Baghdadi watermelons (never bright green cartoon balls).
                    AddRealStripedWatermelon(b, new Vector3(pos.x - hw * 0.34f, pos.y + h + 0.15f, pos.z),
                        new Vector3(0.24f, 0.18f, 0.18f), 18f);
                    AddRealStripedWatermelon(b, new Vector3(pos.x + hw * 0.34f, pos.y + h + 0.15f, pos.z + 0.05f),
                        new Vector3(0.23f, 0.18f, 0.17f), -32f);
                    AddRealStripedWatermelon(b, new Vector3(pos.x, pos.y + h + 0.28f, pos.z - 0.04f),
                        new Vector3(0.22f, 0.16f, 0.16f), 42f);
                }
                else
                {
                    Color melonA = new Color(0.20f, 0.48f, 0.18f);
                    Color melonB = new Color(0.38f, 0.68f, 0.26f);
                    AddFacetedBlob(b, new Vector3(pos.x - hw * 0.34f, pos.y + h + 0.15f, pos.z),
                        new Vector3(0.28f, 0.21f, 0.22f), melonA, Palette.Darker(melonA, 0.3f), melonB, 4);
                    AddFacetedBlob(b, new Vector3(pos.x + hw * 0.34f, pos.y + h + 0.16f, pos.z + 0.05f),
                        new Vector3(0.27f, 0.21f, 0.22f), melonB, melonA, melonB, 4);
                    AddFacetedBlob(b, new Vector3(pos.x, pos.y + h + 0.30f, pos.z - 0.04f),
                        new Vector3(0.25f, 0.19f, 0.20f), melonA, Palette.Darker(melonA, 0.25f), melonB, 4);
                }
            }
            else
            {
                // Mound of rich golden-amber & caramel Baghdadi dates!
                Color dateRich = RealMute(new Color(0.54f, 0.25f, 0.08f), 0.68f, 0.86f);
                Color dateGold = RealMute(new Color(0.82f, 0.48f, 0.14f), 0.64f, 0.84f);
                Color dateDk   = RealMute(DateDark, 0.68f, 0.86f);
                Color dateOr   = RealMute(DateOrange, 0.64f, 0.84f);
                AddFacetedBlob(b, new Vector3(pos.x, pos.y + h + 0.18f, pos.z),
                    new Vector3(hw * 0.88f, 0.26f, hd * 0.82f), dateRich, dateDk, dateGold, 5);
                AddFacetedBlob(b, new Vector3(pos.x - hw * 0.14f, pos.y + h + 0.30f, pos.z + 0.03f),
                    new Vector3(hw * 0.46f, 0.17f, hd * 0.46f), dateGold, dateRich, dateOr, 4);
            }
            b.SurfaceShade = baseShade;
        }

        /// <summary>Smooth 48-tri elongated dark-green striped watermelon (axis along local X rotated by yawDeg).</summary>
        static void AddRealStripedWatermelon(SceneryMeshBuilder b, Vector3 center, Vector3 radii, float yawDeg)
        {
            const int lon = 8;
            const int lat = 4;
            int totalVerts = 2 + (lat - 1) * lon;
            var verts = new Vector3[totalVerts];
            var cols = new Color[totalVerts];
            Quaternion rot = Quaternion.Euler(0f, yawDeg, 0f);

            Color stripeDark = new Color(0.13f, 0.22f, 0.11f); // deep forest green stripe
            Color stripeMid  = new Color(0.24f, 0.34f, 0.18f); // muted dark olive-sage stripe
            Color poleDark   = new Color(0.11f, 0.18f, 0.09f);

            int negPole = 0;
            int posPole = totalVerts - 1;
            verts[negPole] = center + rot * new Vector3(-radii.x, 0f, 0f);
            cols[negPole] = poleDark;
            verts[posPole] = center + rot * new Vector3( radii.x, 0f, 0f);
            cols[posPole] = poleDark;

            for (int r = 1; r < lat; r++)
            {
                float u = r / (float)lat;
                float phi = (u - 0.5f) * Mathf.PI;
                float cp = Mathf.Cos(phi);
                float sp = Mathf.Sin(phi);
                int rowStart = 1 + (r - 1) * lon;
                for (int j = 0; j < lon; j++)
                {
                    float theta = (j / (float)lon) * (Mathf.PI * 2f);
                    float ct = Mathf.Cos(theta);
                    float st = Mathf.Sin(theta);
                    Vector3 localP = new Vector3(sp * radii.x, cp * ct * radii.y, cp * st * radii.z);
                    verts[rowStart + j] = center + rot * localP;
                    float underDark = Mathf.Lerp(0.68f, 1.0f, Mathf.Clamp01(ct * 0.5f + 0.5f));
                    Color sc = (j & 1) == 0 ? stripeDark : stripeMid;
                    cols[rowStart + j] = new Color(sc.r * underDark, sc.g * underDark, sc.b * underDark, 1f);
                }
            }

            var tris = new int[(lon * 2 + (lat - 2) * lon * 2) * 3];
            int t = 0;
            // Verify winding around +X pole axis: (y, z) = (cos, sin). At r=1, p = (-x, cos, sin).
            // Cross(p_jNext - negPole, p_j - negPole): outward normal points -X when ordering (negPole, 1+jNext, 1+j).
            for (int j = 0; j < lon; j++)
            {
                int jNext = (j + 1) % lon;
                tris[t++] = negPole; tris[t++] = 1 + jNext; tris[t++] = 1 + j;
            }
            for (int r = 0; r < lat - 2; r++)
            {
                int r0 = 1 + r * lon;
                int r1 = r0 + lon;
                for (int j = 0; j < lon; j++)
                {
                    int jNext = (j + 1) % lon;
                    int p00 = r0 + j;
                    int p01 = r0 + jNext;
                    int p10 = r1 + j;
                    int p11 = r1 + jNext;
                    tris[t++] = p00; tris[t++] = p01; tris[t++] = p11;
                    tris[t++] = p00; tris[t++] = p11; tris[t++] = p10;
                }
            }
            int lastRow = 1 + (lat - 2) * lon;
            for (int j = 0; j < lon; j++)
            {
                int jNext = (j + 1) % lon;
                tris[t++] = posPole; tris[t++] = lastRow + j; tris[t++] = lastRow + jNext;
            }

            b.AddSmoothIndexed(verts, cols, tris);
        }

        static void AddSpiceSack(SceneryMeshBuilder b, Vector3 pos, Color spiceTopCol, float scale)
        {
            float baseShade = b.SurfaceShade;
            Color burlap = RealMute(new Color(0.76f, 0.64f, 0.43f), 0.62f, 0.85f);
            Color burlapDark = Palette.Darker(burlap, 0.32f);
            Color spiceCol = RealMute(spiceTopCol, 0.60f, 0.84f);
            SetSurf(b, RealLook.Linen, 0.0f, false, Mathf.Max(baseShade, pos.y < 0.25f ? 0.35f : 0f));
            AddCylinder(b, pos, pos + Vector3.up * (0.68f * scale), 0.35f * scale, 0.29f * scale, 5,
                burlapDark, burlap, capTop: true, capBot: false);
            SetSurf(b, 0, 0f, false, baseShade * 0.45f);
            AddCylinder(b, pos + Vector3.up * (0.64f * scale), pos + Vector3.up * (0.94f * scale),
                0.26f * scale, 0.04f * scale, 5, Palette.Darker(spiceCol, 0.18f), spiceCol, true, false);
            b.SurfaceShade = baseShade;
        }

        // =====================================================================================
        //  LOW-LEVEL VERIFIED OUTWARD-WOUND MESH HELPERS
        // =====================================================================================

        /// <summary>Single front-facing (+Z) quad (2 tris) for flush facade details, patches &amp; slats.</summary>
        static void AddFacadeQuad(SceneryMeshBuilder b, float minX, float maxX, float minY, float maxY, float z,
                                  Color colBot, Color colTop)
        {
            b.AddFlatQuad(
                new Vector3(maxX, minY, z),
                new Vector3(maxX, maxY, z),
                new Vector3(minX, maxY, z),
                new Vector3(minX, minY, z),
                colBot, colTop, colTop, colBot);
        }

        /// <summary>Compact 3-face (front, left, right = 6 tris) projecting trim mounted on a +Z facade.</summary>
        static void AddFacadeBar(SceneryMeshBuilder b,
                                 float minX, float maxX, float minY, float maxY, float minZ, float maxZ,
                                 Color colDark, Color colLight)
        {
            Vector3 p000 = new Vector3(minX, minY, minZ);
            Vector3 p100 = new Vector3(maxX, minY, minZ);
            Vector3 p101 = new Vector3(maxX, minY, maxZ);
            Vector3 p001 = new Vector3(minX, minY, maxZ);
            Vector3 p010 = new Vector3(minX, maxY, minZ);
            Vector3 p110 = new Vector3(maxX, maxY, minZ);
            Vector3 p111 = new Vector3(maxX, maxY, maxZ);
            Vector3 p011 = new Vector3(minX, maxY, maxZ);

            b.AddFlatQuad(p101, p111, p011, p001, colDark, colLight, colLight, colDark);
            b.AddFlatQuad(p100, p110, p111, p101, colDark, colLight, colLight, colDark);
            b.AddFlatQuad(p001, p011, p010, p000, colDark, colLight, colLight, colDark);
        }

        static void AddAxisBox(SceneryMeshBuilder b,
                               float minX, float maxX, float minY, float maxY, float minZ, float maxZ,
                               Color sideBot, Color sideTop, Color topCol, bool includeBottom = false)
        {
            Vector3 p000 = new Vector3(minX, minY, minZ);
            Vector3 p100 = new Vector3(maxX, minY, minZ);
            Vector3 p101 = new Vector3(maxX, minY, maxZ);
            Vector3 p001 = new Vector3(minX, minY, maxZ);

            Vector3 p010 = new Vector3(minX, maxY, minZ);
            Vector3 p110 = new Vector3(maxX, maxY, minZ);
            Vector3 p111 = new Vector3(maxX, maxY, maxZ);
            Vector3 p011 = new Vector3(minX, maxY, maxZ);

            b.AddFlatQuad(p010, p011, p111, p110, topCol, topCol, topCol, topCol);
            if (includeBottom)
            {
                float prevShade = b.SurfaceShade;
                b.SurfaceShade = Mathf.Max(prevShade, 0.35f);
                b.AddFlatQuad(p100, p101, p001, p000, sideBot, sideBot, sideBot, sideBot);
                b.SurfaceShade = prevShade;
            }
            b.AddFlatQuad(p100, p110, p111, p101, sideBot, sideTop, sideTop, sideBot);
            b.AddFlatQuad(p001, p011, p010, p000, sideBot, sideTop, sideTop, sideBot);
            b.AddFlatQuad(p101, p111, p011, p001, sideBot, sideTop, sideTop, sideBot);
            b.AddFlatQuad(p000, p010, p110, p100, sideBot, sideTop, sideTop, sideBot);
        }

        static void AddOrientedBeam(SceneryMeshBuilder b, Vector3 a, Vector3 end,
                                    float halfW, float halfH, Color colDark, Color colLight, Vector3 upHint)
        {
            Vector3 fwd = end - a;
            if (fwd.sqrMagnitude < 1e-8f) return;
            fwd.Normalize();

            Vector3 uh = Mathf.Abs(Vector3.Dot(fwd, upHint)) > 0.94f
                ? (Mathf.Abs(fwd.y) < 0.9f ? Vector3.up : Vector3.right)
                : upHint;
            Vector3 r = Vector3.Cross(uh, fwd).normalized;
            Vector3 u = Vector3.Cross(fwd, r).normalized;

            Vector3 a00 = a - r * halfW - u * halfH;
            Vector3 a10 = a + r * halfW - u * halfH;
            Vector3 a11 = a + r * halfW + u * halfH;
            Vector3 a01 = a - r * halfW + u * halfH;

            Vector3 b00 = end - r * halfW - u * halfH;
            Vector3 b10 = end + r * halfW - u * halfH;
            Vector3 b11 = end + r * halfW + u * halfH;
            Vector3 b01 = end - r * halfW + u * halfH;

            b.AddFlatQuad(a01, b01, b11, a11, colLight, colLight, colLight, colLight);
            b.AddFlatQuad(a10, b10, b00, a00, colDark, colDark, colDark, colDark);
            b.AddFlatQuad(a10, a11, b11, b10, colDark, colLight, colLight, colDark);
            b.AddFlatQuad(b00, b01, a01, a00, colDark, colLight, colLight, colDark);
            b.AddFlatQuad(b10, b11, b01, b00, colDark, colLight, colLight, colDark);
            b.AddFlatQuad(a00, a01, a11, a10, colDark, colLight, colLight, colDark);
        }

        static void AddCylinder(SceneryMeshBuilder b, Vector3 botCenter, Vector3 topCenter,
                                float rBot, float rTop, int segs,
                                Color colBot, Color colTop, bool capTop, bool capBot)
        {
            Vector3 axis = topCenter - botCenter;
            if (axis.sqrMagnitude < 1e-8f) return;
            float len = axis.magnitude;
            Vector3 up = axis / len;
            Vector3 refAxis = Mathf.Abs(up.y) < 0.92f ? Vector3.up : Vector3.forward;
            Vector3 right = Vector3.Cross(refAxis, up).normalized;
            Vector3 fwd = Vector3.Cross(right, up).normalized;

            var bot = new Vector3[segs];
            var top = new Vector3[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                Vector3 dir = right * Mathf.Cos(a) + fwd * Mathf.Sin(a);
                bot[j] = botCenter + dir * rBot;
                top[j] = topCenter + dir * rTop;
            }

            bool bakeWrap = SceneryMeshBuilder.BakeSurfaces && b.Surface > 0;
            float rMid = 0.5f * (rBot + rTop);
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                if (bakeWrap)
                {
                    float a0 = (j / (float)segs) * (Mathf.PI * 2f);
                    float a1 = ((j + 1) / (float)segs) * (Mathf.PI * 2f);
                    float u0 = a0 * rMid;
                    float u1 = a1 * rMid;
                    b.AddQuadWithUV(bot[j], top[j], top[jNext], bot[jNext], colBot, colTop, colTop, colBot,
                        new Vector2(u0, 0f), new Vector2(u0, len), new Vector2(u1, len), new Vector2(u1, 0f));
                }
                else
                {
                    b.AddFlatQuad(bot[j], top[j], top[jNext], bot[jNext], colBot, colTop, colTop, colBot);
                }
                if (capTop)
                    b.AddFlatTriangle(topCenter, top[jNext], top[j], colTop, colTop, colTop);
                if (capBot)
                    b.AddFlatTriangle(botCenter, bot[j], bot[jNext], colBot, colBot, colBot);
            }
        }

        static void AddSmoothWrappedCylinder(SceneryMeshBuilder b, Vector3 botCenter, Vector3 topCenter,
                                             float rBot, float rTop, int segs,
                                             Color colBot, Color colTop, bool capTop, bool capBot,
                                             float vOffset)
        {
            Vector3 axis = topCenter - botCenter;
            if (axis.sqrMagnitude < 1e-8f) return;
            float len = axis.magnitude;
            Vector3 up = axis / len;
            Vector3 refAxis = Mathf.Abs(up.y) < 0.92f ? Vector3.up : Vector3.forward;
            Vector3 right = Vector3.Cross(refAxis, up).normalized;
            Vector3 fwd = Vector3.Cross(right, up).normalized;

            var bot = new Vector3[segs];
            var top = new Vector3[segs];
            var dirs = new Vector3[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                Vector3 dir = right * Mathf.Cos(a) + fwd * Mathf.Sin(a);
                dirs[j] = dir;
                bot[j] = botCenter + dir * rBot;
                top[j] = topCenter + dir * rTop;
            }

            float rMid = 0.5f * (rBot + rTop);
            float v0 = vOffset;
            float v1 = vOffset + len;
            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                float a0 = (j / (float)segs) * (Mathf.PI * 2f);
                float a1 = ((j + 1) / (float)segs) * (Mathf.PI * 2f);
                float u0 = a0 * rMid;
                float u1 = a1 * rMid;
                b.AddSmoothQuadWithUV(
                    bot[j], top[j], top[jNext], bot[jNext],
                    dirs[j], dirs[j], dirs[jNext], dirs[jNext],
                    colBot, colTop, colTop, colBot,
                    new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0));
                if (capTop)
                    b.AddFlatTriangle(topCenter, top[jNext], top[j], colTop, colTop, colTop);
                if (capBot)
                    b.AddFlatTriangle(botCenter, bot[j], bot[jNext], colBot, colBot, colBot);
            }
        }

        static void AddFacetedBlob(SceneryMeshBuilder b, Vector3 center, Vector3 radii,
                                   Color midCol, Color botCol, Color topCol, int segs)
        {
            Vector3 top = center + Vector3.up * radii.y;
            Vector3 bot = center - Vector3.up * radii.y;
            var ring = new Vector3[segs];
            for (int j = 0; j < segs; j++)
            {
                float a = (j / (float)segs) * (Mathf.PI * 2f);
                ring[j] = center + new Vector3(Mathf.Cos(a) * radii.x, 0f, Mathf.Sin(a) * radii.z);
            }

            for (int j = 0; j < segs; j++)
            {
                int jNext = (j + 1) % segs;
                b.AddFlatTriangle(top, ring[jNext], ring[j], topCol, midCol, midCol, normalUpBias: 0.25f);
                b.AddFlatTriangle(bot, ring[j], ring[jNext], botCol, midCol, midCol);
            }
        }
    }
}
