using Game.Runtime.Audio;
using Game.Runtime.Saving;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>Everything around the levels: the menu, the settings, the buttons and Android's back button.</summary>
    [DefaultExecutionOrder(1)] // the game has to begin first
    public sealed class Shell : MonoBehaviour
    {
        private const float k_MenuFadeTime = 0.3f;
        private const float k_Faint = 0.35f;

        // Margins of the board in the canvas: left and bottom, then right and top
        private static readonly Vector2 s_LevelMin = new Vector2(8, 56);
        private static readonly Vector2 s_LevelMax = new Vector2(-8, -64);
        private static readonly Vector2 s_MenuMin = new Vector2(44, 152);
        private static readonly Vector2 s_MenuMax = new Vector2(-44, -204);

        [SerializeField] private GameRoot m_Game;
        [SerializeField] private RectTransform m_BoardArea;
        [SerializeField] private CanvasGroup m_Menu;
        [SerializeField] private Button m_Start;
        [SerializeField] private TMP_Text m_MenuLevel;
        [SerializeField] private TMP_Text m_LevelLabel;
        [SerializeField] private SettingsWindow m_Window;
        [SerializeField] private Button m_SettingsButton;
        [SerializeField] private Image m_SettingsIcon;
        [SerializeField] private Sprite m_OpenSprite;
        [SerializeField] private Sprite m_CloseSprite;
        [SerializeField] private CanvasGroup m_Restart;
        [SerializeField] private Button m_RestartButton;
        [SerializeField] private CanvasGroup m_Home;
        [SerializeField] private Button m_HomeButton;

        private SettingsStore m_Store;
        private int m_MenuIndex = -1; // the level that the menu names

        public Settings Settings { get; private set; }
        public SettingsWindow Window => m_Window;
        public bool IsMenuShown { get; private set; }
        public bool CanRestart => m_Restart.interactable;
        public bool CanGoHome => m_Home.interactable;
        public string MenuLevel => m_MenuLevel.text;

        private void Awake()
        {
            foreach (Button button in m_Game.Canvas.GetComponentsInChildren<Button>(true))
                button.onClick.AddListener(() => m_Game.Audio.Play(Sound.Click));
            m_Start.onClick.AddListener(Play);
            m_SettingsButton.onClick.AddListener(ToggleSettings);
            m_Window.Outside.onClick.AddListener(ToggleSettings);
            m_RestartButton.onClick.AddListener(m_Game.Restart);
            m_HomeButton.onClick.AddListener(ShowMenu);
            m_Window.Sound.onClick.AddListener(() => Switch(ref Settings.HasSound));
            m_Window.Music.onClick.AddListener(() => Switch(ref Settings.HasMusic));
            m_Window.Vibration.onClick.AddListener(() => Switch(ref Settings.HasVibration));
            m_Window.English.onClick.AddListener(() => Speak(Language.English));
            m_Window.Turkish.onClick.AddListener(() => Speak(Language.Turkish));
        }

        private void Start() => Begin(new SettingsStore(Application.persistentDataPath, Application.systemLanguage));

        /// <summary>Call after the game has begun: the very first start goes straight into level 1.</summary>
        public void Begin(SettingsStore store)
        {
            m_Store = store;
            Settings = store.Load();
            ApplySwitches();
            RefreshTexts();
            m_Window.Hide();
            if (m_Game.IsTryingOut || m_Game.IsFirstStart || m_Game.End.IsShown)
                SetMenu(false);
            else
                ShowMenu();
            m_Menu.alpha = IsMenuShown ? 1 : 0;
            Tick(0);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) // Android's back button
                Back();
            Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            if (IsMenuShown && m_Game.IsTryingOut) // the level window may open a draft at any time
                Play();
            m_Menu.alpha = Mathf.MoveTowards(m_Menu.alpha, IsMenuShown ? 1 : 0, deltaTime / k_MenuFadeTime);
            m_Menu.gameObject.SetActive(m_Menu.alpha > 0);
            float inMenu = Mathf.SmoothStep(0, 1, m_Menu.alpha); // the board makes room for the texts and grows back
            m_BoardArea.offsetMin = Vector2.Lerp(s_LevelMin, s_MenuMin, inMenu);
            m_BoardArea.offsetMax = Vector2.Lerp(s_LevelMax, s_MenuMax, inMenu);
            m_Game.FitBoard();

            RefreshPause();
            if (m_MenuIndex != m_Game.LevelIndex)
                RefreshMenuLevel();

            float inLevel = 1 - m_Menu.alpha;
            m_LevelLabel.alpha = inLevel; // the menu has its own
            bool isPlaying = !m_Game.End.IsShown && !m_Game.Session.IsSolved;
            Show(m_Restart, isPlaying && m_Game.Session.Taps > 0, isPlaying ? inLevel : 0);
            Show(m_Home, isPlaying, isPlaying ? inLevel : 0); // after a win, "tap to continue" is there
        }

        private static void Show(CanvasGroup button, bool canPress, float alpha)
        {
            button.interactable = button.blocksRaycasts = canPress && alpha >= 1;
            button.alpha = canPress ? alpha : alpha * k_Faint;
        }

        /// <summary>The level shrinks back to its place behind the title; nothing of it is lost.</summary>
        public void ShowMenu()
        {
            m_Game.SaveLevel();
            CloseSettings();
            if (m_Game.Session.IsSolved)
                m_Game.MoveOn();
            if (m_Game.End.IsShown)
                return;
            SetMenu(true);
        }

        public void Play() => SetMenu(false);

        public void ToggleSettings()
        {
            if (m_Window.IsShown)
            {
                CloseSettings();
                return;
            }
            m_Window.Show(Settings, m_Game.View.Palette);
            m_SettingsIcon.sprite = m_CloseSprite;
            RefreshPause();
        }

        private void CloseSettings()
        {
            m_Window.Hide();
            m_SettingsIcon.sprite = m_OpenSprite;
            RefreshPause();
        }

        /// <summary>One step back: out of the settings, out of the level, out of the game.</summary>
        public void Back()
        {
            if (m_Window.IsShown)
                CloseSettings();
            else if (IsMenuShown || m_Game.End.IsShown)
                Application.Quit();
            else
                ShowMenu();
        }

        public void Speak(Language language)
        {
            Settings.Language = language;
            RefreshTexts();
            SaveSettings();
        }

        private void Switch(ref bool setting)
        {
            setting = !setting;
            SaveSettings();
        }

        private void SaveSettings()
        {
            m_Store.Save(Settings);
            m_Window.Refresh(Settings);
            ApplySwitches();
        }

        private void ApplySwitches()
        {
            m_Game.Audio.HasSound = Settings.HasSound;
            m_Game.Audio.HasMusic = Settings.HasMusic;
            m_Game.Audio.HasVibration = Settings.HasVibration;
        }

        private void RefreshTexts()
        {
            Texts.Language = Settings.Language;
            foreach (LocalizedText text in m_Game.Canvas.GetComponentsInChildren<LocalizedText>(true))
                text.Refresh();
            RefreshMenuLevel();
            m_Game.RefreshTexts();
        }

        private void RefreshMenuLevel()
        {
            m_MenuIndex = m_Game.LevelIndex;
            m_MenuLevel.text = string.Format(Texts.Get(TextId.LevelNumber), m_MenuIndex + 1);
        }

        private void SetMenu(bool isShown)
        {
            IsMenuShown = isShown;
            m_Menu.blocksRaycasts = isShown;
            RefreshPause();
        }

        // Also while the menu fades: the second of a double tap must not land on the growing board.
        private void RefreshPause() => m_Game.IsPaused = IsMenuShown || m_Menu.alpha > 0 || m_Window.IsShown;
    }
}
