using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Short engine loops made in code, one for each modern vehicle; the classic ones keep their old buzz.
    /// Every part repeats a whole number of times within the loop, so nothing clicks where it starts again.
    /// A phone speaker plays next to nothing below 450 Hz, so each one also has enough above that.
    /// <see cref="CarStatusFX"/> drives pitch (0.55 standing to 2.45 with boost) and volume.
    /// </summary>
    public static class EngineSounds
    {
        const int Rate = 22050;              // one second, enough for these low sounds
        const float Tau = Mathf.PI * 2f;

        static AudioClip _electric, _fourCylinder, _waterJet, _turbine, _diesel;

        /// <summary>Frees the loops, when the game ends and when the editor starts it again.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Release()
        {
            Free(ref _electric);
            Free(ref _fourCylinder);
            Free(ref _waterJet);
            Free(ref _turbine);
            Free(ref _diesel);
            foreach (var clip in Motors.Values) if (clip) Object.DestroyImmediate(clip);
            Motors.Clear();
        }

        static void Free(ref AudioClip clip)
        {
            if (clip != null) Object.DestroyImmediate(clip);   // while the game quits no later frame would do it
            clip = null;
        }

        /// <summary>The loop of a modern vehicle, or null for the classic ones.</summary>
        public static AudioClip For(MachineId machine)
        {
            switch (machine)
            {
                case MachineId.TukTuk: return FleetMotor(machine, 74, 1);
                case MachineId.MonsterTruck: return FleetMotor(machine, 43, 3);
                case MachineId.Kart: return FleetMotor(machine, 163, 1);
                case MachineId.IceVan: return FleetMotor(machine, 59, 3);
                case MachineId.Snowmobile: return FleetMotor(machine, 116, 1);
                case MachineId.Airboat: return FleetMotor(machine, 81, 17);
                case MachineId.Quffa: return FleetMotor(machine, 97, 1);
                case MachineId.Helicopter: return FleetMotor(machine, 32, 8);
                case MachineId.Hypercar:
                    if (_electric == null) _electric = Clip("engine_electric", Electric(), 0.12f);
                    return _electric;
                case MachineId.Superbike:
                    if (_fourCylinder == null) _fourCylinder = Clip("engine_four", FourCylinder(), 0.165f);
                    return _fourCylinder;
                case MachineId.Hydrofoil:
                    if (_waterJet == null) _waterJet = Clip("engine_waterjet", WaterJet(), 0.17f);
                    return _waterJet;
                case MachineId.SportJet:
                    if (_turbine == null) _turbine = Clip("engine_turbine", Turbine(), 0.12f);
                    return _turbine;
                case MachineId.RaceTank:
                    if (_diesel == null) _diesel = Clip("engine_diesel", Diesel(), 0.19f);
                    return _diesel;
                default:
                    return null;
            }
        }

        static readonly System.Collections.Generic.Dictionary<MachineId, AudioClip> Motors = new();

        static AudioClip FleetMotor(MachineId id, int rpmHz, int pulse)
        {
            if (Motors.TryGetValue(id, out var clip) && clip != null) return clip;
            var d = BandNoise(rpmHz, 970 + rpmHz, .31f);
            Normalise(d, .23f);
            AddTone(d, rpmHz, .55f);
            AddTone(d, rpmHz * 2, .26f);
            AddTone(d, rpmHz * 4, .14f);
            for (int i = 0; i < d.Length; ++i)
                d[i] *= .72f + .28f * Mathf.Cos(2f * Mathf.PI * pulse * i / Rate);
            return Motors[id] = Clip("motor_" + id, d, .15f);
        }

        static float[] Electric()
        {
            var d = new float[Rate];
            AddTone(d, 210, 0.42f);
            AddTone(d, 213, 0.26f);
            AddTone(d, 420, 0.34f);
            AddTone(d, 630, 0.26f);
            AddTone(d, 840, 0.20f);
            AddTone(d, 1050, 0.14f);
            AddTone(d, 1470, 0.11f);
            AddTone(d, 1476, 0.08f);
            return d;
        }

        // Four even bangs with a weak half beat below them, throaty around 900 Hz.
        static float[] FourCylinder()
        {
            const int half = 75;             // Hz, half the firing rate
            int n = Rate / half;             // exactly 294 samples
            var period = new float[n];
            for (int k = 1; k <= 44; k++)
            {
                float hz = half * k;
                float order = k * 0.5f;
                float throat = 1f + 1.7f * Mathf.Exp(-Sq((hz - 900f) / 380f));
                float amp = (k % 2 == 0 ? 1f : 0.24f) / Mathf.Pow(order, 1.05f) * throat;
                float phase = k * k * 0.41f; // spread, otherwise all peaks fall together
                for (int i = 0; i < n; i++)
                    period[i] += amp * Mathf.Sin(Tau * k * i / n + phase);
            }
            var d = Repeat(period);
            for (int i = 0; i < d.Length; i++) d[i] = Soft(d[i] * 0.55f);
            return d;
        }

        // A quiet hum under rushing water.
        static float[] WaterJet()
        {
            var d = BandNoise(5, 620f, 0.55f);
            for (int i = 0; i < d.Length; i++)
                d[i] *= 0.9f + 0.22f * Mathf.Sin(Tau * 3f * i / Rate) + 0.12f * Mathf.Sin(Tau * 7f * i / Rate + 1f);
            Normalise(d, 0.42f);
            AddTone(d, 96, 0.52f);
            AddTone(d, 192, 0.26f);
            AddTone(d, 288, 0.12f);
            return d;
        }

        // Rushing air, a low rumble and two soft whistles of the fan.
        static float[] Turbine()
        {
            var d = BandNoise(11, 780f, 0.50f);
            Normalise(d, 0.62f);
            var hiss = BandNoise(23, 2300f, 0.8f);
            Normalise(hiss, 0.16f);
            for (int i = 0; i < d.Length; i++) d[i] += hiss[i];
            AddTone(d, 62, 0.34f);
            AddTone(d, 1240, 0.10f);
            AddTone(d, 1247, 0.07f);
            AddTone(d, 1860, 0.045f);
            return d;
        }

        // Fifty short knocks a second, each a little different, every second one stronger: a thump, the ring of
        // the housing and a bright clatter.
        static float[] Diesel()
        {
            const int knocks = 50;
            int n = Rate / knocks;           // exactly 441 samples
            var d = new float[Rate];
            var random = new System.Random(7);
            for (int k = 0; k < knocks; k++)
            {
                float force = 0.72f + 0.28f * (float)random.NextDouble() + (k % 2 == 0 ? 0.16f : 0f);
                float ring = 520f + 140f * (float)random.NextDouble();
                float clatter = 1350f + 420f * (float)random.NextDouble();
                for (int i = 0; i < n * 2; i++)
                {
                    float t = i / (float)Rate;
                    float v = force * (0.75f * Mathf.Sin(Tau * 100f * t) * Mathf.Exp(-t * 62f)
                                     + 0.92f * Mathf.Sin(Tau * ring * t) * Mathf.Exp(-t * 125f)
                                     + 0.75f * Mathf.Sin(Tau * clatter * t) * Mathf.Exp(-t * 290f));
                    d[(k * n + i) % Rate] += v;
                }
            }
            for (int i = 0; i < d.Length; i++) d[i] = Soft(d[i] * 1.65f);
            AddTone(d, 50, 0.18f);
            return d;
        }

        // ---------------------------------------------------------------- helpers

        static float Sq(float v) { return v * v; }

        static float Soft(float v) { return v / (1f + Mathf.Abs(v)); }

        static void AddTone(float[] d, int hz, float amp)
        {
            for (int i = 0; i < d.Length; i++) d[i] += amp * Mathf.Sin(Tau * hz * i / Rate);
        }

        static float[] Repeat(float[] period)
        {
            var d = new float[Rate];
            for (int i = 0; i < d.Length; i++) d[i] = period[i % period.Length];
            return d;
        }

        /// <summary>
        /// Noise around one frequency. The filter runs round the same second twice and only the second
        /// round is kept: by then it has settled, so the end runs into the start without a step.
        /// </summary>
        static float[] BandNoise(int seed, float hz, float width)
        {
            var random = new System.Random(seed);
            var white = new float[Rate];
            for (int i = 0; i < white.Length; i++) white[i] = (float)(random.NextDouble() * 2.0 - 1.0);

            var d = new float[Rate];
            float f = 2f * Mathf.Sin(Mathf.PI * hz / Rate);
            float low = 0f, band = 0f;
            for (int i = 0; i < Rate * 2; i++)
            {
                low += f * band;
                float high = white[i % Rate] - low - width * 2f * band;
                band += f * high;
                d[i % Rate] = band;
            }
            return d;
        }

        /// <summary>Scales the sound so that its loudness (root mean square) is <paramref name="level"/>.</summary>
        static void Normalise(float[] d, float level)
        {
            double sum = 0.0;
            for (int i = 0; i < d.Length; i++) sum += d[i] * d[i];
            float rms = Mathf.Sqrt((float)(sum / d.Length));
            if (rms < 1e-6f) return;
            float k = level / rms;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
        }

        static AudioClip Clip(string name, float[] d, float level)
        {
            Normalise(d, level);
            for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(d[i], -0.98f, 0.98f);
            var clip = AudioClip.Create(name, d.Length, 1, Rate, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
