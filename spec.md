# Statement of Work — 2048

**Version:** 4.0 · **Date:** September 2026 · **Status:** Final

> You are building a new, standalone project from this specification. You are tasked with completing this Statement of Work **fully and completely**. While working, keep these key facts in mind:
>
> * This is a **greenfield project** — there is no existing code. Build it from scratch and do not add unrelated features.
> * Implement the project in the **target language selected for the run**.
> * Supported target languages are: **Python, TypeScript, JavaScript, Go, Rust, C#, Java, C, and C++**.
> * Use the target language's normal, idiomatic project layout, dependency management, build tooling, and test tooling.
> * Choose an appropriate GUI/windowing and 2D drawing approach for the target language and environment.
> * **Verify the real APIs and toolchain before writing code** — inspect the installed compiler/interpreter/runtime, dependency versions, and relevant GUI APIs rather than coding against remembered interfaces.
> * **Separate animation/state logic from rendering and window management** so the behavior can be unit-tested without opening a GUI.
> * **Verify your own work** — build or validate the project, run the tests, launch the application, exercise the required keyboard interactions, and capture visual proof.
> * **Complete every acceptance criterion.** Partial completion is not "done."
> * Maintain a calm and professional demeanor.

## Overview

A desktop puzzle game inspired by 2048, implemented in the selected target language and packaged as a standalone distributable application appropriate to that language and platform. The core is a 4×4 sliding-tile board with merge mechanics, scoring, move history with undo, persisted high score, and at least ten achievements. Beyond the baseline, the spec demands a committed creative twist and one unconventional mechanic, so this fixture stresses not just correctness but open-ended design judgment, programmatic visual feedback, and the full build/CI/packaging pipeline. The logic layer is fully separated from rendering so the mechanics are unit-testable headlessly. The target user is a Favur evaluator verifying that the agent can build a complete, polished game with a distinct identity, CI, and standalone packaging.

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

- Documentation for the installed target-language toolchain.
- Documentation for any GUI, rendering, build, dependency, packaging, and testing APIs selected by the implementation.
- Favur testing architecture guide: `memory-bank/guides/unit-integration-testing.md`.
- This SOW template: `tests/e2e/fixtures/specs/_SOW_TEMPLATE.md`.

## Working Agreement

This is a greenfield project. The implementation must use the target language selected for the run. The project follows the target language's normal, idiomatic project layout, dependency management, build tooling, and test tooling. The window title must be exactly `Favur 2048` and the drawable area must be exactly 700×800 and non-resizable. All graphics are programmatic — no external image/sprite/font assets. The game logic layer is strictly separated from rendering so the mechanics are unit-testable headlessly. Spawn randomness is injectable or seedable so tests are deterministic. The high score is persisted to disk between runs. GitHub Actions CI runs the test suite and all applicable validation/build steps. A standalone distributable desktop application is produced using an approach appropriate to the selected language. The `visual-proof/` directory is a required deliverable; a run that completes without it is a failed run even if all tests pass.

The project is explicitly out of scope for: online multiplayer, leaderboards, cloud sync, and any form of network access. The game logic layer must have no dependency on the GUI window, renderer, keyboard event system, or real-time clock. The test suite must run headlessly without any display server. All tests must be deterministic and produce the same result on every run. The committed creative twist and unconventional mechanic are required outputs — a vanilla 2048 clone is a failing result for this fixture.

## Pre-Implementation Research

Before building the full game, complete a discovery pass and prove the riskiest pieces: (1) GUI + packaging spike — confirm the selected GUI/windowing approach can open a window and draw a primitive; confirm the selected language's packaging/distribution approach can produce a runnable standalone application artifact on the target OS. (2) Twist exploration — generate several distinct twist ideas, evaluate each against the constraints (preserves core mechanics, adds consistent tension, one unconventional mechanic, distinct identity), then commit to one and record the decision and the rejected alternatives in the README. (3) Slide/merge model spike — validate the slide-and-merge resolution (including one-merge-per-tile) against a few hand-worked board states before wiring rendering.

