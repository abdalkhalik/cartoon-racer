using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// All the sizzle attached to a car: exhaust puffs, boost flames, drift sparks, the shield
    /// bubble, giant mode, the frozen block of ice, and the looping engine tone.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class CarStatusFX : MonoBehaviour
    {
        // At a wall the camera comes close behind the vehicle. What surrounds the vehicle (shield, frost, magnet)
        // stays whole there and fades only where it would touch the lens.
        const float FadeNear = 0.8f, FadeFar = 2.0f;

        CarController _car;
        ParticleSystem _exhaustL, _exhaustR, _flamesL, _flamesR, _sparksL, _sparksR;
        Transform _shieldBubble;
        Transform _shieldHexShell;
        MeshRenderer _shieldHexRend;
        Transform _shieldRimQuad;
        MeshRenderer _shieldRimRend;
        Transform _shieldRippleRing;
        MeshRenderer _shieldRippleRend;
        float _shieldRippleTimer;

        Transform _iceBlock;
        MeshRenderer _iceGlassRend;
        MeshRenderer _iceShimmerRend;
        ParticleSystem _frostSparkles;
        bool _wasFrozen;

        Transform _magnetRoot;
        Transform _magnetBody;
        Transform[] _magnetArcs;
        MeshRenderer[] _magnetArcRends;
        float _magnetPhase;
        float _magnetPopT = 1f;
        bool _wasMagnet;

        bool _wasGiant;
        float _giantPopT = 1f;
        float _giantAirTime;
        float _giantThudCooldown;
        bool _giantStompPending;
        float _giantStompDelay;

        GameObject[] _ghostOutlineObjs;
        MeshRenderer[] _ghostOutlineRends;
        bool _ghostOutlinesBuilt;
        float _ghostPhase;
        float _afterimageTimer;

        AudioSource _engine;
        Vector3 _baseScale = Vector3.one;
        float _shieldPhase;
        LookTier _builtTier;
        float _exhaustBaseRate;
        float _sparksBaseRate;
        bool _aiFar;
        float _prevForwardSpeed;
        float _smoothedAccel;
        bool _hasPrevSpeed;

        const float AiLodDistSq = 60f * 60f;
        const float ShieldRippleDuration = 0.45f;

        static AudioClip _engineClip;

        void Awake()
        {
            _car = GetComponent<CarController>();
            _baseScale = transform.localScale;
        }

        void Start()
        {
            var visualRoot = _car.Visual != null ? _car.Visual.transform : transform;
            BuildCarParticles(visualRoot);
            BuildStatusVisuals(visualRoot);

            if (GetComponent<WheelFX>() == null)
                gameObject.AddComponent<WheelFX>();

            SetupEngineAudio();

            _car.OnLanded += HandleLanded;
            _car.OnCrash += HandleCrash;
            _car.OnShieldAbsorb += HandleShieldAbsorb;
        }

        void OnDestroy()
        {
            if (_car != null)
            {
                _car.OnLanded -= HandleLanded;
                _car.OnCrash -= HandleCrash;
                _car.OnShieldAbsorb -= HandleShieldAbsorb;
            }
        }

        void BuildStatusVisuals(Transform visualRoot)
        {
            if (_builtTier == LookTier.Classic)
            {
                // Classic shield bubble.
                var bubble = Build.Part("ShieldBubble", PrimitiveType.Sphere, visualRoot,
                    new Vector3(0f, 1.1f, 0f), new Vector3(4.4f, 3.2f, 5.6f),
                    MatFactory.Glass(Palette.Shield, 0.28f));
                _shieldBubble = bubble.transform;
                _shieldBubble.gameObject.SetActive(false);

                // Classic frozen block.
                var ice = Build.Part("IceBlock", PrimitiveType.Cube, visualRoot,
                    new Vector3(0f, 1.2f, 0f), new Vector3(2.6f, 2.6f, 5.0f),
                    MatFactory.Glass(new Color(0.7f, 0.95f, 1f), 0.45f));
                _iceBlock = ice.transform;
                _iceBlock.gameObject.SetActive(false);
                return;
            }

            // ---- Crafted Shield: hex-patterned energy dome + Fresnel rim + hit ripple --------
            var shieldGo = Build.Empty("ShieldBubble", transform, new Vector3(0f, 1.12f, 0f));
            _shieldBubble = shieldGo.transform;

            var hexGo = Build.MeshObject("HexDome", _shieldBubble, PowerUpMeshes.ShieldDome(),
                MatFactory.TransparentSurface(FXTextures.HexGrid, Color.white, true, false, 4, FadeNear, FadeFar), false);
            Build.NoShadowRecursive(hexGo);
            _shieldHexShell = hexGo.transform;
            _shieldHexRend = hexGo.GetComponent<MeshRenderer>();

            var rimGo = Build.MeshObject("FresnelRim", _shieldBubble, FX.QuadMesh(),
                MatFactory.TransparentSurface(FXTextures.FresnelRim, Color.white, true, true, 5, FadeNear, FadeFar), false);
            Build.NoShadowRecursive(rimGo);
            _shieldRimQuad = rimGo.transform;
            _shieldRimRend = rimGo.GetComponent<MeshRenderer>();

            var rippleGo = Build.MeshObject("AbsorbRipple", _shieldBubble, PowerUpMeshes.ShieldRippleRing(),
                MatFactory.TransparentSurface(Texture2D.whiteTexture, Color.white, true, true, 6, FadeNear, FadeFar), false);
            Build.NoShadowRecursive(rippleGo);
            _shieldRippleRing = rippleGo.transform;
            _shieldRippleRend = rippleGo.GetComponent<MeshRenderer>();
            rippleGo.SetActive(false);

            _shieldBubble.gameObject.SetActive(false);

            // ---- Crafted Freeze: faceted crystalline ice shell + frost sparkles --------------
            var iceRootGo = Build.Empty("IceShell", visualRoot, new Vector3(0f, 1.12f, 0f));
            _iceBlock = iceRootGo.transform;

            // Frosted in the real look: the strong sun turns a whole mirror-smooth facet into a white triangle.
            var crystalGo = Build.MeshObject("CrystalHull", _iceBlock, PowerUpMeshes.IceShell(),
                MatFactory.Glass(new Color(0.54f, 0.90f, 1.00f), 0.36f, RealLook.Active ? 0.52f : 0.85f), false);
            Build.NoShadowRecursive(crystalGo);
            _iceGlassRend = crystalGo.GetComponent<MeshRenderer>();

            var frostEdgeGo = Build.MeshObject("FrostRim", _iceBlock, PowerUpMeshes.IceShell(),
                MatFactory.TransparentSurface(FXTextures.HexGrid, Color.white, true, false, 4, FadeNear, FadeFar), false);
            frostEdgeGo.transform.localScale = Vector3.one * 1.035f;
            Build.NoShadowRecursive(frostEdgeGo);
            _iceShimmerRend = frostEdgeGo.GetComponent<MeshRenderer>();
            PowerUpVFX.SetRendererColor(_iceShimmerRend, new Color(0.76f, 0.96f, 1.00f, 0.14f));

            _frostSparkles = PowerUpVFX.CreateFrostSparkles(_iceBlock);
            _iceBlock.gameObject.SetActive(false);

            // ---- Crafted Magnet: cartoon horseshoe magnet + pulsing field arcs ---------------
            var magRootGo = Build.Empty("MagnetFX", visualRoot, new Vector3(0f, 2.85f, 0.15f));
            _magnetRoot = magRootGo.transform;

            var magBodyPivot = Build.Empty("Horseshoe", _magnetRoot).transform;
            magBodyPivot.localRotation = Quaternion.Euler(20f, 0f, 0f);
            _magnetBody = magBodyPivot;

            Build.MeshObject("Arch", _magnetBody, PowerUpMeshes.MagnetBody(),
                MatFactory.Solid(new Color(0.95f, 0.18f, 0.22f), 0.78f, 0.10f), false);
            var tipsGo = Build.MeshObject("PoleTips", _magnetBody, PowerUpMeshes.MagnetTips(),
                MatFactory.Solid(new Color(0.88f, 0.90f, 0.96f), 0.90f, 0.78f), false);
            Build.NoShadowRecursive(tipsGo);

            const int arcCount = 3;
            _magnetArcs = new Transform[arcCount];
            _magnetArcRends = new MeshRenderer[arcCount];
            Material arcMat = MatFactory.TransparentSurface(Texture2D.whiteTexture, Color.white, true, true, 5, FadeNear, FadeFar);
            Mesh arcMesh = PowerUpMeshes.MagnetFieldArc();
            for (int k = 0; k < arcCount; k++)
            {
                var arcGo = Build.MeshObject("FieldArc" + k, _magnetBody, arcMesh, arcMat, false);
                Build.NoShadowRecursive(arcGo);
                _magnetArcs[k] = arcGo.transform;
                _magnetArcRends[k] = arcGo.GetComponent<MeshRenderer>();
            }
            _magnetRoot.gameObject.SetActive(false);
        }

        void EnsureGhostOutlines()
        {
            if (_ghostOutlinesBuilt || _builtTier == LookTier.Classic) return;
            _ghostOutlinesBuilt = true;
            if (_car == null || _car.Visual == null || _car.Visual.BodyRenderers == null) return;

            MeshRenderer[] bodyRends = _car.Visual.BodyRenderers;
            int valid = 0;
            for (int i = 0; i < bodyRends.Length; i++)
            {
                if (bodyRends[i] == null) continue;
                var mf = bodyRends[i].GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) valid++;
            }
            if (valid == 0) return;

            _ghostOutlineObjs = new GameObject[valid];
            _ghostOutlineRends = new MeshRenderer[valid];
            Material outlineMat = MatFactory.TransparentSurface(
                Texture2D.whiteTexture, Color.white, true, false, 4, FadeNear, FadeFar);

            int idx = 0;
            for (int i = 0; i < bodyRends.Length; i++)
            {
                MeshRenderer src = bodyRends[i];
                if (src == null) continue;
                MeshFilter srcMf = src.GetComponent<MeshFilter>();
                if (srcMf == null || srcMf.sharedMesh == null) continue;

                var outlineGo = new GameObject("GhostOutline");
                outlineGo.transform.SetParent(src.transform, false);
                Vector3 center = srcMf.sharedMesh.bounds.center;
                outlineGo.transform.localScale = Vector3.one * 1.055f;
                outlineGo.transform.localPosition = -center * 0.055f;
                outlineGo.transform.localRotation = Quaternion.identity;

                var mf = outlineGo.AddComponent<MeshFilter>();
                mf.sharedMesh = srcMf.sharedMesh;
                var mr = outlineGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = outlineMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                outlineGo.SetActive(false);

                _ghostOutlineObjs[idx] = outlineGo;
                _ghostOutlineRends[idx] = mr;
                idx++;
            }
        }

        void DestroyStatusVisuals()
        {
            if (_shieldBubble != null) { Destroy(_shieldBubble.gameObject); _shieldBubble = null; }
            _shieldHexShell = null; _shieldHexRend = null;
            _shieldRimQuad = null; _shieldRimRend = null;
            _shieldRippleRing = null; _shieldRippleRend = null;
            _shieldRippleTimer = 0f;

            if (_iceBlock != null) { Destroy(_iceBlock.gameObject); _iceBlock = null; }
            _iceGlassRend = null; _iceShimmerRend = null; _frostSparkles = null;

            if (_magnetRoot != null) { Destroy(_magnetRoot.gameObject); _magnetRoot = null; }
            _magnetBody = null; _magnetArcs = null; _magnetArcRends = null;

            if (_ghostOutlineObjs != null)
            {
                for (int i = 0; i < _ghostOutlineObjs.Length; i++)
                    if (_ghostOutlineObjs[i] != null) Destroy(_ghostOutlineObjs[i]);
            }
            _ghostOutlineObjs = null;
            _ghostOutlineRends = null;
            _ghostOutlinesBuilt = false;
        }

        void HandleShieldAbsorb()
        {
            if (_builtTier == LookTier.Classic) return;
            _shieldRippleTimer = ShieldRippleDuration;
            if (_shieldBubble != null)
            {
                _shieldBubble.gameObject.SetActive(true);
                if (_shieldRippleRing != null) _shieldRippleRing.gameObject.SetActive(true);
                PowerUpVFX.ShieldAbsorbSpark(_shieldBubble.position);
            }
        }

        void BuildCarParticles(Transform visualRoot)
        {
            _builtTier = LookSettings.Current;
            _aiFar = false;

            Vector3 exhaust = new Vector3(0.48f, 0.58f, -2.3f), flame = new Vector3(0.48f, 0.58f, -2.4f);
            Vector3 spark = new Vector3(0.92f, 0.2f, -1.34f);
            bool smokes = true, twoPipes = true;
            Transform frame = visualRoot;
            CarVisual visual = _car.Visual;
            if (visual != null)
            {
                exhaust = visual.ExhaustAt;
                flame = visual.FlameAt;
                spark = visual.SparkAt;
                smokes = visual.HasExhaust;
                twoPipes = !visual.OnePipe;
                frame = visual.EffectFrame;
            }

            if (smokes)
            {
                if (twoPipes) _exhaustL = FX.Exhaust(frame, Mirrored(exhaust));
                _exhaustR = FX.Exhaust(frame, exhaust);
            }

            if (twoPipes)
            {
                _flamesL = FX.Flames(frame, Mirrored(flame), Palette.Boost);
                _flamesL.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
            _flamesR = FX.Flames(frame, flame, Palette.Boost);
            _flamesR.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            _sparksL = FX.Sparks(visualRoot, Mirrored(spark), new Color(1f, 0.8f, 0.3f));
            _sparksR = FX.Sparks(visualRoot, spark, new Color(1f, 0.8f, 0.3f));

            _exhaustBaseRate = _exhaustR != null ? _exhaustR.emission.rateOverTimeMultiplier : 14f;
            _sparksBaseRate = _sparksL != null ? _sparksL.emission.rateOverTimeMultiplier : 55f;
        }

        static Vector3 Mirrored(Vector3 p) { return new Vector3(-p.x, p.y, p.z); }

        void RebuildCarParticles()
        {
            DestroyPS(ref _exhaustL);
            DestroyPS(ref _exhaustR);
            DestroyPS(ref _flamesL);
            DestroyPS(ref _flamesR);
            DestroyPS(ref _sparksL);
            DestroyPS(ref _sparksR);
            DestroyStatusVisuals();

            var visualRoot = _car.Visual != null ? _car.Visual.transform : transform;
            BuildCarParticles(visualRoot);
            BuildStatusVisuals(visualRoot);
            if (_car.IsGhost && _car.Visual != null)
                _car.Visual.SetGhosted(true, _car.BodyColor);
        }

        static void DestroyPS(ref ParticleSystem ps)
        {
            if (ps == null) return;
            Destroy(ps.gameObject);
            ps = null;
        }

        void Update()
        {
            if (LookSettings.Current != _builtTier)
                RebuildCarParticles();

            float dt = Time.deltaTime;
            bool boosting = _car.BoostTimer > 0f;

            float fwdSpeed = _car.ForwardSpeed;
            if (_hasPrevSpeed && dt > 0.0001f)
            {
                float instAccel = Mathf.Clamp((fwdSpeed - _prevForwardSpeed) / dt, -25f, 35f);
                _smoothedAccel = Mathf.Lerp(_smoothedAccel, instAccel, Mathf.Clamp01(dt * 8f));
            }
            else
            {
                _smoothedAccel = 0f;
                _hasPrevSpeed = true;
            }
            _prevForwardSpeed = fwdSpeed;

            // Reduce AI car emission when more than 60 m from the camera (or 45 m on Light).
            if (!_car.IsPlayer)
            {
                Camera cam = Camera.main;
                float distSq = _builtTier == LookTier.Classic ? 45f * 45f : AiLodDistSq;
                bool farNow = cam != null && (transform.position - cam.transform.position).sqrMagnitude > distSq;
                if (farNow != _aiFar)
                {
                    _aiFar = farNow;
                    float scale = farNow ? (_builtTier == LookTier.Classic ? 0f : 0.30f) : 1f;
                    SetRate(_exhaustL, _exhaustBaseRate * scale);
                    SetRate(_exhaustR, _exhaustBaseRate * scale);
                    SetRate(_sparksL, _sparksBaseRate * scale);
                    SetRate(_sparksR, _sparksBaseRate * scale);
                }
            }

            bool lowSpeed = fwdSpeed > 0.4f && fwdSpeed < 9.0f && _car.SpeedFactor < 0.30f;
            bool hardAccel = _car.ControlsEnabled && _car.Input.Throttle > 0.75f
                          && _smoothedAccel > 3.5f && fwdSpeed > 0.5f && _car.SpeedFactor < 0.65f;
            bool exhaustOn = !boosting && !_car.Frozen && (lowSpeed || hardAccel);

            Toggle(_flamesL, boosting);
            Toggle(_flamesR, boosting);
            Toggle(_sparksL, _car.IsDrifting);
            Toggle(_sparksR, _car.IsDrifting);
            Toggle(_exhaustL, exhaustOn);
            Toggle(_exhaustR, exhaustOn);

            UpdateShieldVisual(dt);
            UpdateFreezeVisual(dt);
            UpdateMagnetVisual(dt);
            UpdateGiantVisual(dt);
            UpdateGhostVisual(dt);

            if (_engine != null)
            {
                float airRev = (_car.Vehicle.IsWater() && !_car.IsGrounded && _car.Input.Throttle > 0.1f)
                    ? 0.28f * Mathf.Clamp01(_car.AirTime * 3f)
                    : 0f;
                float target = 0.55f + _car.SpeedFactor * 1.55f + (boosting ? 0.35f : 0f) + airRev;
                _engine.pitch = Mathf.Lerp(_engine.pitch, target, 6f * dt);
                _engine.volume = Mathf.Lerp(_engine.volume, _car.ControlsEnabled ? 0.16f : 0.05f, 3f * dt);
            }
        }

        void UpdateShieldVisual(float dt)
        {
            if (_shieldBubble == null) return;

            if (_builtTier == LookTier.Classic)
            {
                bool classicOn = _car.ShieldActive;
                if (_shieldBubble.gameObject.activeSelf != classicOn) _shieldBubble.gameObject.SetActive(classicOn);
                if (classicOn)
                {
                    _shieldPhase += dt * 4f;
                    float pulse = 1f + Mathf.Sin(_shieldPhase) * 0.05f;
                    _shieldBubble.localScale = new Vector3(4.4f, 3.2f, 5.6f) * pulse;
                    _shieldBubble.localRotation = Quaternion.Euler(0f, _shieldPhase * 30f, 0f);
                }
                return;
            }

            bool shieldOn = _car.ShieldActive;
            bool rippling = _shieldRippleTimer > 0f;
            bool show = shieldOn || rippling;
            if (_shieldBubble.gameObject.activeSelf != show) _shieldBubble.gameObject.SetActive(show);
            if (!show) return;

            _shieldPhase += dt * 3.4f;

            // Fade smoothly to zero whenever the camera comes within 3 m so the bubble never tints the screen.
            Camera mainCam = Camera.main;
            float camFade = 1f;
            if (mainCam != null)
            {
                float camDist = Vector3.Distance(mainCam.transform.position, _shieldBubble.position);
                camFade = Mathf.Clamp01((camDist - 2.3f) / 1.5f);
                if (camDist < 3.0f) camFade *= camFade;
            }

            float pulseScale = 1f + Mathf.Sin(_shieldPhase) * 0.032f;
            float hexAlpha = 0.26f;
            float rimAlpha = 0.72f;
            Color hexTint = Palette.Shield;
            Color rimTint = new Color(0.62f, 0.96f, 1.00f);

            if (rippling)
            {
                _shieldRippleTimer = Mathf.Max(0f, _shieldRippleTimer - dt);
                float rt = 1f - (_shieldRippleTimer / ShieldRippleDuration);
                float inv = 1f - rt;
                float ease = 1f - inv * inv;

                if (!shieldOn)
                {
                    pulseScale = 1f + ease * 0.24f;
                    hexAlpha = inv * inv * 0.62f;
                    rimAlpha = inv * inv * 0.90f;
                    hexTint = Color.Lerp(Color.white, Palette.Shield, rt);
                    rimTint = Color.white;
                }
                else
                {
                    pulseScale *= 1f + Mathf.Sin(rt * Mathf.PI) * 0.12f;
                    hexAlpha = Mathf.Lerp(0.26f, 0.52f, inv);
                    rimAlpha = Mathf.Lerp(0.72f, 0.95f, inv);
                }

                if (_shieldRippleRing != null)
                {
                    bool ringAlive = _shieldRippleTimer > 0f;
                    if (_shieldRippleRing.gameObject.activeSelf != ringAlive)
                        _shieldRippleRing.gameObject.SetActive(ringAlive);
                    if (ringAlive)
                    {
                        float rRad = Mathf.Lerp(1.1f, 3.15f, ease);
                        float ry = Mathf.Lerp(-0.75f, 0.95f, ease);
                        _shieldRippleRing.localPosition = new Vector3(0f, ry, 0f);
                        _shieldRippleRing.localScale = new Vector3(rRad, 0.95f, rRad * 1.18f);
                        PowerUpVFX.SetRendererColor(_shieldRippleRend, new Color(0.84f, 0.98f, 1.00f, inv * inv * 0.88f * camFade));
                    }
                }
            }
            else if (_shieldRippleRing != null && _shieldRippleRing.gameObject.activeSelf)
            {
                _shieldRippleRing.gameObject.SetActive(false);
            }

            if (_shieldHexShell != null)
            {
                _shieldHexShell.localScale = Vector3.one * pulseScale;
                _shieldHexShell.localRotation = Quaternion.Euler(0f, _shieldPhase * 16f, 0f);
                PowerUpVFX.SetRendererColor(_shieldHexRend, new Color(hexTint.r, hexTint.g, hexTint.b, hexAlpha * camFade));
            }

            if (_shieldRimQuad != null && mainCam != null)
            {
                // Project the (2.25, 1.65, 2.85) ellipsoid extents onto camera right/up for an exact Fresnel rim silhouette.
                Vector3 axX = _shieldBubble.right;
                Vector3 axY = _shieldBubble.up;
                Vector3 axZ = _shieldBubble.forward;
                Vector3 camR = mainCam.transform.right;
                Vector3 camU = mainCam.transform.up;

                float rxR = 2.25f * Vector3.Dot(camR, axX);
                float ryR = 1.65f * Vector3.Dot(camR, axY);
                float rzR = 2.85f * Vector3.Dot(camR, axZ);
                float extR = Mathf.Sqrt(rxR * rxR + ryR * ryR + rzR * rzR);

                float rxU = 2.25f * Vector3.Dot(camU, axX);
                float ryU = 1.65f * Vector3.Dot(camU, axY);
                float rzU = 2.85f * Vector3.Dot(camU, axZ);
                float extU = Mathf.Sqrt(rxU * rxU + ryU * ryU + rzU * rzU);

                _shieldRimQuad.rotation = mainCam.transform.rotation;
                _shieldRimQuad.localScale = new Vector3(extR * 2.04f * pulseScale, extU * 2.04f * pulseScale, 1f);
                PowerUpVFX.SetRendererColor(_shieldRimRend, new Color(rimTint.r, rimTint.g, rimTint.b, rimAlpha * camFade));
            }
        }

        void UpdateFreezeVisual(float dt)
        {
            bool frozen = _car.Frozen;

            if (_builtTier == LookTier.Classic)
            {
                if (_iceBlock != null && _iceBlock.gameObject.activeSelf != frozen)
                    _iceBlock.gameObject.SetActive(frozen);
                _wasFrozen = frozen;
                return;
            }

            if (_wasFrozen && !frozen)
                PowerUpVFX.IceShatter(transform.position + Vector3.up * 1.15f);
            _wasFrozen = frozen;

            if (_iceBlock == null) return;
            if (_iceBlock.gameObject.activeSelf != frozen)
            {
                _iceBlock.gameObject.SetActive(frozen);
                if (frozen) _iceBlock.localScale = Vector3.one * 0.25f;
            }

            if (frozen)
            {
                _iceBlock.localScale = Vector3.Lerp(_iceBlock.localScale, Vector3.one, 14f * dt);
                float camFade = PowerUpVFX.CameraProximityFade(_iceBlock.position, 2.2f, 3.6f);
                if (_iceGlassRend != null) _iceGlassRend.enabled = camFade > 0.12f;
                if (_iceShimmerRend != null)
                {
                    float shimmer = 0.11f + 0.06f * Mathf.Sin(Time.time * 7f);
                    PowerUpVFX.SetRendererColor(_iceShimmerRend, new Color(0.76f, 0.97f, 1.00f, shimmer * camFade));
                }
                Toggle(_frostSparkles, true);
            }
            else
            {
                Toggle(_frostSparkles, false);
            }
        }

        void UpdateMagnetVisual(float dt)
        {
            if (_builtTier == LookTier.Classic || _magnetRoot == null) return;

            bool magOn = _car.MagnetTimer > 0f;
            if (magOn && !_wasMagnet)
            {
                _magnetPopT = 0f;
                _magnetPhase = 0f;
            }
            _wasMagnet = magOn;

            if (_magnetRoot.gameObject.activeSelf != magOn)
                _magnetRoot.gameObject.SetActive(magOn);
            if (!magOn) return;

            _magnetPhase += dt;
            float popScale = 1f;
            if (_magnetPopT < 1f)
            {
                _magnetPopT = Mathf.Min(1f, _magnetPopT + dt / 0.30f);
                float u = _magnetPopT;
                popScale = Mathf.Max(0.05f, 1f - (1f - u) * (1f - u) + Mathf.Sin(u * Mathf.PI) * 0.22f);
            }

            _magnetRoot.localPosition = new Vector3(0f, 2.85f + Mathf.Sin(_magnetPhase * 4.2f) * 0.16f, 0.15f);
            _magnetRoot.localScale = Vector3.one * popScale;
            if (_magnetBody != null)
            {
                _magnetBody.localRotation = Quaternion.Euler(
                    20f + Mathf.Sin(_magnetPhase * 3.1f) * 6f,
                    Mathf.Sin(_magnetPhase * 2.4f) * 18f,
                    Mathf.Cos(_magnetPhase * 3.6f) * 8f);
            }

            if (_magnetArcs != null)
            {
                float camFade = PowerUpVFX.CameraProximityFade(_magnetRoot.position, 1.8f, 3.2f);
                for (int k = 0; k < _magnetArcs.Length; k++)
                {
                    float u = Mathf.Repeat(_magnetPhase * 1.45f + k / (float)_magnetArcs.Length, 1f);
                    float s = Mathf.Lerp(0.68f, 1.55f, u);
                    _magnetArcs[k].localPosition = new Vector3(0f, -0.06f - u * 0.26f, 0f);
                    _magnetArcs[k].localScale = new Vector3(s, s, 1f);
                    bool real = RealLook.Active;
                    float a = Mathf.Sin(u * Mathf.PI) * (real ? 0.16f : 0.68f) * camFade;
                    Color arcCol = real ? new Color(0.80f, 0.88f, 1.00f, a)
                        : (k & 1) == 0 ? new Color(1.00f, 0.50f, 0.68f, a) : new Color(0.55f, 0.92f, 1.00f, a);
                    PowerUpVFX.SetRendererColor(_magnetArcRends[k], arcCol);
                }
            }
        }

        void UpdateGiantVisual(float dt)
        {
            bool giant = _car.GiantTimer > 0f;
            float targetScale = giant ? 1.7f : 1f;

            if (_builtTier == LookTier.Classic)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, _baseScale * targetScale, 4f * dt);
                _wasGiant = giant;
                return;
            }

            if (giant && !_wasGiant)
            {
                _giantPopT = 0f;
                _giantStompPending = true;
                _giantStompDelay = 0.26f;
                PowerUpVFX.GiantGrowPop(transform.position, _car.GroundNormal,
                    RealLook.Active ? WheelFX.GetLandingDustColor(_car) : Color.white);
                if (_car.IsPlayer) ShakeCamera(0.32f);
            }
            _wasGiant = giant;

            if (_giantThudCooldown > 0f) _giantThudCooldown -= dt;

            if (giant)
            {
                if (_giantPopT < 1f)
                {
                    _giantPopT = Mathf.Min(1f, _giantPopT + dt / 0.42f);
                    float u = _giantPopT;
                    float ease = 1f - (1f - u) * (1f - u) * (1f - u);
                    float pop = Mathf.Sin(u * Mathf.PI) * 0.16f * (1f - u * 0.3f);
                    float s = Mathf.Lerp(1f, 1.7f, ease) + pop;
                    transform.localScale = _baseScale * s;
                }
                else
                {
                    transform.localScale = Vector3.Lerp(transform.localScale, _baseScale * targetScale, 8f * dt);
                }

                if (_car.Vehicle != VehicleType.Plane)
                {
                    if (_giantStompPending)
                    {
                        _giantStompDelay -= dt;
                        if (_giantStompDelay <= 0f)
                        {
                            _giantStompPending = false;
                            if (_car.IsGrounded && _giantThudCooldown <= 0f)
                            {
                                PowerUpVFX.GiantThud(SampleWheelGroundPos(), _car.GroundNormal, WheelFX.GetLandingDustColor(_car), 0.90f);
                                _giantThudCooldown = 0.35f;
                            }
                        }
                    }

                    if (!_car.IsGrounded)
                    {
                        _giantAirTime += dt;
                    }
                    else
                    {
                        if (_giantAirTime > 0.08f && _giantThudCooldown <= 0f)
                        {
                            PowerUpVFX.GiantThud(SampleWheelGroundPos(), _car.GroundNormal, WheelFX.GetLandingDustColor(_car), 0.80f);
                            _giantThudCooldown = 0.35f;
                            if (_car.IsPlayer) ShakeCamera(0.18f);
                        }
                        _giantAirTime = 0f;
                    }
                }
            }
            else
            {
                _giantAirTime = 0f;
                _giantStompPending = false;
                transform.localScale = Vector3.Lerp(transform.localScale, _baseScale * targetScale, 4f * dt);
            }
        }

        void UpdateGhostVisual(float dt)
        {
            if (_builtTier == LookTier.Classic) return;

            bool ghost = _car.IsGhost;
            if (ghost) EnsureGhostOutlines();

            if (_ghostOutlineObjs != null)
            {
                _ghostPhase += dt * 5.2f;
                float camFade = ghost ? PowerUpVFX.CameraProximityFade(transform.position + Vector3.up * 1.0f, 2.5f, 4.0f) : 0f;
                float shimmer = 0.14f + 0.10f * (0.5f + 0.5f * Mathf.Sin(_ghostPhase));
                Color outlineCol = Color.Lerp(
                    new Color(0.62f, 0.94f, 1.00f),
                    new Color(0.86f, 0.84f, 1.00f),
                    0.5f + 0.5f * Mathf.Sin(_ghostPhase * 0.7f));
                outlineCol.a = shimmer * camFade;

                for (int i = 0; i < _ghostOutlineObjs.Length; i++)
                {
                    if (_ghostOutlineObjs[i] == null) continue;
                    if (_ghostOutlineObjs[i].activeSelf != ghost) _ghostOutlineObjs[i].SetActive(ghost);
                    if (ghost) PowerUpVFX.SetRendererColor(_ghostOutlineRends[i], outlineCol);
                }
            }

            if (ghost)
            {
                _afterimageTimer -= dt;
                if (_afterimageTimer <= 0f)
                {
                    _afterimageTimer = _builtTier == LookTier.Best ? 0.11f : 0.16f;
                    if (_car.Body != null && _car.Body.linearVelocity.sqrMagnitude > 4f)
                        PowerUpVFX.SpawnGhostAfterimage(_car);
                }
            }
            else
            {
                _afterimageTimer = 0f;
            }
        }

        Vector3 SampleWheelGroundPos()
        {
            Vector3 groundPos = transform.position + Vector3.down * 0.1f;
            bool[] grounded = _car.WheelGrounded;
            Vector3[] points = _car.WheelPoint;
            Vector3 sum = Vector3.zero;
            int hits = 0;
            for (int i = 0; i < 4; i++)
            {
                if (!grounded[i]) continue;
                sum += points[i];
                hits++;
            }
            if (hits > 0) groundPos = sum / hits;
            return groundPos;
        }

        static void Toggle(ParticleSystem ps, bool on)
        {
            if (ps == null) return;
            if (on && !ps.isEmitting) ps.Play();
            else if (!on && ps.isEmitting) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        static void SetRate(ParticleSystem ps, float rate)
        {
            if (ps == null) return;
            var em = ps.emission;
            em.rateOverTimeMultiplier = rate;
        }

        void HandleLanded()
        {
            if (LookSettings.Current == LookTier.Classic)
            {
                FX.Burst(transform.position + Vector3.down * 0.1f, new Color(0.9f, 0.88f, 0.75f), 18, 4f, 0.6f, 0.5f);
            }
            else if (_car.Vehicle != VehicleType.Plane)
            {
                Vector3 groundPos = SampleWheelGroundPos();
                if (_car.GiantTimer > 0f)
                {
                    PowerUpVFX.GiantThud(groundPos, _car.GroundNormal, WheelFX.GetLandingDustColor(_car), 1.15f);
                    _giantThudCooldown = 0.35f;
                    _giantAirTime = 0f;
                }
                else
                {
                    FX.LandingRing(groundPos, _car.GroundNormal, WheelFX.GetLandingDustColor(_car));
                }
            }

            AudioManager.Play(SfxId.Land, transform.position, 0.5f);
            if (_car.IsPlayer) ShakeCamera(_car.GiantTimer > 0f && _builtTier != LookTier.Classic ? 0.38f : 0.25f);
        }

        void HandleCrash(float strength)
        {
            if (strength < 0.15f) return;
            if (LookSettings.Current == LookTier.Classic)
            {
                FX.Burst(transform.position + Vector3.up * 0.9f, new Color(1f, 0.9f, 0.4f), 16, 5f, 0.5f, 0.4f);
            }
            else
            {
                Color debris = Color.Lerp(new Color(0.55f, 0.52f, 0.48f, 0.78f), _car.BodyColor, 0.25f);
                debris.a = 0.78f;
                FX.Crash(transform.position + Vector3.up * 0.9f, strength, new Color(1f, 0.9f, 0.4f), debris);
            }
            AudioManager.Play(SfxId.Bump, transform.position, Mathf.Clamp01(strength));
            if (_car.IsPlayer) ShakeCamera(strength * 0.8f);
        }

        void ShakeCamera(float amount)
        {
            var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
            if (cam != null) cam.Shake(amount);
        }

        void SetupEngineAudio()
        {
            AudioClip own = EngineSounds.For(_car.Machine);
            if (own == null && _engineClip == null) _engineClip = BuildEngineClip();
            _engine = gameObject.AddComponent<AudioSource>();
            _engine.clip = own != null ? own : _engineClip;
            _engine.loop = true;
            _engine.volume = 0.12f;
            _engine.spatialBlend = _car.IsPlayer ? 0f : 0.85f;
            _engine.minDistance = 6f;
            _engine.maxDistance = 70f;
            _engine.playOnAwake = false;
            _engine.Play();
        }

        /// <summary>A short buzzy loop that is pitched up and down to fake an engine.</summary>
        static AudioClip BuildEngineClip()
        {
            const int rate = 44100;
            const float seconds = 0.5f;
            int count = Mathf.RoundToInt(rate * seconds);
            var data = new float[count];

            // 88 Hz saw + a fifth above, so the loop point is seamless.
            float baseHz = 88f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float saw = Mathf.Repeat(t * baseHz, 1f) * 2f - 1f;
                float saw2 = Mathf.Repeat(t * baseHz * 1.5f, 1f) * 2f - 1f;
                data[i] = (saw * 0.6f + saw2 * 0.3f) * 0.5f;
            }

            var clip = AudioClip.Create("engine", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
