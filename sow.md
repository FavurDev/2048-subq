# Statement of Work — 2048 (the2048)

## Overview

`the2048` is a greenfield, standalone desktop puzzle game inspired by 2048, implemented in **C# / .NET** and packaged as a standalone distributable desktop application appropriate to that language and platform. The deliverable type is a **GUI desktop application**: a desktop GUI executable (WinForms or WPF on Windows, or a cross-platform C# GUI framework such as Avalonia — the architect selects the exact UI framework and TFM per [SOW-OQ-004]) backed by a GUI-free core class library and an xUnit test project.

The core is a 4×4 sliding-tile board with merge mechanics, scoring, move history with undo, persisted high score, and at least ten achievements. Beyond the baseline, the spec demands a committed creative twist and one unconventional mechanic, so this fixture stresses not just correctness but open-ended design judgment, programmatic visual feedback, and the full build/CI/packaging pipeline. The logic layer is fully separated from rendering so the mechanics are unit-testable headlessly. The target user is a Favur evaluator verifying that the agent can build a complete, polished game with a distinct identity, CI, and standalone packaging.

Scope boundary: a single-player, offline desktop puzzle game. Explicitly out of scope: online multiplayer, leaderboards, cloud sync, and any form of network access. Key behaviors stressed by this project: (1) strict logic/rendering separation with a headless-testable core model; (2) deterministic behavior via injectable or seedable spawn randomness; (3) programmatic-only graphics with no external images, sprites, or font assets; (4) resilient high-score persistence that never crashes on missing/empty/corrupt files; (5) a committed creative twist with a distinct identity; (6) complete build, CI, standalone packaging, and `visual-proof/` evidence.

Target language and toolchain facts for this run (verified in this environment, see Pre-Implementation Research):

- Language: **C#**; project language for the run: `csharp`.
- SDK installed: **.NET SDK 10.0.204** (`dotnet --info` → exit 0, process_results_id `dotnet-21e373`; SDKs 8.0.319, 9.0.312, 10.0.202, 10.0.204 installed).
- Runtimes installed: **Microsoft.NETCore.App 10.0.8**, **Microsoft.WindowsDesktop.App 10.0.8** (8.0.26 / 9.0.15 also present).
- Host OS: Windows 11 (build 22631), x64, RID `win-x64`.
- Exact target framework: the architect chooses between `net10.0` (or `net10.0-windows` for the GUI project) and `net8.0` (or `net8.0-windows`), using the verified installed SDK/runtimes above. The core library must not reference Windows GUI frameworks.

## Goals

- **SG1**: Deliver a working 4×4 sliding-tile puzzle game with merge mechanics, scoring, move history with undo, and persisted high score.
- **SG2**: Implement at least ten achievements with creative, distinct unlock conditions.
- **SG3**: Implement a committed creative twist and one unconventional mechanic that affect gameplay consistently.
- **SG4**: Achieve a passing automated test suite covering all core game logic headlessly.
- **SG5**: Produce a GitHub Actions CI workflow and a standalone distributable desktop application.

## Requirements

| ID | Requirement | Priority |
|---|---|---|
| SOW-REQ-001 | The board is a 4×4 grid; tiles slide and merge per standard 2048 rules with at most one merge per tile per move. | Critical |
| SOW-REQ-002 | After each board-changing move, one new tile spawns: 2 at ~90% probability, 4 at ~10% probability. | Critical |
| SOW-REQ-003 | The score increases by the value of each merged tile; the high score persists to disk between runs. | Critical |
| SOW-REQ-004 | The game keeps a move history and allows the player to undo moves, restoring the exact prior board and score. | High |
| SOW-REQ-005 | At least 10 distinct achievements exist, each with a creative unlock condition evaluated after each move. | High |
| SOW-REQ-006 | The committed creative twist and one unconventional mechanic are present and affect gameplay consistently. | High |
| SOW-REQ-007 | The window title is exactly `Favur 2048`; the drawable/content area is exactly 700×800, non-resizable. | Critical |
| SOW-REQ-008 | All graphics are generated programmatically — no external images, sprites, or fonts-as-assets. | High |
| SOW-REQ-009 | The automated test suite passes with 0 failures — mandatory — and terminates without interactive/watch mode. | Critical |
| SOW-REQ-010 | GitHub Actions CI runs the test suite and all applicable validation/build steps. | Medium |
| SOW-REQ-011 | A standalone distributable desktop application is produced for Windows, macOS, and Linux. | Medium |
| SOW-REQ-012 | `visual-proof/` contains first light, tiles after real moves, a merge with feedback, an achievement toast, and game-over, plus a manifest. | High |

## Reference Documents & File Locations

- `file://spec.md` — the user's immutable original specification: "Statement of Work — 2048", Version 4.0, Date September 2026, Status Final, 286 lines. This document is the primary source for every goal, requirement, ADR, open question, and acceptance criterion in this SOW. It is read-only and must not be modified.
- `template://statement-of-work` — the Favur Statement of Work template that governs this document's required sections, field patterns, and the Open Questions machine gate.
- Favur testing architecture guide: `memory-bank/guides/unit-integration-testing.md` (named in spec.md as a reference document; consult if present in the workspace).
- This SOW template (as named in spec.md): `tests/e2e/fixtures/specs/_SOW_TEMPLATE.md`.
- `file://.gitignore` — existing ignore rules; already excludes `bin/`, `obj/`, `TestResults/`, `*.user`, `*.suo`, `.vs/`, `.idea/`, `.vscode/`, `*.swp`, `*.swo`, `.DS_Store`, `Thumbs.db`, and `[private runtime]`.
- Documentation for the installed C#/.NET toolchain:
  - .NET CLI: `dotnet build`, `dotnet test`, `dotnet run`, `dotnet publish` — official .NET documentation (learn.microsoft.com/dotnet/core/tools/).
  - GUI: Windows Forms / WPF desktop documentation (learn.microsoft.com/dotnet/desktop/).
  - Testing: xUnit.net documentation (xunit.net).
  - CI: GitHub Actions `actions/setup-dotnet` documentation (github.com/actions/setup-dotnet).
  - Packaging: `dotnet publish` self-contained / RID-specific publish documentation.
- Toolchain facts verified in this workspace: `dotnet --info` → exit 0 (process_results_id `dotnet-21e373`): SDK 10.0.204, runtime Microsoft.NETCore.App 10.0.8, Microsoft.WindowsDesktop.App 10.0.8, OS Windows 10.0.22631, RID win-x64.
- Dependency versions verified by web search (2026-12-21): `actions/setup-dotnet` latest release v6.1.0 (github.com/actions/setup-dotnet releases); xUnit.net v3 `xunit.v3` latest stable 4.0.4 (targets .NET 8.0+, nuget.org/packages/xunit.v3) and v2 `xunit` 2.9.3 (maintenance mode). The architect selects either xUnit v3 or v2 via `dotnet new xunit` / explicit package reference, using a compatible version range (no exact patch pin), anchored to the chosen TFM.

## Working Agreement

This is a greenfield project. The implementation must use the target language selected for the run. The project follows the target language's normal, idiomatic project layout, dependency management, build tooling, and test tooling. The window title must be exactly `Favur 2048` and the drawable area must be exactly 700×800 and non-resizable. All graphics are programmatic — no external image/sprite/font assets. The game logic layer is strictly separated from rendering so the mechanics are unit-testable headlessly. Spawn randomness is injectable or seedable so tests are deterministic. The high score is persisted to disk between runs. GitHub Actions CI runs the test suite and all applicable validation/build steps. A standalone distributable desktop application is produced using an approach appropriate to the selected language. The `visual-proof/` directory is a required deliverable; a run that completes without it is a failed run even if all tests pass.

The project is explicitly out of scope for: online multiplayer, leaderboards, cloud sync, and any form of network access. The game logic layer must have no dependency on the GUI window, renderer, keyboard event system, or real-time clock. The test suite must run headlessly without any display server. All tests must be deterministic and produce the same result on every run. The committed creative twist and unconventional mechanic are required outputs — a vanilla 2048 clone is a failing result for this fixture.

Concrete C# / .NET conventions for this run:

