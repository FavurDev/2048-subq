# The2048 — Visual Proof

Captured 2026-12-23 (UTC) from the running `Favur 2048` WinForms window on the real Windows desktop,
after the round-2 repair that changed `Renderer` fonts to device pixels and made `GameWindow` repaint on
the animating-to-rest tick. All five PNGs below were recaptured from the patched application.

## Environment

- **Host**: Windows 11 (OS build 22631), x64, 150% monitor scale (144 DPI), elevated user `Administrator`
- **Toolchain**: .NET SDK `10.0.204`, .NET runtime `10.0.8`
- **Working directory**: `C:/Runs/actual-2048-subq`
- **Window**: exactly one application window titled `Favur 2048`, owned by `The2048.App.exe`, client area
  `700x800` physical pixels, outer bounds `722x856`, `resizable: false`.
  `window_management(action="get_info")` on launch `win_000012` reported outer bounds `722x856` / client `700x800`;
  a `window_management(action="maximize")` request returned success while the bounds stayed `722x856` / client `700x800`
  (the `WM_WINDOWPOSCHANGING` guard held). The host also had an unrelated `python` process with a visible window
  titled `Favur 2048` (client `1050x1200`); `CaptureTool` was restricted to windows owned by `The2048.App` so it
  can never target that unrelated window.
- **Launch command (exact argv)**: `dotnet` with positional `run`, option `--project src/The2048.App/The2048.App.csproj`,
  environment variable `THE2048_SEED=<seed>` passed through the structured `environment` parameter:
  `[{"name":"THE2048_SEED","value":"93"}]` or `"780"`.
- **Capture methods**:
  - `01-first-light.png`, `02-tiles-after-moves.png` and `05-game-over.png` were captured with
    `window_observe(action="screenshot", coordinate_space="client", output_path="visual-proof/<name>.png")`
    (`capture_method: hwnd_printwindow`) of the real running window.
  - `03-merge-feedback.png` was captured by the throwaway, uncommitted helper `tmp/sprint3_task7/CaptureTool`
    using `PrintWindow(..., PW_RENDERFULLCONTENT)` 123 ms after sending `Down` with Windows `SendInput`.
  - `04-achievement-toast.png` is a byte copy of `tmp/sprint3_task7/round2/timeline2/timeline-first.png`,
    captured by the same helper 289 ms after sending the 4th `Left`.
  - No image was cropped, resized, annotated, composited, re-encoded or hand-drawn.
- **AD-9 pre-validation (CaptureTool vs `window_observe`)**:
  On the stable initial state of `win_000009` (seed 93), `window_observe` wrote
  `tmp/sprint3_task7/ad9/observe-first-light.png` (`obs_000036`) and CaptureTool wrote
  `tmp/sprint3_task7/ad9/capture-first-light.png`. Command and output verbatim:

  ```
  dotnet run --project tmp/sprint3_task7/CaptureTool/CaptureTool.csproj -- capture tmp/sprint3_task7/ad9/capture-first-light.png
  ```
  (`process_results_id: dotnet-42ed7c`, exit code 0):
  ```
  CAPTURED path=tmp/sprint3_task7/ad9/capture-first-light.png | width=700 | height=800 | sha256=0f3a0e135fabf4230de08516e226349bf3811d762660895615eea55c4802de43 | elapsedMs=29
  ```

  ```
  dotnet run --project tmp/sprint3_task7/CaptureTool/CaptureTool.csproj -- compare tmp/sprint3_task7/ad9/observe-first-light.png tmp/sprint3_task7/ad9/capture-first-light.png
  ```
  (`process_results_id: dotnet-7a63e3`, exit code 0):
  ```
  DIFF 0
  ```
  The CaptureTool `find` command also reported exactly one app window (`process_results_id: dotnet-854901`):
  ```
  FOUND hwnd=0x1850ED6 title="Favur 2048" client=700x800 pid=49612 process=The2048.App visible=True
  WINDOW_COUNT 1
  ```
