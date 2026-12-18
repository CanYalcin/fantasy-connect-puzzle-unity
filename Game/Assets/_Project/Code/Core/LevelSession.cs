namespace Game.Core
{
    public enum TapResult { Ignored, Locked, Rotated, Solved }

    /// <summary>One level being played. Taps apply at once; the view only follows.</summary>
    public sealed class LevelSession
    {
        private readonly WinRule m_Rule;

        public LevelSession(Board board, WinRule rule)
        {
            Board = board;
            Flow = new EnergyFlow(board);
            m_Rule = rule;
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

        public void Restart()
        {
            Board.ResetRotations();
            Taps = 0;
            Update();
        }

        private void Update()
        {
            Flow.Recompute();
            IsSolved = Rules.IsSolved(Board, Flow, m_Rule);
        }
    }
}
