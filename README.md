# Mars Mission Control

A 2D browser game for the NASA Space Apps Challenge 2026 ("Space Mission Design Game").
Design a Mars mission under a budget and mass limit, launch it, survive a hull breach, choose where to land,
do the science, and see exactly how every choice shaped the result.

## How to run
1. Open the project in Unity 6.6 (6000.6.9f1) and open the scene `Assets/Space_game.unity` (it holds only a camera).
2. Press Play. The whole game builds itself from code; nothing is wired in the Inspector.
3. Web build: menu **Tools > Build Web** writes an uncompressed WebGL player to `Builds/Web` (upload that folder to itch.io).

## Two ways to play (Title screen)
- **Quick Mission (about 5 min):** Title > Design Room > Takeoff > Transit > Hull Strike > Transit (last 25%) >
  Landing Site > Descent > Mars Base > Debrief. Mouse or touch only.
- **Full Campaign (40+ min):** Mission Briefing (objective and three requirements) > Design Room > Build and Verify >
  Launch > walkable ship with mission-day events and the hull strike > landing-site choice > thruster landing >
  Mars colony (weather, dust, ice to water, greenhouse to food, dashboard) > Debrief with a Concept of Operations report.
- **Campaign Showcase (about 5 min):** a scripted tour of the campaign's best moments, for pitching.
- **Judge Mode (90 s demo):** a preset ship through a shortened Quick Mission.
- Difficulty (Easy, Normal, Hard), Team Mode (four roles), Settings, Data and Sources and the Mission Library are also on the Title.

## Controls
Quick Mission: mouse or touch only. Hover or tap the `?` marks and cards for "Why this matters" tips.

Campaign (keyboard, mouse or the on-screen touch buttons):

| Action | Keys |
| --- | --- |
| Move | A / D or Left / Right arrows (or click the floor) |
| Climb ladders | W / S or Up / Down arrows |
| Interact | E or Space (or click the object) |
| Drop carried item | Q |
| Inventory slots | 1 to 6 |
| Windows view | V |
| Map | M |
| Colony dashboard | Tab |
| Pause menu | Esc or P |
| Thruster landing | W / Up / Space main engine, A / D side thrusters |
| Text-fit audit (dev) | F9 |

Top-right on every screen: `?` (learn cards), `MENU` (pause menu: Resume, Settings, Skip to next event, Restart,
Quit to Title) and `SOUND ON / MUTED`. Settings (saved on this device): Reduce motion, Large text, Touch controls,
Mute, Sound volume, Quality tier. In the Editor and development builds a `DEV` button (bottom-right) jumps to any screen.
In a browser, click the game once so the keyboard and sound work.

## The game
- Six resources are tracked: Mass, Power, Budget, Data, Communications, Time.
- Every choice visibly changes a later outcome, and the debrief explains why.

## Data sources (shown in-game on the Data and Sources screen)
- NASA Mars Fact Sheet: gravity 3.71 m/s2, pressure 6.36 mb, sol 24 h 39 m 35 s, year 687 days, Earth-Mars distance 55.7 to 401.3 million km.
- Signal delay and sunlight at Mars (43 percent of Earth's) are our own calculations from those numbers.
- Jezero Crater 18.4386 N, 77.5031 E (Caltech); Perseverance landing, February 2021 (Planetary Society);
  site selection (Eos); slope and rock limits (JPL MSL engineering constraints).
- Everything else (rockets, parts, instruments, window distances, other sites) is a game-balance value, not measured data.
- Campaign additions: JPL surface winds (0 to 10 m/s, gusts above 100 km/h); NASA Mars poster average temperature
  (about -81 F); NASA webinar "Design and Develop Science Missions" (26 March 2025); NASA Science PUNCH;
  NASA ConOps outline (Appendix S) and Systems Engineering Handbook SP-2016-6105 Rev 2; NASA Glenn COMPASS Lab;
  NASA mission-viz (inspiration only, no code copied).
- Campaign game-balance values (not measured data): weather multipliers, crop table, production and recycling rates,
  upgrade costs, colony consumption, and every thruster-landing number except gravity (3.71 m/s2).
- The game makes no live web requests.

## Use of AI
This game was built with AI assistance (Claude Code). Every script starts with `// AI-assisted: Claude Code`.

## Font credit and licence
Text is set in **JetBrains Mono** (JetBrains), under the SIL Open Font License 1.1. The four TTF files and the licence
text (`JetBrainsMono-OFL.txt`) are in `Assets/Resources/Fonts/`. No NASA logos, patches or wordmarks are used.

## Folder map
- `Assets/Scripts/Core/` runtime framework: Bootstrap, ScreenManager, UIKit, Tween, ProcTex (procedural art), SceneryKit,
  AudioSynth (generated sound), Particles, Balance (constants), GameRules (formulas), GameState, GameData, LearnCards, DevMenu.
- `Assets/Scripts/Coder1/` Title, Design Room, Takeoff, Transit.
- `Assets/Scripts/Campaign/` the Full Campaign: `Actors` (astronaut), `Rooms` (ship interior), `Minigames`, `Screens`,
  `UI` (pause menu, settings, text-fit audit, dashboard), `Colony`, `Weather`, `Data`.
- `Assets/Resources/Fonts/` JetBrains Mono and its licence.
- `Assets/Scripts/Game/` Strike, Landing, Descent, Mars Base, Debrief, Sources, ResourceStrip.
- `Assets/Resources/Data/*.json` all tunable numbers and story text.
- `Assets/Resources/Art/<name>.png` optional art overrides (for example `mars_map`, `habitat`, `rover`, `part_patch`).
- `Assets/Editor/WebBuild.cs` the Tools > Build Web menu item.
- `PROGRESS.md` build log and design decisions.
