// AI-assisted: Claude Code
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Builds the walkable ship cutaway: eight rooms on the main deck joined by sliding bulkhead doors, plus the
    /// Observation Deck above the Bridge. Each room has its own colour temperature, light cones and living detail.
    /// </summary>
    public sealed class ShipInterior
    {
        public const int Engine = 0, Power = 1, Cargo = 2, Storage = 3, Galley = 4, Lab = 5, Quarters = 6, Bridge = 7, Deck = 8;
        public const float RoomW = 880f, Left = 60f, FloorY = 170f, CeilY = 570f, DeckY = 640f;
        public static readonly string[] Names = { "ENGINE ROOM", "POWER BAY", "CARGO BAY", "STORAGE LOCKER", "GALLEY AND BIO-LAB", "SCIENCE LAB", "CREW QUARTERS", "BRIDGE", "OBSERVATION DECK" };
        public static float WorldWidth => Left * 2f + RoomW * 8f;

        private static readonly Color[] Tint =
        {
            new Color(0.30f, 0.17f, 0.13f), new Color(0.14f, 0.20f, 0.33f), new Color(0.22f, 0.20f, 0.19f), new Color(0.18f, 0.21f, 0.26f),
            new Color(0.20f, 0.24f, 0.20f), new Color(0.13f, 0.22f, 0.28f), new Color(0.24f, 0.19f, 0.24f), new Color(0.12f, 0.17f, 0.31f)
        };
        private static readonly Color[] Accent =
        {
            new Color32(0xE2, 0x71, 0x3C, 0xFF), new Color32(0x5C, 0x8F, 0xEA, 0xFF), new Color32(0xD9, 0xA8, 0x77, 0xFF), new Color32(0xA9, 0xB3, 0xCB, 0xFF),
            new Color32(0x6C, 0xC5, 0x9A, 0xFF), new Color32(0x5B, 0xC8, 0xE8, 0xFF), new Color32(0xC9, 0x5A, 0x1E, 0xFF), new Color32(0x5B, 0xC8, 0xE8, 0xFF)
        };

        public readonly Image[] Hazard = new Image[8];
        private WalkWorld w;

        public static float RoomX(int room) => Left + (room == Deck ? Bridge : room) * RoomW;
        public static float RoomCenter(int room) => RoomX(room) + RoomW * 0.5f;
        public static int RoomAt(float x) => Mathf.Clamp(Mathf.FloorToInt((x - Left) / RoomW), 0, 7);
        public static Color AccentOf(int room) => Accent[Mathf.Clamp(room == Deck ? Bridge : room, 0, 7)];

        /// <summary>Builds everything into the world and registers floors, doors and the ladder.</summary>
        public void Build(WalkWorld world)
        {
            w = world;
            float width = WorldWidth;
            // Hull shell with plating, behind the rooms.
            Draw.Box(w.Back, "Hull Shell", 20f, 96f, width - 40f, 540f, new Color(0.34f, 0.33f, 0.36f), 60f);
            Draw.Box(w.Back, "Hull Specular", 60f, 612f, width - 120f, 8f, new Color(1f, 0.93f, 0.8f, 0.28f), 4f);
            Draw.Box(w.Back, "Keel", 60f, 96f, width - 120f, 26f, new Color(0.2f, 0.2f, 0.25f), 10f);
            for (float x = 140f; x < width - 100f; x += 220f)
                Draw.Box(w.Back, "Panel Seam", x, 100f, 2f, 530f, new Color(0f, 0f, 0f, 0.28f), 1f);
            float bx = RoomX(Bridge);
            Draw.Box(w.Back, "Deck Shell", bx + 30f, 600f, RoomW - 60f, 390f, new Color(0.34f, 0.33f, 0.36f), 70f);
            Draw.Gradient(w.Back, "Deck Wall", bx + 60f, DeckY, RoomW - 120f, 310f, new Color(0.1f, 0.14f, 0.27f), new Color(0.06f, 0.08f, 0.17f));
            Draw.Box(w.Back, "Deck Floor", bx + 60f, DeckY - 16f, RoomW - 120f, 18f, new Color(0.3f, 0.32f, 0.4f), 3f);
            for (int i = 0; i < 3; i++)
            {
                var glass = Draw.Shape(w.Props, "Deck Porthole", ProcTex.Circle, bx + 190f + i * 200f, DeckY + 120f, 130f, 130f, new Color(0.03f, 0.05f, 0.12f));
                Draw.Shape(glass.transform, "Glint", ProcTex.GlowCircle, 20f, 60f, 60f, 40f, new Color(0.7f, 0.85f, 1f, 0.25f));
                Draw.Shape(w.Props, "Porthole Rim", ProcTex.Ring, bx + 184f + i * 200f, DeckY + 114f, 142f, 142f, new Color(0.7f, 0.68f, 0.62f));
            }

            w.AddFloor(FloorY, Left, Left + RoomW * 8f);
            int deck = w.AddFloor(DeckY, bx + 60f, bx + RoomW - 60f);
            for (int r = 0; r < 8; r++) BuildRoom(r);
            for (int r = 0; r < 7; r++) w.AddDoor(Left + (r + 1) * RoomW, FloorY, 250f, r, r + 1);
            w.AddLadder(bx + 130f, 0, deck);

            // Foreground silhouettes with their own parallax feel (pipes and cables).
            for (float x = 300f; x < width; x += 1150f)
            {
                Draw.Box(w.Front, "Foreground Pipe", x, 0f, 26f, 150f, new Color(0.03f, 0.04f, 0.08f, 0.92f), 6f);
                Draw.Box(w.Front, "Foreground Cable", x - 180f, 132f, 420f, 12f, new Color(0.03f, 0.04f, 0.08f, 0.92f), 6f);
            }
        }

        private void BuildRoom(int r)
        {
            float x = RoomX(r);
            Color tint = Tint[r], accent = Accent[r];
            Draw.Gradient(w.Back, Names[r] + " Wall", x + 12f, FloorY, RoomW - 24f, CeilY - FloorY, Draw.Shade(tint, 1.25f), Draw.Shade(tint, 0.55f));
            for (int i = 1; i < 4; i++)
                Draw.Box(w.Back, "Wall Seam", x + i * RoomW / 4f, FloorY, 2f, CeilY - FloorY, new Color(0f, 0f, 0f, 0.22f), 1f);
            Draw.Box(w.Back, "Wall Rail", x + 12f, FloorY + 150f, RoomW - 24f, 6f, Palette.WithAlpha(accent, 0.35f), 2f);
            Draw.Box(w.Back, "Ceiling", x + 12f, CeilY - 22f, RoomW - 24f, 26f, new Color(0.16f, 0.17f, 0.24f), 4f);
            Draw.Box(w.Back, "Floor Plate", x + 12f, FloorY - 30f, RoomW - 24f, 32f, new Color(0.26f, 0.27f, 0.34f), 4f);
            Draw.Box(w.Back, "Floor Highlight", x + 12f, FloorY - 1f, RoomW - 24f, 2f, new Color(1f, 1f, 1f, 0.22f), 1f);
            Draw.Shape(w.Back, "Floor Reflection", ProcTex.GlowCircle, x + 200f, FloorY - 26f, RoomW - 400f, 26f, Palette.WithAlpha(accent, 0.12f));
            for (int i = 0; i < 2; i++)
            {
                float lx = x + 230f + i * 420f;
                Draw.Box(w.Back, "Ceiling Lamp", lx - 40f, CeilY - 30f, 80f, 10f, new Color(1f, 0.95f, 0.82f), 4f);
                var cone = Draw.Shape(w.Back, "Light Cone", ProcTex.GlowCircle, lx - 190f, FloorY - 40f, 380f, 420f, new Color(1f, 0.9f, 0.72f, 0.07f));
                w.Blink(cone, 0.35f + i * 0.2f);
            }
            Hazard[r] = Draw.Box(w.Front, "Hazard Overlay", x + 12f, FloorY - 30f, RoomW - 24f, CeilY - FloorY + 30f, new Color(0.9f, 0.2f, 0.2f, 0f), 6f);
            var sign = Draw.Box(w.Props, "Room Sign", x + RoomW * 0.5f - 190f, CeilY - 76f, 380f, 40f, Palette.WithAlpha(Palette.NightNavy, 0.85f), 8f);
            Draw.Text(sign.transform, Names[r], 0f, 0f, 380f, 40f, 20f, Draw.Mix(accent, Palette.Beige, 0.5f), true);

            switch (r)
            {
                case Engine:
                    for (int i = 0; i < 3; i++)
                    {
                        Draw.Box(w.Props, "Fuel Tank", x + 70f + i * 110f, FloorY, 90f, 250f, new Color(0.74f, 0.44f, 0.24f), 30f);
                        Draw.Box(w.Props, "Tank Band", x + 70f + i * 110f, FloorY + 150f, 90f, 12f, new Color(0.3f, 0.2f, 0.16f), 2f);
                    }
                    Console(x + 560f, accent, "THRUST");
                    Pipe(x + 420f, 430f, 380f);
                    break;
                case Power:
                    for (int i = 0; i < 4; i++)
                    {
                        Draw.Box(w.Props, "Battery Bank", x + 80f + i * 86f, FloorY, 70f, 190f, new Color(0.2f, 0.25f, 0.4f), 6f);
                        var led = Draw.Box(w.Props, "Charge LED", x + 96f + i * 86f, FloorY + 150f, 38f, 10f, Palette.Success, 3f);
                        w.Blink(led, 1.2f + i * 0.4f);
                    }
                    Console(x + 580f, accent, "POWER");
                    break;
                case Cargo:
                    Crate(x + 110f, FloorY, 110f); Crate(x + 230f, FloorY, 90f); Crate(x + 140f, FloorY + 110f, 80f);
                    Crate(x + 430f, FloorY, 100f);
                    Draw.Box(w.Props, "Airlock Hatch", x + 650f, FloorY, 150f, 270f, new Color(0.42f, 0.44f, 0.52f), 60f);
                    Draw.Shape(w.Props, "Hatch Window", ProcTex.Circle, x + 695f, FloorY + 150f, 60f, 60f, new Color(0.04f, 0.06f, 0.14f));
                    Draw.Box(w.Props, "Hatch Hazard", x + 650f, FloorY + 4f, 150f, 12f, Palette.Amber, 3f);
                    break;
                case Storage:
                    for (int i = 0; i < 4; i++)
                    {
                        Draw.Box(w.Props, "Locker", x + 90f + i * 150f, FloorY, 130f, 290f, new Color(0.34f, 0.38f, 0.46f), 8f);
                        Draw.Box(w.Props, "Locker Handle", x + 196f + i * 150f, FloorY + 130f, 8f, 40f, new Color(0.7f, 0.7f, 0.74f), 3f);
                        Draw.Box(w.Props, "Locker Label", x + 104f + i * 150f, FloorY + 230f, 60f, 16f, i % 2 == 0 ? Palette.Success : Palette.Cyan, 3f);
                    }
                    break;
                case Galley:
                    Draw.Box(w.Props, "Counter", x + 90f, FloorY, 420f, 120f, new Color(0.4f, 0.42f, 0.44f), 8f);
                    Draw.Box(w.Props, "Counter Top", x + 80f, FloorY + 116f, 440f, 12f, new Color(0.75f, 0.72f, 0.66f), 4f);
                    for (int i = 0; i < 3; i++)
                    {
                        Draw.Box(w.Props, "Grow Tube", x + 580f + i * 70f, FloorY + 40f, 46f, 220f, new Color(0.3f, 0.6f, 0.45f, 0.5f), 20f);
                        var glow = Draw.Shape(w.Props, "Grow Glow", ProcTex.GlowCircle, x + 560f + i * 70f, FloorY + 60f, 86f, 180f, new Color(0.4f, 0.9f, 0.6f, 0.16f));
                        w.Blink(glow, 0.5f + i * 0.15f);
                    }
                    break;
                case Lab:
                    Draw.Box(w.Props, "Bench", x + 120f, FloorY, 460f, 110f, new Color(0.3f, 0.34f, 0.42f), 8f);
                    Screen(x + 180f, FloorY + 130f, 150f, 100f, accent);
                    Screen(x + 380f, FloorY + 130f, 150f, 100f, Palette.Sand);
                    Draw.Box(w.Props, "Sample Analyser", x + 650f, FloorY, 130f, 200f, new Color(0.5f, 0.5f, 0.56f), 14f);
                    break;
                case Quarters:
                    for (int i = 0; i < 2; i++)
                    {
                        Draw.Box(w.Props, "Bunk", x + 100f, FloorY + 20f + i * 140f, 330f, 26f, new Color(0.3f, 0.3f, 0.4f), 6f);
                        Draw.Box(w.Props, "Mattress", x + 108f, FloorY + 46f + i * 140f, 314f, 30f, new Color(0.6f, 0.36f, 0.26f), 10f);
                        Draw.Box(w.Props, "Pillow", x + 116f, FloorY + 72f + i * 140f, 70f, 20f, Palette.Beige, 8f);
                    }
                    Draw.Box(w.Props, "Storm Shelter", x + 560f, FloorY, 220f, 300f, new Color(0.26f, 0.3f, 0.42f), 30f);
                    Draw.Box(w.Props, "Shelter Stripe", x + 560f, FloorY + 250f, 220f, 14f, Palette.Amber, 3f);
                    Draw.Box(w.Props, "Water Wall", x + 574f, FloorY + 20f, 22f, 210f, new Color(0.3f, 0.6f, 0.8f, 0.6f), 8f);
                    break;
                case Bridge:
                    Console(x + 300f, accent, "NAV");
                    Console(x + 500f, Palette.Sand, "COMMS");
                    Screen(x + 660f, FloorY + 130f, 170f, 130f, Palette.MarsOrange);
                    Draw.Box(w.Props, "Pilot Seat", x + 700f, FloorY, 80f, 110f, new Color(0.3f, 0.26f, 0.26f), 16f);
                    break;
            }
        }

        private void Console(float x, Color accent, string tag)
        {
            Draw.Box(w.Props, "Console Base", x, FloorY, 150f, 100f, new Color(0.22f, 0.24f, 0.34f), 10f);
            Screen(x + 5f, FloorY + 104f, 140f, 96f, accent);
            for (int i = 0; i < 4; i++)
            {
                var led = Draw.Shape(w.Props, "Console LED", ProcTex.Circle, x + 22f + i * 30f, FloorY + 70f, 12f, 12f, i % 2 == 0 ? accent : Palette.Beige);
                w.Blink(led, 1.5f + i * 0.7f);
            }
        }

        private void Screen(float x, float y, float sw, float sh, Color accent)
        {
            Draw.Box(w.Props, "Screen Frame", x - 4f, y - 4f, sw + 8f, sh + 8f, new Color(0.08f, 0.09f, 0.14f), 8f);
            var s = Draw.Gradient(w.Props, "Screen", x, y, sw, sh, Palette.WithAlpha(accent, 0.55f), Palette.WithAlpha(Draw.Shade(accent, 0.3f), 0.8f));
            for (float ly = 6f; ly < sh; ly += 9f) Draw.Box(s.transform, "Scanline", 0f, ly, sw, 2f, new Color(0f, 0f, 0f, 0.16f), 1f);
            var bar = Draw.Box(s.transform, "Readout", 12f, sh * 0.5f, sw * 0.6f, 6f, Palette.WithAlpha(Palette.Beige, 0.8f), 2f);
            w.Blink(bar, 0.9f);
            Draw.Shape(w.Props, "Screen Glow", ProcTex.GlowCircle, x - 40f, y - 40f, sw + 80f, sh + 80f, Palette.WithAlpha(accent, 0.1f));
        }

        private void Crate(float x, float y, float size)
        {
            Draw.Box(w.Props, "Crate", x, y, size, size, new Color(0.62f, 0.46f, 0.28f), 6f);
            Draw.Box(w.Props, "Crate Band", x, y + size * 0.42f, size, size * 0.14f, new Color(0.36f, 0.26f, 0.18f), 2f);
            Draw.Box(w.Props, "Crate Light", x + 2f, y + size - 4f, size - 4f, 2f, new Color(1f, 0.9f, 0.7f, 0.4f), 1f);
        }

        private void Pipe(float x, float y, float length)
        {
            Draw.Box(w.Props, "Pipe", x, y, length, 18f, new Color(0.45f, 0.4f, 0.38f), 8f);
            Draw.Box(w.Props, "Valve", x + length * 0.5f - 14f, y - 8f, 28f, 34f, Palette.Rust, 6f);
        }
    }
}