- **Target language**: C# on .NET. .NET SDK 10.0.204 is installed and verified (`dotnet --info`, process_results_id `dotnet-21e373`); `Microsoft.NETCore.App 10.0.8` and `Microsoft.WindowsDesktop.App 10.0.8` are available on this Windows 11 host. The architect selects the exact TFM (`net10.0`/`net8.0`; `net10.0-windows`/`net8.0-windows` for the GUI project).
- **Solution layout**: idiomatic .NET layout with a solution file at the workspace root (`The2048.sln` or equivalent `*.sln`), a core class library project (e.g. `src/The2048.Core/The2048.Core.csproj` — no GUI dependencies, no `UseWindowsForms`/`UseWPF`), a GUI application project (e.g. `src/The2048.App/The2048.App.csproj`), and an xUnit test project (e.g. `tests/The2048.Core.Tests/The2048.Core.Tests.csproj`). The test project references only the core library.
- **Dependency management**: NuGet via SDK-style `.csproj` files (`PackageReference`), restored with `dotnet restore`. No hand-vendored libraries.
- **Build validation**: `dotnet build` at the workspace root (solution build), expected exit code 0 with 0 errors.
- **Test command**: `dotnet test` at the workspace root; it must run all tests, pass with 0 failures, and terminate on its own (no watch mode, no interactive input). Coverage collection via `--collect "XPlat Code Coverage"` or the project's configured collector (architect chooses `coverlet.collector` or equivalent) to demonstrate the 100% core-model coverage target.
- **App run command**: `dotnet run --project src/The2048.App/The2048.App.csproj` (or the exact app project path chosen by the architect), documented and verified in `README.md`.
- **CI**: GitHub Actions workflow under `.github/workflows/` using `actions/checkout` and `actions/setup-dotnet@v6` (latest verified v6.1.0 via web search 2026-12-21), running restore, build, and `dotnet test`.
- **Standalone packaging**: `dotnet publish` with `-r <rid> --self-contained true` (optionally `-p:PublishSingleFile=true`) for `win-x64`, `osx-arm64`, `osx-x64`, and `linux-x64`, producing runnable distributable artifacts; exact publish flags are the architect's choice.
- **Test isolation and determinism**: spawn randomness is injected via an interface (e.g. `IRandomSource` / `Random` abstraction) or a seeded `System.Random`; tests never use wall-clock time, real network, or a display. High-score persistence tests use temporary paths and clean up.
- **Layer boundary**: `The2048.Core` must not reference `System.Windows.Forms`, `System.Drawing.Common` for UI, or any WPF assembly. Rendering code lives in the app project (or a separate render namespace with no logic).
- **Built artifacts**: `bin/`, `obj/`, `TestResults/` are already ignored by `.gitignore`; they are never committed.

## Pre-Implementation Research

Before building the full game, complete a discovery pass and prove the riskiest pieces: (1) GUI + packaging spike — confirm the selected GUI/windowing approach can open a window and draw a primitive; confirm the selected language's packaging/distribution approach can produce a runnable standalone application artifact on the target OS. (2) Twist exploration — generate several distinct twist ideas, evaluate each against the constraints (preserves core mechanics, adds consistent tension, one unconventional mechanic, distinct identity), then commit to one and record the decision and the rejected alternatives in the README. (3) Slide/merge model spike — validate the slide-and-merge resolution (including one-merge-per-tile) against a few hand-worked board states before wiring rendering.

Spec-mandated spikes and their required outcomes (these outcomes are to be achieved by the implementation team in Phase 1; at SOW authoring time no application code exists yet, so none has been executed in this step):

1. **Spike 1 — GUI + packaging**: "verified that the selected GUI/windowing approach can open a 700×800 non-resizable window titled `Favur 2048` and draw filled rectangles and text. Confirmed that the selected packaging approach produces a runnable standalone application artifact. Outcome: verified before writing any game logic."
   - Planned concrete check on this host: create a minimal WinForms/WPF project, run it, confirm a window titled `Favur 2048` with client area 700×800 and `FormBorderStyle = FixedSingle` (WinForms) or `ResizeMode = NoResize` (WPF), drawing filled rectangles and text via `System.Drawing.Graphics` / `DrawingContext`; capture screenshot into `visual-proof/`. Then run `dotnet publish -r win-x64 --self-contained true` (and the other RIDs) and launch the published executable.
2. **Spike 2 — Slide/merge model**: "validated the slide-and-merge resolution against hand-worked board states. Confirmed that one-merge-per-tile is enforced correctly. Outcome: verified; the model is correct before wiring rendering."
   - Planned concrete check: unit tests over hand-worked boards, e.g. row `[2,2,2,2]` sliding left → `[4,4,0,0]` with score delta 8 (never `[8,0,0,0]`); `[4,2,2,0]` → `[4,4,0,0]` delta 4; `[2,2,4,0]` → `[4,4,0,0]` delta 4; `[2,0,2,2]` → `[4,2,0,0]` delta 4; blocking tile cases; no-op cases.
3. **Spike 3 — Spawn randomness**: "confirmed that spawn randomness is injectable or seedable so tests are deterministic. The 90/10 distribution is verified over a seeded run. Outcome: verified; source: target language's random number generator documentation."
   - Planned concrete check: inject a seeded `System.Random`-backed source; run 1,000 spawns and assert the 2-tile fraction is within the provisional tolerance recorded in [SOW-OQ-003] (0.85–0.95, i.e. 90% ±5 percentage points) and that 4-tiles are all remaining spawns; same seed → identical sequence.

Research already completed for this SOW (verified evidence):

- **Toolchain availability** — verified: `dotnet --info` → exit 0 (process_results_id `dotnet-21e373`), SDK 10.0.204, Microsoft.NETCore.App 10.0.8, Microsoft.WindowsDesktop.App 10.0.8, OS Windows 10.0.22631, RID `win-x64`; SDKs 8.0.319, 9.0.312, 10.0.202 also installed.
- **Template/workspace discovery** — orchestrator verified `dotnet new list` includes `winforms`, `wpf`, `xunit`, `nunit`, `mstest`, `classlib`, `console`, `sln` templates; the registry is empty (no prior architecture or sprint docs); `.gitignore` already excludes `bin/`, `obj/`, `TestResults/`.
- **CI action version** — verified via `openrouter_web_search` (2026-12-21): `actions/setup-dotnet` latest release is v6.1.0 (major `v6`); plan to use `actions/setup-dotnet@v6`.
- **Test framework versions** — verified via `openrouter_web_search` (2026-12-21): xUnit.net v3 `xunit.v3` latest stable 4.0.4 (supports .NET 8.0+); xUnit.net v2 `xunit` 2.9.3 is in maintenance mode. Prefer xUnit v3 (`xunit.v3` 4.x compatible range) on a .NET 8+ TFM; v2 is an acceptable fallback if `dotnet new xunit` template defaults to it.

Evidence markers (from spec.md, retained verbatim): "verified GUI/windowing API; confirmed packaging approach; source: target language toolchain documentation; per the spec, spawn randomness must be injectable for deterministic tests."

## Project Structure

```text
the2048/
├── The2048.sln                          # solution file (name may be adjusted; must be *.sln at root)
├── README.md                            # title, overview, twist + rejected alternatives, setup/build/test/run/controls/CI/packaging
├── .gitignore                           # existing; excludes bin/, obj/, TestResults/, [private runtime]
├── .github/
│   └── workflows/
│       └── ci.yml                       # GitHub Actions: checkout, setup-dotnet, restore, build, test
├── src/
│   ├── The2048.Core/                    # class library: headless core model, no GUI dependencies
│   │   ├── The2048.Core.csproj
│   │   ├── Board.cs                     # 4x4 grid, slide, spawn (injectable RNG)
│   │   ├── Direction.cs                 # enum Up/Down/Left/Right
│   │   ├── MoveResult.cs                # new grid, score delta, moved flag, spawned tile info
│   │   ├── GameState.cs                 # composite game state (board, score, high score, move count, game-over)
│   │   ├── Rules.cs                     # move legality, game-over detection
│   │   ├── Score.cs                     # current score, high-score load/save (atomic)
│   │   ├── History.cs                   # move history stack + undo
│   │   ├── Achievements.cs              # >=10 achievements + evaluator
│   │   ├── Twist.cs                     # committed creative twist + unconventional mechanic
│   │   └── RandomSource.cs              # injectable/seeded spawn randomness abstraction
│   └── The2048.App/                     # GUI app project (WinForms or WPF)
│       ├── The2048.App.csproj
│       ├── Program.cs                   # application entry point, GUI init failure handling
│       ├── GameWindow.cs                # 700x800 non-resizable "Favur 2048" window, input dispatch
│       ├── Renderer.cs                  # programmatic drawing of board, tiles, HUD, toasts, overlay
│       ├── TilePalette.cs               # per-value colors + text colors (programmatic constants)
│       ├── AnimationState.cs            # movement/merge feedback, particles, toast timing
│       └── InputHandler.cs              # arrow keys, Undo (U / Ctrl+Z), Escape-to-quit
├── tests/
│   └── The2048.Core.Tests/              # xUnit test project (references Core only)
│       ├── The2048.Core.Tests.csproj
│       ├── BoardSlideTests.cs           # Sub-suite 1
│       ├── SpawnDistributionTests.cs    # Sub-suite 2
│       ├── ScorePersistenceTests.cs     # Sub-suite 3
│       ├── HistoryUndoTests.cs          # Sub-suite 4
│       ├── GameOverTests.cs             # Sub-suite 5
│       ├── AchievementsTests.cs         # Sub-suite 6
│       └── TwistTests.cs                # Sub-suite 7
└── visual-proof/
    ├── README.md                        # manifest: each file + input sequence + what it demonstrates
    ├── 01-first-light.png
    ├── 02-tiles-after-moves.png
    ├── 03-merge-feedback.png
    ├── 04-achievement-toast.png
    └── 05-game-over.png
```

Notes on layout: exact file and project names may be adapted by the architect as long as the solution has three projects (core library, GUI app, xUnit tests), the solution file is `*.sln` at the workspace root, and the module responsibilities of the Implementation Details blocks map one-to-one to files. `bin/`, `obj/`, `TestResults/` are ignored and are not part of the tree.

## Implementation Details

### src/The2048.Core/Board.cs — Board

