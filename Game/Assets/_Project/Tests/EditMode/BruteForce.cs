using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Tests
{
    /// <summary>
    /// Tries every orientation of every piece and lets the game's own rules judge the full boards. Slow, but it
    /// shares nothing with the solver.
    /// </summary>
    internal sealed class BruteForce
    {
        private readonly Board m_Board;
        private readonly byte[] m_Placed;
        private readonly int m_AllowedMismatches;
        private readonly Action m_Found;

        private BruteForce(Board board, int allowedMismatches, Action found)
        {
            m_Board = board;
            m_Placed = new byte[board.Count];
            m_AllowedMismatches = allowedMismatches;
            m_Found = found;
        }

        public static int CountSolutions(Board board)
        {
            int count = 0;
            new BruteForce(board, 0, () => count += Rules.IsSolved(board, Boards.Flow(board)) ? 1 : 0).Place(0, 0);
            return count;
        }

        /// <summary>Arrangements in which exactly this many pairs of sides do not match.</summary>
        public static int CountMismatched(Board board, int mismatches)
        {
            int count = 0;
            BruteForce search = null;
            search = new BruteForce(board, mismatches, () => count += search.Mismatches() == mismatches ? 1 : 0);
            search.Place(0, 0);
            return count;
        }

        /// <summary>Whether all runes can be lit, without a short circuit, on a board that is not solved.</summary>
        public static bool CanLookSolved(Board board)
        {
            bool isFound = false;
            var flow = new EnergyFlow(board);
            new BruteForce(board, int.MaxValue, () =>
            {
                if (isFound)
                    return;
                flow.Recompute();
                bool isLit = !flow.HasShortCircuit;
                for (int cell = 0; cell < board.Count && isLit; cell++)
                    isLit = board[cell].Kind != CellKind.Rune || Rules.IsLit(board, flow, cell);
                isFound = isLit && !Rules.IsSolved(board, flow);
            }).Place(0, 0);
            return isFound;
        }

        private int Mismatches()
        {
            int count = 0;
            for (int cell = 0; cell < m_Board.Count; cell++)
                count += MismatchesAt(cell);
            return count;
        }

        private void Place(int cell, int mismatches)
        {
            if (cell == m_Board.Count)
            {
                m_Found();
                return;
            }
            if (m_Board[cell].Kind == CellKind.Empty)
            {
                Place(cell + 1, mismatches);
                return;
            }
            var seen = new HashSet<byte>();
            for (int turn = 0; turn < Hex.Sides; turn++)
            {
                m_Placed[cell] = (byte)(m_Board.SidesOf(cell, 0) | m_Board.SidesOf(cell, 1));
                int total = mismatches + MismatchesAt(cell);
                if (seen.Add(m_Placed[cell]) && total <= m_AllowedMismatches)
                    Place(cell + 1, total);
                if (!m_Board.Rotate(cell))
                    return; // fixed
            }
        }

        // Counts each pair once: at the later cell, or at the piece itself for the border and empty cells
        private int MismatchesAt(int cell)
        {
            int count = 0;
            for (int side = 0; side < Hex.Sides; side++)
            {
                int neighbour = m_Board.Neighbour(cell, side);
                bool isOpen = (m_Placed[cell] >> side & 1) != 0;
                if (neighbour < 0 || m_Board[neighbour].Kind == CellKind.Empty)
                    count += isOpen && m_Board[cell].Kind != CellKind.Empty ? 1 : 0;
                else if (neighbour < cell && m_Board[cell].Kind != CellKind.Empty)
                    count += isOpen != ((m_Placed[neighbour] >> Hex.Opposite(side) & 1) != 0) ? 1 : 0;
            }
            return count;
        }
    }
}
