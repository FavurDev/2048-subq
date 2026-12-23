# the2048

A single-player, offline 2048 puzzle game for Windows, written in C# on .NET:
a GUI-free core library (`The2048.Core`) and a WinForms desktop application
(`The2048.App`).

## Overview

`the2048` is a single-player, offline 2048 desktop game. There is no network access,
no server, no telemetry and no external image, sprite, icon or font asset: every
graphic is drawn programmatically with GDI+.

The solution `The2048.sln` contains four projects:

| Path | Target framework | Responsibility |
|---|---|---|
| `src/The2048.Core` | `net10.0` | Headless game model: `Board`, `Rules`, `Score`, `History`, `Achievements`, `GameState` and the `ITwist` / `StreakFeverTwist` implementation. It has no WinForms or WPF references. |
| `src/The2048.App` | `net10.0-windows` | WinForms desktop application (`OutputType` `WinExe`) showing the `Favur 2048` window: input dispatch, GDI+ rendering, animation, HUD, game-over overlay and global UI-thread error handling (`GlobalExceptionHandler`). |
| `tests/The2048.Core.Tests` | `net10.0` | xUnit test project that references only `The2048.Core`. |
| `tests/The2048.App.Tests` | `net10.0-windows` | xUnit test project that references `The2048.App` and `The2048.Core`. Covers tile/toast WCAG contrast, toast/renderer layout, the animation data contract and renderer pixels, the global exception handler, and `GameWindow` wiring. |

The visual-proof captures and their manifest are in `visual-proof/`
(`01-first-light.png`, `02-tiles-after-moves.png`, `03-merge-feedback.png`,
`04-achievement-toast.png`, `05-game-over.png`, `README.md`).

## Target language, runtime and prerequisites

| Item | Value |
|---|---|
| Language / runtime | C# on .NET |
| Target frameworks | `net10.0` (`The2048.Core`, `The2048.Core.Tests`); `net10.0-windows` (`The2048.App`, `The2048.App.Tests`) |
| .NET SDK | `10.0.204` (verified installed; `dotnet --version` printed `10.0.204`). The CI workflow uses `10.0.x`. |
| Operating system | Windows 11 x64 (verification host). The GUI requires Windows (see the next section). |
| Runtime packages | None for `The2048.Core` and `The2048.App` (no `PackageReference`). |
| Test packages | `Microsoft.NET.Test.Sdk` 18.13.0, `xunit.v3.mtp-off` 4.0.4, `xunit.runner.visualstudio` 4.0.2, `coverlet.collector` 10.1.1 |
| Build defaults | `Directory.Build.props`: `Nullable=enable`, `ImplicitUsings=enable`, `LangVersion=latest`, `Deterministic=true`. `global.json` selects the `VSTest` test runner. |

Prerequisites: the .NET SDK (10.0.x; 10.0.204 was used here), a Windows desktop
session for the GUI, and Git if you want to clone the repository.

## Selected GUI/tooling approach

**WinForms** (`System.Windows.Forms`) with programmatic GDI+ rendering, per architecture
decision ADR-002.

- `src/The2048.App/The2048.App.csproj` sets `TargetFramework` to `net10.0-windows`,
  `UseWindowsForms` to `true`, `OutputType` to `WinExe` and `EnableWindowsTargeting`
  to `true`.
- `src/The2048.App/GameWindow.cs` creates the single window titled exactly
  `Favur 2048` with an exactly 700x800 client area, `FormBorderStyle.FixedSingle`,
  `MaximizeBox = false` and a `WM_WINDOWPOSCHANGING` guard that keeps the outer size
  fixed.
- `src/The2048.App/Renderer.cs` draws every frame with GDI+ primitives using the system
  default font family (no font file is loaded) and colors from `TilePalette.cs`. Its ten
  draw stages are background, HUD, board frame, empty cells, non-zero tiles, merge
  particles, score-delta pop, achievement toast, game-over overlay and footer. Feedback is
  a directional eased slide of each tile from its source cell to its destination cell
  (ease-out cubic), a merge pulse (scale 1.08 to 1.00 plus a fading accent outline), a
  spawn-in (scale 0.60 to 1.00) that starts after the slide, a score-delta `"+N"` pop in
  `TilePalette.AccentAlt` near the Score box that rises and fades over `ScorePopMs`, and
  particles that fade, drift outward and scale in count, ring radius and size with the
  merge value. The achievement toast is drawn below the board at `(110, 648, 480, 44)`
  (y 648..692, clear of the board `(110, 150, 480, 480)` and the footer `(30, 710, 640, 60)`)
  using `TilePalette.ToastBackground` (`#B3243C`). The nine public static readonly
  `Rectangle` geometry fields are `HudBounds`, `BoardBounds`, `GameOverOverlayBounds`,
  `ToastBounds`, `ToastTitleBounds`, `ToastDescriptionBounds`, `FooterBounds`,
  `ScoreBoxBounds` and `BestBoxBounds`.
