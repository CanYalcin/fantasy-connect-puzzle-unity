# First Playable Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Six levels playable on the test phone, good enough to choose the win rule and to measure frame pacing.

**Architecture:** `Game.Core` holds all rules in plain C# and knows nothing about Unity. `Game.Runtime` turns taps into calls on a `LevelSession` and draws its state. The state changes at once; the view catches up.

**Tech Stack:** Unity 6000.7.0f1, URP 2D, Input System, uGUI with TextMeshPro, NUnit EditMode tests, Unity CLI.

**Spec:** [`04-technical-design.md`](../04-technical-design.md) and [`03-game-design.md`](../03-game-design.md)

**Pull requests:** tasks 1–3 are PR 1 (`feature/core-rules`), tasks 4–7 are PR 2 (`feature/first-playable`).

## Where this fits

| Slice | Result |
|---|---|
| **1. Core rules** (this plan) | Unity project, tested rules |
| **2. First playable** (this plan) | Six levels on the phone, rule test, frame pacing measured |
| 3. Solver | Uniqueness and difficulty |
| 4. Generator and level window | Candidates to curate |
| 5. World 1 | Levels 1–18, played in batches |
| 6. World 2 | Bridges measured, levels 19–30 |
| 7. Shell | Menu, save, settings, English and Turkish |
| 8. Look and sound | Visual identity, magical lines, audio, haptics |
| 9. Tester build | Tester rounds, README, full leak check |

Slices 3–9 get their own plans when their turn comes.

## Global Constraints

- Unity 6000.7.0f1, pinned. Project in `Game/`, all own assets under `Game/Assets/_Project/`.
- `Game.Core` has `noEngineReferences: true`. References: Runtime → Core, DevTools → Runtime and Core.
- `GAME_DEVTOOLS` is defined only in the `Android – Dev` build profile.
- Android: IL2CPP, ARM64, portrait only, 60 fps target, HDR off. Optimized Frame Pacing stays at the template default until task 7.
- Side 0 is up, then clockwise. Cell index = column × rows + row. Odd columns sit half a cell lower.
- No allocation when tapping or recomputing energy.
- English names and comments. No attribution lines in commits. The leak check must pass; never bypass it.

## Review Focus

1. **Two thumbs tap two pieces in the same frame:** both rotate. Task 6.
2. **Five quick taps on one piece:** all five count and the piece ends at the right angle. Task 6.
3. **Taps while the win animation plays:** the board stays solved and no level is skipped. Task 6.
4. **A tall phone, a 16:9 phone and a tablet:** the whole board is visible and nothing overlaps the top bar. Task 5.
5. **Solving the last level:** the game starts again at the first level instead of failing. Task 6.

---

### Task 1: Unity project

**Files:**
- Create: `Game/` (project), five `.asmdef` files under `Game/Assets/_Project/` (`Code/Core`, `Code/Runtime`, `Code/DevTools`, `Code/Editor`, `Tests/EditMode`), `Game/Assets/_Project/Scenes/Game.unity`, build profiles `Android – Dev` and `Android – Tester`
- Modify: `.gitignore`
- Test: `Game/Assets/_Project/Tests/EditMode/ProjectSettingsTests.cs`

**Interfaces:**
- Produces: assemblies `Game.Core`, `Game.Runtime`, `Game.DevTools`, `Game.Editor`, `Game.Tests`; test command used by every later task:
  `unity command test run --mode editor --project-path Game --timeout 300`

- [ ] **Step 1: Accept the editor terms.** Only after the user's explicit yes: `unity terms accept` for 6000.7.0f1. Without it the editor stops at a dialog.
- [ ] **Step 2: Add the Unity rules to `.gitignore`,** taken from the author's previous project and anchored to `/Game/` (`Library`, `Temp`, `Obj`, `Build`, `Builds`, `Logs`, `UserSettings`, `MemoryCaptures`, `Recordings`), plus `*.csproj`, `*.sln`, `*.slnx`, `*.unitypackage`. Remove the closing note about Unity rules.
- [ ] **Step 3: Create the project.**

```bash
unity projects create Game --output-dir . --editor-version 6000.7.0f1 --template 2d --bare --no-cloud --format json
unity pipeline install --project-path Game
unity open Game
```

Expected: `unity status --project-path Game` reports ready; `git status` lists nothing from `Library/`.

