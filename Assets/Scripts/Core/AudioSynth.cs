// AI-assisted: Claude Code
using System;
using UnityEngine;

namespace MarsMission
{
    /// <summary>Every generated sound effect.</summary>
    public enum Sfx { UiClick, UiHover, Countdown, Liftoff, Alarm, Whoosh, Success, Fail, RadioBlip, Weld }

    /// <summary>
    /// Generates every sound in code with AudioClip.Create (no audio files). Audio only starts after the first
    /// click (browser rule). Mute lasts for the session.
    /// </summary>
    public sealed class AudioSynth : MonoBehaviour
    {
        private const int SampleRate = 22050;
        private const int SourcePoolSize = 8;
        private const float MasterVolume = 0.35f;
        private const float AmbientVolume = 0.22f;
        private const float AmbientSeconds = 8f;
        private const float HoverVolume = 0.35f;
        private static readonly float[] SuccessNotes = { 523.25f, 659.25f, 783.99f, 1046.5f }; // C5 E5 G5 C6
        private static readonly float[] FailNotes = { 392f, 311.13f, 261.63f }; // G4 Eb4 C4

        private static AudioSynth instance;
        private static bool muted;
        private static bool unlocked;

        private AudioClip[] clips;
        private AudioClip ambientClip;
        private AudioSource[] pool;
        private AudioSource ambient;
        private int nextSource;

        /// <summary>True if sound is muted for this session.</summary>
        public static bool Muted => muted;

        /// <summary>Raised when mute changes, so every mute button can update its text.</summary>
        public static event Action<bool> MuteChanged;

        /// <summary>Resets static state (used when entering Play mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            instance = null;
            muted = false;
            unlocked = false;
            MuteChanged = null;
        }

