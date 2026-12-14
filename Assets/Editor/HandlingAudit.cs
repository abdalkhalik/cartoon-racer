using System.Globalization;
using System.Text;
using CartoonRacer;
using UnityEditor;
using UnityEngine;

namespace CartoonRacerEditor
{
    /// <summary>
    /// Headless handling audit, run via:
    /// Unity.exe -batchmode -quit -executeMethod CartoonRacerEditor.HandlingAudit.Run
    /// or from the menu "Cartoon Racer/Handling Audit".
    /// Measures launch, braking, steady-state cornering, step-steer recovery and handbrake turns
    /// across handling models (Classic, Tyre and TyreNoAssist) and surfaces (Asphalt and Ice).
    /// Exits 2 in batchmode only when a car flips or produces NaN/Infinity.
    /// </summary>
    public static class HandlingAudit
    {
        const float Dt = 0.02f;
        const float Gravity = 9.81f;
        const float SpawnHeight = 0.15f;
        const float SettleTime = 1.5f;
        const float FlipUpThreshold = 0.3f;

        static int _failures;
        static StringBuilder _report;

        struct TestHealth
        {
            public bool NonFinite;
            public bool Flipped;
            public float MinUpY;

            public static TestHealth Fresh()
            {
                return new TestHealth { NonFinite = false, Flipped = false, MinUpY = 1f };
            }
        }

        [MenuItem("Cartoon Racer/Handling Audit")]
        public static void Run()
        {
            _failures = 0;
            _report = new StringBuilder("\n===== HANDLING AUDIT =====\n");

            var previousSim = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;

            var root = new GameObject("HandlingAuditRoot");

            try
            {
                BuildGround(root.transform);
                Physics.SyncTransforms();

                bool[] models = { false, true };
                SurfaceType[] surfaces = { SurfaceType.Asphalt, SurfaceType.Ice };

                PhysicsSettings.AssistOverride = 0.7f;
                for (int m = 0; m < models.Length; m++)
                {
                    bool useTyre = models[m];
                    string modelLabel = useTyre ? "Tyre" : "Classic";
                    PhysicsSettings.TyreModelOverride = useTyre;

                    for (int s = 0; s < surfaces.Length; s++)
                    {
                        RunSuite(root.transform, modelLabel, surfaces[s]);
                        _report.AppendLine();
                    }
                }

                PhysicsSettings.TyreModelOverride = true;
                PhysicsSettings.AssistOverride = 0f;
                RunSuite(root.transform, "TyreNoAssist", SurfaceType.Asphalt);

                _report.AppendLine();
                _report.AppendLine("--- handbrake sweep ---");
                RunHandbrakeSweep(root.transform);
            }
            catch (System.Exception e)
            {
                _failures++;
                _report.AppendLine("FAIL     EXCEPTION: " + e.Message);
            }
            finally
            {
                PhysicsSettings.TyreModelOverride = null;
                PhysicsSettings.AssistOverride = null;
                Physics.simulationMode = previousSim;
                if (root != null) Object.DestroyImmediate(root);
            }

            _report.AppendLine(_failures == 0
                ? "RESULT: ALL CHECKS PASSED"
                : "RESULT: " + _failures + " FAILURES");
            Debug.Log(_report.ToString());

            if (_failures > 0 && Application.isBatchMode) EditorApplication.Exit(2);
        }

        static void RunSuite(Transform root, string modelLabel, SurfaceType surfaceType)
        {
            SurfaceProfile profile = SurfaceProfile.For(surfaceType);
            string surfaceLabel = surfaceType == SurfaceType.Asphalt ? "Asphalt" : "Ice";

            RunLaunch(root, modelLabel, surfaceLabel, profile);
            RunBraking(root, modelLabel, surfaceLabel, profile);
            RunSteadyCircle(root, modelLabel, surfaceLabel, profile, 12f);
            RunSteadyCircle(root, modelLabel, surfaceLabel, profile, 20f);
            RunSteadyCircle(root, modelLabel, surfaceLabel, profile, 26f);
            RunStepSteer(root, modelLabel, surfaceLabel, profile, 25f);
            RunHandbrakeTurn(root, modelLabel, surfaceLabel, profile, 20f);
        }