- [ ] **Step 4: Add the assembly definitions.** `Game.Core` with `noEngineReferences: true`; `Game.DevTools` with define constraint `GAME_DEVTOOLS`; `Game.Tests` editor-only, referencing Core and Runtime.
- [ ] **Step 5: Write the failing settings test.**

```csharp
[Test] public void AndroidIsPortrait64BitIl2Cpp()
{
    Assert.That(PlayerSettings.defaultInterfaceOrientation, Is.EqualTo(UIOrientation.Portrait));
    Assert.That(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android), Is.EqualTo(ScriptingImplementation.IL2CPP));
    Assert.That(PlayerSettings.Android.targetArchitectures, Is.EqualTo(AndroidArchitecture.ARM64));
}
[Test] public void HdrIsOffInEveryPipelineAsset()
{
    foreach (string guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
        Assert.That(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid)).supportsHDR, Is.False);
}
[Test] public void DevToolsDefineIsNotProjectWide() =>
    Assert.That(PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android), Does.Not.Contain("GAME_DEVTOOLS"));
```

- [ ] **Step 6:** Run the tests. Expected: the first two fail on the template's defaults.
- [ ] **Step 7: Apply the settings.** Also: product name `CircuitPuzzle`, application id `com.canyalcin.connectpuzzle.prototype`, Input System only, the two build profiles, scene `Game.unity` first in the build. Remove unused template packages (Visual Scripting, Timeline, Multiplayer Center, if present).
- [ ] **Step 8:** Run the tests. Expected: PASS, and no errors in `unity command console status`.
- [ ] **Step 9:** Commit "Add the Unity project", after checking that no generated folder is staged and every asset has its `.meta`.

### Task 2: Hex grid

**Files:**
- Create: `Game/Assets/_Project/Code/Core/Hex.cs`
- Test: `Game/Assets/_Project/Tests/EditMode/HexTests.cs`

**Interfaces:**
- Produces: `static class Hex`: `const int Sides = 6`; `int Opposite(int side)`; `byte Rotate(byte sides, int steps)`; `int Neighbour(int cell, int side, int columns, int rows)`, −1 outside the board.

- [ ] **Step 1: Write the failing tests.**

```csharp
[TestCase(0b001011, 1, 0b010110)]
[TestCase(0b100000, 1, 0b000001)]
[TestCase(0b001011, 6, 0b001011)]
public void RotatesClockwise(int sides, int steps, int expected) =>
    Assert.That(Hex.Rotate((byte)sides, steps), Is.EqualTo(expected));

// 3 × 3 board. Cell 4 is the middle of the odd column, cell 0 the top of an even one.
[TestCase(4, 0, 3)] [TestCase(4, 1, 7)] [TestCase(4, 2, 8)] [TestCase(4, 3, 5)] [TestCase(4, 4, 2)] [TestCase(4, 5, 1)]
[TestCase(0, 0, -1)] [TestCase(0, 1, -1)] [TestCase(0, 2, 3)] [TestCase(0, 3, 1)] [TestCase(0, 4, -1)]
public void FindsNeighbours(int cell, int side, int expected) =>
    Assert.That(Hex.Neighbour(cell, side, 3, 3), Is.EqualTo(expected));

[Test] public void NeighboursAgree()
{
    for (int cell = 0; cell < 77; cell++)
        for (int side = 0; side < Hex.Sides; side++)
        {
            int other = Hex.Neighbour(cell, side, 7, 11);
            if (other >= 0) Assert.That(Hex.Neighbour(other, Hex.Opposite(side), 7, 11), Is.EqualTo(cell));
        }
}
```

- [ ] **Step 2:** Run. Expected: compile error, `Hex` does not exist.
- [ ] **Step 3:** Implement `Hex`.
- [ ] **Step 4:** Run. Expected: PASS.
- [ ] **Step 5:** Commit "Add the hex grid".

### Task 3: Board, energy and win rules

**Files:**
- Create in `Game/Assets/_Project/Code/Core/`: `Cell.cs`, `Board.cs`, `EnergyFlow.cs`, `Rules.cs`, `LevelSession.cs`
- Test: `Game/Assets/_Project/Tests/EditMode/EnergyFlowTests.cs`, `RulesTests.cs`, `LevelSessionTests.cs`, helper `Boards.cs`

**Interfaces:**
- Consumes: `Hex`.
- Produces:

