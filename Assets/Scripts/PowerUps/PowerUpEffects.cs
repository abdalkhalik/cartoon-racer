using UnityEngine;

namespace CartoonRacer
{
    /// <summary>Spawns the actual world objects and bursts behind each power-up.</summary>
    public static class PowerUpEffects
    {
        public static void SpawnBoostFlames(CarController car)
        {
            if (car == null) return;
            if (LookSettings.Current == LookTier.Classic)
            {
                FX.Burst(car.transform.position - car.transform.forward * 2.2f + Vector3.up * 0.7f,
                         Palette.Boost, 26, 7f, 0.8f, 0.5f);
                return;
            }
            PowerUpVFX.TurboBurst(car);
        }

        public static void FireRocket(CarController owner, CarController target,
                                      float damage = 20f, float turnRate = 145f, float speed = 34f, RaceAttack race = null)
        {
            var go = new GameObject("Rocket");
            go.transform.position = owner.transform.position + owner.transform.forward * 3.2f + Vector3.up * 1.1f;
            go.transform.rotation = owner.transform.rotation;

            Transform spinVisual = null;
            if (LookSettings.Current == LookTier.Classic)
            {
                Build.Part("Hull", PrimitiveType.Capsule, go.transform, Vector3.zero,
                    new Vector3(0.42f, 0.55f, 0.42f), MatFactory.Solid(new Color(1f, 0.35f, 0.25f), 0.6f),
                    new Vector3(90f, 0f, 0f));
                Build.Part("Nose", PrimitiveType.Sphere, go.transform, new Vector3(0f, 0f, 0.55f),
                    new Vector3(0.4f, 0.4f, 0.4f), MatFactory.Glow(Palette.Gold, 2f));
                Build.Part("Fin_L", PrimitiveType.Cube, go.transform, new Vector3(-0.3f, 0f, -0.45f),
                    new Vector3(0.06f, 0.34f, 0.34f), MatFactory.Solid(Color.white, 0.4f));
                Build.Part("Fin_R", PrimitiveType.Cube, go.transform, new Vector3(0.3f, 0f, -0.45f),
                    new Vector3(0.06f, 0.34f, 0.34f), MatFactory.Solid(Color.white, 0.4f));
            }
            else
            {
                spinVisual = Build.Empty("Visual", go.transform).transform;

                // Lofted cartoon rocket body + white racing stripe band.
                Build.MeshObject("Hull", spinVisual, PowerUpMeshes.RocketBody(),
                    MatFactory.Solid(new Color(0.96f, 0.24f, 0.20f), 0.72f, 0.10f), false);
                var band = Build.MeshObject("Band", spinVisual, PowerUpMeshes.RocketBand(),
                    MatFactory.Solid(new Color(0.96f, 0.97f, 0.98f), 0.65f), false);
                Build.NoShadowRecursive(band);

                // Lathed ogive nose cone aimed along +Z.
                var nose = Build.MeshObject("Nose", spinVisual, PowerUpMeshes.RocketNose(),
                    MatFactory.Glow(Palette.Gold, 1.35f), false);
                nose.transform.localPosition = new Vector3(0f, 0f, 0.35f);
                nose.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                Build.NoShadowRecursive(nose);

                // Four swept airfoil fins around the tail.
                Material finMat = MatFactory.Solid(new Color(0.95f, 0.96f, 0.98f), 0.55f);
                Mesh finMesh = PowerUpMeshes.RocketFin();
                for (int fi = 0; fi < 4; fi++)
                {
                    var fin = Build.MeshObject("Fin" + fi, spinVisual, finMesh, finMat, false);
                    fin.transform.localRotation = Quaternion.Euler(0f, 0f, 45f + fi * 90f);
                    Build.NoShadowRecursive(fin);
                }

                // Exhaust nozzle bell aimed backward along -Z.
                var nozzle = Build.MeshObject("Nozzle", spinVisual, PowerUpMeshes.RocketNozzle(),
                    MatFactory.Solid(new Color(0.22f, 0.24f, 0.28f), 0.72f, 0.65f), false);
                nozzle.transform.localPosition = new Vector3(0f, 0f, -0.70f);
                nozzle.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                Build.NoShadowRecursive(nozzle);
            }

            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.55f;
            col.isTrigger = true;

            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            float flameZ = LookSettings.Current == LookTier.Classic ? -0.7f : -0.76f;
            var trail = FX.Flames(go.transform, new Vector3(0f, 0f, flameZ), new Color(1f, 0.6f, 0.2f));
            trail.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            trail.Play();

            if (LookSettings.Current != LookTier.Classic)
            {
                var smoke = PowerUpVFX.CreateRocketSmoke(go.transform, new Vector3(0f, 0f, -0.92f));
                smoke.Play();
            }

            if (race != null)
            {
                col.enabled = false;
                RaceField.Moving(go, race, target, spinVisual);
                return;
            }
            var rocket = go.AddComponent<RocketProjectile>();
            rocket.Owner = owner;
            rocket.Target = target;
            rocket.Damage = damage;
            rocket.TurnRate = turnRate;
            rocket.Speed = speed;
            rocket.SpinVisual = spinVisual;
        }