        static void BuildGround(Transform parent)
        {
            var ground = new GameObject("AuditGround");
            ground.transform.SetParent(parent, false);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.layer = 0; // Default layer
            ground.isStatic = true;

            var box = ground.AddComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = new Vector3(2000f, 1f, 2000f);
        }

        static CarController SpawnSettledCar(Transform parent, SurfaceProfile surface, ref TestHealth health)
        {
            var pose = new Pose(new Vector3(0f, SpawnHeight, 0f), Quaternion.identity);
            var go = CarFactory.Spawn(0, "AuditCar", true, AIPersonality.Beginner, pose, parent, VehicleType.Car);

            // Remove play-mode-only components (input, AI, audio/particles).
            RemoveIfPresent<PlayerCarController>(go);
            RemoveIfPresent<AICarController>(go);
            RemoveIfPresent<CarStatusFX>(go);

            var car = go.GetComponent<CarController>();
            car.Init();
            car.ConfigureVehicle(VehicleType.Car);
            car.IsPlayer = true;
            car.ControlsEnabled = true;
            car.Surface = surface;
            car.SetSafePoint(pose.position, pose.rotation);
            car.Input.Clear();

            Physics.SyncTransforms();

            int settleSteps = Mathf.RoundToInt(SettleTime / Dt);
            var idle = new CarInput();
            for (int i = 0; i < settleSteps; i++)
            {
                if (!StepCar(car, idle, ref health)) break;
            }

            return car;
        }

        static void RemoveIfPresent<T>(GameObject go) where T : Component
        {
            var comp = go.GetComponent<T>();
            if (comp != null) Object.DestroyImmediate(comp);
        }

        static bool StepCar(CarController car, CarInput input, ref TestHealth health)
        {
            if (health.NonFinite) return false;

            car.Input = input;
            car.Step(Dt);
            Physics.Simulate(Dt);

            if (!IsFinite(car.transform.position) ||
                !IsFinite(car.Body.linearVelocity) ||
                !IsFinite(car.Body.angularVelocity) ||
                !IsFinite(car.ForwardSpeed) ||
                !IsFinite(car.LateralSpeed) ||
                !IsFinite(car.SlipFrontDeg) ||
                !IsFinite(car.SlipRearDeg) ||
                !IsFinite(car.GripUseFront) ||
                !IsFinite(car.GripUseRear) ||
                !IsFinite(car.DriftCharge))
            {
                health.NonFinite = true;
                return false;
            }

            float upY = car.transform.up.y;
            if (!IsFinite(upY))
            {
                health.NonFinite = true;
                return false;
            }

            if (upY < health.MinUpY) health.MinUpY = upY;
            if (upY < FlipUpThreshold) health.Flipped = true;

            return true;
        }

        static void AccelerateStraight(CarController car, float targetSpeed, float maxSeconds, ref TestHealth health)
        {
            int maxSteps = Mathf.RoundToInt(maxSeconds / Dt);
            var gas = new CarInput { Throttle = 1f };

            for (int i = 0; i < maxSteps; i++)
            {
                if (car.ForwardSpeed >= targetSpeed) break;
                if (!StepCar(car, gas, ref health)) break;
            }
        }

