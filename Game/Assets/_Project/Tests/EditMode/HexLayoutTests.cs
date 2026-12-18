using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class HexLayoutTests
    {
        private static Board Full(int columns, int rows)
        {
            var cells = new Cell[columns * rows];
            Array.Fill(cells, Boards.Pipe(9));
            return new Board(columns, rows, cells);
        }

        [TestCase(7, 11)]
        [TestCase(5, 7)]
        [TestCase(1, 3)]
        public void EveryCentreFindsItsCell(int columns, int rows)
        {
            Board board = Full(columns, rows);
            var layout = new HexLayout(board, 377, 700);
            for (int cell = 0; cell < board.Count; cell++)
            {
                (float x, float y) = layout.CentreOf(cell);
                Assert.That(layout.CellAt(x, y), Is.EqualTo(cell));
                // Near each corner, still inside the cell
                for (int corner = 0; corner < 6; corner++)
                {
                    float angle = corner * MathF.PI / 3;
                    float reach = layout.Side * 0.95f;
                    Assert.That(layout.CellAt(x + reach * MathF.Cos(angle), y + reach * MathF.Sin(angle)), Is.EqualTo(cell));
                }
            }
        }

        [Test]
        public void SideZeroPointsUp()
        {
            var layout = new HexLayout(Full(3, 3), 100, 100);
            Assert.That(layout.CentreOf(3).Y, Is.GreaterThan(layout.CentreOf(4).Y));
            Assert.That(layout.CentreOf(3).X, Is.GreaterThan(layout.CentreOf(0).X));
            Assert.That(layout.CentreOf(0).Y, Is.GreaterThan(layout.CentreOf(3).Y), "odd columns sit lower");
        }

        [Test]
        public void PointsOutsideTheBoardFindNothing()
        {
            var layout = new HexLayout(Full(5, 7), 100, 100);
            foreach ((float x, float y) in new[] { (0f, 60f), (0f, -60f), (60f, 0f), (-60f, 0f), (1000f, 1000f) })
                Assert.That(layout.CellAt(x, y), Is.EqualTo(-1), $"{x}, {y}");
        }

        [TestCase(344, 560)]
        [TestCase(377, 700)]
        [TestCase(768, 1000)]
        public void BoardFillsTheAreaWithoutLeavingIt(float width, float height)
        {
            foreach (Board board in new[] { Full(7, 11), Full(5, 7), Hexagon() })
            {
                (float left, float right, float bottom, float top) = Bounds(board, new HexLayout(board, width, height));
                Assert.That(right - left, Is.LessThanOrEqualTo(width * 1.0001f));
                Assert.That(top - bottom, Is.LessThanOrEqualTo(height * 1.0001f));
                Assert.That(Math.Max((right - left) / width, (top - bottom) / height), Is.EqualTo(1).Within(0.001));
                Assert.That(left + right, Is.EqualTo(0).Within(0.01), "centred across");
                Assert.That(bottom + top, Is.EqualTo(0).Within(0.01), "centred up and down");
            }
        }

        [Test]
        public void CellsStayTouchable()
        {
            // Android asks for 48 dp. A 360 dp phone leaves 344 × 660 for the board.
            var layout = new HexLayout(Full(7, 11), 344, 660);
            Assert.That(layout.Side * 2, Is.GreaterThanOrEqualTo(48));
            Assert.That(layout.Side * MathF.Sqrt(3), Is.GreaterThanOrEqualTo(48));
        }

        // Three columns of 2, 3 and 2 cells: the empty cells must not push the board off centre.
        private static Board Hexagon()
        {
            var cells = new Cell[9];
            foreach (int cell in new[] { 1, 2, 3, 4, 5, 7, 8 })
                cells[cell] = Boards.Pipe(9);
            return new Board(3, 3, cells);
        }

        private static (float, float, float, float) Bounds(Board board, HexLayout layout)
        {
            float left = float.MaxValue, right = float.MinValue, bottom = float.MaxValue, top = float.MinValue;
            for (int cell = 0; cell < board.Count; cell++)
            {
                if (board[cell].Kind == CellKind.Empty)
                    continue;
                (float x, float y) = layout.CentreOf(cell);
                left = Math.Min(left, x - layout.Side);
                right = Math.Max(right, x + layout.Side);
                bottom = Math.Min(bottom, y - layout.Side * MathF.Sqrt(3) / 2);
                top = Math.Max(top, y + layout.Side * MathF.Sqrt(3) / 2);
            }
            return (left, right, bottom, top);
        }
    }
}
