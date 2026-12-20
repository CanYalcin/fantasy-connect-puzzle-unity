# Rune Stone Look Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The board looks like carved rune stones. The stone and, in world 1, the colour of the energy change along the levels.

**Approach:** As before, an editor script bakes every sprite. The tile gets a grey relief that the palette tints, and a dark gradient fills the background. One palette per stone; `LevelList` knows which level uses which.

**Spec:** [`03-game-design.md`](../03-game-design.md), section 9

**Order change:** the look comes before the menu, so that the menu is built in the new look from the start.

| Levels | Stone | Energy |
|---|---|---|
| 1–5 | Basalt | ember orange |
| 6–10 | Moss stone | green |
| 11–15 | Sea stone | turquoise |
| 16–18 | Iron stone | gold |
| 19–24 | Amethyst | sun gold, moon silver |
| 25–30 | Obsidian | sun gold, moon silver |

## Global Constraints

- Dark lines keep a contrast of at least 2.5 to their tile, lit ones at least 3, on every stone.
- The sun and the moon keep their colours through all of world 2.
- All pieces still share one material and one atlas page. 60 frames per second on the test phone.

### Task 1

- [ ] **Failing tests:** the stone follows the level, also on reused pieces and sparks; the camera and the wall take its colour; the wall covers the whole view; the contrasts above; world 2 keeps its colours.
- [ ] Implement, look at all six stones in the game, measure on the phone. Commit "Carve the board out of rune stone".