        // ---- a) Launch ----------------------------------------------------------------------
        static void RunLaunch(Transform root, string model, string surface, SurfaceProfile profile)
        {
            const string testLabel = "launch";
            var health = TestHealth.Fresh();
            CarController car = null;

            try
            {
                car = SpawnSettledCar(root, profile, ref health);

                int steps10s = Mathf.RoundToInt(10f / Dt);
                int maxSteps = Mathf.RoundToInt(20f / Dt);
                float timeTo80 = -1f;
                float speedAt10s = 0f;
                bool captured10s = false;
                var gas = new CarInput { Throttle = 1f };

                for (int i = 1; i <= maxSteps; i++)
                {
                    if (!StepCar(car, gas, ref health)) break;

                    float kmh = car.SpeedKmh;
                    if (timeTo80 < 0f && kmh >= 80f)
                        timeTo80 = i * Dt;

                    if (i == steps10s)
                    {
                        speedAt10s = kmh;
                        captured10s = true;
                    }

                    if (captured10s && timeTo80 >= 0f) break;
                }

                CheckMetricFinite(timeTo80, ref health);
                CheckMetricFinite(speedAt10s, ref health);

                string t80Str = timeTo80 >= 0f
                    ? string.Format(CultureInfo.InvariantCulture, "{0,5:F2} s    ", timeTo80)
                    : "not reached";
                string detail = string.Format(CultureInfo.InvariantCulture,
                    "t80 {0}  v10s {1,5:F1} km/h",
                    t80Str, speedAt10s);

                AppendRow(model, surface, testLabel, detail);
                ReportHealth(model, surface, testLabel, health);
            }
            finally
            {
                if (car != null) Object.DestroyImmediate(car.gameObject);
            }
        }

        // ---- b) Braking ---------------------------------------------------------------------
        static void RunBraking(Transform root, string model, string surface, SurfaceProfile profile)
        {
            const string testLabel = "brake 25 m/s";
            var health = TestHealth.Fresh();
            CarController car = null;

            try
            {
                car = SpawnSettledCar(root, profile, ref health);
                AccelerateStraight(car, 25f, 15f, ref health);

                float entrySpeed = car.ForwardSpeed;
                Vector3 startPos = car.transform.position;
                int maxSteps = Mathf.RoundToInt(20f / Dt);
                float stopTime = -1f;
                var brake = new CarInput { Throttle = -1f };

                for (int i = 1; i <= maxSteps; i++)
                {
                    if (!StepCar(car, brake, ref health)) break;

                    if (car.ForwardSpeed <= 0.05f)
                    {
                        stopTime = i * Dt;
                        break;
                    }
                }

                Vector3 delta = car.transform.position - startPos;
                delta.y = 0f;
                float stopDist = delta.magnitude;

                CheckMetricFinite(entrySpeed, ref health);
                CheckMetricFinite(stopDist, ref health);
                CheckMetricFinite(stopTime, ref health);

                string detail = stopTime >= 0f
                    ? string.Format(CultureInfo.InvariantCulture,
                        "from {0,4:F1} m/s  dist {1,5:F1} m  time {2,4:F2} s",
                        entrySpeed, stopDist, stopTime)
                    : string.Format(CultureInfo.InvariantCulture,
                        "from {0,4:F1} m/s  not stopped (dist {1,5:F1} m)",
                        entrySpeed, stopDist);

                AppendRow(model, surface, testLabel, detail);
                ReportHealth(model, surface, testLabel, health);
            }
            finally
            {
                if (car != null) Object.DestroyImmediate(car.gameObject);
            }
        }