        public static void DropTrap(CarController owner, PowerUpType type, RaceAttack race = null, int lane = 0, bool forward = false)
        {
            Vector3 pos = owner.transform.position - owner.transform.forward * 3.4f + Vector3.up * 0.25f;

            var go = new GameObject(type == PowerUpType.Banana ? "BananaPeel" : "OilSlick");
            go.transform.position = pos;

            Transform oilSheen = null;
            MeshRenderer oilSheenRend = null;

            if (LookSettings.Current == LookTier.Classic)
            {
                if (type == PowerUpType.Banana)
                {
                    var body = Build.Part("Peel", PrimitiveType.Capsule, go.transform, Vector3.zero,
                        new Vector3(0.5f, 0.34f, 0.5f), MatFactory.Solid(new Color(1f, 0.87f, 0.2f), 0.55f),
                        new Vector3(0f, 0f, 90f));
                    body.transform.localPosition = new Vector3(0f, 0.18f, 0f);
                    Build.Part("Tip", PrimitiveType.Sphere, go.transform, new Vector3(0.32f, 0.30f, 0f),
                        new Vector3(0.22f, 0.22f, 0.22f), MatFactory.Solid(new Color(0.45f, 0.30f, 0.12f), 0.3f));
                }
                else
                {
                    // Opaque near-black with a purple sheen: reads as oil, not road paint, on device.
                    Build.Part("Slick", PrimitiveType.Cylinder, go.transform, Vector3.zero,
                        new Vector3(4.2f, 0.03f, 3.5f), MatFactory.Solid(new Color(0.09f, 0.08f, 0.12f), 0.9f));
                    Build.Part("Blob1", PrimitiveType.Cylinder, go.transform, new Vector3(1.9f, 0.0f, 0.9f),
                        new Vector3(1.3f, 0.028f, 1.1f), MatFactory.Solid(new Color(0.09f, 0.08f, 0.12f), 0.9f));
                    Build.Part("Sheen", PrimitiveType.Cylinder, go.transform, new Vector3(0.5f, 0.025f, 0.4f),
                        new Vector3(1.6f, 0.03f, 1.2f), MatFactory.Solid(new Color(0.4f, 0.32f, 0.55f), 0.95f));
                }
            }
            else if (type == PowerUpType.Banana)
            {
                var peelRoot = Build.Empty("PeelVisual", go.transform).transform;
                RaycastHit groundHit;
                if (Physics.Raycast(pos + Vector3.up * 1.2f, Vector3.down, out groundHit, 4f, ~0, QueryTriggerInteraction.Ignore))
                {
                    float offsetY = Mathf.Clamp(groundHit.point.y - pos.y, -0.45f, 0.15f);
                    peelRoot.localPosition = new Vector3(0f, offsetY, 0f);
                }

                Build.MeshObject("OuterPeel", peelRoot, PowerUpMeshes.BananaOuter(),
                    MatFactory.Solid(new Color(1.00f, 0.86f, 0.14f), 0.62f), false);
                var inner = Build.MeshObject("InnerPeel", peelRoot, PowerUpMeshes.BananaInner(),
                    MatFactory.Solid(new Color(1.00f, 0.96f, 0.74f), 0.42f), false);
                Build.NoShadowRecursive(inner);
                var stem = Build.MeshObject("Stem", peelRoot, PowerUpMeshes.BananaStem(),
                    MatFactory.Solid(new Color(0.38f, 0.23f, 0.09f), 0.30f), false);
                Build.NoShadowRecursive(stem);
            }
            else
            {
                var oilRoot = Build.Empty("OilVisual", go.transform).transform;
                RaycastHit groundHit;
                if (Physics.Raycast(pos + Vector3.up * 1.5f, Vector3.down, out groundHit, 4.5f, ~0, QueryTriggerInteraction.Ignore))
                {
                    oilRoot.position = groundHit.point + groundHit.normal * 0.045f;
                    oilRoot.rotation = Quaternion.FromToRotation(Vector3.up, groundHit.normal)
                                     * Quaternion.Euler(0f, Random.value * 360f, 0f);
                }
                else
                {
                    oilRoot.localPosition = new Vector3(0f, -0.18f, 0f);
                }

                // Soft-edged glossy dark puddle with rainbow interference bands baked in.
                var slickGo = Build.MeshObject("SlickBase", oilRoot, FX.HorizontalQuadMesh(),
                    MatFactory.TransparentSurface(FXTextures.OilSlick, Color.white, false, true, -8, 0.6f, 2.0f), false);
                slickGo.transform.localScale = new Vector3(5.0f, 1f, 4.4f);
                Build.NoShadowRecursive(slickGo);

                // Inner specular highlight core catching real sunlight glints inside the dark puddle.
                var glossGo = Build.MeshObject("GlossCore", oilRoot, PowerUpMeshes.OilCoreDisc(),
                    MatFactory.Glass(new Color(0.08f, 0.07f, 0.12f), 0.42f), false);
                glossGo.transform.localPosition = new Vector3(0f, 0.008f, 0f);
                glossGo.transform.localScale = new Vector3(2.40f, 1f, 2.10f);
                Build.NoShadowRecursive(glossGo);

                // Subtle animated iridescent rainbow shimmer ring inside the puddle.
                var sheenGo = Build.MeshObject("RainbowSheen", oilRoot, FX.HorizontalQuadMesh(),
                    MatFactory.TransparentSurface(FXTextures.SoftRing, Color.white, true, true, -7, 1.0f, 2.4f), false);
                sheenGo.transform.localPosition = new Vector3(0.18f, 0.014f, 0.12f);
                sheenGo.transform.localScale = new Vector3(3.05f, 1f, 2.65f);
                Build.NoShadowRecursive(sheenGo);
                oilSheen = sheenGo.transform;
                oilSheenRend = sheenGo.GetComponent<MeshRenderer>();
                PowerUpVFX.SetRendererColor(oilSheenRend, new Color(0.55f, 0.85f, 1.00f, 0.16f));
            }

            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = type == PowerUpType.Banana ? 1.2f : 2.4f;

            if (race != null)
            {
                col.enabled = false;
                RaceField.Peel(go, race, lane, forward);
                return;
            }
            var trap = go.AddComponent<TrapObject>();
            trap.Type = type;
            trap.Owner = owner;
            trap.OilSheen = oilSheen;
            trap.OilSheenRend = oilSheenRend;
        }

