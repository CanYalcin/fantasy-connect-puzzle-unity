namespace Game.Core
{
    public enum WinRule
    {
        /// <summary>Every side matches, every piece has energy and every rune is lit.</summary>
        NoOpenEnds,

        /// <summary>Only every rune has to be lit.</summary>
        RunesOnly
    }

    /// <summary>The win rules. A short circuit blocks both.</summary>
    public static class Rules
    {
        /// <summary>An open side that faces nothing: an empty cell, the border or a closed side.</summary>
        public static bool IsOpenEnd(Board board, int cell, int side)
        {
            if (board.ChannelAt(cell, side) < 0)
                return false;
            int neighbour = board.Neighbour(cell, side);
            return neighbour < 0 || board.ChannelAt(neighbour, Hex.Opposite(side)) < 0;
        }

        public static bool IsLit(Board board, EnergyFlow flow, int rune) => flow.TypeOf(rune, 0) == board[rune].Type;

        public static bool IsSolved(Board board, EnergyFlow flow, WinRule rule)
        {
            if (flow.HasShortCircuit)
                return false;
            for (int cell = 0; cell < board.Count; cell++)
            {
                if (board[cell].Kind == CellKind.Rune && !IsLit(board, flow, cell))
                    return false;
                if (rule == WinRule.NoOpenEnds && !IsComplete(board, flow, cell))
                    return false;
            }
            return true;
        }

        private static bool IsComplete(Board board, EnergyFlow flow, int cell)
        {
            for (int channel = 0; channel < Board.ChannelsPerCell; channel++)
            {
                if (board.SidesOf(cell, channel) != 0 && flow.DistanceOf(cell, channel) < 0)
                    return false;
            }
            for (int side = 0; side < Hex.Sides; side++)
            {
                if (IsOpenEnd(board, cell, side))
                    return false;
            }
            return true;
        }
    }
}
