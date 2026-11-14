# TASK FOR YOU (the AI model reading this)

You are a senior Unity 6 game developer, technical director and prompt engineer. Below is the COMPLETE specification of a 2D browser game my team is building at the NASA Space Apps hackathon. Write ONE extremely detailed MASTER PROMPT that I will paste into Claude Code (an AI coding agent working inside my Unity project folder) so it can build the ENTIRE game with as little manual work from me as possible.

## Your output must contain
1. The MASTER PROMPT in a single code block, ready to paste. It must be self-contained (Claude Code will NOT see this document) and written as direct instructions to Claude Code.
2. The master prompt must be organised as 5 PHASES (section 16). Claude Code finishes a phase, runs its self-checks, summarises, and STOPS until I say "continue".
3. After the master prompt, give 5 short "continue" prompts (one per phase) in case the session loses context.
4. Do not drop, shorten or change any number, name, path, data value, colour, text string or visual detail below. Keep my defaults. Items marked TODO stay TODO.
5. Do not invent NASA facts. Use only the data in section 13.
6. End with a short "Assumptions and ambiguities" list.

---

# 1. CONTEXT AND CONSTRAINTS
- Event: NASA Space Apps Challenge, 14-15 Nov 2026. Today is build day. Build must stop by 22:30 tonight, with polish and submission tomorrow morning.
- Team: 6 people. 3 coders (Coder1, Coder2, Coder3), 2 designers, 1 pitch lead. Each coder runs their own Claude Code session on their own machine; all share one GitHub repo via GitHub Desktop.
- Engine: Unity 6.6 (6000.6.9f1), Universal 2D template, macOS Apple silicon. Output target: Web (WebGL) build hosted on itch.io. Judges open it in a browser with no login.
- Current repo state: scene Assets/Scenes/01_design.unity (only a Main Camera), folders Assets/Art, Prefabs, Resources, Scenes, Scripts/Coder1, Scripts/Coder2, and a minimal Scripts/Coder1/GameState.cs (to be replaced by the full version below). Claude Code cannot click in the Unity Editor and cannot run Unity, so all code must compile first time. Re-read every file for compile errors before finishing.
- Time is the scarcest resource. Build a working vertical slice first, then polish. Visual quality matters as much as function.
- AI-use disclosure is REQUIRED by the competition: every script starts with the comment `// AI-assisted: Claude Code`, and the game has a "Data and sources" screen.

# 2. THE COMPETITION BRIEF (what we must satisfy)
"Designing a space mission requires careful consideration of competing demands, including mission objectives, spacecraft design, scientific instruments, launch vehicles, budgets, power, mass, communications, and orbital constraints. For students who rarely get to experiment with an entire mission from concept to operation, these trade-offs often remain abstract. Create an interactive game that allows participants to design, manage, and simulate a complete space mission while making engineering decisions, managing limited resources, and evaluating how each choice shapes the success of their mission."
Judging criteria: Impact, Creativity, Validity (real physics and NASA data), Relevance (covers the brief), Presentation. The game must clearly show cause and effect between design choices and later outcomes.

# 3. GAME OVERVIEW
- Working title: MARS MISSION CONTROL (team may rename).
- One line: design a Mars mission under a budget and mass limit, launch it, survive a hull breach, choose where to land, do the science, and see how every choice shaped the result.
- Tone: cinematic, clear, educational, realistic. No fake heroics. Failure is a learning moment.
- Loop (6 acts, one screen each): 1 Design Room, 2 Launch and Transit, 3 Hull Strike, 4 Landing Site and Descent, 5 Mars Base and Science, 6 Debrief and Ending. Plus Title, Data and Sources, Judge Mode.
- Mouse and touch only. No keyboard required. Target 1920x1080 reference, scales to any browser size.