        public static void Shockwave(CarController owner, float radius, float force, bool visualOnly = false)
        {
            if (LookSettings.Current == LookTier.Classic)
            {
                var go = new GameObject("Shockwave");
                go.transform.position = owner.transform.position + Vector3.up * 0.6f;
                var ring = Build.Part("Ring", PrimitiveType.Sphere, go.transform, Vector3.zero,
                    Vector3.one, MatFactory.Glass(new Color(0.75f, 0.45f, 1f), 0.5f));
                var expander = go.AddComponent<ShockwaveVisual>();
                expander.Ring = ring.transform;
                expander.MaxRadius = radius;

                FX.Burst(go.transform.position, new Color(0.75f, 0.45f, 1f), 40, 12f, 0.7f, 0.6f);
            }
            else
            {
                PowerUpVFX.Shockwave(owner.transform.position, owner.GroundNormal, radius);
            }

            if (visualOnly) return;
            var racers = PowerUpUser.ActiveRacers();
            for (int i = 0; i < racers.Count; i++)
            {
                var car = racers[i] != null ? racers[i].Car : null;
                if (car == null || car == owner) continue;
                Vector3 to = car.transform.position - owner.transform.position;
                float dist = to.magnitude;
                if (dist > radius) continue;
                if (car.IsGhost || car.IsInManoeuvre) continue;
                if (car.ConsumeShield()) continue;
                float falloff = 1f - dist / radius;
                car.ApplyKnock(to.normalized + Vector3.up * 0.4f, force * falloff, true);

                var health = car.GetComponent<VehicleHealth>();
                if (health != null) health.TakeDamage(15f * falloff, owner);
            }
        }

