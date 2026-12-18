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

        private const float k_SparksPerSecond = 14;

        [SerializeField] private PieceView m_PiecePrefab;
        [SerializeField] private SpriteRenderer m_SparkPrefab;
        [SerializeField] private LineArt m_Art;
        [SerializeField] private Palette m_Palette;

        private readonly List<PieceView> m_Pool = new List<PieceView>();
        private readonly List<SpriteRenderer> m_Sparks = new List<SpriteRenderer>();
        private PieceView[] m_Pieces;
        private LevelSession m_Session;
        private HexLayout m_Layout;
        private Vector2 m_Centre;
        private float m_WinClock = k_WinTime;
        private float m_SparkClock;

        public Palette Palette => m_Palette;

        /// <summary>Side length of a hex in world units.</summary>
        public float Side => m_Layout.Side;

        /// <summary>One for each place where the two energies meet.</summary>
        public int SparkCount { get; private set; }

        public Vector3 SparkAt(int index) => m_Sparks[index].transform.position;

        public bool IsWinPlaying => m_WinClock < k_WinTime;

        /// <summary>The piece in a cell, or null in an empty one.</summary>
        public PieceView PieceAt(int cell) => m_Pieces[cell];

        /// <summary>Draws the session as it is now, without animation.</summary>
        public void Show(LevelSession session, Rect area)
        {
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
                    Vector3 centre = m_Pieces[cell].transform.position;
                    if (m_Session.Flow.IsTied(cell, 0) || m_Session.Flow.IsTied(cell, 1))
                        AddSpark(centre);
                    for (int side = 0; side < Hex.Sides / 2; side++) // the other half belongs to the neighbours
                    {
                        if (m_Session.Flow.SparksAt(cell, side))
                            AddSpark((centre + m_Pieces[m_Session.Board.Neighbour(cell, side)].transform.position) / 2);
                    }
                }
            }
            for (int i = SparkCount; i < shown; i++)
                m_Sparks[i].enabled = false;
            TickSparks(0);
        }

        private void AddSpark(Vector3 position)
        {
            if (SparkCount == m_Sparks.Count)
            {
                m_Sparks.Add(Instantiate(m_SparkPrefab, transform));
                m_Sparks[SparkCount].sprite = m_Art.Spark;
                m_Sparks[SparkCount].color = m_Palette.Spark;
            }
            m_Sparks[SparkCount].enabled = true;
            m_Sparks[SparkCount++].transform.position = position;
        }

        /// <summary>They jump to a new angle and size several times a second.</summary>
        private void TickSparks(float deltaTime)
        {
            m_SparkClock += deltaTime;
            int jump = Mathf.FloorToInt(m_SparkClock * k_SparksPerSecond);
            for (int i = 0; i < SparkCount; i++)
            {
                float angle = (jump * 137 + i * 71) % 360;
                float size = m_Layout.Side * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(jump * 2.4f + i)));
                Transform spark = m_Sparks[i].transform;
                spark.localRotation = Quaternion.Euler(0, 0, angle);
                spark.localScale = new Vector3(size, size, 1);
            }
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
            TickSparks(deltaTime);
            foreach (PieceView piece in m_Pieces)
            {
                if (piece != null)
                    piece.Tick(deltaTime);
            }
        }
    }
}
