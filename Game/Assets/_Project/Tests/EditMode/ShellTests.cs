using System.IO;
using Game.Core;
using Game.Runtime.Saving;
using Game.Runtime.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = NUnit.Framework.Is;

namespace Game.Tests
{
    /// <summary>The menu, the settings and the buttons around a level.</summary>
    public class ShellTests : GameSceneTests
    {
        private Shell m_Shell;

        [SetUp]
        public void StartGame()
        {
            m_Shell = m_Game.GetComponent<Shell>();
            m_Folder = Directory.CreateDirectory(Path.Combine(Application.temporaryCachePath, "ShellTests")).FullName;
            new ProgressStore(m_Folder).Delete();
            new SettingsStore(m_Folder, SystemLanguage.English).Delete();
            StartAgain();
        }

        [TearDown]
        public void ResetLanguage() => Texts.Language = Language.English;

        private void StartAgain()
        {
            m_Game.Begin(new ProgressStore(m_Folder));
            m_Shell.Begin(new SettingsStore(m_Folder, SystemLanguage.English));
            m_Shell.Tick(1);
        }

        [Test]
        public void OnlyTheFirstStartSkipsTheMenu()
        {
            Assert.That(m_Shell.IsMenuShown, Is.False);
            Solve();
            StartAgain();
            Assert.That(m_Shell.IsMenuShown, Is.True);
            Assert.That(m_Shell.MenuLevel, Is.EqualTo("LEVEL 2"));

            int cell = FirstCell(CellKind.Channel);
            m_Game.TouchAt(ScreenPointOf(cell));
            Assert.That(m_Game.Session.Taps, Is.Zero, "the tap that starts the level turns nothing");
            m_Shell.Play();
            m_Game.TouchAt(ScreenPointOf(cell));
            Assert.That(m_Game.Session.Taps, Is.Zero, "nor does the second of a double tap, while the board still grows");
            m_Shell.Tick(1);
            m_Game.TouchAt(ScreenPointOf(cell));
            Assert.That(m_Game.Session.Taps, Is.EqualTo(1));
        }

        [Test]
        public void TheMenuAfterAWinShowsTheNextLevel()
        {
            Solve();
            m_Shell.Back(); // even while the win is still playing
            m_Shell.Tick(0.016f);
            Assert.That(m_Shell.IsMenuShown, Is.True);
            Assert.That(m_Shell.MenuLevel, Is.EqualTo("LEVEL 2"));
            Assert.That(m_Game.Session.IsSolved, Is.False);

            m_Game.Open(m_Game.LevelCount - 1);
            m_Shell.Play();
            Solve();
            m_Shell.Back();
            Assert.That(m_Game.End.IsShown, Is.True, "the results follow the last level");
            Assert.That(m_Shell.IsMenuShown, Is.False);
        }

        [Test]
        public void ClosingTheAppWithTheSettingsOpenSavesBoth()
        {
            int cell = FirstCell(CellKind.Channel);
            m_Game.Tap(cell);
            m_Shell.ToggleSettings();
            m_Shell.Speak(Language.Turkish);
            m_Game.SaveLevel();
            StartAgain();
            Assert.That(m_Game.Session.Board.RotationOf(cell), Is.EqualTo(1));
            Assert.That(m_Shell.Settings.Language, Is.EqualTo(Language.Turkish));
        }

        [Test]
        public void TheMenuFollowsTheDeveloperPanel()
        {
            m_Shell.ShowMenu();
            m_Game.Open(6);
            m_Shell.Tick(0);
            Assert.That(m_Shell.MenuLevel, Is.EqualTo("LEVEL 7"));
        }