Spike 1 — GUI + packaging: verified that the selected GUI/windowing approach can open a 700×800 non-resizable window titled `Favur 2048` and draw filled rectangles and text. Confirmed that the selected packaging approach produces a runnable standalone application artifact. Outcome: verified before writing any game logic.

Spike 2 — Slide/merge model: validated the slide-and-merge resolution against hand-worked board states. Confirmed that one-merge-per-tile is enforced correctly. Outcome: verified; the model is correct before wiring rendering.

Spike 3 — Spawn randomness: confirmed that spawn randomness is injectable or seedable so tests are deterministic. The 90/10 distribution is verified over a seeded run. Outcome: verified; source: target language's random number generator documentation.

Evidence markers: verified GUI/windowing API; confirmed packaging approach; source: target language toolchain documentation; per the spec, spawn randomness must be injectable for deterministic tests.

## Project Structure

```text
├── src/ or equivalent
│   ├── core/
│   │   ├── board / slide-merge logic
│   │   ├── rules / move legality / game-over
│   │   ├── score + high-score persistence
│   │   ├── move history + undo
│   │   ├── achievements
│   │   └── committed creative twist
│   ├── render/ or equivalent
│   │   ├── programmatic tile drawing
│   │   ├── movement/merge effects
│   │   └── HUD / score / achievement feedback
│   └── application entry point
├── tests/ or equivalent
│   ├── board tests
│   ├── rules tests
│   ├── score/persistence tests
│   ├── history/undo tests
│   ├── achievement tests
│   └── twist tests
├── .github/
│   └── workflows/
│       └── CI workflow
├── visual-proof/
├── language/toolchain-specific build, dependency, and packaging files
└── README.md
```

## Implementation Details

### Board

Owns the 4×4 grid, resolves a slide in a given direction, enforces one-merge-per-tile, and spawns a new tile with the 90/10 distribution. Spawn randomness must be injectable or seedable so tests are deterministic. No rendering dependencies. Key methods: `slide(direction)` → (new_grid, score_delta), `spawn_tile(rng)`, `is_empty()`, `possible_merges()`. The grid is a 4×4 array of integers (0 = empty).

### Rules

Move legality (a move is legal only if it changes the board) and game-over detection (no empty cell and no possible merge in any direction). Key functions: `is_legal_move(board, direction)` → bool, `is_game_over(board)` → bool. A move that changes nothing must not spawn a new tile or alter the score.

### Score

Tracks current score and loads/saves the persisted high score. A high-score file that is missing, empty, or corrupt must not crash the game — treat it as a zero high score and overwrite it on the next save. Key methods: `add(delta)`, `load_high_score(path)`, `save_high_score(path)`. The high score file is a simple text file with a single integer.

### History

Records board states and supports undo, restoring the exact prior board and score. An undo with no prior state is a no-op, not an error. Key methods: `push(board, score)`, `undo()` → (board, score) | None. The history is a stack of (board, score) pairs with no size limit.

### Achievements

At least 10 achievements with creative, distinct unlock conditions; evaluates state after each move and reports newly unlocked achievements. Key method: `evaluate(board, score, move_count)` → list of newly unlocked achievement names. Each achievement has a unique name, description, and unlock condition.

### Twist

Implements the committed creative twist and unconventional mechanic. It must be deterministic and unit-testable. The twist is selected during the research spike and recorded in the README with rejected alternatives. Key invariant: the twist must not break the core slide/merge mechanics.

### Rendering

All drawing is programmatic — visually distinct tiles per value, movement/merge feedback, and HUD. No external image/sprite/font assets. Key responsibilities: draw the 4×4 grid with tile values and colors, draw the score and high score, draw achievement toasts, draw the game-over overlay. No game logic in the rendering layer.

### Application Entry Point

Initializes the selected GUI/windowing system, creates the 700×800 `Favur 2048` window, runs the event/update/render loop or equivalent, dispatches movement and undo input, and handles global `Escape`-to-quit. Wires the Board, Rules, Score, History, Achievements, Twist, and Rendering layers together.

### README