# 4. TECHNICAL ARCHITECTURE RULES (mandatory)
1. ONE scene only (Assets/Scenes/01_design.unity stays the only scene, containing only a Main Camera). The game bootstraps itself with `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]`, creating a Canvas, an EventSystem, a ScreenManager and everything else in code. NEVER ask me to wire Inspector fields. NEVER edit .unity, .prefab or .meta files.
2. All UI is built in C# at runtime with UnityEngine.UI Images and TextMeshPro. Canvas: Screen Space Overlay, CanvasScaler = Scale With Screen Size, reference 1920x1080, match 0.5.
3. TextMeshPro: use TMPro.TextMeshProUGUI. The UIKit.Label wrapper must detect if TMP default resources are missing (TMP_Settings.defaultFontAsset == null) and fall back to UnityEngine.UI.Text with `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")`, so the rest of the code never cares.
4. EventSystem: create with `#if ENABLE_INPUT_SYSTEM` -> UnityEngine.InputSystem.UI.InputSystemUIInputModule, `#else` -> StandaloneInputModule. Drag-and-drop uses IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler.
5. WebGL safety: NO Shader.Find, NO runtime shader loading, NO threads, NO file IO, NO live web requests, NO ParticleSystem created in code (shaders get stripped). Particles are pooled UI Images animated in code. Keep generated textures <= 512x512 and generate them once at startup, behind the title screen.
6. All graphics are PROCEDURAL (generated Texture2D/Sprite in code) with optional override: if a PNG exists in Assets/Resources/Art/<name>.png (designers drop files there), use it instead of the generated one. Names are listed in section 10.
7. Game data lives in JSON under Assets/Resources/Data/ and is loaded with Resources.Load<TextAsset> and JsonUtility (wrap arrays in an object). Designers can edit numbers without touching code.
8. Namespace MarsMission. No global mutable state except GameState. Avoid LINQ and allocations in Update. Use unscaled time for UI tweens.
9. Never call Unity APIs you are unsure exist in Unity 6.6. Prefer long-stable APIs.

# 5. FILES AND OWNERSHIP
Core (Phase 1, Coder1): Assets/Scripts/Core/
 Bootstrap.cs, GameState.cs (full version, delete the old Scripts/Coder1/GameState.cs), GameData.cs, ScreenManager.cs, GameScreen.cs (base class), UIKit.cs, Palette.cs, Tween.cs, ProcTex.cs, AudioSynth.cs, Starfield.cs, Particles.cs (pooled UI particles), DevMenu.cs, SceneryKit.cs (procedural planets, ships, astronaut).
Coder1 (Phase 2): Assets/Scripts/Coder1/ TitleScreen.cs, DesignRoomScreen.cs, TakeoffCinematic.cs, TransitScreen.cs
Coder2 (Phase 3): Assets/Scripts/Coder2/ StrikeScreen.cs
Coder3 (Phase 4): Assets/Scripts/Coder3/ LandingScreen.cs, DescentCinematic.cs, BaseScreen.cs, DebriefScreen.cs, SourcesScreen.cs
Editor: Assets/Editor/WebBuild.cs (menu Tools > Build Web)
Data: Assets/Resources/Data/ parts.json, rockets.json, instruments.json, objectives.json, sites.json, windows.json, texts.json
Design the Phase 1 contract (GameScreen API + GameState fields) so Phases 2, 3 and 4 can be built IN PARALLEL by three different Claude Code sessions, each touching only its own folder.

