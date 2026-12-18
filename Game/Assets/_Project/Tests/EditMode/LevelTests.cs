using System.Linq;
using Game.Core;
using Game.LevelTools;
using Game.Runtime.Levels;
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
        private LevelDefinition[] m_Levels;

        [SetUp]
        public void LoadLevels()
        {
            var list = AssetDatabase.LoadAssetAtPath<LevelList>("Assets/_Project/Content/Levels.asset");
            Assert.That(list, Is.Not.Null, "Levels.asset is missing");
            m_Levels = list.Levels;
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
                Assert.That(pieces, Is.GreaterThan(largest * (isBreather ? 0.7 : 0.85)), m_Levels[i].name);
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

        private static byte SolvedSides(LevelDefinition level, int cell) => Hex.Rotate(level.Cells[cell].Sides, level.SolutionTaps[cell]);
    }
}