- `src/The2048.App/AnimationState.cs` holds the feedback data contract: per-destination
  `TileMotion` records derived from the pre-move `Board.Grid` snapshot (destination, source,
  value, merged/spawned flags and the second merge source), eased progress properties
  (`EasedMoveProgress`, `EasedMergePulseProgress`, `EasedSpawnProgress`,
  `EasedScorePopProgress`), `ScoreDelta`, `Particle` values with alpha and drift velocity,
  and the achievement toast queue. `AnimationState` constants are `MoveAnimationMs = 120`,
  `MergePulseMs = 180`, `SpawnAnimationMs = 120`, `ScorePopMs = 400`,
  `ParticleLifetimeMs = 400`, `ToastDurationMs = 2500` and `ToastFadeMs = 300`; all
  interpolation uses `AnimationState.EaseOutCubic`. `src/The2048.App/InputHandler.cs` maps
  keys to commands.
- `src/The2048.App/TilePalette.cs` is the single source of colors: `TextInk` (`#241F1B`)
  for tile numerals 8..2048, `TextDark` (`#776E65`) for 2 and 4, `TextLight` (`#F9F6F2`)
  for fallback values and mirrored by `HudText` for HUD and toast text, and
  `ToastBackground` (`#B3243C`) for the achievement toast. `Accent` (`#E94560`) remains
  only for the merge outline and merge particles; `AccentAlt` (`#F2B179`) is the score-delta
  pop color. `ForTileText` reaches at least 3:1 WCAG contrast for every documented tile
  value 2..2048 and the toast reaches 6.03:1 with `HudText` (measured by
  `TilePaletteContrastTests`).

**Global UI-thread error handling:** `src/The2048.App/GlobalExceptionHandler.cs` installs
`Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException)`, subscribes
`Application.ThreadException` and `AppDomain.CurrentDomain.UnhandledException`, and reports
the first exception exactly once as `[error] Unexpected fatal error: <message>` on stderr
(stack trace only when `THE2048_DEBUG` equals exactly `"1"`) before requesting exit code
`2`. Because `ThreadExceptionDialog` is disabled, no modal WinForms dialog can appear, and
the process never keeps running after a UI-thread exception. `src/The2048.App/Program.cs`
installs the handler before creating the window; GUI initialization failures keep exit code
`1` with `[error] Failed to initialize the GUI: <message>`, while exceptions escaping
`Application.Run` are reported by the handler and exit with code `2`.

**Windows-only disclosure:** WinForms is a Windows-only UI framework. The WinForms GUI
**cannot run natively on macOS or Linux**. The Core library (`The2048.Core`) is
platform-neutral and targets `net10.0`, but the desktop application requires Windows.
The non-Windows publish attempts and their verbatim `NETSDK1082` failures are recorded in
the "Standalone packaging" section; no non-Windows artifact is runnable.

## Chosen creative twist

**Twist name:** Streak Fever (`streak-fever`)
**Committed implementation:** `StreakFeverTwist`, implementing `ITwist`, returned by `TwistFactory.CreateDefault()` in `src/The2048.Core/Twist.cs`
**Committed in:** Sprint 1 twist exploration spike (Sprint 1, Task 9)

### Identity statement

"Chase the streak, not just the tile: Favur 2048 rewards momentum. Every merge in a row heats
the board up and multiplies its score; one quiet move cools it down."

### How the mechanic works

- **Streak counter** (Progress, 0 to 3): the number of consecutive legal moves that each
  contained at least one merge. A fresh game, a new game, an undo and a reset all start it at 0.
- **Score multiplier** (Goal 3): a merging move's score contribution is multiplied by
  `1 + streak`, where `streak` is the value BEFORE the move:
  - 1st consecutive merging move: x1 (unchanged 2048 score)
  - 2nd consecutive merging move: x2
  - 3rd consecutive merging move: x3
  - 4th and every later consecutive merging move: x4 (cap)
- **Streak reset:** a legal move that contains no merge sets the streak back to 0. Undo, reset
  and new game also set it to 0.
- **Board and spawn are untouched:** the twist never changes the board, never changes the
  90% 2 / 10% 4 spawn distribution, never produces a special tile value, and never draws from
  the game's random source. Every tile on the board is still 2 or 4 when spawned, so no new
  tile colour is required.
- **HUD:** `TwistHudState(Id = "streak-fever", DisplayName = "Streak Fever",
  StatusText = "Streak {streak}/3, score x{multiplier}", Progress = streak, Goal = 3)`.

### Evaluation against the four constraints

