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
        private const int k_MinPiecesForTwo = 4; // a source and a rune each
        private const int k_PiecesPerBridge = 7; // with more bridges hardly any seed works

        public int Columns = 5;
        public int Rows = 7;
        public BoardShape Shape;

        /// <summary>Equal arms around the middle: 1 for none, 2 or 3.</summary>
        public int Symmetry = 1;

        /// <summary>Cells left out at random, a multiple of the arms on symmetric boards.</summary>
        public int EmptyCells;

        /// <summary>A sun and a moon. With two arms each arm gets one, and the cell in the middle stays empty.</summary>
        public bool TwoEnergies;

        /// <summary>Exactly this many, a multiple of the arms on symmetric boards.</summary>
        public int Bridges;

        internal bool HasSourceInCentre => Symmetry > 1 && !TwoEnergies;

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
            if (TwoEnergies && Symmetry == 3)
                return "Two energies cannot share three arms.";
            if (Bridges < 0)
                return "The number of bridges cannot be negative.";
            if (Bridges % Symmetry != 0)
                return $"With {Symmetry} arms, bridges come in groups of {Symmetry}.";
            int pieces = -EmptyCells - (Symmetry > 1 && TwoEnergies ? 1 : 0);
            foreach (bool isUsable in UsableCells())
                pieces += isUsable ? 1 : 0;
            int needed = TwoEnergies ? k_MinPiecesForTwo : k_MinPieces;
            if (pieces < needed)
                return $"That leaves fewer than {needed} pieces.";
            return Bridges * k_PiecesPerBridge > pieces ? $"At most one piece in {k_PiecesPerBridge} may be a bridge." : null;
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