# 6. CORE SYSTEMS (APIs to implement)
- GameScreen (abstract): `Build(RectTransform root)`, `OnShow()`, `OnHide()`, `Tick(float dt)`.
- ScreenManager: `Show<T>()` with 0.4 s fade through black, registers screens, calls Tick each frame, holds a shared Starfield background that can be toggled.
- UIKit: Panel(parent, anchors, color, borderColor, radius), Label(parent, text, size, color, bold, align), Button(parent, text, style, onClick) with hover scale 1.05, press 0.97, glow, disabled state; Bar(parent, label, gradient) with smooth lerp, warning colours below 25 percent, numeric readout counting up; Card(parent, title, body, selectable, selected glow); Toast(text, seconds); TypewriterLabel; Tooltip. Consistent sizing helpers. All use a 9-sliced generated rounded-rectangle sprite.
- Tween: `Tween.To(from, to, duration, ease, onUpdate, onDone)`, `Tween.Shake(rect, amplitude, duration)`, `Tween.Pulse(graphic, speed)`, driven by one hidden MonoBehaviour on unscaled time. Ease: Linear, OutCubic, InOutSine, OutBack.
- ProcTex: GradientVertical/Radial, RoundedRect9Slice, GlowCircle, NoiseTexture (Perlin, seeded, palette ramp), PlanetEarth, PlanetMars (orange and rust noise with crater rings and atmosphere rim glow), StarLayer, Nebula (Perlin, low alpha).
- Starfield: 3 parallax layers (slow, medium, fast), twinkle, drifting; can speed up during transit to suggest motion.
- Particles: pooled UI Image particles with presets: EngineFlame, Sparks, Dust, AirVent, Confetti-free Glow.
- AudioSynth: generates AudioClips in code (AudioClip.Create) for UiClick, UiHover, Countdown, Liftoff rumble (filtered noise), Alarm, Whoosh, Success, Fail, Radio blip, Ambient drone. A mute button on every screen. Audio starts after the first click (WebGL rule).
- DevMenu (editor and development builds only): jump to any screen with a preset GameState.
- GameData: loads all JSON once, exposes typed lists.

GameState (public static, full version):
```csharp
// AI-assisted: Claude Code
namespace MarsMission {
  public static class GameState {
    // Act 1 choices
    public static string objectiveId, rocketId; public static int capacity; public static float budgetLeft, massUsed;
    public static int shieldingLevel, fuelLevel, foodLevel, solarLevel, antennaLevel, sparesLevel;
    public static System.Collections.Generic.List<string> instrumentIds = new();
    public static string windowId; public static float distanceMillionKm = 150f;
    // Act 2 transit
    public static float fuelLeft, foodLeft, powerLeft, oxygenLeft = 100f, minOxygen = 100f, progress; public static int speedMode; // 0 eco,1 normal,2 fast
    // Act 3 strike
    public static float breachMultiplier = 1f, leakRate; public static int partsNeeded, partsAvailable, partsPlaced; public static float strikeSeconds;
    // Act 4 landing
    public static string siteId, siteName; public static float landingRisk, landingDamage, distanceToTargetKm;
    // Act 5 base
    public static float surfaceFood = 100f, surfaceWater = 100f, surfacePower = 60f; public static int step, samples; public static bool dataSent, baseDeployed, solarDeployed, driven; public static float solarEfficiency = 1f;
    // Results
    public static float scoreScience, scoreSafety, scoreBudget, scoreResources, scoreTotal; public static bool missionLost; public static string lostReason;
    public static bool judgeMode;
    public static void ResetAll() { /* reset every field */ }
    public static void LoadPreset(string name) { /* "balanced" preset, see section 8 */ }
  }
}
```