| Constraint | Assessment |
|---|---|
| Preserves core rules 1-7 | Yes. Only `ITwist.ModifyScoreDelta` changes a value; the board, slide, merge, spawn, scoring floor, undo and game-over logic are unchanged. On a streak-0 board (a fresh game or after a reset) a move produces exactly the same grid and score as `NoTwist`. |
| Adds consistent tension | Yes. Chaining merges is rewarded up to x4, while any non-merging move, undo, reset or new game resets the streak, so the player must keep merges coming. |
| Exactly one unconventional mechanic | Yes. One mechanic (the Fever multiplier) implemented in two hooks: `ModifyScoreDelta` (applies the multiplier) and `OnAfterMove` (advances or clears the streak from the move's merge list). |
| Distinct identity | Yes. "Streak Fever" gives Favur 2048 its own identity: the goal is the streak, not only the biggest tile. |

### Rejected alternatives

- **Golden Tile** — every Nth spawned tile is golden and doubles that merge's score.
  *Rejected:* the board stores only integer cell values, so a golden tile's identity is lost
  after the first slide; keeping it would require re-implementing the slide inside the twist or
  introducing a special tile value (which would need a new Sprint 2 palette colour and would
  distort merge values). `HistorySnapshot` stores only `(board, score)`, so undo could not
  restore golden state consistently.
- **Corner Sanctuary** — a tile parked in a corner gains a bonus on merge and forfeits it when
  moved out.
  *Rejected:* it has the same per-tile identity problem as Golden Tile, its tension is weak and
  passive (a static bonus with no escalation), and it overlaps with the existing "Cornerstone"
  achievement (a tile of at least 64 in a corner), so it does not add a distinct identity.
- **Tidal Swap** — every K moves one deterministic row or column is rotated, seeded by the move
  count.
  *Rejected:* it mutates the board outside a slide, so the move's merge events no longer
  describe the board, merge opportunities appear or disappear without the player sliding, and
  "non-triggering board" becomes dependent on the move count. It changes a rule instead of
  adding a layer, putting the "preserves core rules" constraint at risk.

### SOW example erratum: `[2,4,2,0]` sliding right

The SOW (Testing Requirements, sub-suite 1) lists `[2,4,2,0]` sliding right as producing
`[0,0,4,4]`. That result is not derivable from the normative slide/merge rules: the row has no
equal adjacent pair, so sliding right compresses it to `[0,2,4,2]` with a score delta of 0.
The likely intended example is `[2,2,4,0]` sliding right, which does produce `[0,0,4,4]` with a
delta of 4. `BoardSlideTests` asserts both rule-consistent results, and `TwistTests` repeats
them with the twist active; this erratum is recorded here per decision DR-007 so it is not lost.

## Setup

Run from the repository root (`C:\Runs\actual-2048-subq` on the verification host):

```powershell
dotnet restore The2048.sln
```

**Host NuGet limitation (disclosed):** on the verification host, the user-level NuGet
configuration adds unreachable package sources (`nuget.maplarge.net`,
`teamcity.maplarge.com`). Running the plain command above without an override waited
past the 30 s harness limit and was terminated (`process_results_id: dotnet-48c4dc`,
exit code 15, stdout only `  Determining projects to restore...`). The identical command
was run with the process environment variable
`RestoreSources=https://api.nuget.org/v3/index.json` and succeeded; every
restore-dependent command in this README was run that way. No repository file was
changed for this workaround. On a host whose NuGet sources are reachable, no override
is needed.

Observed with `RestoreSources=https://api.nuget.org/v3/index.json` (exit code **0**,
`process_results_id: dotnet-d3a322`), complete stdout:

```text
  Determining projects to restore...
  Restored C:\Runs\actual-2048-subq\src\The2048.Core\The2048.Core.csproj (in 66 ms).
  Restored C:\Runs\actual-2048-subq\src\The2048.App\The2048.App.csproj (in 70 ms).
  Restored C:\Runs\actual-2048-subq	ests\The2048.Core.Tests\The2048.Core.Tests.csproj (in 152 ms).
  Restored C:\Runs\actual-2048-subq	ests\The2048.App.Tests\The2048.App.Tests.csproj (in 152 ms).
```

## Build and validation

Release build:

```powershell
dotnet build The2048.sln --configuration Release
```

Observed (exit code **0**, `process_results_id: dotnet-6dc9a4`), complete stdout:

```text
  Determining projects to restore...
  All projects are up-to-date for restore.
  The2048.Core -> C:\Runs\actual-2048-subq\src\The2048.Core\bin\Release\net10.0\The2048.Core.dll
  The2048.App -> C:\Runs\actual-2048-subq\src\The2048.App\bin\Release\net10.0-windows\The2048.App.dll
  The2048.App.Tests -> C:\Runs\actual-2048-subq	ests\The2048.App.Tests\bin\Release\net10.0-windows\The2048.App.Tests.dll
  The2048.Core.Tests -> C:\Runs\actual-2048-subq	ests\The2048.Core.Tests\bin\Release\net10.0\The2048.Core.Tests.dll

Build succeeded.
    0 Warning(s)
    0 Error(s)

Time Elapsed 00:00:01.05
```

Default (Debug) build:

```powershell
dotnet build
```

Observed (exit code **0**, `process_results_id: dotnet-c695e8`). The run compiles all
four projects, prints `Build succeeded.`, reports 23 warnings — 2 `NU1900` warnings from
this host's unreachable user-level NuGet feed (`The2048.Core.Tests.csproj` and
`The2048.App.Tests.csproj`) and 21 `xUnit2013` warnings in `The2048.App.Tests`
(`GameWindowTests.cs` ×2, `GlobalExceptionHandlerTests.cs` ×4, `AnimationStateTests.cs`
×15) — and 0 errors. The last lines of the output, verbatim:

