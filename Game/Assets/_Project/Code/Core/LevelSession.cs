using System.Collections.Generic;

namespace Game.Core
{
    public enum TapResult { Ignored, Locked, Rotated, Solved }

    /// <summary>One level being played. Taps apply at once; the view only follows.</summary>
    public sealed class LevelSession
    {
        public LevelSession(Board board)
        {
            Board = board;
            Flow = new EnergyFlow(board);
            Update();
        }

        public Board Board { get; }
        public EnergyFlow Flow { get; }
        public bool IsSolved { get; private set; }
        public int Taps { get; private set; }

        /// <summary>Taps outside the board, on empty cells and after the win are ignored.</summary>
        public TapResult Tap(int cell)
        {
            if (IsSolved || cell < 0 || cell >= Board.Count || Board[cell].Kind == CellKind.Empty)
                return TapResult.Ignored;
            if (!Board.Rotate(cell))
                return TapResult.Locked;
            Taps++;
            Update();
            return IsSolved ? TapResult.Solved : TapResult.Rotated;
        }

        /// <summary>Puts the pieces back as they were saved. False and unchanged when that cannot be this level.</summary>
        public bool Restore(IReadOnlyList<byte> rotations, int taps)
        {
            if (rotations == null || rotations.Count != Board.Count || taps < 0)
                return false;
            for (int cell = 0; cell < Board.Count; cell++)
            {
                bool canTurn = Board[cell].Kind != CellKind.Empty && !Board[cell].Fixed;
                if (rotations[cell] >= Hex.Sides || (rotations[cell] > 0 && !canTurn))
                    return false;
            }
            Board.ResetRotations();
            for (int cell = 0; cell < Board.Count; cell++)
            {
                for (int turn = 0; turn < rotations[cell]; turn++)
                    Board.Rotate(cell);
            }
            Taps = taps;
            Update();
            return true;
        }

        public void Restart()
        {
            Board.ResetRotations();
            Taps = 0;
            Update();
        }

        private void Update()
        {
            Flow.Recompute();
            IsSolved = Rules.IsSolved(Board, Flow);
        }
    }
}
