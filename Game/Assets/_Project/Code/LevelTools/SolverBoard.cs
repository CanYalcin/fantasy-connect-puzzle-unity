using Game.Core;

namespace Game.LevelTools
{
    /// <summary>
    /// What the solver needs to know about a board and what never changes while solving. A set of orientations
    /// is a byte with a bit for each number of clockwise turns from the start.
    /// </summary>
    public sealed class SolverBoard
    {
        /// <summary>A bridge has a node for each axis (side modulo 3), every other piece only the first.</summary>
        public const int NodesPerCell = 3;

        private readonly Board m_Board;
        private readonly byte[] m_Sides;

        /// <summary>Uses the board's starting orientations; its current ones do not matter.</summary>
        public SolverBoard(Board board)
        {
            m_Board = board;
            m_Sides = new byte[board.Count * Hex.Sides];
            int openSides = 0;
            for (int cell = 0; cell < board.Count; cell++)
            {
                byte start = (byte)(board[cell].Sides | board[cell].SecondSides);
                for (int rotation = 0; rotation < Hex.Sides; rotation++)
                {
                    m_Sides[cell * Hex.Sides + rotation] = Hex.Rotate(start, rotation);
                    openSides += start >> rotation & 1;
                }
                if (board[cell].Kind == CellKind.Empty)
                    continue;
                Pieces++;
                Channels += board[cell].Kind == CellKind.Bridge ? 2 : 1;
                Sources += board[cell].Kind == CellKind.Source ? 1 : 0;
            }
            AddsUpToTrees = Sources > 0 && openSides == 2 * (Channels - Sources);
        }

        public int Count => m_Board.Count;
        public int Columns => m_Board.Columns;
        public int Rows => m_Board.Rows;

        public int Pieces { get; }

        /// <summary>Like <see cref="Pieces"/>, but a bridge counts twice.</summary>
        public int Channels { get; }

        public int Sources { get; }

        /// <summary>
        /// Whether a solved board would be exactly one tree for each source. Every generated level is; a level
        /// made by hand may have too few or too many open sides.
        /// </summary>
        public bool AddsUpToTrees { get; }

        public bool IsPiece(int cell) => m_Board[cell].Kind != CellKind.Empty;
        public bool IsBridge(int cell) => m_Board[cell].Kind == CellKind.Bridge;
        public bool IsSource(int cell) => m_Board[cell].Kind == CellKind.Source;
        public EnergyType TypeOf(int cell) => m_Board[cell].Type;

        /// <summary>The open sides after this many turns, both channels of a bridge together.</summary>
        public byte SidesOf(int cell, int rotation) => m_Sides[cell * Hex.Sides + rotation];

        /// <summary>The piece next to this side, or −1 at the border and at empty cells.</summary>
        public int Neighbour(int cell, int side)
        {
            int neighbour = m_Board.Neighbour(cell, side);
            return neighbour >= 0 && IsPiece(neighbour) ? neighbour : -1;
        }

        /// <summary>
        /// The channel that opens to this side. A bridge's channels are told apart by their axis, which is known
        /// even while the bridge's orientation is not.
        /// </summary>
        public int NodeAt(int cell, int side) => cell * NodesPerCell + (IsBridge(cell) ? side % NodesPerCell : 0);

        /// <summary>Every orientation that looks different; 0 in empty cells.</summary>
        public byte[] StartCandidates()
        {
            var candidates = new byte[Count];
            for (int cell = 0; cell < Count; cell++)
            {
                if (!IsPiece(cell))
                    continue;
                int rotations = m_Board[cell].Fixed ? 1 : Hex.Sides;
                for (int rotation = 0; rotation < rotations; rotation++)
                {
                    if (rotation == 0 || !LooksLikeAnEarlierOne(cell, rotation))
                        candidates[cell] |= (byte)(1 << rotation);
                }
            }
            return candidates;
        }

        private bool LooksLikeAnEarlierOne(int cell, int rotation)
        {
            for (int earlier = 0; earlier < rotation; earlier++)
            {
                if (SidesOf(cell, earlier) == SidesOf(cell, rotation))
                    return true;
            }
            return false;
        }
    }
}