```text
    23 Warning(s)
    0 Error(s)

Time Elapsed 00:00:03.21
```

## Test and coverage

Default-verbosity test run:

```powershell
dotnet test The2048.sln --configuration Release
```

The solution run executes both test assemblies: `The2048.Core.Tests` (287 tests, unchanged)
and `The2048.App.Tests` (87 tests), 374 tests in total.

Observed (exit code **0**, `process_results_id: dotnet-c6be16`), complete stdout:

```text
  Determining projects to restore...
  Restored C:\Runs\actual-2048-subq	ests\The2048.Core.Tests\The2048.Core.Tests.csproj (in 228 ms).
  Restored C:\Runs\actual-2048-subq	ests\The2048.App.Tests\The2048.App.Tests.csproj (in 228 ms).
  2 of 4 projects are up-to-date for restore.
  The2048.Core -> C:\Runs\actual-2048-subq\src\The2048.Core\bin\Release\net10.0\The2048.Core.dll
  The2048.App -> C:\Runs\actual-2048-subq\src\The2048.App\bin\Release\net10.0-windows\The2048.App.dll
  The2048.Core.Tests -> C:\Runs\actual-2048-subq	ests\The2048.Core.Tests\bin\Release\net10.0\The2048.Core.Tests.dll
Test run for C:\Runs\actual-2048-subq	ests\The2048.Core.Tests\bin\Release\net10.0\The2048.Core.Tests.dll (.NETCoreApp,Version=v10.0)
A total of 1 test files matched the specified pattern.
  The2048.App.Tests -> C:\Runs\actual-2048-subq	ests\The2048.App.Tests\bin\Release\net10.0-windows\The2048.App.Tests.dll
Test run for C:\Runs\actual-2048-subq	ests\The2048.App.Tests\bin\Release\net10.0-windows\The2048.App.Tests.dll (.NETCoreApp,Version=v10.0)
A total of 1 test files matched the specified pattern.

Passed!  - Failed:     0, Passed:   287, Skipped:     0, Total:   287, Duration: 130 ms - The2048.Core.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:    87, Skipped:     0, Total:    87, Duration: 176 ms - The2048.App.Tests.dll (net10.0)
```

Normal-verbosity test run:

```powershell
dotnet test The2048.sln --configuration Release --verbosity normal
```

Observed (exit code **0**, `process_results_id: dotnet-40e2e5`). The run prints one
`Passed ...` line per test for each of the two test assemblies; the verbatim summary
blocks are:

```text
Test Run Successful.
Total tests: 287
     Passed: 287
 Total time: 1.1947 Seconds
```

```text
Test Run Successful.
Total tests: 87
     Passed: 87
 Total time: 1.1556 Seconds
     5>Done Building Project "C:\Runs\actual-2048-subq	ests\The2048.App.Tests\The2048.App.Tests.csproj" (VSTest target(s)).
     1>Done Building Project "C:\Runs\actual-2048-subq\The2048.sln" (VSTest target(s)).

Build succeeded.
    0 Warning(s)
    0 Error(s)

Time Elapsed 00:00:02.70
```

**SDK 10.0.204 `--verbosity normal` logger finding (`RF-60e34b06e68e90467541`):** with
`--verbosity normal`, the SDK 10.0.204 VSTest console logger prints
`Test Run Successful.` / `Total tests: 287` / `Passed: 287` for `The2048.Core.Tests` and
`Test Run Successful.` / `Total tests: 87` / `Passed: 87` for `The2048.App.Tests` and
does **not** print the literal token `Failed: 0`. This is a logger formatting difference,
not a failure: the exit code is 0 and 374 of 374 tests passed. The default verbosity prints
the `Failed:     0` form shown above. Verification therefore always reads the exit code and
the counts, never the literal token alone.

Coverage run:

```powershell
dotnet test The2048.sln --collect "XPlat Code Coverage" --results-directory reports/coverage
```

Observed (exit code **0**, `process_results_id: dotnet-1b4a54`), complete stdout:

