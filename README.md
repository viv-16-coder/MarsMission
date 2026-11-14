# Mars Mission Control

A 2D browser game for the NASA Space Apps Challenge 2026 ("Space Mission Design Game").
Design a Mars mission under a budget and mass limit, launch it, survive a hull breach, choose where to land,
do the science, and see exactly how every choice shaped the result.

## How to run
1. Open the project in Unity 6.6 (6000.6.9f1) and open the scene `Assets/01_design.unity` (it holds only a camera).
2. Press Play. The whole game builds itself from code; nothing is wired in the Inspector.
3. Web build: menu **Tools > Build Web** writes an uncompressed WebGL player to `Builds/Web` (upload that folder to itch.io).

## Controls
Mouse or touch only. Hover or tap the `?` marks and cards for "Why this matters" tips.
Top-right on every screen: `?` (learn cards), `MENU` (restart at the title), `SOUND ON / MUTED`.
In the Editor and development builds a `DEV` button (bottom-right) jumps to any screen.

## The game
Title > Design Room > Takeoff > Transit > Hull Strike > Transit (last 25%) > Landing Site > Descent > Mars Base > Debrief.
- Six resources are tracked: Mass, Power, Budget, Data, Communications, Time.
- Difficulty (Easy, Normal, Hard) and Team Mode (four roles, each with a goal) are on the title screen.
- Judge Mode plays a preset ship through a shortened run (about 90 seconds).

## Data sources (shown in-game on the Data and Sources screen)
- NASA Mars Fact Sheet: gravity 3.71 m/s2, pressure 6.36 mb, sol 24 h 39 m 35 s, year 687 days, Earth-Mars distance 55.7 to 401.3 million km.
- Signal delay and sunlight at Mars (43 percent of Earth's) are our own calculations from those numbers.
- Jezero Crater 18.4386 N, 77.5031 E (Caltech); Perseverance landing, February 2021 (Planetary Society);
  site selection (Eos); slope and rock limits (JPL MSL engineering constraints).
- Everything else (rockets, parts, instruments, window distances, other sites) is a game-balance value, not measured data.
- The game makes no live web requests.

## AI-use disclosure
This game was built with AI assistance (Claude Code). Every script starts with `// AI-assisted: Claude Code`.

## Folder map
- `Assets/Scripts/Core/` runtime framework: Bootstrap, ScreenManager, UIKit, Tween, ProcTex (procedural art), SceneryKit,
  AudioSynth (generated sound), Particles, Balance (constants), GameRules (formulas), GameState, GameData, LearnCards, DevMenu.
- `Assets/Scripts/Coder1/` Title, Design Room, Takeoff, Transit.
- `Assets/Scripts/Game/` Strike, Landing, Descent, Mars Base, Debrief, Sources, ResourceStrip.
- `Assets/Resources/Data/*.json` all tunable numbers and story text.
- `Assets/Resources/Art/<name>.png` optional art overrides (for example `mars_map`, `habitat`, `rover`, `part_patch`).
- `Assets/Editor/WebBuild.cs` the Tools > Build Web menu item.
- `PROGRESS.md` build log and design decisions.
