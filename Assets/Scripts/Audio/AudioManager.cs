using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    public enum SfxId
    {
        Slipstream,
        Horn,
        Pickup,
        Coin,
        Boost,
        Shield,
        Rocket,
        Explosion,
        Drop,
        Shockwave,
        Freeze,
        Magnet,
        Giant,
        Teleport,
        Bump,
        Land,
        CountdownBeep,
        GoBeep,
        Lap,
        Finish,
        Click,
        Break
    }

    /// <summary>
    /// All sound effects are synthesised at runtime — no audio files in the project. Each one is a
    /// short cartoon blip built from sine/square/noise with a pitch sweep and an envelope.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        const int SampleRate = 44100;

        readonly Dictionary<SfxId, AudioClip> _clips = new Dictionary<SfxId, AudioClip>();
        AudioSource[] _sources;
        int _next;

        public float SfxVolume = 0.55f;

        void Awake()
        {
            Instance = this;
            _sources = new AudioSource[10];
            for (int i = 0; i < _sources.Length; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _sources[i] = src;
            }
            BuildClips();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void Play(SfxId id, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            if (Instance != null) Instance.PlayLocal(id, volume, pitch);
        }

        public static void Play(SfxId id)
        {
            if (Instance != null) Instance.PlayLocal(id, 1f, 1f);
        }

        public void PlayLocal(SfxId id, float volume, float pitch)
        {
            AudioClip clip;
            if (!_clips.TryGetValue(id, out clip) || clip == null) return;

            var src = _sources[_next];
            _next = (_next + 1) % _sources.Length;
            src.pitch = Mathf.Clamp(pitch * Random.Range(0.96f, 1.05f), 0.35f, 2.5f);
            src.PlayOneShot(clip, Mathf.Clamp01(volume * SfxVolume));
        }

        // ==================================================================================
        void BuildClips()
        {
            var noise = new System.Random(284);
            float gust = 0;
            _clips[SfxId.Slipstream] = Synth("slipstream", 2f, (t, seconds) =>
            {
                gust = Mathf.Lerp(gust, (float)noise.NextDouble() * 2 - 1, .16f);
                return gust * Mathf.Sin(t * Mathf.PI) * (1.25f + .3f * Mathf.Sin(seconds * 13));
            });
            _clips[SfxId.Horn] = Synth("horn", .52f, (t, seconds) =>
                (t < .32f || t > .4f ? 1 : 0) * Mathf.Min(1, (1 - t) * 20) *
                (.38f * Mathf.Sin(2 * Mathf.PI * 342 * seconds) + .29f * Mathf.Sin(2 * Mathf.PI * 431 * seconds)));
            _clips[SfxId.Pickup] = Synth("pickup", 0.22f, (t, n) => Blip(t, n, 620f, 1180f, Wave.Square, 0f));
            _clips[SfxId.Coin] = Synth("coin", 0.30f, (t, n) => Blip(t, n, 990f, 1560f, Wave.Sine, 0f));
            _clips[SfxId.Boost] = Synth("boost", 0.55f, (t, n) => Blip(t, n, 180f, 900f, Wave.Saw, 0.15f));
            _clips[SfxId.Shield] = Synth("shield", 0.55f, (t, n) => Chord(t, n, 440f));
            _clips[SfxId.Rocket] = Synth("rocket", 0.60f, (t, n) => Blip(t, n, 900f, 260f, Wave.Saw, 0.45f));
            _clips[SfxId.Explosion] = Synth("boom", 0.65f, (t, n) => Boom(t, n));
            _clips[SfxId.Drop] = Synth("drop", 0.24f, (t, n) => Blip(t, n, 700f, 180f, Wave.Sine, 0f));
            _clips[SfxId.Shockwave] = Synth("shock", 0.70f, (t, n) => Blip(t, n, 320f, 60f, Wave.Square, 0.35f));
            _clips[SfxId.Freeze] = Synth("freeze", 0.60f, (t, n) => Blip(t, n, 1500f, 2400f, Wave.Sine, 0.05f));
            _clips[SfxId.Magnet] = Synth("magnet", 0.45f, (t, n) => Wobble(t, n, 520f, 22f));
            _clips[SfxId.Giant] = Synth("giant", 0.60f, (t, n) => Blip(t, n, 420f, 120f, Wave.Square, 0.1f));
            _clips[SfxId.Teleport] = Synth("warp", 0.45f, (t, n) => Wobble(t, n, 900f, 40f));
            _clips[SfxId.Bump] = Synth("bump", 0.20f, (t, n) => Boom(t, n) * 0.7f);
            _clips[SfxId.Land] = Synth("land", 0.25f, (t, n) => Blip(t, n, 220f, 90f, Wave.Sine, 0.25f));
            _clips[SfxId.CountdownBeep] = Synth("beep", 0.28f, (t, n) => Blip(t, n, 520f, 520f, Wave.Square, 0f));
            _clips[SfxId.GoBeep] = Synth("go", 0.55f, (t, n) => Blip(t, n, 780f, 1040f, Wave.Square, 0f));
            _clips[SfxId.Lap] = Synth("lap", 0.40f, (t, n) => Arpeggio(t, n, new[] { 660f, 880f }));
            _clips[SfxId.Finish] = Synth("fanfare", 1.20f, (t, n) => Arpeggio(t, n, new[] { 523f, 659f, 784f, 1046f }));
            _clips[SfxId.Click] = Synth("click", 0.10f, (t, n) => Blip(t, n, 880f, 880f, Wave.Square, 0f));
            _clips[SfxId.Break] = Synth("break", 0.35f, (t, n) => Boom(t, n) * 0.8f + Blip(t, n, 1400f, 300f, Wave.Square, 0.3f) * 0.4f);
        }

        delegate float SampleFunc(float t01, float seconds);

        enum Wave { Sine, Square, Saw }

        AudioClip Synth(string name, float duration, SampleFunc fn)
        {
            int count = Mathf.Max(16, Mathf.RoundToInt(duration * SampleRate));
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t01 = i / (float)count;
                float seconds = i / (float)SampleRate;
                data[i] = Mathf.Clamp(fn(t01, seconds), -1f, 1f);
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Osc(Wave wave, float phase)
        {
            switch (wave)
            {
                case Wave.Square: return Mathf.Sin(phase) >= 0f ? 0.6f : -0.6f;
                case Wave.Saw: return Mathf.Repeat(phase / (Mathf.PI * 2f), 1f) * 2f - 1f;
                default: return Mathf.Sin(phase);
            }
        }

        /// <summary>Pitch sweep from one frequency to another with an exponential decay.</summary>
        static float Blip(float t01, float seconds, float fromHz, float toHz, Wave wave, float noise)
        {
            float freq = Mathf.Lerp(fromHz, toHz, t01);
            float phase = seconds * freq * Mathf.PI * 2f;
            float env = Mathf.Exp(-t01 * 4.5f) * (1f - Mathf.Pow(t01, 8f));
            float value = Osc(wave, phase);
            if (noise > 0f) value = Mathf.Lerp(value, Random.value * 2f - 1f, noise);
            return value * env * 0.8f;
        }

        static float Chord(float t01, float seconds, float root)
        {
            float env = Mathf.Exp(-t01 * 3f) * (1f - Mathf.Pow(t01, 6f));
            float v = Mathf.Sin(seconds * root * Mathf.PI * 2f)
                    + Mathf.Sin(seconds * root * 1.25f * Mathf.PI * 2f) * 0.7f
                    + Mathf.Sin(seconds * root * 1.5f * Mathf.PI * 2f) * 0.5f;
            return v * env * 0.35f;
        }

        static float Wobble(float t01, float seconds, float baseHz, float wobbleHz)
        {
            float freq = baseHz * (1f + 0.35f * Mathf.Sin(seconds * wobbleHz * Mathf.PI * 2f));
            float env = Mathf.Exp(-t01 * 3.5f);
            return Mathf.Sin(seconds * freq * Mathf.PI * 2f) * env * 0.7f;
        }

        static float Boom(float t01, float seconds)
        {
            float env = Mathf.Exp(-t01 * 7f);
            float rumble = Mathf.Sin(seconds * Mathf.Lerp(140f, 40f, t01) * Mathf.PI * 2f);
            float noise = Random.value * 2f - 1f;
            return Mathf.Lerp(noise, rumble, 0.45f) * env;
        }

        static float Arpeggio(float t01, float seconds, float[] notes)
        {
            int index = Mathf.Clamp(Mathf.FloorToInt(t01 * notes.Length), 0, notes.Length - 1);
            float local = t01 * notes.Length - index;
            float env = Mathf.Exp(-local * 3f) * (1f - Mathf.Pow(t01, 10f));
            return Mathf.Sin(seconds * notes[index] * Mathf.PI * 2f) * env * 0.6f;
        }
    }
}