        public static void DropMine(CarController owner, RaceAttack race = null)
        {
            Vector3 pos = owner.transform.position - owner.transform.forward * 3.6f + Vector3.up * 0.35f;

            var go = new GameObject("Mine");
            go.transform.position = pos;

            MeshRenderer lampRend;
            Transform lampHalo = null;
            MeshRenderer lampHaloRend = null;

            if (LookSettings.Current == LookTier.Classic)
            {
                // Spiky black ball with a blinking fuse light — unmistakably a cartoon bomb.
                Build.Part("Ball", PrimitiveType.Sphere, go.transform, Vector3.zero,
                    new Vector3(0.9f, 0.9f, 0.9f), MatFactory.Solid(new Color(0.16f, 0.15f, 0.20f), 0.5f));
                var spikeMat = MatFactory.Solid(new Color(0.35f, 0.34f, 0.42f), 0.6f);
                for (int i = 0; i < 6; i++)
                {
                    Vector3 dir = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward;
                    Build.Part("Spike" + i, PrimitiveType.Cube, go.transform, dir * 0.5f,
                        new Vector3(0.16f, 0.16f, 0.34f), spikeMat, Quaternion.LookRotation(dir).eulerAngles);
                }
                var lamp = Build.Part("Lamp", PrimitiveType.Sphere, go.transform, new Vector3(0f, 0.52f, 0f),
                    new Vector3(0.24f, 0.24f, 0.24f), MatFactory.Glow(new Color(1f, 0.25f, 0.2f), 3f));
                lampRend = lamp.GetComponent<MeshRenderer>();
            }
            else
            {
                var mineRoot = Build.Empty("MineVisual", go.transform).transform;
                RaycastHit groundHit;
                if (Physics.Raycast(pos + Vector3.up * 1.4f, Vector3.down, out groundHit, 4.5f, ~0, QueryTriggerInteraction.Ignore))
                {
                    mineRoot.position = groundHit.point + groundHit.normal * 0.52f;
                    mineRoot.rotation = Quaternion.FromToRotation(Vector3.up, groundHit.normal);
                }
                else
                {
                    mineRoot.localPosition = new Vector3(0f, 0.16f, 0f);
                }

                // Crafted round cast-iron mine body with equatorial flange.
                var bodyGo = Build.MeshObject("Body", mineRoot, PowerUpMeshes.MineBody(),
                    MatFactory.Solid(new Color(0.18f, 0.19f, 0.24f), 0.55f, 0.48f), false);
                bodyGo.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

                // Hazard orange-red accent band on upper shoulder.
                var stripeGo = Build.MeshObject("HazardBand", mineRoot, PowerUpMeshes.MineStripe(),
                    MatFactory.Solid(new Color(0.96f, 0.30f, 0.14f), 0.60f), false);
                stripeGo.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Build.NoShadowRecursive(stripeGo);

                // Six rounded contact horns around the upper dome.
                var hornsGo = Build.MeshObject("Horns", mineRoot, PowerUpMeshes.MineHorns(),
                    MatFactory.Solid(new Color(0.42f, 0.44f, 0.50f), 0.68f, 0.55f), false);
                Build.NoShadowRecursive(hornsGo);

                // Four little chunky splayed feet planted on the ground.
                Build.MeshObject("Feet", mineRoot, PowerUpMeshes.MineFeet(),
                    MatFactory.Solid(new Color(0.24f, 0.25f, 0.30f), 0.45f, 0.35f), false);

                // Blinking domed beacon light on top + soft glowing halo flare.
                var lampGo = Build.MeshObject("Lamp", mineRoot, PowerUpMeshes.MineLampDome(),
                    MatFactory.Glow(new Color(1f, 0.24f, 0.18f), 3f), false);
                lampGo.transform.localPosition = new Vector3(0f, 0.46f, 0f);
                lampGo.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Build.NoShadowRecursive(lampGo);
                lampRend = lampGo.GetComponent<MeshRenderer>();

                var haloGo = Build.MeshObject("LampHalo", mineRoot, FX.QuadMesh(),
                    MatFactory.TransparentSurface(FXTextures.SoftPuff, Color.white, true, true, 5, 1.4f, 3.0f), false);
                haloGo.transform.localPosition = new Vector3(0f, 0.56f, 0f);
                haloGo.transform.localScale = Vector3.one * 0.68f;
                Build.NoShadowRecursive(haloGo);
                lampHalo = haloGo.transform;
                lampHaloRend = haloGo.GetComponent<MeshRenderer>();
                PowerUpVFX.SetRendererColor(lampHaloRend, new Color(1f, 0.28f, 0.18f, 0.52f));
            }

            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.5f;

            if (race != null)
            {
                col.enabled = false;
                RaceField.Mine(go, race);
                return;
            }
            var mine = go.AddComponent<MineObject>();
            mine.Owner = owner;
            mine.Lamp = lampRend;
            mine.LampHalo = lampHalo;
            mine.LampHaloRend = lampHaloRend;
        }

