using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime.View
{
    /// <summary>Draws a <see cref="LevelSession"/> and follows its changes. It never changes the session.</summary>
    public sealed class BoardView : MonoBehaviour
    {
        private const float k_EnergyWaveTime = 0.25f;
        private const float k_WinWaveTime = 0.8f;
        private const float k_WinTime = 1.2f;


        [SerializeField] private PieceView m_PiecePrefab;
        [SerializeField] private SparkView m_SparkPrefab;
        [SerializeField] private LineArt m_Art;
        [SerializeField] private SpriteRenderer m_Wall;

        private readonly List<PieceView> m_Pool = new List<PieceView>();
        private readonly List<SparkView> m_Sparks = new List<SparkView>();
        private PieceView[] m_Pieces;
        private LevelSession m_Session;
        private HexLayout m_Layout;
        private Palette m_Palette;
        private Vector2 m_Centre;
        private float m_WinClock = k_WinTime;

        public Palette Palette => m_Palette;

        /// <summary>Side length of a hex in world units.</summary>
        public float Side => m_Layout.Side;

        /// <summary>One for each place where the two energies meet.</summary>
        public int SparkCount { get; private set; }

        public SparkView SparkAt(int index) => m_Sparks[index];

        public bool IsWinPlaying => m_WinClock < k_WinTime;

        /// <summary>The piece in a cell, or null in an empty one.</summary>
        public PieceView PieceAt(int cell) => m_Pieces[cell];

        /// <summary>From the next <see cref="Show"/> on, the board is made of this stone.</summary>
        public void Dress(Palette palette)
        {
            m_Palette = palette;
            m_Wall.color = palette.Wall;
            foreach (SparkView spark in m_Sparks)
                spark.Dress(m_Art, palette);
        }

        /// <summary>Draws the session as it is now, without animation, on a wall that fills the whole view.</summary>
        public void Show(LevelSession session, Rect area, Rect view)
        {
            m_Wall.transform.position = view.center;
            Vector2 wall = m_Wall.sprite.bounds.size;
            m_Wall.transform.localScale = Vector3.one * Mathf.Max(view.width / wall.x, view.height / wall.y);
            m_Session = session;
            m_Centre = area.center;
            m_Layout = new HexLayout(session.Board, area.width, area.height);
            m_WinClock = k_WinTime;
            m_Pieces = new PieceView[session.Board.Count];
            int used = 0;
            for (int cell = 0; cell < session.Board.Count; cell++)
            {
                if (session.Board[cell].Kind == CellKind.Empty)
                    continue;
                if (used == m_Pool.Count)
                    m_Pool.Add(Instantiate(m_PiecePrefab, transform));
                PieceView piece = m_Pool[used++];
                piece.gameObject.SetActive(true);
                (float x, float y) = m_Layout.CentreOf(cell);
                piece.transform.position = m_Centre + new Vector2(x, y);
                piece.Show(session.Board[cell], session.Board.RotationOf(cell), session.Flow.TypeOf(cell, 0), session.Flow.TypeOf(cell, 1), m_Art, m_Palette, m_Layout.Side);
                m_Pieces[cell] = piece;
            }
            for (int i = used; i < m_Pool.Count; i++)
                m_Pool[i].gameObject.SetActive(false);
            ShowSparks();
        }

        public int CellAt(Vector2 world) => m_Layout.CellAt(world.x - m_Centre.x, world.y - m_Centre.y);

        public void Shake(int cell) => m_Pieces[cell].Shake();

        /// <summary>Turns the tapped piece and lets new energy arrive in order of distance.</summary>
        public void Refresh(int tappedCell)
        {
            m_Pieces[tappedCell].Turn();
            int first = int.MaxValue;
            int last = 0;
            EnergyFlow flow = m_Session.Flow;
            for (int i = 0; i < m_Pieces.Length * Board.ChannelsPerCell; i++)
            {
                (int cell, int channel) = (i / Board.ChannelsPerCell, i % Board.ChannelsPerCell);
                if (m_Pieces[cell] == null || m_Pieces[cell].TypeOf(channel) != EnergyType.None || flow.TypeOf(cell, channel) == EnergyType.None)
                    continue;
                first = Mathf.Min(first, flow.DistanceOf(cell, channel));
                last = Mathf.Max(last, flow.DistanceOf(cell, channel));
            }
            for (int i = 0; i < m_Pieces.Length * Board.ChannelsPerCell; i++)
            {
                (int cell, int channel) = (i / Board.ChannelsPerCell, i % Board.ChannelsPerCell);
                if (m_Pieces[cell] == null)
                    continue;
                int step = flow.DistanceOf(cell, channel) - first;
                m_Pieces[cell].SetEnergy(channel, flow.TypeOf(cell, channel), k_EnergyWaveTime * step / Mathf.Max(1, last - first));
            }
            ShowSparks();
        }

        /// <summary>On the side between two pieces of different energy, or on the piece that both reach at once.</summary>
        private void ShowSparks()
        {
            int shown = SparkCount;
            SparkCount = 0;
            if (m_Session.Flow.HasShortCircuit)
            {
                for (int cell = 0; cell < m_Pieces.Length; cell++)
                {
                    if (m_Pieces[cell] == null)
                        continue;
                    if (m_Session.Flow.IsTied(cell, 0) || m_Session.Flow.IsTied(cell, 1))
                        AddSparkOn(cell);
                    for (int side = 0; side < Hex.Sides / 2; side++) // the other half belongs to the neighbours
                    {
                        if (m_Session.Flow.SparksAt(cell, side))
                            AddSparkBetween(cell, side);
                    }
                }
            }
            for (int i = SparkCount; i < shown; i++)
                m_Sparks[i].Hide();
        }

        private void AddSparkBetween(int cell, int side)
        {
            Vector3 from = m_Pieces[cell].transform.position;
            Vector3 to = m_Pieces[m_Session.Board.Neighbour(cell, side)].transform.position;
            bool isSun = m_Session.Flow.TypeOf(cell, m_Session.Board.ChannelAt(cell, side)) == EnergyType.Sun;
            NextSpark().Show((from + to) / 2, isSun ? from - to : to - from, isSun ? to - from : from - to, m_Layout.Side);
        }

        private void AddSparkOn(int cell)
        {
            Vector3 centre = m_Pieces[cell].transform.position;
            Vector3 sun = Vector3.zero;
            Vector3 moon = Vector3.zero;
            for (int side = 0; side < Hex.Sides; side++)
            {
                int next = m_Session.Board.Neighbour(cell, side);
                int channel = next < 0 || m_Session.Board.ChannelAt(cell, side) < 0 ? -1 : m_Session.Board.ChannelAt(next, Hex.Opposite(side));
                if (channel < 0)
                    continue;
                EnergyType type = m_Session.Flow.TypeOf(next, channel);
                if (type == EnergyType.Sun)
                    sun = m_Pieces[next].transform.position - centre;
                else if (type == EnergyType.Moon)
                    moon = m_Pieces[next].transform.position - centre;
            }
            NextSpark().Show(centre, sun, moon, m_Layout.Side);
        }

        private SparkView NextSpark()
        {
            if (SparkCount == m_Sparks.Count)
            {
                SparkView spark = Instantiate(m_SparkPrefab, transform);
                spark.Dress(m_Art, m_Palette);
                m_Sparks.Add(spark);
            }
            return m_Sparks[SparkCount++];
        }

        /// <summary>A wave from the source across the whole board.</summary>
        public void PlayWin()
        {
            m_WinClock = 0;
            for (int cell = 0; cell < m_Pieces.Length; cell++)
            {
                if (m_Pieces[cell] != null)
                    m_Pieces[cell].Pulse(k_WinWaveTime * m_Session.Flow.DistanceOf(cell, 0) / Mathf.Max(1, m_Session.Flow.MaxDistance));
            }
        }

        public void Tick(float deltaTime)
        {
            if (IsWinPlaying)
                m_WinClock += deltaTime;
            for (int i = 0; i < SparkCount; i++)
                m_Sparks[i].Tick(deltaTime);
            foreach (PieceView piece in m_Pieces)
            {
                if (piece != null)
                    piece.Tick(deltaTime);
            }
        }
    }
}
