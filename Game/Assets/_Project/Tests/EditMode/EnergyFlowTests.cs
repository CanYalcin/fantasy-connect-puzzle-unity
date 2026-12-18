using Game.Core;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using static Game.Tests.Boards;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Game.Tests
{
    public class EnergyFlowTests
    {
        [Test]
        public void EnergyReachesConnectedPieces()
        {
            EnergyFlow flow = Flow(Column(Sun(8), Pipe(9), SunRune(1)));
            for (int cell = 0; cell < 3; cell++)
            {
                Assert.That(flow.TypeOf(cell, 0), Is.EqualTo(EnergyType.Sun));
                Assert.That(flow.DistanceOf(cell, 0), Is.EqualTo(cell));
            }
            Assert.That(flow.MaxDistance, Is.EqualTo(2));
            Assert.That(flow.HasShortCircuit, Is.False);
        }

        [Test]
        public void TurnedPieceCutsTheFlow()
        {
            Board board = Column(Sun(8), Pipe(9), SunRune(1));
            EnergyFlow flow = Flow(board);
            board.Rotate(1);
            flow.Recompute();
            Assert.That(flow.TypeOf(2, 0), Is.EqualTo(EnergyType.None));
            Assert.That(flow.DistanceOf(2, 0), Is.EqualTo(-1));
            Assert.That(flow.MaxDistance, Is.Zero);
        }

        [Test]
        public void NetworksMeetOnASide()
        {
            EnergyFlow flow = Flow(Column(Sun(8), Pipe(9), Pipe(9), Moon(1)));
            Assert.That(flow.TypeOf(1, 0), Is.EqualTo(EnergyType.Sun));
            Assert.That(flow.TypeOf(2, 0), Is.EqualTo(EnergyType.Moon));
            Assert.That(flow.SparksAt(1, 3), Is.True);
            Assert.That(flow.SparksAt(2, 0), Is.True);
            Assert.That(flow.SparksAt(0, 3), Is.False);
            Assert.That(flow.IsTied(1, 0) || flow.IsTied(2, 0), Is.False);
            Assert.That(flow.HasShortCircuit, Is.True);
        }

        [Test]
        public void NetworksMeetOnAPiece()
        {
            EnergyFlow flow = Flow(Column(Sun(8), Pipe(9), Pipe(9), Pipe(9), Moon(1)));
            Assert.That(flow.IsTied(2, 0), Is.True);
            Assert.That(flow.TypeOf(2, 0), Is.EqualTo(EnergyType.None));
            Assert.That(flow.TypeOf(1, 0), Is.EqualTo(EnergyType.Sun));
            Assert.That(flow.TypeOf(3, 0), Is.EqualTo(EnergyType.Moon));
            Assert.That(flow.HasShortCircuit, Is.True);
        }

        [Test]
        public void NothingPassesATie()
        {
            // The column above in the middle of a 3 × 5 board; its middle piece also leads to a rune on the right.
            var cells = new Cell[15];
            cells[5] = Sun(8);
            cells[6] = Pipe(9);
            cells[7] = Pipe(9 | 2);
            cells[8] = Pipe(9);
            cells[9] = Moon(1);
            cells[12] = SunRune(16);
            EnergyFlow flow = Flow(new Board(3, 5, cells));
            Assert.That(flow.IsTied(7, 0), Is.True);
            Assert.That(flow.DistanceOf(12, 0), Is.EqualTo(-1));
        }

        [Test]
        public void BridgeKeepsChannelsApart()
        {
            Board board = BridgeBoard();
            EnergyFlow flow = Flow(board);
            Assert.That(flow.TypeOf(4, 0), Is.EqualTo(EnergyType.Sun));
            Assert.That(flow.TypeOf(4, 1), Is.EqualTo(EnergyType.Moon));
            Assert.That(flow.HasShortCircuit, Is.False);
            Assert.That(Rules.IsSolved(board, flow, WinRule.NoOpenEnds), Is.True);
        }

        [Test]
        public void TurnedBridgeConnectsNothing()
        {
            Board board = BridgeBoard();
            board.Rotate(4);
            Assert.That(Flow(board).TypeOf(5, 0), Is.EqualTo(EnergyType.None));
        }

        [Test]
        public void RecomputeAllocatesNothing()
        {
            var cells = new Cell[77];
            for (int i = 0; i < cells.Length; i++)
                cells[i] = Pipe(23);
            cells[0] = Sun(23);
            cells[76] = Moon(23);
            EnergyFlow flow = Flow(new Board(7, 11, cells));
            Assert.That(() => flow.Recompute(), Is.Not.AllocatingGCMemory());
        }

        // Sun runs down the middle column, moon from upper right to lower left.
        private static Board BridgeBoard()
        {
            var cells = new Cell[9];
            cells[3] = Sun(8);
            cells[5] = SunRune(1);
            cells[7] = Moon(16);
            cells[2] = MoonRune(2);
            cells[4] = Bridge(9, 18);
            return new Board(3, 3, cells);
        }
    }
}