```text
  Determining projects to restore...
  All projects are up-to-date for restore.
  The2048.Core -> C:\Runs\actual-2048-subq\src\The2048.Core\bin\Debug\net10.0\The2048.Core.dll
  The2048.App -> C:\Runs\actual-2048-subq\src\The2048.App\bin\Debug\net10.0-windows\The2048.App.dll
  The2048.Core.Tests -> C:\Runs\actual-2048-subq	ests\The2048.Core.Tests\bin\Debug\net10.0\The2048.Core.Tests.dll
Test run for C:\Runs\actual-2048-subq	ests\The2048.Core.Tests\bin\Debug\net10.0\The2048.Core.Tests.dll (.NETCoreApp,Version=v10.0)
  The2048.App.Tests -> C:\Runs\actual-2048-subq	ests\The2048.App.Tests\bin\Debug\net10.0-windows\The2048.App.Tests.dll
Test run for C:\Runs\actual-2048-subq	ests\The2048.App.Tests\bin\Debug\net10.0-windows\The2048.App.Tests.dll (.NETCoreApp,Version=v10.0)
A total of 1 test files matched the specified pattern.
A total of 1 test files matched the specified pattern.

Passed!  - Failed:     0, Passed:   287, Skipped:     0, Total:   287, Duration: 147 ms - The2048.Core.Tests.dll (net10.0)

Passed!  - Failed:     0, Passed:    87, Skipped:     0, Total:    87, Duration: 241 ms - The2048.App.Tests.dll (net10.0)

Attachments:
  C:\Runs\actual-2048-subq\reports\coverage\981d35d3-bb67-4ac9-95e9-89900e36094a\coverage.cobertura.xml
  C:\Runs\actual-2048-subq\reports\coverage\dd134f70-da49-403e-a917-c46f95f2df14\coverage.cobertura.xml
```

The generated Cobertura report for `The2048.Core.Tests`,
`reports/coverage/981d35d3-bb67-4ac9-95e9-89900e36094a/coverage.cobertura.xml`, contains:

- Root `<coverage>`: `line-rate="1" branch-rate="1" lines-covered="795" lines-valid="795" branches-covered="209" branches-valid="209"`
- `<package name="The2048.Core" line-rate="1" branch-rate="1" complexity="301">`

So `The2048.Core` coverage is **100% line and 100% branch** (795/795 lines,
209/209 branches). The second report,
`reports/coverage/dd134f70-da49-403e-a917-c46f95f2df14/coverage.cobertura.xml`, is produced
by `The2048.App.Tests`: it measures `The2048.App` at `line-rate="0.8242"` and
`branch-rate="0.7613"` and also contains a partial `The2048.Core` subset
(`line-rate="0.6377"`, `branch-rate="0.6315"`) exercised by the App tests; no App coverage
target is declared. The Release CI coverage run (`dotnet-e65f5c`, Core report
`reports/coverage/13fcb650-224c-46f7-a36f-64194ddd5eba/coverage.cobertura.xml`) also
measured `line-rate="1" branch-rate="1"` (535/535 instrumented lines and 209/209
branches in Release codegen). `reports/` is gitignored (`.gitignore` line 24), so the
report directory path is generated fresh on each run.

**SOW-OQ-003 spawn-distribution tolerance (provisional assumption):** the SOW does not
fix an exact statistical tolerance for the 90% 2 / 10% 4 spawn distribution. The
provisional assumption used by the test suite is that a seeded sample of 1,000 spawns
contains **850–950 twos**, i.e. 90% ±5 percentage points. The exact assertion is in
`tests/The2048.Core.Tests/SpawnDistributionTests.cs`:
`SpawnSampleCount = 1000`, `MinTwos = 850`, `MaxTwos = 950`, and
`SeededThousandSpawns_ProduceOnly2And4_WithCountsInWindow` asserts
`"twos=" + count2 + " must be in [850, 950]"`. This is a provisional test assumption,
not a new product requirement; the production rule is the 90%/10% probability split.

## Run

Start the development application from the repository root:

```powershell
dotnet run --project src/The2048.App/The2048.App.csproj
```

Observed on the Windows 11 host in this remediation (`process_results_id: dotnet-7186c3`,
exit code **0**): the WinForms window `win_000026` opened with title `Favur 2048` and
client area `700x800` (`CaptureTool find`, `process_results_id: capturetool-a2f3ec`:
`FOUND hwnd=0x2A123CA title="Favur 2048" client=700x800 pid=154616 process=The2048.App visible=True`),
and the captures in `visual-proof/` showed the 4x4 board, HUD (`Score`, `Best`,
`Streak Fever` / `Streak 0/3, score x1`) and footer. Pressing `Escape` with
`window_control` closed the window; the process exited with code 0 and empty stdout/stderr.
A second launch with `THE2048_SEED=780` (`process_results_id: dotnet-ff377e`, window
`win_000027`) reproduced the full key-sequence run ending in game over and also exited
with code 0 and empty stdout/stderr after `window_control(action="press", key="Escape")`.

