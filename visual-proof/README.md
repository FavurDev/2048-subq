# The2048 — Visual Proof

Captured 2026-12-23 (UTC) from the running `Favur 2048` WinForms window on the real Windows desktop,
from the post-remediation build: the achievement toast is drawn below the board at `(110, 648, 480, 44)`
(y 648..692), and tile numerals for 8..2048 use `TilePalette.TextInk` (`#241F1B`). All five PNGs below
were recaptured from this build.

## Environment

- **Host**: Windows 11 (OS build 22631), x64, 150% monitor scale (144 DPI), elevated user `Administrator`
- **Toolchain**: .NET SDK `10.0.204`, .NET runtime `10.0.8`
- **Working directory**: `C:/Runs/actual-2048-subq`
- **Window**: exactly one application window titled `Favur 2048`, owned by `The2048.App.exe`, client area
  `700x800` physical pixels, `resizable: false`. This remediation used two real launches: `dotnet-7186c3`
  (window `win_000026`, `THE2048_SEED=93`) and `dotnet-ff377e` (window `win_000027`,
  `THE2048_SEED=780`). `CaptureTool find` on the seed-93 launch
  (`process_results_id: capturetool-a2f3ec`, exit code 0) reported:
  `FOUND hwnd=0x2A123CA title="Favur 2048" client=700x800 pid=154616 process=The2048.App visible=True`
  and `WINDOW_COUNT 1`. Both launches were closed with
  `window_control(action="press", key="Escape")` and exited with code 0 and empty stdout/stderr.
  `CaptureTool` is restricted to windows owned by the `The2048.App` process.
- **Launch command (exact argv)**: `dotnet` with positional `run`, option `--project src/The2048.App/The2048.App.csproj`,
  environment variable `THE2048_SEED=<seed>` passed through the structured `environment` parameter:
  `[{"name":"THE2048_SEED","value":"93"}]` or `"780"`.
- **Capture methods**:
  - All five PNGs were captured with the throwaway, uncommitted helper `tmp/sprint3_task7/CaptureTool`
    using `PrintWindow(..., PW_RENDERFULLCONTENT)` restricted to the `The2048.App` process and `SendInput`
    keystrokes. The captured filenames and process ids are: `01-first-light.png` (`capturetool-f08279`),
    `02-tiles-after-moves.png` (`capturetool-0b4f33`), `04-achievement-toast.png` (`capturetool-a19098`),
    `03-merge-feedback.png` (`capturetool-15dfe4`) and `05-game-over.png` (`capturetool-4792b5`).
  - No image was cropped, resized, annotated, composited, re-encoded or hand-drawn.
