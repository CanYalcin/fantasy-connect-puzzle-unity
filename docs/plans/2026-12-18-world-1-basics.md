# World 1 Basics Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Everything the game needs before testers can play a row of levels: fixed pieces, the tap hint of level 1, saved progress and an end screen with times and taps.

**Architecture:** `Progress` in `Game.Core` is plain data with the rules for keeping or dropping it. `ProgressStore` in `Game.Runtime` reads and writes it through `SaveFile`. `GameRoot` decides when.

**Tech Stack:** Unity 6000.7, JsonUtility, uGUI, NUnit EditMode tests.

**Spec:** [`03-game-design.md`](../03-game-design.md), sections 3, 6, 7, 8 and 11, and [`04-technical-design.md`](../04-technical-design.md), sections 4 and 9

**Order change:** saving and the end screen were planned for the shell slice. They come first, because testers cannot be expected to play 18 levels in one sitting, and their times are the point of the test. Menu, settings and languages stay in the shell slice. The levels themselves follow in their own pull request.

## Global Constraints

- Local file only; nothing is sent anywhere.
- A save must never be lost to a crash or a full disk, and a broken one must never stop the game.
- Drafts played from the level window never touch the progress.
- No text in the tap hint.

## Review Focus

1. **The app is killed right after a level is solved:** the next start opens the following level. Task 2.
2. **A level was changed by an update while it was half played:** it starts fresh, and everything else is kept. Task 2.
3. **The save file is empty, cut off or from a newer version:** the game starts, using the backup if it is whole. Task 2.
4. **Fewer levels than the saved progress says:** the end screen, no exception. Task 3.
5. **Tapping a fixed piece many times quickly:** it shakes and ends exactly where it was. Task 1.

---

### Task 1: Fixed pieces and the tap hint

**Files:** modify `LineArtBaker.cs`, `LineArt.cs`, `Palette.cs`, `PieceView.cs`, `BoardView.cs`, `GameRoot.cs`, `Piece.prefab`, `Game.unity`; create `Code/Runtime/View/TapHint.cs`; tests in `GameRootTests.cs`.

**Interfaces:** `PieceView.Shake()`; `BoardView.Shake(int cell)`; `TapHint.Show(Vector2 position, float side)`, `Hide()`, `Tick(float deltaTime)`, `bool IsShown`.

- [ ] **Failing tests:** a fixed piece shows its rim and others do not; tapping it ten times leaves the board, the taps and, after a second, its angle unchanged; the hint is shown only on the first level until the first tap that turns a piece, lies on a piece that needs a tap, and is back after a restart without any solved level.
- [ ] Implement: a baked stone ring, a shake of ±8° that fades within 0.3 s, and a ring that pulses over the piece. Run, look at both in Play Mode, commit "Show fixed pieces and the first tap".

### Task 2: Progress and saving

**Files:** create `Code/Core/Progress.cs`, `Code/Runtime/Saving/SaveFile.cs`, `ProgressStore.cs`; modify `LevelSession.cs`, `LevelDefinition.cs`, `GameRoot.cs`, `DevPanel.cs`; tests `ProgressTests.cs`, `SaveFileTests.cs`, `GameRootTests.cs`.

**Interfaces:**

```csharp
[Serializable] public sealed class LevelResult { public string Level; public float Seconds; public int Taps; }
[Serializable] public sealed class Progress
{
    public int Version = 1;  public int NextLevel;
    public string Level;  public int Stamp;  public byte[] Rotations;  public float Seconds;  public int Taps;
    public List<LevelResult> Results;
    public void Store(string level, int stamp, LevelSession session, float seconds);
    public bool Restore(string level, int stamp, LevelSession session, out float seconds);
    public void Solve(int index, string level, float seconds, int taps);
}
// LevelSession: public bool Restore(IReadOnlyList<byte> rotations, int taps);   // false and unchanged when it does not fit
// LevelDefinition: public int Stamp { get; }                                    // changes with the level's content
// SaveFile(string folder, string name): string Load(Func<string, bool> isUsable); bool Save(string text)
// ProgressStore(string folder): Progress Load(); bool Save(Progress progress); void Delete()
```

- [ ] **Failing tests:** rotations, time and taps survive a round trip; a wrong level, stamp, length, value or a turned fixed piece is refused; solving moves on, replaces an older result of the same level and drops the rotations; a missing, empty, cut off or newer file falls back to the backup or a fresh start; a failed write leaves the old file whole; in the scene, a new `GameRoot` with the same store continues where the last one stopped, and a draft changes nothing.
- [ ] Implement; save when a level is solved, on pause, on losing focus and on quitting. A "Reset progress" row in the dev panel. Commit "Save the progress".

### Task 3: End screen

**Files:** create `Code/Runtime/UI/EndScreen.cs`; modify `GameRoot.cs`, `Game.unity`; tests in `GameRootTests.cs`.

- [ ] **Failing tests:** continuing after the last level shows the end screen with time and taps of every level; progress beyond the last level opens it at the start; "Play again" starts at the first level and keeps the results until each level is solved again.
- [ ] Implement with two columns, so that 30 levels fit on one screenshot. Commit "Add the end screen".

### Task 4: On the phone

- [ ] Compile with the Tester profile, build and install it. Kill the app in the middle of a level and after a win, and check that it continues. Measure the frame rate again. Whole-branch review, then the pull request.
