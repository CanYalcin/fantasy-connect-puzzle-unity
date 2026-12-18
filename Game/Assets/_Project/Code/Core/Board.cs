using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>A level's cells and how far each piece has been turned.</summary>
    public sealed class Board
    {
        /// <summary>Every cell has room for two channels; only bridges use the second.</summary>
        public const int ChannelsPerCell = 2;

        private readonly Cell[] m_Cells;
        private readonly int[] m_Neighbours;
        private readonly int[] m_Rotations;

        public Board(int columns, int rows, IReadOnlyList<Cell> cells)
        {
            if (columns < 1 || rows < 1 || cells.Count != columns * rows)
                throw new ArgumentException($"{cells.Count} cells do not fill a {columns} × {rows} board.", nameof(cells));
            Columns = columns;
            Rows = rows;
            m_Cells = new Cell[cells.Count];
            m_Rotations = new int[cells.Count];
            m_Neighbours = new int[cells.Count * Hex.Sides];
            for (int cell = 0; cell < cells.Count; cell++)
            {
                if (!IsValid(cells[cell]))
                    throw new ArgumentException($"Cell {cell} is not a valid {cells[cell].Kind} piece.", nameof(cells));
                m_Cells[cell] = cells[cell];
                for (int side = 0; side < Hex.Sides; side++)
                    m_Neighbours[cell * Hex.Sides + side] = Hex.Neighbour(cell, side, columns, rows);
            }
        }

        public int Columns { get; }
        public int Rows { get; }
        public int Count => m_Cells.Length;
        public Cell this[int cell] => m_Cells[cell];

        /// <summary>The cell next to this side, or −1 outside the board.</summary>
        public int Neighbour(int cell, int side) => m_Neighbours[cell * Hex.Sides + side];

        /// <summary>Clockwise turns from the start, 0 to 5.</summary>
        public int RotationOf(int cell) => m_Rotations[cell];

        /// <summary>The open sides of a channel as the piece lies now.</summary>
        public byte SidesOf(int cell, int channel)
        {
            byte sides = channel == 0 ? m_Cells[cell].Sides : m_Cells[cell].SecondSides;
            return Hex.Rotate(sides, m_Rotations[cell]);
        }

        /// <summary>The channel that opens to this side, or −1 when the side is closed.</summary>
        public int ChannelAt(int cell, int side)
        {
            for (int channel = 0; channel < ChannelsPerCell; channel++)
            {
                if ((SidesOf(cell, channel) >> side & 1) != 0)
                    return channel;
            }
            return -1;
        }

        /// <summary>Turns a piece once. False when there is nothing to turn.</summary>
        public bool Rotate(int cell)
        {
            if (m_Cells[cell].Kind == CellKind.Empty || m_Cells[cell].Fixed)
                return false;
            m_Rotations[cell] = (m_Rotations[cell] + 1) % Hex.Sides;
            return true;
        }

        public void ResetRotations() => Array.Clear(m_Rotations, 0, m_Rotations.Length);

        private static bool IsStraight(byte sides) => sides == 0b001001 || sides == 0b010010 || sides == 0b100100;

        private static bool IsValid(Cell cell)
        {
            if ((cell.SecondSides != 0) != (cell.Kind == CellKind.Bridge) || (cell.Sides & cell.SecondSides) != 0)
                return false;
            if ((cell.Sides == 0) != (cell.Kind == CellKind.Empty))
                return false;
            if (cell.Kind == CellKind.Bridge && (!IsStraight(cell.Sides) || !IsStraight(cell.SecondSides)))
                return false;
            return (cell.Type != EnergyType.None) == (cell.Kind == CellKind.Rune || cell.Kind == CellKind.Source);
        }
    }
}
