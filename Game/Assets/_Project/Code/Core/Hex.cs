using System;

namespace Game.Core
{
    /// <summary>
    /// Flat-top hex grid. Side 0 is up, then clockwise. Cells are numbered column by column, top to
    /// bottom; odd columns sit half a cell lower. A piece's open sides are the low six bits of a byte.
    /// </summary>
    public static class Hex
    {
        public const int Sides = 6;

        public static int Opposite(int side) => (side + 3) % Sides;

        /// <summary>Turns a piece clockwise by the given number of 60° steps; negative steps turn it back.</summary>
        public static byte Rotate(byte sides, int steps)
        {
            steps = (steps % Sides + Sides) % Sides;
            return (byte)(((sides << steps) | (sides >> (Sides - steps))) & 0b111111);
        }

        /// <summary>The cell next to this side, or −1 outside the board.</summary>
        public static int Neighbour(int cell, int side, int columns, int rows)
        {
            int column = cell / rows;
            int row = cell % rows;
            int odd = column & 1;
            switch (side)
            {
                case 0: row--; break;
                case 1: column++; row += odd - 1; break;
                case 2: column++; row += odd; break;
                case 3: row++; break;
                case 4: column--; row += odd; break;
                case 5: column--; row += odd - 1; break;
                default: throw new ArgumentOutOfRangeException(nameof(side));
            }
            bool inside = column >= 0 && column < columns && row >= 0 && row < rows;
            return inside ? column * rows + row : -1;
        }
    }
}