# 7. DATA FILES (defaults; designers may tune)
Rockets (generic fictional vehicles, NO real rocket names or logos): light "Light Lifter" capacity 60 cost 20; heavy "Heavy Lifter" capacity 100 cost 35; super "Super Heavy" capacity 140 cost 55. Starting budget 100.
Parts (level: mass / cost / effect):
- Shielding 0-3: mass 0,6,12,18; cost 0,4,8,12; breachMultiplier 1.0,0.75,0.5,0.3; partsNeeded 6,5,4,3
- Fuel 1-3: mass 10,18,26; cost 6,11,16; fuelCapacity 80,110,140
- Food and water 1-3: mass 8,14,20; cost 4,8,12; foodStart 60,100,140
- Solar 0-3: mass 0,6,12,18; cost 0,4,8,12; transit generation per second 0,0.08,0.14,0.20; surface solarFactor 0.3,1.0,1.6,2.2
- Antenna 1-3: mass 3,6,10; cost 3,6,10; dataFactor 0.6,1.0,1.4
- Spare parts 0-3: mass 0,4,8,12; cost 0,3,6,9; partsAvailable 4,6,8,10
Instruments (max 3): id, name, mass, cost, powerDraw, science, tags
- drill "Drill and Core Sampler" 8, 8, 6, 14, [life, ice]
- spec "Mineral Spectrometer" 6, 7, 5, 12, [life]
- weather "Weather Station" 4, 4, 3, 6, [weather]
- radar "Ground-Penetrating Radar" 9, 9, 7, 13, [ice]
- cam "Mast Camera" 5, 5, 4, 8, [weather, life]
Objectives: life "Search for signs of ancient life"; ice "Locate water ice"; weather "Study Mars weather and dust".
Launch windows (placeholders; TODO replace with JPL Horizons-derived distances): w1 "Early window" 80 million km; w2 "Mid window" 150; w3 "Late window" 250. Distance sets the signal delay and shows in the Design Room.
Landing sites (coordinates for Jezero are real; ALL other values are game-balance numbers, NOT measured data; mark TODO to replace with NASA-sourced values):
- jezero "Jezero Crater" lat 18.4386 lon 77.5031, slopeDeg 4, rockPct 8, sunlight 0.9, iceAccess 0.2, science 0.9, distanceToTargetKm 3, text "Ancient river delta crater"
- plain "Equatorial Plain (placeholder)" lat/lon null, slope 1.5, rock 5, sunlight 1.0, ice 0.0, science 0.4, distance 1
- ice "High-Latitude Ice Terrain (placeholder)" lat/lon null, slope 6, rock 14, sunlight 0.5, ice 0.9, science 0.7, distance 6

# 8. RULES AND FORMULAS (implement exactly; expose constants in one Balance class)
Design validation: totalMass = sum of part masses + instruments; must be <= rocket capacity. budgetLeft = 100 - rocketCost - sum of part and instrument costs; must be >= 0. Launch button disabled with a clear reason otherwise. Live bars for budget and mass.
Transit (base 120 s at Normal): speed modes Eco x0.8 (duration 150 s, fuel use x0.7), Normal x1.0 (120 s, x1.0), Fast x1.3 (92 s, x1.6). Fuel use base 0.8 units/s. If fuel hits 0 before arrival: coast at half speed (penalty, not game over). Food drain 0.35/s. Power: start 100, drain 0.20/s minus solar generation. Oxygen: 0.05/s baseline drain.
Strike at progress 0.75: leakRate = 1.6 x breachMultiplier per second x (1 - partsPlaced/partsNeeded). Fuel penalty 0.1 x seconds spent repairing. Oxygen reaching 0 = mission lost ("hull breach unrecoverable"). Total real-time budget for repair about 90 s (display remaining in-game minutes: secondsToZero/90 x 15). If partsAvailable < partsNeeded, the leak is only partly sealed and keeps draining for the rest of the transit (the remaining 25 percent of the journey).
Landing: landingRisk = 0.5 x clamp01(slopeDeg/10) + 0.5 x clamp01(rockPct/25); landingDamage = landingRisk x 0.30 (reduces surface power efficiency).
Mars base: 14 steps (each step = 2 sols; ends at Sol 28). One action per step. Surface supplies: food 100, water 100, power 60. Per step: food -4, water -4, power -1. Actions:
 DeploySolar (power -4); SetUpHabitat (power -6, required before sampling); DriveToTarget (power -(2 + 0.4 x distanceToTargetKm), required before sampling); CollectSample (needs >=1 instrument and habitat and drive; power -(6 + mean instrument powerDraw); +1 sample, max 3); Recharge (power + 20 x solarFactor x 0.43 x siteSunlight x solarEfficiency x (1 - landingDamage), needs solar deployed); SendData (power -3, sets dataSent, shows real signal delay).