        // ---- c) Steady circle ---------------------------------------------------------------
        static void RunSteadyCircle(Transform root, string model, string surface, SurfaceProfile profile, float targetSpeed)
        {
            string testLabel = string.Format(CultureInfo.InvariantCulture, "circle {0:F0} m/s", targetSpeed);
            var health = TestHealth.Fresh();
            CarController car = null;

            try
            {
                car = SpawnSettledCar(root, profile, ref health);
                AccelerateStraight(car, targetSpeed, 15f, ref health);

                int totalSteps = Mathf.RoundToInt(6f / Dt);
                int measureStart = Mathf.RoundToInt(3f / Dt);

                float speedSum = 0f;
                float yawDegSum = 0f;
                float latGSum = 0f;
                float maxSlipDeg = 0f;
                float slipFrontSum = 0f;
                float slipRearSum = 0f;
                float gripFrontSum = 0f;
                float gripRearSum = 0f;
                int samples = 0;
                bool spun = false;

                for (int i = 0; i < totalSteps; i++)
                {
                    float curSpeed = HorizontalSpeed(car.Body.linearVelocity);
                    float throttle = Mathf.Clamp((targetSpeed - curSpeed) * 0.6f, -1f, 1f);
                    var input = new CarInput { Throttle = throttle, Steer = 1f, Handbrake = false };

                    if (!StepCar(car, input, ref health)) break;

                    float slipDeg = BodySlipDeg(car);
                    if (slipDeg > 60f) spun = true;

                    if (i >= measureStart)
                    {
                        float speed = HorizontalSpeed(car.Body.linearVelocity);
                        float yawRad = Vector3.Dot(car.Body.angularVelocity, car.transform.up);
                        speedSum += speed;
                        yawDegSum += yawRad * Mathf.Rad2Deg;
                        latGSum += (speed * yawRad) / Gravity;
                        if (slipDeg > maxSlipDeg) maxSlipDeg = slipDeg;
                        slipFrontSum += car.SlipFrontDeg;
                        slipRearSum += car.SlipRearDeg;
                        gripFrontSum += car.GripUseFront;
                        gripRearSum += car.GripUseRear;
                        samples++;
                    }
                }

                float avgSpeed = samples > 0 ? speedSum / samples : 0f;
                float avgYawDeg = samples > 0 ? yawDegSum / samples : 0f;
                float avgLatG = samples > 0 ? latGSum / samples : 0f;
                float avgSlipFront = samples > 0 ? slipFrontSum / samples : 0f;
                float avgSlipRear = samples > 0 ? slipRearSum / samples : 0f;
                float avgGripFront = samples > 0 ? gripFrontSum / samples : 0f;
                float avgGripRear = samples > 0 ? gripRearSum / samples : 0f;

                CheckMetricFinite(avgSpeed, ref health);
                CheckMetricFinite(avgYawDeg, ref health);
                CheckMetricFinite(avgLatG, ref health);
                CheckMetricFinite(maxSlipDeg, ref health);
                CheckMetricFinite(avgSlipFront, ref health);
                CheckMetricFinite(avgSlipRear, ref health);
                CheckMetricFinite(avgGripFront, ref health);
                CheckMetricFinite(avgGripRear, ref health);

                string detail = string.Format(CultureInfo.InvariantCulture,
                    "speed {0,4:F1}  yaw {1,5:F1} deg/s  lat {2,4:F2} g  maxSlip {3,5:F1} deg  slipF/R {4,5:F1}/{5,5:F1} deg  gripF/R {6,4:F2}/{7,4:F2}{8}",
                    avgSpeed, avgYawDeg, avgLatG, maxSlipDeg, avgSlipFront, avgSlipRear, avgGripFront, avgGripRear, spun ? "  SPUN" : "");

                AppendRow(model, surface, testLabel, detail);
                ReportHealth(model, surface, testLabel, health);
            }
            finally
            {
                if (car != null) Object.DestroyImmediate(car.gameObject);
            }
        }

