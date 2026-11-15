# Use of AI in Mars Mission Control

This project was built for NASA Space Apps 2026 with AI assistance.

## What AI was used for
- **Code generation:** the C# scripts under `Assets/Scripts` and `Assets/Editor` were written with Claude Code (Anthropic). Every script starts with the comment `// AI-assisted: Claude Code`.
- **Code review and testing:** Claude Code ran compile checks, scripted play-tests and the text-fit audit, and fixed what they found.
- **In-game wording:** explainer text, hints and messages were drafted with AI and reviewed by the team.

## What the human team did
- Chose the concept, the mission design, the rules, the trade-offs and the scoring.
- Wrote the specifications and briefs, play-tested the game and decided what to change.
- Selected and checked the NASA data and sources listed on the Data and Sources screen.

## What AI was not used for
- No AI-generated images, audio files or logos are shipped. Art and sound are generated in code at runtime.
- No NASA logos, patches or wordmarks are used.