        /// <summary>Creates the audio sources and generates every clip. Call once from Bootstrap.</summary>
        public void Initialize()
        {
            instance = this;
            pool = new AudioSource[SourcePoolSize];
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i] = gameObject.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
                pool[i].spatialBlend = 0f;
            }
            ambient = gameObject.AddComponent<AudioSource>();
            ambient.playOnAwake = false;
            ambient.loop = true;
            ambient.volume = AmbientVolume * MasterVolume;

            var values = (Sfx[])Enum.GetValues(typeof(Sfx));
            clips = new AudioClip[values.Length];
            for (int i = 0; i < values.Length; i++) clips[(int)values[i]] = Generate(values[i]);
            ambientClip = MakeClip("AmbientDrone", AmbientSeconds, AmbientSample);
            ambient.clip = ambientClip;
            ApplyVolume();
            GameSettings.Changed += ApplyVolume;
        }

        /// <summary>Applies mute and the Settings volume to everything that plays.</summary>
        public static void ApplyVolume() => AudioListener.volume = muted ? 0f : GameSettings.Volume;

        /// <summary>Plays a one-shot sound (ignored until the first click, or if not initialised).</summary>
        public static void Play(Sfx sfx, float volume = 1f, float pitch = 1f)
        {
            if (instance == null || !unlocked || instance.clips == null) return;
            var source = instance.NextSource();
            source.loop = false;
            source.pitch = pitch;
            source.volume = MasterVolume * volume * (sfx == Sfx.UiHover ? HoverVolume : 1f);
            source.clip = instance.clips[(int)sfx];
            source.Play();
        }

        /// <summary>Starts a looping sound (for example the alarm or rumble). Returns the source so you can Stop it.</summary>
        public static AudioSource PlayLoop(Sfx sfx, float volume = 1f)
        {
            if (instance == null || !unlocked || instance.clips == null) return null;
            var source = instance.NextSource();
            source.loop = true;
            source.pitch = 1f;
            source.volume = MasterVolume * volume;
            source.clip = instance.clips[(int)sfx];
            source.Play();
            return source;
        }

        /// <summary>Stops a looping source returned by PlayLoop (safe with null).</summary>
        public static void StopLoop(AudioSource source)
        {
            if (source == null) return;
            source.Stop();
            source.loop = false;
        }

        /// <summary>Call on any click: unlocks audio (browser rule) and starts the ambient drone.</summary>
        public static void NotifyUserGesture()
        {
            if (unlocked) return;
            unlocked = true;
            if (instance != null && instance.ambient != null && !instance.ambient.isPlaying) instance.ambient.Play();
        }

        /// <summary>Mutes or unmutes everything for the rest of the session.</summary>
        public static void SetMuted(bool value)
        {
            muted = value;
            ApplyVolume();
            MuteChanged?.Invoke(muted);
        }

        /// <summary>Flips mute.</summary>
        public static void ToggleMute() => SetMuted(!muted);

        private AudioSource NextSource()
        {
            // Prefer a free source; otherwise steal round-robin (never steal a looping one if avoidable).
            for (int i = 0; i < pool.Length; i++)
            {
                var s = pool[(nextSource + i) % pool.Length];
                if (!s.isPlaying) { nextSource = (nextSource + i + 1) % pool.Length; return s; }
            }
            for (int i = 0; i < pool.Length; i++)
            {
                var s = pool[(nextSource + i) % pool.Length];
                if (!s.loop) { nextSource = (nextSource + i + 1) % pool.Length; return s; }
            }
            var fallback = pool[nextSource];
            nextSource = (nextSource + 1) % pool.Length;
            return fallback;
        }

        // ---------------- Synthesis ----------------

        private delegate float SampleFn(float t, float duration, System.Random rng, ref float state);

        private static AudioClip MakeClip(string name, float seconds, SampleFn fn)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds * SampleRate));
            var data = new float[n];
            var rng = new System.Random(name.GetHashCode());
            float state = 0f, peak = 0.0001f;
            for (int i = 0; i < n; i++)
            {
                data[i] = fn((float)i / SampleRate, seconds, rng, ref state);
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }
            float gain = 0.9f / peak;
            for (int i = 0; i < n; i++) data[i] *= gain;
            var clip = AudioClip.Create(name, n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip Generate(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.UiClick: return MakeClip("UiClick", 0.035f, ClickSample);
                case Sfx.UiHover: return MakeClip("UiHover", 0.03f, HoverSample);
                case Sfx.Countdown: return MakeClip("Countdown", 0.2f, CountdownSample);
                case Sfx.Liftoff: return MakeClip("Liftoff", 3.5f, LiftoffSample);
                case Sfx.Alarm: return MakeClip("Alarm", 1f, AlarmSample);
                case Sfx.Whoosh: return MakeClip("Whoosh", 0.9f, WhooshSample);
                case Sfx.Success: return MakeClip("Success", 0.8f, SuccessSample);
                case Sfx.Fail: return MakeClip("Fail", 0.9f, FailSample);
                case Sfx.RadioBlip: return MakeClip("RadioBlip", 0.16f, RadioSample);
                default: return MakeClip("Weld", 0.6f, WeldSample);
            }
        }

        private static float Sine(float freq, float t) => Mathf.Sin(2f * Mathf.PI * freq * t);
        private static float Noise(System.Random rng) => (float)(rng.NextDouble() * 2.0 - 1.0);
        private static float Envelope(float t, float duration, float attack, float release) =>
            Mathf.Clamp01(t / attack) * Mathf.Clamp01((duration - t) / release);

        private static float ClickSample(float t, float d, System.Random rng, ref float s) =>
            (Sine(1800f, t) * 0.8f + Noise(rng) * 0.2f) * Mathf.Exp(-t * 140f);

        private static float HoverSample(float t, float d, System.Random rng, ref float s) =>
            Sine(1250f, t) * Mathf.Exp(-t * 180f);

        private static float CountdownSample(float t, float d, System.Random rng, ref float s) =>
            (Sine(880f, t) + 0.3f * Sine(1760f, t)) * Envelope(t, d, 0.005f, 0.08f);

        private static float LiftoffSample(float t, float d, System.Random rng, ref float s)
        {
            s += (Noise(rng) - s) * 0.035f; // one-pole low-pass filtered noise
            float rumble = s * 6f + 0.35f * Sine(38f + 6f * t, t);
            return rumble * Envelope(t, d, 0.4f, 1.2f);
        }

        private static float AlarmSample(float t, float d, System.Random rng, ref float s)
        {
            float freq = (int)(t / 0.25f) % 2 == 0 ? 660f : 880f;
            float wave = (float)Math.Tanh(3f * Sine(freq, t));
            return wave * Envelope(t, d, 0.01f, 0.05f);
        }

        private static float WhooshSample(float t, float d, System.Random rng, ref float s)
        {
            float sweep = Mathf.Sin(Mathf.PI * t / d);
            s += (Noise(rng) - s) * Mathf.Lerp(0.02f, 0.3f, sweep);
            return s * sweep;
        }

        private static float SuccessSample(float t, float d, System.Random rng, ref float s)
        {
            var notes = SuccessNotes;
            const float step = 0.12f;
            float sum = 0f;
            for (int i = 0; i < notes.Length; i++)
            {
                float lt = t - i * step;
                if (lt < 0f) continue;
                sum += (Sine(notes[i], lt) + 0.25f * Sine(notes[i] * 2f, lt)) * Mathf.Exp(-lt * 5f);
            }
            return sum * Envelope(t, d, 0.003f, 0.1f);
        }

        private static float FailSample(float t, float d, System.Random rng, ref float s)
        {
            var notes = FailNotes;
            const float step = 0.25f;
            int i = Mathf.Min(notes.Length - 1, (int)(t / step));
            float lt = t - i * step;
            float tri = Mathf.Asin(Sine(notes[i], t)) * 0.6366f;
            return tri * Mathf.Exp(-lt * 3f) * Envelope(t, d, 0.005f, 0.1f);
        }

        private static float RadioSample(float t, float d, System.Random rng, ref float s)
        {
            bool beep = t < 0.045f || (t > 0.075f && t < 0.12f);
            float tone = beep ? Sine(1400f, t) * 0.8f : 0f;
            return (tone + Noise(rng) * 0.12f) * Envelope(t, d, 0.003f, 0.02f);
        }

        private static float WeldSample(float t, float d, System.Random rng, ref float s)
        {
            // Crackle: random bursts of high-passed noise.
            float n = Noise(rng);
            float hp = n - s;
            s = n;
            bool burst = rng.NextDouble() < 0.18;
            return hp * (burst ? 1f : 0.15f) * Envelope(t, d, 0.01f, 0.15f);
        }

        private static float AmbientSample(float t, float d, System.Random rng, ref float s)
        {
            // All frequencies complete whole cycles in 8 s, so the loop is seamless.
            float lfo = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / d);
            return (Sine(55f, t) + 0.6f * Sine(82.5f, t) + 0.25f * Sine(110f, t) * lfo) * lfo;
        }
    }
}