- **Deterministic oracle**: throwaway, uncommitted helper under `tmp/sprint3_task7/Oracle/` replayed the same
  `The2048.Core.GameState` with the same seed and key tokens (prediction only, never treated as evidence).
  It refused `Score.DefaultHighScorePath` and used only `tmp/sprint3_task7/oracle-highscore.txt`
  (content `340`, SHA-256 `9644294ac4ffb3091eef01219b3fe4fe467f05890cc56af961dce68fddbb7704`).
  Fresh transcripts for the exact sequences cited below are `tmp/sprint3_task7/oracle-merge-seq.txt`
  (keys `Right Left Left Left Down`), `tmp/sprint3_task7/oracle-undo-seq.txt`
  (keys `Right Left Left Left Down U Down Ctrl+Z`) and `tmp/sprint3_task7/oracle-seed780.txt`.
- **Helper note**: during the first send attempt, an unrelated foreground-stealing window caused a
  `sendseq` run to deliver only its first key; the throwaway `CaptureTool` was then changed to re-activate the
  `The2048.App` window immediately before every key. No product issue was involved, and all evidence below
  was captured after that change.

## Captures

| File | Demonstrates | Input sequence | Captured |
| --- | --- | --- | --- |
| `01-first-light.png` | First light of launch `win_000009` (`obs_000035`): 4x4 board with the 2 starting tiles, both value `2` (board `0,0,0,0/2,0,0,0/0,0,0,0/2,0,0,0`); HUD title `Favur 2048`, `Score` 0, `Best` 340, `Streak Fever` / `Streak 0/3, score x1`; footer `Arrows: move · U/Ctrl+Z: undo · Esc: quit`; no toast and no game-over overlay. Matches Oracle seed 93 `START`. Tile pixel `(115,330)` = `#FFEEE4DA`. 9,859 bytes, SHA-256 `af90e7ca74d58209df087b06b94ba209b036bca8e50596bbda5d4bb6a30eb0e8`. | Launch with `THE2048_SEED=93`; no keys sent. | 2026-12-23 (00:38:45 UTC) |
| `02-tiles-after-moves.png` | Settled state after three legal moves on launch `win_000009` (`obs_000040`): board `2,0,0,0/2,0,0,2/2,0,0,0/2,0,0,0` (5 tiles), `Score` 0, `Best` 340, `Streak 0/3, score x1`, no toast, no overlay. Matches Oracle seed 93 `STEP 3` (`moves=3`, `spawn=1,3=2`). Captured after the 700 ms settle wait; tile pixel `(115,330)` = `#FFEEE4DA` (full-size settled tile, not mid-animation). 11,057 bytes, SHA-256 `e5bc584565b1ce2d94645020e812446cf052da6f4cf926151872c732634a3237`. | Launch with `THE2048_SEED=93`; in this launch also `U` (empty-history undo), `Ctrl+Z` (empty-history undo) and `Left` (illegal at start) were sent first (all no-ops, see below), then `Right`, `Left`, `Left`; waited 700 ms after the last key. | 2026-12-23 (00:46:27 UTC) |
| `03-merge-feedback.png` | Merge feedback during the merge on move 5 (`dotnet-546543`): board `0,0,0,0/2,0,0,2/4,0,0,0/4,2,0,0`, `Score` 12, `Best` 340, `Streak 2/3, score x3`. The merged tile at row 4, column 1 shows value `4` with the accent pulse outline and an 8-point particle burst around it. No toast, no game-over overlay. Matches Oracle seed 93 `STEP 5` (`merges=3,0=4`, `spawn=1,3=2`). 22,786 bytes, SHA-256 `376aa4032370afaca59c43627caa20f2999c7422eea218df3d75c1b1c8da3a00`. | Launch with `THE2048_SEED=93`; keys `Right` (move 1), `Left` (move 2), `Left` (move 3), `Left` (move 4, first merge, unlocks `First Merge`), `Down` (move 5, merge at row 4 column 1; captured 123 ms after this key). | 2026-12-23 (00:47:13 UTC) |
| `04-achievement-toast.png` | Full-opacity achievement toast (`pixel(575,188) = #FFE94560`) on launch `win_000009` (`dotnet-0571d2`): board `2,0,0,0/4,0,0,0/2,0,0,0/2,2,0,0`, `Score` 4, `Best` 340, `Streak 1/3, score x2`. Both toast lines are complete and unclipped: title `Achievement unlocked: First Merge` and description `Merge two tiles to create a 4.` (final period present). `CaptureTool bannerbounds` (`dotnet-b03c1c`) reports the title at `minX=124 maxX=358 minY=155 maxY=167` inside the title band `151..169`, and the description at `minX=125 maxX=278 minY=174 maxY=184` inside the description band `170..193`; the banner is `(110, 150, 480, 44)`. Captured 289 ms after the 4th `Left`. Matches Oracle seed 93 `STEP 4` (`merges=1,0=4`, `spawn=3,1=2`, `unlocked=First Merge`). The banner overlays the top edge of the board by design. 22,605 bytes, SHA-256 `7cb15966b5c09bf053e7800c9ff43b1f0c57afeb0d6e91449eeda25af98dd477`. | Launch with `THE2048_SEED=93`; keys `Right` (move 1), `Left` (move 2), `Left` (move 3), `Left` (move 4, unlocks `First Merge`; captured 289 ms after this key). | 2026-12-23 (00:46:56 UTC) |
| `05-game-over.png` | Game over on launch `win_000011` (`obs_000041`, process `dotnet-bbb0aa`): dim overlay over the still-visible board `2,8,4,2/4,2,8,4/2,8,2,8/4,2,4,2` with `Game Over`, `Final score: 116`, `Press R to restart · Esc to quit`; HUD `Score` 116, `Best` 340, `Streak 3/3, score x4`, footer still visible; no toast. Matches Oracle seed 780 `STEP 29` (`moves=28`, `gameOver=True`, `score=116`, `best=340`). 18,343 bytes, SHA-256 `29ad879a8af83401009e8bd171f1dc9b96385228f915eca28334660ad919b6e6`. | Launch with `THE2048_SEED=780`; keys from launch in order: `Left Left Down Down R Up Down Down Down Up Down Down Down Down Up Down Down Down Down Up Down Down Up Down Left Down Down Left Left` (28 legal moves; `R` was ignored during play by both the oracle prediction and the observed board). Captured after a 12 s wait for the achievement toast queue to drain. | 2026-12-23 (00:50:06 UTC) |

