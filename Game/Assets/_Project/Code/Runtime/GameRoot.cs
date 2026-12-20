using System.Collections.Generic;
using Game.Core;
using Game.Runtime.Audio;
using Game.Runtime.Input;
using Game.Runtime.Levels;
using Game.Runtime.Saving;
using Game.Runtime.UI;
using Game.Runtime.View;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// <summary>Runs the game: opens levels, passes taps to the session and lets the view follow.</summary>
    public sealed class GameRoot : MonoBehaviour
    {
        private const int k_FrameRate = 60; // Android renders at 30 unless told otherwise

        [SerializeField] private LevelList m_Levels;
        [SerializeField] private BoardView m_View;
        [SerializeField] private TapHint m_Hint;
        [SerializeField] private TapReader m_Taps;
        [SerializeField] private Camera m_Camera;
        [SerializeField] private RectTransform m_BoardArea;
        [SerializeField] private TMP_Text m_LevelLabel;
        [SerializeField] private Canvas m_Canvas;
        [SerializeField] private GameAudio m_Audio;
        [SerializeField] private GameObject m_ContinueHint;
        [SerializeField] private EndScreen m_End;

        private readonly Vector3[] m_Corners = new Vector3[4];
        private ProgressStore m_Store;
        private Progress m_Progress; // null while trying out drafts: nothing is saved then
        private Rect m_ShownArea;

        public int LevelIndex { get; private set; }
        public int LevelCount => m_Levels.Levels.Length;
        public LevelDefinition Level { get; private set; }
        public LevelSession Session { get; private set; }
        public BoardView View => m_View;
        public TapHint Hint => m_Hint;
        public EndScreen End => m_End;
        public Camera Camera => m_Camera;
        public Canvas Canvas => m_Canvas;
        public GameAudio Audio => m_Audio;

        /// <summary>While the menu or the settings lie over the level: no touches, and its time stands still.</summary>
        public bool IsPaused { get; set; }

        /// <summary>A draft from the level window is open, and nothing is saved.</summary>
        public bool IsTryingOut => m_Progress == null;

        /// <summary>True until the first tap of the first level ever.</summary>
        public bool IsFirstStart => m_Progress != null && m_Progress.Results.Count == 0 && LevelIndex == 0 && Session.Taps == 0;

        /// <summary>Off while the developer panel covers the board.</summary>
        public bool AcceptsTouches { get; set; } = true;

        /// <summary>Seconds spent on this level, until it is solved.</summary>
        public float LevelTime { get; private set; }

        /// <summary>True once the win animation is over.</summary>
        public bool CanContinue => Session.IsSolved && !m_View.IsWinPlaying;

        private void Awake()
        {
            Application.targetFrameRate = k_FrameRate;
            m_End.PlayAgain.onClick.AddListener(PlayAgain);
            m_Taps.Tapped += TouchAt;
        }

        private void Start()
        {
            if (Level == null) // the level window may have opened a draft already
                Begin(new ProgressStore(Application.persistentDataPath));
        }

        /// <summary>Continues where the player stopped, and saves from now on.</summary>
        public void Begin(ProgressStore store)
        {
            m_Store = store;
            m_Progress = store.Load();
            // New levels from an update come first, wherever they are in the list.
            int unsolved = System.Array.FindIndex(m_Levels.Levels, level => !m_Progress.Results.Exists(result => result.Level == level.name));
            int next = unsolved < 0 ? m_Progress.NextLevel : unsolved;
            Open(Mathf.Min(next, LevelCount - 1));
            if (next >= LevelCount)
                ShowEnd();
        }

        private void ShowEnd() => m_End.Show(m_Levels.Levels, m_Progress == null ? new List<LevelResult>() : m_Progress.Results);

        /// <summary>From the end screen back to the first level. The results stay until a level is solved again.</summary>
        public void PlayAgain()
        {
            if (m_Progress != null)
            {
                m_Progress.GoTo(0);
                m_Store.Save(m_Progress);
            }
            Open(0);
        }

        private void OnDestroy() => m_Taps.Tapped -= TouchAt;

        // Android may end the app at any time after one of these.
        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
                SaveLevel();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                SaveLevel();
        }

        private void OnApplicationQuit() => SaveLevel();

        /// <summary>Saves how the pieces lie. A solved level is saved already.</summary>
        public void SaveLevel()
        {
            if (m_Progress == null || Session == null || Session.IsSolved || m_End.IsShown)
                return;
            m_Progress.Store(Level.name, Level.Stamp, Session, LevelTime);
            m_Store.Save(m_Progress);
        }

        /// <summary>Forgets everything and starts over; for the developer panel.</summary>
        public void ResetProgress()
        {
            m_Store?.Delete();
            m_Progress = m_Progress == null ? null : new Progress();
            Open(0);
        }

        private void Update()
        {
            FitBoard();
            Tick(Time.deltaTime);
        }

        /// <summary>Follows the board area: it settles after the first frame, is smaller in the menu, and tablets can change shape.</summary>
        public void FitBoard()
        {
            if (BoardArea() != m_ShownArea)
                ShowBoard();
        }

        public void Tick(float deltaTime)
        {
            if (!Session.IsSolved && !IsPaused)
                LevelTime += deltaTime;
            m_View.Tick(deltaTime);
            m_Hint.Tick(deltaTime);
            m_End.Tick(deltaTime);
            m_ContinueHint.SetActive(CanContinue && !IsPaused);
        }

        public void Open(int index)
        {
            LevelIndex = index;
            Dress(m_Levels.PaletteOf(index));
            (AudioClip music, float loudness) = m_Levels.MusicOf(index);
            m_Audio.PlayMusic(music, loudness);
            Load(m_Levels.Levels[index]);
            m_LevelLabel.SetText("{0}", index + 1);
            if (m_Progress == null || !m_Progress.Restore(Level.name, Level.Stamp, Session, out float seconds))
                return;
            LevelTime = seconds;
            ShowBoard();
        }

        /// <summary>Opens a level that need not be in the list, for trying out drafts. The place in the list stays, and nothing is saved from now on.</summary>
        public void Open(LevelDefinition level)
        {
            if (m_View.Palette == null)
                Dress(m_Levels.PaletteOf(0));
            SaveLevel();
            m_Progress = null;
            Load(level);
        }

        private void Dress(Palette palette)
        {
            m_View.Dress(palette);
            m_Camera.backgroundColor = palette.Background;
        }

        private void Load(LevelDefinition level)
        {
            m_End.Hide();
            Level = level;
            Session = new LevelSession(level.CreateBoard());
            LevelTime = 0;
            m_LevelLabel.SetText(level.name);
            m_ContinueHint.SetActive(false);
            ShowBoard();
        }

        public void Tap(int cell)
        {
            TapResult result = Session.Tap(cell);
            if (result == TapResult.Locked)
            {
                m_View.Shake(cell);
                m_Audio.Play(Sound.Locked);
            }
            if (result != TapResult.Rotated && result != TapResult.Solved)
                return;
            ShowHint();
            m_View.Refresh(cell);
            // One sound for each tap: several at the same time are tiring.
            bool isSolved = result == TapResult.Solved;
            m_Audio.Play(isSolved ? Sound.Win : Sound.Turn);
            if (isSolved)
                m_Audio.Vibrate();
            if (result != TapResult.Solved)
                return;
            m_View.PlayWin();
            if (m_Progress == null)
                return;
            m_Progress.Solve(LevelIndex, Level.name, LevelTime, Session.Taps);
            m_Store.Save(m_Progress);
        }

        public void Restart()
        {
            Session.Restart();
            LevelTime = 0;
            ShowBoard();
        }

        public void RefreshTexts()
        {
            if (m_End.IsShown)
                ShowEnd();
        }

        /// <summary>A tap after a win opens the next level, or the end screen after the last one.</summary>
        public void Continue()
        {
            if (CanContinue)
                MoveOn();
        }

        /// <summary>After a solved level, without waiting for the win to play.</summary>
        public void MoveOn()
        {
            if (LevelIndex + 1 < LevelCount)
                Open(LevelIndex + 1);
            else
                ShowEnd();
        }

        /// <summary>A finger touched the screen here, in pixels.</summary>
        public void TouchAt(Vector2 screenPoint)
        {
            Vector2 world = m_Camera.ScreenToWorldPoint(screenPoint);
            if (!AcceptsTouches || IsPaused || m_End.IsShown || world.y > m_ShownArea.yMax) // the top bar has its own buttons
                return;
            if (Session.IsSolved)
                Continue();
            else
                Tap(m_View.CellAt(world));
        }

        private void ShowBoard()
        {
            m_ShownArea = BoardArea();
            float height = 2 * m_Camera.orthographicSize;
            var size = new Vector2(height * m_Camera.aspect, height);
            m_View.Show(Session, m_ShownArea, new Rect((Vector2)m_Camera.transform.position - size / 2, size));
            ShowHint();
        }

        private void ShowHint()
        {
            int cell = HintedCell();
            if (cell < 0)
                m_Hint.Hide();
            else
                m_Hint.Show(m_View.PieceAt(cell).transform.position, m_View.Side);
        }

        /// <summary>
        /// On the first level: the source until it lies right, because it can be turned too, then the piece it leads
        /// to, where the energy flows in. Otherwise −1.
        /// </summary>
        private int HintedCell()
        {
            if (Level != m_Levels.Levels[0] || Session.IsSolved)
                return -1;
            int source = System.Array.FindIndex(Level.Cells, cell => cell.Kind == CellKind.Source);
            if (!IsRight(source))
                return source;
            for (int side = 0; side < Hex.Sides; side++)
            {
                if ((Session.Board.SidesOf(source, 0) >> side & 1) == 0)
                    continue;
                int next = Session.Board.Neighbour(source, side);
                if (!IsRight(next))
                    return next;
            }
            return -1;
        }

        private bool IsRight(int cell) => Session.Board.SidesOf(cell, 0) == Hex.Rotate(Level.Cells[cell].Sides, Level.SolutionTaps[cell]);

        private Rect BoardArea()
        {
            m_BoardArea.GetWorldCorners(m_Corners); // screen pixels on an overlay canvas
            Vector2 min = m_Camera.ScreenToWorldPoint(m_Corners[0]);
            Vector2 max = m_Camera.ScreenToWorldPoint(m_Corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