Optional event at step 7: dust storm, solarEfficiency 0.4 for steps 7 to 9, with a warning banner. Mission lost if food, water or power reaches 0.
Signal delay minutes = distanceMillionKm x 1e6 / 299792 / 60 (display compressed to a few seconds).
Scoring (0-100):
- Science (max 40) = 40 x (0.45 x samples/3 + 0.25 x clamp01(sumInstrumentScience x siteScience / 30) + 0.15 x objectiveMatch + 0.15 x clamp01(dataFactor x dataSent / 1.4)); objectiveMatch = 1 if 2+ instruments carry the objective tag, 0.5 if 1, else 0.
- Safety (max 20) = 20 x (0.6 x clamp01(minOxygen/100) + 0.4 x (1 - landingRisk))
- Budget efficiency (max 20) = 20 x (0.5 x clamp01(budgetLeft/20) + 0.5 x clamp01((massUsed/capacity)/0.9))
- Resources (max 20) = 20 x clamp01(leftoverFraction/0.5), leftoverFraction = mean(surfaceFood/100, surfaceWater/100, surfacePower/60)
Tiers: >=75 FULL MISSION SUCCESS; 50-74 PARTIAL SUCCESS; <50 or missionLost = MISSION LOST. A balanced ship should land around 65-80.
"balanced" preset (Judge Mode): heavy rocket, objective life, shielding 2, fuel 2, food 2, solar 2, antenna 2, spares 1, instruments [drill, spec, cam], window w2. Judge Mode shortens transit to 15 s and the base to 8 steps, and the whole run takes about 90 seconds.

# 9. SCREEN-BY-SCREEN SPEC
TITLE: full-bleed nebula + 3-layer starfield, a large slowly rotating procedural Mars on the right with atmosphere glow, a small Earth bottom-left. Title text with subtle glow pulse and a thin cyan underline sweeping across. Buttons: "Start Mission", "Judge Mode (90 s demo)", "Data and Sources", a mute toggle. Footer: "Built for NASA Space Apps 2026. AI-assisted with Claude Code."
1 DESIGN ROOM: glass panels. Top: three objective cards. Left column: three rocket cards (capacity, cost, one-line note). Centre: a procedural ship schematic drawn from rounded rectangles and circles; each chosen part visibly appears (shield plates thicken, tanks grow, panels unfold, antenna dish enlarges, instruments dock). Right column: steppers for shielding, fuel, food and water, solar, antenna, spares, and three instrument slots, each showing mass and cost deltas and a "Why this matters" tooltip. Bottom: Budget bar and Mass bar (green to amber to red) plus a launch-window selector showing distance and signal delay. A strip of four advisor avatars (Power, Comms, Flight, Science) with one reactive line each. Launch button with validation message.
2 LAUNCH AND TRANSIT: (a) TakeoffCinematic about 10 s: dusk launch pad silhouette with gantry, countdown 3-2-1 with sound, ship lifts with engine flame (pooled particles), camera shake, a porthole inset where a vector astronaut WAVES goodbye (arm rotates on a sine) while Earth shrinks below, then fade to space. (b) TransitScreen: parallax starfield speeding up, a dotted trajectory arc from Earth to Mars with a glowing ship marker, progress readout, four bars (Fuel, Food, Power, Oxygen), crew status face that changes with food, speed selector (Eco, Normal, Fast) with live fuel-and-time forecast, Mission Control ticker with typewriter text. At progress 0.75: red vignette pulse, alarm, shake, then the Strike screen.
3 STRIKE: large ship cutaway with 8 clickable rooms (Bridge, Galley, Lab, Engine Room, Cargo Bay, Crew Quarters, Storage Locker, Airlock). Clicking a room runs a 1 s search ring and reveals a part or a decoy (parts: Patch Plate, Sealant Canister, Bolt Kit, Insulation Foam, Clamp Ring, Weld Torch; decoys: Unlabelled Cable, Crew Photo, Duct-Taped Tablet). Partsavailable come from GameState, spread randomly across rooms, plus 3 decoys. A glowing hull breach with venting air particles. Drag parts from an inventory tray to the breach; each placed part reduces the leak, with weld sparks. Oxygen bar, in-game countdown, flashing red vignette. Outcome toast: sealed, partially sealed, or lost.
4 LANDING: wide procedural Mars map with three pulsing site markers. Selecting one opens a site card with bars for slope, rocks, sunlight, ice, science value, plus distance to target and a landing-risk gauge. A confirm button starts DescentCinematic about 7 s (heat-shield glow, parachute, dust puff on touchdown) and then a result line explaining the landing risk.
5 MARS BASE: horizon landscape with dusty gradient sky, small Sun, habitat and rover silhouettes that appear as actions complete. HUD: Power, Water, Food bars, Sol counter, sample tray 0/3. A row of action cards (Deploy solar array, Set up habitat, Drive to target (X km), Collect sample, Recharge, Send data (signal delay Y min)). Disabled cards show why. Dust storm event with a tinted sky and warning banner. Mission Control replies arrive after a compressed signal-delay timer.
6 DEBRIEF: animated count-up report card (Science, Safety, Budget, Resources, Total), a glowing tier banner, three cause-and-effect lines, a "Your mission vs Perseverance" card, buttons "Replay with a new budget", "Next mission: the Moon (coming soon)", "Data and Sources".
SOURCES: lists every NASA data item in section 13 and the AI-use statement.

