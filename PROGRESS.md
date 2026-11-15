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

---

# CAMPAIGN EXPANSION (15 Nov)

## Audit and plan (15:52)
- No earlier campaign work existed; Quick Mission was complete. Input: new Input System only, so Core/InputShim.cs was added.
- Assets/Reference/design_sheet.png: not present; the brief's text descriptions were used.
- JPL dataverse file 50237: not inspected (skipped for time).
- The session was interrupted by a usage limit from about 16:10 to 20:40, so the 17:30 and 18:15 targets were missed.
  After resuming, only what was needed for an end-to-end campaign was added, then fixes.

## Done (all compile; verified in Play mode unless noted)
- Core: campaign ScreenIds and routing (CampaignState.Route), CampaignState, GameSettings, InputShim, Balance.CampaignEnabled.
- Look: new palette tokens and role mapping (orange primary buttons, navy panels, muted cyan), glow caps, JetBrains Mono
  (runtime TMP font asset), *emphasis* markup (UIKit.Em / UIKit.Rich), stable typewriter, minimum text size 18.
- Title: Quick Mission, Full Campaign, Campaign Showcase, Judge Mode, Settings, Data and Sources, Library.
- Settings panel, Pause menu (Esc / P / MENU) with Skip to next event, TextFitAudit (F9, DEV menu).
- S0 Briefing (objective, 3 of 8 requirements, astronaut name and suit colour, process stepper).
- S2 Build and Verify (walk to 5 stations; fix for budget or accept risk).
- S4 Ship transit: walkable 8-room cutaway plus Observation Deck, doors, minimap, inventory, nine day events, campaign strike.
- Windows view with photo capture (simple version).
- S6 Thruster landing minigame. S7 Colony: walkable surface, 20 sols, time controls, sol planner, weather visuals, solar
  placing and brush cleaning, dish alignment and send, rover sampling, lab analysis, ice survey, drill, purifier,
  recycler, greenhouse and crops, upgrades, load shedding, six-tab dashboard, forecast strip.
- S8 Campaign debrief: seven-category score, ConOps report, verification matrix, causes. Mission Library.

## Tested (about 20:55)
- Scripted campaign: Briefing, Verify, Ship (9 events through Skip), Landing, LanderGame, Colony (sim run to sol 18), Debrief. No console errors.
- Quick Mission regression: every MVP screen loads from its DEV preset, debrief still 78; Judge Mode reaches the Strike on time.
- Text audit: 0 findings on all 17 screens and all 6 dashboard tabs (normal text size).

## Not done / not verified
- Not hand-played with a keyboard: walking, ladders, doors, minigames, the lander controls and the strike search were
  only driven through code and Skip. Large text audit not run. Web build not run. Audio not listened to.
- Not built: ShipPainter ship classes, Campaign save and continue, photo goals beyond counting, colleagues, Orbit Viewer,
  research tree, bio-reactor, float-walk EVA (Day 9 is a console task), touchdown slow-motion, quality auto-drop,
  JSON data files for the campaign (tables are code constants), new sound effects, backdrop upgrades (section 6B.2).
- Design Room advisor lines can still clip at the bottom of their strip (autosized labels are skipped by the audit).
- Takeoff countdown numeral fails the contrast estimate while it fades (transient).

## Decisions
- Campaign routing is central (ScreenManager.Show calls CampaignState.Route), so no Quick Mission screen changed its flow.
- Campaign strike leak is scaled x0.28 (walking takes longer than dragging); sealing the leaking room cuts it a further 60%.
- Lander fuel burn is 0.6 units per second (the brief's 6 per second made every landing impossible).
- Colony and weather tables are code constants in ColonyBalance.cs, not JSON.
- Rover drive is a timing minigame that costs a little sol time, not a driven vehicle.
- Mission patch on the suit is a plain shape (letters would fall below the 18 px minimum).
- An accepted Build and Verify risk raises the breach multiplier by 6 percent.
- Starting food stays at the brief's 120: a colony that never farms runs out near sol 17, which is the lesson.

## Risks
- The campaign has never been played by hand; expect control and balance bugs.
- The font is created at runtime from the TTF; if that fails in WebGL the game falls back to the default font.

---

# FINAL FIX PASS (16 Nov, early morning)

## Done (compiles; checked by scripted Play mode and screenshots)
- A: advisor strip (first sentence plus hover tooltip), DEV button hidden (Balance.DevMenuEnabled), landing hint bar inside the safe area,
  audit now also checks 16 px panel padding. Full audit: 2 padding findings left (Briefing and Strike captions at 12 px).
- B: AI wording removed from game screens (footer, Sources tab is now "Credits"); README "Use of AI"; AI_DISCLOSURE.md added.
- C: Core/AlertManager.cs: toasts (bottom centre, 2 stacked), queued popups (Got it / Show me / Fix it), banner, debounce and
  hysteresis, Settings "Alerts: Full or Reduced". Triggers: budget, mass 90% and 100%, supplies 25% and 10%, colony weather,
  harvest, build complete, panel damage, dust above 70%, zero-stock grace.
- D: new rocket (ShipPainter: ogive nose, plated body, boosters per class, uniform-scale guard), sway and 3-layer flame.
- E: landing: easier start, assist on, backup attempt on Easy and Normal, coaching line, zone glow and ghost path, bigger
  labelled buttons, simple result text, auto-land through the pause menu.
- F: Help panel (Controls with keycaps that light up, How to play with 8 topics and Show me), opened from Settings and "?".
- H: Observation Deck free-look view (pan, zoom, track, photo, meteor catch, labels, frame toggle).
- I (part): porthole astronaut now uses the detailed rig.

## Not done
- G sample rack and tube animations, J objective tracker / first-time hints / glossary / Colony 101 / Get more buttons,
  K water minigames, I ship schematic and transit exterior upgrade, equipment fault and research alerts,
  the Design Room budget banner (the launch reason turns red instead), Large text audit, Web build.
- Nothing in this pass was played by hand. Alert popups other than budget were not each provoked.

## Decisions
- Normal difficulty also gets an easier landing (500 m, -24 m/s, safe 3.5 / 2.5 m/s); Hard keeps the old values.
- Auto-land reuses the pause menu's skip button, renamed on the landing screen.
- The "?" button opens Help; the science learn cards are one click further ("Science cards").
- UIKit.Toast now routes through AlertManager, so every toast is bottom centre.
