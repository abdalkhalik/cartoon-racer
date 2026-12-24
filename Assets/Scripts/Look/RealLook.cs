using System;
using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Runtime state, photo-surface materials, sky texture and road puddles for the real-look
    /// slice (Tigris Riverside / old Baghdad). Every other world leaves <see cref="Active"/> false
    /// and runs untouched.
    /// </summary>
    public static class RealLook
    {
        public const int None = 0, YellowBrick = 1, PaleBrick = 2, RedBrick = 3, WornPlaster = 4, Plaster = 5, Paving = 6,
                         StoneBlock = 7, Planks = 8, SandyGround = 9, PalmBark = 10, Linen = 11, Leather = 12, RustMetal = 13;
        public const int LayerCount = 13;

        public const int MaxPuddles = 8;

        const string ColorArrayPath = "CRReal/RealSurfaces_Color";
        const string DetailArrayPath = "CRReal/RealSurfaces_Detail";
        const string SkyTexturePath = "CRReal/RealSky_Afternoon";
        const string MaterialTemplatePath = "CRMats/CR_SceneryReal";
        const string RealShaderName = "CartoonRacer/SceneryReal";

        static readonly int PropRealColor = Shader.PropertyToID("_CRRealColor");
        static readonly int PropRealDetail = Shader.PropertyToID("_CRRealDetail");
        static readonly int PropRealSky = Shader.PropertyToID("_CRRealSky");
        static readonly int PropPuddles = Shader.PropertyToID("_CRPuddles");
        static readonly int PropPuddleHit = Shader.PropertyToID("_CRPuddleHit");
        static readonly int PropPuddleCount = Shader.PropertyToID("_CRPuddleCount");
        static readonly int PropRoadMode = Shader.PropertyToID("_RoadMode");
        static readonly int PropWorldLayer = Shader.PropertyToID("_WorldLayer");
        static readonly int PropWorldTile = Shader.PropertyToID("_WorldTile");

        // Index = layer id (0 = None, 1..13 = photo surfaces from REAL.md section 1).
        static readonly float[] LayerTileMetres =
        {
            1.0f, // 0: None
            2.0f, // 1: YellowBrick
            2.0f, // 2: PaleBrick
            1.2f, // 3: RedBrick
            2.6f, // 4: WornPlaster
            3.0f, // 5: Plaster
            2.4f, // 6: Paving
            2.2f, // 7: StoneBlock
            1.8f, // 8: Planks
            3.0f, // 9: SandyGround
            0.9f, // 10: PalmBark
            0.5f, // 11: Linen
            0.4f, // 12: Leather
            1.0f  // 13: RustMetal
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
            new Color(0.627f, 0.531f, 0.373f)   // 13: RustMetal
        };

        /// <summary>Master switch; command line <c>-realOff</c> turns it off.</summary>
        public static bool Enabled = true;

        /// <summary>Last active state resolved by <see cref="Begin"/>.</summary>
        public static bool Active { get; private set; }

        /// <summary>Loaded afternoon photo sky texture (null if assets are missing).</summary>
        public static Texture2D Sky
        {
            get
            {
                if (_sky == null && !_loadAttempted) EnsureLoaded();
                return _sky;
            }
        }

        static bool _argsChecked;
        static bool _loadAttempted;
        static bool _loaded;
        static Texture2DArray _colorArray;
        static Texture2DArray _detailArray;
        static Texture2D _sky;

        static readonly Dictionary<int, Material> SurfaceCache = new Dictionary<int, Material>();
        static Material _roadMat;
        static readonly Dictionary<string, bool> CraftedCache = new Dictionary<string, bool>(StringComparer.Ordinal);

        static TrackDefinition _puddleOwnerDef;
        static Vector4[] _allPuddles = new Vector4[0];
        static float[] _splashTime = new float[0];
        static float[] _splashStrength = new float[0];
        static int _allPuddleCount;

        static readonly Vector4[] ShaderPuddles = new Vector4[MaxPuddles];
        static readonly Vector4[] ShaderHits = new Vector4[MaxPuddles];
        static readonly int[] NearestIdx = new int[MaxPuddles];
        static readonly float[] NearestDistSq = new float[MaxPuddles];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Enabled = true;
            Active = false;
            _argsChecked = false;
            _loadAttempted = false;
            _loaded = false;
            _colorArray = null;
            _detailArray = null;
            _sky = null;
            SurfaceCache.Clear();
            _roadMat = null;
            CraftedCache.Clear();
            _puddleOwnerDef = null;
            _allPuddleCount = 0;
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
                    {
                        Enabled = false;
                        break;
                    }
                }
            }
            catch
            {
                // Sandboxed platforms without command-line args keep Enabled at its current value.
            }
        }

        /// <summary>
        /// True when the real-look slice should be used for <paramref name="def"/>:
        /// Enabled, Riverside theme, non-Classic tier and all photo assets loaded.
        /// </summary>
        public static bool ActiveFor(TrackDefinition def)
        {
            CheckCommandLineArgs();
            if (!Enabled || def == null) return false;
            if (def.Theme != TrackTheme.Riverside) return false;
            if (LookSettings.Current == LookTier.Classic) return false;
            return EnsureLoaded();
        }

        /// <summary>
        /// Called before building a race world (or starting a race on it), and with <c>null</c>
        /// when returning to the menus.
        /// </summary>
        public static void Begin(TrackDefinition def)
        {
            if (def == null)
            {
                Active = false;
                Shader.SetGlobalFloat(PropPuddleCount, 0f);
                return;
            }

            bool active = ActiveFor(def);
            Active = active;

            if (!active)
            {
                _puddleOwnerDef = null;
                _allPuddleCount = 0;
                Shader.SetGlobalFloat(PropPuddleCount, 0f);
                return;
            }

            if (!ReferenceEquals(def, _puddleOwnerDef))
            {
                _puddleOwnerDef = def;
                _allPuddleCount = 0;
                Shader.SetGlobalFloat(PropPuddleCount, 0f);
            }

            PushGlobalTextures();
        }

        /// <summary>
        /// Loads the colour and detail texture arrays and the sky once and binds the global shader
        /// textures. Returns false if any asset is missing or not yet imported as a 2D array.
        /// </summary>
        public static bool EnsureLoaded()
        {
            if (_loaded && _colorArray != null && _detailArray != null && _sky != null)
                return true;

            if (_loadAttempted && Application.isPlaying)
                return false;

            _loadAttempted = true;
            _colorArray = Resources.Load<Texture2DArray>(ColorArrayPath);
            _detailArray = Resources.Load<Texture2DArray>(DetailArrayPath);
            _sky = Resources.Load<Texture2D>(SkyTexturePath);

            if (_colorArray == null || _detailArray == null || _sky == null)
            {
                _loaded = false;
                return false;
            }

            _loaded = true;
            PushGlobalTextures();
            return true;
        }

        static void PushGlobalTextures()
        {
            if (_colorArray != null) Shader.SetGlobalTexture(PropRealColor, _colorArray);
            if (_detailArray != null) Shader.SetGlobalTexture(PropRealDetail, _detailArray);
            if (_sky != null) Shader.SetGlobalTexture(PropRealSky, _sky);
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

        static Material CreateRealMaterial()
        {
            Material template = Resources.Load<Material>(MaterialTemplatePath);
            Material m;
            if (template != null)
            {
                m = new Material(template);
            }
            else
            {
                Shader shader = Shader.Find(RealShaderName);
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

            Material m = CreateRealMaterial();
            m.name = layerKey > 0 ? "CR_SceneryReal_L" + layerKey : "CR_SceneryReal";
            if (m.HasProperty(PropRoadMode)) m.SetFloat(PropRoadMode, 0f);
            if (m.HasProperty(PropWorldLayer)) m.SetFloat(PropWorldLayer, layerKey);
            if (m.HasProperty(PropWorldTile)) m.SetFloat(PropWorldTile, layerKey > 0 ? TileMetres(layerKey) : 3.0f);
            SurfaceCache[layerKey] = m;
            return m;
        }

        /// <summary>Shared <c>CR_SceneryReal</c> road material with <c>_RoadMode = 1</c>.</summary>
        public static Material Road()
        {
            if (_roadMat != null) return _roadMat;

            Material m = CreateRealMaterial();
            m.name = "CR_SceneryReal_Road";
            if (m.HasProperty(PropRoadMode)) m.SetFloat(PropRoadMode, 1f);
            if (m.HasProperty(PropWorldLayer)) m.SetFloat(PropWorldLayer, 0f);
            if (m.HasProperty(PropWorldTile)) m.SetFloat(PropWorldTile, TileMetres(Paving));
            _roadMat = m;
            return _roadMat;
        }

        /// <summary>Registers all road puddles for the active track (<c>xyz</c> = centre, <c>w</c> = radius in metres).</summary>
        public static void SetPuddles(List<Vector4> all)
        {
            if (all == null || all.Count == 0)
            {
                _allPuddleCount = 0;
                Shader.SetGlobalFloat(PropPuddleCount, 0f);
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
            _allPuddleCount = count;

            if (Active)
                UpdatePuddles(all[0]);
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
                float age = Mathf.Max(0f, now - _splashTime[idx]);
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
