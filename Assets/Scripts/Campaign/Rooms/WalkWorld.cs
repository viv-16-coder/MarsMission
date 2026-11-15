// AI-assisted: Claude Code
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>Something the astronaut can use by walking up to it and pressing Interact (or clicking it).</summary>
    public sealed class Interactable
    {
        public string Id, Label;
        public Vector2 Pos;
        public float Radius = 120f;
        public bool Enabled = true;
        /// <summary>Seconds the astronaut must stay to finish (a search ring fills). 0 = instant.</summary>
        public float HoldSeconds;
        public Action<Interactable> OnUse;
        /// <summary>Optional highlight ring (pulses while this is a task target).</summary>
        public Image Marker;
        public bool IsTarget;
        public RectTransform Visual;
    }

    /// <summary>A sliding bulkhead door on a floor. A locked door blocks the route.</summary>
    public sealed class WalkDoor
    {
        public float X, Y, Height;
        public bool Locked;
        public float Open01 = 0f;
        public RectTransform LeafTop, LeafBottom;
        public Image Light;
        public int LeftRoom, RightRoom;
    }

    /// <summary>
    /// Side-scrolling walkable world: floors, ladders, doors, interactables, an astronaut with custom kinematic
    /// movement (no Unity physics), smooth camera follow, click-to-move, a proximity prompt and a 6-slot inventory.
    /// Used by the ship interior, Build and Verify, and the Mars colony.
    /// </summary>
    public sealed class WalkWorld
    {
        public struct Floor { public float Y, X0, X1; }
        public struct Ladder { public float X, Y0, Y1; public int Lower, Upper; }

        public const int Slots = 6;
        private const float ViewW = 1920f;

        public RectTransform Viewport, World, Back, Props, Actors, Front;
        public float Width, Height = 1080f;
        public readonly List<Floor> Floors = new List<Floor>();
        public readonly List<Ladder> Ladders = new List<Ladder>();
        public readonly List<WalkDoor> Doors = new List<WalkDoor>();
        public readonly List<Interactable> Items = new List<Interactable>();
        public AstronautActor Actor;
        public Vector2 Pos;
        public int FloorIndex;
        public float MoveSpeed = 430f;
        /// <summary>0 = magnetic boots (no jump). Otherwise jump gravity in units/s2 (Mars: low-gravity hops).</summary>
        public float JumpGravity;
        public float JumpSpeed = 520f;
        public bool InputEnabled = true;
        /// <summary>Speed multiplier from outside (heavy item, weather).</summary>
        public float SpeedFactor = 1f;
        public Interactable Nearest { get; private set; }
        public readonly string[] Inventory = new string[Slots];
        public readonly Color[] InventoryColor = new Color[Slots];
        public Action InventoryChanged;
        public Action<float> Footstep;
        public float CameraX { get; private set; }
        public bool Climbing { get; private set; }
        public bool Airborne => jumpY > 0.5f || vy > 0f;

        private Ladder ladder;
        private float moveTarget = float.NaN;
        private Interactable pendingUse, holding;
        private float holdProgress, vy, jumpY, stepTimer, time;
        private RectTransform prompt, ring;
        private UILabel promptLabel;
        private Image ringFill;
        private readonly List<Image> blinkers = new List<Image>();
        private readonly List<float> blinkSpeed = new List<float>();

        /// <summary>Creates the viewport (stretched over the parent) and the world layers.</summary>
        public void Build(RectTransform parent, float width)
        {
            Width = width;
            Viewport = UIKit.Stretch(UIKit.Rect("World Viewport", parent));
            Viewport.gameObject.AddComponent<RectMask2D>();
            var hit = Viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;
            var catcher = Viewport.gameObject.AddComponent<ClickCatcher>();
            catcher.OnDown = OnClick;
            World = Draw.Node(Viewport, "World", 0f, 0f, width, Height);
            Back = Draw.Node(World, "Back", 0f, 0f, width, Height);
            Props = Draw.Node(World, "Props", 0f, 0f, width, Height);
            Actors = Draw.Node(World, "Actors", 0f, 0f, width, Height);
            Front = Draw.Node(World, "Front", 0f, 0f, width, Height);

            ring = Draw.Node(Front, "Search Ring", 0f, 0f, 70f, 70f);
            ring.pivot = new Vector2(0.5f, 0.5f);
            var ringBg = ring.gameObject.AddComponent<Image>();
            ringBg.sprite = ProcTex.Ring; ringBg.color = Palette.WithAlpha(Palette.NightNavy, 0.7f); ringBg.raycastTarget = false;
            ringFill = UIKit.AddImage(ring, "Fill", ProcTex.Ring, Palette.MarsOrange);
            ringFill.type = Image.Type.Filled; ringFill.fillMethod = Image.FillMethod.Radial360; ringFill.fillOrigin = 2; ringFill.fillClockwise = true;
            ring.gameObject.SetActive(false);

            prompt = Draw.Node(Front, "Prompt", 0f, 0f, 420f, 46f);
            prompt.pivot = new Vector2(0.5f, 0f);
            var bg = prompt.gameObject.AddComponent<Image>();
            bg.color = Palette.WithAlpha(Palette.NightNavy, 0.9f); bg.raycastTarget = false;
            UIKit.MakeRounded(bg, ProcTex.RoundedFill, 10f);
            UIKit.AddBorder(prompt, Palette.Sand, 10f);
            promptLabel = UIKit.Label(prompt, string.Empty, 20f, Palette.Text, true, TextAnchor.MiddleCenter);
            prompt.gameObject.SetActive(false);
        }

        /// <summary>Adds the astronaut at a position on a floor.</summary>
        public void SpawnActor(SuitKind suit, float x, int floor)
        {
            if (Actor != null && Actor.Root != null) UnityEngine.Object.Destroy(Actor.Root.gameObject);
            Actor = new AstronautActor();
            Actor.Build(Actors, suit, AstronautActor.SuitColors[Mathf.Clamp(CampaignState.suitColor, 0, AstronautActor.SuitColors.Length - 1)]);
            Actor.SetBootGlow(JumpGravity <= 0f);
            FloorIndex = floor;
            Pos = new Vector2(x, Floors[floor].Y);
            Climbing = false; vy = 0f; jumpY = 0f; moveTarget = float.NaN; pendingUse = null; holding = null;
            CameraX = Mathf.Clamp(x, ViewW * 0.5f, Mathf.Max(ViewW * 0.5f, Width - ViewW * 0.5f));
            ApplyCamera();
        }

        public int AddFloor(float y, float x0, float x1) { Floors.Add(new Floor { Y = y, X0 = x0, X1 = x1 }); return Floors.Count - 1; }

        public void AddLadder(float x, int lower, int upper)
        {
            Ladders.Add(new Ladder { X = x, Y0 = Floors[lower].Y, Y1 = Floors[upper].Y, Lower = lower, Upper = upper });
            float h = Floors[upper].Y - Floors[lower].Y;
            Draw.Box(Props, "Ladder Rail", x - 26f, Floors[lower].Y, 6f, h + 60f, new Color(0.5f, 0.52f, 0.6f), 2f);
            Draw.Box(Props, "Ladder Rail", x + 20f, Floors[lower].Y, 6f, h + 60f, new Color(0.5f, 0.52f, 0.6f), 2f);
            for (float y = 24f; y < h + 40f; y += 34f) Draw.Box(Props, "Rung", x - 24f, Floors[lower].Y + y, 46f, 5f, new Color(0.62f, 0.64f, 0.7f), 2f);
        }

        /// <summary>Adds a sliding door at x on the first floor.</summary>
        public WalkDoor AddDoor(float x, float y, float height, int leftRoom, int rightRoom)
        {
            var d = new WalkDoor { X = x, Y = y, Height = height, LeftRoom = leftRoom, RightRoom = rightRoom };
            var frame = Draw.Box(Props, "Door Frame", x - 22f, y, 44f, height + 16f, new Color(0.2f, 0.23f, 0.34f), 4f);
            d.LeafTop = Draw.Box(Props, "Door Leaf Top", x - 12f, y + height * 0.5f, 24f, height * 0.5f, new Color(0.5f, 0.53f, 0.62f), 3f).rectTransform;
            d.LeafBottom = Draw.Box(Props, "Door Leaf Bottom", x - 12f, y, 24f, height * 0.5f, new Color(0.44f, 0.47f, 0.56f), 3f).rectTransform;
            Draw.Box(d.LeafTop, "Hazard", 2f, 6f, 20f, 8f, Palette.Amber, 2f);
            d.Light = Draw.Shape(frame.transform, "Door Light", ProcTex.Circle, 15f, height + 1f, 12f, 12f, Palette.Success);
            Doors.Add(d);
            return d;
        }

        public Interactable AddItem(string id, string label, float x, float y, Action<Interactable> onUse, float hold = 0f)
        {
            var it = new Interactable { Id = id, Label = label, Pos = new Vector2(x, y), OnUse = onUse, HoldSeconds = hold };
            it.Marker = Draw.Shape(Front, "Target Marker", ProcTex.Ring, x - 46f, y + 120f, 92f, 92f, Palette.WithAlpha(Palette.MarsOrange, 0f));
            Items.Add(it);
            return it;
        }

        /// <summary>Registers a light that blinks gently.</summary>
        public void Blink(Image img, float speed) { blinkers.Add(img); blinkSpeed.Add(speed); }

        // ---------- Inventory ----------

        public int FreeSlot() { for (int i = 0; i < Slots; i++) if (Inventory[i] == null) return i; return -1; }

        public bool Give(string item, Color color)
        {
            int s = FreeSlot();
            if (s < 0) { UIKit.Toast("Inventory full. Drop something with Q."); return false; }
            Inventory[s] = item; InventoryColor[s] = color;
            AudioSynth.Play(Sfx.UiClick, 0.8f, 1.3f);
            InventoryChanged?.Invoke();
            return true;
        }

        public int Count(string item) { int n = 0; for (int i = 0; i < Slots; i++) if (Inventory[i] == item) n++; return n; }

        public bool Take(string item)
        {
            for (int i = 0; i < Slots; i++)
                if (Inventory[i] == item) { Inventory[i] = null; InventoryChanged?.Invoke(); return true; }
            return false;
        }

        public void ClearInventory() { for (int i = 0; i < Slots; i++) Inventory[i] = null; InventoryChanged?.Invoke(); }

        public bool HasAny() { for (int i = 0; i < Slots; i++) if (Inventory[i] != null) return true; return false; }

        // ---------- Input ----------

        private void OnClick(Vector2 local)
        {
            if (!InputEnabled || PauseMenu.IsOpen) return;
            // local is from the viewport's centre; convert to world coordinates.
            float scale = 1f;
            float wx = local.x / scale + Viewport.rect.width * 0.5f - World.anchoredPosition.x;
            float wy = local.y + Viewport.rect.height * 0.5f - World.anchoredPosition.y;
            pendingUse = null;
            for (int i = 0; i < Items.Count; i++)
            {
                var it = Items[i];
                if (!it.Enabled) continue;
                if (Mathf.Abs(it.Pos.x - wx) < 90f && wy > it.Pos.y - 40f && wy < it.Pos.y + 260f) { pendingUse = it; break; }
            }
            moveTarget = pendingUse != null ? pendingUse.Pos.x : wx;
        }

        /// <summary>Uses the nearest interactable (also called by the on-screen Interact button).</summary>
        public void UseNearest()
        {
            if (Nearest == null || !InputEnabled) return;
            Use(Nearest);
        }

        private void Use(Interactable it)
        {
            Actor.Reach();
            if (it.HoldSeconds > 0f) { holding = it; holdProgress = 0f; return; }
            it.OnUse?.Invoke(it);
        }

        /// <summary>True if a locked door lies between two x positions on the main floor.</summary>
        private bool Blocked(float from, float to, out float stopX)
        {
            stopX = to;
            if (FloorIndex != 0) return false;
            for (int i = 0; i < Doors.Count; i++)
            {
                var d = Doors[i];
                if (!d.Locked) continue;
                if (from < d.X - 40f && to >= d.X - 40f) { stopX = d.X - 40f; return true; }
                if (from > d.X + 40f && to <= d.X + 40f) { stopX = d.X + 40f; return true; }
            }
            return false;
        }

        /// <summary>Moves the astronaut, updates doors, the prompt, the hold ring and the camera.</summary>
        public void Tick(float dt)
        {
            time += dt;
            float h = 0f, v = 0f;
            bool canMove = InputEnabled && !PauseMenu.IsOpen;
            if (canMove)
            {
                h = InputShim.Horizontal; v = InputShim.Vertical;
                if (Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f) { moveTarget = float.NaN; pendingUse = null; }
                else if (!float.IsNaN(moveTarget))
                {
                    float d = moveTarget - Pos.x;
                    if (Mathf.Abs(d) < 12f)
                    {
                        moveTarget = float.NaN;
                        if (pendingUse != null && pendingUse.Enabled && Mathf.Abs(pendingUse.Pos.x - Pos.x) < pendingUse.Radius) Use(pendingUse);
                        pendingUse = null;
                    }
                    else h = Mathf.Sign(d);
                }
            }

            if (Climbing)
            {
                Pos.y += v * 300f * dt;
                Pos.x = Mathf.Lerp(Pos.x, ladder.X, 12f * dt);
                if (Pos.y >= ladder.Y1) { Pos.y = ladder.Y1; FloorIndex = ladder.Upper; Climbing = false; }
                else if (Pos.y <= ladder.Y0) { Pos.y = ladder.Y0; FloorIndex = ladder.Lower; Climbing = false; }
                Actor.Pose = AstroPose.Climb;
                if (Mathf.Abs(v) < 0.01f) Actor.Pose = AstroPose.Idle;
            }
            else
            {
                if (Mathf.Abs(v) > 0.01f)
                {
                    bool onLadder = false;
                    for (int i = 0; i < Ladders.Count; i++)
                    {
                        var l = Ladders[i];
                        if (Mathf.Abs(l.X - Pos.x) > 70f) continue;
                        if ((v > 0f && FloorIndex == l.Lower) || (v < 0f && FloorIndex == l.Upper)) { ladder = l; Climbing = true; onLadder = true; holding = null; break; }
                    }
                    if (!onLadder && v > 0f && JumpGravity > 0f && jumpY <= 0f) { vy = JumpSpeed; }
                }
                var f = Floors[FloorIndex];
                float speed = MoveSpeed * SpeedFactor;
                float nx = Mathf.Clamp(Pos.x + h * speed * dt, f.X0 + 40f, f.X1 - 40f);
                if (Blocked(Pos.x, nx, out float stop)) nx = stop;
                bool moved = Mathf.Abs(nx - Pos.x) > 0.01f;
                Pos.x = nx;
                if (Mathf.Abs(h) > 0.01f) Actor.Facing = h > 0f ? 1 : -1;
                if (vy != 0f || jumpY > 0f)
                {
                    jumpY += vy * dt;
                    vy -= JumpGravity * dt;
                    if (jumpY <= 0f) { jumpY = 0f; vy = 0f; Footstep?.Invoke(1f); }
                }
                Pos.y = f.Y + jumpY;
                if (holding != null && moved) { holding = null; }
                Actor.Pose = jumpY > 1f ? AstroPose.Float : moved ? AstroPose.Walk : Actor.Pose == AstroPose.Walk || Actor.Pose == AstroPose.Climb || Actor.Pose == AstroPose.Float ? AstroPose.Idle : Actor.Pose;
                if (moved && jumpY <= 0f)
                {
                    stepTimer -= dt;
                    if (stepTimer <= 0f) { stepTimer = 0.32f; Footstep?.Invoke(0.5f); }
                }
            }
            Actor.Root.anchoredPosition = Pos;
            Actor.Tick(dt, Mathf.Abs(h) * SpeedFactor);

            // Doors slide open when the astronaut is near, unless locked.
            for (int i = 0; i < Doors.Count; i++)
            {
                var d = Doors[i];
                float target = !d.Locked && FloorIndex == 0 && Mathf.Abs(d.X - Pos.x) < 190f ? 1f : 0f;
                if (Mathf.Abs(d.Open01 - target) > 0.001f)
                {
                    bool wasShut = d.Open01 < 0.02f;
                    d.Open01 = Mathf.MoveTowards(d.Open01, target, dt * 3.2f);
                    if (wasShut && target > 0.5f) AudioSynth.Play(Sfx.Whoosh, 0.25f, 1.6f);
                    float half = d.Height * 0.5f;
                    d.LeafTop.anchoredPosition = new Vector2(d.X - 12f, d.Y + half + d.Open01 * (half - 10f));
                    d.LeafBottom.sizeDelta = new Vector2(24f, half * (1f - d.Open01 * 0.94f));
                }
                d.Light.color = d.Locked ? Palette.Danger : Palette.Success;
            }

            // Nearest interactable and prompt.
            Interactable best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < Items.Count; i++)
            {
                var it = Items[i];
                if (it.Marker != null)
                {
                    float a = it.IsTarget && it.Enabled ? 0.45f + 0.3f * Mathf.Sin(time * 3f) : 0f;
                    if (Mathf.Abs(it.Marker.color.a - a) > 0.01f) it.Marker.color = Palette.WithAlpha(Palette.MarsOrange, a);
                }
                if (!it.Enabled) continue;
                float dx = Mathf.Abs(it.Pos.x - Pos.x);
                if (dx < it.Radius && Mathf.Abs(it.Pos.y - (Pos.y - jumpY)) < 60f && dx < bestD) { best = it; bestD = dx; }
            }
            Nearest = Climbing ? null : best;
            bool showPrompt = Nearest != null && holding == null && canMove;
            if (prompt.gameObject.activeSelf != showPrompt) prompt.gameObject.SetActive(showPrompt);
            if (showPrompt)
            {
                string text = "[E] " + Nearest.Label;
                if (promptLabel.Text != text)
                {
                    promptLabel.Text = text;
                    prompt.sizeDelta = new Vector2(Mathf.Max(200f, text.Length * 12.6f + 40f), 46f);
                }
                prompt.anchoredPosition = new Vector2(Mathf.Clamp(Nearest.Pos.x, CameraX - ViewW * 0.5f + 240f, CameraX + ViewW * 0.5f - 240f), Nearest.Pos.y + 250f);
                if (canMove && InputShim.Pressed(GameKey.Interact)) Use(Nearest);
            }

            // Hold-to-search ring.
            if (holding != null)
            {
                if (!holding.Enabled || Mathf.Abs(holding.Pos.x - Pos.x) > holding.Radius) holding = null;
                else
                {
                    holdProgress += dt / holding.HoldSeconds;
                    ring.anchoredPosition = new Vector2(holding.Pos.x, holding.Pos.y + 230f);
                    ringFill.fillAmount = holdProgress;
                    if (holdProgress >= 1f)
                    {
                        var done = holding;
                        holding = null;
                        done.OnUse?.Invoke(done);
                    }
                }
            }
            if (ring.gameObject.activeSelf != (holding != null)) ring.gameObject.SetActive(holding != null);

            for (int i = 0; i < blinkers.Count; i++)
            {
                var b = blinkers[i];
                if (b != null) b.canvasRenderer.SetAlpha(0.45f + 0.55f * Mathf.Abs(Mathf.Sin(time * blinkSpeed[i] + i)));
            }

            float camTarget = Mathf.Clamp(Pos.x + Actor.Facing * 90f, ViewW * 0.5f, Mathf.Max(ViewW * 0.5f, Width - ViewW * 0.5f));
            CameraX = Mathf.Lerp(CameraX, camTarget, 1f - Mathf.Exp(-5f * dt));
            ApplyCamera();
        }

        private void ApplyCamera() => World.anchoredPosition = new Vector2(-(CameraX - ViewW * 0.5f), 0f);

        /// <summary>True while a hold interaction is filling.</summary>
        public bool Holding => holding != null;
    }
}