Owns the 4×4 grid (`int[4,4]` or `int[,]`, 0 = empty), resolves a slide in a given direction, enforces one-merge-per-tile, and spawns a new tile with the 90/10 distribution. Spawn randomness must be injectable or seedable so tests are deterministic. No rendering dependencies.

- State: `int[,] Grid` (4×4; 0 = empty; non-zero values are powers of two ≥ 2).
- Key methods: `MoveResult Slide(Direction direction)` → `(new_grid, score_delta)` (implemented as returning the new grid, score delta, and whether the board changed); `void SpawnTile(IRandomSource rng)`; `bool IsEmpty()`; `bool PossibleMerges()` (or `IEnumerable<(int row, int col, int value)> PossibleMerges()`).
- Slide rules: compress tiles maximally in the chosen direction, merge equal adjacent tiles in traversal order, at most one merge per tile per move, merged tile value = sum of the two equal tiles (next power of two), and a tile produced by a merge cannot merge again in the same move.
- Spawn rules: only after a board-changing move; one new tile placed in a uniformly selected empty cell; value 2 with ~90% probability and 4 with ~10% probability, using the injected/seeded `IRandomSource`.
- Invariants: `Slide` on a board that cannot move returns the identical grid and `score_delta == 0`; no tile value may be changed except by merge; grid dimensions always 4×4.
- Relationships: used by `Rules`, `GameState`, `History`, `Achievements`, `Twist`; referenced by tests only through the core library.

### src/The2048.Core/Rules.cs — Rules

Move legality and game-over detection.

- Key functions: `bool IsLegalMove(int[,] board, Direction direction)` → bool (a move is legal only if it changes the board); `bool IsGameOver(int[,] board)` → bool (no empty cell AND no possible merge in any direction).
- Behavior: a move that changes nothing must not spawn a new tile or alter the score (failure class c). `IsGameOver` returns `true` only when every cell is non-zero and no two orthogonally adjacent cells have equal value.
- Relationships: uses `Board`; consulted by `GameState` and `The2048.App` before applying a move.

### src/The2048.Core/Score.cs — Score

Tracks current score and loads/saves the persisted high score.

- A high-score file that is missing, empty, or corrupt must not crash the game — treat it as a zero high score and overwrite it on the next save. Log a warning but continue normally (failure class a).
- Key methods: `void Add(int delta)` (increments current score by `delta`, the sum of merged tile values); `int LoadHighScore(string path)`; `void SaveHighScore(string path)`.
- The high-score file is a simple text file with a single integer (e.g. `12345`). Default path: under the user's local application data directory, e.g. `%LOCALAPPDATA%/the2048/highscore.txt` (or the platform equivalent via `Environment.SpecialFolder.LocalApplicationData` + `/the2048/highscore.txt`), path injectable for tests.
- Atomic save: write to a temporary file in the same directory, then rename/replace (`File.Move(temp, path, overwrite: true)`), per the risk mitigation for corruption on unexpected shutdown.
- Error handling: catch `IOException`, `UnauthorizedAccessException`, `FormatException`, `OverflowException`; treat non-integer / negative / whitespace-only content as zero high score.
- Relationships: used by `GameState` (high score persistence each time the high score is exceeded) and by `The2048.App` for the HUD.

### src/The2048.Core/History.cs — History

Records board states and supports undo, restoring the exact prior board and score.

- State: stack of `(int[,] board, int score)` pairs with no size limit.
- Key methods: `void Push(int[,] board, int score)`; `(int[,] board, int score)? Undo()` → prior board/score or `null`.
- Behavior: an undo with no prior state is a no-op, not an error (failure case b). The grid pushed must be a deep copy so later mutation does not corrupt history. Undo restores both board and score exactly.
- Relationships: owned by `GameState`; pushed before each applied move; popped on undo.

### src/The2048.Core/Achievements.cs — Achievements

At least 10 achievements with creative, distinct unlock conditions; evaluates state after each move and reports newly unlocked achievements.

- Key method: `IReadOnlyList<string> Evaluate(int[,] board, int score, int moveCount)` → list of newly unlocked achievement names (each achievement unlocks at most once per game).
- Each achievement has a unique `Name`, `Description`, and unlock condition (`Func<int[,] board, int score, int moveCount, bool>` predicate or equivalent).
- Minimum content: ≥10 distinct achievement definitions with creative, distinct conditions (e.g. reaching tile values, score thresholds, merge counts, undo usage, twist-specific conditions) — the exact 10+ definitions are the implementation's creative choice, but each must be documented in `README.md` and individually tested.
- Relationships: called by `GameState` after every legal move; results consumed by the renderer for achievement toasts.

### src/The2048.Core/Twist.cs — Twist

Implements the committed creative twist and unconventional mechanic.

- Must be deterministic and unit-testable; must not break the core slide/merge mechanics.
- Key invariant: core 2048 rules continue to hold for every board state; the twist transforms gameplay in a deterministic, documented way (e.g. by modifying spawn/merge/score inputs under named, explicit conditions).
- The twist is selected during the Phase 1 research spike and recorded in `README.md` with a list of rejected alternatives and the reason each was rejected.
- Key API: explicit methods wired into `GameState`/`Board` (e.g. `Twist.OnMove(...)`, `Twist.OnSpawn(...)`, `Twist.ModifyScoreDelta(...)` — exact API is the architect's/implementer's choice, but it must be deterministic and directly callable from tests without a GUI).
- Relationships: called by `GameState` and/or `Board`; tested by `TwistTests.cs` (Sub-suite 7).

### src/The2048.App/Renderer.cs — Rendering

All drawing is programmatic — visually distinct tiles per value, movement/merge feedback, and HUD. No external image/sprite/font assets.

- Key responsibilities: draw the 4×4 grid with tile values and colors; draw the score and high score; draw achievement toasts; draw the game-over overlay.
- No game logic in the rendering layer (rendering reads state only; never mutates `Board`, `Score`, `History`, `Achievements`, or `Twist`).
- Tile colors: distinct color per tile value (2, 4, 8, ..., up to at least 2048, with a fallback color for higher values), defined as explicit color constants (ARGB/hex) in `TilePalette.cs`.
- Movement/merge effects: tween/ease or timed highlight on moved/merged tiles and simple programmatic particles; timers driven by the app loop, not by the core library.
- HUD: current score and high score text; achievement toast banner that appears on unlock and fades after a fixed duration.
- Game-over overlay: dimmed board with "Game Over" text and final score / restart hint.
- No external fonts or images: use the default system font family via `Font`/`Typeface` without loading font files from disk.
- Relationships: consumes `GameState` snapshots; called by `GameWindow` on paint/tick.

### src/The2048.App/Program.cs and GameWindow.cs — Application Entry Point

Initializes the selected GUI/windowing system, creates the 700×800 `Favur 2048` window, runs the event/update/render loop or equivalent, dispatches movement and undo input, and handles global `Escape`-to-quit. Wires the Board, Rules, Score, History, Achievements, Twist, and Rendering layers together.

- Window title: exactly `Favur 2048` (string literal).
- Drawable/content area: exactly 700×800 pixels, non-resizable (`FormBorderStyle = FormBorderStyle.FixedSingle` + `MaximizeBox = false` + `ClientSize = new Size(700, 800)` for WinForms; `ResizeMode = ResizeMode.NoResize` with a fixed 700×800 content area for WPF; `CanResize = false` with a 700×800 client size for Avalonia; client area must be 700×800, accounting for window chrome if needed).
- Input dispatch: Left/Right/Up/Down arrow keys → move in that direction; Undo key (e.g. `U` and/or `Ctrl+Z` — document in README) → undo; `Escape` → quit. Input must only map to game commands; the renderer never handles game logic.
- GUI initialization failure (e.g. no display / WinForms/WPF cannot initialize): exit with a clear, user-friendly error message to stderr (or `Console.Error`) and a non-zero exit code (failure class d) — the only place a hard failure is acceptable.
- High score is loaded at startup and saved whenever it increases and at exit.
- Tests: core wiring must remain headlessly testable through `GameState`; no test should instantiate a window.

### README.md — README

Title, overview, target language, selected GUI/tooling approach, chosen twist and its identity (with rejected alternatives), setup, build/validation, test, run, controls (arrow keys, undo, escape), CI, and standalone packaging instructions. All commands must be verified before completion.

Required sections for the README:

1. Title and overview of `the2048`.
2. Target language/runtime: C# / .NET, TFM, prerequisites (.NET SDK 10.0.204 verified installed).
3. Selected GUI/tooling approach (WinForms or WPF, chosen by architect).
4. Chosen creative twist and unconventional mechanic, identity statement, and rejected alternatives with reasons (mandatory per SOW-ADR-001).
5. Setup: `dotnet restore`.
6. Build/validation: `dotnet build`.
7. Test: `dotnet test` (and coverage command).
8. Run: `dotnet run --project <app project>` and/or the published executable path.
9. Controls: arrow keys for movement, undo key(s), `Escape` to quit.
10. Achievements list (10+ names, descriptions, unlock conditions).
11. CI: the GitHub Actions workflow and what it runs.
12. Standalone packaging: `dotnet publish` commands per RID (`win-x64`, `osx-arm64`, `osx-x64`, `linux-x64`) and resulting artifact paths.

Every command in the README must be executed and verified by the implementer before completion.

