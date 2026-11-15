// AI-assisted: Claude Code
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace MarsMission
{
    /// <summary>
    /// Owns every screen: discovers GameScreen classes automatically, builds each one the first time it is shown,
    /// fades between screens through black (0.4 s), ticks the current screen, and holds the shared starfield.
    /// </summary>
    public sealed class ScreenManager : MonoBehaviour
    {
        /// <summary>The single instance (created by Bootstrap).</summary>
        public static ScreenManager Instance { get; private set; }

        /// <summary>Raised after a new screen becomes current.</summary>
        public static event Action<ScreenId> ScreenChanged;

        private readonly Dictionary<ScreenId, GameScreen> screens = new Dictionary<ScreenId, GameScreen>();
        private readonly Dictionary<Type, GameScreen> screensByType = new Dictionary<Type, GameScreen>();
        private readonly Dictionary<ScreenId, GameScreen> placeholders = new Dictionary<ScreenId, GameScreen>();
        /// <summary>Registry by name: both the screen name ("Strike") and the class name ("StrikeScreen"), case-insensitive.</summary>
        private readonly Dictionary<string, GameScreen> screensByName = new Dictionary<string, GameScreen>(StringComparer.OrdinalIgnoreCase);

        private RectTransform screenLayer;
        private Image fade;
        private GameScreen current;
        private GameScreen pending;
        private bool transitioning;

        /// <summary>The shared space background.</summary>
        public Starfield Starfield { get; private set; }

        /// <summary>The screen currently shown (null before the first screen).</summary>
        public GameScreen Current => current;

        /// <summary>True while a fade between screens is running.</summary>
        public bool IsTransitioning => transitioning;

        /// <summary>Resets static state (used when entering Play mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            Instance = null;
            ScreenChanged = null;
        }

        /// <summary>Wires the manager to its layers and discovers every screen. Called once by Bootstrap.</summary>
        public void Initialize(RectTransform screens, Image fadeOverlay, Starfield starfield)
        {
            Instance = this;
            screenLayer = screens;
            fade = fadeOverlay;
            Starfield = starfield;
            DiscoverScreens();
        }

        /// <summary>Registers a screen manually (normally not needed: screens are discovered automatically).</summary>
        public void Register(GameScreen screen)
        {
            if (screen == null) return;
            if (screens.ContainsKey(screen.Id))
            {
                Debug.LogError("[MarsMission] Two screens use ScreenId." + screen.Id + ": " +
                               screens[screen.Id].GetType().Name + " and " + screen.GetType().Name + ". Keeping the first.");
                return;
            }
            screens[screen.Id] = screen;
            screensByType[screen.GetType()] = screen;
            screensByName[ScreenNames.Of(screen.Id)] = screen;
            screensByName[screen.GetType().Name] = screen;
        }

        /// <summary>True if a real (non-placeholder) screen exists for this id.</summary>
        public bool HasScreen(ScreenId id) => screens.ContainsKey(id);

        /// <summary>True if a real (non-placeholder) screen exists for this screen name or class name.</summary>
        public bool HasScreen(string name) => !string.IsNullOrEmpty(name) && screensByName.ContainsKey(name);

        /// <summary>
        /// Fades to a screen by name: a <see cref="ScreenNames"/> constant such as "Strike" (preferred), or a class name
        /// such as "StrikeScreen". Case-insensitive. If the name is valid but no class exists yet, logs a warning and shows
        /// a PlaceholderScreen. If the name is unknown, logs a warning and stays on the current screen.
        /// </summary>
        public void Show(string name)
        {
            if (!string.IsNullOrEmpty(name) && screensByName.TryGetValue(name, out var screen))
            {
                Show(screen.Id);
                return;
            }
            if (ScreenNames.TryGetId(name, out var id))
            {
                Show(id); // no class yet: Resolve warns and shows the placeholder
                return;
            }
            Debug.LogWarning("[MarsMission] Show(\"" + name + "\"): unknown screen name. Valid names: " +
                             string.Join(", ", ScreenNames.All) + ". Staying on the current screen.");
        }

        /// <summary>Fades to a screen. Shows a placeholder (with a warning) if that screen is not built yet.</summary>
        public void Show(ScreenId id)
        {
            id = CampaignState.Route(id);
            var next = Resolve(id);
            if (transitioning) { pending = next; return; }
            StartTransition(next);
        }

        /// <summary>Fades to the screen of type T.</summary>
        public void Show<T>() where T : GameScreen
        {
            if (screensByType.TryGetValue(typeof(T), out var screen)) Show(screen.Id);
            else Debug.LogError("[MarsMission] Screen " + typeof(T).Name + " is not registered.");
        }

        /// <summary>Shows or hides the shared starfield.</summary>
        public void SetStarfieldVisible(bool visible)
        {
            if (Starfield != null) Starfield.gameObject.SetActive(visible);
        }

        /// <summary>
        /// Runs startup work behind a black screen (texture and audio generation), then fades into the first screen.
        /// </summary>
        public void Boot(IEnumerator warmUp, ScreenId first) => StartCoroutine(BootRoutine(warmUp, first));

        private IEnumerator BootRoutine(IEnumerator warmUp, ScreenId first)
        {
            transitioning = true;
            SetFade(1f);
            yield return warmUp;
            Swap(Resolve(first));
            Tween.To(1f, 0f, Style.ScreenFadeSeconds, Ease.InOutSine, SetFade, EndTransition);
        }

        private GameScreen Resolve(ScreenId id)
        {
            if (screens.TryGetValue(id, out var screen)) return screen;
            Debug.LogWarning("[MarsMission] No screen class for \"" + ScreenNames.Of(id) + "\" yet (built in " +
                             ScreenFlow.Owner(id) + "). Showing PlaceholderScreen.");
            if (!placeholders.TryGetValue(id, out screen))
            {
                screen = new PlaceholderScreen(id);
                placeholders[id] = screen;
            }
            return screen;
        }

        private void StartTransition(GameScreen next)
        {
            transitioning = true;
            float half = Style.ScreenFadeSeconds * 0.5f;
            float startAlpha = fade != null ? fade.color.a : 0f;
            Tween.To(startAlpha, 1f, half, Ease.InOutSine, SetFade, () =>
            {
                Swap(next);
                Tween.To(1f, 0f, half, Ease.InOutSine, SetFade, EndTransition);
            });
        }

        private void EndTransition()
        {
            transitioning = false;
            if (fade != null) fade.raycastTarget = false;
            if (pending != null)
            {
                var p = pending;
                pending = null;
                if (p != current) StartTransition(p);
            }
        }

        private void SetFade(float alpha)
        {
            if (fade == null) return;
            fade.color = new Color(0f, 0f, 0f, alpha);
            fade.raycastTarget = alpha > 0.001f || transitioning;
        }

        private void Swap(GameScreen next)
        {
            UIKit.HideTooltip();
            if (current != null)
            {
                try { current.OnHide(); }
                catch (Exception e) { Debug.LogException(e); }
                if (current.Root != null) current.Root.gameObject.SetActive(false);
            }

            current = next;
            if (!next.IsBuilt)
            {
                var root = UIKit.Stretch(UIKit.Rect("Screen " + next.Id, screenLayer));
                try { next.BuildInternal(root); }
                catch (Exception e)
                {
                    Debug.LogError("[MarsMission] Screen " + next.Id + " failed to build.");
                    Debug.LogException(e);
                }
            }
            if (next.Root != null)
            {
                next.Root.gameObject.SetActive(true);
                next.Root.SetAsLastSibling();
            }
            SetStarfieldVisible(next.ShowStarfield);
            try { next.OnShow(); }
            catch (Exception e) { Debug.LogException(e); }
            ScreenChanged?.Invoke(next.Id);
        }

        private void Update()
        {
            if (current == null || !current.IsBuilt) return;
            try { current.Tick(Time.unscaledDeltaTime); InputShim.EndFrame(); }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>Finds every concrete GameScreen with a public parameterless constructor in this assembly.</summary>
        private void DiscoverScreens()
        {
            Type[] types;
            try
            {
                types = typeof(GameScreen).Assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                types = e.Types;
            }

            for (int i = 0; i < types.Length; i++)
            {
                var t = types[i];
                if (t == null || t.IsAbstract || !typeof(GameScreen).IsAssignableFrom(t) || t == typeof(PlaceholderScreen)) continue;
                if (t.GetConstructor(Type.EmptyTypes) == null)
                {
                    Debug.LogError("[MarsMission] Screen " + t.Name + " needs a public parameterless constructor.");
                    continue;
                }
                try
                {
                    Register((GameScreen)Activator.CreateInstance(t));
                }
                catch (Exception e)
                {
                    Debug.LogError("[MarsMission] Could not create screen " + t.Name + ".");
                    Debug.LogException(e);
                }
            }
        }
    }
}