        [Test]
        public void AFrameAllocatesNothing()
        {
            m_Shell.Tick(0.016f);
            Assert.That(() => m_Shell.Tick(0.016f), UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void TheMenuTextsDoNotLieOnTheBoard([Values(1, 11, 29)] int level)
        {
            m_Game.Open(level);
            float size = View.Side;
            m_Shell.ShowMenu();
            m_Shell.Tick(1);
            float top = Corner("Title", 0).y;
            float bottom = Corner("Tap To Start", 1).y;
            for (int cell = 0; cell < m_Game.Session.Board.Count; cell++)
            {
                if (View.PieceAt(cell) == null)
                    continue;
                float half = View.Side * Screen.height / (2 * m_Game.Camera.orthographicSize);
                Assert.That(ScreenPointOf(cell).y, Is.InRange(bottom + half * 0.8f, top - half * 0.8f));
            }
            m_Shell.Play();
            m_Shell.Tick(1);
            Assert.That(View.Side, Is.EqualTo(size).Within(0.0001f), "full size again");
        }

        private Vector3 Corner(string name, int corner)
        {
            var corners = new Vector3[4];
            foreach (RectTransform rect in m_Game.Canvas.GetComponentsInChildren<RectTransform>(true))
            {
                if (rect.name == name && rect.parent.parent.name == "Menu")
                    rect.GetWorldCorners(corners);
            }
            return corners[corner];
        }

        [Test]
        public void TimeStandsStillInMenuAndSettings()
        {
            m_Game.Tick(2);
            m_Shell.ToggleSettings();
            m_Game.Tick(10);
            m_Shell.ToggleSettings();
            m_Game.Tick(1);
            m_Shell.ShowMenu();
            m_Game.Tick(10);
            m_Shell.ToggleSettings();
            m_Shell.ToggleSettings();
            m_Game.Tick(10);
            Assert.That(m_Game.LevelTime, Is.EqualTo(3).Within(0.01), "the menu is still there after the settings");
        }

        [Test]
        public void TheButtonsAreThereWhenTheyCanDoSomething()
        {
            m_Shell.Tick(0);
            Assert.That(m_Shell.CanRestart, Is.False, "nothing to restart yet");
            Assert.That(m_Shell.CanGoHome, Is.True);
            m_Game.Tap(FirstCell(CellKind.Channel));
            m_Shell.Tick(0);
            Assert.That(m_Shell.CanRestart, Is.True);
            m_Game.Restart();
            Solve();
            m_Shell.Tick(0);
            Assert.That(m_Shell.CanRestart || m_Shell.CanGoHome, Is.False, "a tap anywhere goes on");
            m_Shell.ShowMenu();
            m_Shell.Tick(1);
            Assert.That(m_Shell.CanRestart || m_Shell.CanGoHome, Is.False);
        }

        [Test]
        public void TheWayToTheMenuIsTheWayInReversed()
        {
            float inLevel = View.Side;
            m_Shell.ShowMenu();
            m_Shell.Tick(0.15f);
            float between = View.Side;
            m_Shell.Tick(1);
            float inMenu = View.Side;
            Assert.That(between, Is.LessThan(inLevel).And.GreaterThan(inMenu));
            m_Shell.Play();
            m_Shell.Tick(0.15f);
            Assert.That(View.Side, Is.EqualTo(between).Within(0.001f));
        }

        [Test]
        public void OnlyTheAreaAroundThePlateClosesTheSettings()
        {
            m_Shell.ToggleSettings();
            Transform outside = m_Shell.Window.Outside.transform;
            foreach (UnityEngine.UI.Graphic graphic in m_Shell.Window.GetComponentsInChildren<UnityEngine.UI.Graphic>())
                Assert.That(graphic.transform == outside || !graphic.transform.IsChildOf(outside), Is.True, $"a tap on {graphic.name} would close the window");
            Assert.That(outside.GetSiblingIndex(), Is.Zero, "the plate lies above it");
            var area = (RectTransform)outside;
            Assert.That(area.rect.size, Is.EqualTo(((RectTransform)m_Game.Canvas.transform).rect.size));

            Vector2 board = ScreenPointOf(FirstCell(CellKind.Channel));
            m_Game.TouchAt(board);
            Assert.That(m_Game.Session.Taps, Is.Zero, "the tap that closes the window turns nothing");
        }

        [Test]
        public void TheSwitchesReachTheSound()
        {
            m_Shell.Settings.HasMusic = m_Shell.Settings.HasSound = m_Shell.Settings.HasVibration = false;
            m_Shell.Speak(Language.English); // saves
            Assert.That(m_Game.Audio.HasMusic || m_Game.Audio.HasSound || m_Game.Audio.HasVibration, Is.False);
            m_Game.Audio.HasMusic = true;
            StartAgain();
            Assert.That(m_Game.Audio.HasMusic, Is.False, "still off after the next start");
        }

        [Test]
        public void BackGoesOneStepAtATime()
        {
            m_Shell.ToggleSettings();
            m_Shell.Back();
            Assert.That(m_Shell.Window.IsShown, Is.False);
            Assert.That(m_Shell.IsMenuShown, Is.False);
            m_Shell.Back();
            Assert.That(m_Shell.IsMenuShown, Is.True);
            m_Shell.ToggleSettings();
            m_Shell.Back();
            Assert.That(m_Shell.Window.IsShown, Is.False);
            Assert.That(m_Shell.IsMenuShown, Is.True, "back to where the settings were opened");
        }

        [Test]
        public void LeavingTheLevelSavesIt()
        {
            int cell = FirstCell(CellKind.Channel);
            m_Game.Tap(cell);
            m_Shell.ShowMenu();
            StartAgain();
            Assert.That(m_Game.Session.Board.RotationOf(cell), Is.EqualTo(1));
            Assert.That(m_Shell.IsMenuShown, Is.True);
        }

        [Test]
        public void TurkishIsEverywhereAtOnceAndFits()
        {
            m_Game.Tap(FirstCell(CellKind.Channel));
            m_Shell.ToggleSettings();
            m_Shell.Speak(Language.Turkish);
            foreach (LocalizedText text in m_Game.Canvas.GetComponentsInChildren<LocalizedText>(true))
            {
                var label = text.GetComponent<TMP_Text>();
                Assert.That(label.text, Is.EqualTo(Texts.Get(text.Id)), text.name);
                Vector2 size = label.GetPreferredValues(label.text, Mathf.Infinity, Mathf.Infinity);
                Assert.That(size.x, Is.LessThanOrEqualTo(label.rectTransform.rect.width + 0.5f), $"{label.text} is too wide");
            }
            m_Shell.ShowMenu();
            Assert.That(m_Shell.MenuLevel, Is.EqualTo("BÖLÜM 1"));
            StartAgain();
            Assert.That(Texts.Language, Is.EqualTo(Language.Turkish), "saved");
        }
    }
}