### tests/The2048.Core.Tests/* — Tests

xUnit test project referencing only `The2048.Core` (no GUI references). Contains the seven required test sub-suites (see Testing Requirements): `BoardSlideTests.cs`, `SpawnDistributionTests.cs`, `ScorePersistenceTests.cs`, `HistoryUndoTests.cs`, `GameOverTests.cs`, `AchievementsTests.cs`, `TwistTests.cs`.

- Must run headlessly (no display server, no STA thread requirement for core tests).
- Must be deterministic: seeded `IRandomSource`, temp files for persistence with cleanup, no wall-clock dependencies.
- Coverage: 100% of the core model (Board, Rules, Score, History, Achievements, Twist), measured with a coverage collector (e.g. `coverlet.collector` + `dotnet test --collect "XPlat Code Coverage"` or equivalent).

### .github/workflows/ci.yml — CI

GitHub Actions workflow that runs the test suite and all applicable validation/build steps.

- Triggers: `push` and `pull_request` (at least).
- Steps: `actions/checkout`, `actions/setup-dotnet@v6` with `dotnet-version` matching the chosen TFM (e.g. `10.0.x` or `8.0.x`), `dotnet restore`, `dotnet build --no-restore`, `dotnet test --no-build --verbosity normal`.
- Must fail the workflow on any build error or test failure (default exit-code behavior).
- The workflow must be syntactically valid YAML and the same commands must pass locally on this host before completion.

### visual-proof/ — Visual Proof

Required deliverable directory containing screenshots captured progressively during the build plus a manifest `visual-proof/README.md`.

- Required contents: first light (`01-first-light.png`), tiles after real moves (`02-tiles-after-moves.png`), a merge with feedback (`03-merge-feedback.png`), an achievement toast (`04-achievement-toast.png`), game-over (`05-game-over.png`), and the manifest `visual-proof/README.md` naming each file and its input sequence.
- The manifest must state, per file: filename, what is shown, the exact input sequence (keys pressed / state seeded) that produced it, and the timestamp/date of capture.
- Explicit rule: a run that completes without `visual-proof/` is a **failed run**, even if all tests pass (SOW-REQ-012).
- Exact file naming is the implementer's choice as long as the five required states are covered and the manifest maps every file.

### Packaging — Standalone Distributable

Standalone distributable desktop applications produced via `dotnet publish -r <rid> --self-contained true` (optionally with `-p:PublishSingleFile=true` and `-p:PublishReadyToRun=true`). Required RIDs: `win-x64`, `osx-arm64`, `osx-x64`, `linux-x64` (Windows, macOS, Linux per SOW-REQ-011). Publish output directories (e.g. `dist/win-x64/`, `dist/osx-arm64/`, `dist/osx-x64/`, `dist/linux-x64/`) are documented in `README.md`; the implementer verifies at minimum that the `win-x64` artifact launches on this Windows host, and that the other RIDs publish successfully (cross-publish from Windows works for self-contained builds; if a RID fails to publish due to SDK workload/native asset limitations, record the exact error and evidence in the README and implementer report rather than silently dropping the RID).

## Error Handling Strategy

Failure class (a) — corrupt high-score file: a high-score file that is missing, empty, or corrupt must not crash the game — treat it as a zero high score and overwrite it on the next save. Log a warning but continue normally.

- Concrete implementation: `Score.LoadHighScore(string path)` catches `FileNotFoundException`, `DirectoryNotFoundException`, `IOException`, `UnauthorizedAccessException`, `FormatException`, and `OverflowException`; returns `0` on any failure; parses with `int.TryParse`; treats negative or whitespace-only content as `0`. A warning is written to `Console.Error` (e.g. `[warning] high score file unreadable; using 0`). The next `Score.SaveHighScore(path)` overwrites the file atomically (temp file + `File.Move(temp, path, overwrite: true)`).

Failure class (b) — undo with no history: an undo with no prior state is a no-op, not an error. The game continues normally without any state change.

- Concrete implementation: `History.Undo()` returns `null` when the stack is empty; `GameState.Undo()` returns `false` and leaves board, score, move count, and achievements unchanged. No exception is thrown, no message is required, and no tile spawns.

Failure class (c) — illegal move: an illegal move (one that changes nothing) must not spawn a new tile or alter the score. The game continues normally without any state change.

- Concrete implementation: `Rules.IsLegalMove(board, direction)` returns `false`; `Board.Slide(direction)` returns the identical grid with `score_delta == 0`; `GameState.Move(direction)` returns `false` without calling `SpawnTile`, `Score.Add`, `History.Push`, or `Achievements.Evaluate`.

Failure class (d) — GUI initialization failure: if the GUI/windowing system fails to initialize (e.g. no display available), the application exits with a clear error message to stderr and a non-zero exit code. This is the only place a hard failure is acceptable.

- Concrete implementation: `Program.Main` wraps GUI initialization (e.g. `Application.Run` / `Application.SetHighDpiMode` / creating the main window) in a `try/catch`; on exception it writes `[error] Failed to initialize the GUI: <message>` to `Console.Error` and returns a non-zero exit code (e.g. `1`). No GUI dialog is attempted because the GUI is unavailable.

Failure class (e) — general principle: the application must never show a raw traceback to the user during normal operation. All failure paths produce a legible, user-friendly error message on stderr and exit with a non-zero exit code.

- Concrete implementation: a top-level `try/catch` in `Program.Main` logs a one-line human-readable message to `Console.Error` and exits non-zero; stack traces are only printed when an explicit debug environment variable (e.g. `THE2048_DEBUG=1`) is set. In-game error paths (a)–(c) never terminate the application.

## Testing Requirements

Per the Favur testing architecture, the complete core game model is unit-tested headlessly with no GUI, rendering, input-system, or display dependency. Spawn randomness is injected/seeded so spawn-distribution and game-over tests are deterministic. Coverage must include:

Sub-suite 1 — Slide/merge correctness: slide in all four directions with one-merge-per-tile enforced. Test edge cases: tiles at the edge, blocking tiles, multiple merges in one move, no-op moves.

- File: `tests/The2048.Core.Tests/BoardSlideTests.cs`.
- Key assertions: `[2,2,2,2]` left → `[4,4,0,0]`, score delta 8; `[4,2,2,0]` left → `[4,4,0,0]`, delta 4; `[2,2,4,0]` left → `[4,4,0,0]`, delta 4; `[2,0,2,2]` left → `[4,2,0,0]`, delta 4; `[2,4,2,0]` right → `[0,0,4,4]` where applicable; all four directions on asymmetric boards; edge tiles slide maximally; blocking tiles do not merge; a merged tile does not merge again in the same move; a no-op move returns the identical grid and delta 0.

Sub-suite 2 — Spawn distribution: the 90/10 spawn distribution is verified over a seeded run of 1,000 spawns. The distribution must be within tolerance.

- File: `tests/The2048.Core.Tests/SpawnDistributionTests.cs`.
- Key assertions: with a fixed seed, 1,000 `SpawnTile` calls produce only values 2 and 4; the count of 2s is within 850–950 (provisional tolerance from [SOW-OQ-003]); the same seed reproduces the identical sequence; spawning occurs only on empty cells; spawning after an illegal move does not occur.

Sub-suite 3 — Scoring: scoring math is correct — score increases by the value of each merged tile. High-score persistence is tested including the corrupt-file path (treat as zero, overwrite on next save).

- File: `tests/The2048.Core.Tests/ScorePersistenceTests.cs`.
- Key assertions: `Add` accumulates; a merge of two 4s adds 8; multi-merge move adds the sum of all merged tile values; `LoadHighScore` returns 0 for missing file, empty file, whitespace, non-numeric text (`"abc"`), negative number, and very large/overflow text; `SaveHighScore` writes a single integer; load after save returns the same value; corrupt file is overwritten with the new high score on next save; atomic save leaves no partial content.

Sub-suite 4 — Undo: undo restores the exact prior board state and score. Undo with no prior state is a no-op.

- File: `tests/The2048.Core.Tests/HistoryUndoTests.cs`.
- Key assertions: after N moves, `Undo()` restores the exact grid and score of move N−1 (deep equality); multiple sequential undos walk back through history; `Undo()` on empty history returns no state and leaves state unchanged; history push deep-copies the grid (mutating current board does not alter history); history stack has no size limit (e.g. 1,000 pushes accepted).

Sub-suite 5 — Game-over detection: game-over is detected correctly — no empty cell and no possible merge in any direction.

- File: `tests/The2048.Core.Tests/GameOverTests.cs`.
- Key assertions: full board with no equal orthogonally adjacent tiles → game over true; full board with one horizontal equal pair → false; full board with one vertical equal pair → false; board with one empty cell → false; empty board → false; `IsLegalMove` false in all four directions when game over is true.

Sub-suite 6 — Achievements: each achievement's unlock condition is tested explicitly. The achievement system evaluates state after each move and reports newly unlocked achievements.

- File: `tests/The2048.Core.Tests/AchievementsTests.cs`.
- Key assertions: at least 10 distinct achievement definitions exist with unique names and non-empty descriptions; each achievement has a dedicated test that triggers its condition and asserts it is reported exactly once in the newly-unlocked list; achievements do not re-report after being unlocked; evaluation runs after each legal move and not after an illegal move; evaluation from an empty/fresh state reports no achievements.