## Full key sequences from launch

1. `01-first-light.png` — launch with `THE2048_SEED=93`; no keys.
2. `02-tiles-after-moves.png` — launch with `THE2048_SEED=93`; `U`, `Ctrl+Z`, `Left` (illegal), `Right`, `Left`, `Left`; settle ≥ 600 ms (700 ms wait was issued) then capture.
3. `03-merge-feedback.png` — launch with `THE2048_SEED=93`; `Right`, `Left`, `Left`, `Left`, `Down` (captured 123 ms after `Down`).
4. `04-achievement-toast.png` — launch with `THE2048_SEED=93`; `Right`, `Left`, `Left`, `Left` (captured 289 ms after the 4th key).
5. `05-game-over.png` — launch with `THE2048_SEED=780`; `Left`, `Left`, `Down`, `Down`, `R` (ignored during play), `Up`, `Down`, `Down`, `Down`, `Up`, `Down`, `Down`, `Down`, `Down`, `Up`, `Down`, `Down`, `Down`, `Down`, `Up`, `Down`, `Down`, `Up`, `Down`, `Left`, `Down`, `Down`, `Left`, `Left`.
6. Toast-timing run (`dotnet-0571d2`, seed 93) — launch with `THE2048_SEED=93`; `Right`, `Left`, `Left`, then `CaptureTool timeline` sent the 4th `Left` and captured at the four measured delays below.
7. Undo run (`dotnet-71fb53`, seed 93) — launch with `THE2048_SEED=93`; `Right`, `Left`, `Left`, `Left`, then `CaptureTool undodemo` sent `Down`, `U`, `Down`, `Ctrl+Z`, `Escape`.