        // ---- d) Step steer ------------------------------------------------------------------
        static void RunStepSteer(Transform root, string model, string surface, SurfaceProfile profile, float targetSpeed)
        {
            string testLabel = string.Format(CultureInfo.InvariantCulture, "step {0:F0} m/s", targetSpeed);
            var health = TestHealth.Fresh();
            CarController car = null;

            try
            {
                car = SpawnSettledCar(root, profile, ref health);
                AccelerateStraight(car, targetSpeed, 15f, ref health);

                int steerSteps = Mathf.RoundToInt(1f / Dt);
                int releaseSteps = Mathf.RoundToInt(6f / Dt);
                int settleTailSteps = Mathf.RoundToInt(0.2f / Dt);

                float peakSlipDeg = 0f;
                var steerInput = new CarInput { Throttle = 0f, Steer = 1f, Handbrake = false };
                for (int i = 0; i < steerSteps; i++)
                {
                    if (!StepCar(car, steerInput, ref health)) break;
                    float slip = BodySlipDeg(car);
                    if (slip > peakSlipDeg) peakSlipDeg = slip;
                }

                int lastAboveStep = -1;
                float[] sampleTimes = { 0.25f, 0.5f, 1f, 2f, 4f, 6f };
                int[] sampleSteps = new int[sampleTimes.Length];
                float[] sampleYaws = new float[sampleTimes.Length];
                for (int s = 0; s < sampleTimes.Length; s++)
                    sampleSteps[s] = Mathf.RoundToInt(sampleTimes[s] / Dt);

                int lastSecStart = releaseSteps - Mathf.RoundToInt(1f / Dt);
                float lastSecMinYaw = float.PositiveInfinity;
                float lastSecMaxYaw = float.NegativeInfinity;
                bool hasLastSec = false;
                float speedAt6s = 0f;

                var straightInput = new CarInput { Throttle = 0f, Steer = 0f, Handbrake = false };
                for (int i = 0; i < releaseSteps; i++)
                {
                    if (!StepCar(car, straightInput, ref health)) break;
                    float slip = BodySlipDeg(car);
                    if (slip > peakSlipDeg) peakSlipDeg = slip;

                    float yawDeg = Vector3.Dot(car.Body.angularVelocity, car.transform.up) * Mathf.Rad2Deg;
                    if (Mathf.Abs(yawDeg) >= 5f) lastAboveStep = i;

                    int step = i + 1;
                    for (int s = 0; s < sampleSteps.Length; s++)
                    {
                        if (step == sampleSteps[s]) sampleYaws[s] = yawDeg;
                    }
                    if (step == releaseSteps)
                        speedAt6s = HorizontalSpeed(car.Body.linearVelocity);

                    if (i >= lastSecStart)
                    {
                        if (yawDeg < lastSecMinYaw) lastSecMinYaw = yawDeg;
                        if (yawDeg > lastSecMaxYaw) lastSecMaxYaw = yawDeg;
                        hasLastSec = true;
                    }
                }

                if (!hasLastSec)
                {
                    lastSecMinYaw = 0f;
                    lastSecMaxYaw = 0f;
                }

                bool settled = !health.NonFinite && lastAboveStep <= releaseSteps - settleTailSteps;
                float settleTime = settled ? (lastAboveStep + 1) * Dt : -1f;

                CheckMetricFinite(peakSlipDeg, ref health);
                CheckMetricFinite(settleTime, ref health);
                for (int s = 0; s < sampleYaws.Length; s++)
                    CheckMetricFinite(sampleYaws[s], ref health);
                CheckMetricFinite(lastSecMinYaw, ref health);
                CheckMetricFinite(lastSecMaxYaw, ref health);
                CheckMetricFinite(speedAt6s, ref health);

                string settleStr = settled
                    ? string.Format(CultureInfo.InvariantCulture, "{0,4:F2} s", settleTime)
                    : "did not settle";
                string detail = string.Format(CultureInfo.InvariantCulture,
                    "peakSlip {0,5:F1} deg  settle {1}",
                    peakSlipDeg, settleStr);

                AppendRow(model, surface, testLabel, detail);
                _report.AppendFormat(CultureInfo.InvariantCulture,
                    "    yaw deg/s  0.25s:{0:+0.0;-0.0;0.0}  0.5s:{1:+0.0;-0.0;0.0}  1s:{2:+0.0;-0.0;0.0}  2s:{3:+0.0;-0.0;0.0}  4s:{4:+0.0;-0.0;0.0}  6s:{5:+0.0;-0.0;0.0}  last1s [{6:+0.0;-0.0;0.0}, {7:+0.0;-0.0;0.0}]  v6s {8,4:F1} m/s\n",
                    sampleYaws[0], sampleYaws[1], sampleYaws[2], sampleYaws[3], sampleYaws[4], sampleYaws[5],
                    lastSecMinYaw, lastSecMaxYaw, speedAt6s);
                ReportHealth(model, surface, testLabel, health);
            }
            finally
            {
                if (car != null) Object.DestroyImmediate(car.gameObject);
            }
        }

