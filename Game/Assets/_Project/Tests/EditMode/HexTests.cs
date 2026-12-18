using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class HexTests
    {
        [TestCase(0b001011, 1, 0b010110)]
        [TestCase(0b100000, 1, 0b000001)]
        [TestCase(0b001011, 6, 0b001011)]
        [TestCase(0b001011, -1, 0b100101)]
        [TestCase(0b001011, 13, 0b010110)]
        public void RotatesClockwise(int sides, int steps, int expected)
        {
            Assert.That(Hex.Rotate((byte)sides, steps), Is.EqualTo(expected));
        }

        // 3 × 3 board. Cell 4 is the middle of the odd column, cell 0 the top of an even one.
        [TestCase(4, 0, 3)]
        [TestCase(4, 1, 7)]
        [TestCase(4, 2, 8)]
        [TestCase(4, 3, 5)]
        [TestCase(4, 4, 2)]
        [TestCase(4, 5, 1)]
        [TestCase(0, 0, -1)]
        [TestCase(0, 1, -1)]
        [TestCase(0, 2, 3)]
        [TestCase(0, 3, 1)]
        [TestCase(0, 4, -1)]
        public void FindsNeighbours(int cell, int side, int expected)
        {
            Assert.That(Hex.Neighbour(cell, side, 3, 3), Is.EqualTo(expected));
        }

        [Test]
        public void NeighboursAgree()
        {
            for (int cell = 0; cell < 77; cell++)
            {
                for (int side = 0; side < Hex.Sides; side++)
                {
                    int other = Hex.Neighbour(cell, side, 7, 11);
                    if (other >= 0)
                        Assert.That(Hex.Neighbour(other, Hex.Opposite(side), 7, 11), Is.EqualTo(cell));
                }
            }
        }
    }
}
