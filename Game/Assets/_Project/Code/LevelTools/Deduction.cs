using System;
using Game.Core;

namespace Game.LevelTools
{
    /// <summary>The kinds of reasoning a level can need, easiest first.</summary>
    public enum Tier
    {
        None,

        /// <summary>The border and settled neighbours leave one orientation.</summary>
        CertainNeighbour,

        /// <summary>What all remaining orientations of a neighbour have in common rules some out.</summary>
        PartialKnowledge,

        /// <summary>No loops, no closed-off parts, and the two energies never join.</summary>
        WholeNetwork,

        /// <summary>An assumption that leads to a contradiction.</summary>
        WhatIf
    }

    /// <summary>
    /// Shrinks the sets of possible orientations without guessing. The easiest tier that makes progress always
    /// goes first, so the hardest one used tells how hard the board is.
    /// </summary>
    public sealed class Deduction
    {
        private enum Step { Nothing, Progress, Contradiction }

        private readonly SolverBoard m_Board;

        // Sides that every remaining orientation opens, and sides that at least one opens
        private readonly byte[] m_Certain;
        private readonly byte[] m_Possible;

        private readonly int[] m_Joined;
        private readonly int[] m_Trial;

        public Deduction(SolverBoard board)
        {
            m_Board = board;
            m_Certain = new byte[board.Count];
            m_Possible = new byte[board.Count];
            m_Joined = new int[board.Count * SolverBoard.NodesPerCell];
            m_Trial = new int[m_Joined.Length];
        }

        /// <summary>The hardest tier that made progress in any run so far.</summary>
        public Tier Hardest { get; private set; }

        /// <summary>How often only the whole network made progress.</summary>
        public int NetworkSteps { get; private set; }

        public static bool IsSettled(byte[] candidates)
        {
            foreach (byte set in candidates)
            {
                if (!IsSingle(set) && set != 0)
                    return false;
            }
            return true;
        }

        internal static bool IsSingle(byte set) => set != 0 && (set & (set - 1)) == 0;

        /// <summary>Removes orientations until nothing more follows. False when the board cannot be solved.</summary>
        public bool Run(byte[] candidates)
        {
            for (int cell = 0; cell < m_Board.Count; cell++)
                Summarise(cell, candidates[cell]);
            while (true)
            {
                Tier tier = Tier.CertainNeighbour;
                Step step = CheckNeighbours(candidates, onlySettled: true);
                if (step == Step.Nothing)
                {
                    tier = Tier.PartialKnowledge;
                    step = CheckNeighbours(candidates, onlySettled: false);
                }
                if (step == Step.Nothing)
                {
                    tier = Tier.WholeNetwork;
                    step = CheckNetwork(candidates);
                }
                if (step != Step.Progress)
                    return step == Step.Nothing;
                Hardest = (Tier)Math.Max((int)Hardest, (int)tier);
                if (tier == Tier.WholeNetwork)
                    NetworkSteps++;
            }
        }

        private void Summarise(int cell, byte set)
        {
            int certain = set == 0 ? 0 : 0b111111;
            int possible = 0;
            for (int rotation = 0; rotation < Hex.Sides; rotation++)
            {
                if ((set >> rotation & 1) == 0)
                    continue;
                certain &= m_Board.SidesOf(cell, rotation);
                possible |= m_Board.SidesOf(cell, rotation);
            }
            m_Certain[cell] = (byte)certain;
            m_Possible[cell] = (byte)possible;
        }

        private Step CheckNeighbours(byte[] candidates, bool onlySettled)
        {
            Step result = Step.Nothing;
            for (int cell = 0; cell < m_Board.Count; cell++)
            {
                if (candidates[cell] == 0 || (onlySettled && IsSingle(candidates[cell])))
                    continue;
                int open = 0;
                int closed = 0;
                for (int side = 0; side < Hex.Sides; side++)
                {
                    int neighbour = m_Board.Neighbour(cell, side);
                    int opposite = Hex.Opposite(side);
                    if (neighbour < 0)
                        closed |= 1 << side;
                    else if (onlySettled && !IsSingle(candidates[neighbour]))
                        continue;
                    else if ((m_Certain[neighbour] >> opposite & 1) != 0)
                        open |= 1 << side;
                    else if ((m_Possible[neighbour] >> opposite & 1) == 0)
                        closed |= 1 << side;
                }
                byte left = candidates[cell];
                for (int rotation = 0; rotation < Hex.Sides; rotation++)
                {
                    int sides = m_Board.SidesOf(cell, rotation);
                    if ((sides & open) != open || (sides & closed) != 0)
                        left &= (byte)~(1 << rotation);
                }
                if (left == 0)
                    return Step.Contradiction;
                if (left == candidates[cell] || (onlySettled && !IsSingle(left)))
                    continue;
                candidates[cell] = left;
                Summarise(cell, left);
                result = Step.Progress;
            }
            return result;
        }

