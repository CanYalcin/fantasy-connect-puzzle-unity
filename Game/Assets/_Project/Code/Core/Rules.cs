namespace Game.Core
{
    /// <summary>When a board is solved.</summary>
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

        /// <summary>Every side matches, every channel has energy, every rune is lit and the two types never meet.</summary>
        public static bool IsSolved(Board board, EnergyFlow flow)
        {
            if (flow.HasShortCircuit)
                return false;
            for (int cell = 0; cell < board.Count; cell++)
            {
                if (board[cell].Kind == CellKind.Rune && !IsLit(board, flow, cell))
                    return false;
                if (!IsComplete(board, flow, cell))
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