```csharp
public enum EnergyType : byte { None, Sun, Moon }
public enum CellKind : byte { Empty, Channel, Rune, Source, Bridge }
[Serializable] public struct Cell { public CellKind Kind; public byte Sides; public byte SecondSides; public EnergyType Type; public bool Fixed; }

public sealed class Board
{
    public Board(int columns, int rows, IReadOnlyList<Cell> cells); // throws ArgumentException if the count is wrong
    public int Columns { get; }  public int Rows { get; }  public int Count { get; }
    public Cell this[int cell] { get; }
    public int Neighbour(int cell, int side);
    public int RotationOf(int cell);               // 0–5
    public byte SidesOf(int cell, int channel);    // rotated; channel 1 only on bridges
    public bool Rotate(int cell);                  // false on empty and fixed cells
    public void ResetRotations();
}
public sealed class EnergyFlow
{
    public EnergyFlow(Board board);                // allocates once
    public void Recompute();
    public EnergyType TypeOf(int cell, int channel);
    public int DistanceOf(int cell, int channel);  // −1 without energy
    public bool IsTied(int cell, int channel);
    public bool SparksAt(int cell, int side);
    public bool HasShortCircuit { get; }  public int MaxDistance { get; }
}
public enum WinRule { NoOpenEnds, RunesOnly }
public static class Rules
{
    public static bool IsOpenEnd(Board board, int cell, int side);
    public static bool IsLit(Board board, EnergyFlow flow, int rune);
    public static bool IsSolved(Board board, EnergyFlow flow, WinRule rule);
}
public enum TapResult { Ignored, Locked, Rotated, Solved }
public sealed class LevelSession
{
    public LevelSession(Board board, WinRule rule);
    public Board Board { get; }  public EnergyFlow Flow { get; }
    public bool IsSolved { get; }  public int Taps { get; }
    public TapResult Tap(int cell);                // Ignored outside the board, on empty cells and after the win
    public void Restart();
}
```

A tied channel conducts nothing: pieces behind it stay dark. A source always keeps its own type.

- [ ] **Step 1: Write the helper.** `Boards.Column(params Cell[])` builds a one-column board; `Boards.Sun(sides)`, `Moon(sides)`, `Pipe(sides)`, `SunRune(sides)`, `MoonRune(sides)`, `Bridge(first, second)` build cells. In a column, 8 opens down, 1 opens up, 9 both.
- [ ] **Step 2: Write the failing tests.**

| Test | Board | Assertions |
|---|---|---|
| `EnergyReachesConnectedPieces` | column `Sun(8) Pipe(9) SunRune(1)` | types Sun, distances 0, 1, 2; solved under both rules |
| `TurnedPieceCutsTheFlow` | same, cell 1 rotated once | cell 2: type None, distance −1; not solved under either rule |
| `NetworksMeetOnASide` | `Sun(8) Pipe(9) Pipe(9) Moon(1)` | cell 1 Sun, cell 2 Moon; `SparksAt(1, 3)` and `SparksAt(2, 0)`; no tie; not solved |
| `NetworksMeetOnAPiece` | `Sun(8) Pipe(9) Pipe(9) Pipe(9) Moon(1)` | cell 2 tied, type None; `HasShortCircuit` |
| `NothingPassesATie` | 3 × 5 board, the column above in column 1, its middle piece also opens side 1 to a rune | that rune has distance −1 |
| `RuneNeedsItsOwnType` | `Sun(8) MoonRune(1)` | `IsLit` false; not solved |
| `OpenEndBlocksOnlyTheDefaultRule` | `Sun(8) Pipe(11) SunRune(1)` | `RunesOnly` solved, `NoOpenEnds` not; `IsOpenEnd(1, 1)` true |
| `DarkPiecesBlockTheDefaultRule` | `Sun(8) SunRune(1) Pipe(8) Pipe(1)` | no open ends, `NoOpenEnds` not solved |
| `BridgeKeepsChannelsApart` | 3 × 3, cell 4 `Bridge(9, 18)`, cell 3 `Sun(8)`, 5 `SunRune(1)`, 7 `Moon(16)`, 2 `MoonRune(2)` | channel 0 Sun, channel 1 Moon; solved |
| `RecomputeAllocatesNothing` | full 7 × 11 board | `Is.Not.AllocatingGCMemory()` |
| `FixedPieceIsLocked` | fixed `Pipe(9)` | `Tap` returns `Locked`, `Taps` stays 0 |
| `TapSolves` | `Sun(8) Pipe(36) SunRune(1)` | first tap `Solved`, `Taps` 1, next tap `Ignored` |
| `RestartGoesBack` | same, after solving | rotations 0, `Taps` 0, not solved |

