using System.Collections.Generic;
using Game.Core;

namespace Game.LevelTools
{
    /// <summary>
    /// Counts the arrangements in which exactly two pairs of sides do not match, whether or not the pieces form one
    /// network. Placing the pieces one by one, only the sides that face pieces still to come matter, so all
    /// arrangements that agree on those are counted together. Fast up to the agreed 7 × 11; far larger boards take seconds.
    /// </summary>
    internal static class NearMissCounter
    {
        private const int k_Mismatches = 2;

        // Number of arrangements with 0, 1 and 2 mismatches so far
        private struct Counts
        {
            public long None, One, Two;

            public void Add(Counts other, int mismatches)
            {
                if (mismatches == 0)
                {
                    None += other.None;
                    One += other.One;
                    Two += other.Two;
                }
                else if (mismatches == 1)
                {
                    One += other.None;
                    Two += other.One;
                }
                else
                {
                    Two += other.None;
                }
            }
        }

        public static long Count(SolverBoard board)
        {
            int[] order = Order(board);
            var position = new int[board.Count];
            for (int i = 0; i < order.Length; i++)
                position[order[i]] = i;
            byte[] candidates = board.StartCandidates();

            // Bit i of a key tells whether the i-th facing side in this list is open.
            var facing = new List<(int Cell, int Side)>();
            var states = new Dictionary<ulong, Counts> { [0] = new Counts { None = 1 } };
            for (int i = 0; i < order.Length; i++)
            {
                int cell = order[i];
                if (!board.IsPiece(cell))
                    continue;
                var nextFacing = new List<(int Cell, int Side)>();
                int placedSides = 0;
                foreach ((int other, int side) in facing)
                {
                    if (board.Neighbour(other, side) == cell)
                        placedSides |= 1 << Hex.Opposite(side);
                    else
                        nextFacing.Add((other, side));
                }
                int kept = nextFacing.Count;
                for (int side = 0; side < Hex.Sides; side++)
                {
                    int neighbour = board.Neighbour(cell, side);
                    if (neighbour >= 0 && position[neighbour] > i)
                        nextFacing.Add((cell, side));
                }

                var next = new Dictionary<ulong, Counts>();
                foreach (KeyValuePair<ulong, Counts> state in states)
                {
                    int offered = 0;
                    ulong keptKey = 0;
                    int keptBit = 0;
                    for (int bit = 0; bit < facing.Count; bit++)
                    {
                        ulong isOpen = state.Key >> bit & 1;
                        if (board.Neighbour(facing[bit].Cell, facing[bit].Side) == cell)
                            offered |= (int)isOpen << Hex.Opposite(facing[bit].Side);
                        else
                            keptKey |= isOpen << keptBit++;
                    }
                    for (int rotation = 0; rotation < Hex.Sides; rotation++)
                    {
                        if ((candidates[cell] >> rotation & 1) == 0)
                            continue;
                        int sides = board.SidesOf(cell, rotation);
                        int mismatches = 0;
                        ulong key = keptKey;
                        int bit = kept;
                        for (int side = 0; side < Hex.Sides; side++)
                        {
                            int isOpen = sides >> side & 1;
                            if ((placedSides >> side & 1) != 0)
                                mismatches += isOpen ^ (offered >> side & 1);
                            else if (board.Neighbour(cell, side) < 0)
                                mismatches += isOpen;
                            else
                                key |= (ulong)isOpen << bit++;
                        }
                        if (mismatches > k_Mismatches)
                            continue;
                        next.TryGetValue(key, out Counts counts);
                        counts.Add(state.Value, mismatches);
                        next[key] = counts;
                    }
                }
                states = next;
                facing = nextFacing;
            }
            return states.TryGetValue(0, out Counts total) ? total.Two : 0;
        }

        /// <summary>Walks along the shorter dimension, which keeps the number of facing sides small.</summary>
        internal static int[] Order(SolverBoard board)
        {
            var order = new int[board.Count];
            for (int i = 0; i < order.Length; i++)
                order[i] = board.Rows <= board.Columns ? i : i % board.Columns * board.Rows + i / board.Columns;
            return order;
        }
    }
}
