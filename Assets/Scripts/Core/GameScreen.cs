// AI-assisted: Claude Code
using UnityEngine;

namespace MarsMission
{
    /// <summary>
    /// Every screen in the game. Navigation uses these ids, never screen class names, so each coder's
    /// screens compile even when another coder's screens are not on their machine yet.
    /// </summary>
    public enum ScreenId { Title, DesignRoom, Takeoff, Transit, Strike, Landing, Descent, Base, Debrief, Sources,
        Briefing, Verify, Ship, LanderGame, Colony, CampaignDebrief, Library }

    /// <summary>
    /// Base class for a screen. To add one: create a plain class (not a MonoBehaviour) deriving from GameScreen,
    /// with a public parameterless constructor and a unique <see cref="Id"/>. ScreenManager finds it automatically.
    /// Build() runs once, the first time the screen is shown; OnShow/OnHide run on every visit, so reset per-run
    /// state in OnShow to make the screen reusable on replay.
    /// </summary>
    public abstract class GameScreen
    {
        /// <summary>Which screen this is.</summary>
        public abstract ScreenId Id { get; }

        /// <summary>Whether the shared starfield background shows behind this screen.</summary>
        public virtual bool ShowStarfield => true;

        /// <summary>The full-screen root this screen built its UI under (null until built).</summary>
        public RectTransform Root { get; private set; }

        /// <summary>True once Build has run.</summary>
        public bool IsBuilt => Root != null;

        internal void BuildInternal(RectTransform root)
        {
            Root = root;
            Build(root);
        }

        /// <summary>Creates all UI under root. Called once.</summary>
        public abstract void Build(RectTransform root);

        /// <summary>Called every time the screen becomes visible (after the fade starts revealing it).</summary>
        public virtual void OnShow() { }

        /// <summary>Called every time the screen is hidden.</summary>
        public virtual void OnHide() { }

        /// <summary>Called every frame while this screen is current, with unscaled delta time.</summary>
        public virtual void Tick(float dt) { }

        /// <summary>This screen's name (a <see cref="ScreenNames"/> constant).</summary>
        public string Name => ScreenNames.Of(Id);

        /// <summary>Fades to another screen by name, for example Go(ScreenNames.Strike).</summary>
        protected static void Go(string name)
        {
            var manager = ScreenManager.Instance;
            if (manager != null) manager.Show(name);
        }

        /// <summary>Fades to another screen.</summary>
        protected static void Go(ScreenId id)
        {
            var manager = ScreenManager.Instance;
            if (manager != null) manager.Show(id);
        }

        /// <summary>Shakes this screen's root (camera shake for impacts).</summary>
        protected void ShakeScreen(float amplitude = 18f, float duration = 0.45f)
        {
            if (Root != null) Tween.Shake(Root, amplitude, duration);
        }
    }

    /// <summary>The default order of screens, and which phase builds each one.</summary>
    public static class ScreenFlow
    {
        /// <summary>The screen that normally follows this one.</summary>
        public static ScreenId Next(ScreenId id)
        {
            switch (id)
            {
                case ScreenId.Title: return ScreenId.DesignRoom;
                case ScreenId.DesignRoom: return ScreenId.Takeoff;
                case ScreenId.Takeoff: return ScreenId.Transit;
                case ScreenId.Transit: return ScreenId.Strike;
                case ScreenId.Strike: return ScreenId.Transit;
                case ScreenId.Landing: return ScreenId.Descent;
                case ScreenId.Descent: return ScreenId.Base;
                case ScreenId.Base: return ScreenId.Debrief;
                default: return ScreenId.Title;
            }
        }

        /// <summary>Human-readable screen name.</summary>
        public static string DisplayName(ScreenId id)
        {
            switch (id)
            {
                case ScreenId.DesignRoom: return "Design Room";
                case ScreenId.Takeoff: return "Launch";
                case ScreenId.Transit: return "Transit";
                case ScreenId.Strike: return "Hull Strike";
                case ScreenId.Landing: return "Landing Site";
                case ScreenId.Descent: return "Descent";
                case ScreenId.Base: return "Mars Base";
                case ScreenId.Debrief: return "Debrief";
                case ScreenId.Sources: return "Data and Sources";
                case ScreenId.Title: return "Title";
                case ScreenId.Briefing: return "C: Briefing";
                case ScreenId.Verify: return "C: Build and Verify";
                case ScreenId.Ship: return "C: Ship Transit";
                case ScreenId.LanderGame: return "C: Thruster Landing";
                case ScreenId.Colony: return "C: Mars Colony";
                case ScreenId.CampaignDebrief: return "C: Debrief";
                case ScreenId.Library: return "Mission Library";
                default: return id.ToString();
            }
        }

        /// <summary>Which build phase and coder owns a screen.</summary>
        public static string Owner(ScreenId id)
        {
            switch (id)
            {
                case ScreenId.DesignRoom:
                case ScreenId.Takeoff:
                case ScreenId.Transit: return "Phase 2 (Coder1)";
                case ScreenId.Strike: return "Phase 3 (Coder2)";
                case ScreenId.Title: return "Phase 1 (Coder1)";
                default: return "Phase 4 (Coder3)";
            }
        }
    }
}