        // ---- e) Handbrake turn --------------------------------------------------------------
        static void RunHandbrakeTurn(Transform root, string model, string surface, SurfaceProfile profile, float targetSpeed)
        {
            string testLabel = string.Format(CultureInfo.InvariantCulture, "handbrake {0:F0} m/s", targetSpeed);
            var health = TestHealth.Fresh();
            CarController car = null;

            try
            {
                car = SpawnSettledCar(root, profile, ref health);
                AccelerateStraight(car, targetSpeed, 15f, ref health);

                int holdSteps = Mathf.RoundToInt(1.5f / Dt);
                int releaseSteps = Mathf.RoundToInt(2f / Dt);

                float peakSlipDeg = 0f;
                float peakDriftCharge = car.DriftCharge;

                var handbrakeInput = new CarInput { Throttle = 0f, Steer = 1f, Handbrake = true };
                for (int i = 0; i < holdSteps; i++)
                {
                    if (!StepCar(car, handbrakeInput, ref health)) break;

                    float slip = BodySlipDeg(car);
                    if (slip > peakSlipDeg) peakSlipDeg = slip;
                    if (car.DriftCharge > peakDriftCharge) peakDriftCharge = car.DriftCharge;
                }

                var releaseInput = new CarInput { Throttle = 0f, Steer = 0f, Handbrake = false };
                for (int i = 0; i < releaseSteps; i++)
                {
                    if (!StepCar(car, releaseInput, ref health)) break;

                    float slip = BodySlipDeg(car);
                    if (slip > peakSlipDeg) peakSlipDeg = slip;
                    if (car.DriftCharge > peakDriftCharge) peakDriftCharge = car.DriftCharge;
                }

                CheckMetricFinite(peakSlipDeg, ref health);
                CheckMetricFinite(peakDriftCharge, ref health);

                string detail = string.Format(CultureInfo.InvariantCulture,
                    "peakSlip {0,5:F1} deg  driftCharge {1,4:F2}",
                    peakSlipDeg, peakDriftCharge);

                AppendRow(model, surface, testLabel, detail);
                ReportHealth(model, surface, testLabel, health);
            }
            finally
            {
                if (car != null) Object.DestroyImmediate(car.gameObject);
            }
        }

        // ---- f) Handbrake sweep -------------------------------------------------------------
        static void RunHandbrakeSweep(Transform root)
        {
            PhysicsSettings.TyreModelOverride = true;
            SurfaceProfile profile = SurfaceProfile.For(SurfaceType.Asphalt);

            float[] assists = { 0.7f, 0f };
            float[] grips = { 0.45f, 0.50f, 0.55f, 0.60f };
            float[] locks = { 0.30f, 0.40f, 0.50f };

            for (int a = 0; a < assists.Length; a++)
            {
                float assist = assists[a];
                PhysicsSettings.AssistOverride = assist;

                for (int g = 0; g < grips.Length; g++)
                {
                    for (int l = 0; l < locks.Length; l++)
                    {
                        RunHandbrakeSweepPoint(root, profile, assist, grips[g], locks[l]);
                    }
                }
            }
        }

