# MarsMission: rules for Claude Code

SPEC.md is the source of truth for this project. Ignore its "TASK FOR YOU" section: build the game directly, do not write a master prompt.

## Hard rules
- The rules in SPEC.md override any skill (including the unity-2d and unity-csharp-scripting skills in .claude/skills/). If a skill disagrees with SPEC.md, follow SPEC.md.
- One scene only. Do not create extra scenes. The game bootstraps itself from code.
- No ParticleSystem (particles are pooled UI Images, see Assets/Scripts/Core/Particles.cs).
- No Inspector wiring. Everything is created in code at runtime.
- Never edit .unity, .prefab or .meta files.

## Project conventions (set up in Phase 1)
- Namespace `MarsMission`. Every script starts with `// AI-assisted: Claude Code`.
- Core lives in Assets/Scripts/Core/. Phase 2 = Assets/Scripts/Coder1/, Phase 3 = Coder2, Phase 4 = Coder3. Each phase touches only its own folder.
- A screen is a plain C# class deriving from `GameScreen` with a public parameterless constructor and a unique `ScreenId`. ScreenManager finds it automatically; no registration code needed.
- Navigate with `ScreenManager.Instance.Show(ScreenId.X)` (or `Go(ScreenId.X)` inside a screen), never by referencing another coder's screen class.
- All formulas and tuning constants live in Balance.cs and GameRules.cs. Do not duplicate numbers in screens.
- One MonoBehaviour per file, file name = class name.
- Verify compiles with `unity recompile --project-path .` (Unity CLI, Editor must be open).