## Illegal move and empty-history undo (no change, no feedback)

On launch `win_000009` at the starting board, each command sent one key, waited 60 ms and captured with
CaptureTool; each capture was then compared against `visual-proof/01-first-light.png`.

- Empty-history `U` (`process_results_id: dotnet-de224c`, exit code 0):
  ```
  SENT U | sentUtc=2026-12-23T00:42:04.9287310Z | delayMs=60 | elapsedBeforeCaptureMs=92 | elapsedTotalMs=122 | capturedUtc=2026-12-23T00:42:05.0510919Z | path=tmp/sprint3_task7/round2/empty-U.png | width=700 | height=800 | sha256=0f3a0e135fabf4230de08516e226349bf3811d762660895615eea55c4802de43
  ```
  `compare visual-proof/01-first-light.png tmp/sprint3_task7/round2/empty-U.png` → `DIFF 0` (`process_results_id: dotnet-345e5d`, exit code 0).
- Empty-history `Ctrl+Z` (`process_results_id: dotnet-e0082f`, exit code 0):
  ```
  SENT Ctrl+Z | sentUtc=2026-12-23T00:42:15.4947475Z | delayMs=60 | elapsedBeforeCaptureMs=139 | elapsedTotalMs=172 | capturedUtc=2026-12-23T00:42:15.6672447Z | path=tmp/sprint3_task7/round2/empty-CtrlZ.png | width=700 | height=800 | sha256=0f3a0e135fabf4230de08516e226349bf3811d762660895615eea55c4802de43
  ```
  `compare visual-proof/01-first-light.png tmp/sprint3_task7/round2/empty-CtrlZ.png` → `DIFF 0` (`process_results_id: dotnet-708c52`, exit code 0).
- Illegal `Left` at the starting board (`process_results_id: dotnet-61191a`, exit code 0):
  ```
  SENT Left | sentUtc=2026-12-23T00:42:33.8839863Z | delayMs=60 | elapsedBeforeCaptureMs=92 | elapsedTotalMs=133 | capturedUtc=2026-12-23T00:42:34.0171815Z | path=tmp/sprint3_task7/round2/illegal-Left.png | width=700 | height=800 | sha256=0f3a0e135fabf4230de08516e226349bf3811d762660895615eea55c4802de43
  ```
  `compare visual-proof/01-first-light.png tmp/sprint3_task7/round2/illegal-Left.png` → `DIFF 0` (`process_results_id: dotnet-559d01`, exit code 0).

No board change and no animation/feedback were observed in any of the three captures.

## Live toast timing (QAC-3.24)

Command (one process; sends the unlocking 4th `Left` and captures at 250, 2000, 2650 and 3300 ms):

```
dotnet run --project tmp/sprint3_task7/CaptureTool/CaptureTool.csproj -- timeline tmp/sprint3_task7/round2/timeline2 Left 250
```

Captured stdout verbatim (`process_results_id: dotnet-0571d2`, exit code 0):

```
SENT Left | sentUtc=2026-12-23T00:46:56.3027906Z
CAPTURE label=first | targetElapsedMs=250 | elapsedMs=289 | utc=2026-12-23T00:46:56.5920180Z | path=C:\Runs\actual-2048-subq\tmp\sprint3_task7\round2\timeline2\timeline-first.png | width=700 | height=800 | pixel575_188=#FFE94560 | sha256=7cb15966b5c09bf053e7800c9ff43b1f0c57afeb0d6e91449eeda25af98dd477
CAPTURE label=at-2000 | targetElapsedMs=2000 | elapsedMs=2032 | utc=2026-12-23T00:46:58.3354688Z | path=C:\Runs\actual-2048-subq\tmp\sprint3_task7\round2\timeline2\timeline-at-2000.png | width=700 | height=800 | pixel575_188=#FFE94560 | sha256=6b9830169ebad9d6112dd9da284efc1b8dfc63277c51197273b638b18d53999f
CAPTURE label=at-2650 | targetElapsedMs=2650 | elapsedMs=2682 | utc=2026-12-23T00:46:58.9853592Z | path=C:\Runs\actual-2048-subq\tmp\sprint3_task7\round2\timeline2\timeline-at-2650.png | width=700 | height=800 | pixel575_188=#FFA13E4B | sha256=eda4be84d862a053f8f11fda81b0b162fe9e1a27921e0a4f18c5afd45540d6b9
CAPTURE label=at-3300 | targetElapsedMs=3300 | elapsedMs=3332 | utc=2026-12-23T00:46:59.6350652Z | path=C:\Runs\actual-2048-subq\tmp\sprint3_task7\round2\timeline2\timeline-at-3300.png | width=700 | height=800 | pixel575_188=#FF3A342E | sha256=0defc2fe827c4cf2067c99734ec319a2b1c5af7092e69ff99b7f129faa64ad59
```

