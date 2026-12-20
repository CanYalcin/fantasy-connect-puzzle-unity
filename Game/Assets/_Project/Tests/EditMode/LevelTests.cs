using System.Linq;
using Game.Core;
using Game.LevelTools;
using Game.Runtime.Levels;
using Game.Runtime.View;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Checks every shipped level, so a broken one cannot reach a build. The tests loop instead of using a
    /// test case source, because the Test Runner caches sources and would miss levels added since.
    /// </summary>
    public class LevelTests
    {
        private LevelList m_List;
        private LevelDefinition[] m_Levels;

        [SetUp]
        public void LoadLevels()
        {
            m_List = AssetDatabase.LoadAssetAtPath<LevelList>("Assets/_Project/Content/Levels.asset");
            Assert.That(m_List, Is.Not.Null, "Levels.asset is missing");
            m_Levels = m_List.Levels;
            Assert.That(m_Levels, Is.Not.Empty);
            Assert.That(m_Levels.Select(level => level.name), Is.Unique, "results are stored by name");
        }

        [Test]
        public void TheStampFollowsThePieces()
        {
            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            int StampOf(int columns, int rows, params Cell[] cells)
            {
                level.Set(columns, rows, cells, new byte[cells.Length]);
                return level.Stamp;
            }
            Cell locked = Boards.Pipe(36);
            locked.Fixed = true;
            int stamp = StampOf(1, 2, Boards.Sun(8), Boards.Pipe(36));
            Assert.That(StampOf(1, 2, Boards.Sun(8), Boards.Pipe(36)), Is.EqualTo(stamp));
            Assert.That(StampOf(2, 1, Boards.Sun(8), Boards.Pipe(36)), Is.Not.EqualTo(stamp), "shape of the board");
            Assert.That(StampOf(1, 2, Boards.Sun(8), Boards.Pipe(9)), Is.Not.EqualTo(stamp), "sides");
            Assert.That(StampOf(1, 2, Boards.Sun(8), Boards.SunRune(36)), Is.Not.EqualTo(stamp), "kind");
            Assert.That(StampOf(1, 2, Boards.Sun(8), locked), Is.Not.EqualTo(stamp), "fixed");
            Object.DestroyImmediate(level);
        }

        [Test]
        public void SolutionTapsSolveEveryLevel()
        {
            foreach (LevelDefinition level in m_Levels)
            {
                var session = new LevelSession(level.CreateBoard());
                TapResult last = TapResult.Ignored;
                for (int cell = 0; cell < level.SolutionTaps.Length; cell++)
                {
                    for (int tap = 0; tap < level.SolutionTaps[cell]; tap++)
                        last = session.Tap(cell);
                }
                Assert.That(last, Is.EqualTo(TapResult.Solved), level.name);
            }
        }

        [Test]
        public void EveryLevelKeepsTheLimits()
        {
            foreach (LevelDefinition level in m_Levels)
            {
                SolveReport report = Solver.Solve(level.CreateBoard());
                Assert.That(LevelLimits.Check(report), Is.Null, level.name);
                Assert.That(report.Taps, Is.EqualTo(level.SolutionTaps), $"{level.name}: the stored taps are not the shortest solution");
            }
        }

        [Test]
        public void NoLevelStartsSolved()
        {
            foreach (LevelDefinition level in m_Levels)
                Assert.That(new LevelSession(level.CreateBoard()).IsSolved, Is.False, level.name);
        }

        [Test]
        public void OnlyAllowedShapes()
        {
            foreach (LevelDefinition level in m_Levels)
            {
                foreach (Cell cell in level.Cells)
                {
                    if (cell.Kind != CellKind.Empty && cell.Kind != CellKind.Bridge)
                        Assert.That(PieceShapes.IsAllowed(cell.Sides), Is.True, $"{level.name}, sides {cell.Sides}");
                }
            }
        }

        [Test]
        public void EveryLevelFitsTheBoardLimit()
        {
            foreach (LevelDefinition level in m_Levels)
            {
                Assert.That(level.Columns, Is.InRange(1, 7), level.name);
                Assert.That(level.Rows, Is.InRange(1, 11), level.name);
            }
        }

        private const int k_World1 = 18;
        private const int k_AllLevels = 30;

        [Test]
        public void World1AlternatesBetweenHardAndEasy()
        {
            Assert.That(m_Levels.Length, Is.GreaterThanOrEqualTo(k_World1));
            bool wasEasy = false;
            for (int i = 0; i < k_World1; i++)
            {
                bool isEasy = Solver.Solve(m_Levels[i].CreateBoard()).HardestTier == Tier.CertainNeighbour;
                Assert.That(isEasy && wasEasy, Is.False, $"{m_Levels[i].name} is the second easy level in a row");
                if (i > 0)
                    Assert.That(isEasy, Is.EqualTo(i == 4 || i == 8 || i == 12), $"{m_Levels[i].name}: breathers are levels 5, 9 and 13");
                Assert.That(!isEasy || i == 0 || IsSymmetric(m_Levels[i]), m_Levels[i].name + " is a breather without symmetry");
                wasEasy = isEasy;
            }
            Assert.That(m_Levels.Take(k_World1).Count(IsSymmetric), Is.InRange(5, 7), "about a third");
        }

        [Test]
        public void World1Grows()
        {
            int largest = 0;
            for (int i = 0; i < k_World1; i++)
            {
                int pieces = m_Levels[i].Cells.Count(cell => cell.Kind != CellKind.Empty);
                bool isBreather = i == 4 || i == 8 || i == 12;
                bool isPause = i == 15; // four large boards in a row bored a tester
                Assert.That(pieces, isPause ? Is.LessThan(largest * 0.7) : Is.GreaterThan(largest * (isBreather ? 0.7 : 0.85)), m_Levels[i].name);
                largest = Mathf.Max(largest, pieces);
            }
        }

        [Test]
        public void FixedPiecesAppearInLevel6()
        {
            Assert.That(System.Array.FindIndex(m_Levels, level => level.Cells.Any(cell => cell.Fixed)), Is.EqualTo(5));
        }

        [Test]
        public void NoPieceNeedsMoreThanThreeTaps()
        {
            foreach (LevelDefinition level in m_Levels)
                Assert.That(level.SolutionTaps, Is.All.LessThanOrEqualTo(3), level.name);
        }

        [Test]
        public void EveryStoneKeepsTheLinesReadable()
        {
            Palette[] stones = Enumerable.Range(0, k_AllLevels).Select(m_List.PaletteOf).Distinct().ToArray();
            Assert.That(stones.Length, Is.EqualTo(6));
            foreach (Palette stone in stones)
            {
                foreach (Color tile in new[] { stone.Tile, stone.PoweredTile })
                {
                    Color shown = tile * LineArt.TileShade;
                    Assert.That(Contrast(stone.DimLine, shown), Is.GreaterThan(2.5f), $"{stone.name}, dark line");
                    Assert.That(Contrast(stone.PoweredLine, shown), Is.GreaterThan(3), $"{stone.name}, lit line");
                }
            }
            for (int i = k_World1; i < k_AllLevels; i++)
            {
                Assert.That(m_List.PaletteOf(i).PoweredLine, Is.EqualTo(m_List.PaletteOf(k_World1).PoweredLine), "the sun keeps its colour");
                Assert.That(m_List.PaletteOf(i).MoonLine, Is.EqualTo(m_List.PaletteOf(k_World1).MoonLine), "the moon keeps its colour");
                Assert.That(Contrast(m_List.PaletteOf(i).MoonLine, m_List.PaletteOf(i).MoonTile * LineArt.TileShade), Is.GreaterThan(3));
            }
        }

        // As in the web accessibility guidelines
        private static float Contrast(Color a, Color b)
        {
            float first = Luminance(a) + 0.05f;
            float second = Luminance(b) + 0.05f;
            return Mathf.Max(first, second) / Mathf.Min(first, second);
        }

        private static float Luminance(Color colour)
        {
            Color linear = colour.linear;
            return 0.2126f * linear.r + 0.7152f * linear.g + 0.0722f * linear.b;
        }

        [Test]
        public void TheMoonComesWithWorld2()
        {
            Assert.That(m_Levels.Length, Is.EqualTo(k_AllLevels));
            for (int i = 0; i < k_AllLevels; i++)
            {
                EnergyType[] sources = m_Levels[i].Cells.Where(cell => cell.Kind == CellKind.Source).Select(cell => cell.Type).ToArray();
                Assert.That(sources, Is.EquivalentTo(i < k_World1 ? new[] { EnergyType.Sun } : new[] { EnergyType.Sun, EnergyType.Moon }), m_Levels[i].name);
            }
        }

        [Test]
        public void SmallLevelsShowTheRulesOfWorld2()
        {
            Assert.That(m_Levels[18].Cells.Count(cell => cell.Kind == CellKind.Rune), Is.EqualTo(2), "one for each energy");
            Assert.That(new LevelSession(m_Levels[19].CreateBoard()).Flow.HasShortCircuit, Is.True, "sparks from the start");
            int[] bridges = m_Levels.Select(level => level.Cells.Count(cell => cell.Kind == CellKind.Bridge)).ToArray();
            Assert.That(System.Array.FindIndex(bridges, count => count > 0), Is.EqualTo(22));
            Assert.That(bridges, Is.All.LessThanOrEqualTo(2), "more would make the board easier");

            LevelDefinition crossing = m_Levels[22];
            var session = new LevelSession(crossing.CreateBoard());
            session.Restore(crossing.SolutionTaps, 0);
            int bridge = System.Array.FindIndex(crossing.Cells, cell => cell.Kind == CellKind.Bridge);
            Assert.That(session.Flow.TypeOf(bridge, 0), Is.Not.EqualTo(session.Flow.TypeOf(bridge, 1)), "it carries both");
        }

        [Test]
        public void TheFinaleBringsBothEnergiesTogether()
        {
            LevelDefinition finale = m_Levels[k_AllLevels - 1];
            var random = new System.Random(1);
            var session = new LevelSession(finale.CreateBoard());
            int contacts = 0;
            for (int i = 0; i < 3000; i++)
            {
                session.Restore(System.Array.ConvertAll(finale.Cells, cell => (byte)(cell.Kind == CellKind.Empty ? 0 : random.Next(Hex.Sides))), 0);
                contacts += session.Flow.HasShortCircuit ? 1 : 0;
            }
            Assert.That(contacts, Is.GreaterThan(60), "otherwise it is two separate puzzles");
        }

        [Test]
        public void World2HasOneSmallBreather()
        {
            for (int i = 19; i < k_AllLevels; i++)
                Assert.That(Solver.Solve(m_Levels[i].CreateBoard()).HardestTier == Tier.CertainNeighbour, Is.EqualTo(i == 22 || i == 25), m_Levels[i].name);
            Assert.That(m_Levels[25].Cells.Count(cell => cell.Kind != CellKind.Empty), Is.LessThan(30));
            foreach (int i in new[] { 25, 29 })
            {
                LevelDefinition level = m_Levels[i];
                int centre = level.Columns / 2 * level.Rows + (level.Rows - 1) / 2;
                Assert.That(IsSameAfter(level, centre, 3), Is.True, level.name);
                int sun = System.Array.FindIndex(level.Cells, cell => cell.Kind == CellKind.Source);
                Assert.That(level.Cells[HexRotation.Turn(sun, centre, 3, level.Columns, level.Rows)].Kind, Is.EqualTo(CellKind.Source));
            }
        }

        /// <summary>Whether the solution looks the same after turning it around its source by a half or a third.</summary>
        private static bool IsSymmetric(LevelDefinition level)
        {
            int source = System.Array.FindIndex(level.Cells, cell => cell.Kind == CellKind.Source);
            return IsSameAfter(level, source, 3) || IsSameAfter(level, source, 2);
        }

        private static bool IsSameAfter(LevelDefinition level, int centre, int steps)
        {
            for (int cell = 0; cell < level.Cells.Length; cell++)
            {
                if (level.Cells[cell].Kind == CellKind.Empty)
                    continue;
                int copy = HexRotation.Turn(cell, centre, steps, level.Columns, level.Rows);
                if (copy < 0 || SolvedSides(level, copy) != Hex.Rotate(SolvedSides(level, cell), steps))
                    return false;
            }
            return true;
        }

        private static byte SolvedSides(LevelDefinition level, int cell) =>
            Hex.Rotate((byte)(level.Cells[cell].Sides | level.Cells[cell].SecondSides), level.SolutionTaps[cell]);
    }
}
