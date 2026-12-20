namespace Game.LevelTools
{
    public enum SolutionCount
    {
        None,
        One,
        Several,

        /// <summary>The search gave up. Treat the level as unusable.</summary>
        Unknown,

        /// <summary>
        /// The open sides do not add up to one tree per source, so nothing else was looked at. The game may even
        /// accept such a board, with a loop in it.
        /// </summary>
        NotRated
    }

    /// <summary>What the solver found out about a level. The difficulty fields count only with one solution.</summary>
    public sealed class SolveReport
    {
        private readonly SolverBoard m_Board;
        private long? m_NearMisses;
        private bool? m_CanLookSolved;

        internal SolveReport(SolverBoard board) => m_Board = board;

        public SolveReport()
        {
        }

        public SolutionCount Solutions;

        /// <summary>Taps for each cell from the start to the solution; null unless there is exactly one.</summary>
        public int[] Taps;

        public Tier HardestTier;

        /// <summary>How often only the whole network helped, before the first what-if.</summary>
        public int NetworkSteps;

        /// <summary>
        /// How many assumptions a player needs who always picks the most useful one. Whether one is enough depends
        /// only on the puzzle; larger numbers are close estimates.
        /// </summary>
        public int WhatIfSteps;

        /// <summary>One assumption at a time is not enough. Too hard for any level.</summary>
        public bool NeedsNestedWhatIf;

        public int Pieces;

        /// <summary>
        /// Arrangements in which everything fits except two pairs of sides. They look almost solved, but most of the
        /// board has to be undone. Counted on first use, because it takes longer than everything else.
        /// </summary>
        public long NearMisses
        {
            get => m_NearMisses ??= m_Board == null ? 0 : NearMissCounter.Count(m_Board);
            set => m_NearMisses = value;
        }

        /// <summary>
        /// Every rune can be lit while some pieces are left over. Testers took that for a solved level that the
        /// game refuses. Looked up on first use, because it takes a while.
        /// </summary>
        public bool CanLookSolved
        {
            get => m_CanLookSolved ??= m_Board != null && LeftoverFinder.Exists(m_Board);
            set => m_CanLookSolved = value;
        }

        public float NearMissesPerPiece => Pieces == 0 ? 0 : (float)NearMisses / Pieces;
    }
}
