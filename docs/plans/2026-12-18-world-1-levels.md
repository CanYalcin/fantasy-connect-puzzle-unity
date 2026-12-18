# World 1 Levels Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Levels 1–18, in an order that teaches, varies and grows, and a tap hint that shows what a tap is good for.

**Approach:** The generator makes thousands of boards per place in the list. A filter keeps those that fit the role of that place, and the best few are compared by eye. Fixed pieces are added afterwards and the level is solved again. The scripts for this are throwaway; the levels, and tests for the rules they keep, are not.

**Spec:** [`03-game-design.md`](../03-game-design.md), sections 11 and 12

## Global Constraints

- Every level stays within `LevelLimits`.
- No piece needs more than 3 taps.
- The six test levels go. Level names are never used twice, because results are stored by name.

## Review Focus

1. **Tapping the source too often:** the hint stays until it is right. Task 1.
2. **Closing the game in the middle of level 1:** the hint continues at the right piece. Task 1.
3. **Solving level 1 without following the hint:** it never blocks a tap, and it is gone at the win. Task 1.
4. **Progress saved with the old test levels:** the game starts at level 1. Covered since saving was added.
5. **The largest board on a small screen (360 × 640 dp):** the pieces are still large enough to tap. Task 2.

### Task 1: The tap hint

First over the source, until it faces the right way: the source can be turned like any piece. Then over the dark piece it points at, until that one is right: energy flows in and the colour changes. The rest is up to the player.

- [ ] **Failing tests** in `GameRootTests.cs`: that order on level 1; the ring stays after a wrong tap; it is right after restoring and after a restart; none on level 2; the second piece of level 1 is dark until it is turned.
- [ ] Implement in `GameRoot.ShowHint()`, called after every tap. Commit "Let the tap hint show the source first".

### Task 2: Levels

| Level | Role | Pieces | Hardest step | Equal arms |
|---|---|---|---|---|
| 1 | Teaching, one rune | 5 | Certain | – |
| 2 | First branches | 7–10 | Partial | – |
| 3–4 | Medium | 18, 25 | Partial, network | – |
| 5 | Breather | 19 | Certain | 3 |
| 6 | Fixed pieces appear | 30 | Network | – |
| 7 | Medium | 35 | Network | – |
| 8 | Hard: the first what-if | 37 | What-if | – |
| 9 | Breather | about 36 | Certain | 2 |
| 10 | Hard | 42 | What-if | – |
| 11 | Medium | 37 | Network | 3 |
| 12 | Hard, fixed pieces | 48 | What-if | – |
| 13 | Breather | about 37–48 | Certain | 2 or 3 |
| 14 | Hard | 48 | What-if | – |
| 15 | Large and hard, fixed pieces | 63 | What-if | – |
| 16 | Medium | about 56 | Network | 2 |
| 17 | Very hard | 70 | What-if, most near misses | – |
| 18 | Finale | about 77 | Network or what-if | 2 |

- [ ] **Failing tests** in `LevelTests.cs`: 18 levels; unique names; at most 3 taps per piece; never two levels in a row that need only certain steps; fixed pieces from level 6 on and not before; 5, 9 and 13 are symmetric and about a third of all; no board is more than one step smaller than the largest before it, breathers aside.
- [ ] Generate, choose, look at each in the game. Commit "Add the levels of world 1".

### Task 3: On the phone

- [ ] Build, install, play through with the solution, measure the largest board. Review, then the user plays 1–9 and 10–18.