# 10. VISUAL DESIGN BIBLE
Palette (Palette.cs): space navy #0B1026, deep blue #1B2A4E, panel #12183A at 70 percent alpha, cyan accent #38E1FF, Mars orange #E2613C, rust #B5442B, amber #FFB347, success #4ADE80, danger #FF4D5E, text #EAF2FF, muted text #8FA3C7.
Style: glassmorphism panels (dark translucent, 1 px cyan border, 16 px radius, soft outer glow), neon gradient bars, generous spacing, clear hierarchy, large readable type (title 72, headings 40, body 26, small 20). Hover and press feedback on every control. Smooth 0.4 s fades between screens, typewriter text, count-up numbers, pulsing warnings, screen shake on impacts, vignette overlays. Nothing static for more than a second.
Optional designer overrides (Resources/Art/<name>.png): ship_cutaway, hull_breach, part_patch, part_sealant, part_bolts, part_foam, part_clamp, part_torch, icon_fuel, icon_food, icon_power, icon_oxygen, mars_map, astronaut_wave, habitat, rover. If absent, use the procedural versions.
No NASA logos, patches or wordmarks anywhere.

# 11. AUDIO
All generated in code (AudioSynth). Quiet ambient drone loop, UI click and hover, countdown beeps, liftoff rumble, alarm, repair weld crackle, success chime, fail tone, radio blip for Mission Control lines. Master volume low; mute toggle persists for the session.

# 12. STORY TEXT (put in texts.json; use exactly)
Design Room: "MISSION CONTROL: Welcome to the Design Room. You have a budget, a mass limit and one rocket. Every gain has a cost."
Advisors: Power "More panels, more mass. Instruments draw power on Mars." Comms "Signals take minutes to reach Mars. Plan ahead." Flight "A heavier ship needs a bigger rocket and leaves less budget." Science "Match your instruments to your objective."
Transit: "Leaving Earth orbit. Next stop: Mars." / "Food reserves low." / "Fuel will not last at this speed."
Strike: "ALERT: micrometeoroid impact. Hull breach detected. Oxygen is venting." / "Search the ship for repair parts and seal the hull." / "Hull sealed. Pressure stable." / "Leak slowed, not stopped. Oxygen will keep falling."
Landing: "Choose your landing site. Closer targets save driving. Rougher ground raises risk."
Descent: "Entry interface... parachute deployed... touchdown."
Base: "Base camp checklist: solar array, habitat, drive, sample, send." / "Dust storm. Solar output is down." / "Transmitting... waiting for Mission Control: {X} min (compressed)."
Endings: FULL: "The last sample is sealed. Your message crosses space, and {X} minutes later Mission Control replies: 'Data received. Well done.' The samples will wait for a future return mission, and scientists will study your data for years." PARTIAL: "You reached Mars and returned useful data, but your margins were thin. Mission Control's review notes: 'Good science, tight resources. Next time, plan more spare capacity.'" LOST: "Contact was lost on Sol {N}. The review board has begun its investigation. Its findings will feed into the next mission."
Cause-and-effect lines (pick three): "Thin shielding made the hull breach larger." / "Strong shielding kept the breach small." / "Too few spare parts slowed the repair." / "Spare parts let you seal the hull in time." / "You landed at {site}, which gave {more or less} sunlight and {easier or harder} driving." / "Your fuel plan forced a slow arrival." / "Your antenna returned {more or less} data."