Interpretation:

- At `elapsedMs=289` and `elapsedMs=2032`, pixel (575,188) is the full-opacity toast accent `#FFE94560`.
- At `elapsedMs=2682`, pixel (575,188) is `#FFA13E4B`, a partially faded banner.
- At `elapsedMs=3332`, pixel (575,188) is exactly `#FF3A342E` (the empty-cell color): the toast is
  completely gone. The `HandleTimerTick` fix (`wasAnimating || _animation.IsAnimating`) repaints on the
  tick that ends the animation, so no residual toast frame remains.
- `analyze_image` on `04-achievement-toast.png` (= `timeline-first.png`) reads the complete title
  `Achievement unlocked: First Merge` and description `Merge two tiles to create a 4.` with no clipping.

## Live undo after scoring moves (QAC-3.23)

The fresh launch sequence was `Right Left Left Left Down U Down Ctrl+Z` on seed 93 (`win_000010`,
process `dotnet-bb129c`). Command:

```
dotnet run --project tmp/sprint3_task7/CaptureTool/CaptureTool.csproj -- undodemo tmp/sprint3_task7/round2/undo escape
```

Captured stdout verbatim (`process_results_id: dotnet-71fb53`, exit code 0):

```
STEP token=Down | label=down-before-U | sentUtc=2026-12-23T00:48:33.1467361Z | elapsedMs=406 | utc=2026-12-23T00:48:33.5529010Z | path=tmp/sprint3_task7/round2/undo\down-before-U.png | width=700 | height=800 | pixel575_188=#FF3A342E | sha256=5f96809a530493ec9d5e88e080c7da15a6b07737606b8f563fd2050cc4b8bde6
STEP token=U | label=after-U | sentUtc=2026-12-23T00:48:33.5616105Z | elapsedMs=390 | utc=2026-12-23T00:48:33.9518404Z | path=tmp/sprint3_task7/round2/undo\after-U.png | width=700 | height=800 | pixel575_188=#FF3A342E | sha256=d4aef81cd4f8f0b76c43a10941c3f5e89f76f5e92c31e1b2dd280122cb5647d0
STEP token=Down | label=down-before-CtrlZ | sentUtc=2026-12-23T00:48:33.9559882Z | elapsedMs=510 | utc=2026-12-23T00:48:34.4664840Z | path=tmp/sprint3_task7/round2/undo\down-before-CtrlZ.png | width=700 | height=800 | pixel575_188=#FF3A342E | sha256=1b318d2663fea436b9ae7bd7ad29dbfafffbf662a6fce0eed3fb08963f5eca45
STEP token=Ctrl+Z | label=after-CtrlZ | sentUtc=2026-12-23T00:48:34.4703310Z | elapsedMs=664 | utc=2026-12-23T00:48:35.1344956Z | path=tmp/sprint3_task7/round2/undo\after-CtrlZ.png | width=700 | height=800 | pixel575_188=#FF3A342E | sha256=d4aef81cd4f8f0b76c43a10941c3f5e89f76f5e92c31e1b2dd280122cb5647d0
SENT Escape | sentUtc=2026-12-23T00:48:35.1379749Z
```