- [ ] **Step 3:** Run. Expected: compile errors for the missing types.
- [ ] **Step 4:** Implement the five files. `EnergyFlow` is a breadth-first search over channel nodes (cell × 2 + channel) that starts from all sources and finishes one distance before the next, so that ties are found.
- [ ] **Step 5:** Run. Expected: PASS.
- [ ] **Step 6:** Update the README status line to "Rules implemented; first playable next." Commit "Add the board, energy and win rules". Then push and open PR 1. Manual tests: none, there is nothing to see yet.

### Task 4: Level assets

**Files:**
- Create: `Code/Runtime/Levels/LevelDefinition.cs`, `LevelList.cs`; `Content/Levels/Pair1A.asset` … `Pair3B.asset`, `Content/Levels.asset`
- Test: `Tests/EditMode/LevelTests.cs`

**Interfaces:**
- Produces: `LevelDefinition : ScriptableObject` with `int Columns`, `int Rows`, `Cell[] Cells`, `byte[] SolutionTaps`, `Board CreateBoard()`; `LevelList : ScriptableObject` with `LevelDefinition[] Levels`.

- [ ] **Step 1: Write the failing tests,** each over every level in `Levels.asset`:
  - `SolutionTapsSolveTheLevel`: apply `SolutionTaps` with `Session.Tap`; the last tap returns `Solved` under `NoOpenEnds`.
  - `LevelDoesNotStartSolved`.
  - `OnlyAllowedShapes`: every `Sides` is a rotation of 1, 3, 5, 9, 21, 11 or 23.
  - `FitsTheBoardLimit`: at most 7 columns and 11 rows.
- [ ] **Step 2:** Run. Expected: FAIL, `Levels.asset` is missing.
- [ ] **Step 3:** Add both classes. Create the assets from [`2026-12-18-first-playable-levels.json`](2026-12-18-first-playable-levels.json) with a one-off `unity command script eval`; the script is not kept. `start` 0 = empty; the `source` cell = `Source`; other one-sided pieces = `Rune`; the rest = `Channel`; every type is Sun.
- [ ] **Step 4:** Run. Expected: PASS.
- [ ] **Step 5:** Commit "Add the first six levels".

### Task 5: Board on screen

**Files:**
- Create: `Code/Core/HexLayout.cs`, `Code/Editor/LineArtBaker.cs`, `Code/Runtime/Board/LineArt.cs`, `PieceView.cs`, `BoardView.cs`; baked sprites under `Art/Lines/`, prefab `Prefabs/Piece.prefab`
- Test: `Tests/EditMode/HexLayoutTests.cs`, `LineArtTests.cs`

**Interfaces:**
- Consumes: `LevelSession`, `LevelDefinition`.
- Produces:
  - `readonly struct HexLayout(int columns, int rows, float width, float height)` with `float Side`, `(float X, float Y) CentreOf(int cell)`, `int CellAt(float x, float y)` (−1 outside); origin in the middle of the area, y up.
  - `LineArt : ScriptableObject` with `Sprite Find(byte sides, out int steps)`.
  - `BoardView.Show(LevelSession session, Rect area)`, `BoardView.Refresh(int tappedCell)`, `int CellAt(Vector2 world)`, `IEnumerator PlayWin()`.

- [ ] **Step 1: Write the failing tests.**
  - `EveryCentreFindsItsCell`: 7 × 11 and 5 × 7 boards.
  - `PointsOutsideTheBoardFindNothing`.
  - `BoardFillsTheAreaWithoutLeavingIt` for areas 344 × 560, 377 × 700 and 768 × 1000: every hex corner lies inside, and one of the two dimensions is filled to within 1%.
  - `CellsStayTouchable`: 7 × 11 in 344 × 660 gives a cell at least 48 high and 48 wide.
  - `EveryAllowedShapeHasASprite`: for all 6 rotations of the seven shapes, rotating the found sprite's mask by `steps` gives the requested sides.
