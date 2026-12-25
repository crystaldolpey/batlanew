# Batla New

Native competitive first-person shooter with robots. Reference mechanics come from Batla 3D; the look, content and code are new.

## Layout

- `sim/`: game rules as plain C# (no engine types). Runs on the client and the dedicated server.
- `game/`: Godot 4 (.NET) project. Input, rendering, audio and UI only.
- `tests/`: unit tests for `sim/`.
- `docs/`: plan, bug log and changelog.

## Requirements

- Git 2.56+
- .NET SDK 10 (LTS)
- Godot 4 (.NET edition)

## Status

Step 0: repository and tooling set up. See `docs/PLAN.md`.
