using System;

namespace Game.Core
{
    /// <summary>
    /// Which channels have energy. Every channel takes the type of its nearest source, so joined
    /// networks keep their light and spark only where the two types meet.
    /// </summary>
    public sealed class EnergyFlow
    {
        private readonly Board m_Board;
        private readonly EnergyType[] m_Types;
        private readonly int[] m_Distances;
        private readonly bool[] m_Tied;
        private readonly int[] m_Queue;

        public EnergyFlow(Board board)
        {
            m_Board = board;
            int channels = board.Count * Board.ChannelsPerCell;
            m_Types = new EnergyType[channels];
            m_Distances = new int[channels];
            m_Tied = new bool[channels];
            m_Queue = new int[channels];
        }

        /// <summary>True when the two types meet anywhere.</summary>
        public bool HasShortCircuit { get; private set; }

        /// <summary>Distance of the farthest channel that energy arrives at, tied ones included.</summary>
        public int MaxDistance { get; private set; }

        public EnergyType TypeOf(int cell, int channel) => m_Types[Index(cell, channel)];

        /// <summary>
        /// Steps from the nearest source, or −1 where no energy arrives. A tied channel has a distance but
        /// no type, so ask <see cref="TypeOf"/> whether a channel is powered.
        /// </summary>
        public int DistanceOf(int cell, int channel) => m_Distances[Index(cell, channel)];

        /// <summary>Both types arrive here at once. The channel belongs to neither and conducts nothing.</summary>
        public bool IsTied(int cell, int channel) => m_Tied[Index(cell, channel)];

        /// <summary>Two channels of different types touch at this side.</summary>
        public bool SparksAt(int cell, int side)
        {
            int channel = m_Board.ChannelAt(cell, side);
            if (channel < 0)
                return false;
            EnergyType own = TypeOf(cell, channel);
            int next = ConnectedTo(cell, side);
            return own != EnergyType.None && next >= 0 && m_Types[next] != EnergyType.None && m_Types[next] != own;
        }

        public void Recompute()
        {
            Array.Clear(m_Types, 0, m_Types.Length);
            Array.Clear(m_Tied, 0, m_Tied.Length);
            Array.Fill(m_Distances, -1);
            HasShortCircuit = false;

            int count = 0;
            for (int cell = 0; cell < m_Board.Count; cell++)
            {
                if (m_Board[cell].Kind == CellKind.Source)
                    count = Reach(Index(cell, 0), m_Board[cell].Type, 0, count);
            }

            // Breadth first: one distance is finished before the next begins, so a tie is known
            // before the tied channel could pass energy on.
            for (int i = 0; i < count; i++)
            {
                int from = m_Queue[i];
                if (m_Tied[from])
                    continue;
                int cell = from / Board.ChannelsPerCell;
                byte sides = m_Board.SidesOf(cell, from % Board.ChannelsPerCell);
                int distance = m_Distances[from] + 1;
                for (int side = 0; side < Hex.Sides; side++)
                {
                    if ((sides >> side & 1) == 0)
                        continue;
                    int to = ConnectedTo(cell, side);
                    if (to < 0)
                        continue;
                    if (m_Distances[to] < 0)
                    {
                        count = Reach(to, m_Types[from], distance, count);
                    }
                    else if (m_Types[to] != m_Types[from])
                    {
                        HasShortCircuit = true;
                        if (m_Distances[to] == distance)
                        {
                            m_Tied[to] = true;
                            m_Types[to] = EnergyType.None;
                        }
                    }
                }
            }
            MaxDistance = count > 0 ? m_Distances[m_Queue[count - 1]] : 0;
        }

        private int Reach(int channel, EnergyType type, int distance, int count)
        {
            m_Types[channel] = type;
            m_Distances[channel] = distance;
            m_Queue[count] = channel;
            return count + 1;
        }

        /// <summary>The channel joined to this side, or −1 when the sides do not match.</summary>
        private int ConnectedTo(int cell, int side)
        {
            int neighbour = m_Board.Neighbour(cell, side);
            if (neighbour < 0)
                return -1;
            int channel = m_Board.ChannelAt(neighbour, Hex.Opposite(side));
            return channel < 0 ? -1 : Index(neighbour, channel);
        }

        private static int Index(int cell, int channel) => cell * Board.ChannelsPerCell + channel;
    }
}