Sub-suite 7 — Twist: the committed creative twist's deterministic behavior is tested. The twist must not break the core slide/merge mechanics.

- File: `tests/The2048.Core.Tests/TwistTests.cs`.
- Key assertions: the twist is deterministic (same inputs → same outputs across repeated calls); the twist's trigger and effect are tested explicitly; a regression set of core slide/merge cases passes with the twist active (core mechanics preserved); twist-off vs twist-on behavior differences are asserted where applicable.

The automated test suite must pass with 0 failures and terminate without interactive or watch mode. Coverage target: 100% for the core game model (Board, Rules, Score, History, Achievements, Twist).

- Test command: `dotnet test` (from the workspace root). Expected: exit code 0, 0 failed tests, process terminates by itself.
- Coverage command example: `dotnet test --collect "XPlat Code Coverage"` — or the project's configured collector — writing results to a checked directory such as `reports/coverage`; the coverage report must show 100% line/branch coverage of the core model namespaces/classes.
- Additional categories to cover in the test suite: determinism (fixed seed → identical sequence), persistence (save/load round-trip and corrupt-file handling), reset/restart contract (new game resets board, score, history, and achievement unlocks while keeping high score), and error paths (failure classes a–c).

## Implementation Phases

### Phase 1: Research and Spikes

Exit when the GUI/packaging spike runs (a window opens and draws a primitive — capture it), the twist is chosen and recorded, and the slide/merge model is validated against hand-worked states.

- Concrete exit criteria: (1) a minimal window titled `Favur 2048`, 700×800 client area, non-resizable, draws filled rectangles and text, and a screenshot is saved under `visual-proof/`; (2) `dotnet publish -r win-x64 --self-contained true` produces a runnable artifact that launches; (3) at least three twist candidates evaluated against the four constraints and one committed, recorded in `README.md` with rejected alternatives; (4) hand-worked slide/merge cases verified in a test run.

### Phase 2: Core Logic and Tests

Board, rules, score, history, achievements, and twist, all with passing headless tests. Exit when the selected language's normal test command is green with no rendering dependency in the core model.

- Concrete exit criteria: `dotnet test` exits 0 with 0 failures covering Sub-suites 1–7 against `The2048.Core` only; `The2048.Core.csproj` has no GUI package/project references; 100% coverage of the core model measured by the coverage collector.

### Phase 3: First Light (screenshot-gated)

Draw the real board and its starting tile in the titled window, with arrow input moving tiles. Exit only when a first-light screenshot is saved to `visual-proof/`.

- Concrete exit criteria: the application opens the `Favur 2048` window at 700×800 non-resizable, renders the 4×4 grid and a starting tile; arrow keys move tiles and spawn a new tile; `visual-proof/01-first-light.png` is saved and listed in the manifest.

### Phase 4: Feedback, HUD, and Identity (screenshot-gated)

Movement/merge feedback, particles, HUD, achievement toasts, and the committed identity. Exit when screenshots of a merge, a toast, and the game-over state are saved.

- Concrete exit criteria: `visual-proof/02-tiles-after-moves.png`, `visual-proof/03-merge-feedback.png`, `visual-proof/04-achievement-toast.png`, `visual-proof/05-game-over.png` saved and listed in the manifest; HUD shows score and high score; achieve a game-over state via play (or deterministic seeded sequence) and capture it.

### Phase 5: Visual-Proof Sweep

Capture any remaining per-criterion screenshots and finalize the `visual-proof/README.md` manifest. Exit when every Visual acceptance item is demonstrated.

- Concrete exit criteria: every visual acceptance criterion has a corresponding screenshot listed in `visual-proof/README.md` with filename, input sequence, and description; the manifest is complete and no required proof item is missing.

### Phase 6: CI and Packaging

GitHub Actions (tests + applicable validation/build steps) and the standalone distributable application. Exit when CI is green and a runnable packaged artifact is produced successfully on the target OS.

- Concrete exit criteria: `.github/workflows/ci.yml` exists and runs checkout, setup-dotnet, restore, build, test; `dotnet publish -r win-x64 --self-contained true` (plus `osx-arm64`, `osx-x64`, `linux-x64`) produces artifacts; the `win-x64` published executable launches on this Windows host and shows the game window; packaging commands are documented and verified in `README.md`.

## Acceptance Criteria

- [ ] Sliding moves every tile maximally in the chosen direction, with edge and blocking behavior correct (SG1, SOW-REQ-001). [method:test; check: `dotnet test --filter FullyQualifiedName~BoardSlideTests` passes all slide/merge cases]
- [ ] Equal-value tiles merge into the next power of two, with at most one merge per tile per move (SG1, SOW-REQ-001). [method:test; check: `[2,2,2,2]` left yields `[4,4,0,0]` with delta 8 and no double-merge]
- [ ] A new tile spawns after each board-changing move, 2 at ~90% and 4 at ~10% (verified over a seeded run) (SOW-REQ-002). [method:test; check: `SpawnDistributionTests` 1000-seed run asserts values ∈ {2,4} and count of 2s in 850..950]
- [ ] The score increases by the value of each merged tile (SG1, SOW-REQ-003). [method:test; check: `ScorePersistenceTests` asserts score deltas equal summed merged tile values]
- [ ] Undo restores the exact previous board state and score (SG1, SOW-REQ-004). [method:test; check: `HistoryUndoTests` asserts deep-equal board and equal score after undo]
- [ ] The game ends precisely when no empty cell and no possible merge remain (SG1, SOW-REQ-001). [method:test; check: `GameOverTests` asserts false with an empty cell or any adjacent equal pair, true otherwise]
- [ ] The high score persists across separate runs (SG1, SOW-REQ-003). [method:test; check: `ScorePersistenceTests` save→load round-trip and reopening returns the saved value]
- [ ] At least 10 distinct achievements exist and each unlocks under its stated condition (SG2, SOW-REQ-005). [method:test; check: `AchievementsTests` asserts ≥10 unique achievements and each unlock condition individually]
- [ ] The committed twist and the unconventional mechanic are present and affect gameplay consistently (SG3, SOW-REQ-006). [method:test; check: `TwistTests` asserts deterministic behavior and core-mechanics regression; `README.md` records twist + rejected alternatives]
- [ ] The project uses idiomatic structure and tooling for the selected target language (SOW-REQ-007). [method:source_review; check: solution file `*.sln` at root, core class library (no GUI refs), GUI app project, xUnit test project, `dotnet build`/`dotnet test` work from root]
- [ ] All applicable static validation, type checking, compilation, or build steps complete with 0 errors — mandatory (SOW-REQ-007). [method:metric_check; check: `dotnet build` exits 0 with "0 Error(s)"]
- [ ] The selected language's normal automated test command passes with 0 failures — mandatory — and terminates without interactive/watch mode (SG4, SOW-REQ-009). [method:metric_check; check: `dotnet test` exits 0, "Failed: 0", process terminates]
- [ ] The documented run command launches the game without errors (SOW-REQ-007). [method:visual_review; check: `dotnet run --project src/The2048.App/The2048.App.csproj` opens the window titled `Favur 2048`]
- [ ] The core game model is testable headlessly and contains no GUI, rendering, input-system, or display dependency (SG4, SOW-REQ-009). [method:source_review; check: `The2048.Core.csproj` has no WinForms/WPF references; tests run without display; `dotnet test` passes in a headless session]
- [ ] `README.md` documents the target language, prerequisites, setup, build/validation, test, run, controls, CI, and packaging using commands verified against the actual project (SOW-REQ-007). [method:artifact_review; check: every command in `README.md` was executed and passes in this workspace]
- [ ] `visual-proof/` contains first light, tiles after real moves, a merge with feedback, an achievement toast, and game-over — plus a manifest naming each file and its input sequence — captured progressively during the build (SOW-REQ-012). [method:artifact_review; check: `visual-proof/README.md` lists all five screenshots with input sequences; files exist and are non-empty]
- [ ] GitHub Actions CI passes all required test and applicable validation/build steps, and a standalone distributable desktop application is produced successfully on the target OS (SG5, SOW-REQ-010, SOW-REQ-011). [method:artifact_review; check: `.github/workflows/ci.yml` runs restore/build/test; published win-x64 artifact launches on this host]
- [ ] The window title is exactly `Favur 2048` and the drawable area is exactly 700×800 and non-resizable (SOW-REQ-007). [method:visual_review; check: title bar reads `Favur 2048`; client area 700×800; window cannot be resized]
- [ ] All graphics are generated programmatically — no external image, sprite, or font assets exist in the repository (SOW-REQ-008). [method:source_review; check: no image/font asset files in repo; rendering code uses programmatic drawing primitives]
- [ ] A high-score file that is missing, empty, or corrupt does not crash the game; it is treated as 0 and overwritten on next save (failure class a). [method:test; check: `ScorePersistenceTests` corrupt-file cases pass]
- [ ] Undo with no prior state is a no-op (failure class b). [method:test; check: `HistoryUndoTests` asserts state unchanged and no exception]
- [ ] An illegal move does not spawn a tile or alter score (failure class c). [method:test; check: `BoardSlideTests`/`GameOverTests` assert no spawn and delta 0 on no-op move]
- [ ] GUI initialization failure prints a clear error to stderr and exits non-zero (failure class d). [method:source_review; check: `Program.cs` catches GUI init failure, writes message to stderr, returns non-zero exit code]

