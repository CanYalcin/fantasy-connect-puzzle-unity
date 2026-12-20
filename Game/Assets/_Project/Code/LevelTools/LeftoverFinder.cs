using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.LevelTools
{
    /// <summary>
    /// Finds out whether all runes of a level can be lit while some pieces stay dark. The open sides of a level are
    /// just enough for one tree per source, so only channels with two sides can be left over, and the lit pieces
    /// must fit together without an open end. Like <see cref="NearMissCounter"/> it places the pieces one by one
    /// and remembers only what matters for those still to come: which facing sides are open, and to which network
    /// they belong.
    /// </summary>
    internal static class LeftoverFinder
    {
        private const int k_BitsPerSide = 4; // the network of a facing side, or 0 when it is closed
        private const int k_MaxFacing = 64 / k_BitsPerSide;
        private const int k_BitsPerNetwork = 3; // energy type and source
        private const int k_HasSource = 4;
        private const int k_FirstOwn = k_MaxFacing; // numbers for the channels of the piece being placed

        /// <summary>A way to place a piece: the open sides of its lit channels.</summary>
        private readonly struct Option
        {
            public readonly int First, Second;
            public readonly bool IsLeftover;

            public Option(int first, int second, bool isLeftover)
            {
                First = first;
                Second = second;
                IsLeftover = isLeftover;
            }
        }

        public static bool Exists(SolverBoard board)
        {
            int[] order = NearMissCounter.Order(board);
            var position = new int[board.Count];
            for (int i = 0; i < order.Length; i++)
                position[order[i]] = i;
            byte[] candidates = board.StartCandidates();

            var facing = new List<(int Cell, int Side)>();
            var states = new HashSet<(ulong Sides, ulong Networks, bool HasLeftover)> { (0, 0, false) };
            for (int i = 0; i < order.Length; i++)
            {
                int cell = order[i];
                if (!board.IsPiece(cell))
                    continue;
                int[] kept = Enumerable.Range(0, facing.Count).Where(at => board.Neighbour(facing[at].Cell, facing[at].Side) != cell).ToArray();
                int[] ahead = Enumerable.Range(0, Hex.Sides).Where(side => board.Neighbour(cell, side) >= 0 && position[board.Neighbour(cell, side)] > i).ToArray();
                if (kept.Length + ahead.Length >= k_MaxFacing)
                    throw new ArgumentException("The board is too wide.", nameof(board));
                var placement = new Placement(board, cell, facing, kept, ahead);
                Option[] options = Options(board, cell, candidates[cell]).ToArray();

                var next = new HashSet<(ulong, ulong, bool)>();
                foreach ((ulong sides, ulong networks, bool hasLeftover) in states)
                {
                    foreach (Option option in options)
                    {
                        if (placement.Try(sides, networks, option, out ulong nextSides, out ulong nextNetworks))
                            next.Add((nextSides, nextNetworks, hasLeftover || option.IsLeftover));
                    }
                }
                states = next;
                facing = kept.Select(at => facing[at]).Concat(ahead.Select(side => (cell, side))).ToList();
            }
            return states.Contains((0, 0, true));
        }

        private static IEnumerable<Option> Options(SolverBoard board, int cell, byte candidates)
        {
            bool isBridge = board.IsBridge(cell);
            bool hasTwoSides = CountSides(board.SidesOf(cell, 0)) == 2;
            for (int rotation = 0; rotation < Hex.Sides; rotation++)
            {
                if ((candidates >> rotation & 1) == 0)
                    continue;
                int sides = board.SidesOf(cell, rotation);
                if (!isBridge)
                {
                    yield return new Option(sides, 0, false);
                    continue;
                }
                int first = 0;
                for (int side = 0; first == 0; side++)
                    first = sides & (1 << side | 1 << Hex.Opposite(side));
                yield return new Option(first, sides & ~first, false);
                yield return new Option(first, 0, true);
                yield return new Option(sides & ~first, 0, true);
            }
            if (isBridge || (hasTwoSides && !board.IsSource(cell)))
                yield return new Option(0, 0, true);
        }

        private static int CountSides(int sides)
        {
            int count = 0;
            for (; sides != 0; sides &= sides - 1)
                count++;
            return count;
        }

        /// <summary>Adds one piece to a state.</summary>
        private sealed class Placement
        {
            private readonly SolverBoard m_Board;
            private readonly int m_Cell;
            private readonly int[] m_Kept;
            private readonly int[] m_Ahead;
            private readonly int[] m_FacingAt = new int[Hex.Sides]; // the neighbour's side in the state, or −1
            private readonly int[] m_NetworkOf; // of the facing sides, then of the piece's two channels
            private readonly int[] m_Info = new int[k_FirstOwn + 2];
            private readonly int[] m_NewNumber = new int[k_FirstOwn + 2];

            public Placement(SolverBoard board, int cell, List<(int Cell, int Side)> facing, int[] kept, int[] ahead)
            {
                m_Board = board;
                m_Cell = cell;
                m_Kept = kept;
                m_Ahead = ahead;
                m_NetworkOf = new int[facing.Count + 2];
                Array.Fill(m_FacingAt, -1);
                for (int at = 0; at < facing.Count; at++)
                {
                    if (board.Neighbour(facing[at].Cell, facing[at].Side) == cell)
                        m_FacingAt[Hex.Opposite(facing[at].Side)] = at;
                }
            }

            private int First => m_NetworkOf.Length - 2;

            /// <summary>False when the piece does not fit or a network without a source is closed off.</summary>
            public bool Try(ulong sides, ulong networks, Option option, out ulong nextSides, out ulong nextNetworks)
            {
                nextSides = nextNetworks = 0;
                for (int at = 0; at < First; at++)
                    m_NetworkOf[at] = (int)(sides >> at * k_BitsPerSide & 15);
                for (int network = 1; network < k_FirstOwn; network++)
                    m_Info[network] = (int)(networks >> network * k_BitsPerNetwork & 7);
                m_NetworkOf[First] = option.First == 0 ? 0 : k_FirstOwn;
                m_NetworkOf[First + 1] = option.Second == 0 ? 0 : k_FirstOwn + 1;
                m_Info[k_FirstOwn] = (int)m_Board.TypeOf(m_Cell) | (m_Board.IsSource(m_Cell) ? k_HasSource : 0);
                m_Info[k_FirstOwn + 1] = 0;

                for (int side = 0; side < Hex.Sides; side++)
                {
                    int channel = (option.First >> side & 1) != 0 ? First : (option.Second >> side & 1) != 0 ? First + 1 : -1;
                    if (m_FacingAt[side] >= 0)
                    {
                        int other = m_NetworkOf[m_FacingAt[side]];
                        if ((channel >= 0) != (other != 0) || (channel >= 0 && !Join(m_NetworkOf[channel], other)))
                            return false;
                    }
                    else if (channel >= 0 && m_Board.Neighbour(m_Cell, side) < 0)
                    {
                        return false;
                    }
                }

                Array.Clear(m_NewNumber, 0, m_NewNumber.Length);
                int count = 0;
                int bit = 0;
                foreach (int at in m_Kept)
                    Write(m_NetworkOf[at], ref bit, ref count, ref nextSides, ref nextNetworks);
                foreach (int side in m_Ahead)
                {
                    int network = (option.First >> side & 1) != 0 ? m_NetworkOf[First] : (option.Second >> side & 1) != 0 ? m_NetworkOf[First + 1] : 0;
                    Write(network, ref bit, ref count, ref nextSides, ref nextNetworks);
                }
                foreach (int network in m_NetworkOf)
                {
                    bool isClosed = network != 0 && m_NewNumber[network] == 0;
                    if (isClosed && (m_Info[network] & k_HasSource) == 0)
                        return false;
                }
                return true;
            }

            private bool Join(int own, int other)
            {
                int a = m_Info[own];
                int b = m_Info[other];
                bool areTwoSources = (a & b & k_HasSource) != 0;
                bool areTwoTypes = (a & 3) != 0 && (b & 3) != 0 && (a & 3) != (b & 3);
                if (own == other || areTwoSources || areTwoTypes) // the first would be a loop
                    return false;
                m_Info[own] = a | b;
                for (int at = 0; at < m_NetworkOf.Length; at++)
                {
                    if (m_NetworkOf[at] == other)
                        m_NetworkOf[at] = own;
                }
                return true;
            }

            // Numbers the networks in the order in which they appear, so that equal states are equal.
            private void Write(int network, ref int bit, ref int count, ref ulong sides, ref ulong networks)
            {
                if (network != 0)
                {
                    if (m_NewNumber[network] == 0)
                    {
                        m_NewNumber[network] = ++count;
                        networks |= (ulong)m_Info[network] << count * k_BitsPerNetwork;
                    }
                    sides |= (ulong)m_NewNumber[network] << bit;
                }
                bit += k_BitsPerSide;
            }
        }
    }
}
