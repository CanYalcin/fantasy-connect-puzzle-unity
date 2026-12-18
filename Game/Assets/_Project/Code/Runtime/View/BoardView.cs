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
        [SerializeField] private LineArt m_Art;
        [SerializeField] private Palette m_Palette;

        private readonly List<PieceView> m_Pool = new List<PieceView>();
        private PieceView[] m_Pieces;
        private LevelSession m_Session;
        private HexLayout m_Layout;
        private Vector2 m_Centre;
        private float m_WinClock = k_WinTime;

        public Palette Palette => m_Palette;

        /// <summary>Side length of a hex in world units.</summary>
        public float Side => m_Layout.Side;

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
                piece.Show(session.Board[cell], session.Board.RotationOf(cell), IsPowered(cell), m_Art, m_Palette, m_Layout.Side);
                m_Pieces[cell] = piece;
            }
            for (int i = used; i < m_Pool.Count; i++)
                m_Pool[i].gameObject.SetActive(false);
        }

        public int CellAt(Vector2 world) => m_Layout.CellAt(world.x - m_Centre.x, world.y - m_Centre.y);

        public void Shake(int cell) => m_Pieces[cell].Shake();

        /// <summary>Turns the tapped piece and lets new energy arrive in order of distance.</summary>
        public void Refresh(int tappedCell)
        {
            m_Pieces[tappedCell].Turn();
            int first = int.MaxValue;
            int last = 0;
            for (int cell = 0; cell < m_Pieces.Length; cell++)
            {
                if (m_Pieces[cell] == null || m_Pieces[cell].IsPowered || !IsPowered(cell))
                    continue;
                first = Mathf.Min(first, m_Session.Flow.DistanceOf(cell, 0));
                last = Mathf.Max(last, m_Session.Flow.DistanceOf(cell, 0));
            }
            for (int cell = 0; cell < m_Pieces.Length; cell++)
            {
                if (m_Pieces[cell] == null)
                    continue;
                int step = m_Session.Flow.DistanceOf(cell, 0) - first;
                m_Pieces[cell].SetPower(IsPowered(cell), k_EnergyWaveTime * step / Mathf.Max(1, last - first));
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
            foreach (PieceView piece in m_Pieces)
            {
                if (piece != null)
                    piece.Tick(deltaTime);
            }
        }

        private bool IsPowered(int cell) => m_Session.Flow.TypeOf(cell, 0) != EnergyType.None;
    }
}