        public static void FireTornado(CarController owner, RaceAttack race = null)
        {
            var go = new GameObject("Tornado");
            go.transform.position = owner.transform.position + owner.transform.forward * 4.5f + Vector3.up * 0.2f;
            go.transform.rotation = Quaternion.LookRotation(
                Vector3.ProjectOnPlane(owner.transform.forward, Vector3.up).normalized, Vector3.up);

            var spin = Build.Empty("Funnel", go.transform).transform;
            Transform[] rings = null;
            float[] ringBaseY = null;
            float[] ringSpeeds = null;

            if (LookSettings.Current == LookTier.Classic)
            {
                // Stacked, widening discs that spin — a cartoon twister.
                var mat = MatFactory.Glass(new Color(0.75f, 0.82f, 0.92f), 0.55f);
                for (int i = 0; i < 5; i++)
                {
                    float h = 0.5f + i * 0.85f;
                    float w = 0.9f + i * 0.75f;
                    Build.Part("Disc" + i, PrimitiveType.Cylinder, spin, new Vector3((i % 2) * 0.18f, h, 0f),
                        new Vector3(w, 0.34f, w), mat);
                }
            }
            else
            {
                // Twisting funnel built from stacked, rotating, tapering soft vortex rings.
                int count = LookSettings.Current == LookTier.Best ? 9 : 7;
                rings = new Transform[count];
                ringBaseY = new float[count];
                ringSpeeds = new float[count];

                Material discMat = MatFactory.TransparentSurface(
                    FXTextures.VortexRing, new Color(0.84f, 0.90f, 0.97f, 0.46f) * PowerUpVFX.AirTint(), false, true, 2, 2.2f, 4.2f);
                Material bandMat = MatFactory.TransparentSurface(
                    Texture2D.whiteTexture, new Color(0.82f, 0.88f, 0.96f, 0.22f) * PowerUpVFX.AirTint(), false, true, 1, 2.2f, 4.2f);
                Mesh bandMesh = PowerUpMeshes.TornadoBand();
                Mesh quadMesh = FX.HorizontalQuadMesh();

                for (int i = 0; i < count; i++)
                {
                    float frac = i / (float)(count - 1);
                    float y = Mathf.Lerp(0.32f, 4.65f, frac);
                    // Taper tightly near the base and flare gracefully into a wide funnel mouth.
                    float r = Mathf.Lerp(0.60f, 2.45f, Mathf.Pow(frac, 1.35f));

                    var ringPivot = Build.Empty("Ring" + i, spin, new Vector3(0f, y, 0f)).transform;
                    ringPivot.localRotation = Quaternion.Euler(0f, i * 47f, 0f);

                    var discGo = Build.MeshObject("Swirl", ringPivot, quadMesh, discMat, false);
                    discGo.transform.localScale = new Vector3(r * 2.15f, 1f, r * 2.15f);
                    Build.NoShadowRecursive(discGo);

                    var bandGo = Build.MeshObject("Band", ringPivot, bandMesh, bandMat, false);
                    bandGo.transform.localScale = new Vector3(r, Mathf.Lerp(0.58f, 1.05f, frac), r);
                    Build.NoShadowRecursive(bandGo);

                    rings[i] = ringPivot;
                    ringBaseY[i] = y;
                    ringSpeeds[i] = Mathf.Lerp(740f, 340f, frac);
                }

                // Swirling dust cloud and orbiting debris at the base.
                var dust = PowerUpVFX.CreateTornadoBaseDust(go.transform);
                dust.Play();
                var debris = PowerUpVFX.CreateTornadoDebris(go.transform);
                debris.Play();
            }

            var col = go.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 2.2f, 0f);
            col.radius = 2.0f;
            col.height = 4.6f;

            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            if (race != null)
            {
                col.enabled = false;
                spin.localScale = new Vector3(2, 3.4f, 2);
                RaceField.Moving(go, race, null, spin);
                return;
            }
            var tornado = go.AddComponent<TornadoProjectile>();
            tornado.Owner = owner;
            tornado.Funnel = spin;
            tornado.FunnelRings = rings;
            tornado.RingBaseY = ringBaseY;
            tornado.RingSpeeds = ringSpeeds;
        }

        public static void FreezeFlash(CarController victim)
        {
            if (victim == null) return;
            if (LookSettings.Current == LookTier.Classic)
            {
                FX.Burst(victim.transform.position + Vector3.up * 1.2f, new Color(0.6f, 0.95f, 1f), 34, 5f, 0.5f, 0.9f);
                return;
            }
            PowerUpVFX.FreezeImpact(victim.transform.position + Vector3.up * 1.2f);
        }

