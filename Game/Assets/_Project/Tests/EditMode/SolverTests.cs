using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Game.Core;
using Game.LevelTools;
using NUnit.Framework;
using static Game.Tests.Boards;

namespace Game.Tests
{
    public class SolverTests
    {
        [TestCase(1, false)]
        [TestCase(2, false)]
        [TestCase(1, true)]
        [TestCase(2, true)]
        [TestCase(2, true, EnergyType.Sun)]
        [TestCase(3, true)]
        public void AgreesWithFullEnumeration(int sources, bool bridges, EnergyType second = EnergyType.Moon)
        {
            var seen = new Dictionary<SolutionCount, int>
            {
                [SolutionCount.None] = 0, [SolutionCount.One] = 0, [SolutionCount.Several] = 0
            };
            int withBridge = 0;
            for (int seed = 0; seed < 3000; seed++)
            {
                Board board = RandomBoards.Create(seed, 3 + seed / 2 % 2, 3 + seed % 2, sources, bridges, seed % 4 == 0 ? 2 : 0, seed % 3, second);
                if (board == null)
                    continue;
                SolutionCount expected = Count(BruteForce.CountSolutions(board));
                board.ResetRotations();
                SolveReport report = Solver.Solve(board);
                Assert.That(report.Solutions, Is.EqualTo(expected), $"seed {seed}");
                seen[expected]++;
                for (int cell = 0; cell < board.Count; cell++)
                    withBridge += board[cell].Kind == CellKind.Bridge ? 1 : 0;
                if (expected == SolutionCount.One)
                    AssertTapsSolve(board, report.Taps, $"seed {seed}");
            }
            Assert.That(seen.Values, Is.All.GreaterThanOrEqualTo(20), "each class needs enough boards to mean something");
            Assert.That(seen.Values.Sum(), Is.GreaterThan(1000));
            Assert.That(withBridge, bridges ? Is.GreaterThan(100) : (NUnit.Framework.Constraints.IResolveConstraint)Is.Zero);
        }

        [Test]
        public void LooksSolvedMatchesFullEnumeration()
        {
            int can = 0;
            int cannot = 0;
            for (int seed = 0; seed < 400 && can + cannot < 90; seed++)
            {
                Board board = RandomBoards.Create(seed, 3, 2 + seed % 2, 1 + seed % 3 / 2, seed % 2 == 0, seed % 5 == 0 ? 1 : 0, seed % 2 * 3);
                if (board == null)
                    continue;
                SolveReport report = Solver.Solve(board);
                if (report.Solutions != SolutionCount.One)
                    continue;
                bool expected = BruteForce.CanLookSolved(board);
                Assert.That(report.CanLookSolved, Is.EqualTo(expected), $"seed {seed}");
                can += expected ? 1 : 0;
                cannot += expected ? 0 : 1;
            }
            Assert.That(can, Is.GreaterThan(5));
            Assert.That(cannot, Is.GreaterThan(20));
        }

        [Test]
        public void MatchesThePlaytestBoards()
        {
            foreach (PlaytestBoards.Entry entry in PlaytestBoards.All)
            {
                SolveReport report = Solver.Solve(entry.CreateBoard());
                Assert.That(report.Solutions, Is.EqualTo(SolutionCount.One), entry.Name);
                Assert.That(report.NetworkSteps, Is.EqualTo(entry.NetworkSteps), entry.Name);
                Assert.That(report.WhatIfSteps, Is.EqualTo(entry.WhatIfSteps), entry.Name);
                Assert.That(report.HardestTier == Tier.WhatIf, Is.EqualTo(entry.WhatIfSteps > 0), entry.Name);
                Assert.That(report.NeedsNestedWhatIf, Is.False, entry.Name);
                Assert.That(report.NearMisses, Is.EqualTo(entry.NearMisses), entry.Name);
                AssertTapsSolve(entry.CreateBoard(), report.Taps, entry.Name);
            }
            Assert.That(Solver.Solve(PlaytestBoards.All[6].CreateBoard()).HardestTier, Is.EqualTo(Tier.CertainNeighbour), "level 7 is a breather");
        }