- **AD-9 pre-validation (CaptureTool vs `window_observe`, earlier round; same PrintWindow mechanism)**:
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
| `01-first-light.png` | First light of launch `win_000026` (`dotnet-7186c3`): 4x4 board with the 2 starting tiles, both value `2` (board `0,0,0,0/2,0,0,0/0,0,0,0/2,0,0,0`); HUD title `Favur 2048`, `Score` 0, `Best` 340, `Streak Fever` / `Streak 0/3, score x1`; footer `Arrows: move · U/Ctrl+Z: undo · Esc: quit`; no toast and no game-over overlay. Matches Oracle seed 93 `START`. Tile pixel `(115,330)` = `#FFEEE4DA` (`capturetool-387622`). 21,150 bytes, SHA-256 `0f3a0e135fabf4230de08516e226349bf3811d762660895615eea55c4802de43`. | Launch with `THE2048_SEED=93`; no keys sent; captured immediately (`capturetool-f08279`). | 2026-12-23 (06:41:28 UTC) |
| `02-tiles-after-moves.png` | Settled state after three legal moves on launch `win_000026`: board `2,0,0,0/2,0,0,2/2,0,0,0/2,0,0,0` (5 tiles), `Score` 0, `Best` 340, `Streak 0/3, score x1`, no toast, no overlay. Matches Oracle seed 93 `STEP 3` (`moves=3`, `spawn=1,3=2`). Captured after the 700 ms settle wait; tile pixel `(115,330)` = `#FFEEE4DA` (`capturetool-79b655`, full-size settled tile, not mid-animation). 22,141 bytes, SHA-256 `44611622bfec01df21fb4fa9b6ff6c7a86054b079645f76437efe6ca0b68379b`. | Launch with `THE2048_SEED=93`; keys `Right`, `Left`, `Left` (`capturetool-ba795d`); waited 700 ms (`capturetool-1e1333`); captured (`capturetool-0b4f33`). | 2026-12-23 (06:41:49 UTC) |
| `03-merge-feedback.png` | Merge feedback during the merge on move 5 (`capturetool-15dfe4`, 148 ms after `Down`): board `0,0,0,0/2,0,0,2/4,0,0,0/4,2,0,0`, `Score` 12, `Best` 340, `Streak 2/3, score x3`. The merged tile at row 4, column 1 (1-based) shows value `4` with the accent pulse outline and a particle burst around it, and a `+8` score-delta pop is drawn below the Score box. No toast, no game-over overlay. Matches Oracle seed 93 `STEP 5` (`merges=3,0=4`, `spawn=1,3=2`). Pixel `(575,686)` = `#FF1E1B18` (`capturetool-db16d7`), i.e. no toast. 22,681 bytes, SHA-256 `ed22e5557d85db6b7a69fb1f2b0f8e2e3b66bbe808bd0f65881d1b6278dc98fa`. | Launch with `THE2048_SEED=93`; keys `Right`, `Left`, `Left`, `Left` (move 4), then after the toast fully faded (>= 3200 ms) `Down` (move 5, merge at row 4 column 1; captured 148 ms after this key). | 2026-12-23 (06:42:40 UTC) |
| `04-achievement-toast.png` | Full-opacity achievement toast on launch `win_000026` (`capturetool-a19098`, 282 ms after the 4th `Left`): board `2,0,0,0/4,0,0,0/2,0,0,0/2,2,0,0`, `Score` 4, `Best` 340, `Streak 1/3, score x2`. Both toast lines are complete and unclipped: title `Achievement unlocked: First Merge` and description `Merge two tiles to create a 4.` (final period present). The banner is at `(110, 648, 480, 44)` (y 648..692) and does not intersect the board `(110, 150, 480, 480)`; it uses `TilePalette.ToastBackground` `#B3243C` (6.03:1 with `#F9F6F2`), pixel `(575,686)` = `#FFB3243C` (`capturetool-9c3059`); the old sample pixel `(575,188)` is `#FF3A342E` (`capturetool-cf1823`). `BannerBounds` (`bannerbounds-a80866`) reports the title at `minX=124 maxX=358 minY=653 maxY=665` inside the title band `649..667`, and the description at `minX=125 maxX=278 minY=672 maxY=682` inside the description band `668..686`. Matches Oracle seed 93 `STEP 4` (`merges=1,0=4`, `spawn=3,1=2`, `unlocked=First Merge`). 23,746 bytes, SHA-256 `f69b56599cf8c9581cc93e454f464f26b1156ed8759d18d8546ea40ff35c4348`. | Launch with `THE2048_SEED=93`; keys `Right` (move 1), `Left` (move 2), `Left` (move 3), `Left` (move 4, unlocks `First Merge`; captured 282 ms after this key). | 2026-12-23 (06:42:21 UTC) |
| `05-game-over.png` | Game over on launch `win_000027` (`dotnet-ff377e`, `capturetool-4792b5`): dim overlay over the still-visible board `2,8,4,2/4,2,8,4/2,8,2,8/4,2,4,2` with `Game Over`, `Final score: 116`, `Press R to restart · Esc to quit`; HUD `Score` 116, `Best` 340, `Streak 3/3, score x4`, footer still visible; no toast. Matches Oracle seed 780 `STEP 29` (`moves=28`, `gameOver=True`, `score=116`, `best=340`). 27,831 bytes, SHA-256 `8a7b42edb84582df5594e66cc9e4d79430896a3b5de968eabe070b5deac6f7d8`. | Launch with `THE2048_SEED=780`; 29 tokens from launch in order: `Left Left Down Down R Up Down Down Down Up Down Down Down Down Up Down Down Down Down Up Down Down Up Down Down Left Down Down Left Left` (`R` was ignored during play, 28 legal moves; `capturetool-84ed48`); waited 12,000 ms for the achievement toast queue to drain (`capturetool-09145f`); captured (`capturetool-4792b5`); closed with Escape. | 2026-12-23 (06:44:06 UTC) |

