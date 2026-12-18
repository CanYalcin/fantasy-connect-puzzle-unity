# World 2 Rules Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The game shows two energies, short circuits and bridges, and the generator makes levels with them. Levels 19–30 follow in their own pull request.

**Architecture:** `Game.Core` and the solver know these rules already. `PieceView` gets a second channel and a colour per type, `BoardView` places sparks. `LevelGenerator` grows from one or two sources and may pass straight through a straight piece, which makes it a bridge.

**Spec:** [`03-game-design.md`](../03-game-design.md), sections 4, 5, 8, 9 and 12, and [`04-technical-design.md`](../04-technical-design.md), sections 4, 6 and 10

## Global Constraints

- Never colour alone: sun and moon differ in their symbols, powered or not.
- A bridge shows at a glance that its channels do not join: one passes under the other.
- A tap and its frame allocate nothing.
- The same settings and seed still make the same world 1 level.

## Review Focus

1. **A piece changes from sun to moon without going dark:** it takes the new colour at once. Task 1.
2. **A rune is reached by the wrong energy:** its line glows in that colour, the rune itself stays dark and flickers. Task 1.
3. **Both energies arrive at a piece at the same moment:** it stays dark, with sparks on both sides. Task 1.
4. **A bridge is turned many times quickly:** each channel keeps its own light. Task 1.
5. **Two sources on a symmetric board:** the arms are each other's copy with the energies swapped, and the middle stays empty, because no piece can belong to both. Task 2.

### Task 1: Show both energies and bridges

**Files:** `LineArtBaker.cs`, `LineArt.cs`, `Palette.cs`, `PieceView.cs`, `BoardView.cs`, `Piece.prefab`, `Game.unity`; tests in `BoardViewTests.cs`, `LineArtTests.cs`.

**Interfaces:** `PieceView.TypeOf(int channel)`, `IsPowered` (either channel), `IsRuneLit`, `SetEnergy(int channel, EnergyType type, float delay)`; `BoardView.SparkCount`.

- [ ] **Failing tests:** the five points of the review focus that belong here; a bridge shows two lines in the right directions for all six orderings of its channels; sparks disappear with the short circuit; nothing is allocated on a board with both energies and a bridge.
- [ ] Implement: crescent symbols for the moon, a line with a gap for the lower channel, a spark sprite that flickers. Look at each state in Play Mode. Commit "Show both energies, short circuits and bridges".

### Task 2: Generate them

**Files:** `GeneratorSettings.cs`, `LevelGenerator.cs`, `LevelWindow.cs`, `LevelBoardField.cs`; tests in `LevelGeneratorTests.cs`.

**Interfaces:** `GeneratorSettings.TwoEnergies` (bool), `GeneratorSettings.Bridges` (int, exact number).

- [ ] **Failing tests:** a solved board is solved by the game's rules for all combinations of both settings, symmetry and empty cells; the number of bridges is right; with two energies neither has less than a third of the pieces; the symmetric case of the review focus; old settings make the same levels as before.
- [ ] Implement, with both settings in the level window. Commit "Generate levels with two energies and bridges".

### Task 3: Measure, then decide

- [ ] Yield, share of unique boards, hardest steps and near misses for boards with two energies and with 1 to 4 bridges, against the same boards without them. Write the results into `04-technical-design.md`, section 7. If bridges make boards easier to fill in from the border, say so and adjust the plan for levels 23–30.
- [ ] On the phone: a 7 × 11 board with both energies and bridges, frame rate. Review, pull request.
