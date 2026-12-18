using System.IO;
using Game.Core;
using Game.Runtime;
using Game.Runtime.Levels;
using Game.Runtime.Saving;
using Game.Runtime.View;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using Is = NUnit.Framework.Is;

namespace Game.Tests
{
    /// <summary>Plays the real scene without Play Mode; time passes only through Tick.</summary>
    public class GameRootTests
    {
        private Scene m_Scene;
        private GameRoot m_Game;
        private string m_Folder;

        [SetUp]
        public void OpenScene()
        {
            m_Scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/Game.unity");
            foreach (GameObject root in m_Scene.GetRootGameObjects())
            {
                if (root.TryGetComponent(out GameRoot game))
                    m_Game = game;
            }
            Assert.That(m_Game, Is.Not.Null, "the scene has no GameRoot");
            FitCanvasToScreen();
            m_Game.Open(0);
            Assert.That(View.PieceAt(FirstCell(CellKind.Source)).transform.localScale.x, Is.GreaterThan(0.5f), "the board has no size");
        }

        [TearDown]
        public void CloseScene()
        {
            EditorSceneManager.ClosePreviewScene(m_Scene);
            if (m_Folder != null)
                Directory.Delete(m_Folder, true);
            m_Folder = null;
        }

        private BoardView View => m_Game.View;

        // Unity does not size overlay canvases in a preview scene, so give this one the rect it has in the game.
        private void FitCanvasToScreen()
        {
            foreach (GameObject root in m_Scene.GetRootGameObjects())
            {
                if (!root.TryGetComponent(out Canvas canvas))
                    continue;
                Vector2 screen = m_Game.Camera.pixelRect.size;
                float scale = screen.x / root.GetComponent<CanvasScaler>().referenceResolution.x;
                canvas.renderMode = RenderMode.WorldSpace;
                var rect = (RectTransform)root.transform;
                rect.sizeDelta = screen / scale;
                rect.localScale = new Vector3(scale, scale, 1);
                rect.position = screen / 2;
            }
        }

        private int FirstCell(CellKind kind)
        {
            for (int cell = 0; cell < m_Game.Session.Board.Count; cell++)
            {
                if (m_Game.Session.Board[cell].Kind == kind)
                    return cell;
            }
            return -1;
        }

        private Vector2 ScreenPointOf(int cell) =>
            m_Game.Camera.WorldToScreenPoint(View.PieceAt(cell).transform.position);

        private Vector2 MiddleOf(string name)
        {
            foreach (GameObject root in m_Scene.GetRootGameObjects())
            {
                foreach (RectTransform rect in root.GetComponentsInChildren<RectTransform>(true))
                {
                    if (rect.name == name)
                        return rect.TransformPoint(rect.rect.center);
                }
            }
            throw new System.ArgumentException(name);
        }

        private void Solve()
        {
            byte[] taps = m_Game.Level.SolutionTaps;
            for (int cell = 0; cell < taps.Length; cell++)
            {
                for (int tap = 0; tap < taps[cell]; tap++)
                    m_Game.Tap(cell);
            }
            Assert.That(m_Game.Session.IsSolved, Is.True);
        }

        [Test]
        public void FiveQuickTapsAllCount()
        {
            int cell = FirstCell(CellKind.Channel);
            PieceView piece = View.PieceAt(cell);
            float start = piece.TargetAngle;
            for (int i = 0; i < 5; i++)
                m_Game.Tap(cell);
            Assert.That(m_Game.Session.Board.RotationOf(cell), Is.EqualTo(5));
            Assert.That(piece.TargetAngle - start, Is.EqualTo(-300).Within(0.01));
            m_Game.Tick(1);
            float shown = piece.transform.Find("Rotor").localEulerAngles.z;
            Assert.That(Mathf.DeltaAngle(shown, piece.TargetAngle), Is.Zero.Within(0.01));
        }

