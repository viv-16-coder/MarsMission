// AI-assisted: Claude Code
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Builds the whole game from code after the scene loads: Canvas, EventSystem, layers, ScreenManager,
    /// starfield, particles, audio, HUD (mute + DEV) and then the Title screen. No Inspector wiring needed.
    /// </summary>
    public static class Bootstrap
    {
        private const int CanvasSortingOrder = 10;
        private const float MuteButtonWidth = 132f;
        private const float MenuButtonWidth = 96f;
        private const float HelpButtonWidth = 52f;
        private const float HudGap = 8f;
        private const float MuteButtonHeight = 52f;

        private static bool started;

        /// <summary>The full-screen layer for pop-ups (learn cards, pause menu, settings). Null until the game has started.</summary>
        public static RectTransform PopupLayer { get; private set; }

        /// <summary>Clears static state before each Play session (this project disables domain reload).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            started = false;
            GameState.ResetAll();
            GameData.Reset();
            ProcTex.ResetCache();
            UIKit.ResetStatics();
            AudioSynth.ResetStatics();
            ScreenManager.ResetStatics();
            DevMenu.ResetStatics();
            LearnCards.ResetStatics();
            GameSettings.ResetStatics();
            AlertManager.ResetStatics();
            HelpPanel.ResetStatics();
            PauseMenu.ResetStatics();
            SettingsPanel.ResetStatics();
            PopupLayer = null;
            Time.timeScale = 1f;
        }

        /// <summary>Entry point: runs once after the first scene loads.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Start()
        {
            if (started) return;
            started = true;

            var root = new GameObject("MarsMission");
            Object.DontDestroyOnLoad(root);

            SetUpCamera();
            EnsureEventSystem();
            if (Object.FindAnyObjectByType<AudioListener>() == null) root.AddComponent<AudioListener>();

            var canvas = CreateCanvas(root.transform);
            var canvasRect = (RectTransform)canvas.transform;
            var background = Layer("Background", canvasRect);
            var screens = Layer("Screens", canvasRect);
            var hud = Layer("HUD", canvasRect);
            var popups = Layer("Popups", canvasRect);
            LearnCards.Configure(popups);
            PopupLayer = popups;
            root.AddComponent<PauseWatcher>();
            var toasts = Layer("Toasts", canvasRect);
            var tooltips = Layer("Tooltips", canvasRect);
            var fadeLayer = Layer("Fade", canvasRect);
            var parking = Layer("Particle Pool", canvasRect);
            parking.gameObject.SetActive(false);

            var fade = fadeLayer.gameObject.AddComponent<Image>();
            fade.color = Color.black;
            fade.raycastTarget = true;
            var loading = UIKit.Label(fadeLayer, "INITIALISING MISSION SYSTEMS", Style.SmallSize, Palette.MutedText, true, TextAnchor.MiddleCenter);

            UIKit.Configure(toasts, tooltips);
            AlertManager.Configure(toasts, popups);
            var audio = root.AddComponent<AudioSynth>();
            var particles = root.AddComponent<Particles>();
            particles.Initialize(parking);
            var starfield = background.gameObject.AddComponent<Starfield>();
            var manager = root.AddComponent<ScreenManager>();
            manager.Initialize(screens, fade, starfield);

            manager.Boot(WarmUp(audio, starfield, background, hud, loading), ScreenId.Title);
        }

        /// <summary>Heavy startup work, done behind the black loading screen a step per frame.</summary>
        private static IEnumerator WarmUp(AudioSynth audio, Starfield starfield, RectTransform background, RectTransform hud, UILabel loading)
        {
            yield return null; // let the loading text render first
            GameData.EnsureLoaded();
            yield return ProcTex.WarmUp();
            starfield.Build(background);
            yield return null;
            audio.Initialize();
            yield return null;
            BuildHud(hud);
            if (loading != null) Object.Destroy(loading.Rect.gameObject);
        }

        private static void BuildHud(RectTransform hud)
        {
            var mute = UIKit.Button(hud, MuteText(AudioSynth.Muted), ButtonStyle.Ghost, AudioSynth.ToggleMute);
            UIKit.Place((RectTransform)mute.transform, new Vector2(1f, 1f), new Vector2(-Style.Spacing, -Style.Spacing),
                new Vector2(MuteButtonWidth, MuteButtonHeight));
            mute.Label.Size = Style.SmallSize;
            AudioSynth.MuteChanged += m => { if (mute != null) mute.Text = MuteText(m); };
            UIKit.Tooltip(mute.gameObject, "Turn all sound on or off.");

            var menu = UIKit.Button(hud, "MENU", ButtonStyle.Ghost, PauseMenu.Toggle);
            UIKit.Place((RectTransform)menu.transform, new Vector2(1f, 1f),
                new Vector2(-Style.Spacing - MuteButtonWidth - HudGap, -Style.Spacing), new Vector2(MenuButtonWidth, MuteButtonHeight));
            menu.Label.Size = Style.SmallSize;
            UIKit.Tooltip(menu.gameObject, "Pause menu: resume, settings, restart or quit to the title (Esc or P).");

            var help = UIKit.Button(hud, "?", ButtonStyle.Secondary, () => HelpPanel.Open(1));
            UIKit.Place((RectTransform)help.transform, new Vector2(1f, 1f),
                new Vector2(-Style.Spacing - MuteButtonWidth - MenuButtonWidth - HudGap * 2f, -Style.Spacing), new Vector2(HelpButtonWidth, MuteButtonHeight));
            UIKit.Tooltip(help.gameObject, "Learn: the real science behind this screen.");
            DevMenu.Install(hud);
        }

        private static string MuteText(bool muted) => muted ? "MUTED" : "SOUND ON";

        private static void SetUpCamera()
        {
            var cam = Camera.main;
            if (cam == null) return;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.SpaceNavy;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            var module = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            if (module.actionsAsset == null) module.AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        private static Canvas CreateCanvas(Transform parent)
        {
            var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasSortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Style.ReferenceWidth, Style.ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = Style.CanvasMatch;
            scaler.referencePixelsPerUnit = ProcTex.PixelsPerUnit;
            return canvas;
        }

        private static RectTransform Layer(string name, RectTransform canvas) => UIKit.Stretch(UIKit.Rect(name, canvas));
    }
}