## Full key sequences from launch

1. `01-first-light.png` — launch with `THE2048_SEED=93` (`dotnet-7186c3`, `win_000026`); no keys.
2. `02-tiles-after-moves.png` — same launch; `Right`, `Left`, `Left` (`capturetool-ba795d`); waited 700 ms (`capturetool-1e1333`), then captured (`capturetool-0b4f33`).
3. `04-achievement-toast.png` — same launch; `Left` (4th move), captured 282 ms later (`capturetool-a19098`).
4. `03-merge-feedback.png` — same launch; after the toast had fully faded (>= 3200 ms), `Down` (5th move), captured 148 ms later (`capturetool-15dfe4`).
5. `05-game-over.png` — launch with `THE2048_SEED=780` (`dotnet-ff377e`, `win_000027`); 29 tokens in order: `Left`, `Left`, `Down`, `Down`, `R` (ignored during play), `Up`, `Down`, `Down`, `Down`, `Up`, `Down`, `Down`, `Down`, `Down`, `Up`, `Down`, `Down`, `Down`, `Down`, `Up`, `Down`, `Down`, `Up`, `Down`, `Left`, `Down`, `Down`, `Left`, `Left` (`capturetool-84ed48`); waited 12,000 ms (`capturetool-09145f`); captured (`capturetool-4792b5`); closed with Escape.
6. Earlier-round timeline and undo runs (pre-remediation toast position) are superseded by the captures above; their raw transcripts remain under `tmp/sprint3_task7/` and are not used for the post-remediation measurements.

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

## Toast placement and full-opacity capture

The post-remediation `04-achievement-toast.png` was captured 282 ms after the 4th `Left`, with the
toast at full opacity (`capturetool-a19098`, exit code 0):

```
SENT Left | sentUtc=2026-12-23T06:42:20.8824248Z | delayMs=210 | elapsedBeforeCaptureMs=282 | elapsedTotalMs=303 | capturedUtc=2026-12-23T06:42:21.1861120Z | path=visual-proof/04-achievement-toast.png | width=700 | height=800 | sha256=f69b56599cf8c9581cc93e454f464f26b1156ed8759d18d8546ea40ff35c4348
```

Interpretation:

- The banner occupies `(110, 648, 480, 44)` (y 648..692) and does not intersect the board
  `(110, 150, 480, 480)` (y 150..630) or the footer `(30, 710, 640, 60)`.
- Pixel `(575, 686)` is `#FFB3243C` (`TilePalette.ToastBackground`, `capturetool-9c3059`), while the old
  sample pixel `(575, 188)` is now `#FF3A342E` (empty board cell, `capturetool-cf1823`), confirming the
  board is not covered.
- `BannerBounds` (`process_results_id: bannerbounds-a80866`, exit code 0) reports:
  `BOUNDS label=title | scanX=120..584 | scanY=649..667 | nonBannerPixels=874 | minX=124 | maxX=358 | minY=653 | maxY=665`
  and
  `BOUNDS label=description | scanX=120..584 | scanY=668..686 | nonBannerPixels=324 | minX=125 | maxX=278 | minY=672 | maxY=682`.
- `AnimationState` constants are `ToastDurationMs = 2500` and `ToastFadeMs = 300`
  (`src/The2048.App/AnimationState.cs:98,101`); the fade timing itself was not re-sampled in this
  remediation (the earlier pre-remediation timeline sampled the old layout and is superseded).
- `analyze_image` on `04-achievement-toast.png` reads the complete title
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