        [Test]
        public void NearMissesMatchFullEnumeration()
        {
            int compared = 0;
            for (int seed = 0; seed < 600; seed++)
            {
                Board board = RandomBoards.Create(seed, 3 + seed % 2, 4 - seed % 2, 1 + seed % 3 / 2, seed % 2 == 0, seed % 5 == 0 ? 1 : 0, seed % 4 == 0 ? 1 : 0);
                if (board == null)
                    continue;
                SolveReport report = Solver.Solve(board);
                if (report.Solutions != SolutionCount.One)
                    continue;
                board.ResetRotations();
                Assert.That(report.NearMisses, Is.EqualTo(BruteForce.CountMismatched(board, 2)), $"seed {seed}");
                compared++;
            }
            Assert.That(compared, Is.GreaterThan(200));
        }

        [Test]
        public void LimitsKeepPlaytestLevel9Out()
        {
            // The player needed about 15 minutes and six attempts for it; the other eight took up to 3:27.
            for (int i = 0; i < PlaytestBoards.All.Count; i++)
            {
                SolveReport report = Solver.Solve(PlaytestBoards.All[i].CreateBoard());
                report.CanLookSolved = false; // a later rule, which some of these boards break
                string problem = LevelLimits.Check(report);
                Assert.That(problem, i == 8 ? Is.Not.Null : Is.Null, PlaytestBoards.All[i].Name);
            }
        }

        [Test]
        public void LimitsNameTheProblem()
        {
            Assert.That(LevelLimits.Check(new SolveReport { Solutions = SolutionCount.None }), Does.Contain("no solution"));
            Assert.That(LevelLimits.Check(new SolveReport { Solutions = SolutionCount.Several }), Does.Contain("more than one"));
            Assert.That(LevelLimits.Check(new SolveReport { Solutions = SolutionCount.Unknown }), Does.Contain("gave up"));
            Assert.That(LevelLimits.Check(new SolveReport { Solutions = SolutionCount.One, Pieces = 9, WhatIfSteps = 2 }), Does.Contain("what-if"));
            Assert.That(LevelLimits.Check(new SolveReport { Solutions = SolutionCount.One, Pieces = 9, NeedsNestedWhatIf = true }), Does.Contain("what-if"));
            Assert.That(LevelLimits.Check(new SolveReport { Solutions = SolutionCount.One, Pieces = 9, WhatIfSteps = 1, NearMisses = 144 }), Is.Null);
            Assert.That(LevelLimits.Check(Solver.Solve(Column(Sun(8), Pipe(9), SunRune(1)))), Does.Contain("solved at the start"));
            Assert.That(LevelLimits.Check(new SolveReport { Solutions = SolutionCount.One, Pieces = 9, CanLookSolved = true }), Does.Contain("left over"));
        }

        [Test]
        public void ImpossibleBoardsAreReported()
        {
            foreach (Board board in new[]
            {
                Column(Sun(8), Pipe(3), SunRune(1)), // adds up but cannot fit
                Column(Sun(8), MoonRune(1)) // the wrong energy
            })
            {
                SolveReport report = Solver.Solve(board);
                Assert.That(report.Solutions, Is.EqualTo(SolutionCount.None));
                Assert.That(report.Taps, Is.Null);
            }
        }

        [Test]
        public void BoardsThatAreNoTreesAreNamedAsSuch()
        {
            // Three pieces in a ring: the game accepts it, but a level should not have loops.
            var ring = new Board(2, 2, new[] { Sun(12), Pipe(3), Pipe(48), default });
            Assert.That(Rules.IsSolved(ring, Flow(ring)), Is.True);
            foreach (Board board in new[]
            {
                ring,
                Column(Sun(8), Pipe(11), SunRune(1)), // a side too many
                Column(SunRune(8), SunRune(1)), // no source
                Column(default, default), // nothing
                Column(Sun(1)) // a source alone
            })
            {
                SolveReport report = Solver.Solve(board);
                Assert.That(report.Solutions, Is.EqualTo(SolutionCount.NotRated));
                Assert.That(LevelLimits.Check(report), Does.Contain("do not add up"));
            }
        }

