# PROGRESS (Mars Mission Control)

## Audit (14 Nov, 20:10)
- All existing code was written earlier in this project and compiled clean. Decision per file: KEEP and EXTEND.
- Core (Assets/Scripts/Core): Bootstrap, ScreenManager (Show by ScreenId or name), GameScreen, UIKit, Tween, ProcTex,
  SceneryKit, AudioSynth, Particles, Starfield, Palette/Style, Balance, GameRules, GameState, GameData, DevMenu: kept.
- Coder1: TitleScreen, DesignRoomScreen (+schematic), TakeoffCinematic, TransitScreen: kept, extended.
- New screens live in Assets/Scripts/Game/.

## Done
- Stage A: full path Title > Design Room > Takeoff > Transit > Strike > Transit (last 25%) > Landing > Descent > Base > Debrief, plus Sources.
- Core extensions: difficulty (Easy/Normal/Hard), data volume + antenna downlink, team goals + bonus, new science score,
  dust storm by difficulty, LearnCards ("?" button), MENU (restart) and SOUND buttons on every screen.
- ResourceStrip (six resources) in the Design Room and Mars Base.
- Team Mode: role goals replace the advisor strip in the Design Room; bonus and goals shown in the Debrief.

## Tested in Play mode (14 Nov, about 23:15)
- Scripted run Strike > Transit > Landing > Descent > Base (8 Judge steps) > Debrief: score 78, FULL, no console errors.
- Oxygen-loss ending (shielding 0, spares 0), fuel-out coasting, Replay reset, Team Mode + Hard in the Design Room,
  learn cards, Sources screen: all pass.
- Done: Assets/Editor/WebBuild.cs (Tools > Build Web), README.md.

## To do
- Run the web build and test in a browser. Listen to the audio.
- Hand-play drag and drop in the Strike with a real mouse and touch (only tested through code).
- Not started (COULD): Sandbox, best-missions list, design code.
- Not done: full six-resource strip on the Transit screen (it has its four bars and the day counter).

## Decisions
- Difficulty and Team Mode are settings: GameState.ResetAll() does not clear them.
- Difficulty "surface supplies" multiplier scales the STARTING food, water and power (not the per-step drain).
- Judge Mode compresses transit time (same drains, 15 s); dust storm moves to step 5 so the demo shows it.
- "Coast at half speed" = half of Normal speed.
- Strike: parts can be dragged OR clicked onto the breach (touch friendly). Rooms can hold several items; search again.
- Base: a 7th action "Wait" exists so the player can never be stuck. An action is blocked if it would drop power to 0.
- Base power is capped at 100. Send data is allowed 3 times.
- The six-resource strip replaces the separate Budget and Mass bars in the Design Room (its Mass and Budget tiles have bars).
- Most-critical resources per objective (game design choice): life = Power, Data; ice = Mass, Power; weather = Data, Comms.
- Sources "Back" returns to wherever it was opened from (Title or Debrief).
- Layouts sit on a 1920x1080 stage that scales to fit; the starfield or landscape fills any letterbox.

## Known risks
- Audio never listened to; WebGL build not yet run.
- Text written for this build (not from the brief): learn cards, tooltips, reactive advisor lines, base messages.