Launch `win_000027` (`dotnet-ff377e`) with `THE2048_SEED=780` and the 29-token sequence above reached the
oracle's game-over state (`STEP 29`: board `2,8,4,2/4,2,8,4/2,8,2,8/4,2,4,2`, `score=116`, `best=340`,
`moves=28`, `gameOver=True`). `05-game-over.png` (`capturetool-4792b5`) shows the three overlay lines over
the still-visible board: `Game Over`, `Final score: 116`, `Press R to restart · Esc to quit`. The window was
closed with `window_control(action="press", key="Escape")` and launch `dotnet-ff377e` exited with code 0 and
empty stdout/stderr. The arrow/R checks below were captured in the earlier round; input handling was not
changed by this remediation.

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

- `dotnet build The2048.sln --configuration Release` (`process_results_id: dotnet-6dc9a4`, exit code 0):
  `Build succeeded.` / `0 Warning(s)` / `0 Error(s)`.
- `dotnet test The2048.sln --configuration Release` (`process_results_id: dotnet-c6be16`, exit code 0):
  `Passed!  - Failed:     0, Passed:   287, Skipped:     0, Total:   287, Duration: 130 ms - The2048.Core.Tests.dll (net10.0)`
  and
  `Passed!  - Failed:     0, Passed:    87, Skipped:     0, Total:    87, Duration: 176 ms - The2048.App.Tests.dll (net10.0)`.
- **Product source changes in this repair**:
  - `src/The2048.App/GlobalExceptionHandler.cs` (new): process-wide WinForms/CLR exception handler
    (`Install`, `Uninstall`, `Report` with an `Interlocked.CompareExchange` single-report guard,
    `OnThreadException`, `OnUnhandledException`; `FatalErrorPrefix = "[error] Unexpected fatal error: "`,
    `FatalExitCode = 2`).
  - `src/The2048.App/Program.cs`: installs `GlobalExceptionHandler` before creating the window; GUI
    initialization failure exits 1 with `[error] Failed to initialize the GUI: <message>`; exceptions escaping
    `Application.Run` are reported via the handler and exit 2; normal close exits 0.
  - `src/The2048.App/GameWindow.cs`: snapshots `_state.Board.Grid` before `_state.Move(...)` and calls the
    3-argument `_animation.BeginMove(_state.LastMoveResult!, previousGrid, command.Direction)` only on a legal
    move.
  - `src/The2048.App/Renderer.cs`: toast moved to `(110, 648, 480, 44)`; nine public static readonly geometry
    fields (with XML doc comments); directional slide, merge pulse, spawn-in, score-delta pop in `AccentAlt`,
    particle alpha/drift and value scaling; banner uses `TilePalette.ToastBackground`; ten draw stages.
  - `src/The2048.App/AnimationState.cs`: `TileMotion` record struct, extended `Particle` (alpha, drift
    velocity), `BeginMove(MoveResult, int[,]?, Direction)`, eased progress properties, value-scaled
    deterministic particles, `EaseOutCubic`, extended `Update`/`Clear`/`IsAnimating`.
  - `src/The2048.App/TilePalette.cs`: added `TextInk` (`#241F1B`) and `ToastBackground` (`#B3243C`);
    `ForTileText` returns `TextDark` for 2/4, `TextInk` for 8..2048 and `TextLight` otherwise; classic tile
    fills unchanged.
  - `tests/The2048.App.Tests` (new project) and `The2048.sln`: xUnit test project (`net10.0-windows`) with
    contrast, geometry, animation, renderer pixel, exception-handler and GameWindow wiring tests.
- **Final toast layout constants**: `ToastX = 110`, `ToastY = 648`, `ToastWidth = 480`, `ToastHeight = 44`,
  `ToastTextX = 122`, `ToastTitleY = 649`, `ToastDescriptionY = 668`, `ToastTextWidth = 456`,
  `ToastLineHeight = 18`, `ToastTitleFontSize = 14.0f`, `ToastDescriptionFontSize = 12.0f`. `BannerBounds`
  (`bannerbounds-a80866`) on the new `04` reports title `minX=124 maxX=358 minY=653 maxY=665` (inside band
  649..667) and description `minX=125 maxX=278 minY=672 maxY=682` (inside band 668..686).