Observed states (`analyze_image` on each retained PNG):

- `down-before-U.png` (`Down`, move 5): board `0,0,0,0/2,0,0,2/4,0,0,0/4,2,0,0`, `Score` 12, `Best` 340,
  `Streak 2/3, score x3`. Matches `tmp/sprint3_task7/oracle-undo-seq.txt` `STEP 5`.
- `after-U.png` (`U`, step 6): board `2,0,0,0/4,0,0,0/2,0,0,0/2,2,0,0`, `Score` 4, `Best` 340,
  `Streak 0/3, score x1`. Matches `oracle-undo-seq.txt` `STEP 6`.
- `down-before-CtrlZ.png` (`Down`, step 7): board `2,0,0,0/2,0,0,0/4,0,0,0/4,2,0,0`, `Score` 8,
  `Best` 340, `Streak 1/3, score x2`. Matches `oracle-undo-seq.txt` `STEP 7`.
- `after-CtrlZ.png` (real `Ctrl+Z` with Ctrl held, step 8): board `2,0,0,0/4,0,0,0/2,0,0,0/2,2,0,0`,
  `Score` 4, `Best` 340, `Streak 0/3, score x1`. Matches `oracle-undo-seq.txt` `STEP 8`.
  `after-U.png` and `after-CtrlZ.png` are byte-identical (SHA-256 `d4aef81c...`), confirming both restored the
  same non-empty board and non-zero score while `Best` stayed 340.
- After the `Escape` key, the launch process `dotnet-bb129c` exited with code 0 (stdout and stderr empty).

## Game over, restart and quit (QAC-3.25)

Launch `win_000011` with `THE2048_SEED=780` and the 29-token sequence above reached the oracle's game-over
state (`STEP 29`: board `2,8,4,2/4,2,8,4/2,8,2,8/4,2,4,2`, `score=116`, `best=340`, `moves=28`,
`gameOver=True`). `05-game-over.png` (`obs_000041`) shows the three overlay lines over the still-visible board:
`Game Over`, `Final score: 116`, `Press R to restart · Esc to quit`.

- **Arrow keys ignored at game over**: `Left Right Up Down` were sent (`dotnet-7a0bc9`), then
  `window_observe` wrote `tmp/sprint3_task7/round2/gameover-after-arrows.png` (`obs_000042`).
  `compare visual-proof/05-game-over.png tmp/sprint3_task7/round2/gameover-after-arrows.png` → `DIFF 0`
  (`process_results_id: dotnet-b46c36`, exit code 0).
- **R restarts at game over**: `sendkeycapture R 300 tmp/sprint3_task7/round2/after-restart.png`
  (`process_results_id: dotnet-162eb6`, exit code 0):
  ```
  SENT R | sentUtc=2026-12-23T00:50:51.1106954Z | delayMs=300 | elapsedBeforeCaptureMs=373 | elapsedTotalMs=409 | capturedUtc=2026-12-23T00:50:51.5205298Z | path=tmp/sprint3_task7/round2/after-restart.png | width=700 | height=800 | sha256=a57b09c0cfefe30acbde676ed935296f74c47c71a1d41ab4be80f7352bd1f7fb
  ```
  `analyze_image` on `after-restart.png` reports the overlay gone, a fresh board with exactly two `2` tiles
  (`0,0,0,0/0,0,0,0/0,0,2,0/2,0,0,0`), `Score` 0 and `Best` 340 preserved.
- **Escape exits 0**: `window_control(action="press", key="Escape")` closed `win_000011`; the launch process
  `dotnet-bbb0aa` exited with code 0 (stdout/stderr empty).
- **R ignored during normal play**: on relaunch `win_000012` (seed 93), `R` was sent and captured to
  `tmp/sprint3_task7/round2/relaunch-after-R.png` (`dotnet-cc540a`); comparing it with the launch's start
  capture `tmp/sprint3_task7/round2/relaunch-start.png` gave `DIFF 0` (`process_results_id: dotnet-0a1b9a`,
  exit code 0). The window was then closed with Escape and launch `dotnet-c19b30` exited with code 0.

