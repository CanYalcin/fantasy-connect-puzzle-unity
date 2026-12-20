# Technical Design (Prototype)

Date: 2026-12-18
Status: Agreed. Game rules and content: [`03-game-design.md`](03-game-design.md).

## 1. Key decisions

| Decision | Options considered | Chosen | Why |
|---|---|---|---|
| Rules code | plain C# core with a thin Unity view / logic inside MonoBehaviour cells | **Plain C# core** | The game, solver, generator and tests run the same rules. Two copies of the rules could drift apart, and the solver would approve levels the game cannot win. |
| Engine | Unity 6.3 LTS / 6.7 LTS | **6.7 LTS (6000.7)** | New project, so upgrade problems do not apply; longer support. It is a first release, but caused no trouble in the first two slices. |
| Hex orientation | flat-top / pointy-top | **Flat-top** | With 7 columns on a 360 dp phone, cells are about 62 × 54 dp. Pointy-top gives 46 dp, below the 48 dp touch minimum. |
| Scenes | one / menu and level | **One** | No loading between levels. |
| Level storage | ScriptableObject / text files | **ScriptableObject** | No parser and no extra format; editable in the Inspector. |
| HDR | on / off | **Off** | No bloom: glow is baked into the sprites. HDR costs an extra render target and a copy per frame on mobile GPUs. |
| Optimized Frame Pacing | on / off | **Off** | Measured on the test phone, see section 8. |

## 2. Foundation

- URP with the 2D Renderer, unlit sprites. No post-processing, 2D lights or shadows.
- uGUI with TextMeshPro for screens; the board is drawn with sprites in world space.
- Input System package.
- Android: IL2CPP, ARM64, portrait only, 60 frames per second on every screen (see section 8).
- iOS-ready: no platform code outside two small classes (haptics, frame rate), safe areas respected, several aspect ratios.
- New 6.7 projects enter Play Mode without a domain reload, so any static state needs an explicit reset. The design has one static entry point at most.
- Not used: dependency-injection container, event bus, Addressables, tween library, analytics.
- Adapted from the author's previous project: safe save file with backup, EN/TR text table, font asset, safe-area handling, Dev/Tester build profiles.

### Layout

```
docs/
Game/                      Unity project
  Assets/_Project/
    Code/Core/             Game.Core        rules, no UnityEngine
    Code/LevelTools/       Game.LevelTools  solver and generator, editor only, no UnityEngine
    Code/Runtime/          Game.Runtime     view, screens, save, audio
    Code/DevTools/         Game.DevTools    Dev build profile only
    Code/Editor/           Game.Editor      level window, art baking
    Tests/EditMode/        Game.Tests
    Content/ Localization/ Prefabs/ Scenes/ Art/ Audio/ Fonts/
  Assets/Settings/         render pipeline assets and build profiles
```

`Core` and `LevelTools` set `noEngineReferences`, so the compiler rejects Unity calls there. References point one way: Runtime → Core, LevelTools → Core, Editor → all of them.

## 3. Core rules

- **Piece:** a 6-bit mask of open sides, side 0 up and then clockwise. Rotating once is a 1-bit rotation of the mask. A bridge holds two masks, one per channel.
- **Board:** cells in odd-column offset order. Each cell is empty or has a mask, a kind (channel, rune, source, bridge), an optional energy type and a fixed flag.
- **Energy flow:** breadth-first search from all sources at once, over channels rather than cells, so a bridge is two independent nodes. The result per channel is its type and its distance from the source. Distance also drives the energy wave.
- **Short circuit:** each channel takes the type of its nearest source. Where two types meet, the shared side sparks. If both arrive at the same distance, the piece itself sparks and belongs to neither.
- **Win:** no open ends, no sparks, every channel powered, every rune lit by its own type.

**A useful property.** A level cut from one tree of N channels has exactly 2(N − 1) open sides. If all N channels are connected and no end is open, those sides can only form a tree. So a board solved under the "no open ends" rule never contains a loop, and the solver may rule loops out. With two sources the same holds for two separate trees.

N counts channels, not pieces: a branch that crosses its own tree over a bridge closes a ring of cells without closing a loop of channels. The solver therefore joins channels.

## 4. Runtime

1. A tap is turned into a cell with hex arithmetic. No colliders.
2. The board rotates the piece at once and recomputes the energy flow.
3. The view animates toward the new state. Further taps apply immediately and extend the rotation, so none are lost.
4. On a win, input stops, the wave plays, and the next tap loads the next level.

