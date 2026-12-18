# Generator and Level Window Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Unity window that finds levels of a wanted difficulty, shows and edits them, and plays any of them with one click.

**Architecture:** `LevelGenerator` in `Game.LevelTools` grows a tree, scrambles it and returns a level with its solution; it knows nothing about Unity. The window in `Game.Editor` asks it for one level at a time, so the editor stays responsive, and works on a copy until the user saves.

**Tech Stack:** C#, UI Toolkit editor window, NUnit EditMode tests.

**Spec:** [`04-technical-design.md`](../04-technical-design.md), section 6, and [`03-game-design.md`](../03-game-design.md), sections 3, 4, 12 and 14

## Global Constraints

- One energy source. Two sources and bridges come with world 2.
- Only the shapes in `PieceShapes`. At most 7 columns and 11 rows.
- Most pieces start 1–3 taps from the solution, never more; about one in seven starts correct.
- The same settings and seed always give the same level.
- Nothing from this slice ships in a build, except one way to open a level in `GameRoot`.
- One pull request.

## Review Focus

1. **Settings that can never work** (too few cells, symmetry on a tiny board, far too many empty cells): a message, no endless loop. Tasks 1 and 3.
2. **Stopping, closing the window or entering Play Mode while it searches:** nothing hangs, found levels stay. Task 3.
3. **Saving over an existing level by accident:** saving a candidate always makes a new asset; overwriting needs the level to be opened first, and Undo works. Task 3.
4. **Editing a level until it is unsolvable:** the window says so and does not save it into the list. Task 3.
5. **Play from a level that is not saved:** plays exactly what the window shows. Task 2.

---

### Task 1: Generator

**Files:**
- Create in `Game/Assets/_Project/Code/LevelTools/`: `GeneratorSettings.cs`, `LevelGenerator.cs`, `HexRotation.cs`
- Modify: `SolveReport.cs` (near misses counted on first use)
- Test: `Tests/EditMode/LevelGeneratorTests.cs`

**Interfaces:**
- Consumes: `Solver`, `LevelLimits`, `PieceShapes`, `Hex`.
- Produces:

```csharp
public enum BoardShape { Rectangle, Hexagon }
[Serializable] public sealed class GeneratorSettings
{
    public int Columns = 5, Rows = 7;
    public BoardShape Shape;
    public int Symmetry = 1;        // 1, 2 or 3 equal arms around the middle
    public int EmptyCells;
    public string Problem();        // null when a level can exist
}
public sealed class GeneratedLevel { public int Columns, Rows; public Cell[] Cells; public byte[] SolutionTaps; public int Seed; public Board CreateBoard(); }
public static class LevelGenerator { public static GeneratedLevel Create(GeneratorSettings settings, int seed); }  // null when this seed leads nowhere
internal static class HexRotation { public static int Turn(int cell, int centre, int steps, int columns, int rows); }  // −1 outside the board
```

- [ ] **Step 1: Failing tests.**
  - `TurningMatchesTheGrid`: for a centre in an even and in an odd column, the neighbour of a turned cell at side + 1 is the turned neighbour; six steps lead back.
  - `LevelsAreTreesOfAllowedShapes`: 300 seeds over several settings: `SolutionTaps` solve the level, every shape is allowed, the solver never answers `None` or `NotRated`, the number of empty cells is as asked.
  - `ScrambleKeepsTheTapBudget`: no piece needs more than 3 taps, 8–22% need none, and no level starts solved.
  - `SameSeedSameLevel`, `OtherSeedOtherLevel`.
  - `SymmetricSolutionsLookTheSameTurned`: for 2 and 3 arms, turning the solved board by half or a third of a turn gives the same open sides.
  - `ImpossibleSettingsAreExplained`: 1 × 1, 8 columns, symmetry 3 on 3 × 2, more empty cells than pieces.
- [ ] **Step 2:** Run, see them fail. **Step 3: Implement.** Symmetric boards use only cells whose turned copies are on the board too, with the source in the middle. Every growth step is repeated for each arm. Branching steps are twice as likely as others. A board that leaves a free cell unreached is dropped.
- [ ] **Step 4:** Run, all green. Measure how many levels of each tier 60 seconds give for 5 × 7 and 7 × 11. **Step 5:** Commit "Add the level generator".

### Task 2: Play any level

**Files:**
- Modify: `Code/Runtime/GameRoot.cs`
- Create: `Code/Editor/LevelPlayer.cs`
- Test: `GameRootTests.cs`

**Interfaces:**
- Produces: `GameRoot.Open(LevelDefinition level)` (the list position stays), `LevelPlayer.Play(LevelDefinition level)`.

- [ ] **Step 1: Failing test** `OpensALevelThatIsNotInTheList`: shows its board, restart keeps it, and winning continues with the next level of the list.
- [ ] **Step 2–4:** Fail, implement, pass. `LevelPlayer` stores the level as JSON in `SessionState`, opens the game scene after asking to save changes, enters Play Mode and opens the level there; it returns to the previous scene afterwards.
- [ ] **Step 5:** Commit "Play any level from the editor".

### Task 3: Level window

**Files:**
- Create in `Code/Editor/`: `LevelWindow.cs`, `LevelBoardField.cs`, `LevelWindow.uss`
- Modify: `Game.Editor.asmdef` (reference `Game.LevelTools`), `docs/04-technical-design.md`, `README.md`

**Interfaces:**
- Consumes: tasks 1 and 2, `LevelDefinition.Set`.

- [ ] **Step 1: Build the window** (`Tools/Levels`), three columns:
  - **Find:** settings, wanted difficulty (any, easy, medium, whole network, what-if), Find / Stop, and the candidates, hardest first.
  - **Board:** drawn like in the game, start or solution. Left click turns a piece at the start, right click fixes or frees it.
  - **Level:** the report in plain words with the limits, shape palette for replacing a piece, Play, Save (opened level), Save as new (adds it to `Levels.asset`), and the list of levels.
- [ ] **Step 2: Try it** in the editor: find ten levels of each difficulty, stop a search, edit a level until it breaks, undo, play an unsaved level, save it, delete it again. Capture the window and look at it.
- [ ] **Step 3:** Check the review focus lines by hand and record the results in the ledger. Run all tests.
- [ ] **Step 4:** Update the documents, commit "Add the level window". Whole-branch review, then ask the user to try the window (A. Unity Editor test) before the push.