## High-score persistence

- **Before this repair round** (`CaptureTool env`, `process_results_id: dotnet-45a7f1`, 2026-12-23T00:38:19Z):
  ```
  HIGHSCORE_PATH=C:\Users\Administrator\AppData\Local\the2048\highscore.txt
  HIGHSCORE_EXISTS=True
  HIGHSCORE_CONTENT_RAW=[340]
  HIGHSCORE_LENGTH=3
  HIGHSCORE_LASTWRITE_UTC=2026-12-22T23:49:55.1229644Z
  HIGHSCORE_SHA256=9644294ac4ffb3091eef01219b3fe4fe467f05890cc56af961dce68fddbb7704
  HSDIR_FILE name=highscore.txt | length=3 | modifiedUtc=2026-12-22T23:49:55.1229644Z
  TMP_FILES=none
  ```
- **Relaunch shows the persisted Best**: launch `win_000012` with seed 93 displayed `Best` 340 on its start
  capture (`obs_000043`, `tmp/sprint3_task7/round2/relaunch-start.png`); `analyze_image` reports `Score` 0,
  `Best` 340, board `0,0,0,0/2,0,0,0/0,0,0,0/2,0,0,0`. `window_management(action="get_info")` reported the
  single window `Favur 2048`, outer `722x856`, client `700x800`.
- **After all four launches exited** (`CaptureTool env`, `process_results_id: dotnet-334415`,
  2026-12-23T00:52:47Z):
  ```
  HIGHSCORE_PATH=C:\Users\Administrator\AppData\Local\the2048\highscore.txt
  HIGHSCORE_EXISTS=True
  HIGHSCORE_CONTENT_RAW=[340]
  HIGHSCORE_LENGTH=3
  HIGHSCORE_LASTWRITE_UTC=2026-12-23T00:52:39.0119069Z
  HIGHSCORE_SHA256=9644294ac4ffb3091eef01219b3fe4fe467f05890cc56af961dce68fddbb7704
  HSDIR_FILE name=highscore.txt | length=3 | modifiedUtc=2026-12-23T00:52:39.0119069Z
  TMP_FILES=none
  ```
  The file holds `340` with no `.tmp` file present. (The last-write time advanced because the final launch
  persisted the unchanged best on exit.) The folder contains only `highscore.txt`.

## Build, tests and source changes

- `dotnet build The2048.sln --configuration Release` (`process_results_id: dotnet-532b06`, exit code 0):
  `Build succeeded.` / `0 Warning(s)` / `0 Error(s)`.
- `dotnet test The2048.sln --configuration Release` (`process_results_id: dotnet-fabf83`, exit code 0):
  `Passed!  - Failed:     0, Passed:   287, Skipped:     0, Total:   287, Duration: 195 ms - The2048.Core.Tests.dll (net10.0)`.
- **Product source changes in this repair**:
  - `src/The2048.App/Renderer.cs`: added private `CreateFont(FontFamily family, float sizeInPixels, FontStyle style)`
    returning `new Font(family, sizeInPixels, style, GraphicsUnit.Pixel)` and replaced all 10 `new Font(...)`
    constructions (HUD title, twist name, twist status, stat label, stat value, tile value, toast title,
    toast description, game-over title, final score, game-over hint, footer). Added an XML remark that all
    font sizes are device pixels (ADR-009).
  - `src/The2048.App/GameWindow.cs` `HandleTimerTick`: captures `bool wasAnimating = _animation.IsAnimating;`
    before `_animation.Update(elapsedMs);` and calls `Invalidate()` when `wasAnimating || _animation.IsAnimating`,
    so the tick that ends the last animation repaints the final frame. Updated the XML doc accordingly.
