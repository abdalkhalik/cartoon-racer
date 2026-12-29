using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using CartoonRacer;
using UnityEditor;
using UnityEngine;

namespace CartoonRacerEditor
{
    /// <summary>
    /// Headless test of the vehicle list and the paid vehicles: models and nodes in every look,
    /// hands and feet, bolt-on parts, size, effect places, brake lamps, choosing and buying, what each
    /// number of their character does while driving, and the engine sounds.
    /// Prints one MACHINESCHECK PASS/FAIL line per check with the measured values, exits 1 on failure.
    /// </summary>
    public static class MachinesCheck
    {
        const float Dt = 0.02f;
        const string TestPrefix = "machinestest_";
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        static int _passed;
        static int _failed;

        /// <summary>The nodes that the game moves or lights, per modern vehicle.</summary>
        static readonly Dictionary<MachineId, string[]> NodesOf = new Dictionary<MachineId, string[]>
        {
            { MachineId.TukTuk, new[] { "body", "bars", "wheelF", "wheelRR", "wheelRL", "tail" } },
            { MachineId.MonsterTruck, new[] { "body", "wheelFR", "wheelFL", "wheelRR", "wheelRL", "steer", "tail" } },
            { MachineId.Kart, new[] { "body", "wheelFR", "wheelRR", "wheelFL", "wheelRL", "steer", "tail" } },
            { MachineId.IceVan, new[] { "body", "wheelFR", "wheelFL", "wheelRR", "wheelRL", "steer", "tail" } },
            { MachineId.Snowmobile, new[] { "body", "tread", "skis", "bars", "tail" } },
            { MachineId.Airboat, new[] { "body", "prop", "steer", "tail" } },
            { MachineId.Quffa, new[] { "body", "steer", "tail" } },
            { MachineId.Helicopter, new[] { "body", "rotor", "rotor2", "steer", "tail" } },
            { MachineId.Hypercar, new[] { "body", "steer", "wheelFL", "wheelFR", "wheelRL", "wheelRR", "tail" } },
            { MachineId.Superbike, new[] { "body", "swing", "fork", "wheelF", "wheelR", "tail" } },
            { MachineId.Hydrofoil, new[] { "body", "steer", "prop", "tail" } },
            { MachineId.SportJet, new[] { "body", "prop", "ailL", "ailR", "rudder", "elevator", "stick", "gear", "tail" } },
            { MachineId.RaceTank, new[] { "body", "turret", "barrel", "w0", "w1", "w2", "w3", "w4", "w5", "tail" } }
        };

        enum TestLook { Light, Normal, Real }

        [MenuItem("Tools/Cartoon Racer/Run Machines Check")]
        public static void Run()
        {
            _passed = 0;
            _failed = 0;

            SimulationMode prevSim = Physics.simulationMode;
            float? prevAssist = PhysicsSettings.AssistOverride;
            float? prevWaterClock = WaterSurface.ManualClock;
            LookTier? prevLook = LookSettings.Override;
            Physics.simulationMode = SimulationMode.Script;

            try
            {
                RunCheck("list", CheckList);
                RunCheck("models_and_nodes", CheckModels);
                RunCheck("hands_and_feet", CheckHandsAndFeet);
                RunCheck("bolt_on_parts", CheckParts);
                RunCheck("size", CheckSize);
                RunCheck("lid_inside_the_hull", CheckLids);
                RunCheck("effect_places", CheckEffectPlaces);
                RunCheck("brake_lamps_and_landing_gear", CheckLampsAndGear);
                RunCheck("choosing_and_buying", CheckChoosing);
                RunCheck("first_start_keeps_the_car", CheckFirstStart);
                RunCheck("a_rival_shows_it", CheckRivals);
                RunCheck("character_numbers", CheckCharacterNumbers);
                RunCheck("character_on_levels", CheckCharacterOnLevels);
                RunCheck("rescue_from_behind_the_wall", CheckBehindTheWall);
                RunCheck("laps_count_by_the_road", CheckGates);
                RunCheck("back_up_where_it_fell", CheckFalls);
                RunCheck("engine_sounds", CheckSounds);
                RunCheck("draft_boundaries", CheckDraft);
            }
            finally
            {
                Machines.Force(null);
                Machines.SetTestKeyPrefix(null);
                SetLook(TestLook.Normal);
                LookSettings.Override = prevLook;
                PhysicsSettings.AssistOverride = prevAssist;
                WaterSurface.ClearTrackField();
                WaterWakeMarks.ClearWakeField();
                WaterSurface.ManualClock = prevWaterClock;
                Physics.simulationMode = prevSim;
            }

            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "MACHINESCHECK SUMMARY passed={0} failed={1}", _passed, _failed));

