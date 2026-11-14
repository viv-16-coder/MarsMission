// AI-assisted: Claude Code
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>Particle looks (all pooled UI Images, no ParticleSystem).</summary>
    public enum ParticlePreset { EngineFlame, Sparks, Dust, AirVent, Glow }

    /// <summary>A continuous particle source. Move it with Position; stop it with Stop().</summary>
    public sealed class ParticleEmitter
    {
        /// <summary>The rect the particles live in (positions are in its local space).</summary>
        public RectTransform Space;
        /// <summary>Spawn point in Space's local coordinates.</summary>
        public Vector2 Position;
        /// <summary>Half-size of a box around Position to spawn in (zero = a point).</summary>
        public Vector2 Area;
        /// <summary>Emission direction in degrees (90 = up, -90 = down).</summary>
        public float AngleDeg;
        /// <summary>Particles per second.</summary>
        public float Rate;
        internal ParticlePreset preset;
        internal float accumulator;
        internal bool stopped;

        /// <summary>Stops emitting; live particles fade out naturally.</summary>
        public void Stop() => stopped = true;
    }

    /// <summary>
    /// Pooled UI-Image particles (WebGL safe). Presets: EngineFlame, Sparks, Dust, AirVent, Glow.
    /// Particles are parented to the rect you emit into, so they hide with their screen.
    /// </summary>
    public sealed class Particles : MonoBehaviour
    {
        private const int PoolSize = 320;

        private struct Settings
        {
            public float lifeMin, lifeMax, speedMin, speedMax, spreadDeg, size0, size1, gravity, drag;
            public Color color0, color1;
            public bool round, fadeIn;
        }

        private struct Particle
        {
            public bool alive;
            public Vector2 pos, vel;
            public float life, maxLife, size0, size1, gravity, drag;
            public Color color0, color1;
            public bool fadeIn;
        }

        private static Particles instance;
        private Image[] images;
        private RectTransform[] rects;
        private Particle[] particles;
        private int cursor;
        private readonly List<ParticleEmitter> emitters = new List<ParticleEmitter>();

        /// <summary>Creates the pool. Call once from Bootstrap with a hidden parking rect.</summary>
        public void Initialize(RectTransform parking)
        {
            instance = this;
            images = new Image[PoolSize];
            rects = new RectTransform[PoolSize];
            particles = new Particle[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var rt = UIKit.Rect("Particle", parking);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                var img = rt.gameObject.AddComponent<Image>();
                img.raycastTarget = false;
                rt.gameObject.SetActive(false);
                images[i] = img;
                rects[i] = rt;
            }
        }

        /// <summary>Emits a burst of particles at a local position inside a rect.</summary>
        public static void Emit(ParticlePreset preset, RectTransform space, Vector2 localPos, int count, float angleDeg = 90f)
        {
            if (instance == null || space == null) return;
            var s = Get(preset);
            for (int i = 0; i < count; i++) instance.Spawn(s, space, localPos, angleDeg);
        }

        /// <summary>Starts a continuous emitter. Keep the returned emitter to move or stop it.</summary>
        public static ParticleEmitter StartEmitter(ParticlePreset preset, RectTransform space, Vector2 localPos,
            float ratePerSecond, float angleDeg = 90f)
        {
            var e = new ParticleEmitter { preset = preset, Space = space, Position = localPos, Rate = ratePerSecond, AngleDeg = angleDeg };
            if (instance != null) instance.emitters.Add(e);
            return e;
        }

        /// <summary>Stops every emitter (optionally only those in one rect) and hides their live particles.</summary>
        public static void StopAll(RectTransform space = null)
        {
            if (instance == null) return;
            for (int i = 0; i < instance.emitters.Count; i++)
            {
                if (space == null || instance.emitters[i].Space == space) instance.emitters[i].stopped = true;
            }
            for (int i = 0; i < PoolSize; i++)
            {
                if (!instance.particles[i].alive) continue;
                if (space != null && instance.rects[i] != null && instance.rects[i].parent != space) continue;
                instance.Kill(i);
            }
        }

        private void Spawn(Settings s, RectTransform space, Vector2 pos, float angleDeg)
        {
            int i = cursor;
            cursor = (cursor + 1) % PoolSize;
            if (images[i] == null) return; // pool image was destroyed with a screen; skip
            var rt = rects[i];
            if (rt.parent != space) rt.SetParent(space, false);
            rt.SetAsLastSibling();
            rt.localRotation = Quaternion.identity;
            images[i].sprite = s.round ? ProcTex.Circle : ProcTex.GlowCircle;

            float angle = (angleDeg + Random.Range(-s.spreadDeg, s.spreadDeg) * 0.5f) * Mathf.Deg2Rad;
            float speed = Random.Range(s.speedMin, s.speedMax);
            particles[i] = new Particle
            {
                alive = true,
                pos = pos,
                vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
                life = 0f,
                maxLife = Random.Range(s.lifeMin, s.lifeMax),
                size0 = s.size0,
                size1 = s.size1,
                gravity = s.gravity,
                drag = s.drag,
                color0 = s.color0,
                color1 = s.color1,
                fadeIn = s.fadeIn
            };
            Draw(i);
            rt.gameObject.SetActive(true);
        }

        private void Kill(int i)
        {
            particles[i].alive = false;
            if (rects[i] != null) rects[i].gameObject.SetActive(false);
        }

        private void Update()
        {
            if (particles == null) return;
            float dt = Time.unscaledDeltaTime;

            for (int e = emitters.Count - 1; e >= 0; e--)
            {
                var em = emitters[e];
                if (em.stopped || em.Space == null) { emitters.RemoveAt(e); continue; }
                if (!em.Space.gameObject.activeInHierarchy) continue;
                em.accumulator += em.Rate * dt;
                var s = Get(em.preset);
                while (em.accumulator >= 1f)
                {
                    em.accumulator -= 1f;
                    var p = em.Position;
                    if (em.Area.x > 0f || em.Area.y > 0f)
                        p += new Vector2(Random.Range(-em.Area.x, em.Area.x), Random.Range(-em.Area.y, em.Area.y));
                    Spawn(s, em.Space, p, em.AngleDeg);
                }
            }

            for (int i = 0; i < PoolSize; i++)
            {
                if (!particles[i].alive) continue;
                if (rects[i] == null) { particles[i].alive = false; continue; }
                ref var p = ref particles[i];
                p.life += dt;
                if (p.life >= p.maxLife) { Kill(i); continue; }
                p.vel.y += p.gravity * dt;
                p.vel *= Mathf.Max(0f, 1f - p.drag * dt);
                p.pos += p.vel * dt;
                Draw(i);
            }
        }

        private void Draw(int i)
        {
            ref var p = ref particles[i];
            float t = p.maxLife > 0f ? p.life / p.maxLife : 1f;
            float size = Mathf.Lerp(p.size0, p.size1, t);
            var c = Color.Lerp(p.color0, p.color1, t);
            if (p.fadeIn) c.a *= Mathf.Clamp01(t * 5f);
            rects[i].anchoredPosition = p.pos;
            rects[i].sizeDelta = new Vector2(size, size);
            images[i].color = c;
        }

        private static Settings Get(ParticlePreset preset)
        {
            switch (preset)
            {
                case ParticlePreset.EngineFlame:
                    return new Settings
                    {
                        lifeMin = 0.3f, lifeMax = 0.55f, speedMin = 260f, speedMax = 420f, spreadDeg = 16f,
                        size0 = 38f, size1 = 8f, gravity = 0f, drag = 1f,
                        color0 = new Color(1f, 0.93f, 0.65f, 1f), color1 = Palette.WithAlpha(Palette.Rust, 0f)
                    };
                case ParticlePreset.Sparks:
                    return new Settings
                    {
                        lifeMin = 0.25f, lifeMax = 0.6f, speedMin = 180f, speedMax = 480f, spreadDeg = 120f,
                        size0 = 9f, size1 = 2f, gravity = -900f, drag = 0.5f, round = true,
                        color0 = new Color(1f, 0.97f, 0.8f, 1f), color1 = Palette.WithAlpha(Palette.Amber, 0f)
                    };
                case ParticlePreset.Dust:
                    return new Settings
                    {
                        lifeMin = 1.2f, lifeMax = 2.2f, speedMin = 30f, speedMax = 130f, spreadDeg = 160f,
                        size0 = 30f, size1 = 95f, gravity = 10f, drag = 1.5f,
                        color0 = new Color(0.78f, 0.55f, 0.4f, 0.55f), color1 = new Color(0.78f, 0.55f, 0.4f, 0f)
                    };
                case ParticlePreset.AirVent:
                    return new Settings
                    {
                        lifeMin = 0.6f, lifeMax = 1.1f, speedMin = 160f, speedMax = 320f, spreadDeg = 28f,
                        size0 = 14f, size1 = 62f, gravity = 0f, drag = 1.2f,
                        color0 = new Color(0.86f, 0.96f, 1f, 0.7f), color1 = Palette.WithAlpha(Palette.Cyan, 0f)
                    };
                default: // Glow: slow floating motes
                    return new Settings
                    {
                        lifeMin = 3f, lifeMax = 6f, speedMin = 8f, speedMax = 30f, spreadDeg = 70f,
                        size0 = 10f, size1 = 20f, gravity = 0f, drag = 0f, fadeIn = true,
                        color0 = Palette.WithAlpha(Palette.Cyan, 0.55f), color1 = Palette.WithAlpha(Palette.Cyan, 0f)
                    };
            }
        }
    }
}