- [ ] **Step 2:** Run. Expected: compile errors.
- [ ] **Step 3:** Implement `HexLayout` (side = min(width / (1.5 × columns + 0.5), height / (√3 × (rows + 0.5)))) and `LineArt`.
- [ ] **Step 4: Bake the art.** `LineArtBaker` (menu `Tools/Bake Line Art`) writes white 256 × 256 sprites: hex tile, fixed rim, one line per shape (solid core, soft glow), rune, sun source, moon source, spark. Two-sided pieces are curves through the centre, others meet in the centre. One sprite material for all.
- [ ] **Step 5:** Implement the views. Dim and powered differ by sprite colour only. Rotation eases over 0.12 s toward the total number of taps, so it never turns backwards. New energy appears in order of distance, the whole wave within 0.25 s; lost energy disappears at once.
- [ ] **Step 6:** Run. Expected: PASS.
- [ ] **Step 7:** Show `Pair2A` in Play Mode, capture the Game view at 1080 × 2340 and look at it: every connection meets its neighbour at the side's middle.
- [ ] **Step 8:** Commit "Draw the board".

### Task 6: Game loop

**Files:**
- Create: `Code/Runtime/GameRoot.cs`, `Code/Runtime/Input/TapReader.cs`, `Code/Runtime/UI/SafeAreaFitter.cs`, `Code/DevTools/DevPanel.cs`
- Modify: `Scenes/Game.unity`
- Test: `Tests/EditMode/GameRootTests.cs`

**Interfaces:**
- Consumes: everything above.
- Produces: `GameRoot` with `int LevelIndex`, `LevelSession Session`, `WinRule Rule`, `void Tap(int cell)`, `void Restart()`, `void Continue()`, `void SetRule(WinRule rule)` (restarts the level), `void Open(int index)`, `bool CanContinue`.

- [ ] **Step 1: Write the failing tests.**
  - `FiveQuickTapsAllCount`: five `Tap` calls on one piece without a frame between them; rotation 5, and the view's target angle is −300°.
  - `TapsDuringTheWinChangeNothing`: solve, call `Tap` and `Continue` at once; same level, still solved. After the win animation, one `Continue` moves on by exactly one level.
  - `LastLevelContinuesWithTheFirst`.
  - `ChangingTheRuleRestartsTheLevel`.
- [ ] **Step 2:** Run. Expected: compile errors.
- [ ] **Step 3:** Implement. `TapReader` returns every touch that began this frame (all `Touchscreen` touches, else the mouse), so two thumbs both count. `GameRoot` sets `Application.targetFrameRate = 60`.
- [ ] **Step 4: Scene.** Top bar inside the safe area with "Level N" and a Restart button, both at least 48 dp high; the board area is the rest. Solving shows "Tap to continue" after the wave.
- [ ] **Step 5: `DevPanel`** (Dev profile only): frames per second, rule switch, previous and next level, time and taps of the current level.
- [ ] **Step 6:** Run all tests. Expected: PASS. Compile once with `Android – Tester` active, then switch back.
- [ ] **Step 7:** Play one level in the editor from start to finish, with captures at 1080 × 2340, 1080 × 1920 and 1600 × 2560. Nothing is cut off or overlaps.
- [ ] **Step 8:** Commit "Make the levels playable".

### Task 7: Phone, frame pacing and the rule test

**Files:**
- Modify: `docs/04-technical-design.md` (section 8 results), `docs/03-game-design.md` (chosen rule), `ProjectSettingsTests.cs` (pins the measured setting)

- [ ] **Step 1:** Ask the user to connect the Redmi Note 8 Pro. Verify the model with `adb` before installing; use `install -r` only.
- [ ] **Step 2: Measure.** Two Dev builds, Optimized Frame Pacing on and off, otherwise identical. Each: 5 minutes of play in portrait on `Pair1A` with constant tapping, frame times from `dumpsys SurfaceFlinger --latency`. Record frames per second, late frames and main-thread time, and check in the profiler that a tap allocates nothing.
- [ ] **Step 3:** Keep the better setting, add it to `ProjectSettingsTests`, and write the numbers into section 8.
- [ ] **Step 4: Rule test.** The user plays A levels with "no open ends" and B levels with "all runes lit only". A second tester swaps the two, so a difference between levels does not look like a difference between rules. Questions: which version was more fun, which felt finished, was anything confusing?
- [ ] **Step 5:** The user decides on the rule. Record it in the game design.
- [ ] **Step 6:** Decide with the user whether Unity 6.7 stays (editor hangs, broken imports, build problems so far).
- [ ] **Step 7:** Update the README status, commit "Record the first device measurements and the win rule", push and open PR 2.
