# World 2 Levels Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Levels 19–30. All have two energies; each new rule is shown by a small level before it is used in a large one.

**Approach:** As for [world 1](2026-12-18-world-1-levels.md): generate many, filter by role, choose by eye.

**Spec:** [`03-game-design.md`](../03-game-design.md), sections 11 and 12

## Levels

| Level | Role | Pieces | Hardest step | Bridges |
|---|---|---|---|---|
| 19 | *Twin Dawn*: one rune for each energy | about 10 | any | – |
| 20 | *Short Circuit*: the energies touch at the start, so the first thing to see are sparks | about 20 | Network | – |
| 21 | Medium | 30 | Network | – |
| 22 | Hard | 42 | What-if | – |
| 23 | *Crossing*: a bridge that carries both energies | about 20 | any | 1 |
| 24 | Medium | 36 | Network | 2 |
| 25 | Hard | 42 | What-if | 1 |
| 26 | Breather: small, two equal arms | about 20 | Certain | – |
| 27 | Hard, fixed pieces | 48 | What-if | 1 |
| 28 | Very hard | 63 | What-if, many near misses | – |
| 29 | Medium, fixed pieces | 42 | Network | 2 |
| 30 | Finale: two equal arms | about 72 | Network | 2 |

### Task 1

- [ ] **Failing tests** in `LevelTests.cs`: 30 levels; world 2 has two energies in every level and no energy in world 1 is a moon; 20 starts with a short circuit; the first bridge is in 23 and carries both energies; at most two bridges; only breather 26 needs nothing but certain steps after level 23; 26 and 30 are symmetric with the energies swapped.
- [ ] Generate, choose, look at them in the game. Commit "Add the levels of world 2".

### Task 2

- [ ] Build, install, review, then the user plays 19–30.
