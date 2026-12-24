using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// Living old-Baghdad street props and pigeon flocks for <see cref="TrackTheme.Riverside"/>
    /// when <see cref="RealLook.Active"/> is true.
    /// - Up to 70 loose market objects placed in 12..16 edge groups (never in the first 80 m,
    ///   never in the middle 55% racing line) with zero colliders and zero rigidbodies so race
    ///   physics are never altered.
    /// - 1 in 3 wooden crates shatters into 5 pooled planks and rolling oranges on impact.
    /// - 3 flocks of 7..11 pigeons (30 total, <= 33) pecking calmly and bursting into 9 Hz flight
    ///   over the rooftops when a car approaches within 16 m.
    /// - Single manager, shared <see cref="RealLook.Surface"/> material, zero per-frame allocations.
    /// </summary>
    public class RealStreet : MonoBehaviour
    {
        const int MaxBaseProps = 70;
        const int GroupCount = 14;             // within 12..16
        const int PlankPoolCount = 30;         // 6 simultaneous shattered crates x 5 planks
        const int SpillOrangePoolCount = 30;   // 6 simultaneous shattered crates x 5 oranges
        const int MaxAwakeItems = 24;
        const float SimRadius = 90f;
        const float SimRadiusSq = SimRadius * SimRadius;
        const float ResetOutOfViewSeconds = 20f;
        const float MaxFruitRollSeconds = 6f;

        const float CarHalfWidth = 1.05f;
        const float CarHalfLength = 2.10f;
        const float Gravity = 16.5f;

        const int FlockCount = 3;
        const int MaxTotalBirds = 33;
        const float PigeonStartleDist = 16f;
        const float PigeonStartleDistSq = PigeonStartleDist * PigeonStartleDist;
        const float PigeonFlapHz = 9.0f;

        enum PropKind
        {
            FruitBasket,
            Crate,
            BreakableCrate,
            Orange,
            Melon,
            SmallSack,
            FoldingStool,
            EmptyBasket,
            BrassPot,
            CardboardBox,
            ThinPlank,
            BreakPlank,
            SpillOrange
        }

        enum BirdState
        {
            Calm,
            Bursting,
            Flying
        }

        struct CarSnapshot
        {
            public Vector3 Pos;
            public Vector3 Fwd;
            public Vector3 Right;
            public Vector3 Vel;
            public float Speed;
            public bool IsPlayer;
        }

        struct LooseItem
        {
            public Transform Tr;
            public MeshRenderer Rend;
            public PropKind Kind;
            public bool IsDebris;
            public bool Active;
            public bool Awake;
            public bool Displaced;
            public bool Broken;

            public Vector3 HomePos;
            public Quaternion HomeRot;
            public Vector3 Pos;
            public Quaternion Rot;
            public Vector3 Vel;
            public Vector3 AngVel;

            public float Radius;
            public float Restitution;
            public bool Rolls;
            public float RollTimer;
            public float HitCooldown;
            public float OutOfViewTimer;
            public int WpHint;
            public float RoadY;
            public Vector3 RoadSlope;
        }

        struct PerchSpot
        {
            public Vector3 Center;
            public Vector3 Along;
            public Vector3 OutDir;
            public bool IsWall;
            public int OccupiedByFlock; // -1 if free
        }

        struct FlockData
        {
            public int FirstBird;
            public int Count;
            public int SpotIndex;
            public int TargetSpotIndex;
            public bool InFlight;
        }

        struct PigeonBird
        {
            public Transform Root;
            public Transform WingL;
            public Transform WingR;
            public int FlockIndex;
            public BirdState State;

            // Calm state
            public Vector3 LocalOffset;
            public Vector3 StepTarget;
            public float YawDeg;
            public float PeckTimer;
            public float PeckDuration;
            public float StepTimer;
            public bool Stepping;

            // Flight state
            public float Delay;
            public float FlightAge;
            public float FlightDuration;
            public float FlapPhase;
            public float GlideBias;
            public Vector3 P0;
            public Vector3 P1;
            public Vector3 P2;
            public Vector3 P3;
            public Vector3 PrevPos;
        }

        // ---- Shared cached meshes (baked once with SceneryMeshBuilder.BakeSurfaces = true) ----
        static Mesh _meshOrange;
        static Mesh _meshMelon;
        static Mesh _meshCrate;
        static Mesh _meshFruitBasket;
        static Mesh _meshEmptyBasket;
        static Mesh _meshSack;
        static Mesh _meshStool;
        static Mesh _meshBrassPot;
        static Mesh _meshCardboardBox;
        static Mesh _meshPlank;
        static Mesh _meshPigeonBody;
        static Mesh _meshPigeonWingL;
        static Mesh _meshPigeonWingR;

        static AnimationCurve _hitDustSizeCurve;
        static Gradient _hitDustAlphaGrad;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _meshOrange = null;
            _meshMelon = null;
            _meshCrate = null;
            _meshFruitBasket = null;
            _meshEmptyBasket = null;
            _meshSack = null;
            _meshStool = null;
            _meshBrassPot = null;
            _meshCardboardBox = null;
            _meshPlank = null;
            _meshPigeonBody = null;
            _meshPigeonWingL = null;
            _meshPigeonWingR = null;
            _hitDustSizeCurve = null;
            _hitDustAlphaGrad = null;
        }

        // ---- Instance state (preallocated once in Build; zero per-frame allocations) ----
        Vector3[] _roadCenters;
        Vector3[] _roadRights;
        float[] _roadHalfWidths;
        int _roadCount;

        LooseItem[] _items;
        int _baseItemCount;
        int _totalItemCount;
        int _plankPoolStart;
        int _orangePoolStart;
        int _plankCursor;
        int _orangeCursor;
        int _awakeCount;

        PerchSpot[] _spots;
        FlockData[] _flocks;
        PigeonBird[] _birds;
        int _birdCount;

        readonly CarSnapshot[] _cars = new CarSnapshot[12];
        int _carCount;

        ParticleSystem _hitDustPS;
        float _audioCooldown;
        float _dustBurstCooldown;
        uint _rngState;

        // Road-prop real-look upgrade state (coins, corner signs, dropped spiky mines & traps).
        Transform _upgradedCornerSigns;
        int _upgradedCornerSignsCount = -1;
        GameObject _realCornerSignsRoot;
        Transform _upgradedPowerUps;
        int _upgradedPowerUpsCount = -1;
        PowerUpManager _cachedPowerUpMgr;
        bool _searchedPowerUpMgr;
        readonly PowerUpUser[] _hookedUsers = new PowerUpUser[12];
        int _hookedUserCount;
        System.Action<PowerUpType> _onPowerUsedHandler;
        bool _pendingTrapReskin;
        bool _initialPropsChecked;

        /// <summary>
        /// Builds the real-look old-Baghdad loose market props and pigeon flocks under
        /// <paramref name="parent"/>. Does nothing when <see cref="RealLook.Active"/> is false.
        /// </summary>
        public static void Build(Transform parent, Vector3[] roadLeft, Vector3[] roadRight, int seed)
        {
            if (!RealLook.Active) return;
            if (parent == null || roadLeft == null || roadRight == null) return;
            if (roadLeft.Length < 8 || roadRight.Length != roadLeft.Length) return;

            var go = new GameObject("CR_RealStreet");
            go.transform.SetParent(parent, false);
            var street = go.AddComponent<RealStreet>();
            street.Initialize(roadLeft, roadRight, seed);
        }

        void Initialize(Vector3[] roadLeft, Vector3[] roadRight, int seed)
        {
            _rngState = (uint)(seed ^ 0x51C39A17);
            if (_rngState == 0u) _rngState = 0x9E3779B9u;

            EnsureMeshes();
            Material sharedMat = RealLook.Surface();
            bool isBest = LookSettings.Current == LookTier.Best;

            // Cache lightweight road centreline & width table for height/slope/kerb queries.
            int n = roadLeft.Length;
            _roadCount = n;
            _roadCenters = new Vector3[n];
            _roadRights = new Vector3[n];
            _roadHalfWidths = new float[n];
            var cumDist = new float[n];
            float totalLen = 0f;

            for (int i = 0; i < n; i++)
            {
                Vector3 c = (roadLeft[i] + roadRight[i]) * 0.5f;
                Vector3 diff = roadRight[i] - roadLeft[i];
                float w = new Vector2(diff.x, diff.z).magnitude;
                Vector3 right = w > 0.01f ? new Vector3(diff.x / w, 0f, diff.z / w) : Vector3.right;
                _roadCenters[i] = c;
                _roadRights[i] = right;
                _roadHalfWidths[i] = w * 0.5f;
                cumDist[i] = totalLen;
                if (i + 1 < n)
                    totalLen += Vector3.Distance(c, (roadLeft[i + 1] + roadRight[i + 1]) * 0.5f);
            }
            if (n > 1)
                totalLen += Vector3.Distance(_roadCenters[n - 1], _roadCenters[0]);

            BuildHitDustEmitter();
            BuildLooseItems(roadLeft, roadRight, cumDist, totalLen, sharedMat, isBest);
            BuildPigeons(roadLeft, roadRight, cumDist, totalLen, sharedMat, isBest);
        }

        // =====================================================================================
        //  1. LOOSE MARKET ITEMS PLACEMENT & POOLING (up to 70 base + breakable crate pools)
        // =====================================================================================

        void BuildLooseItems(Vector3[] roadLeft, Vector3[] roadRight, float[] cumDist, float totalLen,
                             Material mat, bool isBest)
        {
            int totalSlots = MaxBaseProps + PlankPoolCount + SpillOrangePoolCount;
            _items = new LooseItem[totalSlots];

            var propsRoot = new GameObject("LooseProps").transform;
            propsRoot.SetParent(transform, false);

            // Exclude first 80 m after start line AND final ~75 m where the start grid sits.
            float startMin = 86f;
            float endMax = Mathf.Max(startMin + 60f, totalLen - 76f);

            int itemIdx = 0;
            int crateCounter = 0;
            var groupSpots = new Vector3[8];

            for (int g = 0; g < GroupCount && itemIdx < MaxBaseProps; g++)
            {
                float t = GroupCount > 1 ? g / (float)(GroupCount - 1) : 0.5f;
                float targetDist = Mathf.Lerp(startMin, endMax, t) + NextRange(-9f, 9f);
                targetDist = Mathf.Clamp(targetDist, startMin, endMax);

                int wp = FindWaypointAtDistance(cumDist, targetDist);
                Vector3 center = _roadCenters[wp];
                Vector3 right = _roadRights[wp];
                Vector3 fwd = (_roadCenters[(wp + 1) % _roadCount] - _roadCenters[(wp - 1 + _roadCount) % _roadCount]);
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                fwd.Normalize();

                float roadW = _roadHalfWidths[wp] * 2f;
                if (roadW < 6f) continue;

                // Keep on the bazaar/wall side on the embankment (-1), alternate sides in inland lanes.
                bool onEmbankment = RiversideLayout.IsEmbankmentZone(center.x, center.z);
                int sideSign = onEmbankment ? -1 : ((g & 1) == 0 ? -1 : 1);
                Vector3 edgePoint = sideSign < 0 ? roadLeft[wp] : roadRight[wp];
                Vector3 inwardDir = sideSign < 0 ? right : -right;

                // Strictly 0.4..1.3 m inside kerb, and strictly outside the middle 55% racing line (edge band = 22.5% of W).
                float maxInward = Mathf.Min(1.30f, roadW * 0.21f);
                float minInward = Mathf.Min(0.40f, maxInward);

                int wantInGroup = (g % 3 == 0) ? 5 : ((g % 2 == 0) ? 5 : 4);
                if (itemIdx + wantInGroup > MaxBaseProps)
                    wantInGroup = MaxBaseProps - itemIdx;

                int placedInGroup = 0;
                for (int k = 0; k < wantInGroup; k++)
                {
                    PropKind kind = PickGroupItemKind(g, k, ref crateCounter);
                    float radius = RadiusFor(kind);

                    // Find a non-overlapping spot along the edge within the small group.
                    Vector3 spawnPos = edgePoint;
                    bool spotOk = false;
                    for (int tries = 0; tries < 8; tries++)
                    {
                        float along = NextRange(-2.1f, 2.1f);
                        float inward = NextRange(minInward, maxInward);
                        Vector3 cand = edgePoint + fwd * along + inwardDir * inward;

                        // Re-project to exact local road Y at this along-track offset.
                        int localWp = FindLocalWaypoint(cand, wp);
                        Vector3 lEdge = sideSign < 0 ? roadLeft[localWp] : roadRight[localWp];
                        Vector3 lIn = sideSign < 0 ? _roadRights[localWp] : -_roadRights[localWp];
                        float lMaxIn = Mathf.Min(1.30f, _roadHalfWidths[localWp] * 0.42f);
                        float clampedIn = Mathf.Clamp(inward, 0.40f, lMaxIn);
                        cand = new Vector3(
                            lEdge.x + lIn.x * clampedIn + fwd.x * (along * 0.25f),
                            _roadCenters[localWp].y + radius,
                            lEdge.z + lIn.z * clampedIn + fwd.z * (along * 0.25f));

                        // Double-check against racing line (middle 55% => |lat| must stay >= 0.285 * W).
                        float latDist = Mathf.Abs(Vector3.Dot(cand - _roadCenters[localWp], _roadRights[localWp]));
                        if (latDist < _roadHalfWidths[localWp] * 0.58f) continue;

                        bool clear = true;
                        for (int prev = 0; prev < placedInGroup; prev++)
                        {
                            Vector2 d2 = new Vector2(cand.x - groupSpots[prev].x, cand.z - groupSpots[prev].z);
                            if (d2.sqrMagnitude < 0.56f * 0.56f) { clear = false; break; }
                        }
                        if (clear)
                        {
                            spawnPos = cand;
                            spotOk = true;
                            break;
                        }
                    }

                    if (!spotOk) continue;

                    groupSpots[placedInGroup++] = spawnPos;
                    Quaternion rot = Quaternion.Euler(0f, NextRange(0f, 360f), 0f);
                    bool castShadow = isBest || (radius >= 0.22f);
                    _items[itemIdx] = CreateItemObject(propsRoot, kind, mat, spawnPos, rot, wp, false, castShadow);
                    itemIdx++;
                }
            }

            _baseItemCount = itemIdx;

            // Preallocate pooled break-crate planks (5 planks per shattering crate).
            _plankPoolStart = _baseItemCount;
            for (int p = 0; p < PlankPoolCount; p++)
            {
                _items[_plankPoolStart + p] = CreateItemObject(propsRoot, PropKind.BreakPlank, mat,
                    Vector3.zero, Quaternion.identity, 0, true, isBest);
            }

            // Preallocate pooled crate-spill rolling oranges.
            _orangePoolStart = _plankPoolStart + PlankPoolCount;
            for (int o = 0; o < SpillOrangePoolCount; o++)
            {
                _items[_orangePoolStart + o] = CreateItemObject(propsRoot, PropKind.SpillOrange, mat,
                    Vector3.zero, Quaternion.identity, 0, true, false);
            }
            _totalItemCount = _orangePoolStart + SpillOrangePoolCount;
        }

        PropKind PickGroupItemKind(int groupIdx, int slotIdx, ref int crateCounter)
        {
            if (slotIdx == 0)
            {
                // Anchor each group with a crate, fruit basket, box, or sack.
                int a = groupIdx % 4;
                if (a == 0 || a == 2)
                {
                    bool breakable = (crateCounter % 3) == 0;
                    crateCounter++;
                    return breakable ? PropKind.BreakableCrate : PropKind.Crate;
                }
                return a == 1 ? PropKind.FruitBasket : PropKind.CardboardBox;
            }
            if (slotIdx == 1)
            {
                int b = (groupIdx + 1) % 5;
                switch (b)
                {
                    case 0: return PropKind.SmallSack;
                    case 1: return PropKind.FoldingStool;
                    case 2: return PropKind.EmptyBasket;
                    case 3: return PropKind.BrassPot;
                    default:
                        bool breakable = (crateCounter % 3) == 0;
                        crateCounter++;
                        return breakable ? PropKind.BreakableCrate : PropKind.Crate;
                }
            }
            if (slotIdx == 2)
            {
                int c = groupIdx % 4;
                switch (c)
                {
                    case 0: return PropKind.Melon;
                    case 1: return PropKind.BrassPot;
                    case 2: return PropKind.ThinPlank;
                    default: return PropKind.SmallSack;
                }
            }
            if (slotIdx == 3)
            {
                int d = groupIdx % 4;
                switch (d)
                {
                    case 0: return PropKind.Orange;
                    case 1: return PropKind.CardboardBox;
                    case 2: return PropKind.FoldingStool;
                    default: return PropKind.EmptyBasket;
                }
            }
            return (groupIdx & 1) == 0 ? PropKind.Orange : PropKind.ThinPlank;
        }

        LooseItem CreateItemObject(Transform parent, PropKind kind, Material mat,
                                   Vector3 pos, Quaternion rot, int wpHint, bool isDebris, bool castShadows)
        {
            var go = new GameObject("RS_" + kind);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = MeshFor(kind);

            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            mr.enabled = !isDebris;

            bool isFruit = kind == PropKind.Orange || kind == PropKind.Melon || kind == PropKind.SpillOrange;
            float radius = RadiusFor(kind);

            return new LooseItem
            {
                Tr = go.transform,
                Rend = mr,
                Kind = kind,
                IsDebris = isDebris,
                Active = !isDebris,
                Awake = false,
                Displaced = false,
                Broken = false,
                HomePos = pos,
                HomeRot = rot,
                Pos = pos,
                Rot = rot,
                Vel = Vector3.zero,
                AngVel = Vector3.zero,
                Radius = radius,
                Restitution = isFruit ? 0.55f : 0.35f,
                Rolls = isFruit,
                RollTimer = 0f,
                HitCooldown = 0f,
                OutOfViewTimer = 0f,
                WpHint = wpHint,
                RoadY = pos.y - radius,
                RoadSlope = Vector3.zero
            };
        }

        static Mesh MeshFor(PropKind kind)
        {
            switch (kind)
            {
                case PropKind.FruitBasket: return _meshFruitBasket;
                case PropKind.Crate:
                case PropKind.BreakableCrate: return _meshCrate;
                case PropKind.Orange:
                case PropKind.SpillOrange: return _meshOrange;
                case PropKind.Melon: return _meshMelon;
                case PropKind.SmallSack: return _meshSack;
                case PropKind.FoldingStool: return _meshStool;
                case PropKind.EmptyBasket: return _meshEmptyBasket;
                case PropKind.BrassPot: return _meshBrassPot;
                case PropKind.CardboardBox: return _meshCardboardBox;
                default: return _meshPlank;
            }
        }

        static float RadiusFor(PropKind kind)
        {
            switch (kind)
            {
                case PropKind.Crate:
                case PropKind.BreakableCrate: return 0.24f;
                case PropKind.FruitBasket: return 0.22f;
                case PropKind.EmptyBasket: return 0.20f;
                case PropKind.SmallSack: return 0.22f;
                case PropKind.FoldingStool: return 0.22f;
                case PropKind.BrassPot: return 0.16f;
                case PropKind.CardboardBox: return 0.20f;
                case PropKind.Melon: return 0.16f;
                case PropKind.Orange:
                case PropKind.SpillOrange: return 0.105f;
                default: return 0.045f; // planks
            }
        }

        // =====================================================================================
        //  2. PIGEONS (3 FLOCKS OF 7..11 BIRDS = 30 BIRDS <= 33)
        // =====================================================================================

        void BuildPigeons(Vector3[] roadLeft, Vector3[] roadRight, float[] cumDist, float totalLen,
                          Material mat, bool isBest)
        {
            const int spotCount = 7;
            _spots = new PerchSpot[spotCount];

            float minDist = 115f;
            float maxDist = Mathf.Max(minDist + 100f, totalLen - 95f);

            for (int s = 0; s < spotCount; s++)
            {
                float d = Mathf.Lerp(minDist, maxDist, s / (float)spotCount);
                int wp = FindWaypointAtDistance(cumDist, d);
                Vector3 center = _roadCenters[wp];
                Vector3 right = _roadRights[wp];
                Vector3 fwd = (_roadCenters[(wp + 1) % _roadCount] - _roadCenters[(wp - 1 + _roadCount) % _roadCount]);
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
                fwd.Normalize();

                bool onEmbankment = RiversideLayout.IsEmbankmentZone(center.x, center.z);
                int sideSign = onEmbankment ? -1 : ((s & 1) == 0 ? -1 : 1);
                Vector3 edge = sideSign < 0 ? roadLeft[wp] : roadRight[wp];
                Vector3 outDir = sideSign < 0 ? -right : right;

                // Alternate between dusty road edge (0.85 m inside kerb) and atop the low brick wall (y + 0.89 m).
                bool isWall = (s & 1) == 1;
                Vector3 perchPos = isWall
                    ? new Vector3(edge.x + outDir.x * 2.38f, center.y + 0.89f, edge.z + outDir.z * 2.38f)
                    : new Vector3(edge.x - outDir.x * 0.85f, center.y + 0.01f, edge.z - outDir.z * 0.85f);

                _spots[s] = new PerchSpot
                {
                    Center = perchPos,
                    Along = fwd,
                    OutDir = outDir,
                    IsWall = isWall,
                    OccupiedByFlock = -1
                };
            }

            int[] flockSizes = { 10, 9, 11 }; // 30 birds total (3 flocks of 7..11, <= 33)
            int[] startSpots = { 0, 2, 5 };

            int totalBirds = 0;
            for (int f = 0; f < FlockCount; f++) totalBirds += flockSizes[f];
            if (totalBirds > MaxTotalBirds) totalBirds = MaxTotalBirds;

            _flocks = new FlockData[FlockCount];
            _birds = new PigeonBird[totalBirds];
            _birdCount = totalBirds;

            var birdsRoot = new GameObject("Pigeons").transform;
            birdsRoot.SetParent(transform, false);

            int cursor = 0;
            for (int f = 0; f < FlockCount; f++)
            {
                int count = Mathf.Min(flockSizes[f], totalBirds - cursor);
                int spotIdx = startSpots[f] % spotCount;
                _spots[spotIdx].OccupiedByFlock = f;

                _flocks[f] = new FlockData
                {
                    FirstBird = cursor,
                    Count = count,
                    SpotIndex = spotIdx,
                    TargetSpotIndex = spotIdx,
                    InFlight = false
                };

                PerchSpot spot = _spots[spotIdx];
                for (int b = 0; b < count; b++)
                {
                    var birdGo = new GameObject("Pigeon_" + cursor);
                    birdGo.transform.SetParent(birdsRoot, false);
                    float birdScale = NextRange(0.92f, 1.12f);
                    birdGo.transform.localScale = Vector3.one * birdScale;

                    var bmf = birdGo.AddComponent<MeshFilter>();
                    bmf.sharedMesh = _meshPigeonBody;
                    var bmr = birdGo.AddComponent<MeshRenderer>();
                    bmr.sharedMaterial = mat;
                    bmr.shadowCastingMode = isBest ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    bmr.receiveShadows = true;

                    Transform wL = CreatePigeonWing(birdGo.transform, "WingL", _meshPigeonWingL, mat,
                        new Vector3(-0.062f, 0.145f, 0.015f));
                    Transform wR = CreatePigeonWing(birdGo.transform, "WingR", _meshPigeonWingR, mat,
                        new Vector3( 0.062f, 0.145f, 0.015f));

                    Vector3 localOff = SamplePerchOffset(spot, b, count);
                    float yaw = NextRange(0f, 360f);
                    birdGo.transform.position = spot.Center + localOff;
                    birdGo.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    FoldWings(wL, wR);

                    _birds[cursor] = new PigeonBird
                    {
                        Root = birdGo.transform,
                        WingL = wL,
                        WingR = wR,
                        FlockIndex = f,
                        State = BirdState.Calm,
                        LocalOffset = localOff,
                        StepTarget = localOff,
                        YawDeg = yaw,
                        PeckTimer = NextRange(0.4f, 2.8f),
                        PeckDuration = 0f,
                        StepTimer = NextRange(0.8f, 3.6f),
                        Stepping = false,
                        FlapPhase = NextRange(0f, Mathf.PI * 2f),
                        GlideBias = NextRange(0f, 1f)
                    };
                    cursor++;
                }
            }
        }

        static Transform CreatePigeonWing(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go.transform;
        }

        Vector3 SamplePerchOffset(PerchSpot spot, int index, int count)
        {
            if (spot.IsWall)
            {
                float span = Mathf.Lerp(-2.6f, 2.6f, count > 1 ? index / (float)(count - 1) : 0.5f);
                return spot.Along * (span + NextRange(-0.22f, 0.22f)) + spot.OutDir * NextRange(-0.12f, 0.12f);
            }
            float ang = (index / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + NextRange(-0.35f, 0.35f);
            float rad = NextRange(0.20f, 1.05f);
            return spot.Along * (Mathf.Cos(ang) * rad * 1.45f) + spot.OutDir * (Mathf.Sin(ang) * rad * 0.42f);
        }

        static void FoldWings(Transform wL, Transform wR)
        {
            wL.localRotation = Quaternion.Euler(8f, -14f, -76f);
            wR.localRotation = Quaternion.Euler(8f,  14f,  76f);
        }

        // =====================================================================================
        //  3. RUNTIME SIMULATION (ZERO ALLOCATIONS)
        // =====================================================================================

        void Start()
        {
            if (!Application.isPlaying || !RealLook.Active) return;
            _onPowerUsedHandler = OnAnyPowerUsed;
            _pendingTrapReskin = true;
            UpgradeSceneRoadProps();
            _initialPropsChecked = true;
        }

        void OnDestroy()
        {
            if (_onPowerUsedHandler != null)
            {
                for (int i = 0; i < _hookedUserCount; i++)
                {
                    if (_hookedUsers[i] != null)
                        _hookedUsers[i].OnPowerUsed -= _onPowerUsedHandler;
                    _hookedUsers[i] = null;
                }
            }
            _hookedUserCount = 0;
        }

        void Update()
        {
            if (!Application.isPlaying || !RealLook.Active) return;

            if (!_initialPropsChecked)
            {
                _onPowerUsedHandler = OnAnyPowerUsed;
                _pendingTrapReskin = true;
                _initialPropsChecked = true;
            }
            UpgradeSceneRoadProps();

            float dt = Time.deltaTime;
            if (dt <= 0.0001f) return;
            if (dt > 0.05f) dt = 0.05f;

            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 camPos = cam.transform.position;
            Vector3 camFwd = cam.transform.forward;

            if (_audioCooldown > 0f) _audioCooldown = Mathf.Max(0f, _audioCooldown - dt);
            if (_dustBurstCooldown > 0f) _dustBurstCooldown = Mathf.Max(0f, _dustBurstCooldown - dt);

            GatherActiveCars();
            StepLooseItems(dt, camPos, camFwd);
            StepPigeons(dt, camPos);
        }

        // =====================================================================================
        //  3B. REAL-LOOK UPGRADES FOR COINS, CORNER SIGNS & DROPPED ROAD TRAPS (ZERO PER-FRAME ALLOC)
        // =====================================================================================

        void UpgradeSceneRoadProps()
        {
            // 1. Corner signs under Track_*/CornerSigns (weathered ochre enamel + rusted iron post).
            Transform trackRoot = transform.parent != null ? transform.parent.parent : null;
            if (trackRoot != null)
            {
                Transform signsTr = trackRoot.Find("CornerSigns");
                if (signsTr != null && (signsTr != _upgradedCornerSigns || signsTr.childCount != _upgradedCornerSignsCount))
                {
                    UpgradeCornerSigns(signsTr);
                    _upgradedCornerSigns = signsTr;
                    _upgradedCornerSignsCount = signsTr.childCount;
                }
            }

            // 2. Coins under PowerUps (real stamped brass; PowerUpBox pickups stay unchanged).
            Transform pusTr = FindPowerUpsContainer();
            if (pusTr != null && (pusTr != _upgradedPowerUps || pusTr.childCount != _upgradedPowerUpsCount))
            {
                UpgradeCoins(pusTr);
                _upgradedPowerUps = pusTr;
                _upgradedPowerUpsCount = pusTr.childCount;
            }

            // 3. Hook racer PowerUpUser.OnPowerUsed once so dropped spiky mines & traps upgrade instantly.
            SyncPowerUpUserHooks();
            if (_pendingTrapReskin)
            {
                _pendingTrapReskin = false;
                UpgradeDroppedTraps();
            }
        }

        Transform FindPowerUpsContainer()
        {
            if (_upgradedPowerUps != null) return _upgradedPowerUps;

            Transform p = transform.parent;
            while (p != null)
            {
                Transform found = p.Find("PowerUps");
                if (found != null) return found;
                p = p.parent;
            }

            if (_cachedPowerUpMgr != null)
                return _cachedPowerUpMgr.transform.Find("PowerUps");

            if (!_searchedPowerUpMgr)
            {
                _searchedPowerUpMgr = true;
                var managers = UnityEngine.Object.FindObjectsByType<PowerUpManager>(FindObjectsSortMode.None);
                if (managers != null && managers.Length > 0)
                {
                    _cachedPowerUpMgr = managers[0];
                    if (_cachedPowerUpMgr != null)
                        return _cachedPowerUpMgr.transform.Find("PowerUps");
                }
            }
            return null;
        }

        void UpgradeCornerSigns(Transform signsRoot)
        {
            if (_realCornerSignsRoot != null)
            {
                CartoonRacer.Build.SafeDestroy(_realCornerSignsRoot);
                _realCornerSignsRoot = null;
            }

            int count = signsRoot.childCount;
            if (count <= 0) return;

            var realRoot = new GameObject("RealCornerSigns");
            realRoot.transform.SetParent(transform, false);
            _realCornerSignsRoot = realRoot;

            Material realMat = RealLook.Surface();
            Mesh leftMesh = RealHazardMeshes.CornerSign(false);
            Mesh rightMesh = RealHazardMeshes.CornerSign(true);
            int placed = 0;

            for (int i = 0; i < count; i++)
            {
                Transform child = signsRoot.GetChild(i);
                if (child == null) continue;

                bool isRight = child.name == "CornerSign_R";
                bool isLeft = child.name == "CornerSign_L";
                if (!isRight && !isLeft) continue;

                var oldMr = child.GetComponent<MeshRenderer>();
                if (oldMr != null) oldMr.enabled = false;

                var signGo = new GameObject(isRight ? "RealCornerSign_R" : "RealCornerSign_L");
                signGo.transform.SetParent(realRoot.transform, false);
                signGo.transform.SetPositionAndRotation(child.position, child.rotation);
                signGo.transform.localScale = child.lossyScale;
                signGo.isStatic = true;

                var mf = signGo.AddComponent<MeshFilter>();
                mf.sharedMesh = isRight ? rightMesh : leftMesh;
                var mr = signGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = realMat;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                placed++;
            }

            if (placed > 0)
                StaticBatchingUtility.Combine(realRoot);
        }

        static void UpgradeCoins(Transform powerUpsRoot)
        {
            Mesh coinMesh = RealHazardMeshes.BrassCoin();
            Material coinMat = RealHazardMeshes.RealCraftedMat();
            int count = powerUpsRoot.childCount;

            for (int i = 0; i < count; i++)
            {
                Transform child = powerUpsRoot.GetChild(i);
                if (child == null || child.name != "Coin") continue;

                Transform vis = child.Find("Visual");
                if (vis == null && child.childCount > 0) vis = child.GetChild(0);
                if (vis == null || vis.Find("RealBrassCoin") != null) continue;

                DisableChildRenderer(vis, "Disc");
                DisableChildRenderer(vis, "Rim");

                var coinGo = new GameObject("RealBrassCoin");
                coinGo.transform.SetParent(vis, false);
                coinGo.transform.localPosition = Vector3.zero;
                coinGo.transform.localRotation = Quaternion.identity;
                coinGo.transform.localScale = Vector3.one;

                var mf = coinGo.AddComponent<MeshFilter>();
                mf.sharedMesh = coinMesh;
                var mr = coinGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = coinMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }
        }

        void SyncPowerUpUserHooks()
        {
            if (_onPowerUsedHandler == null) return;
            var racers = PowerUpUser.ActiveRacers();
            if (racers == null || racers.Count == 0) return;

            for (int i = 0; i < racers.Count && _hookedUserCount < _hookedUsers.Length; i++)
            {
                var rp = racers[i];
                if (rp == null || rp.Car == null) continue;
                var user = rp.Car.GetComponent<PowerUpUser>();
                if (user == null) continue;

                bool already = false;
                for (int k = 0; k < _hookedUserCount; k++)
                {
                    if (ReferenceEquals(_hookedUsers[k], user))
                    {
                        already = true;
                        break;
                    }
                }
                if (already) continue;

                _hookedUsers[_hookedUserCount++] = user;
                user.OnPowerUsed += _onPowerUsedHandler;
            }
        }

        void OnAnyPowerUsed(PowerUpType type)
        {
            if (type == PowerUpType.Mine || type == PowerUpType.Banana || type == PowerUpType.Oil)
                _pendingTrapReskin = true;
        }

        static void UpgradeDroppedTraps()
        {
            Material realMat = RealLook.Surface();
            Mesh mineMesh = RealHazardMeshes.SpikyMine();

            // Spiky mines ("black spiky thing"): rusted cast-iron dome, worn steel spikes, dusty feet, blinking lamp kept.
            var mines = UnityEngine.Object.FindObjectsByType<MineObject>(FindObjectsSortMode.None);
            if (mines != null)
            {
                for (int i = 0; i < mines.Length; i++)
                {
                    var mine = mines[i];
                    if (mine == null) continue;

                    Transform vis = mine.transform.Find("MineVisual");
                    Transform targetParent = vis != null ? vis : mine.transform;
                    if (targetParent.Find("RealSpikyMine") != null) continue;

                    if (vis != null)
                    {
                        DisableChildRenderer(vis, "Body");
                        DisableChildRenderer(vis, "HazardBand");
                        DisableChildRenderer(vis, "Horns");
                        DisableChildRenderer(vis, "Feet");
                    }
                    else
                    {
                        DisableChildRenderer(mine.transform, "Ball");
                        for (int s = 0; s < 6; s++)
                            DisableChildRenderer(mine.transform, "Spike" + s);
                    }

                    var realMine = new GameObject("RealSpikyMine");
                    realMine.transform.SetParent(targetParent, false);
                    realMine.transform.localPosition = Vector3.zero;
                    realMine.transform.localRotation = Quaternion.identity;
                    realMine.transform.localScale = Vector3.one;

                    var mf = realMine.AddComponent<MeshFilter>();
                    mf.sharedMesh = mineMesh;
                    var mr = realMine.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = realMat;
                    mr.shadowCastingMode = ShadowCastingMode.On;
                    mr.receiveShadows = true;
                }
            }

            // Banana peels & oil slicks: desaturate toy yellow peel & mute neon rainbow oil ring.
            var traps = UnityEngine.Object.FindObjectsByType<TrapObject>(FindObjectsSortMode.None);
            if (traps != null)
            {
                Material bananaOuter = null;
                Material bananaInner = null;
                Material oilCore = null;

                for (int i = 0; i < traps.Length; i++)
                {
                    var trap = traps[i];
                    if (trap == null) continue;

                    if (trap.Type == PowerUpType.Banana)
                    {
                        Transform pv = trap.transform.Find("PeelVisual");
                        if (pv == null) continue;
                        if (bananaOuter == null)
                        {
                            bananaOuter = MatFactory.Solid(new Color(0.76f, 0.64f, 0.24f), 0.34f);
                            bananaInner = MatFactory.Solid(new Color(0.78f, 0.73f, 0.58f), 0.25f);
                        }
                        SetChildMaterial(pv, "OuterPeel", bananaOuter);
                        SetChildMaterial(pv, "InnerPeel", bananaInner);
                    }
                    else if (trap.Type == PowerUpType.Oil)
                    {
                        if (trap.OilSheenRend != null)
                            trap.OilSheenRend.enabled = false;
                        Transform ov = trap.transform.Find("OilVisual");
                        if (ov != null)
                        {
                            if (oilCore == null)
                                oilCore = MatFactory.Glass(new Color(0.06f, 0.055f, 0.05f), 0.52f);
                            SetChildMaterial(ov, "GlossCore", oilCore);
                        }
                    }
                }
            }
        }

        static void DisableChildRenderer(Transform parent, string childName)
        {
            if (parent == null) return;
            Transform t = parent.Find(childName);
            if (t == null) return;
            var mr = t.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;
        }

        static void SetChildMaterial(Transform parent, string childName, Material mat)
        {
            if (parent == null || mat == null) return;
            Transform t = parent.Find(childName);
            if (t == null) return;
            var mr = t.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = mat;
        }

        void GatherActiveCars()
        {
            _carCount = 0;
            var racers = PowerUpUser.ActiveRacers();
            if (racers != null && racers.Count > 0)
            {
                for (int i = 0; i < racers.Count && _carCount < _cars.Length; i++)
                {
                    var rp = racers[i];
                    if (rp == null || rp.Car == null || !rp.Car.gameObject.activeInHierarchy) continue;
                    RecordCar(rp.Car);
                }
                return;
            }

            // Fallback when running outside RaceManager (e.g. direct showcase or audit scenes).
            var instances = WheelFX.ActiveInstances;
            for (int i = 0; i < instances.Count && _carCount < _cars.Length; i++)
            {
                var wfx = instances[i];
                if (wfx == null) continue;
                var car = wfx.GetComponent<CarController>();
                if (car == null || !car.gameObject.activeInHierarchy) continue;
                RecordCar(car);
            }
        }

        void RecordCar(CarController car)
        {
            Transform tr = car.transform;
            Vector3 fwd = tr.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            Vector3 vel = car.Body != null ? car.Body.linearVelocity : (fwd * car.ForwardSpeed);

            _cars[_carCount++] = new CarSnapshot
            {
                Pos = tr.position,
                Fwd = fwd,
                Right = right,
                Vel = vel,
                Speed = new Vector2(vel.x, vel.z).magnitude,
                IsPlayer = car.IsPlayer
            };
        }

        void StepLooseItems(float dt, Vector3 camPos, Vector3 camFwd)
        {
            if (_items == null) return;

            int total = _totalItemCount;
            for (int i = 0; i < total; i++)
            {
                ref LooseItem item = ref _items[i];

                // Handle out-of-view 20 s restoration for displaced or broken base items (even past 90 m).
                if (!item.IsDebris && (item.Displaced || item.Broken))
                {
                    Vector3 toCur = item.Pos - camPos;
                    bool curOutOfView = toCur.sqrMagnitude > 92f * 92f || Vector3.Dot(toCur, camFwd) < -4f;
                    if (curOutOfView)
                    {
                        item.OutOfViewTimer += dt;
                        if (item.OutOfViewTimer >= ResetOutOfViewSeconds)
                        {
                            Vector3 toHome = item.HomePos - camPos;
                            bool homeOutOfView = toHome.sqrMagnitude > 36f * 36f || Vector3.Dot(toHome, camFwd) < -2f;
                            if (homeOutOfView)
                            {
                                RestoreBaseItem(ref item);
                                continue;
                            }
                        }
                    }
                    else
                    {
                        item.OutOfViewTimer = 0f;
                    }
                }
                else if (item.IsDebris && item.Active && !item.Awake)
                {
                    Vector3 toCur = item.Pos - camPos;
                    bool curOutOfView = toCur.sqrMagnitude > 85f * 85f || Vector3.Dot(toCur, camFwd) < -4f;
                    if (curOutOfView)
                    {
                        item.OutOfViewTimer += dt;
                        if (item.OutOfViewTimer >= ResetOutOfViewSeconds)
                        {
                            DeactivateDebris(ref item);
                            continue;
                        }
                    }
                    else
                    {
                        item.OutOfViewTimer = 0f;
                    }
                }

                if (!item.Active || item.Broken) continue;

                if (item.HitCooldown > 0f)
                    item.HitCooldown = Mathf.Max(0f, item.HitCooldown - dt);

                // Only simulate items within 90 m of the camera.
                float camDistSq = (item.Pos - camPos).sqrMagnitude;
                if (camDistSq > SimRadiusSq)
                {
                    if (item.Awake)
                        SleepItem(ref item);
                    continue;
                }

                // Car OBB (half size 1.05 x 2.1 m) collision check (items can be hit again while awake or still).
                if (item.HitCooldown <= 0f)
                {
                    for (int c = 0; c < _carCount; c++)
                    {
                        if (_cars[c].Speed < 0.8f) continue;
                        if (CheckCarHit(ref item, in _cars[c], out float localX))
                        {
                            HandleItemHit(i, in _cars[c], localX);
                            break;
                        }
                    }
                }

                if (!item.Active || item.Broken || !item.Awake) continue;

                IntegrateItem(ref item, dt);
            }
        }

        static bool CheckCarHit(ref LooseItem item, in CarSnapshot car, out float localX)
        {
            Vector3 rel = item.Pos - car.Pos;
            // Quick vertical & broad-phase sphere reject.
            if (rel.y < -0.75f || rel.y > 1.95f)
            {
                localX = 0f;
                return false;
            }
            float broad = CarHalfLength + item.Radius + 1.2f;
            if (rel.x * rel.x + rel.z * rel.z > broad * broad)
            {
                localX = 0f;
                return false;
            }

            localX = rel.x * car.Right.x + rel.z * car.Right.z;
            float localZ = rel.x * car.Fwd.x + rel.z * car.Fwd.z;
            float pad = item.Radius * 0.75f;
            return Mathf.Abs(localX) <= CarHalfWidth + pad && Mathf.Abs(localZ) <= CarHalfLength + pad;
        }

        void HandleItemHit(int itemIndex, in CarSnapshot car, float localX)
        {
            ref LooseItem item = ref _items[itemIndex];
            float sideSign = Mathf.Abs(localX) > 0.04f ? Mathf.Sign(localX) : (Next01() > 0.5f ? 1f : -1f);
            float spd = car.Speed;

            if (item.Kind == PropKind.BreakableCrate && !item.Broken)
            {
                Vector3 hitPos = item.Pos;
                int wp = item.WpHint;
                item.Broken = true;
                item.Displaced = true;
                item.OutOfViewTimer = 0f;
                if (item.Awake) SleepItem(ref item);
                if (item.Rend != null) item.Rend.enabled = false;

                ShatterCrate(hitPos, wp, in car, sideSign);
                EmitHitDust(hitPos, car.Vel * 0.25f, 5);
                PlayHitAudio(hitPos, SfxId.Break, car.IsPlayer ? 0.24f : 0.11f, 1.18f);
                if (car.IsPlayer) KickCamera(0.06f);
                return;
            }

            bool isLight = item.Rolls || item.Kind == PropKind.EmptyBasket
                        || item.Kind == PropKind.CardboardBox || item.Kind == PropKind.ThinPlank
                        || item.Kind == PropKind.BreakPlank;

            float sideImpulse = (isLight ? 2.8f : 2.1f) + spd * (isLight ? 0.28f : 0.20f) + NextRange(-0.5f, 0.9f);
            float upImpulse = (isLight ? 2.7f : 2.1f) + spd * (isLight ? 0.16f : 0.12f) + NextRange(0.2f, 0.9f);

            item.Vel = car.Vel * 0.6f
                     + car.Right * (sideSign * sideImpulse)
                     + Vector3.up * upImpulse;
            float spinMag = (isLight ? 7.0f : 4.6f) + spd * 0.30f;
            item.AngVel = new Vector3(
                NextRange(-1f, 1f) * spinMag,
                NextRange(-1f, 1f) * spinMag,
                NextRange(-1f, 1f) * spinMag);

            item.HitCooldown = 0.14f;
            item.RollTimer = 0f;
            item.Displaced = true;
            item.OutOfViewTimer = 0f;
            WakeItem(ref item);

            EmitHitDust(item.Pos, car.Vel * 0.22f, isLight ? 2 : 4);

            float pitch = item.Kind == PropKind.BrassPot ? 1.92f
                        : (item.Kind == PropKind.SmallSack ? 1.18f
                        : (item.Rolls ? 1.78f : 1.52f));
            float vol = car.IsPlayer ? (isLight ? 0.15f : 0.23f) : 0.09f;
            PlayHitAudio(item.Pos, SfxId.Bump, vol, pitch);

            // Very small camera kick only for crates hit by the player.
            if (car.IsPlayer && item.Kind == PropKind.Crate)
                KickCamera(0.055f);
        }

        void ShatterCrate(Vector3 origin, int wpHint, in CarSnapshot car, float sideSign)
        {
            float spd = car.Speed;
            Vector3 baseVel = car.Vel * 0.6f;

            // 5 prepared pooled planks bursting outward from the shattered crate.
            for (int p = 0; p < 5; p++)
            {
                int slot = _plankPoolStart + _plankCursor;
                _plankCursor = (_plankCursor + 1) % PlankPoolCount;
                ref LooseItem plank = ref _items[slot];

                float ang = (p / 5f) * Mathf.PI * 2f + NextRange(-0.25f, 0.25f);
                Vector3 radial = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));

                plank.Pos = origin + radial * 0.22f + Vector3.up * NextRange(0.05f, 0.28f);
                plank.Rot = Quaternion.Euler(NextRange(0f, 360f), NextRange(0f, 360f), NextRange(0f, 360f));
                plank.Vel = baseVel
                          + car.Right * (sideSign * (2.2f + spd * 0.18f))
                          + radial * NextRange(1.4f, 3.2f)
                          + Vector3.up * (2.4f + spd * 0.14f + NextRange(0.3f, 1.4f));
                plank.AngVel = new Vector3(NextRange(-12f, 12f), NextRange(-12f, 12f), NextRange(-12f, 12f));
                plank.WpHint = wpHint;
                plank.RoadY = origin.y - 0.24f;
                plank.HitCooldown = 0.20f;
                plank.RollTimer = 0f;
                plank.OutOfViewTimer = 0f;
                plank.Active = true;
                plank.Broken = false;
                if (plank.Rend != null) plank.Rend.enabled = true;
                plank.Tr.SetPositionAndRotation(plank.Pos, plank.Rot);
                WakeItem(ref plank);
            }

            // 5 pooled oranges spilling out of the broken crate and rolling along the stone!
            for (int o = 0; o < 5; o++)
            {
                int slot = _orangePoolStart + _orangeCursor;
                _orangeCursor = (_orangeCursor + 1) % SpillOrangePoolCount;
                ref LooseItem orange = ref _items[slot];

                float ang = (o / 5f) * Mathf.PI * 2f + NextRange(-0.3f, 0.3f);
                Vector3 radial = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));

                orange.Pos = origin + radial * 0.18f + Vector3.up * NextRange(0.16f, 0.36f);
                orange.Rot = Quaternion.Euler(NextRange(0f, 360f), NextRange(0f, 360f), NextRange(0f, 360f));
                orange.Vel = baseVel * 0.85f
                           + car.Right * (sideSign * (1.8f + spd * 0.15f))
                           + radial * NextRange(1.8f, 4.2f)
                           + Vector3.up * (1.8f + spd * 0.11f + NextRange(0.4f, 1.6f));
                orange.AngVel = new Vector3(NextRange(-10f, 10f), NextRange(-10f, 10f), NextRange(-10f, 10f));
                orange.WpHint = wpHint;
                orange.RoadY = origin.y - 0.24f;
                orange.HitCooldown = 0.22f;
                orange.RollTimer = 0f;
                orange.OutOfViewTimer = 0f;
                orange.Active = true;
                orange.Broken = false;
                if (orange.Rend != null) orange.Rend.enabled = true;
                orange.Tr.SetPositionAndRotation(orange.Pos, orange.Rot);
                WakeItem(ref orange);
            }
        }

        void IntegrateItem(ref LooseItem item, float dt)
        {
            item.Vel.y -= Gravity * dt;
            item.Pos += item.Vel * dt;

            // Update cached local road height, slope and soft lane-wall containment (O(1) local window).
            UpdateRoadSurfaceForItem(ref item);

            float floorY = item.RoadY + item.Radius;
            if (item.Pos.y <= floorY)
            {
                item.Pos.y = floorY;
                if (item.Vel.y < -0.65f)
                {
                    item.Vel.y = -item.Vel.y * item.Restitution;
                    float bounceDrag = item.Rolls ? 0.91f : 0.78f;
                    item.Vel.x *= bounceDrag;
                    item.Vel.z *= bounceDrag;
                    item.AngVel *= 0.82f;
                }
                else
                {
                    item.Vel.y = 0f;
                    if (item.Rolls && item.RollTimer < MaxFruitRollSeconds)
                    {
                        item.RollTimer += dt;
                        item.Vel.x += item.RoadSlope.x * 6.5f * dt;
                        item.Vel.z += item.RoadSlope.z * 6.5f * dt;
                        float rollDamp = Mathf.Exp(-0.52f * dt);
                        item.Vel.x *= rollDamp;
                        item.Vel.z *= rollDamp;

                        // Visual rolling rotation matching horizontal travel direction.
                        float hSpd = Mathf.Sqrt(item.Vel.x * item.Vel.x + item.Vel.z * item.Vel.z);
                        if (hSpd > 0.05f)
                        {
                            Vector3 rollAxis = new Vector3(item.Vel.z / hSpd, 0f, -item.Vel.x / hSpd);
                            float omega = hSpd / Mathf.Max(0.05f, item.Radius);
                            item.AngVel = Vector3.Lerp(item.AngVel, rollAxis * omega, Mathf.Clamp01(dt * 10f));
                        }
                        else
                        {
                            item.AngVel *= Mathf.Exp(-6f * dt);
                        }
                    }
                    else
                    {
                        // Rubbing friction brings wood, crates, sacks and spent fruit smoothly to rest.
                        float rub = Mathf.Exp(-5.6f * dt);
                        item.Vel.x *= rub;
                        item.Vel.z *= rub;
                        item.AngVel *= Mathf.Exp(-6.8f * dt);
                    }
                }
            }
            else
            {
                // Light air drag while airborne.
                float air = Mathf.Exp(-0.35f * dt);
                item.Vel.x *= air;
                item.Vel.z *= air;
            }

            float angMag = item.AngVel.magnitude;
            if (angMag > 0.01f)
            {
                Quaternion deltaRot = Quaternion.AngleAxis(angMag * Mathf.Rad2Deg * dt, item.AngVel / angMag);
                item.Rot = deltaRot * item.Rot;
            }

            item.Tr.SetPositionAndRotation(item.Pos, item.Rot);

            // Sleep check once resting on the ground and slow enough.
            bool onFloor = item.Pos.y <= floorY + 0.025f && Mathf.Abs(item.Vel.y) < 0.08f;
            if (onFloor)
            {
                float hSq = item.Vel.x * item.Vel.x + item.Vel.z * item.Vel.z;
                float sleepSpeedSq = item.Rolls && item.RollTimer < MaxFruitRollSeconds ? 0.015f : 0.045f;
                if (hSq < sleepSpeedSq && item.AngVel.sqrMagnitude < 0.35f)
                    SleepItem(ref item);
            }
        }

        void UpdateRoadSurfaceForItem(ref LooseItem item)
        {
            if (_roadCount < 4) return;
            int wp = FindLocalWaypoint(item.Pos, item.WpHint);
            item.WpHint = wp;

            int nextWp = (wp + 1) % _roadCount;
            Vector3 c0 = _roadCenters[wp];
            Vector3 c1 = _roadCenters[nextWp];
            Vector3 seg = c1 - c0;
            float segLenSq = seg.x * seg.x + seg.z * seg.z;
            float t = segLenSq > 1e-4f
                ? Mathf.Clamp01(((item.Pos.x - c0.x) * seg.x + (item.Pos.z - c0.z) * seg.z) / segLenSq)
                : 0f;

            item.RoadY = Mathf.Lerp(c0.y, c1.y, t);

            // Downhill tangent vector if the road has a grade.
            if (Mathf.Abs(seg.y) > 0.01f && segLenSq > 1e-4f)
            {
                Vector3 dir = seg.normalized;
                item.RoadSlope = seg.y < 0f ? new Vector3(dir.x, 0f, dir.z) : new Vector3(-dir.x, 0f, -dir.z);
            }
            else
            {
                item.RoadSlope = Vector3.zero;
            }

            // Softly bounce off the roadside lane walls so flying items stay within the street corridor.
            Vector3 right = _roadRights[wp];
            float wallLimit = _roadHalfWidths[wp] + 1.85f;
            Vector3 closest = Vector3.Lerp(c0, c1, t);
            float lateral = (item.Pos.x - closest.x) * right.x + (item.Pos.z - closest.z) * right.z;
            if (Mathf.Abs(lateral) > wallLimit)
            {
                float sign = Mathf.Sign(lateral);
                float excess = Mathf.Abs(lateral) - wallLimit;
                item.Pos.x -= right.x * (sign * excess);
                item.Pos.z -= right.z * (sign * excess);
                float vOut = item.Vel.x * right.x * sign + item.Vel.z * right.z * sign;
                if (vOut > 0f)
                {
                    float bounce = (1f + item.Restitution) * vOut;
                    item.Vel.x -= right.x * (sign * bounce);
                    item.Vel.z -= right.z * (sign * bounce);
                }
            }
        }

        void WakeItem(ref LooseItem item)
        {
            if (item.Awake) return;
            if (_awakeCount >= MaxAwakeItems)
                SleepFarthestAwakeItem(item.Pos);
            item.Awake = true;
            _awakeCount++;
        }

        void SleepItem(ref LooseItem item)
        {
            if (!item.Awake) return;
            item.Awake = false;
            item.Vel = Vector3.zero;
            item.AngVel = Vector3.zero;
            _awakeCount = Mathf.Max(0, _awakeCount - 1);
        }

        void SleepFarthestAwakeItem(Vector3 refPos)
        {
            int victim = -1;
            float bestDistSq = -1f;
            for (int i = 0; i < _totalItemCount; i++)
            {
                if (!_items[i].Awake) continue;
                float dSq = (_items[i].Pos - refPos).sqrMagnitude;
                if (_items[i].IsDebris) dSq += 400f; // prefer sleeping distant debris first
                if (dSq > bestDistSq)
                {
                    bestDistSq = dSq;
                    victim = i;
                }
            }
            if (victim >= 0)
                SleepItem(ref _items[victim]);
        }

        void RestoreBaseItem(ref LooseItem item)
        {
            if (item.Awake) SleepItem(ref item);
            item.Pos = item.HomePos;
            item.Rot = item.HomeRot;
            item.Vel = Vector3.zero;
            item.AngVel = Vector3.zero;
            item.Displaced = false;
            item.Broken = false;
            item.Active = true;
            item.HitCooldown = 0f;
            item.RollTimer = 0f;
            item.OutOfViewTimer = 0f;
            item.Tr.SetPositionAndRotation(item.HomePos, item.HomeRot);
            if (item.Rend != null) item.Rend.enabled = true;
        }

        void DeactivateDebris(ref LooseItem item)
        {
            if (item.Awake) SleepItem(ref item);
            item.Active = false;
            item.OutOfViewTimer = 0f;
            if (item.Rend != null) item.Rend.enabled = false;
        }

        // =====================================================================================
        //  4. PIGEON FLOCK SIMULATION (PECKING, 16 m STARTLE, 9 Hz FLAP, 15..25 s CURVED FLIGHT)
        // =====================================================================================

        void StepPigeons(float dt, Vector3 camPos)
        {
            if (_flocks == null || _birds == null) return;

            // Check startle trigger per calm flock (any car within 16 m).
            for (int f = 0; f < _flocks.Length; f++)
            {
                ref FlockData flock = ref _flocks[f];
                if (flock.InFlight) continue;

                Vector3 spotCenter = _spots[flock.SpotIndex].Center;
                bool startled = false;
                Vector3 threatPos = spotCenter;

                for (int c = 0; c < _carCount; c++)
                {
                    if ((_cars[c].Pos - spotCenter).sqrMagnitude <= PigeonStartleDistSq)
                    {
                        startled = true;
                        threatPos = _cars[c].Pos;
                        break;
                    }
                }

                if (startled)
                    StartleFlock(f, threatPos);
            }

            // Update each bird without allocations.
            for (int i = 0; i < _birdCount; i++)
            {
                ref PigeonBird bird = ref _birds[i];
                ref FlockData flock = ref _flocks[bird.FlockIndex];

                if (bird.State == BirdState.Calm)
                {
                    PerchSpot spot = _spots[flock.SpotIndex];
                    // Cheap distance cull for pecking micro-animation when far from camera.
                    if ((spot.Center - camPos).sqrMagnitude > 110f * 110f)
                        continue;

                    UpdateCalmBird(ref bird, in spot, dt);
                }
                else if (bird.State == BirdState.Bursting)
                {
                    bird.Delay -= dt;
                    if (bird.Delay <= 0f)
                    {
                        bird.State = BirdState.Flying;
                        bird.FlightAge = 0f;
                        bird.PrevPos = bird.Root.position;
                    }
                    else
                    {
                        // Brief alert head-up before lifting off.
                        bird.Root.rotation = Quaternion.Euler(-12f, bird.YawDeg, 0f);
                    }
                }
                else // Flying
                {
                    UpdateFlyingBird(ref bird, dt);
                }
            }

            // Mark flock landed once every bird in that flock is back in Calm state.
            for (int f = 0; f < _flocks.Length; f++)
            {
                ref FlockData flock = ref _flocks[f];
                if (!flock.InFlight) continue;

                bool anyAirborne = false;
                int end = flock.FirstBird + flock.Count;
                for (int b = flock.FirstBird; b < end; b++)
                {
                    if (_birds[b].State != BirdState.Calm)
                    {
                        anyAirborne = true;
                        break;
                    }
                }

                if (!anyAirborne)
                {
                    flock.InFlight = false;
                    flock.SpotIndex = flock.TargetSpotIndex;
                }
            }
        }

        void StartleFlock(int flockIdx, Vector3 threatPos)
        {
            ref FlockData flock = ref _flocks[flockIdx];
            int oldSpotIdx = flock.SpotIndex;
            int nextSpotIdx = FindNextFreeSpot(oldSpotIdx);

            _spots[oldSpotIdx].OccupiedByFlock = -1;
            _spots[nextSpotIdx].OccupiedByFlock = flockIdx;
            flock.TargetSpotIndex = nextSpotIdx;
            flock.InFlight = true;

            PerchSpot fromSpot = _spots[oldSpotIdx];
            PerchSpot toSpot = _spots[nextSpotIdx];

            // Compute wide sweeping arc over the rooftops (away from car + high over buildings).
            Vector3 away = fromSpot.Center - threatPos;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = fromSpot.OutDir;
            away.Normalize();

            Vector3 span = toSpot.Center - fromSpot.Center;
            Vector3 flatSpan = new Vector3(span.x, 0f, span.z);
            float spanLen = Mathf.Max(20f, flatSpan.magnitude);
            Vector3 flatDir = flatSpan.sqrMagnitude > 1e-4f ? flatSpan.normalized : fromSpot.Along;
            Vector3 perp = Vector3.Cross(Vector3.up, flatDir);
            if (Vector3.Dot(perp, fromSpot.OutDir) < 0f) perp = -perp;

            float roofAlt = NextRange(14.5f, 21.0f);
            float swingOut = Mathf.Clamp(spanLen * 0.34f, 24f, 54f);
            float baseDuration = NextRange(15.0f, 24.0f);

            Vector3 midP1 = fromSpot.Center + away * 16f + perp * (swingOut * 0.85f) + Vector3.up * roofAlt;
            Vector3 midP2 = Vector3.Lerp(fromSpot.Center, toSpot.Center, 0.68f) + perp * swingOut + Vector3.up * (roofAlt + 3.5f);

            int end = flock.FirstBird + flock.Count;
            for (int b = flock.FirstBird; b < end; b++)
            {
                int order = b - flock.FirstBird;
                ref PigeonBird bird = ref _birds[b];
                Vector3 landOff = SamplePerchOffset(toSpot, order, flock.Count);

                // Loose natural flock spread in the air so birds do not fly on one rail.
                Vector3 airJitter1 = new Vector3(NextRange(-4.5f, 4.5f), NextRange(-2.0f, 3.0f), NextRange(-4.5f, 4.5f));
                Vector3 airJitter2 = new Vector3(NextRange(-5.0f, 5.0f), NextRange(-2.2f, 2.8f), NextRange(-5.0f, 5.0f));

                bird.State = BirdState.Bursting;
                bird.Delay = order * 0.048f + NextRange(0f, 0.06f);
                bird.FlightAge = 0f;
                bird.FlightDuration = Mathf.Clamp(baseDuration + NextRange(-0.9f, 1.1f), 15.0f, 25.0f);
                bird.P0 = bird.Root.position;
                bird.P1 = midP1 + airJitter1;
                bird.P2 = midP2 + airJitter2;
                bird.P3 = toSpot.Center + landOff;
                bird.LocalOffset = landOff;
                bird.StepTarget = landOff;
                bird.PrevPos = bird.P0;
            }
        }

        int FindNextFreeSpot(int currentSpot)
        {
            int count = _spots.Length;
            for (int step = 1; step <= count; step++)
            {
                int cand = (currentSpot + step) % count;
                if (_spots[cand].OccupiedByFlock < 0)
                    return cand;
            }
            return (currentSpot + 1) % count;
        }

        void UpdateCalmBird(ref PigeonBird bird, in PerchSpot spot, float dt)
        {
            // Periodic short waddling steps around the perch.
            if (bird.Stepping)
            {
                Vector3 toTarget = bird.StepTarget - bird.LocalOffset;
                float dist = toTarget.magnitude;
                float stepSpd = 0.55f;
                if (dist <= stepSpd * dt + 0.01f)
                {
                    bird.LocalOffset = bird.StepTarget;
                    bird.Stepping = false;
                    bird.StepTimer = NextRange(1.2f, 4.2f);
                }
                else
                {
                    Vector3 dir = toTarget / dist;
                    bird.LocalOffset += dir * (stepSpd * dt);
                    float wantYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                    bird.YawDeg = Mathf.MoveTowardsAngle(bird.YawDeg, wantYaw, 260f * dt);
                }
            }
            else
            {
                bird.StepTimer -= dt;
                if (bird.StepTimer <= 0f)
                {
                    bird.StepTarget = spot.IsWall
                        ? bird.LocalOffset + spot.Along * NextRange(-0.55f, 0.55f)
                        : SamplePerchOffset(spot, (int)(Next01() * 10f), 10);
                    // Clamp wall walkers to +-3 m of wall spot center so they stay atop the capstone.
                    if (spot.IsWall)
                    {
                        float alongProj = Mathf.Clamp(Vector3.Dot(bird.StepTarget, spot.Along), -2.9f, 2.9f);
                        bird.StepTarget = spot.Along * alongProj + spot.OutDir * NextRange(-0.10f, 0.10f);
                    }
                    bird.Stepping = true;
                }
            }

            // Periodic pecking dip while calm.
            float pitchDeg = 0f;
            if (bird.PeckDuration > 0f)
            {
                bird.PeckDuration -= dt;
                float p = Mathf.Clamp01(bird.PeckDuration / 0.28f);
                pitchDeg = Mathf.Sin(p * Mathf.PI) * 38f;
            }
            else
            {
                bird.PeckTimer -= dt;
                if (bird.PeckTimer <= 0f)
                {
                    bird.PeckDuration = 0.28f;
                    bird.PeckTimer = NextRange(0.45f, 3.2f);
                }
            }

            float hopY = bird.Stepping ? Mathf.Abs(Mathf.Sin(Time.time * 14f + bird.FlapPhase)) * 0.025f : 0f;
            bird.Root.position = spot.Center + bird.LocalOffset + Vector3.up * hopY;
            bird.Root.rotation = Quaternion.Euler(pitchDeg, bird.YawDeg, 0f);
        }

        void UpdateFlyingBird(ref PigeonBird bird, float dt)
        {
            bird.FlightAge += dt;
            float u = Mathf.Clamp01(bird.FlightAge / Mathf.Max(1f, bird.FlightDuration));

            // Smooth burst climb + steady cruise + gentle landing flare.
            float s = u < 0.12f
                ? Mathf.Lerp(0f, 0.18f, Mathf.SmoothStep(0f, 1f, u / 0.12f))
                : (u > 0.86f
                    ? Mathf.Lerp(0.90f, 1.0f, Mathf.SmoothStep(0f, 1f, (u - 0.86f) / 0.14f))
                    : Mathf.Lerp(0.18f, 0.90f, (u - 0.12f) / 0.74f));

            Vector3 pos = EvalCubicBezier(bird.P0, bird.P1, bird.P2, bird.P3, s);
            // Add subtle soaring circle undulation during mid-flight so the wide curve feels alive.
            float midEnv = Mathf.Sin(u * Mathf.PI);
            float loopAng = u * Mathf.PI * 2f + bird.GlideBias * 1.4f;
            pos.x += Mathf.Cos(loopAng) * (5.5f * midEnv);
            pos.z += Mathf.Sin(loopAng) * (5.5f * midEnv);
            pos.y += Mathf.Sin(loopAng * 2f) * (1.4f * midEnv);

            Vector3 vel = (pos - bird.PrevPos) / Mathf.Max(0.001f, dt);
            bird.PrevPos = pos;

            if (u >= 1f)
            {
                bird.State = BirdState.Calm;
                bird.Root.position = bird.P3;
                bird.Root.rotation = Quaternion.Euler(0f, bird.YawDeg, 0f);
                FoldWings(bird.WingL, bird.WingR);
                return;
            }

            bird.Root.position = pos;
            if (vel.sqrMagnitude > 0.04f)
            {
                Vector3 fwd = vel.normalized;
                bird.YawDeg = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
                // Gentle natural banking into turns.
                float bank = Mathf.Clamp(Mathf.Sin(loopAng) * 26f * midEnv, -32f, 32f);
                Quaternion look = Quaternion.LookRotation(fwd, Vector3.up);
                bird.Root.rotation = look * Quaternion.Euler(0f, 0f, bank);
            }

            // Fast 9 Hz flapping during takeoff/landing and rhythmic bursts + brief glides in cruise.
            bool gliding = u > 0.24f && u < 0.78f && Mathf.Sin(bird.FlightAge * 2.1f + bird.GlideBias * 6.28f) > 0.62f;
            float flapDeg;
            if (gliding)
            {
                flapDeg = 10f;
            }
            else
            {
                bird.FlapPhase += dt * PigeonFlapHz * Mathf.PI * 2f;
                flapDeg = Mathf.Sin(bird.FlapPhase) * 52f + 4f;
            }

            float sweepPitch = gliding ? -4f : (Mathf.Cos(bird.FlapPhase) * 14f);
            bird.WingL.localRotation = Quaternion.Euler(sweepPitch, 0f,  flapDeg);
            bird.WingR.localRotation = Quaternion.Euler(sweepPitch, 0f, -flapDeg);
        }

        static Vector3 EvalCubicBezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float it = 1f - t;
            float it2 = it * it;
            float t2 = t * t;
            return (it2 * it) * p0
                 + (3f * it2 * t) * p1
                 + (3f * it * t2) * p2
                 + (t2 * t) * p3;
        }

        // =====================================================================================
        //  5. HIT FEEDBACK (DUST PUFF, SOFT WOODEN KNOCK, TINY CRATE CAMERA KICK)
        // =====================================================================================

        void BuildHitDustEmitter()
        {
            if (_hitDustSizeCurve == null)
            {
                _hitDustSizeCurve = new AnimationCurve(
                    new Keyframe(0f, 0.35f, 1.8f, 1.8f),
                    new Keyframe(0.5f, 0.92f, 0.5f, 0.5f),
                    new Keyframe(1f, 1.15f, 0.1f, 0.1f));

                _hitDustAlphaGrad = new Gradient();
                _hitDustAlphaGrad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[]
                    {
                        new GradientAlphaKey(0.0f, 0f),
                        new GradientAlphaKey(1.0f, 0.12f),
                        new GradientAlphaKey(0.65f, 0.52f),
                        new GradientAlphaKey(0.0f, 1f)
                    });
            }

            var go = new GameObject("RealStreetHitDust");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.duration = 2f;
            main.startLifetime = 0.9f;
            main.startSpeed = 0f;
            main.startSize = 0.9f;
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            main.maxParticles = 32;

            var em = ps.emission;
            em.enabled = false;
            var sh = ps.shape;
            sh.enabled = false;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, _hitDustSizeCurve);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(_hitDustAlphaGrad);

            var drag = ps.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.drag = 2.4f;
            drag.multiplyDragByParticleSize = false;
            drag.multiplyDragByParticleVelocity = false;

            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Grid;
            sheet.numTilesX = 4;
            sheet.numTilesY = 4;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 15.99f / 16f);

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = MatFactory.TransparentSurface(
                FXTextures.RealDustSheet, Color.white, false, false, 0, 1.4f, 3.0f);
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            rend.maxParticleSize = 0.24f;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;

            ps.Play();
            _hitDustPS = ps;
        }

        void EmitHitDust(Vector3 pos, Vector3 inheritVel, int count)
        {
            if (_hitDustPS == null || _dustBurstCooldown > 0f) return;
            _dustBurstCooldown = 0.04f;

            Light sun = RenderSettings.sun;
            Color sunCol = sun != null ? sun.color : new Color(1.00f, 0.93f, 0.79f);
            Color dustCol = new Color(0.78f * sunCol.r, 0.68f * sunCol.g, 0.53f * sunCol.b, 0.16f);

            for (int k = 0; k < count; k++)
            {
                var ep = new ParticleSystem.EmitParams();
                ep.position = pos + new Vector3(NextRange(-0.22f, 0.22f), NextRange(0.05f, 0.25f), NextRange(-0.22f, 0.22f));
                ep.velocity = inheritVel + new Vector3(NextRange(-1.4f, 1.4f), NextRange(0.35f, 1.15f), NextRange(-1.4f, 1.4f));
                ep.startSize = NextRange(0.65f, 1.25f);
                ep.startLifetime = NextRange(0.65f, 1.15f);
                ep.startColor = dustCol;
                ep.rotation = NextRange(-18f, 18f);
                ep.angularVelocity = NextRange(-14f, 14f);
                _hitDustPS.Emit(ep, 1);
            }
        }

        void PlayHitAudio(Vector3 pos, SfxId id, float volume, float pitch)
        {
            if (_audioCooldown > 0f) return;
            _audioCooldown = 0.085f;
            AudioManager.Play(id, pos, volume, pitch);
        }

        static void KickCamera(float amount)
        {
            if (FinishReplay.ReducedEffects) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            var follow = cam.GetComponent<CameraFollow>();
            if (follow != null) follow.Shake(amount);
        }

        // =====================================================================================
        //  6. HELPERS (ROAD SEARCH & DETERMINISTIC PRNG)
        // =====================================================================================

        int FindWaypointAtDistance(float[] cumDist, float dist)
        {
            int n = cumDist.Length;
            int lo = 0;
            int hi = n - 1;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (cumDist[mid] < dist) lo = mid + 1;
                else hi = mid;
            }
            return lo;
        }

        int FindLocalWaypoint(Vector3 pos, int hint)
        {
            int n = _roadCount;
            int best = ((hint % n) + n) % n;
            float bestSq = float.MaxValue;
            for (int k = -4; k <= 4; k++)
            {
                int idx = (best + k + n) % n;
                Vector3 c = _roadCenters[idx];
                float dx = pos.x - c.x;
                float dz = pos.z - c.z;
                float sq = dx * dx + dz * dz;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    best = idx;
                }
            }
            return best;
        }

        float Next01()
        {
            uint x = _rngState;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _rngState = x;
            return (x & 0x00FFFFFFu) * (1f / 16777216f);
        }

        float NextRange(float min, float max)
        {
            return min + Next01() * (max - min);
        }

        // =====================================================================================
        //  7. SHARED PROCEDURAL MESHES (BAKED WITH SceneryMeshBuilder.BakeSurfaces = true)
        // =====================================================================================

        static void EnsureMeshes()
        {
            if (_meshOrange != null) return;

            bool prevBake = SceneryMeshBuilder.BakeSurfaces;
            SceneryMeshBuilder.BakeSurfaces = true;
            try
            {
                _meshOrange = BuildOrangeMesh();
                _meshMelon = BuildMelonMesh();
                _meshCrate = BuildFruitCrateMesh();
                _meshFruitBasket = BuildFruitBasketMesh();
                _meshEmptyBasket = BuildEmptyBasketMesh();
                _meshSack = BuildSmallSackMesh();
                _meshStool = BuildFoldingStoolMesh();
                _meshBrassPot = BuildBrassPotMesh();
                _meshCardboardBox = BuildCardboardBoxMesh();
                _meshPlank = BuildThinPlankMesh();
                _meshPigeonBody = BuildPigeonBodyMesh();
                _meshPigeonWingL = BuildPigeonWingMesh(-1f);
                _meshPigeonWingR = BuildPigeonWingMesh( 1f);
            }
            finally
            {
                SceneryMeshBuilder.BakeSurfaces = prevBake;
            }
        }

        /// <summary>Smooth 80-triangle citrus orange (lon=10, lat=5 => exactly 80 tris).</summary>
        static Mesh BuildOrangeMesh()
        {
            var b = new SceneryMeshBuilder();
            b.Surface = RealLook.None;
            AddUvSphere(b, Vector3.zero, new Vector3(0.105f, 0.098f, 0.105f), 10, 5,
                new Color(0.95f, 0.50f, 0.07f),
                new Color(0.76f, 0.34f, 0.04f),
                new Color(0.32f, 0.44f, 0.14f), // tiny green calyx dot at top pole
                striped: false);
            return b.ToMesh("RS_Orange");
        }

        /// <summary>Smooth 80-triangle striped Baghdadi watermelon.</summary>
        static Mesh BuildMelonMesh()
        {
            var b = new SceneryMeshBuilder();
            b.Surface = RealLook.None;
            AddUvSphere(b, Vector3.zero, new Vector3(0.165f, 0.145f, 0.225f), 10, 5,
                new Color(0.20f, 0.44f, 0.17f),
                new Color(0.12f, 0.30f, 0.11f),
                new Color(0.46f, 0.64f, 0.26f),
                striped: true);
            return b.ToMesh("RS_Melon");
        }

        /// <summary>Slatted wooden market crate brimming with smooth oranges.</summary>
        static Mesh BuildFruitCrateMesh()
        {
            var b = new SceneryMeshBuilder();
            Color wood = new Color(0.64f, 0.48f, 0.30f);
            Color woodDark = new Color(0.42f, 0.30f, 0.18f);
            Color woodTop = new Color(0.72f, 0.56f, 0.36f);

            const float hx = 0.33f;
            const float hz = 0.24f;
            const float y0 = -0.24f;
            const float y1 = 0.12f;

            // Base & slatted sides with Planks photo surface.
            b.Surface = RealLook.Planks;
            b.SurfaceTint = 0.60f;
            b.SurfaceTurn = false;
            b.SurfaceShade = 0.12f;
            AddBox(b, -hx, hx, y0, y0 + 0.04f, -hz, hz, woodDark, wood, woodDark);

            // Two horizontal wooden slats around all 4 sides (with small realistic gap between slats).
            for (int row = 0; row < 2; row++)
            {
                float sy0 = y0 + 0.045f + row * 0.165f;
                float sy1 = sy0 + 0.135f;
                b.SurfaceShade = row == 0 ? 0.18f : 0.04f;
                AddBox(b, -hx, hx, sy0, sy1,  hz - 0.025f,  hz, woodDark, wood, woodTop);
                AddBox(b, -hx, hx, sy0, sy1, -hz, -hz + 0.025f, woodDark, wood, woodTop);
                AddBox(b,  hx - 0.025f,  hx, sy0, sy1, -hz, hz, woodDark, wood, woodTop);
                AddBox(b, -hx, -hx + 0.025f, sy0, sy1, -hz, hz, woodDark, wood, woodTop);
            }

            // 4 vertical corner posts.
            b.SurfaceTurn = true;
            b.SurfaceShade = 0.16f;
            float p = 0.055f;
            AddBox(b, -hx, -hx + p, y0, y1, -hz, -hz + p, woodDark, wood, woodTop);
            AddBox(b,  hx - p,  hx, y0, y1, -hz, -hz + p, woodDark, wood, woodTop);
            AddBox(b, -hx, -hx + p, y0, y1,  hz - p,  hz, woodDark, wood, woodTop);
            AddBox(b,  hx - p,  hx, y0, y1,  hz - p,  hz, woodDark, wood, woodTop);

            // Oranges nestled inside the open crate.
            b.Surface = RealLook.None;
            b.SurfaceTurn = false;
            b.SurfaceShade = 0f;
            Color oMid = new Color(0.95f, 0.50f, 0.08f);
            Color oBot = new Color(0.72f, 0.30f, 0.04f);
            Color oTop = new Color(1.00f, 0.66f, 0.20f);
            Vector3[] slots =
            {
                new Vector3(-0.15f, 0.07f, -0.07f),
                new Vector3( 0.02f, 0.08f, -0.08f),
                new Vector3( 0.17f, 0.07f, -0.04f),
                new Vector3(-0.10f, 0.08f,  0.09f),
                new Vector3( 0.10f, 0.09f,  0.08f),
                new Vector3( 0.00f, 0.17f,  0.00f)
            };
            for (int k = 0; k < slots.Length; k++)
                AddUvSphere(b, slots[k], new Vector3(0.095f, 0.088f, 0.095f), 8, 4, oMid, oBot, oTop, false);

            return b.ToMesh("RS_FruitCrate");
        }

        /// <summary>Open-topped woven basket overflowing with oranges.</summary>
        static Mesh BuildFruitBasketMesh()
        {
            var b = new SceneryMeshBuilder();
            AddWovenBasketBody(b, -0.22f, 0.08f, 0.19f, 0.28f);

            b.Surface = RealLook.None;
            b.SurfaceShade = 0f;
            Color oMid = new Color(0.95f, 0.49f, 0.07f);
            Color oBot = new Color(0.72f, 0.30f, 0.04f);
            Color oTop = new Color(1.00f, 0.64f, 0.18f);
            for (int k = 0; k < 5; k++)
            {
                float a = k * (Mathf.PI * 2f / 5f);
                Vector3 c = new Vector3(Mathf.Cos(a) * 0.11f, 0.06f, Mathf.Sin(a) * 0.11f);
                AddUvSphere(b, c, new Vector3(0.092f, 0.085f, 0.092f), 8, 4, oMid, oBot, oTop, false);
            }
            AddUvSphere(b, new Vector3(0f, 0.14f, 0f), new Vector3(0.098f, 0.090f, 0.098f), 8, 4, oMid, oBot, oTop, false);
            return b.ToMesh("RS_FruitBasket");
        }

        /// <summary>Empty open-topped woven reed basket with shaded hollow interior.</summary>
        static Mesh BuildEmptyBasketMesh()
        {
            var b = new SceneryMeshBuilder();
            AddWovenBasketBody(b, -0.20f, 0.08f, 0.18f, 0.26f);
            return b.ToMesh("RS_EmptyBasket");
        }

        static void AddWovenBasketBody(SceneryMeshBuilder b, float yBot, float yTop, float rBot, float rTop)
        {
            b.Surface = RealLook.PalmBark;
            b.SurfaceTint = 0.48f;
            b.SurfaceTurn = false;

            Color reed = new Color(0.74f, 0.58f, 0.36f);
            Color reedDark = new Color(0.46f, 0.34f, 0.20f);
            Color rimCol = new Color(0.82f, 0.66f, 0.42f);

            const int segs = 10;
            float rInnerTop = rTop - 0.032f;
            float rInnerBot = rBot - 0.025f;

            for (int j = 0; j < segs; j++)
            {
                float a0 = (j / (float)segs) * Mathf.PI * 2f;
                float a1 = ((j + 1) / (float)segs) * Mathf.PI * 2f;
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);

                Vector3 ob0 = new Vector3(c0 * rBot, yBot, s0 * rBot);
                Vector3 ob1 = new Vector3(c1 * rBot, yBot, s1 * rBot);
                Vector3 ot0 = new Vector3(c0 * rTop, yTop, s0 * rTop);
                Vector3 ot1 = new Vector3(c1 * rTop, yTop, s1 * rTop);
                Vector3 it0 = new Vector3(c0 * rInnerTop, yTop, s0 * rInnerTop);
                Vector3 it1 = new Vector3(c1 * rInnerTop, yTop, s1 * rInnerTop);
                Vector3 ib0 = new Vector3(c0 * rInnerBot, yBot + 0.03f, s0 * rInnerBot);
                Vector3 ib1 = new Vector3(c1 * rInnerBot, yBot + 0.03f, s1 * rInnerBot);

                // Outer wall (+radial outward)
                b.SurfaceShade = 0.08f;
                b.AddFlatQuad(ob0, ot0, ot1, ob1, reedDark, reed, reed, reedDark);
                // Top lip (+Y upward)
                b.SurfaceShade = 0f;
                b.AddFlatQuad(it0, it1, ot1, ot0, rimCol, rimCol, rimCol, rimCol);
                // Inner shaded hollow wall (-radial inward)
                b.SurfaceShade = 0.48f;
                b.AddFlatQuad(it0, ib0, ib1, it1, reed, reedDark, reedDark, reed);
                // Inner base (+Y) & outer bottom (-Y)
                b.AddFlatTriangle(new Vector3(0f, yBot + 0.03f, 0f), ib1, ib0, reedDark, reedDark, reedDark);
                b.SurfaceShade = 0.35f;
                b.AddFlatTriangle(new Vector3(0f, yBot, 0f), ob0, ob1, reedDark, reedDark, reedDark);
            }
        }

        /// <summary>Small tied burlap grain/spice sack.</summary>
        static Mesh BuildSmallSackMesh()
        {
            var b = new SceneryMeshBuilder();
            b.Surface = RealLook.Linen;
            b.SurfaceTint = 0.50f;
            b.SurfaceShade = 0.08f;

            Color burlap = new Color(0.74f, 0.62f, 0.44f);
            Color burlapDark = new Color(0.50f, 0.40f, 0.27f);
            Color tieCol = new Color(0.38f, 0.26f, 0.14f);

            float[] ys = { -0.22f, -0.15f, -0.02f, 0.11f, 0.18f, 0.25f };
            float[] rx = {  0.14f,  0.24f,  0.26f, 0.19f, 0.09f, 0.13f };
            float[] rz = {  0.12f,  0.20f,  0.22f, 0.16f, 0.08f, 0.11f };
            Color[] cs = { burlapDark, burlapDark, burlap, burlap, tieCol, burlap };
            AddLathe(b, ys, rx, rz, cs, 10, capBot: true, capTop: true);

            return b.ToMesh("RS_SmallSack");
        }

        /// <summary>Low wooden folding Baghdadi stool with linen/woven seat.</summary>
        static Mesh BuildFoldingStoolMesh()
        {
            var b = new SceneryMeshBuilder();
            Color wood = new Color(0.50f, 0.33f, 0.19f);
            Color woodDark = new Color(0.30f, 0.18f, 0.10f);
            Color seat = new Color(0.84f, 0.75f, 0.56f);

            b.Surface = RealLook.Planks;
            b.SurfaceTint = 0.55f;
            b.SurfaceTurn = true;
            b.SurfaceShade = 0.12f;

            // Crossed X legs on left and right sides.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.18f;
                AddBeam(b, new Vector3(x, -0.22f, -0.16f), new Vector3(x, 0.17f,  0.16f), 0.024f, woodDark, wood);
                AddBeam(b, new Vector3(x, -0.22f,  0.16f), new Vector3(x, 0.17f, -0.16f), 0.024f, woodDark, wood);
            }
            // Horizontal rails connecting the two X frames.
            b.SurfaceTurn = false;
            AddBeam(b, new Vector3(-0.20f,  0.16f, -0.16f), new Vector3(0.20f,  0.16f, -0.16f), 0.024f, woodDark, wood);
            AddBeam(b, new Vector3(-0.20f,  0.16f,  0.16f), new Vector3(0.20f,  0.16f,  0.16f), 0.024f, woodDark, wood);
            AddBeam(b, new Vector3(-0.19f, -0.04f,  0.00f), new Vector3(0.19f, -0.04f,  0.00f), 0.020f, woodDark, wood);

            // Woven cloth/reed seat across top.
            b.Surface = RealLook.Linen;
            b.SurfaceTint = 0.45f;
            b.SurfaceShade = 0f;
            AddBox(b, -0.19f, 0.19f, 0.165f, 0.21f, -0.17f, 0.17f, Palette.Darker(seat, 0.18f), seat, seat);

            return b.ToMesh("RS_FoldingStool");
        }

        /// <summary>Rounded Baghdadi brass pot/vessel.</summary>
        static Mesh BuildBrassPotMesh()
        {
            var b = new SceneryMeshBuilder();
            b.Surface = RealLook.RustMetal;
            b.SurfaceTint = 0.30f;
            b.SurfaceShade = 0.04f;

            Color brassSun = new Color(0.90f, 0.70f, 0.26f);
            Color brassMid = new Color(0.76f, 0.56f, 0.18f);
            Color brassDk  = new Color(0.46f, 0.32f, 0.10f);

            float[] ys = { -0.16f, -0.10f, -0.01f, 0.09f, 0.15f, 0.20f };
            float[] rs = {  0.10f,  0.17f,  0.18f, 0.12f, 0.085f, 0.125f };
            Color[] cs = { brassDk, brassMid, brassSun, brassMid, brassDk, brassSun };
            AddLathe(b, ys, rs, rs, cs, 10, capBot: true, capTop: true);

            return b.ToMesh("RS_BrassPot");
        }

        /// <summary>Plain kraft cardboard-coloured market box with no print or labels.</summary>
        static Mesh BuildCardboardBoxMesh()
        {
            var b = new SceneryMeshBuilder();
            b.Surface = RealLook.Plaster;
            b.SurfaceTint = 0.18f;

            Color kraft = new Color(0.66f, 0.51f, 0.34f);
            Color kraftDark = new Color(0.48f, 0.36f, 0.23f);
            Color kraftTop = new Color(0.72f, 0.57f, 0.39f);

            const float hx = 0.24f;
            const float hy = 0.18f;
            const float hz = 0.19f;
            b.SurfaceShade = 0.08f;
            AddBox(b, -hx, hx, -hy, hy, -hz, hz, kraftDark, kraft, kraftTop);

            // Two slightly raised plain unprinted flaps along the top seam.
            b.SurfaceShade = 0f;
            Vector3 fL0 = new Vector3(-hx, hy, -hz);
            Vector3 fL1 = new Vector3(-hx, hy,  hz);
            Vector3 fL2 = new Vector3(-0.02f, hy + 0.045f,  hz);
            Vector3 fL3 = new Vector3(-0.02f, hy + 0.045f, -hz);
            b.AddFlatQuad(fL0, fL1, fL2, fL3, kraftTop, kraftTop, kraft, kraft);
            b.AddFlatQuad(fL3, fL2, fL1, fL0, kraftDark, kraftDark, kraftDark, kraftDark);

            Vector3 fR0 = new Vector3(0.02f, hy + 0.035f, -hz);
            Vector3 fR1 = new Vector3(0.02f, hy + 0.035f,  hz);
            Vector3 fR2 = new Vector3(hx, hy,  hz);
            Vector3 fR3 = new Vector3(hx, hy, -hz);
            b.AddFlatQuad(fR0, fR1, fR2, fR3, kraft, kraft, kraftTop, kraftTop);
            b.AddFlatQuad(fR3, fR2, fR1, fR0, kraftDark, kraftDark, kraftDark, kraftDark);

            return b.ToMesh("RS_CardboardBox");
        }

        /// <summary>Thin weathered wooden plank (used both loose on the kerb and for shattered crates).</summary>
        static Mesh BuildThinPlankMesh()
        {
            var b = new SceneryMeshBuilder();
            b.Surface = RealLook.Planks;
            b.SurfaceTint = 0.65f;
            b.SurfaceTurn = false;
            b.SurfaceShade = 0.08f;

            Color wood = new Color(0.62f, 0.46f, 0.28f);
            Color woodDark = new Color(0.40f, 0.28f, 0.16f);
            Color woodTop = new Color(0.70f, 0.54f, 0.34f);

            AddBox(b, -0.34f, 0.34f, -0.018f, 0.018f, -0.068f, 0.068f, woodDark, wood, woodTop);
            return b.ToMesh("RS_ThinPlank");
        }

        /// <summary>Simple believable grey rock-pigeon body, head, beak and fanned tail.</summary>
        static Mesh BuildPigeonBodyMesh()
        {
            var b = new SceneryMeshBuilder();
            b.Surface = RealLook.None;

            Color doveLight = new Color(0.66f, 0.67f, 0.69f);
            Color doveMid   = new Color(0.52f, 0.54f, 0.57f);
            Color doveBelly = new Color(0.72f, 0.72f, 0.73f);
            Color neckSlate = new Color(0.28f, 0.31f, 0.34f);
            Color tailDark  = new Color(0.20f, 0.21f, 0.24f);
            Color beakCol   = new Color(0.38f, 0.35f, 0.32f);

            // Plump tapered torso oriented along +Z (breast forward, tail back).
            AddUvSphere(b, new Vector3(0f, 0.12f, 0.00f), new Vector3(0.072f, 0.068f, 0.118f), 8, 4,
                doveMid, doveBelly, doveLight, false);

            // Neck & iridescent slate collar + rounded head.
            AddUvSphere(b, new Vector3(0f, 0.185f, 0.085f), new Vector3(0.044f, 0.048f, 0.048f), 7, 3,
                neckSlate, doveMid, neckSlate, false);
            AddUvSphere(b, new Vector3(0f, 0.232f, 0.105f), new Vector3(0.036f, 0.036f, 0.042f), 7, 3,
                neckSlate, neckSlate, doveMid, false);

            // Short tapered beak pointing +Z (verified outward normals).
            Vector3 bkTip = new Vector3(0f, 0.224f, 0.172f);
            Vector3 bkTop = new Vector3(0f, 0.238f, 0.138f);
            Vector3 bkBot = new Vector3(0f, 0.214f, 0.138f);
            Vector3 bkL = new Vector3(-0.012f, 0.226f, 0.138f);
            Vector3 bkR = new Vector3( 0.012f, 0.226f, 0.138f);
            b.AddFlatTriangle(bkL, bkTip, bkTop, beakCol, beakCol, beakCol);
            b.AddFlatTriangle(bkTop, bkTip, bkR, beakCol, beakCol, beakCol);
            b.AddFlatTriangle(bkBot, bkTip, bkL, beakCol, beakCol, beakCol);
            b.AddFlatTriangle(bkR, bkTip, bkBot, beakCol, beakCol, beakCol);

            // Fanned tail feathers extending backward (-Z) with dark terminal band.
            Vector3 tL0 = new Vector3(-0.032f, 0.115f, -0.095f);
            Vector3 tR0 = new Vector3( 0.032f, 0.115f, -0.095f);
            Vector3 tL1 = new Vector3(-0.064f, 0.095f, -0.225f);
            Vector3 tR1 = new Vector3( 0.064f, 0.095f, -0.225f);
            b.AddFlatQuad(tL1, tL0, tR0, tR1, tailDark, doveMid, doveMid, tailDark);
            b.AddFlatQuad(tR1, tR0, tL0, tL1, tailDark, doveBelly, doveBelly, tailDark);

            return b.ToMesh("RS_PigeonBody");
        }

        /// <summary>Two-segment pigeon wing (inner coverts + swept outer primaries, pivoted at shoulder).</summary>
        static Mesh BuildPigeonWingMesh(float sideSign)
        {
            var b = new SceneryMeshBuilder();
            b.Surface = RealLook.None;

            Color covertLight = new Color(0.64f, 0.65f, 0.68f);
            Color wingBar     = new Color(0.24f, 0.25f, 0.28f);
            Color primaryDark = new Color(0.22f, 0.23f, 0.26f);
            Color underLight  = new Color(0.76f, 0.77f, 0.78f);

            // Segment 1 (inner wing: shoulder x=0 to wrist x=sideSign*0.14, slight dihedral up).
            Vector3 rLead  = new Vector3(0f, 0.00f,  0.060f);
            Vector3 rTrail = new Vector3(0f, -0.01f, -0.065f);
            Vector3 mLead  = new Vector3(sideSign * 0.145f, 0.022f,  0.052f);
            Vector3 mTrail = new Vector3(sideSign * 0.145f, 0.006f, -0.072f);

            // Segment 2 (outer primaries: wrist to pointed swept tip x=sideSign*0.30).
            Vector3 tLead  = new Vector3(sideSign * 0.305f, -0.008f, -0.015f);
            Vector3 tTrail = new Vector3(sideSign * 0.275f, -0.014f, -0.095f);

            if (sideSign > 0f)
            {
                // Top (+Y) & bottom (-Y) faces for right wing.
                b.AddFlatQuad(rTrail, rLead, mLead, mTrail, wingBar, covertLight, covertLight, wingBar);
                b.AddFlatQuad(mTrail, mLead, tLead, tTrail, primaryDark, wingBar, primaryDark, primaryDark);
                b.AddFlatQuad(mTrail, mLead, rLead, rTrail, underLight, underLight, underLight, underLight);
                b.AddFlatQuad(tTrail, tLead, mLead, mTrail, primaryDark, underLight, underLight, primaryDark);
            }
            else
            {
                // Top (+Y) & bottom (-Y) faces for left wing.
                b.AddFlatQuad(mTrail, mLead, rLead, rTrail, wingBar, covertLight, covertLight, wingBar);
                b.AddFlatQuad(tTrail, tLead, mLead, mTrail, primaryDark, primaryDark, wingBar, primaryDark);
                b.AddFlatQuad(rTrail, rLead, mLead, mTrail, underLight, underLight, underLight, underLight);
                b.AddFlatQuad(mTrail, mLead, tLead, tTrail, underLight, underLight, primaryDark, primaryDark);
            }

            return b.ToMesh(sideSign < 0f ? "RS_PigeonWingL" : "RS_PigeonWingR");
        }

        // ---- Low-level geometry builders (verified outward winding) ----

        static void AddUvSphere(SceneryMeshBuilder b, Vector3 center, Vector3 radii, int lon, int lat,
                                Color midCol, Color botCol, Color topCol, bool striped)
        {
            int ringVerts = (lat - 1) * lon;
            int totalVerts = 2 + ringVerts;
            var verts = new Vector3[totalVerts];
            var cols = new Color[totalVerts];

            int botIdx = 0;
            int topIdx = totalVerts - 1;
            verts[botIdx] = center + new Vector3(0f, -radii.y, 0f);
            cols[botIdx] = botCol;
            verts[topIdx] = center + new Vector3(0f, radii.y, 0f);
            cols[topIdx] = topCol;

            for (int r = 1; r < lat; r++)
            {
                float v = r / (float)lat;
                float phi = (v - 0.5f) * Mathf.PI;
                float cp = Mathf.Cos(phi);
                float sp = Mathf.Sin(phi);
                int rowStart = 1 + (r - 1) * lon;

                for (int j = 0; j < lon; j++)
                {
                    float theta = (j / (float)lon) * Mathf.PI * 2f;
                    float ct = Mathf.Cos(theta);
                    float st = Mathf.Sin(theta);
                    verts[rowStart + j] = center + new Vector3(cp * ct * radii.x, sp * radii.y, cp * st * radii.z);

                    if (striped)
                    {
                        cols[rowStart + j] = (j & 1) == 0 ? midCol : topCol;
                    }
                    else
                    {
                        cols[rowStart + j] = Color.Lerp(botCol, midCol, Mathf.Clamp01(v * 1.25f));
                    }
                }
            }

            int triCount = lon * 2 + (lat - 2) * lon * 2;
            var tris = new int[triCount * 3];
            int t = 0;

            // Bottom cap (outward normal -Y)
            for (int j = 0; j < lon; j++)
            {
                int jNext = (j + 1) % lon;
                tris[t++] = botIdx;
                tris[t++] = 1 + j;
                tris[t++] = 1 + jNext;
            }

            // Middle latitude bands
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

                    tris[t++] = p00; tris[t++] = p10; tris[t++] = p11;
                    tris[t++] = p00; tris[t++] = p11; tris[t++] = p01;
                }
            }

            // Top cap (outward normal +Y)
            int lastRow = 1 + (lat - 2) * lon;
            for (int j = 0; j < lon; j++)
            {
                int jNext = (j + 1) % lon;
                tris[t++] = topIdx;
                tris[t++] = lastRow + jNext;
                tris[t++] = lastRow + j;
            }

            b.AddSmoothIndexed(verts, cols, tris);
        }

        static void AddLathe(SceneryMeshBuilder b, float[] ys, float[] rx, float[] rz, Color[] cs,
                             int segs, bool capBot, bool capTop)
        {
            int rings = ys.Length;
            int totalVerts = rings * segs + (capBot ? 1 : 0) + (capTop ? 1 : 0);
            var verts = new Vector3[totalVerts];
            var cols = new Color[totalVerts];

            for (int r = 0; r < rings; r++)
            {
                for (int j = 0; j < segs; j++)
                {
                    float a = (j / (float)segs) * Mathf.PI * 2f;
                    verts[r * segs + j] = new Vector3(Mathf.Cos(a) * rx[r], ys[r], Mathf.Sin(a) * rz[r]);
                    cols[r * segs + j] = cs[r];
                }
            }

            int botIdx = rings * segs;
            int topIdx = botIdx + (capBot ? 1 : 0);
            if (capBot)
            {
                verts[botIdx] = new Vector3(0f, ys[0], 0f);
                cols[botIdx] = cs[0];
            }
            if (capTop)
            {
                verts[topIdx] = new Vector3(0f, ys[rings - 1], 0f);
                cols[topIdx] = cs[rings - 1];
            }

            int triCount = (rings - 1) * segs * 2 + (capBot ? segs : 0) + (capTop ? segs : 0);
            var tris = new int[triCount * 3];
            int t = 0;

            for (int r = 0; r < rings - 1; r++)
            {
                int r0 = r * segs;
                int r1 = r0 + segs;
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    tris[t++] = r0 + j; tris[t++] = r1 + j; tris[t++] = r1 + jNext;
                    tris[t++] = r0 + j; tris[t++] = r1 + jNext; tris[t++] = r0 + jNext;
                }
            }

            if (capBot)
            {
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    tris[t++] = botIdx;
                    tris[t++] = j;
                    tris[t++] = jNext;
                }
            }

            if (capTop)
            {
                int lastRow = (rings - 1) * segs;
                for (int j = 0; j < segs; j++)
                {
                    int jNext = (j + 1) % segs;
                    tris[t++] = topIdx;
                    tris[t++] = lastRow + jNext;
                    tris[t++] = lastRow + j;
                }
            }

            b.AddSmoothIndexed(verts, cols, tris);
        }

        static void AddBox(SceneryMeshBuilder b,
                           float minX, float maxX, float minY, float maxY, float minZ, float maxZ,
                           Color sideBot, Color sideTop, Color topCol)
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
            b.AddFlatQuad(p100, p101, p001, p000, sideBot, sideBot, sideBot, sideBot);
            b.AddFlatQuad(p100, p110, p111, p101, sideBot, sideTop, sideTop, sideBot);
            b.AddFlatQuad(p001, p011, p010, p000, sideBot, sideTop, sideTop, sideBot);
            b.AddFlatQuad(p101, p111, p011, p001, sideBot, sideTop, sideTop, sideBot);
            b.AddFlatQuad(p000, p010, p110, p100, sideBot, sideTop, sideTop, sideBot);
        }

        static void AddBeam(SceneryMeshBuilder b, Vector3 a, Vector3 end, float halfThick, Color colDark, Color colLight)
        {
            Vector3 fwd = end - a;
            if (fwd.sqrMagnitude < 1e-8f) return;
            fwd.Normalize();
            Vector3 upHint = Mathf.Abs(fwd.y) < 0.92f ? Vector3.up : Vector3.right;
            Vector3 r = Vector3.Cross(upHint, fwd).normalized * halfThick;
            Vector3 u = Vector3.Cross(fwd, r).normalized * halfThick;

            Vector3 a00 = a - r - u, a10 = a + r - u, a11 = a + r + u, a01 = a - r + u;
            Vector3 b00 = end - r - u, b10 = end + r - u, b11 = end + r + u, b01 = end - r + u;

            b.AddFlatQuad(a01, b01, b11, a11, colLight, colLight, colLight, colLight);
            b.AddFlatQuad(a10, b10, b00, a00, colDark, colDark, colDark, colDark);
            b.AddFlatQuad(a10, a11, b11, b10, colDark, colLight, colLight, colDark);
            b.AddFlatQuad(b00, b01, a01, a00, colDark, colLight, colLight, colDark);
            b.AddFlatQuad(b10, b11, b01, b00, colDark, colLight, colLight, colDark);
            b.AddFlatQuad(a00, a01, a11, a10, colDark, colLight, colLight, colDark);
        }
    }
}