The state is always ahead of the animation, never waiting for it. Screens are panels in the same scene.

**Drawing.** An editor script bakes every sprite from distance functions: the stone tile with its relief, and for each piece shape a line and its glow. The sprites are white or grey and get their colour from a palette, so all pieces share one material and one atlas page and batch together. Each kind of stone is one palette asset, and the level list says which levels use it.

**Save.** One JSON file: next level, rotations of the level in progress with that level's id, time and taps per level. The settings are a second file of the same kind. If the id no longer matches the level, only the rotations are dropped. The game continues at the first level without a result, so a level added by an update is not skipped, even after "Play again".

## 5. Solver

Each piece keeps its set of possible orientations. Deductions shrink these sets until every piece is settled.

| Tier | Reasoning | Example |
|---|---|---|
| 1 | Certain neighbour | The border or a settled neighbour leaves one orientation. |
| 2 | Partial knowledge | The piece is open, but every remaining orientation closes this side. |
| 3 | Whole network | No loops, no closed-off part, the two energies never join. |
| 4 | What-if | Assume an orientation, deduce, and drop it on a contradiction. |

- **Uniqueness:** after deduction, search the remaining orientations and stop at the second solution.
- **Difficulty** is reported as two numbers:
  1. The highest tier needed, with the number of whole-network steps (before the first what-if) and the number of what-ifs for a player who always picks the most useful one.
  2. **Near misses per piece:** arrangements in which only two connection ends do not fit. They look almost solved but need a large part undone. Counted exactly with a dynamic program that places the pieces one by one along the shorter side of the board.
- **Limits for shipped levels:** one well-chosen what-if must be enough, at most 16 near misses per piece, and no way to light all runes with pieces left over. The first two limits are calibrated with testers. A test holds every shipped level to them.
- **Why count the best what-if?** A first version counted what-ifs in the order of the cells, and turning a board by 180° could change the result from 1 to 5. The best choice depends only on the puzzle. It also fits the playtest: one what-if is enough for all levels the player enjoyed, and only level 9 needs two.
- **Boards that are no trees** are named as such and not rated. The game would accept some of them, with a loop in them.

**How the solver was checked:**
- Against full enumeration judged by the game's own rules: 14,577 random boards of 9 to 16 cells, with one to three sources, bridges, empty cells and wrongly fixed pieces. A separate review repeated this with its own program on 37,900 boards.
- Against the throwaway script of section 7, which shares no code with it: 393 boards up to 7 × 11 and the nine playtest levels gave the same uniqueness, tier and whole-network steps. Near misses were compared up to 5 × 7 and on the nine levels.
- **Speed:** a full report takes about 3 ms for 5 × 7 and 75 ms for 7 × 11, in the editor.

## 6. Generator

1. Grow a tree from each source. A branch is added only if the piece keeps an allowed shape.
2. Put runes on the leaves.
3. For symmetric boards, repeat every growth step 2 or 3 times around the centre. Rotational symmetry keeps the piece shapes intact; mirroring would not.
4. Scramble: most pieces start 1–3 taps away. About one in seven starts correct, otherwise "no piece is right yet" becomes a clue.
5. Discard boards with several solutions or above the limits, and sort the rest by difficulty.
6. List the candidates in the editor window for curation.

A branch may pass straight through an existing straight piece, which turns it into a bridge. With two energies, the smaller network grows first until it has caught up, and neither ends with less than a third of the channels. With two arms, each arm gets its own energy, and the cell in the middle stays empty.

**Level window** (`Tools/Levels`): finds levels of a wanted difficulty, shows the rating, edits cells, plays any level with one click and keeps the playing order. It works on a draft: a level changes only when it is saved, and one outside the limits cannot be saved. Changes to the playing order apply at once and can be undone.

**Yield:** usable levels within the limits after 15 seconds of searching in the editor:

| Board | Usable levels |
|---|---|
| 5 × 7 | 2,985 |
| 6 × 8 | 737 |
| 7 × 11 | 145 |
| Hexagon with 37 cells, three arms | 424 |
| 7 × 10, two arms | 134 |

Every difficulty appears in each row.

**Time box:** one pull request for the solver, one for the generator.

## 7. What was measured first

A throwaway script (not in the repository) generated random hex boards before this design was written. Its solver agreed with a full enumeration on about 1,600 small boards.

**Piece shapes matter most.** Full 7 × 11 boards, one source, 2,000 boards per row:

