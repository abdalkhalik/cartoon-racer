using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacer
{
    /// <summary>
    /// What a speed boost looks like on a vehicle: one short flame at each real exhaust pipe, and short streaks of light
    /// behind the tail lamps (or of mist behind the wing tips). Boats throw up more water instead, see WheelFX. All places
    /// are in the metres of the model, so they lean and bounce with it. The flames of a vehicle are one small mesh with
    /// one material, at every graphics level.
    /// </summary>
    public sealed class BoostLook : MonoBehaviour
    {
        /// <summary>Where the flames and lines of one vehicle start. Places with x above zero are used on both sides.</summary>
        public sealed class Plan
        {
            public Vector3 Pipe;            // the open end of the pipe
            public Vector3 Out = Vector3.back;
            public bool OnePipe;            // only where Pipe says, not on the other side too
            public bool NoPipe;             // electric, or the pipe is under the water
            public Heat Fire = Heat.Petrol;
            public float Length = .95f, Width = .15f;
            public Vector3 Line;            // tail lamp, wing tip, or the propeller of a boat
            public LineKind Kind = LineKind.Lamp;
            public float LineTime = .075f;  // short: the camera drives through whatever is longer, and then it is a bar across the road; 0 = no line
        }

        public enum LineKind { Lamp, Air, Electric, Water }
        public enum Heat { Petrol, Jet, Water }

        static readonly Color LampRed = new Color(1f, .16f, .08f, .42f);
        static readonly Color AirWhite = new Color(.62f, .84f, 1f, .80f);
        static readonly Color ElectricBlue = new Color(.22f, .72f, 1f, .45f);

        const int Balls = 5;
        const int Quads = Balls + 2; // the glow around the pipe, the balls, and the tongue
        const float Fade = .3f; // seconds before the end in which the flame coughs and goes out

        CarController _car;
        CarVisual _visual;
        Transform _body;
        Plan _plan;
        Mesh _mesh;
        MeshRenderer _flame;
        TrailRenderer[] _lines;
        Vector3[] _points;
        Color32[] _colors;
        Vector3[] _pipes, _outs;
        Heat _heat;
        float _since;
        Vector3 _lastPlace;
        bool _on;

        /// <summary>The look of this car's boost; made at the first call.</summary>
        internal static BoostLook Of(CarController car)
        {
            var look = car.GetComponent<BoostLook>();
            if (look == null)
            {
                look = car.gameObject.AddComponent<BoostLook>();
                look._car = car;
            }
            look.Fit();
            return look;
        }

        /// <summary>How many pipes the engine pops at when the boost starts; 0 for a vehicle without one.</summary>
        internal int Pipes => _body == null || _plan == null || _plan.NoPipe ? 0 : _pipes.Length;

        internal void PipeEnd(int i, out Vector3 place, out Vector3 outward, out float size)
        {
            place = _body.TransformPoint(_pipes[i]);
            outward = _body.TransformDirection(_outs[i]);
            size = _plan.Length;
        }

        /// <summary>The pipe for the everyday smoke, in the space of <paramref name="body"/>; false when there is none.</summary>
        internal bool Pipe(out Transform body, out Vector3 place, out bool two)
        {
            body = _body;
            bool any = _body != null && _plan != null && !_plan.NoPipe;
            place = any ? _pipes[0] : Vector3.zero;
            two = any && _pipes.Length > 1;
            return any;
        }

        /// <summary>Makes the parts for the model the car has now. The model changes with the graphics level.</summary>
        void Fit()
        {
            CarVisual visual = _car.Visual;
            if (visual == null || (visual == _visual && _body != null)) return;
            Drop();
            _visual = visual;
            _body = visual.CraftedMachine != null ? visual.CraftedMachine.Node("body") : null;
            if (_body == null) _body = visual.EffectFrame;
            _plan = PlanFor(visual.Machine, _car.Vehicle, visual);

            bool two = !_plan.OnePipe && _plan.Pipe.x > .05f;
            _pipes = two ? new[] { _plan.Pipe, Mirror(_plan.Pipe) } : new[] { _plan.Pipe };
            Vector3 outward = _plan.Out.normalized;
            _outs = two ? new[] { outward, Mirror(outward) } : new[] { outward };

            // The spray of boats comes from WheelFX, which rests at Low. There a white jet stands in for it.
            _heat = _plan.Fire;
            if (_plan.NoPipe && _plan.Kind == LineKind.Water && LookSettings.Current == LookTier.Classic)
            {
                _pipes = new[] { new Vector3(0f, _plan.Line.y, _plan.Line.z) };
                _outs = new[] { new Vector3(0f, .45f, -1f).normalized };
                _heat = Heat.Water;
            }
            if (!_plan.NoPipe || _heat == Heat.Water) MakeFlame();
            MakeLines();
        }

        internal static Material FlameMaterial =>
            MatFactory.TransparentSurface(FXTextures.Flame, new Color(1.35f, 1.35f, 1.35f, 1f), false, true, 6, .5f, 1.1f);

        internal static Material LineMaterial(LineKind kind) =>
            MatFactory.TransparentSurface(FXTextures.SoftLine,
                kind == LineKind.Air ? Color.white : new Color(1.5f, 1.5f, 1.5f, 1f), false, true, 5, .6f, 1.4f);

        static Vector3 Mirror(Vector3 p) { return new Vector3(-p.x, p.y, p.z); }

        void MakeFlame()
        {
            int quads = _pipes.Length * Quads;
            _points = new Vector3[quads * 4];
            _colors = new Color32[quads * 4];
            var uvs = new Vector2[quads * 4];
            var corners = new int[quads * 6];
            for (int q = 0; q < quads; q++)
            {
                // The left half of the picture is a soft ball, the right half a tongue that gets thin at the top.
                float left = q % Quads == Quads - 1 ? .5f : 0f;
                int v = q * 4, t = q * 6;
                uvs[v] = new Vector2(left, 0f);
                uvs[v + 1] = new Vector2(left + .5f, 0f);
                uvs[v + 2] = new Vector2(left, 1f);
                uvs[v + 3] = new Vector2(left + .5f, 1f);
                corners[t] = v; corners[t + 1] = v + 2; corners[t + 2] = v + 1;
                corners[t + 3] = v + 1; corners[t + 4] = v + 2; corners[t + 5] = v + 3;
            }
            _mesh = new Mesh { name = "Boost flame" };
            _mesh.MarkDynamic();
            _mesh.vertices = _points;
            _mesh.uv = uvs;
            _mesh.colors32 = _colors;
            _mesh.SetTriangles(corners, 0, false);
            float reach = _plan.Length * 2f;
            var box = new Bounds(_pipes[0], Vector3.zero);
            for (int i = 0; i < _pipes.Length; i++) box.Encapsulate(_pipes[i] + _outs[i] * reach);
            box.Expand(1f);
            _mesh.bounds = box;

            GameObject go = Build.MeshObject("Boost flame", _body, _mesh, FlameMaterial, false);
            Build.NoShadowRecursive(go);
            _flame = go.GetComponent<MeshRenderer>();
            _flame.enabled = false;
        }

        void MakeLines()
        {
            bool two = _plan.Line.x > .05f;
            _lines = new TrailRenderer[_plan.Kind == LineKind.Water || _plan.LineTime <= 0f ? 0 : two ? 2 : 1];
            Color tint = _plan.Kind == LineKind.Lamp ? LampRed : _plan.Kind == LineKind.Air ? AirWhite : ElectricBlue;
            for (int i = 0; i < _lines.Length; i++)
            {
                var line = Build.Empty("Boost line", _body).AddComponent<TrailRenderer>();
                line.transform.localPosition = i == 0 ? _plan.Line : Mirror(_plan.Line);
                line.time = _plan.LineTime;
                line.minVertexDistance = .4f;
                line.startWidth = _plan.Kind == LineKind.Lamp ? .22f : _plan.Kind == LineKind.Air ? .28f : .20f;
                line.endWidth = .04f;
                line.startColor = tint;
                line.endColor = new Color(tint.r, tint.g, tint.b, 0f);
                line.sharedMaterial = LineMaterial(_plan.Kind);
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.lightProbeUsage = LightProbeUsage.Off;
                line.reflectionProbeUsage = ReflectionProbeUsage.Off;
                line.emitting = false;
                _lines[i] = line;
            }
        }

        void Drop()
        {
            if (_flame != null) Destroy(_flame.gameObject);
            if (_mesh != null) Destroy(_mesh);
            if (_lines != null)
                foreach (TrailRenderer line in _lines)
                    if (line != null) Destroy(line.gameObject);
            _flame = null;
            _mesh = null;
            _lines = null;
            _on = false;
        }

        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }

        void LateUpdate()
        {
            float left = _car.BoostTimer;
            if (left <= 0f)
            {
                if (_on) Show(false);
                return;
            }
            Fit();
            if (_body == null) return;
            if (!_on)
            {
                Show(true);
                _since = 0f;
            }
            _since += Time.deltaTime;

            Vector3 place = _car.transform.position;
            // Farther than it can have driven: put back on the road, or teleported.
            float drive = 1.2f + (_car.Body != null ? _car.Body.linearVelocity.magnitude : 0f) * Time.deltaTime * 2.5f;
            if ((place - _lastPlace).sqrMagnitude > drive * drive) ClearLines();
            _lastPlace = place;

            Camera view = Camera.main;
            if (_flame != null && view != null) DrawFlame(view.transform, left);
        }

        void Show(bool on)
        {
            _on = on;
            _lastPlace = _car.transform.position;
            if (_flame != null) _flame.enabled = on;
            if (_lines == null) return;
            if (on) ClearLines();
            foreach (TrailRenderer line in _lines)
                if (line != null) line.emitting = on;
        }

        void ClearLines()
        {
            if (_lines == null) return;
            foreach (TrailRenderer line in _lines)
                if (line != null) line.Clear();
        }

        void DrawFlame(Transform view, float left)
        {
            Vector3 eye = _body.InverseTransformPoint(view.position);
            Vector3 right = _body.InverseTransformDirection(view.right), up = _body.InverseTransformDirection(view.up);
            float now = Time.time;

            // A jump at the start, then steady with a flicker, and a cough before it goes out.
            float kick = Mathf.Clamp01(1f - _since / .22f);
            float grow = Mathf.Clamp01(_since / .05f) * (1f + .75f * kick * kick);
            if (left < Fade) grow *= Mathf.Lerp(.35f, 1f, left / Fade) * (Mathf.PerlinNoise(now * 23f, 3.1f) > .42f ? 1f : .45f);

            int q = 0;
            for (int p = 0; p < _pipes.Length; p++)
            {
                float flick = 1f + .15f * Mathf.Sin(now * 61f + p * 2.4f) + .10f * Mathf.Sin(now * 97f + p);
                float length = _plan.Length * grow * flick, width = _plan.Width * Mathf.Lerp(.8f, 1.25f, grow - .5f);
                Vector3 start = _pipes[p], along = _outs[p];

                // From behind the flame points at the player. The glow around it is what they see then.
                Color glow = Shade(.55f);
                glow.a = _heat == Heat.Water ? 0f : .42f * Mathf.Min(1f, grow) * flick;
                float halo = width * 3.1f * (1f + .8f * kick);
                Quad(q++, start + along * (length * .30f), right * halo, up * halo, glow);
                for (int b = 0; b < Balls; b++)
                {
                    float f = b / (float)(Balls - 1);
                    Vector3 wave = up * (Mathf.Sin(now * 43f + b * 1.9f + p) * .10f * f * width);
                    float size = width * Mathf.Lerp(1.45f, .75f, f) * (b == 1 ? 1.15f : 1f);
                    Quad(q++, start + along * (length * .78f * f) + wave, right * size, up * size, Shade(f));
                }
                // The tongue turns around the pipe towards the camera.
                Vector3 side = Vector3.Cross(along, eye - start);
                side = side.sqrMagnitude > 1e-5f ? side.normalized : right;
                Tongue(q++, start - along * (width * .35f), start + along * (length * 1.12f), side * (width * 1.2f));
            }
            _mesh.vertices = _points;
            _mesh.colors32 = _colors;
        }

        void Quad(int q, Vector3 middle, Vector3 right, Vector3 up, Color32 color)
        {
            int v = q * 4;
            _points[v] = middle - right - up;
            _points[v + 1] = middle + right - up;
            _points[v + 2] = middle - right + up;
            _points[v + 3] = middle + right + up;
            _colors[v] = _colors[v + 1] = _colors[v + 2] = _colors[v + 3] = color;
        }

        void Tongue(int q, Vector3 root, Vector3 tip, Vector3 side)
        {
            int v = q * 4;
            _points[v] = root - side;
            _points[v + 1] = root + side;
            _points[v + 2] = tip - side;
            _points[v + 3] = tip + side;
            _colors[v] = _colors[v + 1] = Shade(.3f);
            _colors[v + 2] = _colors[v + 3] = Shade(1f);
        }

        static readonly Color[] Petrol =
            { new Color(.96f, .90f, .86f, .92f), new Color(1f, .50f, .09f, .92f), new Color(1f, .27f, .03f, .82f), new Color(.90f, .12f, .02f, .45f) };
        static readonly Color[] Jet =
            { new Color(.80f, .93f, 1f, .92f), new Color(.34f, .68f, 1f, .80f), new Color(.24f, .42f, 1f, .60f), new Color(.45f, .25f, 1f, .28f) };
        static readonly Color[] Water =
            { new Color(.62f, .64f, .66f, .85f), new Color(.60f, .64f, .66f, .70f), new Color(.58f, .63f, .66f, .50f), new Color(.58f, .63f, .66f, .20f) };

        /// <summary>From the pipe (0) to the tip (1): nearly white, orange, red and thin. Brighter orange turns yellow on the screen.</summary>
        Color Shade(float f)
        {
            Color[] row = _heat == Heat.Jet ? Jet : _heat == Heat.Water ? Water : Petrol;
            f *= row.Length - 1;
            int i = Mathf.Min((int)f, row.Length - 2);
            return Color.Lerp(row[i], row[i + 1], f - i);
        }

        /// <summary>The pipes and lamps, read off the models in Tools/CraftedArt.</summary>
        public static Plan PlanFor(MachineId machine, VehicleType vehicle, CarVisual visual)
        {
            bool real = visual.CraftedMachine != null && visual.CraftedMachine.Asset != null
                        && visual.CraftedMachine.Asset.Name.IndexOf("_real", StringComparison.Ordinal) >= 0;
            switch (machine)
            {
                case MachineId.Roadster:
                    return real
                        ? new Plan { Pipe = new Vector3(.88f, .36f, -.64f), Out = new Vector3(1f, .26f, -.40f), OnePipe = true, Length = 1.5f, Width = .20f, Line = new Vector3(.93f, .87f, -2.32f) }
                        : new Plan { Pipe = new Vector3(.95f, .355f, -.60f), Out = new Vector3(1f, .26f, -.40f), Length = 1.3f, Width = .18f, Line = new Vector3(.86f, .95f, -2.29f) };
                case MachineId.Pip: return new Plan { Pipe = new Vector3(.42f, .36f, -2.14f), Length = .8f, Width = .13f, Line = new Vector3(.88f, .92f, -2.19f) };
                case MachineId.Cruiser: return new Plan { Pipe = new Vector3(.52f, .35f, -2.34f), Line = new Vector3(.66f, .80f, -2.24f) };
                case MachineId.Buggy: return new Plan { Pipe = new Vector3(.30f, 1.40f, -2.12f), Out = new Vector3(0f, 1f, -.75f), Length = .75f, Line = new Vector3(.27f, .93f, -1.91f) };
                case MachineId.Hypercar: return new Plan { Pipe = new Vector3(.42f, .62f, -2.44f), Fire = Heat.Jet, Length = .45f, Width = .19f, Line = new Vector3(.90f, .85f, -2.40f), Kind = LineKind.Electric }; // no pipe: its two coolers glow
                case MachineId.TukTuk: return new Plan { Pipe = new Vector3(.34f, .42f, -1.75f), Length = .7f, Width = .12f, Line = new Vector3(.62f, .89f, -1.86f) };
                case MachineId.MonsterTruck: return new Plan { Pipe = new Vector3(1.02f, 3.44f, -1.48f), Out = new Vector3(.22f, 1f, -.6f), Length = 1.1f, Width = .19f, Line = new Vector3(.77f, 2.12f, -2.48f) };
                case MachineId.Kart: return new Plan { Pipe = new Vector3(-.46f, .50f, -1.73f), Out = new Vector3(-.45f, 0f, -1f), OnePipe = true, Length = .65f, Width = .11f, Line = new Vector3(.56f, .29f, -1.70f) };
                case MachineId.IceVan: return new Plan { Pipe = new Vector3(.66f, .46f, -2.56f), Length = .8f, Width = .13f, Line = new Vector3(.92f, 1f, -2.62f) };

                // No line on the two bikes: from behind it would lie over the rear wheel.
                case MachineId.Scrambler: return new Plan { Pipe = new Vector3(.21f, 1.05f, -1.22f), Out = new Vector3(.05f, .2f, -1f), OnePipe = true, Length = 1.1f, Width = .145f, Line = new Vector3(0f, 1.22f, -1.72f), LineTime = 0f };
                case MachineId.Superbike: return new Plan { Pipe = new Vector3(.219f, .462f, -.71f), Out = new Vector3(.22f, .1f, -1f), OnePipe = true, Length = 1.1f, Width = .145f, Line = new Vector3(0f, 1.76f, -1.49f), LineTime = 0f };
                case MachineId.Snowmobile: return new Plan { Pipe = new Vector3(.25f, .54f, -1.75f), Out = new Vector3(.2f, 0f, -1f), OnePipe = true, Length = .7f, Width = .11f, Line = new Vector3(.20f, .64f, -1.87f) };

                case MachineId.ClassicBoats:
                    return vehicle == VehicleType.Speedboat
                        ? new Plan { Pipe = new Vector3(.275f, 1.07f, -2.42f), Out = new Vector3(0f, -.2f, -1f), Length = .8f, Width = .14f, Line = new Vector3(0f, .25f, -2.45f), Kind = LineKind.Water }
                        : new Plan { NoPipe = true, Length = 1.9f, Width = .34f, Line = new Vector3(0f, .25f, -2.10f), Kind = LineKind.Water };
                case MachineId.Hydrofoil: return new Plan { Pipe = new Vector3(.30f, .70f, -2.47f), Length = .85f, Width = .14f, Line = new Vector3(.46f, .93f, -2.50f) };
                // On land and on water: the wind of its fan. On water WheelFX adds the spray.
                case MachineId.Airboat: return new Plan { NoPipe = true, Line = new Vector3(1.28f, 1.78f, -1.98f), Kind = LineKind.Air, LineTime = .09f };
                case MachineId.Quffa: return new Plan { NoPipe = true, Length = 1.7f, Width = .32f, Line = new Vector3(0f, .22f, -1.55f), Kind = LineKind.Water };

                case MachineId.StuntPlane: return new Plan { Pipe = new Vector3(.60f, .96f, .80f), Out = new Vector3(.30f, .34f, -1f), Length = 1.1f, Width = .15f, Line = WingTip(visual, new Vector3(2.5f, .93f, .12f)), Kind = LineKind.Air, LineTime = .30f };
                case MachineId.SportJet: return new Plan { Pipe = new Vector3(0f, 1.125f, -2.68f), OnePipe = true, Fire = Heat.Jet, Length = 1.5f, Width = .25f, Line = WingTip(visual, new Vector3(2.4f, 1.2f, -.9f)), Kind = LineKind.Air, LineTime = .30f };
                case MachineId.Helicopter: return new Plan { Pipe = new Vector3(.25f, 2.22f, -1.07f), Out = new Vector3(.15f, .1f, -1f), Length = .8f, Width = .14f, Line = new Vector3(.46f, 1.46f, -1.34f), Kind = LineKind.Air, LineTime = .09f };

                case MachineId.PaintTank: return new Plan { Pipe = real ? new Vector3(.36f, 1.22f, -2.22f) : new Vector3(.62f, 1.35f, -2.15f), Out = new Vector3(0f, .9f, -.6f), Length = .8f, Line = new Vector3(.60f, 1.02f, -2.03f) };
                case MachineId.RaceTank: return new Plan { Pipe = new Vector3(.33f, .79f, -2.16f), Length = .85f, Line = new Vector3(1.05f, .94f, -2.17f) };
                default: return new Plan { Pipe = visual.ExhaustAt, OnePipe = visual.OnePipe, Line = new Vector3(.8f, .8f, -2.3f) };
            }
        }

        /// <summary>The outer end of a wing: the widest point of the body or its flaps.</summary>
        static Vector3 WingTip(CarVisual visual, Vector3 without)
        {
            MachineInstance machine = visual.CraftedMachine;
            Transform body = machine != null ? machine.Node("body") : null;
            if (body == null) return without;
            Vector3 tip = Vector3.zero;
            foreach (MeshFilter part in body.GetComponentsInChildren<MeshFilter>())
            {
                if (part.sharedMesh == null) continue;
                Bounds b = part.sharedMesh.bounds;
                Vector3 end = body.InverseTransformPoint(part.transform.TransformPoint(new Vector3(b.max.x, b.center.y, b.center.z)));
                if (end.x > tip.x) tip = end;
            }
            return tip.x > 1.2f ? new Vector3(tip.x - .04f, without.y, without.z) : without;
        }
    }
}
