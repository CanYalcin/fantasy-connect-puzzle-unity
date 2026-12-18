using System;

namespace Game.LevelTools
{
    public enum BoardShape
    {
        Rectangle,

        /// <summary>The largest hexagon that fits.</summary>
        Hexagon
    }

    /// <summary>What kind of level to make.</summary>
    [Serializable]
    public sealed class GeneratorSettings
    {
        public const int MaxColumns = 7;
        public const int MaxRows = 11;

        private const int k_MinPieces = 3;

        public int Columns = 5;
        public int Rows = 7;
        public BoardShape Shape;

        /// <summary>Equal arms around the middle: 1 for none, 2 or 3.</summary>
        public int Symmetry = 1;

        /// <summary>Cells left out at random, a multiple of the arms on symmetric boards.</summary>
        public int EmptyCells;

        /// <summary>The cell that symmetric boards turn around.</summary>
        internal int Centre => Columns / 2 * Rows + (Rows - 1) / 2;

        /// <summary>Why no level can be made this way, or null.</summary>
        public string Problem()
        {
            if (Columns < 1 || Columns > MaxColumns || Rows < 1 || Rows > MaxRows)
                return $"A board has 1 to {MaxColumns} columns and 1 to {MaxRows} rows.";
            if (Symmetry < 1 || Symmetry > 3)
                return "Symmetry is 1 (none), 2 or 3.";
            if (EmptyCells < 0)
                return "The number of empty cells cannot be negative.";
            if (EmptyCells % Symmetry != 0)
                return $"With {Symmetry} arms, empty cells come in groups of {Symmetry}.";
            int pieces = -EmptyCells;
            foreach (bool isUsable in UsableCells())
                pieces += isUsable ? 1 : 0;
            return pieces < k_MinPieces ? $"That leaves fewer than {k_MinPieces} pieces." : null;
        }

        /// <summary>
        /// Cells that belong to the shape. With symmetry, only those whose turned copies are on the board as well.
        /// </summary>
        internal bool[] UsableCells()
        {
            int radius = (Math.Min(Columns, Rows) - 1) / 2;
            var isInShape = new bool[Columns * Rows];
            for (int cell = 0; cell < isInShape.Length; cell++)
                isInShape[cell] = Shape == BoardShape.Rectangle || HexRotation.Distance(cell, Centre, Rows) <= radius;

            var isUsable = new bool[isInShape.Length];
            for (int cell = 0; cell < isUsable.Length; cell++)
            {
                isUsable[cell] = true;
                for (int arm = 0; arm < Symmetry; arm++)
                {
                    int copy = HexRotation.Turn(cell, Centre, arm * Core.Hex.Sides / Symmetry, Columns, Rows);
                    isUsable[cell] &= copy >= 0 && isInShape[copy];
                }
            }
            return isUsable;
        }
    }
}