        /// <summary>
        /// Joins the channels that are certainly connected and looks at the parts. All pieces are judged against
        /// the same parts, so the result does not depend on their order.
        /// </summary>
        private Step CheckNetwork(byte[] candidates)
        {
            for (int node = 0; node < m_Joined.Length; node++)
                m_Joined[node] = node;
            for (int cell = 0; cell < m_Board.Count; cell++)
            {
                for (int side = 0; side < Hex.Sides / 2; side++)
                {
                    if ((m_Certain[cell] >> side & 1) != 0 && !Join(m_Joined, cell, side))
                        return Step.Contradiction;
                }
            }
            for (int cell = 0; cell < m_Board.Count; cell++)
            {
                for (int side = 0; side < Hex.Sides; side++)
                {
                    bool isNode = (m_Certain[cell] >> side & 1) != 0;
                    if (isNode && !CanBeSolved(m_Joined, Find(m_Joined, m_Board.NodeAt(cell, side)), -1))
                        return Step.Contradiction;
                }
            }

            Step result = Step.Nothing;
            for (int cell = 0; cell < m_Board.Count; cell++)
            {
                if (candidates[cell] == 0 || IsSingle(candidates[cell]))
                    continue;
                byte left = candidates[cell];
                for (int rotation = 0; rotation < Hex.Sides; rotation++)
                {
                    if ((left >> rotation & 1) != 0 && !FitsTheNetwork(cell, m_Board.SidesOf(cell, rotation)))
                        left &= (byte)~(1 << rotation);
                }
                if (left == 0)
                    return Step.Contradiction;
                if (left != candidates[cell])
                {
                    candidates[cell] = left;
                    result = Step.Progress;
                }
            }
            for (int cell = 0; cell < m_Board.Count; cell++)
                Summarise(cell, candidates[cell]);
            return result;
        }

        private bool FitsTheNetwork(int cell, byte sides)
        {
            Array.Copy(m_Joined, m_Trial, m_Joined.Length);
            for (int side = 0; side < Hex.Sides; side++)
            {
                bool isNew = ((sides & ~m_Certain[cell]) >> side & 1) != 0;
                if (isNew && !Join(m_Trial, cell, side))
                    return false;
            }
            for (int side = 0; side < Hex.Sides; side++)
            {
                if ((sides >> side & 1) != 0 && !CanBeSolved(m_Trial, Find(m_Trial, m_Board.NodeAt(cell, side)), cell))
                    return false;
            }
            return true;
        }

        /// <summary>False when the two channels are already connected: this would close a loop.</summary>
        private bool Join(int[] joined, int cell, int side)
        {
            int neighbour = m_Board.Neighbour(cell, side);
            int a = Find(joined, m_Board.NodeAt(cell, side));
            int b = Find(joined, m_Board.NodeAt(neighbour, Hex.Opposite(side)));
            joined[a] = b;
            return a != b;
        }

        private static int Find(int[] joined, int node)
        {
            while (joined[node] != node)
                node = joined[node] = joined[joined[node]];
            return node;
        }

        /// <summary>
        /// Whether a part can belong to a solved board: at most one source, one type of energy, and as long as it
        /// is not finished a side that may still open. The decided cell's sides are all settled.
        /// </summary>
        private bool CanBeSolved(int[] joined, int part, int decidedCell)
        {
            int sources = 0;
            int channels = 0;
            bool mayGrow = false;
            EnergyType type = EnergyType.None;
            for (int node = 0; node < joined.Length; node++)
            {
                if (Find(joined, node) != part)
                    continue;
                int cell = node / SolverBoard.NodesPerCell;
                channels++;
                sources += m_Board.IsSource(cell) ? 1 : 0;
                EnergyType own = m_Board.TypeOf(cell);
                if (own != EnergyType.None && type != EnergyType.None && own != type)
                    return false;
                type = own != EnergyType.None ? own : type;
                if (cell == decidedCell || mayGrow)
                    continue;
                int undecided = m_Possible[cell] & ~m_Certain[cell];
                for (int side = 0; side < Hex.Sides && !mayGrow; side++)
                {
                    mayGrow = (undecided >> side & 1) != 0
                        && m_Board.NodeAt(cell, side) == node
                        && m_Board.Neighbour(cell, side) != decidedCell;
                }
            }
            if (sources > 1)
                return false;
            return mayGrow || (sources == 1 && (m_Board.Sources > 1 || channels == m_Board.Channels));
        }
    }
}