- **Final toast layout constants** (unchanged from before the fix; the pixel-unit change alone made the text
  fit): `ToastX = 110`, `ToastY = 150`, `ToastWidth = 480`, `ToastHeight = 44`, `ToastTextX = 122`,
  `ToastTitleY = 151`, `ToastDescriptionY = 170`, `ToastTextWidth = 456`, `ToastLineHeight = 18`,
  `ToastTitleFontSize = 14.0f`, `ToastDescriptionFontSize = 12.0f`. `bannerbounds` (`dotnet-b03c1c`) on the
  new `04` reports title `minX=124 maxX=358 minY=155 maxY=167` and description `minX=125 maxX=278 minY=174
  maxY=184`, both inside their bands and with no pixel on the bottom edge of either layout rectangle.

## Measured timings and limitations

- Toast capture/timing: see the verbatim `timeline2` stdout above. `AnimationState` constants are
  `ToastDurationMs = 2500` and `ToastFadeMs = 300` (`src/The2048.App/AnimationState.cs:48,51`).
  Full opacity at 289 ms and 2032 ms (`#FFE94560`), fading at 2682 ms (`#FFA13E4B`), and completely cleared
  at 3332 ms (`#FF3A342E`).
- Merge feedback (`03`): `CaptureTool sendkeycapture Down 60 visual-proof/03-merge-feedback.png`
  (`process_results_id: dotnet-546543`, exit code 0) captured 123 ms after the key:
  ```
  SENT Down | sentUtc=2026-12-23T00:47:13.0178078Z | delayMs=60 | elapsedBeforeCaptureMs=123 | elapsedTotalMs=161 | capturedUtc=2026-12-23T00:47:13.1793647Z | path=visual-proof/03-merge-feedback.png | width=700 | height=800 | sha256=376aa4032370afaca59c43627caa20f2999c7422eea218df3d75c1b1c8da3a00
  ```
  `AnimationState` constants are `MoveAnimationMs = 120`, `MergePulseMs = 180`, `ParticleLifetimeMs = 400`.
- `not covered by the Core test suite`: `AnimationState` lives only in `src/The2048.App/AnimationState.cs`;
  `tests/The2048.Core.Tests/The2048.Core.Tests.csproj` references only `The2048.Core`, so it cannot exercise
  `ToastDurationMs`, `ToastFadeMs` or the repaint-on-rest change. The App toast timing and repaint are verified
  by the live sampling above, not by unit tests.
- **Game-over overlay** is drawn with a translucent `TilePalette.OverlayDim` fill, so the still-visible board
  remains readable beneath the overlay text by design; `analyze_image` reports the three overlay lines with no
  clipping or box overflow.
- **Earlier repair-round helper process `dotnet-5ad687`**: its stdout was printed and it was then terminated by
  the harness at the 120 s runtime limit (`MAX_RUNTIME_EXCEEDED`, `process_killed: true`,
  `termination_outcome: killed_by_harness`, recorded `exit_code` 0); its launch process `dotnet-6d5dd0` exited
  with code 0. It is superseded by the fresh undo run `dotnet-71fb53` above.
- **Multiple launches**: launch `win_000009` (`dotnet-7d679d`) produced 01, 02, 03, 04 and the toast timeline,
  and exited 0 on Escape; launch `win_000010` (`dotnet-bb129c`) produced the undo demo and exited 0 on Escape;
  launch `win_000011` (`dotnet-bbb0aa`) produced 05, the game-over checks and the restart capture, and exited 0
  on Escape; launch `win_000012` (`dotnet-c19b30`) confirmed the relaunched `Best` 340, confirmed `R` is ignored
  during play, held its 700x800 client area under a maximize request, and exited 0 on Escape. All four launch
  processes exited with code 0 and empty stdout/stderr.
- **HUD values**: `Score` updated live across the runs (`0` → `4` → `12` → `116`). `Best` displayed the
  persisted high score `340` throughout; no run in this round exceeded 340, so the live Best-increment
  display was not re-observed here (the Core score/high-score tests cover the update logic).
- **Not modified**: `visual-proof/spike-gui.png` is untouched (7,637 bytes, mtime 2026-12-22T00:47:24Z),
  nothing under `tests/` was modified, and nothing was committed (assignment policy `no_commit`).