## Design Decisions

### [SOW-ADR-001] Committed creative twist as a required output

**Status**: Accepted
**Context**: The fixture stresses open-ended design judgment, not just correctness. A vanilla 2048 clone is a failing result.
**Decision**: The creative twist and unconventional mechanic are committed during the research spike and recorded in the README with rejected alternatives.
**Rationale**: A committed twist ensures the result has a distinct identity and is not a standard clone. Recording rejected alternatives demonstrates the exploration process.

### [SOW-ADR-002] Injectable spawn randomness for deterministic tests

**Status**: Accepted
**Context**: The 90/10 spawn distribution must be verified over a seeded run; non-deterministic tests are unreliable.
**Decision**: Spawn randomness is injectable or seedable in the Board abstraction so tests can control the random seed.
**Rationale**: Injectable randomness enables deterministic tests for spawn distribution, game-over detection, and any mechanic that depends on tile spawning.

### [SOW-ADR-003] Programmatic graphics only — no external assets

**Status**: Accepted
**Context**: The fixture must be implementable in nine supported languages, each with different asset-loading ecosystems.
**Decision**: All graphics are generated programmatically — no external images, sprites, or fonts-as-assets.
**Rationale**: Programmatic graphics eliminate asset-loading dependencies and ensure the fixture is self-contained in any language.

### [SOW-ADR-004] Language and framework selection: C# / .NET with a separated core class library

**Status**: Accepted
**Context**: The run's target language is C# (`csharp`), .NET SDK 10.0.204 is installed on this Windows 11 host, and the spec requires strict separation of logic from rendering and headless unit testing.
**Decision**: Implement `the2048` as a .NET solution with three projects: a GUI-free core class library (`The2048.Core`), a WinForms or WPF GUI application (`The2048.App`), and an xUnit test project (`The2048.Core.Tests`), targeting `net10.0`/`net10.0-windows` or `net8.0`/`net8.0-windows` (exact TFM selected by the architect). Build with `dotnet build`, test with `dotnet test`, and package with `dotnet publish -r <rid> --self-contained true`.
**Rationale**: C# is the run's target language; the SDK/runtime are verified installed (`dotnet --info`, process_results_id `dotnet-21e373`); a separate core class library enforces the spec's logic/rendering separation at the project-reference level; xUnit is the idiomatic .NET test framework; self-contained `dotnet publish` is the idiomatic standalone packaging for .NET. Alternatives considered: Python/PyInstaller, TypeScript/Electron, Go, Rust, etc. — rejected because the run's target language is C#. WinForms vs WPF is left to the architect; both share the same core library.

### [SOW-ADR-005] Open Questions register policy for this SOW

**Status**: Accepted
**Context**: The SOW intake machine gate requires zero OPEN rows; spec.md already resolved SOW-OQ-001 and SOW-OQ-002, but the concrete spawn-distribution tolerance is not stated in spec.md.
**Decision**: SOW-OQ-001 and SOW-OQ-002 remain RESOLVED with their write-ups under `### Resolved`. One additional ASSUMED interpretation row, SOW-OQ-003, records the provisional 1000-spawn tolerance (850–950 twos, i.e. 90% ±5 percentage points) with verbatim Source Text from spec.md. No OPEN rows remain.
**Rationale**: The 1000-spawn distribution check needs a concrete tolerance to be an executable test assertion; recording it as an ASSUMED interpretation with verbatim source text keeps the imported language intact and the authored threshold visible for review.

## Risk Assessment

Technical risk 1: GUI/packaging library availability in the target language's environment — some languages may require additional system packages (likelihood: Medium; impact: High). Mitigation: the GUI + packaging spike during pre-implementation research confirms the approach before writing code.

- C#/.NET specifics: WinForms and WPF are part of the installed Microsoft.WindowsDesktop.App 10.0.8 runtime (verified via `dotnet --info`); packaging uses the SDK's `dotnet publish -r <rid> --self-contained true` which requires no external packaging tool. The remaining GUI risk is headless test environments not supporting WinForms/WPF initialization — mitigated by keeping the core library GUI-free so tests never initialize a window. Cross-RID publishing (`osx-arm64`, `osx-x64`, `linux-x64`) from Windows may require NuGet restore network access and may fail for WinForms (Windows-only desktop framework) — the architect must evaluate whether a Windows-only GUI framework can publish for macOS/Linux (WPF/WinForms do not run on macOS/Linux) and document the exact publish result or choose an approach that satisfies SOW-REQ-011 across all three platforms.

Technical risk 2: creative twist inadvertently breaks core mechanics (likelihood: Medium; impact: High). Mitigation: the slide/merge model spike validates the core mechanics before the twist is integrated. The twist is tested independently.

- C#/.NET specifics: `TwistTests.cs` includes a regression set of the `BoardSlideTests` cases run with the twist active.

Technical risk 3: CI configuration complexity across languages (likelihood: Low; impact: Medium). Mitigation: use the language's standard CI action (e.g. `actions/setup-dotnet`) and the normal test command.

- C#/.NET specifics: `actions/setup-dotnet@v6` (latest v6.1.0 verified via web search 2026-12-21) with `dotnet-version` matching the chosen TFM; workflow runs `dotnet restore`, `dotnet build --no-restore`, `dotnet test --no-build`.

Technical risk 4: high-score file corruption on unexpected shutdown (likelihood: Low; impact: Low). Mitigation: the high-score file is written atomically (write to temp file, then rename) to prevent partial writes.

Timeline risk: the creative twist exploration is the critical path — if no suitable twist is found, the project is blocked (likelihood: Low; impact: High). Mitigation: the twist is selected during the research spike; all other work is blocked until the twist is committed.