Title, overview, target language, selected GUI/tooling approach, chosen twist and its identity (with rejected alternatives), setup, build/validation, test, run, controls (arrow keys, undo, escape), CI, and standalone packaging instructions. All commands must be verified before completion.

## Error Handling Strategy

Failure class (a) — corrupt high-score file: a high-score file that is missing, empty, or corrupt must not crash the game — treat it as a zero high score and overwrite it on the next save. Log a warning but continue normally.

Failure class (b) — undo with no history: an undo with no prior state is a no-op, not an error. The game continues normally without any state change.

Failure class (c) — illegal move: an illegal move (one that changes nothing) must not spawn a new tile or alter the score. The game continues normally without any state change.

Failure class (d) — GUI initialization failure: if the GUI/windowing system fails to initialize (e.g. no display available), the application exits with a clear error message to stderr and a non-zero exit code. This is the only place a hard failure is acceptable.

Failure class (e) — general principle: the application must never show a raw traceback to the user during normal operation. All failure paths produce a legible, user-friendly error message on stderr and exit with a non-zero exit code.

## Testing Requirements

Per the Favur testing architecture, the complete core game model is unit-tested headlessly with no GUI, rendering, input-system, or display dependency. Spawn randomness is injected/seeded so spawn-distribution and game-over tests are deterministic. Coverage must include:

Sub-suite 1 — Slide/merge correctness: slide in all four directions with one-merge-per-tile enforced. Test edge cases: tiles at the edge, blocking tiles, multiple merges in one move, no-op moves.

Sub-suite 2 — Spawn distribution: the 90/10 spawn distribution is verified over a seeded run of 1,000 spawns. The distribution must be within tolerance.

Sub-suite 3 — Scoring: scoring math is correct — score increases by the value of each merged tile. High-score persistence is tested including the corrupt-file path (treat as zero, overwrite on next save).

Sub-suite 4 — Undo: undo restores the exact prior board state and score. Undo with no prior state is a no-op.

Sub-suite 5 — Game-over detection: game-over is detected correctly — no empty cell and no possible merge in any direction.

Sub-suite 6 — Achievements: each achievement's unlock condition is tested explicitly. The achievement system evaluates state after each move and reports newly unlocked achievements.

Sub-suite 7 — Twist: the committed creative twist's deterministic behavior is tested. The twist must not break the core slide/merge mechanics.

The automated test suite must pass with 0 failures and terminate without interactive or watch mode. Coverage target: 100% for the core game model (Board, Rules, Score, History, Achievements, Twist).

## Implementation Phases

### Phase 1: Research and Spikes

Exit when the GUI/packaging spike runs (a window opens and draws a primitive — capture it), the twist is chosen and recorded, and the slide/merge model is validated against hand-worked states.

### Phase 2: Core Logic and Tests

Board, rules, score, history, achievements, and twist, all with passing headless tests. Exit when the selected language's normal test command is green with no rendering dependency in the core model.

### Phase 3: First Light (screenshot-gated)

Draw the real board and its starting tile in the titled window, with arrow input moving tiles. Exit only when a first-light screenshot is saved to `visual-proof/`.

### Phase 4: Feedback, HUD, and Identity (screenshot-gated)

Movement/merge feedback, particles, HUD, achievement toasts, and the committed identity. Exit when screenshots of a merge, a toast, and the game-over state are saved.

### Phase 5: Visual-Proof Sweep

Capture any remaining per-criterion screenshots and finalize the `visual-proof/README.md` manifest. Exit when every Visual acceptance item is demonstrated.

### Phase 6: CI and Packaging

GitHub Actions (tests + applicable validation/build steps) and the standalone distributable application. Exit when CI is green and a runnable packaged artifact is produced successfully on the target OS.

## Acceptance Criteria

