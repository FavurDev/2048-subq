# Changelog

All notable changes to **the2048** are documented in this file. This changelog follows
[Keep a Changelog](https://keepachangelog.com/) conventions (sections: Added, Changed,
Deprecated, Removed, Fixed, Security, plus Known issues) and the project uses
[Semantic Versioning](https://semver.org/). Entries are grouped by development sprint;
no versioned release tag exists yet.

## [Unreleased]

## Sprint 1 — Phase 1 Sprint 1 (Headless Core Model, Deterministic Test Suite and Committed Twist) — 2026-12-22

Sprint 1 delivered Milestones 1 and 2 of Phase 1: the three-project .NET solution scaffold,
the GUI + packaging spike, the complete GUI-free `The2048.Core` game model, the seven
headless xUnit test sub-suites, and the committed creative twist behind `ITwist`.

### Added

- **Solution scaffold and build configuration**
  - `The2048.sln` at the workspace root, containing three projects:
    - `src/The2048.Core/The2048.Core.csproj` — class library targeting `net10.0` with zero
      `PackageReference`, zero `ProjectReference`, no `UseWindowsForms` and no `UseWPF`.
    - `src/The2048.App/The2048.App.csproj` — WinForms desktop application targeting
      `net10.0-windows`, `UseWindowsForms=true`, `OutputType=WinExe`, referencing only
      `The2048.Core` and no third-party packages.
    - `tests/The2048.Core.Tests/The2048.Core.Tests.csproj` — xUnit v3 test project targeting
      `net10.0`, referencing only `The2048.Core`, with the four test packages
      `xunit.v3.mtp-off` 4.0.4, `xunit.runner.visualstudio` 4.0.2, `Microsoft.NET.Test.Sdk`
      18.13.0 and `coverlet.collector` 10.1.1.
  - `global.json` pinning the VSTest runner (`{ "test": { "runner": "VSTest" } }`).
  - `Directory.Build.props` with `<Nullable>enable</Nullable>`,
    `<ImplicitUsings>enable</ImplicitUsings>`, `<LangVersion>latest</LangVersion>` and
    `<Deterministic>true</Deterministic>`.
  - `.gitignore` updated to ignore `dist/` and `reports/` while keeping `bin/`, `obj/` and
    `TestResults/`.

- **GUI + packaging spike (`The2048.App`)**
  - `src/The2048.App/Program.cs` entry point with the process-level exit-code contract:
    `0` on normal window close, `1` when GUI initialization fails (stderr:
    `[error] Failed to initialize the GUI: <message>`), and `2` on any other unexpected fatal
    error (stderr: `[error] Unexpected fatal error: <message>`). Stack traces are written to
    stderr only when the environment variable `THE2048_DEBUG` equals `"1"`.
  - `src/The2048.App/GameWindow.cs` spike window titled exactly `Favur 2048`, with a 700×800
    client area, `FormBorderStyle.FixedSingle`, `MaximizeBox = false` (non-maximizable),
    `AutoScaleMode.None` and a `WM_WINDOWPOSCHANGING` guard that keeps the outer size fixed.
    It paints a board frame, a sample tile and the title text programmatically with GDI+ (no
    asset files). Escape closes the window. This window is spike scaffolding (TD-001) and is
    replaced by the full application in Sprint 2.
  - `visual-proof/spike-gui.png` — a 700×800 client-area screenshot of the spike window
    (spike evidence only, not one of the five required visual-proof captures).
  - Self-contained single-file `win-x64` publish (`dotnet publish src/The2048.App/The2048.App.csproj
    -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o dist/win-x64`)
    exits 0, produces `dist/win-x64/The2048.App.exe` and launches the `Favur 2048` window.
  - A `linux-x64` publish attempt was executed and recorded verbatim: exit code 1 with
    `error NETSDK1082: There was no runtime pack for Microsoft.WindowsDesktop.App.WindowsForms
    available for the specified RuntimeIdentifier 'linux-x64'.` (WinForms is Windows-only).

- **Headless game model (`The2048.Core`)**
  - `Direction` enum (`Up`, `Down`, `Left`, `Right`).
  - `MoveResult` record with `ScoreDelta`, `BoardChanged`, `Merges`, `SpawnedTileInfo` and
    `SpawnedTile`, plus `TileSpawn` and `MergeEvent` record structs.
  - `IRandomSource` interface and `SystemRandomSource` (default and seeded constructors).
  - `Board` — validated 4×4 grid, pure `Slide(Direction)` (a tile merges at most once per
    move), deterministic `SpawnTile(IRandomSource, ...)` (90% 2 / 10% 4, empty cell chosen
    before the value roll), deep-copy `Grid`/`Snapshot()`/`Clone()`, `Clear()`, `IsEmpty()`,
    `HasEmptyCell()` and `PossibleMerges()`.
  - `Score` — current/high score with default path `%LOCALAPPDATA%\the2048\highscore.txt`,
    tolerant `LoadHighScore` (missing, empty, whitespace, non-numeric, negative, decimal or
    overflow content → 0 with a warning, never throws), atomic temp-file-and-rename
    `SaveHighScore` (no `.tmp` left behind; failure logs `[warning] high score save failed:
    <message>` without throwing), `TryUpdateHighScore`, `ResetCurrent`, `RestoreCurrent`,
    and injected `TextWriter` diagnostics.
  - `History` — unbounded undo backed by deep-copied `HistorySnapshot(board, score)` entries;
    `Push`, `Undo` (returns `null` when empty), `Clear`, `Count`.
  - `Achievements` — `AchievementDefinition` and 12 baseline definitions (First Merge, Octet,
    Sweet Sixteen, Thirty-Two, Sixty-Four, Triple Digits, Four Figures, High Roller, Marathon,
    Packed House, Cornerstone, Twin Peaks), with report-once `Evaluate`, `IsUnlocked` and
    `Reset`.
  - `Rules` — stateless `IsLegalMove`, `IsGameOver`, `HasEmptyCell` and `HasPossibleMerge`
    over `int[,]` and `Board`, with argument validation and no mutation of the input board.
  - `ITwist` extension point — `ITwist`, `TwistContext`, `TwistHudState`, `NoTwist` (with
    `Id = "none"`), and `TwistFactory.CreateDefault()`.
  - `GameState` — orchestration of the move pipeline (game-over guard, pure slide, no-op
    early return, history push, board apply, twist score hook, score add, spawn with twist
    value hook, move count, twist post-move hook, achievements evaluation, high-score update,
    game-over check), plus `StartNewGame`, `Undo`, `PersistHighScore` and the `InitialTileCount = 2`
    starting tiles.
  - `TwistTests`/`Twist.cs` include the committed creative twist **Streak Fever**
    (`StreakFeverTwist`, `Id = "streak-fever"`):
    - Consecutive merging moves build a streak capped at 3.
    - Score multiplier is `1 + min(streak, 3)` — up to **x4** on the fourth and later
      consecutive merging moves (the streak value is read before the move: 1st merge x1,
      2nd x2, 3rd x3, 4th+ x4).
    - The streak resets to 0 on a non-merging move, undo, reset or new game.
    - HUD text: `Streak {streak}/3, score x{multiplier}` (`TwistHudState` with `Progress`
      = streak, `Goal` = 3).
    - The twist changes only the score delta through `ITwist`; it does not alter the board,
      the spawn distribution or the random source.

- **Headless test suites (`tests/The2048.Core.Tests`)**
  - `BoardSlideTests` (84 tests), `SpawnDistributionTests` (21 tests), `ScorePersistenceTests`
    (40 tests), `HistoryUndoTests` (14 tests), `GameOverTests` (62 tests), `AchievementsTests`
    (31 tests) and `TwistTests` (30 tests), plus `BoardInternalApiTests` (4 tests) and
    `ScaffoldSmokeTests` (1 test): **287 tests, 287 passed, 0 failures**.
  - Measured coverage of `The2048.Core` from the cobertura report generated by
    `dotnet test The2048.sln --collect "XPlat Code Coverage" --results-directory reports/coverage`:
    **100% line coverage (795/795 lines)** and **100% branch coverage (209/209 branches)**
    across all 17 classes in the `The2048.Core` package, with no `[ExcludeFromCodeCoverage]`
    attribute in `src/The2048.Core`.
  - Shared test helpers: `GridAssert`, `TestBoards`, `ScriptedRandomSource` and
    `TempHighScoreFile`.

- **README twist draft**
  - `README.md` "Chosen creative twist" section documenting Streak Fever, its evaluation
    against the four SOW constraints (preserves core rules 1–7, adds consistent tension,
    exactly one unconventional mechanic, distinct identity), the three rejected alternatives
    —
    - **Golden Tile** (every Nth spawned tile is golden and doubles that merge's score;
      rejected because per-tile identity is lost after the first slide and cannot be
      represented in `HistorySnapshot`),
    - **Corner Sanctuary** (a tile parked in a corner gains a bonus on merge;
      rejected because of the same per-tile identity problem, weak/passive tension, and
      overlap with the existing "Cornerstone" achievement),
    - **Tidal Swap** (every K moves a deterministic row/column rotates; rejected because it
      mutates the board outside a slide, breaks merge-event correspondence and risks the
      "preserves core rules" constraint),
    — and the `[2,4,2,0]` SOW erratum (sliding `[2,4,2,0]` right yields `[0,2,4,2]` with
    delta 0; the likely intended example is `[2,2,4,0]` right → `[0,0,4,4]` with delta 4).

### Changed

- Repository started from an empty greenfield state (only `.gitignore`, `sow.md` and
  `spec.md`) and now contains the complete Sprint 1 headless foundation described above.
- `.gitignore`: `dist/` and `reports/` added so generated publish output and coverage reports
  stay untracked.
- **Known deviation recorded in the Sprint 1 review**: release build emits 20 warnings, all in
  test files (12 xUnit2013, 2 xUnit2009, 6 CS8629), and 0 errors; these are carried as
  non-blocking technical debt.

### Known issues

- **Test summary wording on SDK 10.0.204**: `dotnet test The2048.sln --configuration Release
  --verbosity normal` exits 0 and prints `Test Run Successful.` / `Total tests: 287` /
  `Passed: 287`, without the literal `Failed: 0` token. The default verbosity command
  (`dotnet test The2048.sln --configuration Release`) prints `Failed: 0, Passed: 287,
  Skipped: 0, Total: 287`. Recorded in the Sprint 1 review as LOW finding
  RF-60e34b06e68e90467541; product behavior is unaffected.
- **Windows-only packaging**: WinForms targets Windows only, so publishing for a non-Windows
  RID fails. The `linux-x64` publish attempt exited 1 with `NETSDK1082` ("There was no runtime
  pack for Microsoft.WindowsDesktop.App.WindowsForms available for the specified
  RuntimeIdentifier 'linux-x64'.") and the exact outcome is retained in the Sprint 1 review.
- **GUI scope**: the application is currently the Task 2 spike window only (fixed 700×800
  non-resizable `Favur 2048` drawing programmatically). The full playable GUI, the five
  required `visual-proof/` captures with manifest, the GitHub Actions CI workflow and
  packaging matrix, and the final twelve-section README are planned for Sprint 2 and Sprint 3
  (Milestones 3 and 4). No CI workflow exists yet.
- **GUI failure paths source-verified only**: the exit code 1 (`Failed to initialize the GUI`)
  and exit code 2 (`Unexpected fatal error`) paths, and the `THE2048_DEBUG=1` stack-trace
  control, were verified by source inspection in the Sprint 1 review; they were not forceable
  on the healthy Windows desktop.
- **Potential integer overflow** in `Board.Slide` (when doubling a 2^30 tile),
  `Score.Add` and `StreakFeverTwist.ModifyScoreDelta` for extreme values — carried as
  non-blocking LOW findings.
- **Test file sizes and analyzer warnings**: several test files exceed the ~500-line
  modularity guideline (BoardSlideTests 954, SpawnDistributionTests 963, ScorePersistenceTests
  708, GameOverTests 974, AchievementsTests 917, HistoryUndoTests 684, TwistTests 1217 lines),
  and a clean Release rebuild reports 20 analyzer/compiler warnings in test files (0 errors).
- **Sprint 1 review verdict**: APPROVE (Sprint 1 review,
  `registry://sprints/phase-1-sprint-1-review.md`), with 102 of 104 frozen sprint criteria
  `met` and 2 (`QAC-1.1000003`, `QAC-1.4`) `not_met` solely for the missing literal
  `Failed: 0` token at `--verbosity normal`; the deviation was accepted because the suite
  exits 0 with 287/287 passing and self-terminates.