        [Test]
        public void TouchesAndFramesAllocateNothing([Values] bool isLargeBoard)
        {
            if (isLargeBoard)
                m_Game.Open(m_Game.LevelCount - 1); // the first one has the hint instead
            Vector2 point = ScreenPointOf(FirstCell(CellKind.Source)); // turning the source changes the most energy
            m_Game.TouchAt(point);
            m_Game.Tick(0.016f);
            Assert.That(() =>
            {
                m_Game.TouchAt(point);
                m_Game.Tick(0.016f);
            }, UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void TouchesTurnThePiecesUnderTheFingers()
        {
            int first = FirstCell(CellKind.Channel);
            int second = FirstCell(CellKind.Rune);
            m_Game.TouchAt(ScreenPointOf(first));
            m_Game.TouchAt(ScreenPointOf(second));
            Assert.That(m_Game.Session.Board.RotationOf(first), Is.EqualTo(1));
            Assert.That(m_Game.Session.Board.RotationOf(second), Is.EqualTo(1));
            Assert.That(m_Game.Session.Taps, Is.EqualTo(2));
        }

        [Test]
        public void TouchOnTheHintContinues()
        {
            Solve();
            m_Game.Tick(2);
            m_Game.TouchAt(MiddleOf("Continue Hint"));
            Assert.That(m_Game.LevelIndex, Is.EqualTo(1));
        }

        [Test]
        public void TouchOnTheTopBarDoesNotContinue()
        {
            Solve();
            m_Game.Tick(2);
            m_Game.TouchAt(MiddleOf("Restart"));
            Assert.That(m_Game.LevelIndex, Is.Zero);
        }

        [Test]
        public void TouchesAreIgnoredWhileSwitchedOff()
        {
            m_Game.AcceptsTouches = false;
            m_Game.TouchAt(ScreenPointOf(FirstCell(CellKind.Channel)));
            Assert.That(m_Game.Session.Taps, Is.Zero);
        }

        [Test]
        public void PiecesAreReusedCleanly()
        {
            // from the largest board to a small one, while the win wave still runs
            m_Game.Open(m_Game.LevelCount - 1);
            Solve();
            m_Game.Tick(0.3f);
            m_Game.Open(1);
            int shown = 0;
            float size = 0;
            for (int cell = 0; cell < m_Game.Session.Board.Count; cell++)
            {
                PieceView piece = View.PieceAt(cell);
                if (piece == null)
                    continue;
                shown++;
                size = size == 0 ? piece.transform.localScale.x : size;
                Assert.That(piece.transform.localScale.x, Is.EqualTo(size).Within(0.0001));
                Assert.That(piece.IsPowered, Is.EqualTo(m_Game.Session.Flow.TypeOf(cell, 0) != EnergyType.None));
                m_Game.Tick(0.05f);
            }
            Assert.That(shown, Is.EqualTo(System.Array.FindAll(m_Game.Level.Cells, cell => cell.Kind != CellKind.Empty).Length));
            Assert.That(View.GetComponentsInChildren<PieceView>(false).Length, Is.EqualTo(shown));
        }

        [Test]
        public void TapsOnEmptyCellsAndOutsideDoNothing()
        {
            int empty = FirstCell(CellKind.Empty);
            Assert.That(empty, Is.Not.Negative, "the first level has empty corners");
            m_Game.Tap(empty);
            m_Game.Tap(-1);
            Assert.That(m_Game.Session.Taps, Is.Zero);
        }

        [Test]
        public void TapsDuringTheWinChangeNothing()
        {
            Solve();
            int cell = FirstCell(CellKind.Channel);
            int rotation = m_Game.Session.Board.RotationOf(cell);
            Assert.That(m_Game.CanContinue, Is.False);
            m_Game.Tap(cell);
            m_Game.Continue();
            Assert.That(m_Game.LevelIndex, Is.Zero);
            Assert.That(m_Game.Session.IsSolved, Is.True);
            Assert.That(m_Game.Session.Board.RotationOf(cell), Is.EqualTo(rotation));

            m_Game.Tick(2);
            Assert.That(m_Game.CanContinue, Is.True, "the win takes less than two seconds");
            m_Game.Continue();
            m_Game.Continue();
            Assert.That(m_Game.LevelIndex, Is.EqualTo(1));
            Assert.That(m_Game.Session.IsSolved, Is.False);
        }

        [Test]
        public void EveryPieceIsLitAfterTheWin()
        {
            Solve();
            for (int cell = 0; cell < m_Game.Session.Board.Count; cell++)
            {
                if (View.PieceAt(cell) != null)
                    Assert.That(View.PieceAt(cell).IsPowered, Is.True);
            }
        }

        private static LevelDefinition ColumnLevel(params Cell[] cells)
        {
            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            level.Set(1, cells.Length, cells, new byte[cells.Length]);
            return level;
        }

        [Test]
        public void FixedPieceShakesAndStays()
        {
            Cell locked = Boards.Pipe(9);
            locked.Fixed = true;
            LevelDefinition level = ColumnLevel(Boards.Sun(1), locked, Boards.SunRune(1));
            m_Game.Open(level);
            PieceView piece = View.PieceAt(1);
            Assert.That(piece.IsFixed, Is.True);
            Assert.That(View.PieceAt(0).IsFixed, Is.False);
            float angle = piece.TargetAngle;
            for (int i = 0; i < 10; i++)
            {
                m_Game.Tap(1);
                m_Game.Tick(0.03f);
            }
            Assert.That(piece.transform.localEulerAngles.z, Is.Not.Zero, "it shakes");
            m_Game.Tick(1);
            Assert.That(piece.transform.localRotation, Is.EqualTo(Quaternion.identity));
            Assert.That(piece.TargetAngle, Is.EqualTo(angle));
            Assert.That(m_Game.Session.Taps, Is.Zero);
            Object.DestroyImmediate(level);
        }

        [Test]
        public void HintShowsTheSourceThenTheFirstDarkPiece()
        {
            m_Game.Begin(NewStore());
            int source = FirstCell(CellKind.Source);
            Assert.That(HintedCell(), Is.EqualTo(source), "it can be turned like any piece");
            for (int tap = 0; tap < m_Game.Level.SolutionTaps[source]; tap++)
                m_Game.Tap(source);

            int dark = HintedCell();
            Assert.That(dark, Is.Not.EqualTo(source));
            int taps = m_Game.Level.SolutionTaps[dark];
            Assert.That(taps, Is.GreaterThan(1), "shows that a piece may need more than one tap");
            for (int tap = 0; tap < taps; tap++)
            {
                Assert.That(HintedCell(), Is.EqualTo(dark));
                Assert.That(View.PieceAt(dark).IsPowered, Is.False, "energy must flow in with the last tap");
                m_Game.Tap(dark);
                m_Game.SaveLevel();
                m_Game.Begin(new ProgressStore(m_Folder));
            }
            Assert.That(View.PieceAt(dark).IsPowered, Is.True);
            Assert.That(m_Game.Hint.IsShown, Is.False, "the rest is up to the player");

            m_Game.Restart();
            Assert.That(HintedCell(), Is.EqualTo(source));
            Solve();
            Assert.That(m_Game.Hint.IsShown, Is.False);
            m_Game.Open(1);
            Assert.That(m_Game.Hint.IsShown, Is.False, "only on the first level");
        }

        [Test]
        public void HintWaitsForTheRightTurn()
        {
            int source = FirstCell(CellKind.Source);
            for (int tap = 0; tap <= m_Game.Level.SolutionTaps[source]; tap++)
                m_Game.Tap(source);
            Assert.That(HintedCell(), Is.EqualTo(source), "one tap too many");
            m_Game.Tap(FirstCell(CellKind.Rune));
            Assert.That(HintedCell(), Is.EqualTo(source), "another piece");
        }

        [Test]
        public void OnlyTheRightTurnLightsSomethingInLevel1()
        {
            int source = FirstCell(CellKind.Source);
            for (int tap = 0; tap < Hex.Sides; tap++)
            {
                for (int cell = 0; cell < m_Game.Session.Board.Count; cell++)
                    Assert.That(cell != source && m_Game.Session.Flow.TypeOf(cell, 0) != EnergyType.None, Is.False, $"cell {cell} is lit after {tap} taps on the source");
                m_Game.Tap(source);
            }
        }

        private int HintedCell()
        {
            Assert.That(m_Game.Hint.IsShown, Is.True);
            return View.CellAt(m_Game.Hint.transform.position);
        }

        [Test]
        public void ContinuesWhereThePlayerStopped()
        {
            m_Game.Begin(NewStore());
            Solve(); // no save afterwards: the app may be killed right here
            m_Game.Begin(new ProgressStore(m_Folder));
            Assert.That(m_Game.LevelIndex, Is.EqualTo(1));
            Assert.That(m_Game.Session.Taps, Is.Zero);

            int cell = FirstCell(CellKind.Channel);
            m_Game.Tap(cell);
            m_Game.Tap(cell);
            m_Game.Tick(3);
            m_Game.SaveLevel();
            m_Game.Begin(new ProgressStore(m_Folder));
            Assert.That(m_Game.LevelIndex, Is.EqualTo(1));
            Assert.That(m_Game.Session.Taps, Is.EqualTo(2));
            Assert.That(m_Game.LevelTime, Is.EqualTo(3).Within(0.01));
            float shown = View.PieceAt(cell).TargetAngle;
            m_Game.Restart();
            Assert.That(shown - View.PieceAt(cell).TargetAngle, Is.EqualTo(-120).Within(0.01), "the view shows the saved turns");

            m_Game.ResetProgress();
            Assert.That(m_Game.LevelIndex, Is.Zero);
            Assert.That(new ProgressStore(m_Folder).Load().NextLevel, Is.Zero);
        }

        [Test]
        public void OpensALevelThatIsNotInTheList()
        {
            m_Game.Open(1);
            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            level.name = "Draft";
            level.Set(1, 3, new[] { Boards.Sun(8), Boards.Pipe(36), Boards.SunRune(1) }, new byte[] { 0, 1, 0 });
            m_Game.Open(level);
            Assert.That(m_Game.Level, Is.SameAs(level));
            Assert.That(m_Game.Session.Board.Count, Is.EqualTo(3));
            m_Game.Tap(2);
            m_Game.Restart();
            Assert.That(m_Game.Session.Board.Count, Is.EqualTo(3));
            Assert.That(m_Game.Session.Board.RotationOf(2), Is.Zero);
            m_Game.Tap(1);
            m_Game.Tick(2);
            m_Game.Continue();
            Assert.That(m_Game.LevelIndex, Is.EqualTo(2), "goes on in the list");
            Object.DestroyImmediate(level);
        }

        private ProgressStore NewStore()
        {
            m_Folder = Directory.CreateDirectory(Path.Combine(Application.temporaryCachePath, "GameRootTests")).FullName;
            var store = new ProgressStore(m_Folder);
            store.Delete();
            return store;
        }

        [Test]
        public void LastLevelLeadsToTheEndScreen()
        {
            m_Game.Begin(NewStore());
            Solve();
            m_Game.Open(m_Game.LevelCount - 1);
            m_Game.Tick(75);
            Solve();
            m_Game.Tick(2);
            m_Game.Continue();
            Assert.That(m_Game.End.IsShown, Is.True);
            Assert.That(m_Game.End.PlayAgain.interactable, Is.False, "a second tap on the hint below must not close it");
            m_Game.Tick(1.1f);
            Assert.That(m_Game.End.PlayAgain.interactable, Is.True);
            string table = m_Game.End.Text;
            Assert.That(table, Does.Contain("1:15"));
            Assert.That(table, Does.Contain(m_Game.Session.Taps.ToString()));
            Assert.That(table.Split('–').Length - 1, Is.EqualTo(2 * (m_Game.LevelCount - 2)), "levels without a result");

            int index = m_Game.LevelIndex;
            m_Game.TouchAt(ScreenPointOf(FirstCell(CellKind.Channel)));
            Assert.That(m_Game.LevelIndex, Is.EqualTo(index), "the board behind it does not react");
        }

        [Test]
        public void EndScreenIsBackAtTheNextStart()
        {
            ProgressStore store = NewStore();
            Progress progress = AllSolved();
            progress.Solve(m_Game.LevelCount + 5, "Gone", 1, 1); // an older version had more levels
            store.Save(progress);
            m_Game.Begin(new ProgressStore(m_Folder));
            Assert.That(m_Game.End.IsShown, Is.True);

            m_Game.PlayAgain();
            Assert.That(m_Game.End.IsShown, Is.False);
            Assert.That(m_Game.LevelIndex, Is.Zero);
            m_Game.Begin(new ProgressStore(m_Folder));
            Assert.That(m_Game.End.IsShown, Is.False);
            Assert.That(new ProgressStore(m_Folder).Load().Results.Count, Is.EqualTo(m_Game.LevelCount + 1), "the results stay");
        }

        [Test]
        public void ANewLevelIsNotSkippedAfterAnUpdate()
        {
            ProgressStore store = NewStore();
            Progress progress = AllSolved();
            progress.Results.RemoveAt(1); // this one was not in the list when the player finished
            store.Save(progress);
            m_Game.Begin(new ProgressStore(m_Folder));
            Assert.That(m_Game.End.IsShown, Is.False);
            Assert.That(m_Game.LevelIndex, Is.EqualTo(1));
        }

        private Progress AllSolved()
        {
            var progress = new Progress();
            for (int i = 0; i < m_Game.LevelCount; i++)
            {
                m_Game.Open(i);
                progress.Solve(i, m_Game.Level.name, 1, 1);
            }
            return progress;
        }

        [Test]
        public void DraftsLeaveTheProgressAlone()
        {
            ProgressStore store = NewStore();
            store.Save(AllSolved());
            m_Game.Begin(store);
            LevelDefinition draft = ColumnLevel(Boards.Sun(8), Boards.Pipe(36), Boards.SunRune(1));
            m_Game.Open(draft);
            Assert.That(m_Game.End.IsShown, Is.False, "it would cover the draft");
            m_Game.SaveLevel();
            m_Game.Tap(1);
            Assert.That(m_Game.Session.IsSolved, Is.True);
            m_Game.Open(0); // going on in the list after a draft is still only trying out
            m_Game.Tap(FirstCell(CellKind.Channel));
            m_Game.SaveLevel();
            m_Game.Restart();
            Solve();
            Progress saved = new ProgressStore(m_Folder).Load();
            Assert.That(saved.NextLevel, Is.EqualTo(m_Game.LevelCount));
            Assert.That(saved.Results.Count, Is.EqualTo(m_Game.LevelCount));
            Assert.That(saved.Level, Is.Null.Or.Empty);
            Object.DestroyImmediate(draft);
        }

        [Test]
        public void RestartTurnsThePiecesBack()
        {
            int cell = FirstCell(CellKind.Channel);
            float start = View.PieceAt(cell).TargetAngle;
            m_Game.Tap(cell);
            m_Game.Restart();
            Assert.That(m_Game.Session.Board.RotationOf(cell), Is.Zero);
            Assert.That(Mathf.DeltaAngle(View.PieceAt(cell).TargetAngle, start), Is.Zero.Within(0.01));
        }
    }
}