| Fork | Four-way | Unique | Solvable with tier 1 alone |
|---|---|---|---|
| `000111` | `011011` | 99% | 79% |
| `001011` | `011011` | 99.5% | 42% |
| `001011` | `001111` | 98% | 36% |
| **`001011`** | **`010111`** | **73%** | **8%** |

- The chosen pair avoids the "fill in from the border" problem. Discarding the 27% with several solutions is cheap.
- Empty cells make boards easier: 16 of them raised tier-1 boards from 42% to 90% (second row's shapes).
- 20,000 full-size boards (all shapes with 1–4 sides allowed) took 12 s. About 160 were hard without needing a what-if.
- Rotationally symmetric boards of 37 pieces stayed unique in 65–86% of cases and were about as hard: 23–24% fell to tier 1 alone, against 18% without symmetry.

**First playtest** (one player, on a phone, nine generated levels):

| Level | Pieces | Tier | Near misses per piece | Time |
|---|---|---|---|---|
| 1 | 35 | 3 | 14 | 3:27 (first level played) |
| 2 | 35 | 4 | 5 | 2:20 |
| 3 | 35 | 4 | 11 | 2:08 |
| 4 | 48 | 3 | 10 | 1:29 |
| 5 | 48 | 4 | 7 | 1:59 |
| 6 | 63 | 4 | 16 | 3:19 |
| 7, symmetric | 37 | 1 | 5 | 1:06 |
| 8, symmetric | 37 | 3 | 8 | 1:08 |
| 9, symmetric | 37 | 4 | **32** | about 15 min, six attempts |

The tiers rated level 9 like level 3. Near misses were added because they set it apart. With one player and nine levels this is a lead, not a proof.

**Second playtest** (the same player, world 1 on a phone; levels 1–3 are left out because their times come from a second round):

| Level | Pieces | Hardest step | Near misses per piece | Time | Taps / fewest |
|---|---|---|---|---|---|
| 4 | 25 | Network | 7.1 | 0:55 | 1.6 |
| 5, symmetric | 19 | Certain | 4.9 | 0:18 | 1.0 |
| 6 | 30 | Network | 8.8 | 0:54 | 1.7 |
| 7 | 35 | Network | 7.5 | 1:24 | 1.6 |
| 8 | 37 | What-if | 8.5 | 2:07 | 2.3 |
| 9, symmetric | 33 | Certain | 5.8 | 0:59 | 1.5 |
| 10 | 42 | What-if | 9.4 | 2:12 | 2.0 |
| 11, symmetric | 37 | Network | 10.1 | 2:44 | 3.2 |
| 12 | 48 | What-if | 9.1 | 1:22 | 1.2 |
| 13, symmetric | 45 | Certain | 6.1 | 2:30 | 2.7 |
| 14 | 54 | What-if | 8.7 | 2:03 | 1.7 |
| 15 | 63 | What-if | 12.1 | 2:29 | 1.8 |
| 16, symmetric | 59 | Network | 9.3 | 1:15 | 1.2 |
| 17 | 70 | What-if | 15.2 | 3:52 | 2.6 |
| 18, symmetric | 73 | Network | 11.0 | 6:38 | 3.5 |

- All levels were called very enjoyable, the finale most.
- Time follows the number of pieces (rank correlation 0.74) and near misses per piece (0.67) much better than the hardest step (0.35).
- Symmetry did not make levels quicker. Breather 13 took longer than the hard level 12. What makes a breather is a small board.
- Still one player, so these are leads to check with the testers.

**Third playtest** (the same player, world 2). The player was watching something else meanwhile, so only taps are compared, as a multiple of the fewest possible:

| Level | 19 | 20 | 21 | 22 | 23 | 24 | 25 | 26 | 27 | 28 | 29 | 30 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Taps / fewest | 1.3 | 1.7 | 1.9 | **2.7** | 1.2 | 1.7 | 1.9 | 1.2 | 1.5 | **2.6** | 1.4 | 2.0 |

- The two that took the most attempts, 22 and 28, need a what-if and have no bridge. That fits the measurement below. The small levels 19, 23 and 26 took the fewest.
- Level 30 was replaced after this test, because the two energies could never meet in it.

**First test with other players** (world 1, four people; the first version of its levels):

| Player | Finished | Time | Taps / fewest | Would go on |
|---|---|---|---|---|
| A, plays such games regularly | yes | 33 min | 2.3 | yes |
| B, likes puzzles, rarely on a phone | yes | 45 min | 2.9 | yes |
| C, rarely plays puzzles | yes | 59 min | 2.5 | yes |
| D, plays shooters only, not the audience | stopped at level 8 | – | – | no |

- **All runes lit, but not solved.** Player B could light every rune with two pieces left over and found that the most annoying part of the game. The open sides of a level are just enough for one tree per source, so this can only happen when every piece left over has two sides and the rest fits together without them. That can be checked exactly, and takes about 1 ms. It was possible in 8 of 30 levels and is possible in 22–35% of generated ones. Those levels were replaced, and the limits now rule such levels out.
- **Level 3** cost player A 5.9 times the fewest taps, and D got stuck there. It is smaller now.
- **Level 6**, the first with fixed pieces, cost A, B and C 4 to 5.6 times the fewest taps, more than any other level. It also allowed the case above. It is easier now.
- **Levels 16 and 17** bored player B after a large level 15. Level 16 is a smaller board now.
- **Level 18** was the hardest for A and C and was still called fun by B.
- **One colour** for a whole world was the only thing that bored player A. This belongs to the visual work.
- Across A, B and C the median time follows near misses per piece (rank correlation 0.84) and the number of pieces (0.81) best, then the hardest step (0.72).
- An undo button or turning the other way was suggested once. Not planned: six taps bring a piece back.

**Two energies and bridges** (800 to 10,000 generated boards per row; the hardest step is given as a share of the unique boards):

| Board | Energies | Bridges | Unique | Certain | Partial | Network | What-if |
|---|---|---|---|---|---|---|---|
| 7 × 7 | 1 | 0 | 79% | 17% | 57% | 11% | 15% |
| 7 × 7 | 1 | 4 | 85% | 32% | 56% | 5% | 7% |
| 7 × 7 | 2 | 0 | 79% | 19% | 55% | 18% | 8% |
| 7 × 7 | 2 | 2 | 82% | 25% | 57% | 13% | 5% |
| 7 × 7 | 2 | 4 | 85% | 35% | 53% | 10% | 2% |
| 7 × 11 | 1 | 0 | 72% | 9% | 56% | 15% | 21% |
| 7 × 11 | 1 | 4 | 78% | 11% | 65% | 10% | 14% |
| 7 × 11 | 2 | 0 | 72% | 6% | 54% | 22% | 18% |
| 7 × 11 | 2 | 2 | 72% | 9% | 61% | 19% | 11% |
| 7 × 11 | 2 | 4 | 76% | 12% | 63% | 17% | 8% |

- **Bridges make boards easier to reason about.** A bridge has only three orientations and four open sides, so it settles its neighbours. Near misses drop as well: on 5 × 7 boards the median of all unique boards falls from 7.9 per piece to 5.5 with four bridges. How much harder a bridge is to see is for players to say.
- **A second energy moves difficulty** from what-ifs to the whole network: the two networks must not join.
- **Many bridges are rare.** With two energies, 71% of the seeds give a 5 × 7 board without bridges, 28% with two and 3% with four. On 7 × 11 it is 64%, 61% and 38%.
- **Most bridges cross their own network.** With two energies and two bridges, a separate review counted 16% on 7 × 11 and 25% on 7 × 7 that carry both.
- **For the levels:** one or two bridges each, so that they add variety without giving the solution away. The hardest levels of world 2 are those with few or no bridges. A second energy alone does not make a board harder: what-ifs become rarer.

## 8. Performance

**Target:** 60 fps on the Redmi Note 8 Pro in portrait, under 1% late frames, no memory allocation when tapping or when energy flows.

Profiling starts with the first playable build:

1. **Frame pacing test (done, results below):** two builds, Optimized Frame Pacing on and off. In the author's previous project it caused stutter in portrait on this phone, and no source shows a fix in 6.7, so it was measured instead of assumed. A 120 Hz phone was tested later (results below); a 90 Hz phone has not been.
2. **Heaviest scene (done):** a full 7 × 11 board with two energies. Measured again with the final look and sound.
3. **Heat (done):** one long session. Had the phone warmed up, the frame rate would have been lowered while nothing moves, since players think for long stretches.

When something is slow: look up known causes and read the profiler first, then experiment. Results are recorded in this document.

### Results: 120 Hz screen, 2026-12-20

Redmi Note 12 Pro, Android 13, screen set to 120 Hz, Dev build, level 30, eight taps per second. Two runs of 43 seconds each, given as run 1 / run 2:

| | Frames per second | Frames a refresh or more early or late | Processor, share of one core |
|---|---|---|---|
| Before: 60 frames on a 120 Hz screen | 60 / 60 | 187 / 141 of 2,590 | 76% / 76% |
| 120 frames on a 120 Hz screen | 120 / 120 | 3 / 2 of 4,960 | 120% / 123% |
| **60 frames on a 60 Hz screen** | 60 / 60 | **1 / 0** of 2,600 | 76% / 79% |

- **The problem:** the average was right, but 5–7% of the frames came a refresh (8 ms) early or late, up to 10% in longer runs. Unity keeps to 60 frames with a software timer, and a 120 Hz screen shows every small error of it. A 60 Hz screen hides them.
- **The solution:** the game asks Android for a 60 Hz screen while it is open. The phone returns to 120 Hz as soon as the player leaves.
- **Why not 120 frames:** it is just as even, but needs about 60% more processor time, in a game where the player mostly thinks.
- **Why not Optimized Frame Pacing:** it costs frames on the main test phone, see below.
- **Limits:** one phone. Android may ignore the request; the game then runs as before.

### Results: heat, 2026-12-20

Same phone, Dev build with the final look and sound, level 30 (two energies, 72 pieces), eight taps per second for 17 minutes, full brightness, on a USB cable:

| | Start | Minute 2 | End |
|---|---|---|---|
| Battery | 32.2 °C | 31.8 °C | 31.5 °C |
| Case, as the phone reports it | 36.9 °C | 35.8 °C | 35.6 °C |
| Processor | 46.9 °C | 40.9 °C | 40.7 °C |

- **Frames:** 59.99 per second on average, 2 late ones among the 59,624 checked.
- **The phone does not warm up** and never reported thermal throttling. It was warmest at the start, right after the installation. The frame rate stays at 60 all the time; lowering it would add code without a benefit.
- **Limits:** one phone, and the cable was connected, so battery use was not measured.

### Results: both energies, 2026-12-18

Same phone and build type, 62 seconds at eight taps per second on a full 7 × 11 board with two energies and four bridges: 59.99 frames per second, no late frames, 3.2 ms per frame on the main thread, and no steady heap growth.

### Results: first playable, 2026-12-18

Redmi Note 8 Pro, Android 11, portrait, Dev build, a board of 37 pieces, eight taps per second. The builds were alternated, 90 seconds each:

| Optimized Frame Pacing | Frames per second | Late frames | Longest frame |
|---|---|---|---|
| On, run 1 | 58.5 | 2.6% | 35 ms |
| Off, run 1 | **60.0** | **0%** | 18 ms |
| On, run 2 | 58.8 | 2.1% | 35 ms |
| Off, run 2 | **60.0** | **0%** | 18 ms |

- **Optimized Frame Pacing is off,** and a test keeps it off.
- **CPU:** 2–3 ms per frame on the main thread and under 1 ms on the render thread, of 16.7 ms available.
- **Memory:** the heap grew by at most 8 KB in 600 frames, log messages included, and no garbage collection ran. An automated test also checks that a tap and its frame allocate nothing.
- **How it was measured:** frame times come from `dumpsys SurfaceFlinger --latency`. Unity's counters for GPU time and for garbage per frame report nothing on this phone, which a deliberate allocation showed, so heap size is used instead.

## 9. Testing

**Automated (EditMode):**
- Rules: connections, energy flow, short circuit, bridge, win.
- Solver against full enumeration on small boards with fixed seeds.
- Every shipped level: exactly one solution, allowed shapes, difficulty limits, tap budget, level rhythm.
- Save: damaged or missing file, changed level.
- Text: both languages complete, every character in the font.

**By hand:**
- The user plays each batch of about 10 levels, always on a phone. The same levels felt unsolvable on a PC.
- Time and taps per level are stored on the phone and shown on the end screen. The game sends nothing anywhere and does not even have the permission to go online; testers share a screenshot. Android's own backup may keep the save file in the player's Google account, so progress survives a new phone.

## 10. Risks

| Risk | Response |
|---|---|
| Unity 6.7 is new; users report import hangs | The first two slices ran without a problem, so the project stays on it |
| Difficulty numbers come from one player | Compare with 3–5 testers, adjust the limits |
| Bridge levels may behave differently | Measured: they are easier, see section 7. One or two bridges per level |