        [Test]
        public void RatingDoesNotDependOnHowTheBoardLies()
        {
            // With an even number of columns, half a turn maps the board onto itself.
            int whatIfs = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                Board board = RandomBoards.Create(seed, 6, 8, 1 + seed % 2, seed % 4 == 1, 0);
                if (board == null)
                    continue;
                var turned = new Cell[board.Count];
                for (int cell = 0; cell < turned.Length; cell++)
                {
                    turned[cell] = board[turned.Length - 1 - cell];
                    turned[cell].Sides = Hex.Rotate(turned[cell].Sides, 3 + seed % 6);
                    turned[cell].SecondSides = Hex.Rotate(turned[cell].SecondSides, 3 + seed % 6);
                }
                SolveReport first = Solver.Solve(board);
                SolveReport second = Solver.Solve(new Board(6, 8, turned));
                Assert.That(Describe(second), Is.EqualTo(Describe(first)), $"seed {seed}");
                whatIfs += first.WhatIfSteps > 0 ? 1 : 0;
            }
            Assert.That(whatIfs, Is.GreaterThan(10));
        }

        private static string Describe(SolveReport report) =>
            $"{report.Solutions}, {report.HardestTier}, network {report.NetworkSteps}, what-if {report.WhatIfSteps}, near {report.NearMisses}";

        [Test]
        public void FixedPiecesKeepTheirOrientation()
        {
            Cell pipe = Pipe(36);
            pipe.Fixed = true;
            Assert.That(Solver.Solve(Column(Sun(8), pipe, SunRune(1))).Solutions, Is.EqualTo(SolutionCount.None));
            pipe.Sides = 9;
            Assert.That(Solver.Solve(Column(Sun(8), pipe, SunRune(1))).Solutions, Is.EqualTo(SolutionCount.One));
        }

        [Test]
        public void LargeBoardsWithSeveralSolutionsEndQuickly()
        {
            int several = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                Board board = RandomBoards.Create(seed, 7, 11, 1 + seed % 2, seed % 3 == 0, 0);
                if (board == null)
                    continue;
                var watch = Stopwatch.StartNew();
                several += Solver.Solve(board).Solutions == SolutionCount.Several ? 1 : 0;
                Assert.That(watch.Elapsed.TotalSeconds, Is.LessThan(2), $"seed {seed}");
            }
            Assert.That(several, Is.GreaterThan(3));
        }

        [Test]
        public void SearchGivesUpAtItsLimit()
        {
            Board board = PlaytestBoards.All[1].CreateBoard(); // needs a search
            Assert.That(Solver.Solve(board, maxBranches: 1).Solutions, Is.EqualTo(SolutionCount.Unknown));
            Assert.That(Solver.Solve(board).Solutions, Is.EqualTo(SolutionCount.One));
        }

        [Test]
        public void SolvingLeavesTheBoardAlone()
        {
            Board board = PlaytestBoards.All[1].CreateBoard();
            board.Rotate(3);
            Solver.Solve(board);
            Assert.That(board.RotationOf(3), Is.EqualTo(1));
            Assert.That(board.RotationOf(4), Is.Zero);
        }

        private static SolutionCount Count(int solutions) =>
            solutions == 0 ? SolutionCount.None : solutions == 1 ? SolutionCount.One : SolutionCount.Several;

        private static void AssertTapsSolve(Board board, int[] taps, string name)
        {
            board.ResetRotations();
            var session = new LevelSession(board);
            for (int cell = 0; cell < taps.Length; cell++)
            {
                for (int tap = 0; tap < taps[cell]; tap++)
                    session.Tap(cell);
            }
            Assert.That(session.IsSolved, Is.True, name);
        }
    }
}