        static void RunHandbrakeSweepPoint(Transform root, SurfaceProfile profile, float assist, float handbrakeGrip, float handbrakeLock)
        {
            var health = TestHealth.Fresh();
            CarController car = null;

            try
            {
                car = SpawnSettledCar(root, profile, ref health);
                car.TyreHandbrakeGrip = handbrakeGrip;
                car.TyreHandbrakeLock = handbrakeLock;
                AccelerateStraight(car, 20f, 15f, ref health);

                int holdSteps = Mathf.RoundToInt(1.5f / Dt);
                int releaseSteps = Mathf.RoundToInt(2f / Dt);
                int yawSampleStep = Mathf.RoundToInt(1f / Dt);

                float peakSlipDeg = 0f;
                float peakDriftCharge = car.DriftCharge;

                var handbrakeInput = new CarInput { Throttle = 0f, Steer = 1f, Handbrake = true };
                for (int i = 0; i < holdSteps; i++)
                {
                    if (!StepCar(car, handbrakeInput, ref health)) break;

                    float slip = BodySlipDeg(car);
                    if (slip > peakSlipDeg) peakSlipDeg = slip;
                    if (car.DriftCharge > peakDriftCharge) peakDriftCharge = car.DriftCharge;
                }

                float slipAtRelease = !health.NonFinite ? BodySlipDeg(car) : 0f;
                float yawAfter1s = 0f;

                var releaseInput = new CarInput { Throttle = 0f, Steer = 0f, Handbrake = false };
                for (int i = 0; i < releaseSteps; i++)
                {
                    if (!StepCar(car, releaseInput, ref health)) break;

                    float slip = BodySlipDeg(car);
                    if (slip > peakSlipDeg) peakSlipDeg = slip;
                    if (car.DriftCharge > peakDriftCharge) peakDriftCharge = car.DriftCharge;

                    if (i + 1 == yawSampleStep)
                        yawAfter1s = Mathf.Abs(Vector3.Dot(car.Body.angularVelocity, car.transform.up)) * Mathf.Rad2Deg;
                }

                CheckMetricFinite(peakSlipDeg, ref health);
                CheckMetricFinite(slipAtRelease, ref health);
                CheckMetricFinite(yawAfter1s, ref health);
                CheckMetricFinite(peakDriftCharge, ref health);

                _report.AppendFormat(CultureInfo.InvariantCulture,
                    "sweep assist {0:F1}  grip {1:F2}  lock {2:F2}  peakSlip {3,5:F1} deg  slipAt1.5s {4,5:F1} deg  yawAfter1s {5,5:F1} deg/s  driftCharge {6,4:F2}\n",
                    assist, handbrakeGrip, handbrakeLock, peakSlipDeg, slipAtRelease, yawAfter1s, peakDriftCharge);

                string sweepLabel = string.Format(CultureInfo.InvariantCulture, "sweep g{0:F2} l{1:F2}", handbrakeGrip, handbrakeLock);
                ReportHealth(assist > 0f ? "Tyre" : "TyreNoAssist", "Asphalt", sweepLabel, health);
            }
            finally
            {
                if (car != null) Object.DestroyImmediate(car.gameObject);
            }
        }

        // ---- helpers ------------------------------------------------------------------------
        static float HorizontalSpeed(Vector3 v)
        {
            return Mathf.Sqrt(v.x * v.x + v.z * v.z);
        }

        static float BodySlipDeg(CarController car)
        {
            Vector3 v = car.Body.linearVelocity;
            float fwd = Vector3.Dot(v, car.transform.forward);
            float lat = Vector3.Dot(v, car.transform.right);
            if (fwd * fwd + lat * lat < 0.25f) return 0f;
            return Mathf.Abs(Mathf.Atan2(lat, fwd)) * Mathf.Rad2Deg;
        }

        static bool IsFinite(float v)
        {
            return !float.IsNaN(v) && !float.IsInfinity(v);
        }

        static bool IsFinite(Vector3 v)
        {
            return IsFinite(v.x) && IsFinite(v.y) && IsFinite(v.z);
        }

        static void CheckMetricFinite(float v, ref TestHealth health)
        {
            if (!IsFinite(v)) health.NonFinite = true;
        }

        static void AppendRow(string model, string surface, string testLabel, string detail)
        {
            _report.AppendFormat(CultureInfo.InvariantCulture,
                "{0,-12}  {1,-7}  {2,-16}  {3}\n",
                model, surface, testLabel, detail);
        }

        static void ReportHealth(string model, string surface, string testLabel, TestHealth health)
        {
            if (health.NonFinite)
            {
                _failures++;
                _report.AppendFormat(CultureInfo.InvariantCulture,
                    "FAIL     {0,-12}  {1,-7}  {2,-16}  NaN or Infinity detected\n",
                    model, surface, testLabel);
            }

            if (health.Flipped)
            {
                _failures++;
                _report.AppendFormat(CultureInfo.InvariantCulture,
                    "FAIL     {0,-12}  {1,-7}  {2,-16}  car flipped (min up.y = {3:F2})\n",
                    model, surface, testLabel, health.MinUpY);
            }
        }
    }
}
