# the2048

A single-player, offline 2048 puzzle game for Windows, written in C# on .NET: a
GUI-free core library (`The2048.Core`) and a WinForms desktop application (`The2048.App`).

> Sprint 1 draft: this README currently contains only the "Chosen creative twist" section.
> The remaining eleven sections (overview, target language, GUI approach, setup, build,
> test, run, controls, achievements, CI, packaging) are finalized in Sprint 3 (Milestone 4).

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
