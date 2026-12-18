using System.IO;
using Game.Core;
using Game.Runtime;
using Game.Runtime.Levels;
using Game.Runtime.View;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Tests
{
    /// <summary>Plays the real scene without Play Mode; time passes only through Tick.</summary>
    public abstract class GameSceneTests
    {
        private Scene m_Scene;
        protected GameRoot m_Game;
        protected string m_Folder;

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

        protected BoardView View => m_Game.View;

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

        protected int FirstCell(CellKind kind)
        {
            for (int cell = 0; cell < m_Game.Session.Board.Count; cell++)
            {
                if (m_Game.Session.Board[cell].Kind == kind)
                    return cell;
            }
            return -1;
        }

        protected Vector2 ScreenPointOf(int cell) =>
            m_Game.Camera.WorldToScreenPoint(View.PieceAt(cell).transform.position);

        protected Vector2 MiddleOf(string name)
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

        protected void Solve()
        {
            byte[] taps = m_Game.Level.SolutionTaps;
            for (int cell = 0; cell < taps.Length; cell++)
            {
                for (int tap = 0; tap < taps[cell]; tap++)
                    m_Game.Tap(cell);
            }
            Assert.That(m_Game.Session.IsSolved, Is.True);
        }

        protected static LevelDefinition ColumnLevel(params Cell[] cells) => NewLevel(1, cells);

        protected static LevelDefinition NewLevel(int columns, Cell[] cells)
        {
            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            level.Set(columns, cells.Length / columns, cells, new byte[cells.Length]);
            return level;
        }
    }
}