- **Palette / contrast summary**: tile numerals use `TextInk #241F1B` for 8..2048, `TextDark #776E65` for
  2/4 and `TextLight #F9F6F2` for fallback values; HUD and toast text use `HudText #F9F6F2`; the toast
  banner uses `ToastBackground #B3243C` (6.03:1 against `HudText`). `Accent #E94560` remains only for the
  merge outline and merge particles; `AccentAlt #F2B179` is the score-delta pop color.

## Measured timings and limitations

- **Toast**: `04-achievement-toast.png` was captured 282 ms after the 4th `Left` (`capturetool-a19098`):
  pixel `(575, 686)` = `#FFB3243C` (`capturetool-9c3059`), pixel `(575, 188)` = `#FF3A342E`
  (`capturetool-cf1823`). `AnimationState` constants are `ToastDurationMs = 2500` and `ToastFadeMs = 300`
  (`src/The2048.App/AnimationState.cs:98,101`); the fade timing itself was not re-sampled in this remediation.
- **Merge feedback (`03`)**: `CaptureTool sendkeycapture Down 90 visual-proof/03-merge-feedback.png`
  (`process_results_id: capturetool-15dfe4`, exit code 0) captured 148 ms after the key:
  ```
  SENT Down | sentUtc=2026-12-23T06:42:40.4197867Z | delayMs=90 | elapsedBeforeCaptureMs=148 | elapsedTotalMs=182 | capturedUtc=2026-12-23T06:42:40.6024174Z | path=visual-proof/03-merge-feedback.png | width=700 | height=800 | sha256=ed22e5557d85db6b7a69fb1f2b0f8e2e3b66bbe808bd0f65881d1b6278dc98fa
  ```
  `AnimationState` constants are `MoveAnimationMs = 120`, `MergePulseMs = 180`, `SpawnAnimationMs = 120`,
  `ScorePopMs = 400` and `ParticleLifetimeMs = 400`. Pixel `(575, 686)` is `#FF1E1B18`
  (`capturetool-db16d7`), i.e. no toast is drawn.
- **`not covered by the Core test suite`**: `AnimationState` lives only in
  `src/The2048.App/AnimationState.cs`; App behavior is now covered by `tests/The2048.App.Tests` (WCAG
  contrast, toast/renderer geometry, the animation data contract, renderer pixels, the global exception
  handler, the STA timer integration test and `GameWindow` wiring). Live window captures remain manual visual
  verification.
- **Game-over overlay** is drawn with a translucent `TilePalette.OverlayDim` fill, so the still-visible board
  remains readable beneath the overlay text by design; `analyze_image` reports the three overlay lines with no
  clipping or box overflow.
- **Earlier repair-round helper process `dotnet-5ad687`**: its stdout was printed and it was then terminated by
  the harness at the 120 s runtime limit (`MAX_RUNTIME_EXCEEDED`, `process_killed: true`,
  `termination_outcome: killed_by_harness`, recorded `exit_code` 0); its launch process `dotnet-6d5dd0` exited
  with code 0. It is superseded by the fresh undo run `dotnet-71fb53` above.
- **Multiple launches in this remediation**: launch `dotnet-7186c3` (`win_000026`, seed 93) produced 01, 02,
  04 and 03 and exited 0 on Escape; launch `dotnet-ff377e` (`win_000027`, seed 780) produced 05 and exited 0
  on Escape. Both stdout/stderr were empty.
- **HUD values**: `Score` progressed `0` (`01`, `02`) → `4` (`04`) → `12` (`03`) → `116` (`05`); `Best`
  displayed the persisted high score `340` throughout.
- **Not modified**: `visual-proof/spike-gui.png` is untouched (7,637 bytes, mtime 2026-12-22T00:47:24Z);
  the only test change is the five-assertion repair in `tests/The2048.App.Tests/AnimationStateTests.cs`;
  nothing was committed (assignment policy `no_commit`).