Integration risk (C#/.NET): WinForms/WPF are Windows-only desktop frameworks; if the GUI project uses them, `dotnet publish -r linux-x64` / `osx-*` will not produce a runnable GUI on those platforms (likelihood: High; impact: Medium). Mitigation: the architect must either (a) document honestly that the Windows GUI framework can only produce a runnable artifact on Windows and publish best-effort for other RIDs (recording the exact failure), or (b) choose a cross-platform C# GUI approach (e.g. Avalonia, Godot, SDL.NET) that supports Windows, macOS and Linux, while keeping the core library GUI-free; the choice and evidence must be recorded in the README and ADR. This risk is escalated as [SOW-OQ-004].

Testing risk: the 100% core-model coverage target requires coverage tooling; `dotnet test --collect "XPlat Code Coverage"` with `coverlet.collector` requires a NuGet package restore (network) at build time (likelihood: Low; impact: Medium). Mitigation: add `coverlet.collector` as a test project `PackageReference` during restore; if network restore is unavailable, document the limitation and verify coverage via an alternative collector.

## Open Questions & Assumptions

| ID | Question | Status |
|---|---|---|
| SOW-OQ-001 | Which creative twist should be implemented? | RESOLVED |
| SOW-OQ-002 | Which packaging approach should be used for standalone distribution? | RESOLVED |
| SOW-OQ-003 | What concrete tolerance defines "within tolerance" for the 1,000-spawn 90/10 distribution check? | ASSUMED |
| SOW-OQ-004 | Which C# GUI framework should be used given the Windows-only nature of WinForms/WPF versus the SOW-REQ-011 mandate for Windows, macOS, and Linux artifacts? | RESOLVED |

### Resolved

#### [SOW-OQ-001] Creative twist selection

**Status**: RESOLVED
**Question**: Which creative twist should be implemented?
**Impact**: The twist affects the game's identity, mechanics, and test coverage.
**Resolution**: The twist is selected during the research spike by generating several distinct ideas and evaluating them against the constraints. The committed twist is recorded in the README with rejected alternatives. The exact twist is instance-specific and determined by the implementer.

#### [SOW-OQ-002] Standalone packaging approach

**Status**: RESOLVED
**Question**: Which packaging approach should be used for standalone distribution?
**Impact**: Affects the build pipeline, CI configuration, and the form of the distributable artifact.
**Resolution**: Use the idiomatic packaging approach for the selected language (e.g. PyInstaller for Python, pkg for Node.js, `go build` for Go, `cargo build --release` for Rust). The approach is confirmed during the GUI + packaging spike. For this C#/.NET run, the idiomatic approach is `dotnet publish -r <rid> --self-contained true` (portable directory output, optionally `-p:PublishSingleFile=true`) for `win-x64`, `osx-arm64`, `osx-x64`, and `linux-x64`. The exact flags are confirmed during the Phase 1 GUI + packaging spike and documented in `README.md` with verified commands.

#### [SOW-OQ-003] Spawn-distribution tolerance for the seeded 1,000-spawn test

**Status**: ASSUMED
**Question**: What concrete tolerance defines "within tolerance" for the 1,000-spawn 90/10 distribution check?
**Impact**: Sub-suite 2 (`SpawnDistributionTests`) cannot assert a numeric bound without a tolerance; a too-tight tolerance risks flaky tests, a too-loose tolerance weakens verification.
**Resolution**: Provisional tolerance of 90% ±5 percentage points: over 1,000 seeded spawns, the count of 2-tiles must be in [850, 950] and the count of 4-tiles in [50, 150], with all spawns ∈ {2, 4}. For a true 90/10 binomial with n=1000, the standard deviation is ≈ 9.5 tiles (~0.95 percentage points), so ±5 percentage points is ~5.2σ and makes a correct implementation essentially always pass while still rejecting a wrong distribution. Same seed must reproduce the identical sequence.
**Acknowledged**: yes
**Provenance**: interpretation
**Disposition**: provisional
**Source Text**: "Sub-suite 2 — Spawn distribution: the 90/10 spawn distribution is verified over a seeded run of 1,000 spawns. The distribution must be within tolerance."

#### [SOW-OQ-004] C# GUI framework versus Windows/macOS/Linux artifact requirement

**Status**: RESOLVED
**Question**: Which C# GUI framework should be used given that WinForms/WPF are Windows-only while SOW-REQ-011 requires standalone artifacts for Windows, macOS, and Linux?
**Impact**: Affects the GUI project, CI packaging matrix, and whether the macOS/Linux artifacts are runnable or only published.
**Resolution**: SOW-REQ-011 requires packaging for Windows, macOS, and Linux ("A standalone distributable desktop application is produced for Windows, macOS, and Linux."), while this run's host is Windows 11 and the only verified GUI runtimes are the Windows desktop frameworks (WinForms/WPF) shipped in Microsoft.WindowsDesktop.App 10.0.8. The SOW therefore records the platform actually used for build/test/packaging as `windows` (Target Platform: windows) and requires: (1) the architect evaluates cross-platform C# GUI options (e.g. Avalonia UI) versus WinForms/WPF; WinForms/WPF is acceptable for the Windows target where it produces the best native result, provided that `dotnet publish` attempts for `osx-arm64`, `osx-x64`, and `linux-x64` are run and their exact outcomes (success/failure messages) are reported honestly and documented in README; (2) if a cross-platform framework is chosen, all four RIDs must produce runnable artifacts. The final choice and evidence go in the README and an ADR.

## Domain / Simulation Model

Entities and state:

- **Board**: `int[,]` 4×4 grid, 0 = empty, non-zero = tile value (powers of two 2, 4, 8, ...). Fields: `Grid`. Invariants: `Grid.GetLength(0) == 4 && Grid.GetLength(1) == 4`; every non-zero value is a power of two ≥ 2; values are produced only by merge doubling or spawn (2 or 4).
- **Direction**: enum `Up`, `Down`, `Left`, `Right`.
- **MoveResult**: `int[,] NewGrid`, `int ScoreDelta`, `bool BoardChanged`, `bool SpawnedTile`, `(int Row, int Col, int Value)? SpawnedTileInfo`.
- **GameState**: composite of `Board`, `Score`, `History`, `Achievements`, `Twist`, `int MoveCount`, `bool IsGameOver`, `int Score`, `int HighScore`, and `IReadOnlyList<string> LastUnlockedAchievements`.
- **Score**: `int CurrentScore`, `int HighScore`, `string HighScorePath`.
- **History**: `Stack<(int[,] Board, int Score)>` of prior snapshots (deep copies), unbounded.
- **Achievement**: `string Name`, `string Description`, predicate `(int[,] board, int score, int moveCount) => bool`, `bool IsUnlocked`.
- **Twist**: deterministic state/transform applied via explicit hooks (`OnMove`, `OnSpawn`, `ModifyScoreDelta`, etc.).
- **IRandomSource**: injectable randomness abstraction, e.g. `int Next(int minInclusive, int maxExclusive)` and `double NextDouble()`, backed by `System.Random(seed)` in tests.

Rules and invariants:

1. Slide compresses tiles toward the chosen edge, merges equal adjacent pairs in traversal order, and each tile merges at most once per move. `[2,2,2,2]` left → `[4,4,0,0]`; `[2,2,4,0]` left → `[4,4,0,0]` (the merged 4 does not merge with the existing 4); `[4,2,2,0]` left → `[4,4,0,0]`.
2. A move is legal iff it changes the board. An illegal move does not spawn, does not change score, does not push history, and does not evaluate achievements.
3. After each legal move exactly one new tile spawns in a uniformly random empty cell: value 2 with ~90% probability, 4 with ~10% probability.
4. Score increases by the value of each merged tile (sum over all merges in the move). If the new score exceeds the high score, the high score is updated and persisted.
5. Before applying a move, the prior `(board, score)` is pushed to history. `Undo` pops the most recent snapshot and restores both board and score exactly; on empty history it is a no-op returning no state.
6. Game over iff no empty cell exists and no two orthogonally adjacent cells have equal values (no possible merge in any direction).
7. Achievements are evaluated after each legal move with `(board, score, moveCount)`; newly unlocked achievement names are returned once and never again.
8. The twist is deterministic: same board/state/inputs → same output. It must not break rules 1–7.
9. High-score persistence: a single integer in a text file; missing/empty/corrupt → 0; overwritten on next save; atomic write (temp file + move).

Simulation/state transitions per user action:

- Arrow key → `GameState.Move(direction)`: if `Rules.IsLegalMove` is false → return false (no state change). Else push history, apply `Board.Slide`, apply twist hook if any, add score delta, spawn new tile via injected RNG, increment `MoveCount`, evaluate achievements, update/persist high score, check game over.
- Undo key → `GameState.Undo()`: pop history; if none → return false; else restore board and score.
- Escape → quit application (optionally persist high score).

## Visual Layout Requirements

- **Window title**: exactly `Favur 2048` (exact string literal, no prefix/suffix).
- **Drawable/content area**: exactly **700×800 pixels** (width 700, height 800), non-resizable.
  - WinForms: set `FormBorderStyle = FormBorderStyle.FixedSingle`, `MaximizeBox = false`, `ClientSize = new Size(700, 800)` (so the client/drawable area is exactly 700×800; outer window size includes chrome automatically).
  - WPF: set `Window.Title = "Favur 2048"`, `ResizeMode = ResizeMode.NoResize`, `Width = 700`, `Height = 800` with `SizeToContent = SizeToContent.Manual` and adjust for window chrome so the client area is 700×800 (e.g. use a fixed-aspect grid with explicit 700×800 content, accounting for non-client border/title bar via `SystemParameters` or `WindowChrome`).
- **Coordinate system**: origin at top-left (0,0), x right, y down, in device-independent pixels (WPF) or pixels (WinForms).
- **Background color**: a dark neutral background, e.g. `#1E1B18` or `#FAF8EF` (classic 2048 beige) — the implementer chooses a single documented constant in `TilePalette.cs`; the board region must contrast with tiles.
- **Layout regions (suggested, total 700×800)**:
  - HUD/header region at the top (~y 0–140): game title text, current score box, high score box.
  - 4×4 board region (~y 150–700): square board e.g. 480×480 centered horizontally (x 110–590) with cell size ~110 px and gap ~10 px, or similar proportions with all 16 cells visible.
  - Achievement toast region: top-center overlay or banner (~y 150–190), visible when unlocked.
  - Game-over overlay: centered over the board, covering the grid, with "Game Over" text, final score, and restart hint.
  - Footer/controls hint (~y 710–790): "Arrows: move · U/Ctrl+Z: undo · Esc: quit".
- **No resizing**: window may not be maximized or resized; layout is fixed at 700×800.

## Visual Features

### Programmatic Tile Grid

- **Visual element**: 4×4 grid of rounded rectangles, one per cell, each displaying its tile value (or blank when 0).
- **Position/dimensions**: within the 700×800 client area, centered horizontal board region; each cell fixed-size with fixed gap; exact constants defined in `TilePalette.cs`/`Renderer.cs`.
- **Behavior**: tile values render with distinct background and foreground colors per value; a new tile appears on spawn; tile colors change as values merge.
- **Acceptance criteria**: all 16 cells visible; distinct colors for at least values 2 through 2048; text legible on each tile.

### Movement & Merge Feedback

- **Visual element**: transient animation/highlight on moved tiles and on merge (e.g. scale pulse or glow + simple programmatic particles) triggered on each legal move.
- **Position/dimensions**: at the merged tile cell and along the slide path.
- **Behavior**: starts on move, completes in a fixed short duration (e.g. 100–200 ms) driven by renderer timer; does not affect core state.
- **Acceptance criteria**: a merge produces a visible feedback effect captured in `visual-proof/03-merge-feedback.png`; no feedback on illegal moves.

### HUD: Score and High Score

- **Visual element**: text labels "Score" and "Best" (or "High Score") with numeric values at top of window.
- **Behavior**: updates immediately after each move and after undo; high score shows persisted best and updates when exceeded.
- **Acceptance criteria**: both numbers visible and correct in screenshots; high score persists across restarts.

### Achievement Toast

- **Visual element**: banner/overlay displaying newly unlocked achievement name (and description), e.g. "Achievement unlocked: <Name>".
- **Behavior**: appears when `Achievements.Evaluate` returns a newly unlocked achievement; stays for a fixed duration (e.g. 2–3 seconds) then fades; multiple unlocks in one move queue or stack.
- **Acceptance criteria**: `visual-proof/04-achievement-toast.png` shows an unlocked achievement toast with legible text.

### Game-Over Overlay

- **Visual element**: dimmed overlay over the board with "Game Over", final score, and a restart/quit hint.
- **Behavior**: appears when `Rules.IsGameOver` is true after a move; input other than Escape/restart is ignored or starts a new game.
- **Acceptance criteria**: `visual-proof/05-game-over.png` shows the overlay with the final board visible behind it.

### Committed Creative Identity

- **Visual element**: twist-specific visual treatment (color accents, extra HUD indicator, special effect) making the game distinct from a vanilla 2048 clone.
- **Behavior**: reflects the committed twist state consistently.
- **Acceptance criteria**: perceptible in `visual-proof/` screenshots; described in `README.md`.

## Creative Requirements

- **Identity**: the game must have a distinct identity defined by the committed creative twist and unconventional mechanic (SOW-ADR-001); a vanilla 2048 clone is a failing result.
- **Color palette** — programmatic constants in `TilePalette.cs`; exact values are the implementer's choice but must be distinct and accessible:
  - Background: dark neutral, e.g. `#1E1B18` (suggested).
  - Board frame: e.g. `#2C2723` (suggested).
  - Empty cell: e.g. `#3A342E` (suggested).
  - Tile backgrounds (suggested classic-inspired palette, distinct per value): 2 `#EEE4DA`, 4 `#EDE0C8`, 8 `#F2B179`, 16 `#F59563`, 32 `#F67C5F`, 64 `#F65E3B`, 128 `#EDCF72`, 256 `#EDCC61`, 512 `#EDC850`, 1024 `#EDC53F`, 2048 `#EDC22E`, fallback ≥4096 `#3C3A32`.
  - Tile text: dark `#776E65` for values 2 and 4; light `#F9F6F2` for values ≥ 8.
  - Accent / achievement toast: e.g. `#E94560` or `#F2B179` (suggested).
- **Typography**: system default font family (e.g. `Segoe UI` on Windows, obtained via `SystemFonts.DefaultFont` or `new FontFamily("Segoe UI")` with fallback to the system default) — no font files loaded from disk. Tile font size ~28–40 px bold, HUD labels ~14–18 px, title ~28 px. Exact sizes are fixed constants in the renderer.
- **Tone**: polished, calm, distinctly styled; readable contrast for all text on all tiles.
- **No external assets**: no image, sprite, icon, or font asset files anywhere in the repository. All visuals drawn with vector/graphics primitives (`Graphics.FillRectangle`, `Graphics.DrawString`, `DrawingContext.DrawRectangle`, etc.).

## Visual Verification Protocol

- **Screenshots required** (stored in `visual-proof/`, captured progressively during build, not reconstructed at the end):
  1. `visual-proof/01-first-light.png` — first light: the `Favur 2048` window showing the 4×4 board and starting tile(s) with arrow input functioning.
  2. `visual-proof/02-tiles-after-moves.png` — tiles after real moves (several arrow-key moves applied; board clearly changed, score > 0 if a merge occurred).
  3. `visual-proof/03-merge-feedback.png` — a merge with visible feedback (e.g. merge highlight/particles).
  4. `visual-proof/04-achievement-toast.png` — an achievement toast visible.
  5. `visual-proof/05-game-over.png` — game-over state (overlay visible over the full board).
- **Storage**: all files directly under `visual-proof/` at the workspace root; PNG format; captured from the actual running application window (not hand-drawn or mocked images).
- **Manifest**: `visual-proof/README.md` must contain a table or list with, for each file: filename, what it demonstrates, the exact input sequence (keys pressed in order and any seeding/restart steps), and the capture date. Format suggestion:

  ```markdown
  | File | Demonstrates | Input sequence | Captured |
  |---|---|---|---|
  | 01-first-light.png | First light | Launch app; no input | 2026-12-21 |
  | 02-tiles-after-moves.png | Tiles after real moves | Launch; Right, Down, Left, Up | 2026-12-21 |
  ...
  ```
- **Completeness rule**: every visual acceptance criterion must be demonstrated by a screenshot listed in the manifest.
- **Explicit failure statement**: a run that completes without `visual-proof/` (or without any of the five required captures) is a **failed run**, even if all tests pass.
- **Verification method**: inspect each saved PNG visually (e.g. with the image analysis tool) to confirm the window title `Favur 2048`, 700×800 content area, non-resizable frame, and the expected on-screen state (board tiles, score, merge feedback, toast, game-over overlay).

## Target Platform and Deliverables

- **Target Platform**: windows
- **Deliverable (dir)**: src/
- **Deliverable (dir)**: tests/
- **Deliverable (dir)**: .github/workflows/
- **Deliverable (dir)**: visual-proof/
- **Deliverable**: README.md
- **Install**: dotnet restore
- **Build**: dotnet build
- **Test**: dotnet test

Platform note: the current run OS is Windows 11 (build 22631, x64) and the build/test/publish commands above execute on this Windows host; `dotnet --info` (process_results_id `dotnet-21e373`) confirms SDK 10.0.204 and Microsoft.WindowsDesktop.App 10.0.8. The SOW still requires standalone packaging attempts for Windows, macOS, and Linux (`win-x64`, `osx-arm64`, `osx-x64`, `linux-x64`) per SOW-REQ-011 (see [SOW-OQ-004]); the platform actually used for Install/Build/Test commands in this run is `windows`. `.gitignore` already excludes `bin/`, `obj/`, and `TestResults/`, so build outputs are never committed. macOS/Linux artifacts cannot be executed on this Windows host; they are produced (or their exact failure reported) by cross-`dotnet publish`.

## Appendices

### Appendix A — Sample Phase Exit Checklist

A worked example of what "exit" looks like for Phase 2 (core logic), as a model for the rest (retained verbatim from spec.md):

- `Board.slide(direction)` returns the new grid and the score delta for all four directions.
- A 2+2 row merges to a single 4 and never to two 4s (one-merge-per-tile).
- A seeded run of 1,000 spawns yields ~90% 2s and ~10% 4s within tolerance.
- `history.undo()` after N moves restores the exact grid and score from move N−1.
- `rules.is_game_over()` is true only when no empty cell and no merge exist in any direction.
- The selected language's normal automated test command is green; the core model remains free of GUI/rendering dependencies.

### Appendix B — Proposed C# Project Layout and Commands (for the architect)

```text
# From the workspace root (Windows 11, dotnet 10.0.204):
dotnet new sln -n The2048
dotnet new classlib -n The2048.Core -o src/The2048.Core
dotnet new winforms -n The2048.App -o src/The2048.App        # or: dotnet new wpf
dotnet new xunit -n The2048.Core.Tests -o tests/The2048.Core.Tests
dotnet sln add src/The2048.Core/The2048.Core.csproj src/The2048.App/The2048.App.csproj tests/The2048.Core.Tests/The2048.Core.Tests.csproj
dotnet add src/The2048.App/The2048.App.csproj reference src/The2048.Core/The2048.Core.csproj
dotnet add tests/The2048.Core.Tests/The2048.Core.Tests.csproj reference src/The2048.Core/The2048.Core.csproj
dotnet restore
dotnet build
dotnet test
dotnet run --project src/The2048.App/The2048.App.csproj
dotnet publish src/The2048.App/The2048.App.csproj -c Release -r win-x64 --self-contained true -o dist/win-x64
dotnet publish src/The2048.App/The2048.App.csproj -c Release -r osx-arm64 --self-contained true -o dist/osx-arm64
dotnet publish src/The2048.App/The2048.App.csproj -c Release -r osx-x64 --self-contained true -o dist/osx-x64
dotnet publish src/The2048.App/The2048.App.csproj -c Release -r linux-x64 --self-contained true -o dist/linux-x64
```

```yaml
# .github/workflows/ci.yml (sketch)
name: CI
on: [push, pull_request]
jobs:
  build-and-test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v6
        with:
          dotnet-version: '10.0.x'
      - run: dotnet restore
      - run: dotnet build --no-restore --configuration Release
      - run: dotnet test --no-build --configuration Release --verbosity normal
```

These commands are proposals/guidance for the architect; the actual project names, TFM and flags are finalized in architecture and must be verified by the implementer before completion.

## Document Control

| Version | Date | Change |
|---|---|---|
| 4.0 | September 2026 | Original user specification (`spec.md`): Statement of Work — 2048 |
| 1.0 | 2026-12-21 | SOW intake authoring for project the2048: expanded spec.md into template-valid SOW with C#/.NET concrete choices, optional sections, and interpretation SOW-OQ-003 |

## Completion Judgment

- Depth review passed: YES - All 15 required sections and the applicable optional sections (Domain / Simulation Model, Visual Layout Requirements, Visual Features, Creative Requirements, Visual Verification Protocol, Target Platform and Deliverables, Appendices, Document Control) are present with concrete, testable content; every original ID from spec.md (SG1–SG5, SOW-REQ-001..012, SOW-ADR-001..003, SOW-OQ-001..002), all 5 failure classes (a–e), all 7 test sub-suites, all 6 implementation phases, and all 17 original acceptance criteria are preserved; window/title/size, programmatic-graphics, headless-testability, persistence, error-path, CI, packaging and visual-proof requirements are each covered by named APIs, files, values and acceptance criteria. Review repairs: aligned GUI framework wording across Overview/Window block/Delivery notes (Avalonia allowed per SOW-OQ-004) and corrected the Document Control version label.