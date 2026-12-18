using System;
using Game.Core;
using NUnit.Framework;
using static Game.Tests.Boards;

namespace Game.Tests
{
    public class RulesTests
    {
        [Test]
        public void CompleteNetworkIsSolved()
        {
            Board board = Column(Sun(8), Pipe(9), SunRune(1));
            Assert.That(Solved(board), Is.True);
            board.Rotate(1);
            Assert.That(Solved(board), Is.False);
        }

        [Test]
        public void RuneNeedsItsOwnType()
        {
            Board board = Column(Sun(8), MoonRune(1));
            Assert.That(Rules.IsLit(board, Flow(board), 1), Is.False);
            Assert.That(Solved(board), Is.False);
        }

        [Test]
        public void ShortCircuitBlocksTheWin()
        {
            Board board = Column(SunRune(8), Sun(9), Moon(9), MoonRune(1));
            Assert.That(Rules.IsLit(board, Flow(board), 0) && Rules.IsLit(board, Flow(board), 3), Is.True);
            Assert.That(Solved(board), Is.False);
        }

        [Test]
        public void OpenEndBlocksTheWin()
        {
            Board board = Column(Sun(8), Pipe(9 | 2), SunRune(1));
            Assert.That(Rules.IsOpenEnd(board, 1, 1), Is.True);
            Assert.That(Rules.IsOpenEnd(board, 1, 0), Is.False);
            Assert.That(Rules.IsOpenEnd(board, 1, 2), Is.False, "a closed side is not an open end");
            Assert.That(Solved(board), Is.False, "although every rune is lit");
        }

        [Test]
        public void DarkPiecesBlockTheWin()
        {
            Board board = Column(Sun(8), SunRune(1), Pipe(8), Pipe(1));
            Assert.That(Rules.IsOpenEnd(board, 2, 3) || Rules.IsOpenEnd(board, 3, 0), Is.False);
            Assert.That(Solved(board), Is.False);
        }

        [Test]
        public void DarkBridgeChannelBlocksTheWin()
        {
            // The sun runs through the bridge; its second channel joins two dark pieces.
            var cells = new Cell[9];
            cells[3] = Sun(8);
            cells[4] = Bridge(9, 18);
            cells[5] = SunRune(1);
            cells[7] = Pipe(16);
            cells[2] = Pipe(2);
            var board = new Board(3, 3, cells);
            Assert.That(Solved(board), Is.False, "although every rune is lit");
        }

        // Each of these could be left behind while editing a level and would break the rules silently.
        [TestCase(CellKind.Empty, 9, 0, EnergyType.None, TestName = "Empty cell with open sides")]
        [TestCase(CellKind.Rune, 1, 0, EnergyType.None, TestName = "Rune without a type")]
        [TestCase(CellKind.Source, 1, 0, EnergyType.None, TestName = "Source without a type")]
        [TestCase(CellKind.Channel, 9, 0, EnergyType.Moon, TestName = "Channel with a type")]
        [TestCase(CellKind.Channel, 9, 18, EnergyType.None, TestName = "Second channel without a bridge")]
        [TestCase(CellKind.Bridge, 9, 0, EnergyType.None, TestName = "Bridge without a second channel")]
        [TestCase(CellKind.Bridge, 9, 10, EnergyType.None, TestName = "Bridge whose channels share a side")]
        [TestCase(CellKind.Bridge, 9, 6, EnergyType.None, TestName = "Bridge with a bent channel")]
        public void BoardRejectsBrokenCells(CellKind kind, int sides, int secondSides, EnergyType type)
        {
            var cell = new Cell { Kind = kind, Sides = (byte)sides, SecondSides = (byte)secondSides, Type = type };
            Assert.That(() => Column(cell), Throws.InstanceOf<ArgumentException>());
        }

        [Test]
        public void BoardNeedsTheRightNumberOfCells()
        {
            Assert.That(() => new Board(2, 3, new Cell[5]), Throws.InstanceOf<ArgumentException>());
        }
    }
}