            if (Application.isBatchMode)
                EditorApplication.Exit(_failed == 0 ? 0 : 1);
        }

        static void RunCheck(string name, Func<string> body)
        {
            try
            {
                string detail = body();
                _passed++;
                Debug.Log("MACHINESCHECK PASS " + name + " | " + detail);
            }
            catch (Exception e)
            {
                _failed++;
                Debug.LogError("MACHINESCHECK FAIL " + name + " | " + e.Message + "\n" + e.StackTrace);
            }
        }

        static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        /// <summary>Fails with every problem of a check at once, so one run shows them all.</summary>
        static void AssertNone(List<string> problems, IEnumerable<string> lines)
        {
            if (problems.Count > 0)
                throw new Exception(string.Join(" || ", problems) + " ### all: " + string.Join("; ", lines));
        }

        static string F(string format, params object[] values)
        {
            return string.Format(CultureInfo.InvariantCulture, format, values);
        }

        // ---- helpers --------------------------------------------------------------------------

        static IEnumerable<MachineInfo> Modern()
        {
            foreach (MachineInfo m in Machines.All)
                if (m.IsModern) yield return m;
        }

        /// <summary>A vehicle type of the family; for boats the fast one.</summary>
        static VehicleType TypeOf(VehicleFamily family)
        {
            switch (family)
            {
                case VehicleFamily.Bike: return VehicleType.Bike;
                case VehicleFamily.Boat: return VehicleType.Speedboat;
                case VehicleFamily.Plane: return VehicleType.Plane;
                case VehicleFamily.Tank: return VehicleType.Tank;
                default: return VehicleType.Car;
            }
        }

        static void SetLook(TestLook look)
        {
            LookSettings.Override = look == TestLook.Light ? LookTier.Classic : LookTier.Balanced;
            // The photo textures may be missing without a graphics card; the model names only need the flag.
            typeof(RealLook).GetProperty("Active").GetSetMethod(true).Invoke(null, new object[] { look == TestLook.Real });
        }

        static CarVisual Build(VehicleType vehicle, MachineId id, bool hi, out GameObject root, string riderId = null)
        {
            root = new GameObject("MachinesCheck_" + id);
            DriverVisualBuilder.NextRiderId = riderId ?? RiderCatalog.Selected;
            DriverVisualBuilder.NextRiderHi = hi;
            DriverVisualBuilder.NextVehicleType = vehicle;
            try { return MachineVisuals.Create(root.transform, Palette.BodyColor(0), vehicle, id); }
            finally
            {
                DriverVisualBuilder.NextRiderId = null;
                DriverVisualBuilder.NextRiderHi = true;
                DriverVisualBuilder.NextVehicleType = null;
            }
        }

        static void Discard(GameObject root)
        {
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
        }

        /// <summary>Box round the solid parts in the space of the vehicle, without driver and landing gear.</summary>
        static Bounds BoxOf(CarVisual visual, Transform space, bool withGear = false)
        {
            bool any = false;
            var box = new Bounds();
            foreach (MeshRenderer mr in visual.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!withGear && visual.LandingGear != null && mr.transform.IsChildOf(visual.LandingGear)) continue;
                if (visual.PropBlurDisc != null && mr.transform.IsChildOf(visual.PropBlurDisc.transform)) continue;
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Bounds b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents,
                        new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    Vector3 p = space.InverseTransformPoint(mr.transform.TransformPoint(corner));
                    if (!any) { box = new Bounds(p, Vector3.zero); any = true; }
                    else box.Encapsulate(p);
                }
            }
            Assert(any, "nothing to measure");
            return box;
        }

        // ---- 1. the list ----------------------------------------------------------------------

        static string CheckList()
        {
            var keys = new HashSet<string>();
            var names = new HashSet<string>();
            foreach (MachineInfo m in Machines.All)
            {
                Assert(keys.Add(m.Key) && names.Add(m.Name), "key or name used twice: " + m.Key);
                Assert(Machines.Find(m.Key) == m && Machines.Info(m.Id) == m, "lookup of " + m.Key);
                Assert(Machines.At(m.Family, Machines.IndexInFamily(m.Id)) == m, "place of " + m.Key + " in its family");
                Assert(m.Name.Length <= 14 && m.Line.Length <= 64 && m.Line.EndsWith("."), "texts of " + m.Key);
            }
            Assert(Machines.Find("nonsense") == null && Machines.Find("") == null, "unknown keys must give nothing");

            for (int f = 0; f < Upgrades.FamilyCount; f++)
            {
                var family = (VehicleFamily)f;
                int n = Machines.CountIn(family), modern = 0;
                for (int i = 0; i < n; i++) if (Machines.At(family, i).IsModern) modern++;
                Assert(modern == new[] { 5, 2, 3, 2, 1 }[f] && n == new[] { 9, 3, 4, 3, 2 }[f], family + " has " + n + " vehicles, " + modern + " modern");
                Assert(Machines.At(family, -1) == Machines.At(family, n - 1) && Machines.At(family, n) == Machines.At(family, 0),
                    family + " does not go round");
                Assert(!Machines.At(family, 0).IsModern && Machines.Info(Machines.ModernOf(family)).Family == family, family.ToString());
            }

            foreach (VehicleType v in Enum.GetValues(typeof(VehicleType)))
                for (int paint = 0; paint < Palette.CarBody.Length; paint++)
                {
                    MachineId id = Machines.DefaultFor(v, paint);
                    Assert(Machines.Fits(id, v) && !Machines.Info(id).IsModern, "default for " + v + " in paint " + paint);
                    if (v == VehicleType.Car)
                        Assert(Machines.ArchetypeOf(id) == CarArchetypes.ForIndex(paint), "paint " + paint + " lost its car");
                }
            return Machines.All.Length + " vehicles";
        }

        // ---- 2. models ------------------------------------------------------------------------

        static string CheckModels()
        {
            var seen = new List<string>();
            foreach (MachineInfo m in Modern())
            {
                VehicleType vehicle = TypeOf(m.Family);
                string line = m.Key;
                foreach (TestLook look in Enum.GetValues(typeof(TestLook)))
                {
                    SetLook(look);
                    foreach (bool hi in new[] { true, false })
                    {
                        GameObject root;
                        CarVisual v = Build(vehicle, m.Id, hi, out root);
                        try
                        {
                            string where = m.Key + " " + look + (hi ? " hi" : " lo");
                            Assert(v != null && v.CraftedMachineName == m.Key, where + " built " + (v != null ? v.CraftedMachineName : "nothing"));
                            Assert(v.Machine == m.Id, where + " does not know which vehicle it is");
                            foreach (string node in NodesOf[m.Id])
                                Assert(v.CraftedMachine.Node(node) != null, where + " has no node " + node);
                            Assert(v.Rider != null && v.Rider.HasSeat, where + " has no seated driver");

                            string file = v.CraftedMachine.Asset.Name;
                            string want = "Machine_" + m.Key + (look == TestLook.Real ? "_real" : "")
                                        + (hi && look != TestLook.Light ? "_hi" : "_lo");
                            Assert(file == want, where + " uses " + file + " instead of " + want);

                            int tris = 0;
                            foreach (MeshRenderer mr in v.CraftedMachine.Renderers)
                                if (mr != null) tris += (int)(mr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3);
                            Assert(tris > 4000 && tris < 45000, where + " has " + tris + " triangles");
                            if (look == TestLook.Real) line += F(" {0:0.0}k", tris / 1000f);
                        }
                        finally { Discard(root); }
                    }
                }
                seen.Add(line);
            }

            // Asking for a vehicle of another family gives the old one of the right family.
            GameObject wrongRoot;
            CarVisual wrong = Build(VehicleType.Bike, MachineId.Hypercar, true, out wrongRoot);
            try { Assert(wrong.Machine == MachineId.Scrambler, "a hypercar on a bike level gave " + wrong.Machine); }
            finally { Discard(wrongRoot); }
            SetLook(TestLook.Normal);
            return string.Join(", ", seen);
        }

        // ---- 3. hands and feet ----------------------------------------------------------------

        /// <summary>Largest distance (m) between the two hands or the two feet and the places where they belong.</summary>
        static void LimbErrors(RiderRig rig, bool driving, out float hands, out float feet)
        {
            Type t = typeof(RiderRig);
            var seat = (RiderSeat)t.GetField("_seat", Hidden).GetValue(rig);
            var bones = (Transform[])t.GetField("_bones", Hidden).GetValue(rig);
            float scale = Mathf.Max(0.1f, Mathf.Abs(rig.transform.lossyScale.y));
            bool rim = RealLook.Active && seat.DefaultVehicle == VehicleType.Car && (bool)t.GetField("_hasRealWheel", Hidden).GetValue(rig);
            var wheel = (Transform)t.GetField("_realSteerWheel", Hidden).GetValue(rig);
            string[] binds = { "_armBindL", "_armBindR", "_legBindL", "_legBindR" };
            string[] ends = { "_handL", "_handR", "_footL", "_footR" };
            Transform[] targets = { seat.HandLeftTarget, seat.HandRightTarget, seat.FootLeftTarget, seat.FootRightTarget };
            Vector3[] places = { seat.HandLeftPos, seat.HandRightPos, seat.FootLeftPos, seat.FootRightPos };
            var error = new float[4];
            for (int i = 0; i < 4; i++)
            {
                object bind = t.GetField(binds[i], Hidden).GetValue(rig);
                var toBind = (Quaternion)bind.GetType().GetField("InvBindEnd").GetValue(bind);
                var tip = (Vector3)bind.GetType().GetField("JointToTargetCanonical").GetValue(bind);
                Transform bone = bones[(int)t.GetField(ends[i], Hidden).GetValue(rig)];
                Vector3 now = bone.position + bone.rotation * Quaternion.Inverse(toBind) * (tip * scale);
                Transform space = targets[i] != null ? targets[i] : seat.Space;
                error[i] = Vector3.Distance(now, space.TransformPoint(places[i]));
                if (!rim || i > 1) continue;

                // In the real look a car driver holds the rim itself, wherever it has turned to.
                Vector3 p = wheel.InverseTransformPoint(now);
                var axis = (Vector3)t.GetField("_realSteerAxis", Hidden).GetValue(rig);
                float along = Vector3.Dot(p, axis), out_ = (p - axis * along).magnitude - (float)t.GetField("_realRimRadius", Hidden).GetValue(rig);
                error[i] = Mathf.Sqrt(along * along + out_ * out_) * wheel.lossyScale.y;
            }
            // The right hand of a car driver may be changing gears.
            hands = !seat.UseArmIK ? 0f : rim && driving ? error[0] : Mathf.Max(error[0], error[1]);
            feet = seat.UseLegIK ? Mathf.Max(error[2], error[3]) : 0f;
        }

        static void Pose(CarVisual visual, RiderState state, float speed, float seconds)
        {
            MethodInfo evaluate = typeof(RiderRig).GetMethod("EvaluatePose", Hidden);
            var step = new object[] { Dt };
            for (float t = 0f; t < seconds; t += Dt)
            {
                visual.UpdateWheels(speed, state.Steer, Dt);
                visual.UpdateDriver(in state, Dt);
                evaluate.Invoke(visual.Rider, step);
            }
        }

        static string CheckHandsAndFeet()
        {
            var lines = new List<string>();
            var bad = new List<string>();
            foreach (MachineInfo m in Machines.All)
            {
                VehicleType vehicle = TypeOf(m.Family);
                float worstHand = 0f, worstFoot = 0f, restHand = 0f, restFoot = 0f;
                foreach (var rider in RiderCatalog.All)
                {
                    foreach (TestLook look in new[] { TestLook.Normal, TestLook.Real })
                    {
                        SetLook(look);
                        GameObject root;
                        CarVisual v = Build(vehicle, m.Id, true, out root, rider.Id);
                        try
                        {
                            float h, f;
                            LimbErrors(v.Rider, false, out h, out f);
                            restHand = Mathf.Max(restHand, h);
                            restFoot = Mathf.Max(restFoot, f);
                            var states = new[]
                            {
                                new RiderState { Vehicle = vehicle, SpeedFactor = 1f, Throttle = 1f },
                                new RiderState { Vehicle = vehicle, SpeedFactor = 0.8f, Throttle = 1f, Steer = 1f, LeanDeg = 38f },
                                new RiderState { Vehicle = vehicle, SpeedFactor = 0.8f, Throttle = 1f, Steer = -1f, LeanDeg = -38f }
                            };
                            foreach (RiderState s in states)
                            {
                                Pose(v, s, s.SpeedFactor * 30f, 0.8f);
                                LimbErrors(v.Rider, true, out h, out f);
                                worstHand = Mathf.Max(worstHand, h);
                                worstFoot = Mathf.Max(worstFoot, f);
                            }
                        }
                        finally { Discard(root); }
                    }
                }
                lines.Add(F("{0} rest {1:0.0}/{2:0.0} driving {3:0.0}/{4:0.0} cm", m.Key,
                    restHand * 100f, restFoot * 100f, worstHand * 100f, worstFoot * 100f));
                if (!m.IsModern) continue;
                if (restHand > 0.03f || restFoot > 0.03f) bad.Add("sitting still: " + lines[lines.Count - 1]);
                if (worstHand > 0.06f || worstFoot > 0.06f) bad.Add("driving: " + lines[lines.Count - 1]);
            }
            SetLook(TestLook.Normal);
            AssertNone(bad, lines);
            return string.Join("; ", lines);
        }

        // ---- 4. bolt-on parts -----------------------------------------------------------------

        static string CheckParts()
        {
            var lines = new List<string>();
            foreach (MachineInfo m in Modern())
            {
                VehicleType vehicle = TypeOf(m.Family);
                float furthest = 0f;
                foreach (TestLook look in Enum.GetValues(typeof(TestLook)))
                {
                    SetLook(look);
                    foreach (bool hi in new[] { true, false })
                    {
                        GameObject root;
                        CarVisual v = Build(vehicle, m.Id, hi, out root);
                        try
                        {
                            Bounds bare = BoxOf(v, root.transform);
                            int none = v.GetComponentsInChildren<MeshRenderer>(true).Length;
                            for (int kind = 0; kind < 4; kind++)
                            {
                                int before = none;
                                for (int level = 1; level <= 3; level++)
                                {
                                    UpgradeParts.Apply(v, kind == 0 ? level : 0, kind == 1 ? level : 0,
                                                       kind == 2 ? level : 0, kind == 3 ? level : 0);
                                    int now = v.GetComponentsInChildren<MeshRenderer>(true).Length;
                                    Assert(now > before, F("{0} {1} kind {2} level {3} shows nothing new", m.Key, look, kind, level));
                                    before = now;
                                }
                                Bounds with = BoxOf(v, root.transform);
                                float out_ = Mathf.Max(
                                    Mathf.Max(bare.min.x - with.min.x, with.max.x - bare.max.x),
                                    Mathf.Max(bare.min.z - with.min.z, with.max.z - bare.max.z));
                                float up = Mathf.Max(bare.min.y - with.min.y, with.max.y - bare.max.y);
                                furthest = Mathf.Max(furthest, Mathf.Max(out_, up));
                                Assert(out_ < 0.35f && up < 0.60f, F("{0} kind {1} sticks out {2:0.00} m, up or down {3:0.00} m", m.Key, kind, out_, up));
                                Assert(vehicle.IsWater() || vehicle == VehicleType.Plane || with.min.y > -0.03f,
                                    F("{0} kind {1} reaches {2:0.00} m under the road", m.Key, kind, with.min.y));
                            }
                            v.ClearUpgradeParts();
                            Assert(v.GetComponentsInChildren<MeshRenderer>(true).Length == none, m.Key + " keeps parts after they were cleared");
                        }
                        finally { Discard(root); }
                    }
                }
                lines.Add(F("{0} +{1:0.00} m", m.Key, furthest));
            }
            SetLook(TestLook.Normal);
            return "all 12 parts each, sticking out at most: " + string.Join(", ", lines);
        }

        // ---- 5. size --------------------------------------------------------------------------

        static string CheckSize()
        {
            SetLook(TestLook.Real);
            var lines = new List<string>();
            var bad = new List<string>();
            foreach (MachineInfo m in Modern())
            {
                var old = new Vector3(0f, 0f, 0f);
                foreach (MachineInfo c in Machines.All)
                {
                    if (c.Family != m.Family || c.IsModern) continue;
                    foreach (VehicleType type in Enum.GetValues(typeof(VehicleType)))
                    {
                        if (Upgrades.FamilyOf(type) != m.Family) continue;
                        GameObject r;
                        CarVisual cv = Build(type, c.Id, true, out r);
                        try { old = Vector3.Max(old, BoxOf(cv, r.transform, true).size); }
                        finally { Discard(r); }
                    }
                }
                GameObject root;
                CarVisual v = Build(TypeOf(m.Family), m.Id, true, out root);
                try
                {
                    Bounds b = BoxOf(v, root.transform);
                    lines.Add(F("{0} {1:0.00} x {2:0.00} m (old up to {3:0.00} x {4:0.00}), middle {5:0.00} {6:0.00}",
                        m.Key, b.size.x, b.size.z, old.x, old.z, b.center.x, b.center.z));
                    if (Mathf.Abs(b.center.x) > 0.08f || Mathf.Abs(b.center.z) > 0.35f) bad.Add("not in the middle: " + lines[lines.Count - 1]);
                    float under = m.Id == MachineId.Hydrofoil ? 0.55f : 0f;   // its wings are under the water
                    float probe = m.Id == MachineId.SportJet ? 0.30f : 0f;    // the thin needle on the nose
                    if (b.size.x > old.x + 0.30f + under || b.size.z > old.z + 0.60f + probe) bad.Add("too big: " + lines[lines.Count - 1]);

                    if (m.Family != VehicleFamily.Boat && m.Family != VehicleFamily.Plane && Mathf.Abs(b.min.y) > 0.04f)
                        bad.Add(F("{0} stands {1:0.000} m off the road", m.Key, b.min.y));
                }
                finally { Discard(root); }
            }
            SetLook(TestLook.Normal);
            AssertNone(bad, lines);
            return string.Join("; ", lines);
        }

        // ---- 6. effect places -----------------------------------------------------------------

        static string CheckEffectPlaces()
        {
            SetLook(TestLook.Real);
            foreach (MachineInfo m in Modern())
            {
                GameObject root;
                CarVisual v = Build(TypeOf(m.Family), m.Id, true, out root);
                try
                {
                    Bounds box = BoxOf(v, v.EffectFrame);
                    box.Expand(0.36f);   // 18 cm on every side: smoke starts just behind the pipe
                    Assert(v.EffectFrame == v.Root, m.Key + " leaves its smoke behind when it leans");
                    var places = new List<Vector3>();
                    if (m.Family != VehicleFamily.Boat && m.Family != VehicleFamily.Plane) places.Add(v.SparkAt);
                    foreach (Vector3 p in places)
                        Assert(box.Contains(p), F("{0}: an effect starts at {1} outside {2}", m.Key, p, box));
                }
                finally { Discard(root); }
            }
            SetLook(TestLook.Normal);
            return "all inside the models; " + CheckPipes();
        }

        /// <summary>Flames start at the end of a pipe and lines at a lamp: something of the model has to be right there.</summary>
        static string CheckPipes()
        {
            var bad = new List<string>();
            float most = 0f;
            foreach (TestLook look in new[] { TestLook.Normal, TestLook.Real })
            {
                SetLook(look);
                foreach (MachineInfo m in Machines.All)
                {
                    int kinds = m.Id == MachineId.ClassicBoats ? 2 : 1;
                    for (int k = 0; k < kinds; k++)
                    {
                        VehicleType type = kinds == 2 ? (k == 0 ? VehicleType.Boat : VehicleType.Speedboat) : TypeOf(m.Family);
                        GameObject root;
                        CarVisual v = Build(type, m.Id, true, out root);
                        try
                        {
                            BoostLook.Plan plan = BoostLook.PlanFor(m.Id, type, v);
                            Assert(v.CraftedMachine.Node("body").localPosition == Vector3.zero, m.Key + ": the body of the model does not stand at zero");
                            float pipe = plan.NoPipe ? 0f : FromModel(v, plan.Pipe);
                            float line = plan.Kind == BoostLook.LineKind.Water ? 0f : FromModel(v, plan.Line);
                            most = Mathf.Max(most, pipe, line);
                            // The flame starts in the middle of the opening, so half a pipe away from the metal (the jet has the widest).
                            if (pipe > .17f || line > .16f) bad.Add(F("{0} {1} {2}: pipe {3:0.00} m, line {4:0.00} m from the model", look, m.Key, type, pipe, line));
                        }
                        finally { Discard(root); }
                    }
                }
            }
            SetLook(TestLook.Normal);
            AssertNone(bad, new List<string>());
            return F("pipes and lamps at most {0:0.00} m from the model", most);
        }

        /// <summary>
        /// The invisible lid of an open boat keeps the sea out. Where it reaches past the hull, the water behind it is
        /// missing and the pale background shows: the round coracle once carried the lid of the long riverboat.
        /// </summary>
        static string CheckLids()
        {
            SetLook(TestLook.Normal);
            foreach (MachineId id in new[] { MachineId.Quffa, MachineId.Airboat })
            {
                GameObject root;
                CarVisual v = Build(TypeOf(VehicleFamily.Boat), id, true, out root);
                try
                {
                    Transform chassis = v.Root.Find("Chassis");
                    Assert(chassis != null, id + " has no chassis");
                    var hull = new List<Vector3>();
                    foreach (CraftedSection part in v.CraftedMachine.Asset.Sections)
                        foreach (Vector3 p in part.Positions)
                            hull.Add(v.Root.InverseTransformPoint(chassis.TransformPoint(p)));
                    foreach (Vector3 edge in CarVisual.LidOf(id))
                    {
                        float half = 0f, bow = -9f, stern = 9f;
                        foreach (Vector3 p in hull)
                        {
                            if (Mathf.Abs(p.y - edge.y) > .3f) continue;
                            if (Mathf.Abs(p.z - edge.z) < .15f) half = Mathf.Max(half, Mathf.Abs(p.x));
                            bow = Mathf.Max(bow, p.z);
                            stern = Mathf.Min(stern, p.z);
                        }
                        Assert(edge.x <= half && edge.z < bow && edge.z > stern,
                            F("{0}: lid {1:0.00} m wide at {2:0.00} m, hull {3:0.00} m wide, from {4:0.00} to {5:0.00} m", id, edge.x, edge.z, half, stern, bow));
                    }
                }
                finally { Discard(root); }
            }
            return "coracle and airboat";
        }

        /// <summary>The meshes in use cannot be read, but the model files keep their points.</summary>
        static float FromModel(CarVisual visual, Vector3 place)
        {
            float best = 9999f;
            foreach (CraftedSection part in visual.CraftedMachine.Asset.Sections)
                foreach (Vector3 p in part.Positions)
                    best = Mathf.Min(best, (p - place).sqrMagnitude);
            return Mathf.Sqrt(best);
        }

        // ---- 7. brake lamps, landing gear -----------------------------------------------------

        static string CheckLampsAndGear()
        {
            foreach (TestLook look in Enum.GetValues(typeof(TestLook)))
            {
                SetLook(look);
                foreach (MachineInfo m in Machines.All)
                {
                    GameObject root;
                    CarVisual v = Build(TypeOf(m.Family), m.Id, true, out root);
                    try
                    {
                        Assert((v.LandingGear != null) == (m.Id == MachineId.SportJet), m.Key + " and its landing gear");
                        Assert(v.Foils == (m.Id == MachineId.Hydrofoil), m.Key + " and its foils");
                        if (!m.IsModern) continue;

                        Transform tail = v.CraftedMachine.Node("tail");
                        Assert(v.CraftedGlowBrakeRenderers.Length >= 1, m.Key + " has no brake lamps");
                        foreach (MeshRenderer mr in v.CraftedGlowBrakeRenderers)
                            Assert(mr.transform.IsChildOf(tail), m.Key + ": braking also changes " + mr.name);

                        if (v.LandingGear == null) continue;
                        Assert(!v.LandingGear.gameObject.activeSelf, "the jet flies with its wheels out");
                        v.ShowLandingGear(true);
                        Assert(v.LandingGear.gameObject.activeSelf, "the jet has no wheels in the garage");
                    }
                    finally { Discard(root); }
                }
            }
            SetLook(TestLook.Normal);
            return "only the tail lamps brighten; only the jet has wheels to fold";
        }

        // ---- 8. choosing and buying -----------------------------------------------------------

        /// <summary>Runs a test with its own saved vehicles and gives the coins and paints back afterwards.</summary>
        static void WithTestSave(Action body)
        {
            string wallet = (string)typeof(Wallet).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            string garage = (string)typeof(Garage).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            bool hadWallet = PlayerPrefs.HasKey(wallet), hadGarage = PlayerPrefs.HasKey(garage);
            int coins = PlayerPrefs.GetInt(wallet, 0), paints = PlayerPrefs.GetInt(garage, 0);
            try
            {
                ClearTestKeys();
                body();
            }
            finally
            {
                ClearTestKeys();
                Machines.SetTestKeyPrefix(null);
                if (hadWallet) PlayerPrefs.SetInt(wallet, coins); else PlayerPrefs.DeleteKey(wallet);
                if (hadGarage) PlayerPrefs.SetInt(garage, paints); else PlayerPrefs.DeleteKey(garage);
                PlayerPrefs.Save();
            }
        }

        static void SetCoins(int coins)
        {
            PlayerPrefs.SetInt((string)typeof(Wallet).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null), coins);
        }

        static void SetOwnedPaints(int bits)
        {
            PlayerPrefs.SetInt((string)typeof(Garage).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null), bits);
        }

        static void ClearTestKeys()
        {
            foreach (string family in new[] { "car", "bike", "boat", "plane", "tank" })
                PlayerPrefs.DeleteKey(TestPrefix + "machine_" + family);
            foreach (MachineInfo m in Machines.All) PlayerPrefs.DeleteKey(TestPrefix + "own_" + m.Key);
            PlayerPrefs.DeleteKey(TestPrefix + "paint");
        }

        static string CheckChoosing()
        {
            WithTestSave(() =>
            {
                Machines.SetTestKeyPrefix(TestPrefix);
                SetCoins(0);
                foreach (MachineInfo m in Modern())
                {
                    Assert(!Machines.Owns(m.Id) && !Machines.Select(m.Id), m.Key + " can be picked without buying");
                    Assert(!Machines.TryBuy(m.Id), m.Key + " can be bought without coins");
                    SetCoins(m.Price - 1);
                    Assert(!Machines.TryBuy(m.Id) && Wallet.Points == m.Price - 1, m.Key + " is one coin too cheap");
                    SetCoins(m.Price + 7);
                    Assert(Machines.TryBuy(m.Id) && Wallet.Points == 7, m.Key + " took a wrong price");
                    Assert(Machines.Owns(m.Id) && Machines.Selected(m.Family) == m.Id, m.Key + " is not picked after buying");
                    Assert(Machines.TryBuy(m.Id) && Wallet.Points == 7, m.Key + " was paid twice");
                    Assert(Machines.ForPlayer(TypeOf(m.Family), 0) == m.Id, m.Key + " does not start in the race");
                }

                var last = new Dictionary<VehicleFamily, MachineId>();
                foreach (MachineInfo m in Modern()) last[m.Family] = m.Id;
                Machines.SetTestKeyPrefix(TestPrefix);   // read everything again, like a new start of the game
                foreach (MachineInfo m in Modern())
                    Assert(Machines.Owns(m.Id) && Machines.Selected(m.Family) == last[m.Family], m.Key + " was forgotten");
                Assert(Machines.Select(MachineId.Pip) && Machines.Selected(VehicleFamily.Car) == MachineId.Pip, "going back to an old car");
                Assert(Machines.Selected(VehicleFamily.Bike) == MachineId.Snowmobile, "picking a car changed the bike");

                // A broken save, a vehicle of another family and one that is not owned count as the first one.
                PlayerPrefs.SetString(TestPrefix + "machine_bike", "nonsense");
                PlayerPrefs.SetString(TestPrefix + "machine_boat", "hypercar");
                PlayerPrefs.DeleteKey(TestPrefix + "own_heli");
                Machines.SetTestKeyPrefix(TestPrefix);
                Assert(Machines.Selected(VehicleFamily.Bike) == MachineId.Scrambler, "nonsense key");
                Assert(Machines.Selected(VehicleFamily.Boat) == MachineId.ClassicBoats, "vehicle of another family");
                Assert(Machines.Selected(VehicleFamily.Plane) == MachineId.StuntPlane, "vehicle that is not owned");

                Machines.Force("jet, superbike");
                Assert(Machines.ForPlayer(VehicleType.Plane, 0) == MachineId.SportJet
                    && Machines.ForPlayer(VehicleType.Bike, 0) == MachineId.Superbike
                    && Machines.ForPlayer(VehicleType.Car, 0) == MachineId.Pip, "test switch");
                Machines.Force(null);
                Assert(PlayerPrefs.GetString(TestPrefix + "machine_bike", "") == "nonsense", "the test switch saved something");

                // An automated run drives the old vehicles, whatever is picked.
                Machines.SetTestKeyPrefix(null);
                Assert(Machines.ForPlayer(VehicleType.Car, 3) == MachineId.Buggy
                    && Machines.ForPlayer(VehicleType.Tank, 0) == MachineId.PaintTank, "automated run");
            });
            return "prices, picking, broken saves, test switch";
        }

        static string CheckFirstStart()
        {
            WithTestSave(() =>
            {
                for (int paint = 0; paint < Palette.CarBody.Length; paint++)
                    foreach (bool owned in new[] { true, false })
                    {
                        ClearTestKeys();
                        SetOwnedPaints(owned ? 0xFF : 0);
                        PlayerPrefs.SetInt(TestPrefix + "paint", paint);
                        MachineId want = Machines.DefaultFor(VehicleType.Car, owned || Garage.Owns(paint) ? paint : 0);
                        Machines.SetTestKeyPrefix(TestPrefix);
                        Assert(Machines.Selected(VehicleFamily.Car) == want,
                            "paint " + paint + (owned ? "" : " (not owned)") + " gave " + Machines.Selected(VehicleFamily.Car));
                        Assert(PlayerPrefs.GetString(TestPrefix + "machine_car", "") == Machines.Info(want).Key, "the first car was not saved");

                        // From now on a new paint does not change the car any more.
                        PlayerPrefs.SetInt(TestPrefix + "paint", (paint + 1) % Palette.CarBody.Length);
                        Machines.SetTestKeyPrefix(TestPrefix);
                        Assert(Machines.Selected(VehicleFamily.Car) == want, "a new paint changed the car");
                    }
            });
            return Palette.CarBody.Length + " paints, owned and not owned";
        }

        // ---- 9. rivals ------------------------------------------------------------------------

        static string CheckRivals()
        {
            int shown = 0;
            WithTestSave(() =>
            {
                Machines.SetTestKeyPrefix(TestPrefix);
                for (int level = 0; level < Levels.All.Length; level++)
                {
                    VehicleType vehicle = Levels.All[level].Vehicle;
                    foreach (int rivals in new[] { 1, 4, 5 })
                    {
                        int modern = 0;
                        for (int i = 0; i < rivals; i++)
                        {
                            MachineId id = Machines.ForRival(vehicle, 1 + i, i, rivals, level);
                            Assert(Machines.Fits(id, vehicle), "rival on level " + level + " got " + id);
                            if (Machines.Info(id).IsModern) modern++;
                            else Assert(id == Machines.DefaultFor(vehicle, 1 + i), "a rival changed its vehicle on level " + level);
                        }
                        bool wants = level >= (vehicle == VehicleType.Tank ? 25 : 7);
                        Assert(modern == (wants ? 1 : 0), "level " + level + " with " + rivals + " rivals shows " + modern);
                        if (rivals == 4) shown += modern;
                    }
                }
                Machines.SetTestKeyPrefix(null);
                for (int level = 0; level < Levels.All.Length; level++)
                    for (int i = 0; i < 4; i++)
                        Assert(!Machines.Info(Machines.ForRival(Levels.All[level].Vehicle, 1 + i, i, 4, level)).IsModern,
                            "automated runs must stay as they are");
            });
            return "one rival on " + shown + " levels, none in automated runs";
        }

        // ---- 10. what the numbers do ----------------------------------------------------------

        struct DriveResult
        {
            public float Start, TopSpeed, Turn, Distance;   // Start = metres in the first two seconds
            public int Respawns;
        }

        static CarController Ready(GameObject go, VehicleType vehicle)
        {
            var fx = go.GetComponent<CarStatusFX>();
            if (fx != null) UnityEngine.Object.DestroyImmediate(fx);
            var car = go.GetComponent<CarController>();
            // CarFactory has already configured the selected machine, including mass.
            Assert(car.Vehicle == vehicle, "Wrong vehicle supplied to the driving check");
            car.IsPlayer = true;
            car.ControlsEnabled = true;
            car.SetSafePoint(go.transform.position, go.transform.rotation);
            car.Input.Clear();
            return car;
        }

        /// <summary>Measure drive response, then full speed and full-lock cornering separately.</summary>
        static DriveResult DriveFlat(VehicleType vehicle, MachineId id, SurfaceType ground, UpgradeEffects fx)
        {
            var root = new GameObject("MachinesCheck_Flat");
            try
            {
                var plain = new GameObject("Plain");
                plain.transform.SetParent(root.transform, false);
                plain.transform.position = new Vector3(0f, -0.5f, 0f);
                plain.AddComponent<BoxCollider>().size = new Vector3(6000f, 1f, 6000f);

                var go = CarFactory.Spawn(0, "Trait", true, AIPersonality.Speedy,
                    new Pose(new Vector3(0f, 0.15f, 0f), Quaternion.identity), root.transform, vehicle, machine: id);
                var hands = go.GetComponent<PlayerCarController>();
                if (hands != null) UnityEngine.Object.DestroyImmediate(hands);
                var car = Ready(go, vehicle);
                car.Surface = SurfaceProfile.For(ground);
                car.UpgradeEffects = fx;
                Physics.SyncTransforms();

                var result = new DriveResult();
                Step(car, new CarInput(), 1f);
                float from0 = car.transform.position.z;
                // Measure power below wheelspin on loose surfaces. At full throttle a
                // stronger engine can lose distance to wheelspin despite a higher torque.
                float launch = vehicle == VehicleType.Car && !Machines.IsRoad(ground) ? .35f : 1f;
                Step(car, new CarInput { Throttle = launch }, 2f);
                result.Start = car.transform.position.z - from0;
                // The speed limiter cuts and restores drive over several physics ticks.
                // Average the last four seconds so small modifiers survive that oscillation.
                var full = new CarInput { Throttle = 1f };
                Step(car, full, 22f);
                int sampleCount = Mathf.RoundToInt(4f / Dt);
                double steadySpeed = 0;
                for (int i = 0; i < sampleCount; ++i)
                {
                    Step(car, full, Dt);
                    steadySpeed += car.ForwardSpeed;
                }
                result.TopSpeed = (float)(steadySpeed / sampleCount);

                float speed = Mathf.Min(20f, result.TopSpeed * 0.75f), turned = 0f;
                int steps = Mathf.RoundToInt(9f / Dt), from = Mathf.RoundToInt(6f / Dt);
                for (int i = 0; i < steps; i++)
                {
                    float v = car.ForwardSpeed;
                    var input = new CarInput { Throttle = Mathf.Clamp((speed - v) * 0.6f, -1f, 1f), Steer = v < speed + 1f || i > from ? 1f : 0f };
                    Step(car, input, Dt);
                    if (i >= from) turned += Vector3.Dot(car.Body.angularVelocity, Vector3.up) * Dt;
                }
                result.Turn = Mathf.Abs(turned) * Mathf.Rad2Deg / 3f;
                Assert(car.transform.position.y > -1f, vehicle + " fell off the plain");
                return result;
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static void Step(CarController car, CarInput input, float seconds)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds / Dt));
            for (int i = 0; i < n; i++)
            {
                car.Input = input;
                car.Step(Dt);
                Physics.Simulate(Dt);
            }
        }

        /// <summary>The computer driver takes the vehicle round a real level.</summary>
        static DriveResult DriveLevel(int level, MachineId id, UpgradeEffects fx, float seconds)
        {
            var root = new GameObject("MachinesCheck_Level");
            var randomBefore = UnityEngine.Random.state;
            try
            {
                UnityEngine.Random.InitState(12345 + level);
                TrackDefinition def = Levels.All[level].MakeDef();
                def.Laps = 3;
                BuiltTrack track = TrackBuilder.Generate(def, root.transform);
                Pose start = track.StartGrid[0];
                var go = CarFactory.Spawn(0, "Trait", true, AIPersonality.Speedy, start, root.transform, def.Vehicle, machine: id);
                var car = Ready(go, def.Vehicle);
                car.TrackRef = track.Waypoints;
                car.Surface = SurfaceProfile.For(def.Surface);
                car.UpgradeEffects = fx;
                var driver = go.GetComponent<AICarController>();
                if (driver == null) driver = go.AddComponent<AICarController>();
                driver.Init(7);
                driver.ApplyPersonality(AIPersonality.Speedy);
                driver.Bind(track.Waypoints, null);
                driver.MistakeChance = 0f;
                var result = new DriveResult();
                car.OnRespawned += () => result.Respawns++;
                Physics.SyncTransforms();

                int count = track.Waypoints.Count, wp = track.Waypoints.NearestIndex(start.position), passed = 0;
                float perPoint = track.Waypoints.TotalLength / Mathf.Max(1, count);
                int steps = Mathf.RoundToInt(seconds / Dt);
                for (int i = 1; i <= steps; i++)
                {
                    driver.Tick(Dt);
                    car.Step(Dt);
                    Physics.Simulate(Dt);
                    if (i == Mathf.RoundToInt(2f / Dt)) result.Start = Vector3.Distance(start.position, car.transform.position);
                    if (car.BoostTimer <= 0f) result.TopSpeed = Mathf.Max(result.TopSpeed, car.ForwardSpeed);
                    int now = track.Waypoints.NearestIndex(car.transform.position, wp, 20), step = now - wp;
                    if (step < -count / 2) step += count;
                    if (step > count / 2) step -= count;
                    passed += step;
                    wp = now;
                }
                result.Distance = passed * perPoint;
                return result;
            }
            finally
            {
                UnityEngine.Random.state = randomBefore;
                UnityEngine.Object.DestroyImmediate(root);
                WaterSurface.ClearTrackField();
                WaterWakeMarks.ClearWakeField();
            }
        }

        static UpgradeEffects Only(int which, float value)
        {
            return new UpgradeEffects(which == 0 ? value : 1f, which == 1 ? value : 1f, which == 2 ? value : 1f,
                                      which == 3 ? value : 1f, which == 4 ? value : 1f, which == 5 ? value : 1f);
        }

        /// <summary>A number above 1 must raise the measured value and one below 1 lower it.</summary>
        static string Compare(List<string> bad, string key, string what, float number, float plain, float with, string unit)
        {
            string text = F("{0} x{1:0.00}: {2:0.0} to {3:0.0} {4}", what, number, plain, with, unit);
            if (!(number > 1f ? with > plain * 1.002f : with < plain * 0.998f)) bad.Add(key + " has a number that does nothing: " + text);
            return text;
        }

        static string CheckCharacterNumbers()
        {
            SetLook(TestLook.Light);
            var lines = new List<string>();
            var bad = new List<string>();
            foreach (MachineInfo m in Modern())
            {
                VehicleType vehicle = TypeOf(m.Family);
                bool flat = m.Family == VehicleFamily.Car || m.Family == VehicleFamily.Bike || m.Family == VehicleFamily.Tank;
                for (int side = 0; side < (flat && m.Family != VehicleFamily.Tank ? 2 : 1); side++)
                {
                    UpgradeEffects t = side == 0 ? m.Road : m.Rough;
                    SurfaceType ground = side == 0 ? SurfaceType.Asphalt : SurfaceType.Dirt;
                    Func<UpgradeEffects, DriveResult> drive = fx => flat
                        ? DriveFlat(vehicle, m.Id, ground, fx)
                        : DriveLevel(m.Family == VehicleFamily.Boat ? 6 : 3, m.Id, fx, 20f);
                    DriveResult plain = drive(UpgradeEffects.Neutral);
                    string head = m.Key + (side == 0 ? " road: " : " rough: ");
                    var parts = new List<string>();
                    if (t.Power != 1f) parts.Add(Compare(bad, m.Key, "power", t.Power, plain.Start, drive(Only(0, t.Power)).Start, "m in 2 s"));
                    if (t.TopSpeed != 1f) parts.Add(Compare(bad, m.Key, "top speed", t.TopSpeed, plain.TopSpeed, drive(Only(1, t.TopSpeed)).TopSpeed, "m/s"));
                    if (t.Grip != 1f)
                    {
                        Assert(flat, m.Key + " has a grip number that nothing reads");
                        parts.Add(Compare(bad, m.Key, "grip", t.Grip, plain.Turn, drive(Only(2, t.Grip)).Turn, "deg/s in a circle"));
                    }
                    if (t.Landing != 1f)
                    {
                        Assert(m.Family == VehicleFamily.Bike, m.Key + " has a landing number that nothing reads");
                        parts.Add(F("landing x{0:0.00}: crash from {1:0.0} instead of {2:0.0} deg", t.Landing,
                            LandingLimit(m.Id, t.Landing), LandingLimit(m.Id, 1f)));
                        Assert(LandingLimit(m.Id, t.Landing) < LandingLimit(m.Id, 1f) - 1f, parts[parts.Count - 1]);
                    }
                    Assert(t.BoostGain == 1f, m.Key + " has a boost number without a test");
                    Vector3 push = KnockSpeed(vehicle, m.Id, 1f), pushed = KnockSpeed(vehicle, m.Id, t.Knock);
                    if (t.Knock != 1f) parts.Add(Compare(bad, m.Key, "knock", t.Knock, push.x, pushed.x, "m/s"));
                    if (pushed.y > push.y + 0.01f)
                        bad.Add(m.Key + F(" is thrown higher by a hit ({0:0.00} instead of {1:0.00} m/s up): it would fly over the walls", pushed.y, push.y));
                    lines.Add(head + string.Join(", ", parts));
                }
            }
            SetLook(TestLook.Normal);
            AssertNone(bad, lines);
            return string.Join("; ", lines);
        }

        static float LandingLimit(MachineId id, float landing)
        {
            var root = new GameObject("MachinesCheck_Landing");
            try
            {
                var go = CarFactory.Spawn(0, "Trait", true, AIPersonality.Speedy, new Pose(Vector3.zero, Quaternion.identity),
                    root.transform, VehicleType.Bike, machine: id);
                var car = Ready(go, VehicleType.Bike);
                car.UpgradeEffects = Only(3, landing);
                return (float)typeof(CarController).GetMethod("BikeLandingCrashLimitDeg", Hidden).Invoke(car, new object[] { 0.5f });
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static Vector3 KnockSpeed(VehicleType vehicle, MachineId id, float knock)
        {
            var root = new GameObject("MachinesCheck_Knock");
            try
            {
                var go = CarFactory.Spawn(0, "Trait", true, AIPersonality.Speedy, new Pose(new Vector3(0f, 50f, 0f), Quaternion.identity),
                    root.transform, vehicle, machine: id);
                var car = Ready(go, vehicle);
                car.UpgradeEffects = Only(5, knock);
                car.Body.useGravity = false;
                Physics.SyncTransforms();
                car.ApplyKnock(Vector3.right, 8f);
                Physics.Simulate(Dt);
                return car.Body.linearVelocity;
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static string CheckCharacterOnLevels()
        {
            SetLook(TestLook.Light);
            var lines = new List<string>();
            var bad = new List<string>();
            var levels = new Dictionary<MachineId, int[]>
            {
                { MachineId.TukTuk, new[] { 27 } },
                { MachineId.MonsterTruck, new[] { 16 } },
                { MachineId.Kart, new[] { 23 } },
                { MachineId.IceVan, new[] { 1 } },
                { MachineId.Snowmobile, new[] { 2, 9 } },
                { MachineId.Airboat, new[] { 5 } },
                { MachineId.Quffa, new[] { 6 } },
                { MachineId.Helicopter, new[] { 3 } },
                { MachineId.Hypercar, new[] { 0, 16 } },
                { MachineId.Superbike, new[] { 9, 2 } },
                { MachineId.Hydrofoil, new[] { 5, 6 } },
                { MachineId.SportJet, new[] { 3 } },
                { MachineId.RaceTank, new[] { 24 } }
            };
            foreach (MachineInfo m in Modern())
                foreach (int level in levels[m.Id])
                {
                    SurfaceType ground = Levels.All[level].MakeDef().Surface;
                    DriveResult plain = DriveLevel(level, m.Id, UpgradeEffects.Neutral, 40f);
                    var traits = Machines.WithTraits(UpgradeEffects.Neutral, m.Id, ground, Levels.All[level].Name);
                    DriveResult with = DriveLevel(level, m.Id, traits, 40f);
                    float gain = (with.Distance / Mathf.Max(1f, plain.Distance) - 1f) * 100f;
                    string text = F("{0} level {1} ({2}): {3:0} to {4:0} m in 40 s ({5:+0.0;-0.0} %), rescues {6}/{7}",
                        m.Key, level, ground, plain.Distance, with.Distance, gain, plain.Respawns, with.Respawns);
                    lines.Add(text);
                    // A sand specialist gains on sand. The helicopter trades pace for hover.
                    bool faster = traits.TopSpeed >= 1 || (traits.Power > 1 && m.Handling != null && m.Handling.Favoured(ground));
                    if (faster ? gain < -1.5f || gain > 9f : gain < -12f || gain > 0.5f) bad.Add(text);
                    if (with.Respawns > plain.Respawns + 1) bad.Add(text);
                }
            SetLook(TestLook.Normal);
            AssertNone(bad, lines);
            return string.Join("; ", lines);
        }

        // ---- 11. engine sounds ----------------------------------------------------------------

        /// <summary>
        /// A vehicle that keeps driving behind the wall is put back after 2.5 s, one in front of it never is.
        /// It is moved by hand at 30 m/s, so that it covers more than 25 m between two looks.
        /// </summary>
        static string CheckBehindTheWall()
        {
            SetLook(TestLook.Light);
            var lines = new List<string>();
            var bad = new List<string>();
            foreach (int level in new[] { 0, 2, 5, 6, 3, 24 })
            {
                var root = new GameObject("MachinesCheck_Wall");
                try
                {
                    TrackDefinition def = Levels.All[level].MakeDef();
                    WaypointTrack wp = TrackBuilder.Generate(def, root.transform).Waypoints;
                    bool plane = def.Vehicle == VehicleType.Plane;
                    float perPoint = wp.TotalLength / Mathf.Max(1, wp.Count);
                    string head = F("level {0} ({1}): ", level, def.Vehicle);
                    foreach (float beside in plane ? new[] { 6f, -10f, 10f } : new[] { 1.4f, -1.4f, -4f, 4f, 9f })
                    foreach (float gas in new[] { 1f, 0f })   // 0 = let go of the gas behind the wall, or a plane in level flight
                    {
                        var go = CarFactory.Spawn(0, "Wall", true, AIPersonality.Speedy, new Pose(wp.Point(0), Quaternion.identity),
                            root.transform, def.Vehicle);
                        var car = Ready(go, def.Vehicle);
                        car.Input.Throttle = gas;
                        var progress = go.GetComponent<RacerProgress>();
                        progress.IsPlayer = true;
                        typeof(RacerProgress).GetProperty("Car").SetValue(progress, car);
                        progress.ResetProgress();
                        int warnings = 0;
                        float rescued = -1f, time = 0f;
                        car.OnRespawned += () => { if (rescued < 0f) rescued = time; };
                        for (int k = 1; k <= 16 && rescued < 0f; k++)
                        {
                            time = k * 0.5f;
                            int at = Mathf.RoundToInt(time * 30f / perPoint);
                            float side = Mathf.Sign(beside) * (wp.Width * 0.5f + Mathf.Abs(beside));
                            car.transform.position = wp.Point(at) + wp.Right(at) * side + Vector3.up * 0.5f;
                            RaceManager.WatchRacer(progress, wp, 0.5f, r => warnings++);
                        }
                        bool outside = Mathf.Abs(beside) > (plane ? 8f : 2f);
                        float limit = plane ? 3.5f : 2.5f;
                        if (outside && (Mathf.Abs(rescued - limit) > 0.26f || warnings != 1))
                            bad.Add(head + F("{0:0.0} m beside the road (gas {3:0}) put back after {1:0.0} s with {2} warnings", beside, rescued, warnings, gas));
                        if (!outside && (rescued >= 0f || warnings > 0))
                            bad.Add(head + F("{0:0.0} m beside the road (gas {2:0}) is in front of the wall but was put back after {1:0.0} s", beside, rescued, gas));

                        // Stood in a pile-up, was knocked over the wall and put back: not put back again right away.
                        if (outside && gas > 0f)
                        {
                            progress.ResetProgress();
                            int times = 0;
                            car.OnRespawned += () => times++;
                            float stood = plane ? 0f : def.Vehicle == VehicleType.Speedboat ? 2f : 5f;
                            for (float t = 0f; t < stood + limit + 2.4f; t += 0.5f)
                            {
                                typeof(CarController).GetField("_respawnCooldown", Hidden).SetValue(car, 0f);
                                bool behind = t >= stood && times == 0;
                                car.transform.position = wp.Point(3) + wp.Right(3) * (behind ? Mathf.Sign(beside) * (wp.Width * 0.5f + Mathf.Abs(beside)) : 0f) + Vector3.up * 0.5f;
                                RaceManager.WatchRacer(progress, wp, 0.5f, null);
                            }
                            if (times != 1) bad.Add(head + F("{0:0.0} m beside the road after standing {1:0} s: put back {2} times", beside, stood, times));
                        }
                        UnityEngine.Object.DestroyImmediate(go);
                    }
                    lines.Add(head + F("put back after {0:0.0} s", plane ? 3.5f : 2.5f));
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(root);
                    WaterSurface.ClearTrackField();
                    WaterWakeMarks.ClearWakeField();
                }
            }
            SetLook(TestLook.Normal);
            AssertNone(bad, lines);
            return string.Join("; ", lines);
        }

        /// <summary>
        /// A lap counts by the way that was driven: also high over the gates, wide of them, and when a rescue or the
        /// warp moves a racer past one. Standing, driving backwards and being thrown over the wall do not count.
        /// </summary>
        static string CheckGates()
        {
            SetLook(TestLook.Light);
            var lines = new List<string>();
            var bad = new List<string>();
            int shifted = 0;
            foreach (int level in new[] { 0, 3, 5, 8, 9, 13, 19, 20, 22, 25 })
            {
                var root = new GameObject("MachinesCheck_Gates");
                try
                {
                    TrackDefinition def = Levels.All[level].MakeDef();
                    BuiltTrack track = TrackBuilder.Generate(def, root.transform);
                    WaypointTrack wp = track.Waypoints;
                    int gates = track.Checkpoints.Count, n = wp.Count;
                    bool plane = def.Vehicle == VehicleType.Plane;
                    string head = F("level {0} ({1}): ", level, def.Vehicle);
                    var go = CarFactory.Spawn(0, "Gates", true, AIPersonality.Speedy, new Pose(wp.Point(0), Quaternion.identity),
                        root.transform, def.Vehicle);
                    var car = Ready(go, def.Vehicle);
                    var progress = go.GetComponent<RacerProgress>();
                    typeof(RacerProgress).GetProperty("Car").SetValue(progress, car);

                    Func<Vector3, int> step = at =>
                    {
                        car.transform.position = at;
                        int from, steps = RaceManager.FollowRoad(progress, wp, out from), counted = 0;
                        while (counted < gates && RaceManager.CameBy(wp, from, steps, track.Checkpoints[progress.NextCheckpointIndex].WaypointIndex))
                        {
                            progress.NextCheckpointIndex = (progress.NextCheckpointIndex + 1) % gates;
                            counted++;
                        }
                        return counted;
                    };

                    // A whole lap 9 m above the road, in the middle and as far out as nobody is put back, both ways round.
                    float wide = wp.Width * 0.5f + (plane ? 8f : 3f);
                    foreach (float side in new[] { 0f, -wide, wide })
                        foreach (int way in new[] { 1, -1 })
                        {
                            progress.ResetProgress();
                            int passed = 0;
                            for (int k = 0; k < (n + 10) * 5; k++)
                            {
                                float at = way * k * 0.2f - 5f;
                                int a = Mathf.FloorToInt(at);
                                passed += step(Vector3.Lerp(wp.Point(a) + wp.Right(a) * side, wp.Point(a + 1) + wp.Right(a + 1) * side, at - a) + Vector3.up * 9f);
                            }
                            if (passed != (way > 0 ? gates : 0))
                                bad.Add(head + F("{0} of {1} gates counted {2:0.0} m beside the middle, driving {3}", passed, gates, side, way > 0 ? "forwards" : "backwards"));
                        }

                    // Put back 3 waypoints ahead or warped 9 ahead: a gate in between counts, one further on does not.
                    foreach (int jump in new[] { 3, 9 })
                        for (int g = 0; g < gates; g++)
                            for (int before = 1; before <= jump + 2; before++)
                            {
                                progress.ResetProgress();
                                progress.NextCheckpointIndex = g;
                                int from = track.Checkpoints[g].WaypointIndex - before;
                                step(wp.Point(from));
                                step(wp.Point(from));
                                if (step(wp.Point(from + jump)) != (before <= jump ? 1 : 0))
                                    bad.Add(head + F("gate {0}, moved {1} ahead from {2} before it", g, jump, before));
                            }

                    // Thrown 14 m over the wall: the racer still counts as at the same place of the road.
                    for (int i = 0; i < n; i += 3)
                        foreach (int hand in new[] { -1, 1 })
                        {
                            progress.ResetProgress();
                            float far = wp.Width * 0.5f + 14f;
                            for (float s = 0f; s <= far; s += 0.5f) step(wp.Point(i) + wp.Right(i) * (hand * s));
                            int now = progress.RoadIndex, apart = Mathf.Min(wp.Wrap(now - i), wp.Wrap(i - now));
                            shifted = Mathf.Max(shifted, apart);
                            if (apart > 12) bad.Add(head + F("thrown off at {0}, now counted at {1}", i, now));
                        }
                    lines.Add(head + F("{0} gates", gates));
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(root);
                    WaterSurface.ClearTrackField();
                    WaterWakeMarks.ClearWakeField();
                }
            }
            SetLook(TestLook.Normal);
            AssertNone(bad, lines);
            return F("{0}; thrown over the wall at most {1} waypoints further or back", string.Join("; ", lines), shifted);
        }

        /// <summary>A bike that falls stands up where it fell, every time, and not near the place of its last fall.</summary>
        static string CheckFalls()
        {
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            MethodInfo fall = typeof(CarController).GetMethod("StartBikeTumble", hidden);
            MethodInfo rise = typeof(CarController).GetMethod("FinishBikeTumble", hidden);
            SetLook(TestLook.Light);
            var lines = new List<string>();
            var bad = new List<string>();
            foreach (int level in new[] { 2, 9, 20, 21 })
            {
                var root = new GameObject("MachinesCheck_Falls");
                try
                {
                    TrackDefinition def = Levels.All[level].MakeDef();
                    WaypointTrack wp = TrackBuilder.Generate(def, root.transform).Waypoints;
                    int n = wp.Count;
                    float edge = wp.Width * 0.5f, furthest = 0f;
                    string head = F("level {0} ({1}): ", level, def.Vehicle);
                    var go = CarFactory.Spawn(0, "Falls", true, AIPersonality.Speedy, new Pose(wp.Point(0), Quaternion.identity),
                        root.transform, def.Vehicle);
                    var car = Ready(go, def.Vehicle);
                    car.TrackRef = wp;
                    var progress = go.GetComponent<RacerProgress>();
                    car.Teleport(wp.Point(0), Quaternion.LookRotation(wp.Forward(0), Vector3.up));   // as at the start of a race

                    // One fall after the other in the middle and at both edges, each far from the last one.
                    // Every second one as in a race, where the place on the road is known from the step before.
                    const int falls = 24;
                    for (int k = 0; k < falls; k++)
                    {
                        int i = wp.Wrap(k * (n * 5 / 12 + 7));
                        Vector3 at = wp.Point(i) + wp.Right(i) * (edge * (k % 3 - 1)) + Vector3.up * 0.4f;
                        Quaternion turn = Quaternion.LookRotation(wp.Forward(i), Vector3.up);
                        car.transform.SetPositionAndRotation(at, turn);
                        car.Body.position = at;
                        car.Body.rotation = turn;
                        car.Body.linearVelocity = Vector3.zero;
                        progress.RoadIndex = k % 2 == 0 ? -1 : wp.Wrap(i - 4);
                        fall.Invoke(car, new object[] { 20f });
                        rise.Invoke(car, null);
                        Vector3 moved = car.transform.position - at;
                        moved.y = 0f;
                        furthest = Mathf.Max(furthest, moved.magnitude);
                        if (moved.magnitude > 4f || car.IsTumbling)
                            bad.Add(head + F("fell at waypoint {0}, stood up {1:0} m from there at {2}", i, moved.magnitude, wp.NearestIndex(car.transform.position)));
                    }
                    if (furthest < 1f) bad.Add(head + "a bike at the edge was not put back on the road, so this test sees nothing");
                    lines.Add(head + F("{0} falls, up at most {1:0.0} m away", falls, furthest));
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(root);
                    WaterSurface.ClearTrackField();
                    WaterWakeMarks.ClearWakeField();
                }
            }
            SetLook(TestLook.Normal);
            AssertNone(bad, lines);
            return string.Join("; ", lines);
        }

        /// <summary>Loudness of a loop at medium speed on a small speaker, which hardly plays anything below 450 Hz.</summary>
        static float SmallSpeaker(float[] loop, int rate)
        {
            var d = (float[])loop.Clone();
            float a = 1f / (1f + 2f * Mathf.PI * 320f / rate);   // 320 Hz in the loop is 450 Hz at medium speed
            for (int pass = 0; pass < 3; pass++)
            {
                float low = 0f, last = 0f;
                for (int round = 0; round < 2; round++)          // the second round has settled
                {
                    var next = new float[d.Length];
                    for (int i = 0; i < d.Length; i++)
                    {
                        low = a * (low + d[i] - last);
                        last = d[i];
                        next[i] = low;
                    }
                    if (round == 1) d = next;
                }
            }
            double sum = 0.0;
            for (int i = 0; i < d.Length; i++) sum += d[i] * d[i];
            return Mathf.Sqrt((float)(sum / d.Length));
        }

        static string CheckDraft()
        {
            var root = new GameObject("Slipstream check");
            try
            {
                CarController Make(int i)
                {
                    var go = CarFactory.Spawn(i, "Draft", false, AIPersonality.Speedy,
                        new Pose(Vector3.forward * (i * 10), Quaternion.identity), root.transform, VehicleType.Car);
                    return go.GetComponent<CarController>();
                }

                var follower = Make(0);
                var first = Make(1);
                var second = Make(2);
                var charge = typeof(CarController).GetMethod("ChargeDraft", Hidden);
                var cap = typeof(CarController).GetMethod("SpeedMultiplier", Hidden);
                float Multiplier() => (float)cap.Invoke(follower, null);
                void Follow(CarController who, int steps)
                {
                    for (int i = 0; i < steps; i++) charge.Invoke(follower, new object[] { who, Dt });
                }
                float normal = Multiplier();
                Follow(first, 40);
                Follow(second, 40);
                Assert(follower.DraftSeconds == 0, "credit carried across rivals");
                Follow(null, 1);
                Assert(follower.DraftCharge == 0, "leaving the wake kept charge");
                Follow(first, 59);
                Assert(follower.DraftSeconds == 0, "boost before 1.2 seconds");
                Follow(first, 1);
                Assert(follower.DraftSeconds == 2 && normal > 0 && Mathf.Abs(Multiplier()/normal - 1.12f) < .0001f,
                    "wrong slipstream duration or speed multiplier");
                follower.Teleport(Vector3.zero,Quaternion.identity);
                Assert(follower.DraftSeconds == 0 && follower.DraftCharge == 0, "respawn has stale charge");
                return "single rival, interrupted charge, 60 ticks to 1.12x for 2 s, cleared on respawn";
            }
            finally { Discard(root); }
        }

        static string CheckSounds()
        {
            var lines = new List<string>();
            foreach (MachineInfo m in Machines.All)
            {
                AudioClip clip = EngineSounds.For(m.Id);
                if (!m.IsModern)
                {
                    Assert(clip == null, m.Key + " should keep the old sound");
                    continue;
                }
                Assert(clip != null && clip == EngineSounds.For(m.Id), m.Key + " has no sound, or makes a new one each time");
                var d = new float[clip.samples];
                clip.GetData(d, 0);
                double sum = 0.0, mean = 0.0;
                float peak = 0f, biggestStep = 0f;
                for (int i = 0; i < d.Length; i++)
                {
                    sum += d[i] * d[i];
                    mean += d[i];
                    peak = Mathf.Max(peak, Mathf.Abs(d[i]));
                    if (i > 0) biggestStep = Mathf.Max(biggestStep, Mathf.Abs(d[i] - d[i - 1]));
                }
                float rms = Mathf.Sqrt((float)(sum / d.Length)), seam = Mathf.Abs(d[0] - d[d.Length - 1]);
                float small = SmallSpeaker(d, clip.frequency);
                lines.Add(F("{0} loudness {1:0.000}, on a phone {2:0.000}, peak {3:0.00} seam {4:0.000} (inside up to {5:0.000})",
                    m.Key, rms, small, peak, seam, biggestStep));
                Assert(small > 0.045f && small < 0.1f, "on a phone (the classic engine has 0.070): " + lines[lines.Count - 1]);
                Assert(rms > 0.09f && rms < 0.21f, "loudness: " + lines[lines.Count - 1]);
                Assert(peak < 0.97f, "peak: " + lines[lines.Count - 1]);
                Assert(Mathf.Abs((float)(mean / d.Length)) < 0.02f, m.Key + " is off the middle");
                Assert(seam <= biggestStep, "clicks where it starts again: " + lines[lines.Count - 1]);
            }
            return string.Join("; ", lines);
        }
    }
}
