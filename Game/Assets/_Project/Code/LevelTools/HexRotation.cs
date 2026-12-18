using Game.Core;

namespace Game.LevelTools
{
    /// <summary>Turns cells around another cell, for symmetric boards.</summary>
    public static class HexRotation
    {
        /// <summary>The cell's place after this many clockwise 60° steps, or −1 when that is outside the board.</summary>
        public static int Turn(int cell, int centre, int steps, int columns, int rows)
        {
            (int x, int z) = ToAxial(cell, rows);
            (int centreX, int centreZ) = ToAxial(centre, rows);
            x -= centreX;
            z -= centreZ;
            for (int i = 0; i < steps; i++)
                (x, z) = (-z, x + z);
            x += centreX;
            z += centreZ;
            int row = z + (x - (x & 1)) / 2;
            return x >= 0 && x < columns && row >= 0 && row < rows ? x * rows + row : -1;
        }

        /// <summary>Steps between two cells.</summary>
        public static int Distance(int a, int b, int rows)
        {
            (int ax, int az) = ToAxial(a, rows);
            (int bx, int bz) = ToAxial(b, rows);
            int x = System.Math.Abs(ax - bx);
            int z = System.Math.Abs(az - bz);
            return System.Math.Max(System.Math.Max(x, z), System.Math.Abs(ax + az - bx - bz));
        }

        // Axial coordinates straighten the half-cell offset of the odd columns.
        private static (int X, int Z) ToAxial(int cell, int rows)
        {
            int column = cell / rows;
            return (column, cell % rows - (column - (column & 1)) / 2);
        }
    }
}