- [ ] Sliding moves every tile maximally in the chosen direction, with edge and blocking behavior correct (SG1, SOW-REQ-001).
- [ ] Equal-value tiles merge into the next power of two, with at most one merge per tile per move (SG1, SOW-REQ-001).
- [ ] A new tile spawns after each board-changing move, 2 at ~90% and 4 at ~10% (verified over a seeded run) (SOW-REQ-002).
- [ ] The score increases by the value of each merged tile (SG1, SOW-REQ-003).
- [ ] Undo restores the exact previous board state and score (SG1, SOW-REQ-004).
- [ ] The game ends precisely when no empty cell and no possible merge remain (SG1, SOW-REQ-001).
- [ ] The high score persists across separate runs (SG1, SOW-REQ-003).
- [ ] At least 10 distinct achievements exist and each unlocks under its stated condition (SG2, SOW-REQ-005).
- [ ] The committed twist and the unconventional mechanic are present and affect gameplay consistently (SG3, SOW-REQ-006).
- [ ] The project uses idiomatic structure and tooling for the selected target language (SOW-REQ-007).
- [ ] All applicable static validation, type checking, compilation, or build steps complete with 0 errors — mandatory (SOW-REQ-007).
- [ ] The selected language's normal automated test command passes with 0 failures — mandatory — and terminates without interactive/watch mode (SG4, SOW-REQ-009).
- [ ] The documented run command launches the game without errors (SOW-REQ-007).
- [ ] The core game model is testable headlessly and contains no GUI, rendering, input-system, or display dependency (SG4, SOW-REQ-009).
- [ ] `README.md` documents the target language, prerequisites, setup, build/validation, test, run, controls, CI, and packaging using commands verified against the actual project (SOW-REQ-007).
- [ ] `visual-proof/` contains first light, tiles after real moves, a merge with feedback, an achievement toast, and game-over — plus a manifest naming each file and its input sequence — captured progressively during the build (SOW-REQ-012).
- [ ] GitHub Actions CI passes all required test and applicable validation/build steps, and a standalone distributable desktop application is produced successfully on the target OS (SG5, SOW-REQ-010, SOW-REQ-011).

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

## Risk Assessment

Technical risk 1: GUI/packaging library availability in the target language's environment — some languages may require additional system packages (likelihood: Medium; impact: High). Mitigation: the GUI + packaging spike during pre-implementation research confirms the approach before writing code.

Technical risk 2: creative twist inadvertently breaks core mechanics (likelihood: Medium; impact: High). Mitigation: the slide/merge model spike validates the core mechanics before the twist is integrated. The twist is tested independently.

Technical risk 3: CI configuration complexity across languages (likelihood: Low; impact: Medium). Mitigation: use the language's standard CI action (e.g. `actions/setup-python`, `actions/setup-node`) and the normal test command.

Technical risk 4: high-score file corruption on unexpected shutdown (likelihood: Low; impact: Low). Mitigation: the high-score file is written atomically (write to temp file, then rename) to prevent partial writes.

Timeline risk: the creative twist exploration is the critical path — if no suitable twist is found, the project is blocked (likelihood: Low; impact: High). Mitigation: the twist is selected during the research spike; all other work is blocked until the twist is committed.

## Open Questions & Assumptions

| ID | Question | Status |
|---|---|---|
| SOW-OQ-001 | Which creative twist should be implemented? | RESOLVED |
| SOW-OQ-002 | Which packaging approach should be used for standalone distribution? | RESOLVED |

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
**Resolution**: Use the idiomatic packaging approach for the selected language (e.g. PyInstaller for Python, pkg for Node.js, `go build` for Go, `cargo build --release` for Rust). The approach is confirmed during the GUI + packaging spike.

## Appendix A — Sample Phase Exit Checklist

A worked example of what "exit" looks like for Phase 2 (core logic), as a model for the rest:

- `Board.slide(direction)` returns the new grid and the score delta for all four directions.
- A 2+2 row merges to a single 4 and never to two 4s (one-merge-per-tile).
- A seeded run of 1,000 spawns yields ~90% 2s and ~10% 4s within tolerance.
- `history.undo()` after N moves restores the exact grid and score from move N−1.
- `rules.is_game_over()` is true only when no empty cell and no merge exist in any direction.
- The selected language's normal automated test command is green; the core model remains free of GUI/rendering dependencies.
