using System;

namespace Game.Core
{
    /// <summary>
    /// Places a board in an area as large as possible. The origin is the middle of the area and y points
    /// up. Only cells with a piece count, so boards with empty corners stay centred.
    /// </summary>
    public sealed class HexLayout
    {
        private static readonly float s_Root3 = MathF.Sqrt(3);

        private readonly int m_Columns;
        private readonly int m_Rows;
        private readonly float m_MiddleX;
        private readonly float m_MiddleY;

        public HexLayout(Board board, float width, float height)
        {
            m_Columns = board.Columns;
            m_Rows = board.Rows;
            float left = float.MaxValue, right = float.MinValue, top = float.MaxValue, bottom = float.MinValue;
            for (int cell = 0; cell < board.Count; cell++)
            {
                if (board[cell].Kind == CellKind.Empty)
                    continue;
                (float x, float y) = UnitCentre(cell);
                left = MathF.Min(left, x - 1);
                right = MathF.Max(right, x + 1);
                top = MathF.Min(top, y - s_Root3 / 2);
                bottom = MathF.Max(bottom, y + s_Root3 / 2);
            }
            m_MiddleX = (left + right) / 2;
            m_MiddleY = (top + bottom) / 2;
            Side = MathF.Min(width / (right - left), height / (bottom - top));
        }

        /// <summary>Side length of a hex, which is also half its width.</summary>
        public float Side { get; }

        public (float X, float Y) CentreOf(int cell)
        {
            (float x, float y) = UnitCentre(cell);
            return ((x - m_MiddleX) * Side, (m_MiddleY - y) * Side);
        }

        /// <summary>The cell under a point, or −1 outside the board.</summary>
        public int CellAt(float x, float y)
        {
            float unitX = x / Side + m_MiddleX;
            float unitY = m_MiddleY - y / Side;
            int nearColumn = (int)MathF.Round(unitX / 1.5f);
            for (int column = Math.Max(nearColumn - 1, 0); column <= Math.Min(nearColumn + 1, m_Columns - 1); column++)
            {
                int row = (int)MathF.Round(unitY / s_Root3 - (column & 1) * 0.5f);
                if (row < 0 || row >= m_Rows)
                    continue;
                int cell = column * m_Rows + row;
                (float centreX, float centreY) = UnitCentre(cell);
                if (IsInside(MathF.Abs(unitX - centreX), MathF.Abs(unitY - centreY)))
                    return cell;
            }
            return -1;
        }

        private static bool IsInside(float x, float y) => y <= s_Root3 / 2 && s_Root3 * x + y <= s_Root3;

        // Hexes with side 1, y pointing down
        private (float X, float Y) UnitCentre(int cell)
        {
            int column = cell / m_Rows;
            return (column * 1.5f, (cell % m_Rows + (column & 1) * 0.5f) * s_Root3);
        }
    }
}