        public static void Teleport(CarController car, RacerProgress progress)
        {
            var manager = RaceManager.Instance;
            if (manager == null || manager.Track == null || manager.Track.Waypoints == null) return;

            var track = manager.Track.Waypoints;
            int here = progress != null ? progress.PlaceOn(track) : track.NearestIndex(car.transform.position);
            int destination = here + 27;   // a gate that is skipped by this counts (RaceManager.FollowRoad)

            Vector3 startPos = car.transform.position;
            Vector3 startFwd = car.transform.forward;
            Vector3 pos = track.Point(destination) + Vector3.up * 1.1f;
            Quaternion rot = Quaternion.LookRotation(track.Forward(destination), Vector3.up);

            if (LookSettings.Current == LookTier.Classic)
            {
                FX.Burst(startPos + Vector3.up, new Color(0.45f, 0.8f, 1f), 40, 8f, 0.6f, 0.5f);
                car.Teleport(pos, rot);
                FX.Burst(pos + Vector3.up, new Color(0.45f, 0.8f, 1f), 40, 8f, 0.6f, 0.5f);
            }
            else
            {
                PowerUpVFX.TeleportPortal(startPos + Vector3.up * 0.45f, startFwd, false);
                car.Teleport(pos, rot);
                PowerUpVFX.TeleportPortal(pos + Vector3.up * 0.25f, rot * Vector3.forward, true);
            }
        }
    }

    /// <summary>Expanding translucent sphere used by the shockwave power.</summary>
    public class ShockwaveVisual : MonoBehaviour
    {
        public Transform Ring;
        public float MaxRadius = 14f;
        public float Duration = 0.45f;
        float _t;

        void Update()
        {
            _t += Time.deltaTime / Duration;
            if (Ring != null)
            {
                float s = Mathf.Lerp(1f, MaxRadius * 2f, _t);
                Ring.localScale = new Vector3(s, s * 0.35f, s);
            }
            if (_t >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>Homing rocket. Chases its target, then knocks it spinning.</summary>
    public class RocketProjectile : MonoBehaviour
    {
        public CarController Owner;
        public CarController Target;
        public float Speed = 34f;
        public float TurnRate = 145f;
        public float Life = 7f;
        public float Damage = 20f;
        public Transform SpinVisual;

        static readonly System.Collections.Generic.List<RocketProjectile> Active =
            new System.Collections.Generic.List<RocketProjectile>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ClearActive() { Active.Clear(); }

        void OnEnable() { Active.Add(this); }
        void OnDisable() { Active.Remove(this); }

        public static bool IsThreatening(CarController car, float maxDist = 28f)
        {
            if (car == null) return false;
            float maxSq = maxDist * maxDist;
            Vector3 carPos = car.transform.position;
            for (int i = 0; i < Active.Count; i++)
            {
                var r = Active[i];
                if (r != null && r.Target == car &&
                    (r.transform.position - carPos).sqrMagnitude <= maxSq)
                    return true;
            }
            return false;
        }

        float _age;

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age > Life) { Explode(false); return; }

            if (SpinVisual != null)
                SpinVisual.Rotate(0f, 0f, 320f * dt, Space.Self);

            if (Target != null && !Target.IsInManoeuvre)
            {
                Vector3 desired = (Target.transform.position + Vector3.up * 0.7f) - transform.position;
                if (desired.sqrMagnitude > 0.01f)
                {
                    Quaternion look = Quaternion.LookRotation(desired.normalized, Vector3.up);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, look, TurnRate * dt);
                }
            }

            transform.position += transform.forward * (Speed * dt);
            if (transform.position.y < -20f) Explode(false);
        }

        void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb != null)
            {
                var car = rb.GetComponent<CarController>();
                if (car != null && car == Owner && _age < 0.4f) return;
                if (car != null && (car.IsGhost || car.IsInManoeuvre)) return;   // sails straight through a ghost or rolling plane
                if (car != null) { Explode(true, car); return; }
            }
            if (other.isTrigger) return;
            Explode(false);
        }

        void Explode(bool hitCar, CarController victim = null)
        {
            if (LookSettings.Current == LookTier.Classic)
                FX.Burst(transform.position, new Color(1f, 0.55f, 0.2f), 60, 13f, 1.1f, 0.75f);
            else
                PowerUpVFX.Explosion(transform.position, 1.0f);
            AudioManager.Play(SfxId.Explosion, transform.position);

            var racers = PowerUpUser.ActiveRacers();
            for (int i = 0; i < racers.Count; i++)
            {
                var car = racers[i] != null ? racers[i].Car : null;
                if (car == null) continue;
                float dist = Vector3.Distance(car.transform.position, transform.position);
                if (dist > 6.5f) continue;
                if (car.IsGhost || car.IsInManoeuvre) continue;
                if (car.ConsumeShield()) continue;
                Vector3 dir = (car.transform.position - transform.position).normalized;
                car.ApplyKnock(dir + Vector3.up * 0.6f, car == victim ? 11f : 7f, true);
                car.ApplySlow(1.2f, 0.55f);

                // In battle, rockets do real damage — direct hits hurt more than splash.
                if (car != Owner)
                {
                    var health = car.GetComponent<VehicleHealth>();
                    if (health != null) health.TakeDamage(car == victim ? Damage : Damage * 0.5f, Owner);
                }
            }
            Destroy(gameObject);
        }
    }

    /// <summary>Dropped bomb: arms after a moment, blinks, then blows whoever touches it sky-high.</summary>
    public class MineObject : MonoBehaviour
    {
        public CarController Owner;
        public MeshRenderer Lamp;
        public Transform LampHalo;
        public MeshRenderer LampHaloRend;
        public float Lifetime = 30f;

        float _age;
        Material _bright, _dim;

        void Start()
        {
            _bright = MatFactory.Glow(new Color(1f, 0.25f, 0.2f), 3f);
            _dim = MatFactory.Glow(new Color(0.5f, 0.12f, 0.1f), 0.8f);
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age > Lifetime) { Destroy(gameObject); return; }
            float blink = Mathf.PingPong(_age * 2.2f, 1f);
            bool lit = blink > 0.5f;
            if (Lamp != null)
                Lamp.sharedMaterial = lit ? _bright : _dim;
            if (LampHalo != null && LampHaloRend != null)
            {
                Camera cam = Camera.main;
                if (cam != null) LampHalo.rotation = cam.transform.rotation;
                float camFade = PowerUpVFX.CameraProximityFade(LampHalo.position, 1.4f, 3.0f);
                float a = (lit ? 0.58f : 0.10f) * camFade;
                PowerUpVFX.SetRendererColor(LampHaloRend, new Color(1f, 0.28f, 0.18f, a));
            }
        }

        void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var car = rb.GetComponent<CarController>();
            if (car == null) return;
            if (car == Owner && _age < 1.4f) return;   // grace so you don't eat your own drop
            if (car.IsGhost || car.IsInManoeuvre) return;

            if (LookSettings.Current == LookTier.Classic)
                FX.Burst(transform.position + Vector3.up * 0.5f, new Color(1f, 0.5f, 0.15f), 70, 14f, 1.2f, 0.8f);
            else
                PowerUpVFX.Explosion(transform.position + Vector3.up * 0.4f, 1.45f);
            AudioManager.Play(SfxId.Explosion, transform.position);

            var racers = PowerUpUser.ActiveRacers();
            for (int i = 0; i < racers.Count; i++)
            {
                var victim = racers[i] != null ? racers[i].Car : null;
                if (victim == null) continue;
                float dist = Vector3.Distance(victim.transform.position, transform.position);
                if (dist > 7f) continue;
                if (victim.IsGhost || victim.IsInManoeuvre) continue;
                if (victim.ConsumeShield()) continue;

                float falloff = 1f - dist / 7f;
                Vector3 dir = (victim.transform.position - transform.position).normalized;
                victim.ApplyKnock(dir + Vector3.up * 0.9f, (victim == car ? 13f : 8f) * Mathf.Max(falloff, 0.4f), true);
                victim.ApplySlow(1.4f, 0.5f);

                var health = victim.GetComponent<VehicleHealth>();
                if (health != null && victim != Owner)
                    health.TakeDamage(victim == car ? 30f : 15f * falloff, Owner);
            }
            Destroy(gameObject);
        }
    }

    /// <summary>Wandering twister: marches forward with a sway and flings anyone it clips.</summary>
    public class TornadoProjectile : MonoBehaviour
    {
        public CarController Owner;
        public Transform Funnel;
        public Transform[] FunnelRings;
        public float[] RingBaseY;
        public float[] RingSpeeds;
        public float Speed = 16f;
        public float Life = 6.5f;

        float _age;
        Vector3 _heading;

        void Start()
        {
            _heading = transform.forward;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age > Life) { Fade(); return; }

            if (FunnelRings != null && FunnelRings.Length > 0)
            {
                float enterScale = Mathf.Clamp01(_age / 0.25f);
                float exitScale = Mathf.Clamp01((Life - _age) / 0.45f);
                float env = Mathf.Min(enterScale, exitScale);
                if (Funnel != null) Funnel.localScale = Vector3.one * Mathf.Max(0.05f, env);

                int ringCount = FunnelRings.Length;
                for (int r = 0; r < ringCount; r++)
                {
                    Transform rt = FunnelRings[r];
                    if (rt == null) continue;
                    float frac = r / (float)Mathf.Max(1, ringCount - 1);
                    float swayAmp = Mathf.Lerp(0.06f, 0.46f, frac);
                    float phase = _age * 5.2f + r * 0.65f;
                    rt.localPosition = new Vector3(
                        Mathf.Sin(phase) * swayAmp,
                        RingBaseY[r],
                        Mathf.Cos(phase * 0.85f) * swayAmp);
                    rt.Rotate(0f, RingSpeeds[r] * dt, 0f, Space.Self);
                }
            }
            else if (Funnel != null)
            {
                Funnel.Rotate(0f, 540f * dt, 0f, Space.Self);
            }

            // Serpentine drift so it sweeps a wide path instead of a straight line.
            Vector3 side = Vector3.Cross(Vector3.up, _heading);
            transform.position += (_heading + side * (Mathf.Sin(_age * 2.6f) * 0.45f)).normalized * (Speed * dt);

            // Hug the road over crests and dips; in the sky there is no ground, so it keeps altitude.
            RaycastHit hit;
            if (Physics.Raycast(transform.position + Vector3.up * 5f, Vector3.down, out hit, 14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                float targetY = hit.point.y + 0.2f;
                transform.position = new Vector3(transform.position.x,
                    Mathf.Lerp(transform.position.y, targetY, 6f * dt), transform.position.z);
            }
        }

        void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var car = rb.GetComponent<CarController>();
            if (car == null) return;
            if (car == Owner && _age < 0.6f) return;
            if (car.IsGhost || car.IsInManoeuvre) return;
            if (car.ConsumeShield()) return;

            // Fling, spin, and in battle: hurt.
            Vector3 up = Vector3.up * 1.2f;
            Vector3 away = (car.transform.position - transform.position).normalized * 0.6f;
            car.ApplyKnock(away + up, 12f, true);
            car.ApplySpin(1.1f);
            car.ApplySlow(1.3f, 0.6f);
            FX.Burst(car.transform.position + Vector3.up, new Color(0.8f, 0.86f, 0.95f), 30, 8f, 0.8f, 0.6f);
            AudioManager.Play(SfxId.Bump, transform.position);

            var health = car.GetComponent<VehicleHealth>();
            if (health != null && car != Owner) health.TakeDamage(18f, Owner);
        }

        void Fade()
        {
            FX.Burst(transform.position + Vector3.up * 1.5f, new Color(0.8f, 0.86f, 0.95f), 20, 5f, 0.6f, 0.5f);
            Destroy(gameObject);
        }
    }

    /// <summary>Banana peels spin cars out; oil slicks make them slither and slow down.</summary>
    public class TrapObject : MonoBehaviour
    {
        public PowerUpType Type = PowerUpType.Banana;
        public CarController Owner;
        public float Lifetime = 26f;
        public Transform OilSheen;
        public MeshRenderer OilSheenRend;

        float _age;

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (Type == PowerUpType.Banana)
            {
                transform.Rotate(0f, 90f * dt, 0f, Space.World);
            }
            else if (OilSheen != null && OilSheenRend != null)
            {
                OilSheen.Rotate(0f, 18f * dt, 0f, Space.Self);
                float p = _age * 1.4f;
                float rCol = 0.55f + 0.40f * Mathf.Cos(p);
                float gCol = 0.55f + 0.40f * Mathf.Cos(p + 2.094f);
                float bCol = 0.55f + 0.40f * Mathf.Cos(p + 4.188f);
                PowerUpVFX.SetRendererColor(OilSheenRend, new Color(rCol, gCol, bCol, 0.16f));
            }
            if (_age > Lifetime) Destroy(gameObject);
        }

        void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var car = rb.GetComponent<CarController>();
            if (car == null) return;
            if (car == Owner && _age < 1.2f) return;
            if (car.IsGhost || car.IsInManoeuvre) return;
            if (car.ConsumeShield()) return;

            if (Type == PowerUpType.Banana)
            {
                car.ApplySpin(1.2f);
                car.ApplySlow(1.0f, 0.5f);
                if (LookSettings.Current == LookTier.Classic)
                    FX.Burst(transform.position + Vector3.up * 0.4f, new Color(1f, 0.87f, 0.2f), 24, 5f, 0.4f, 0.8f);
                else
                    PowerUpVFX.BananaPop(transform.position + Vector3.up * 0.4f);
                AudioManager.Play(SfxId.Bump, transform.position);
                Destroy(gameObject);
            }
            else
            {
                car.ApplySlow(2.0f, 0.55f);
                car.ApplySlippery(2.0f);
                AudioManager.Play(SfxId.Drop, transform.position, 0.6f);
            }
        }
    }
}