Run the published executable instead (after the win-x64 publish in "Standalone
packaging"):

```powershell
./dist/win-x64/The2048.App.exe
```

Observed (exit code **0**, `process_results_id: the2048app-90fc44`): window
`win_000015` opened with title `Favur 2048`, outer bounds `722x856` and client bounds
`700x800`; screenshot `obs_000046` (`tmp/task3/packaged-win-x64-launch.png`) showed the
full board and HUD. Pressing `Escape` closed the window and the process exited with code
0 and empty stdout/stderr.

Optional environment variables (read in `src/The2048.App/Program.cs`):

- `THE2048_SEED=<int>` — when it parses as an integer, the game uses
  `new SystemRandomSource(seed)` for a reproducible spawn sequence; an unset, empty,
  non-numeric or overflowing value falls back to the time-seeded default.
- `THE2048_DEBUG=1` — when the value is exactly `1` (ordinal, case-sensitive), the
  full exception text and stack trace are also written to stderr; otherwise only the
  one-line error message is written.

Both variables were exercised together with the command above using
`THE2048_SEED=93` and `THE2048_DEBUG=1` (`process_results_id: dotnet-6bcaa5`): window
`win_000016` opened (`obs_000047`, `tmp/task3/dotnet-run-seeded.png`), `Escape` closed
it, and the process exited with code 0 and empty stdout/stderr.

Process exit codes: `0` normal close, `1` GUI initialization failure
(`[error] Failed to initialize the GUI: <message>` on stderr), `2` unexpected fatal
error (`[error] Unexpected fatal error: <message>` on stderr), including exceptions
escaping the WinForms message loop (`Application.Run`), which are reported by the
installed `GlobalExceptionHandler`, show no modal dialog and end the process. The full
exception text and stack trace are written only when `THE2048_DEBUG` equals exactly
`"1"`. High scores persist in `%LOCALAPPDATA%	he2048\highscore.txt`.

## Controls

| Input | Action |
|---|---|
| `Left` / `Right` / `Up` / `Down` arrow keys | Move all tiles in that direction (one new tile spawns when the move changes the board). |
| `U` | Undo the last legal move. |
| `Ctrl+Z` | Undo the last legal move. |
| `R` | Restart the game, **only when the game-over overlay is shown**; ignored during normal play. |
| `Escape` | Quit the application (exit code 0). |

The footer inside the window reads
`Arrows: move · U/Ctrl+Z: undo · Esc: quit`.
The key mapping lives in `src/The2048.App/InputHandler.cs` (`InputHandler.Map`).
The window title is exactly `Favur 2048` and its client area is exactly 700x800 pixels
and non-resizable.

## Achievements

All 12 achievements are defined in `src/The2048.Core/Achievements.cs`
(`Achievements.BuildDefinitions`, lines 123-176). The table lists the exact name, the
exact description string and the unlock condition implemented by each predicate.

| # | Name | Description | Unlock condition |
|---|---|---|---|
| 1 | First Merge | Merge two tiles to create a 4. | Any cell on the board has value >= 4 (`HasTileAtLeast(board, 4)`). |
| 2 | Octet | Create an 8 tile. | Any cell on the board has value >= 8 (`HasTileAtLeast(board, 8)`). |
| 3 | Sweet Sixteen | Create a 16 tile. | Any cell on the board has value >= 16 (`HasTileAtLeast(board, 16)`). |
| 4 | Thirty-Two | Create a 32 tile. | Any cell on the board has value >= 32 (`HasTileAtLeast(board, 32)`). |
| 5 | Sixty-Four | Create a 64 tile. | Any cell on the board has value >= 64 (`HasTileAtLeast(board, 64)`). |
| 6 | Triple Digits | Reach a score of 100. | `score >= 100`. |
| 7 | Four Figures | Reach a score of 1000. | `score >= 1000`. |
| 8 | High Roller | Reach a score of 5000. | `score >= 5000`. |
| 9 | Marathon | Complete 100 moves. | `moveCount >= 100`. |
| 10 | Packed House | Fill every cell of the board. | No cell on the board is 0 (`HasNoEmptyCell(board)`). |
| 11 | Cornerstone | Park a 64 or higher tile in a corner. | Any of the four corner cells has value >= 64 (`HasCornerTileAtLeast(board, 64)`). |
| 12 | Twin Peaks | Have two tiles of 32 or higher on the board at once. | At least two cells have value >= 32 (`HasAtLeastTilesAtLeast(board, 32, 2)`). |

Achievements are evaluated after each legal move in definition order; newly unlocked
names are returned by `Achievements.Evaluate(board, score, moveCount)` and each toast is
queued for display by the application. Unlocked achievements are reset by a new game.

## CI

The GitHub Actions workflow is `.github/workflows/ci.yml`:

- **Triggers:** `push` and `pull_request`.
- **Job:** `build-and-test`, running on `windows-latest`
  (required because `The2048.App` targets `net10.0-windows` with WinForms).
- **Steps, in order:**
  1. `actions/checkout@v4`
  2. `actions/setup-dotnet@v6` with `dotnet-version: '10.0.x'`
  3. Restore:
     `dotnet restore The2048.sln`
  4. Release build:
     `dotnet build The2048.sln --no-restore --configuration Release`
  5. Release test with coverage and normal verbosity:
     `dotnet test The2048.sln --no-build --configuration Release --verbosity normal --collect "XPlat Code Coverage" --results-directory reports/coverage`
  6. Upload the coverage report with `actions/upload-artifact@v4`, guarded by
     `if: always()`, artifact name `coverage-report`, path
     `reports/coverage/**/coverage.cobertura.xml`.

No step sets `continue-on-error` or masks exit codes, so a build error or test failure
fails the workflow through the default exit-code behavior.

The workflow file is unchanged; its solution-wide commands now run both test assemblies
(`The2048.Core.Tests` and `The2048.App.Tests`) because `The2048.App.Tests` is joined to
`The2048.sln`. The local equivalents of the CI commands were executed in this workspace,
one at a time. The restore step is the one in "Setup" (`dotnet-d3a322`, exit 0). The
Release build step:

```powershell
dotnet build The2048.sln --no-restore --configuration Release
```

Observed (exit code **0**, `process_results_id: dotnet-a262eb`), complete stdout
(the `NU1900` warnings come from this host's unreachable user-level NuGet feed
`https://nuget.maplarge.net/v3/index.json` during the vulnerability-data lookup):

```text
C:\Runs\actual-2048-subq	ests\The2048.App.Tests\The2048.App.Tests.csproj : warning NU1900: Error occurred while getting package vulnerability data: Unable to load the service index for source https://nuget.maplarge.net/v3/index.json.
  The2048.Core -> C:\Runs\actual-2048-subq\src\The2048.Core\bin\Release\net10.0\The2048.Core.dll
  The2048.App -> C:\Runs\actual-2048-subq\src\The2048.App\bin\Release\net10.0-windows\The2048.App.dll
C:\Runs\actual-2048-subq	ests\The2048.Core.Tests\The2048.Core.Tests.csproj : warning NU1900: Error occurred while getting package vulnerability data: Unable to load the service index for source https://nuget.maplarge.net/v3/index.json.
  The2048.App.Tests -> C:\Runs\actual-2048-subq	ests\The2048.App.Tests\bin\Release\net10.0-windows\The2048.App.Tests.dll
  The2048.Core.Tests -> C:\Runs\actual-2048-subq	ests\The2048.Core.Tests\bin\Release\net10.0\The2048.Core.Tests.dll

Build succeeded.

C:\Runs\actual-2048-subq	ests\The2048.App.Tests\The2048.App.Tests.csproj : warning NU1900: Error occurred while getting package vulnerability data: Unable to load the service index for source https://nuget.maplarge.net/v3/index.json.
C:\Runs\actual-2048-subq	ests\The2048.Core.Tests\The2048.Core.Tests.csproj : warning NU1900: Error occurred while getting package vulnerability data: Unable to load the service index for source https://nuget.maplarge.net/v3/index.json.
    2 Warning(s)
    0 Error(s)

Time Elapsed 00:00:00.68
```

The Release test-with-coverage step:

```powershell
dotnet test The2048.sln --no-build --configuration Release --verbosity normal --collect "XPlat Code Coverage" --results-directory reports/coverage
```

Observed (exit code **0**, `process_results_id: dotnet-e65f5c`). The run prints one
`Passed ...` line per test for each of the two test assemblies; the verbatim summary
blocks and trailing output are:

```text
Test Run Successful.
Total tests: 287
     Passed: 287
 Total time: 1.6333 Seconds
```

```text
Test Run Successful.
Total tests: 87
     Passed: 87
 Total time: 1.6834 Seconds
     1>Done Building Project "C:\Runs\actual-2048-subq\The2048.sln" (VSTest target(s)).

Build succeeded.
    0 Warning(s)
    0 Error(s)

Time Elapsed 00:00:02.32

Attachments:
  C:\Runs\actual-2048-subq\reports\coverage\f1c70714-c7b7-41a5-a2a4-8dc2ef7ec1b7\coverage.cobertura.xml
  C:\Runs\actual-2048-subq\reports\coverage\13fcb650-224c-46f7-a36f-64194ddd5eba\coverage.cobertura.xml
```

**Limitation:** the remote GitHub Actions run cannot be observed from this workspace.
The workflow's YAML syntax was validated locally (it parses as valid YAML), and the
evidence for its build and test behavior is the local execution of the identical
commands above on Windows 11 x64 with .NET SDK 10.0.204. The `actions/upload-artifact@v4`
upload itself only runs on GitHub's infrastructure and was not executed locally.

## Standalone packaging

All four RID publish commands are run from the repository root. Each uses
`--self-contained true` and `-p:PublishSingleFile=true` and writes to `dist/<rid>/`.
On this verification host the process environment variable
`RestoreSources=https://api.nuget.org/v3/index.json` was set for the same reason as in
"Setup". The structured command runner passes `--self-contained` as a boolean switch
(equivalent to `--self-contained true`), so the executed argv is identical apart from
that flag spelling.

### win-x64

Command:

```powershell
dotnet publish src/The2048.App/The2048.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o dist/win-x64
```

Observed (exit code **0**, `process_results_id: dotnet-dcd45a`), complete stdout:

```text
  Determining projects to restore...
  Restored C:\Runs\actual-2048-subq\src\The2048.Core\The2048.Core.csproj (in 193 ms).
  Restored C:\Runs\actual-2048-subq\src\The2048.App\The2048.App.csproj (in 193 ms).
  The2048.Core -> C:\Runs\actual-2048-subq\src\The2048.Core\bin\Release\net10.0\The2048.Core.dll
  The2048.App -> C:\Runs\actual-2048-subq\src\The2048.App\bin\Release\net10.0-windows\win-x64\The2048.App.dll
  The2048.App -> C:\Runs\actual-2048-subq\dist\win-x64\
```

Artifact path: `dist/win-x64/The2048.App.exe` (116,007,981 bytes; `dist/win-x64/`
also contains `The2048.App.pdb` and `The2048.Core.pdb`). Launching that executable is
verified in "Run" (`the2048app-90fc44`, exit code 0).

### osx-arm64

Command:

```powershell
dotnet publish src/The2048.App/The2048.App.csproj -c Release -r osx-arm64 --self-contained true -p:PublishSingleFile=true -o dist/osx-arm64
```

Observed (exit code **1**, `process_results_id: dotnet-770b7f`), complete stdout:

```text
  Determining projects to restore...
  Restored C:\Runs\actual-2048-subq\src\The2048.App\The2048.App.csproj (in 189 ms).
  Restored C:\Runs\actual-2048-subq\src\The2048.Core\The2048.Core.csproj (in 189 ms).
C:\Program Files\dotnet\sdk\10.0.204\Sdks\Microsoft.NET.Sdk\targets\Microsoft.NET.Sdk.FrameworkReferenceResolution.targets(544,5): error NETSDK1082: There was no runtime pack for Microsoft.WindowsDesktop.App.WindowsForms available for the specified RuntimeIdentifier 'osx-arm64'. [C:\Runs\actual-2048-subq\src\The2048.App\The2048.App.csproj]
```

`dist/osx-arm64/` was not created because the SDK fails before emitting output.

### osx-x64

Command:

```powershell
dotnet publish src/The2048.App/The2048.App.csproj -c Release -r osx-x64 --self-contained true -p:PublishSingleFile=true -o dist/osx-x64
```

Observed (exit code **1**, `process_results_id: dotnet-e23b33`), complete stdout:

```text
  Determining projects to restore...
  Restored C:\Runs\actual-2048-subq\src\The2048.Core\The2048.Core.csproj (in 184 ms).
  Restored C:\Runs\actual-2048-subq\src\The2048.App\The2048.App.csproj (in 184 ms).
C:\Program Files\dotnet\sdk\10.0.204\Sdks\Microsoft.NET.Sdk\targets\Microsoft.NET.Sdk.FrameworkReferenceResolution.targets(544,5): error NETSDK1082: There was no runtime pack for Microsoft.WindowsDesktop.App.WindowsForms available for the specified RuntimeIdentifier 'osx-x64'. [C:\Runs\actual-2048-subq\src\The2048.App\The2048.App.csproj]
```

`dist/osx-x64/` was not created.

### linux-x64

Command:

```powershell
dotnet publish src/The2048.App/The2048.App.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -o dist/linux-x64
```

Observed (exit code **1**, `process_results_id: dotnet-d90b04`), complete stdout:

```text
  Determining projects to restore...
  Restored C:\Runs\actual-2048-subq\src\The2048.Core\The2048.Core.csproj (in 197 ms).
  Restored C:\Runs\actual-2048-subq\src\The2048.App\The2048.App.csproj (in 197 ms).
C:\Program Files\dotnet\sdk\10.0.204\Sdks\Microsoft.NET.Sdk\targets\Microsoft.NET.Sdk.FrameworkReferenceResolution.targets(544,5): error NETSDK1082: There was no runtime pack for Microsoft.WindowsDesktop.App.WindowsForms available for the specified RuntimeIdentifier 'linux-x64'. [C:\Runs\actual-2048-subq\src\The2048.App\The2048.App.csproj]
```

`dist/linux-x64/` was not created.

### Non-Windows artifacts are not runnable

The three non-Windows publishes (`osx-arm64`, `osx-x64`, `linux-x64`) all fail with
exit code 1 and `NETSDK1082: There was no runtime pack for
Microsoft.WindowsDesktop.App.WindowsForms available for the specified RuntimeIdentifier
'<rid>'`. No RID was skipped or silently dropped. Even if a non-Windows publish
succeeded, the resulting WinForms application would **not be runnable** on macOS or
Linux because WinForms is Windows-only (ADR-002, SOW-OQ-004). Only
`dist/win-x64/The2048.App.exe` is a runnable artifact, and it runs on Windows.