# 13. REAL NASA DATA (use only these; display sources in-game)
- NASA Mars Fact Sheet: surface gravity 3.71 m/s2; surface pressure 6.36 mb (4.0 to 8.7 by season); sol = 24 h 39 m 35 s; year = 687 days; Earth-Mars distance 55.7 to 401.3 million km.
- Signal delay (our calculation): distance / 299,792 km/s = about 3.1 to 22.3 minutes one way.
- Sunlight at Mars (our calculation): Mars is 1.52 AU from the Sun, so about 43 percent of Earth's sunlight (1 / 1.52 squared).
- Jezero Crater at 18.4386 N, 77.5031 E (Caltech). Perseverance landed there in February 2021 (Planetary Society). NASA weighed engineering limits and science merit when choosing the site (Eos). JPL guidance mentions slope limits near 3 degrees and rock cover near 10 percent (JPL MSL engineering constraints).
- JPL Horizons API (https://ssd.jpl.nasa.gov/api/horizons.api) is the source for Earth-Mars distances. The game must NOT call it live; values live in windows.json.
- NASA Mars Rover Photos API is archived: do not use it.
- Use weight on Mars = weight x 3.71 / 9.81 wherever weight is shown.

# 14. BUILD, TEST AND DELIVERY
- Create Assets/Editor/WebBuild.cs with menu Tools > Build Web (BuildTarget.WebGL, output Builds/Web, compression disabled).
- Include a `README.md` with: how to run, controls, data sources, AI-use disclosure, folder map.
- At the end of EVERY phase output: (a) files created or changed, (b) a "Manual steps for the human" list (for example File > Build Profiles > Open Scene List > Add Open Scenes; TextMeshPro import if needed; Web player settings), (c) how to test in Play mode, (d) known risks.
- After each phase, re-read all new code for compile errors, missing usings and API mistakes, and fix them before reporting.
- Add `// AI-assisted: Claude Code` at the top of every script.

# 15. CODE QUALITY RULES
Small classes, clear names, XML summary comments on public members, no dead code, null-safe, constants in Balance.cs, every magic number named. Each GameScreen must build its UI in Build() only once and be reusable on replay. Provide graceful behaviour when data files are missing (log a clear error, use defaults).

# 16. PHASES AND ACCEPTANCE CHECKS
PHASE 1 Foundation (Coder1, about 45 min): everything in Core, all data JSON, Title screen, DevMenu. Accept: Play shows the animated title with working buttons and no Console errors; DevMenu can jump to placeholder screens.
PHASE 2 Acts 1-2 (Coder1): DesignRoomScreen with validation, TakeoffCinematic, TransitScreen with live simulation and the 75 percent trigger.
PHASE 3 Act 3 (Coder2): StrikeScreen with search, drag-and-drop repair, leak simulation and outcomes written into GameState.
PHASE 4 Acts 4-6 (Coder3): LandingScreen, DescentCinematic, BaseScreen with all actions and the optional dust storm, DebriefScreen, SourcesScreen, mission-lost path.
PHASE 5 Polish (all): particles, shake, vignettes, audio, tooltips, Judge Mode, balance pass against the formulas, WebBuild.cs, README.
Phases 2, 3 and 4 may run in parallel after Phase 1 and must touch only their own folders.

# 17. FINAL REPORT
When all phases finish, output a checklist: what is built, what is placeholder, which numbers are untested balance values, and a short test script a human can follow in 5 minutes.
