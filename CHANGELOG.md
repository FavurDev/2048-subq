# Changelog

All notable changes to **the2048** are documented in this file. This changelog follows
[Keep a Changelog](https://keepachangelog.com/) conventions (sections: Added, Changed,
Deprecated, Removed, Fixed, Security, plus Known issues) and the project uses
[Semantic Versioning](https://semver.org/). Entries are grouped by development sprint;
no versioned release tag exists yet.

## [Unreleased]

## Sprint 3 — Phase 1 Sprint 3 (Desktop GUI, Visual Proof, CI, Packaging and Documentation) — 2026-12-23

Sprint 3 completed Phase 1 by delivering the remaining Milestone 3 WinForms GUI work (the
`src/The2048.App` rendering stack, the production `GameWindow` and `Program`, live GUI
verification, and the five `visual-proof/` captures plus manifest) and Milestone 4 (the
GitHub Actions CI workflow, the four-RID publish matrix with the packaged `win-x64` launch,
the twelve-section `README.md`, and the final verification pass). Sprint 2 delivered no tasks;
its remaining Milestone 3 work was folded into Sprint 3 as Tasks 5–7, so no Sprint 2 section
appears in this changelog.

### Added

- **WinForms rendering stack (`src/The2048.App`)**
  - `src/The2048.App/TilePalette.cs` — the single source of the programmatic color palette as
    ARGB constants: `Background` `#1E1B18`, `BoardFrame` `#2C2723`, `EmptyCell` `#3A342E`,
    tile backgrounds `Tile2` `#EEE4DA`, `Tile4` `#EDE0C8`, `Tile8` `#F2B179`,
    `Tile16` `#F59563`, `Tile32` `#F67C5F`, `Tile64` `#F65E3B`, `Tile128` `#EDCF72`,
    `Tile256` `#EDCC61`, `Tile512` `#EDC850`, `Tile1024` `#EDC53F`, `Tile2048` `#EDC22E`,
    `TileFallback` `#3C3A32`, `TextDark` `#776E65`, `TextLight` `#F9F6F2`,
    `Accent` `#E94560`, `AccentAlt` `#F2B179`, `HudText` `#F9F6F2`, and `OverlayDim`
    `#B0000000` (alpha `0xB0`). `ForTile(int)` returns the 11 documented tile colors and the
    `#3C3A32` fallback for 0, negative, above 2048 or any unlisted value; `ForTileText(int)`
    returns `TextDark` for 2 and 4 and `TextLight` for 8 and above and unknown values. Both are
    total and never throw.
  - `src/The2048.App/AnimationState.cs` — render-only animation state with constants
    `MoveAnimationMs = 120`, `MergePulseMs = 180`, `ParticleLifetimeMs = 400`,
    `ToastDurationMs = 2500` and `ToastFadeMs = 300`; `BeginMove(MoveResult)` records the merge
    events and generates deterministic particles (8 per merge at fixed angles, radii and accent
    colors — no `Random`, `DateTime` or `Guid`); `EnqueueToast`/`Update` drain toasts in a FIFO
    queue one at a time at full opacity for `ToastDurationMs` then fade over `ToastFadeMs`;
    `Clear()` resets everything. Negative or NaN elapsed time is treated as 0. It never calls a
    Core mutator.
  - `src/The2048.App/InputHandler.cs` — stateless key mapper: arrow keys → `Move` with the
    matching `Direction`, `U` and `Ctrl+Z` → `Undo`, `R` → `Restart`, `Escape` → `Quit`,
    anything else → `None` (`InputCommandKind` / `InputCommand`).
  - `src/The2048.App/Renderer.cs` — nine-stage GDI+ renderer in fixed order: (1) background,
    (2) HUD at `(30, 24, 640, 110)` (title `Favur 2048`, `Score`, `Best`, Streak Fever name
    and status), (3) board frame at `(110, 150, 480, 480)` with 5 px padding, (4) 16 empty
    cells of 110×110 with 10 px gaps, (5) non-zero tiles with value text (34 px up to 64,
    30 px up to 512, 26 px up to 2048, 22 px above 2048) and move/merge transform, (6) merge
    particles, (7) achievement toast at `(110, 150, 480, 44)`, (8) game-over overlay at
    `(110, 150, 480, 480)` over the still-visible board (`Game Over`, `Final score: <n>`,
    `Press R to restart · Esc to quit`), (9) footer at `(30, 710, 640, 60)`
    (`Arrows: move · U/Ctrl+Z: undo · Esc: quit`). The font family comes only from
    `SystemFonts.DefaultFont.FontFamily`; no image, bitmap or font file is loaded, and the
    renderer never mutates game or animation state.

- **Production window and composition root (`src/The2048.App`)**
  - `src/The2048.App/GameWindow.cs` replaces the Sprint 1 spike: window title exactly
    `Favur 2048`, 700×800 `ClientSize`, `FormBorderStyle.FixedSingle`, `MaximizeBox = false`,
    `AutoScaleMode = None`, `DoubleBuffered = true`, `KeyPreview = true`, `StartPosition =
    CenterScreen`, and the `WM_WINDOWPOSCHANGING` (0x0046) size lock; a 16 ms
    `System.Windows.Forms.Timer` and a `Stopwatch` drive `AnimationState`; `OnKeyDown` maps keys
    via `InputHandler` and applies `GameState.Move`, `Undo` or `StartNewGame` (restart only at
    game over); `OnPaint` delegates to `Renderer.Render`; `OnFormClosing` calls
    `GameState.PersistHighScore()`.
  - `src/The2048.App/Program.cs` is the production composition root: reads `THE2048_SEED`
    (valid `int` → seeded `SystemRandomSource`, otherwise time-seeded) and `THE2048_DEBUG`
    (stack traces only when exactly `"1"`), composes `GameState`, `Renderer`, `AnimationState`,
    `InputHandler` and `GameWindow`, calls `ApplicationConfiguration.Initialize()` and
    `Application.Run(window)`. Exit code `0` on normal close; exit code `1` on GUI
    initialization failure with stderr `[error] Failed to initialize the GUI: <message>`; exit
    code `2` on any other unhandled fatal error with stderr
    `[error] Unexpected fatal error: <message>`.

- **Visual proof (`visual-proof/`)**
  - Five 700×800 captures from the real running `Favur 2048` window: `01-first-light.png`,
    `02-tiles-after-moves.png`, `03-merge-feedback.png`, `04-achievement-toast.png` and
    `05-game-over.png`.
  - `visual-proof/README.md` (284 lines) — the manifest recording, for each capture, the file
    name, what it demonstrates, the exact input sequence (keys, seed/restart steps) and the
    capture date, plus the environment, launch commands, toast-timing and undo/illegal-move
    measurements, and the high-score persistence checks.

- **GitHub Actions CI (`.github/workflows/ci.yml`)**
  - Triggered on `push` and `pull_request`; one `build-and-test` job on `windows-latest` with
    steps: `actions/checkout@v4`; `actions/setup-dotnet@v6` with `dotnet-version: '10.0.x'`;
    `dotnet restore The2048.sln`; `dotnet build The2048.sln --no-restore --configuration
    Release`; `dotnet test The2048.sln --no-build --configuration Release --verbosity normal
    --collect "XPlat Code Coverage" --results-directory reports/coverage`; and
    `actions/upload-artifact@v4` with `if: always()` uploading
    `reports/coverage/**/coverage.cobertura.xml`. No step uses `continue-on-error` or
    suppresses exit codes.

- **Standalone packaging matrix**
  - `win-x64` publish
    (`dotnet publish src/The2048.App/The2048.App.csproj -c Release -r win-x64 --self-contained
    true -p:PublishSingleFile=true -o dist/win-x64`) exits 0 and produces
    `dist/win-x64/The2048.App.exe` (116,007,981 bytes), which launches the `Favur 2048` window.
  - `osx-arm64`, `osx-x64` and `linux-x64` publishes were each executed and each exited 1 with
    verbatim `error NETSDK1082: There was no runtime pack for
    Microsoft.WindowsDesktop.App.WindowsForms available for the specified RuntimeIdentifier
    '<rid>'.` (`'osx-arm64'`, `'osx-x64'`, `'linux-x64'`). WinForms is Windows-only (ADR-002,
    SOW-OQ-004); non-Windows artifacts are not runnable.

- **Complete `README.md`**
  - The twelve-section `README.md` (570 lines): overview; target language/runtime/prerequisites
    (.NET SDK 10.0.204, Windows 11 x64); WinForms GUI approach with the Windows-only
    disclosure; the retained Streak Fever twist section with its four-constraint table,
    rejected alternatives and `[2,4,2,0]` erratum; setup; build/validation; test and
    coverage (both observed SDK 10.0.204 summaries, finding `RF-60e34b06e68e90467541`, and
    the SOW-OQ-003 tolerance assumption of 850–950 twos per 1,000 seeded spawns / 90% ±5
    percentage points); run; controls; the 12 achievements; CI; and standalone packaging for
    all four RIDs.

- **Verification**
  - `dotnet build The2048.sln --configuration Release` exits 0 with `0 Error(s)`.
  - `dotnet test The2048.sln --configuration Release` exits 0 with `Failed: 0`,
    `Passed: 287`, `Skipped: 0`, `Total: 287` (287/287 tests passing).
  - `dotnet test The2048.sln --collect "XPlat Code Coverage" --results-directory
    reports/coverage` exits 0; the cobertura report shows `The2048.Core` at 100% line and
    100% branch coverage (Debug: 795/795 lines, 209/209 branches, 17 classes; Release:
    535/535 lines, 209/209 branches).

### Changed

- `src/The2048.App/GameWindow.cs` and `src/The2048.App/Program.cs` replaced the Sprint 1
  spike window (TD-001 resolved): the app is now the full playable game with the same window
  contract (title `Favur 2048`, 700×800 non-resizable client area) and the same exit-code
  and stderr-prefix contract.
- `Renderer` now creates every font through a private `CreateFont` helper using
  `GraphicsUnit.Pixel`, matching the fixed device-pixel layout constants.
- `GameWindow.HandleTimerTick` now invalidates when `wasAnimating || _animation.IsAnimating`
  so the tick that ends the last animation repaints the final frame.
- The merged-tile animation scale was corrected to 1.08 → 1.00.
- `README.md` grew from the 76-line twist draft to the complete twelve-section document;
  `.github/workflows/ci.yml` was added.
- `dist/` and `reports/` remain git-ignored (already present since Sprint 1) and cover the
  generated publish and coverage outputs.

### Fixed

- Renderer fonts now use `GraphicsUnit.Pixel`, fixing the 150% DPI toast and HUD text
  clipping (`RF-ef8d4bdff4cfdc2484b2`, `RF-47796a5b13f9859dd8c7`).
- `GameWindow.HandleTimerTick` repaints on the animating-to-rest tick (`wasAnimating ||
  _animation.IsAnimating`), so the final animation frame is cleared (`RF-8e550963374e1bed0fb4`).
- Merged-tile animation scale corrected to 1.08 → 1.00 (`RF-b008682bc9479b00c69c`).

### Known issues

- **Non-blocking LOW technical debt**: TD-015 and TD-018..TD-028 in
  `registry://technical-debt.md` remain open, including: `Renderer.cs` is 654 lines (above the
  ~500-line guideline, TD-018); `AnimationState.ActiveMerges`/`Particles` expose live
  `List<T>` instances typed as `IReadOnlyList<T>` (TD-019); an exception escaping
  `Application.Run` after the message loop starts is reported with the GUI-init prefix and
  exit code 1 instead of the fatal prefix and exit code 2 (TD-020); `visual-proof/README.md`
  wording issues (TD-021, TD-022); the live HUD `Best` increment was not re-observed in the
  final round because the persisted `Best` (340) exceeded the maximum observed score (116)
  (TD-023); `registry://docs/phase-1-architecture.md` still describes the pre-fix
  `Timer.Tick` repaint condition (TD-024); README wording/traceability items (TD-025..TD-028);
  and the retained twist-draft formatting/terminology items (TD-015 lineage).
- **Remote CI run not observable**: the GitHub-hosted Actions run cannot be observed from
  this workspace (FM-013, ADR-008); the workflow is validated by YAML parsing plus local
  execution of the identical commands.
- **Windows-only packaging**: WinForms targets Windows only (ADR-002), so `osx-arm64`,
  `osx-x64` and `linux-x64` publishes fail with `NETSDK1082` and their artifacts are not
  runnable.
- **Restore feed override on this host**: the host `NuGet.Config` points at unreachable
  internal feeds, so restore-dependent commands were run with
  `RestoreSources=https://api.nuget.org/v3/index.json` (documented in `README.md`).
- **No automated coverage for the WinForms app**: `tests/The2048.Core.Tests` references only
  `The2048.Core`, so `Renderer`, `AnimationState`, `GameWindow` and `Program` are verified by
  live launches, visual-proof inspection and code review; exit-code paths 1 and 2 remain
  source-verified only.
- **Test summary wording on SDK 10.0.204**: default verbosity prints
  `Passed!  - Failed:     0, Passed:   287, Skipped:     0, Total:   287`, while
  `--verbosity normal` prints `Test Run Successful.` / `Total tests: 287` /
  `Passed: 287` without the literal `Failed: 0` (`RF-60e34b06e68e90467541`).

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
