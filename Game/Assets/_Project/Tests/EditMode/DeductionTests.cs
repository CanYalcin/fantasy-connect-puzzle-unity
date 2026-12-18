using System.Linq;
using Game.Core;
using Game.LevelTools;
using NUnit.Framework;
using static Game.Tests.Boards;

namespace Game.Tests
{
    public class DeductionTests
    {
        [Test]
        public void BorderSettlesAColumn()
        {
            var board = new SolverBoard(Column(Sun(8), Pipe(36), SunRune(2)));
            byte[] candidates = board.StartCandidates();
            var deduction = new Deduction(board);
            Assert.That(deduction.Run(candidates), Is.True);
            Assert.That(Deduction.IsSettled(candidates), Is.True);
            Assert.That(deduction.Hardest, Is.EqualTo(Tier.CertainNeighbour));
            Assert.That(candidates, Is.EqualTo(new byte[] { 1, 1 << 1, 1 << 5 }), "turned 0, 1 and 5 times");
        }

        [Test]
        public void ContradictionIsReported()
        {
            var board = new SolverBoard(Column(Sun(8), Pipe(3), SunRune(1)));
            Assert.That(new Deduction(board).Run(board.StartCandidates()), Is.False);
        }

        [Test]
        public void PlaytestLevel4NeedsTheWholeNetwork()
        {
            var board = new SolverBoard(PlaytestBoards.All[3].CreateBoard());
            byte[] candidates = board.StartCandidates();
            var deduction = new Deduction(board);
            Assert.That(deduction.Run(candidates), Is.True);
            Assert.That(Deduction.IsSettled(candidates), Is.True);
            Assert.That(deduction.Hardest, Is.EqualTo(Tier.WholeNetwork));
            Assert.That(deduction.NetworkSteps, Is.EqualTo(2));
        }

        [Test]
        public void SymmetricPiecesHaveFewerOrientations()
        {
            Cell locked = Pipe(11);
            locked.Fixed = true;
            byte[] candidates = new SolverBoard(Column(Pipe(9), Pipe(21), Bridge(9, 18), locked, Pipe(11), default)).StartCandidates();
            Assert.That(candidates.Select(Orientations), Is.EqualTo(new[] { 3, 2, 3, 1, 6, 0 }));
        }

        [Test]
        public void SidesMustAddUpToOneTreePerSource()
        {
            Assert.That(new SolverBoard(Column(Sun(8), Pipe(9), SunRune(1))).AddsUpToTrees, Is.True);
            Assert.That(new SolverBoard(Column(Sun(8), Pipe(11), SunRune(1))).AddsUpToTrees, Is.False, "one side too many");
            Assert.That(new SolverBoard(Column(Sun(8), SunRune(1), MoonRune(8), Moon(1))).AddsUpToTrees, Is.True);
            Assert.That(new SolverBoard(Column(SunRune(8), SunRune(1))).AddsUpToTrees, Is.False, "no source");
        }

        private static int Orientations(byte candidates)
        {
            int count = 0;
            for (int rotation = 0; rotation < Hex.Sides; rotation++)
                count += candidates >> rotation & 1;
            return count;
        }
    }
}
