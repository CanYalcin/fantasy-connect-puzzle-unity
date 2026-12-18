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
            Assert.That(m_Levels, Is.Unique);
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
    }
}
