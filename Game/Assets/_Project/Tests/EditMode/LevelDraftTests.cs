using System.Linq;
using Game.Core;
using Game.Editor;
using Game.Runtime.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The draft must never lose work or change a level on its own.</summary>
    public class LevelDraftTests
    {
        private LevelDefinition m_Level;
        private LevelDraft m_Draft;

        [SetUp]
        public void OpenALevel()
        {
            m_Level = ScriptableObject.CreateInstance<LevelDefinition>();
            m_Level.name = "Original";
            m_Level.Set(1, 3, new[] { Boards.Sun(8), Boards.Pipe(36), Boards.SunRune(1) }, new byte[] { 0, 1, 0 });
            m_Draft = new LevelDraft();
            m_Draft.Open(m_Level);
            Undo.IncrementCurrentGroup();
        }

        [TearDown]
        public void CleanUp()
        {
            m_Draft.Dispose();
            Object.DestroyImmediate(m_Level);
        }

        private void TurnMiddlePiece()
        {
            Cell[] cells = m_Draft.CopyCells();
            cells[1].Sides = Hex.Rotate(cells[1].Sides, 1);
            m_Draft.Edit(cells);
            Undo.IncrementCurrentGroup();
        }

        [Test]
        public void EditingLeavesTheLevelAlone()
        {
            Assert.That(m_Draft.IsEdited, Is.False);
            TurnMiddlePiece();
            Assert.That(m_Draft.IsEdited, Is.True);
            Assert.That(m_Level.Cells[1].Sides, Is.EqualTo(36));
        }

        [Test]
        public void UndoBringsTheDraftBack()
        {
            TurnMiddlePiece();
            Undo.PerformUndo();
            Assert.That(m_Draft.IsEdited, Is.False);
            Undo.PerformRedo();
            Assert.That(m_Draft.IsEdited, Is.True);
        }

        [Test]
        public void UndoAfterSavingChangesOnlyTheDraft()
        {
            TurnMiddlePiece();
            m_Draft.Save();
            Assert.That(m_Draft.IsEdited, Is.False);
            Assert.That(m_Level.Cells[1].Sides, Is.EqualTo(9));
            Undo.PerformUndo();
            Assert.That(m_Level.Cells[1].Sides, Is.EqualTo(9), "the saved level stays");
            Assert.That(m_Draft.IsEdited, Is.True);
        }

        [Test]
        public void ANewLevelHasNothingToOverwrite()
        {
            m_Draft.Open(1, 3, m_Level.Cells.ToArray(), new byte[3], "Found");
            Assert.That(m_Draft.Source, Is.Null);
            Assert.That(m_Draft.IsEdited, Is.False);
            TurnMiddlePiece();
            Assert.That(m_Level.Cells[1].Sides, Is.EqualTo(36));
            var saved = ScriptableObject.CreateInstance<LevelDefinition>();
            saved.name = "Saved";
            m_Draft.SaveAs(saved);
            Assert.That(m_Draft.Source, Is.SameAs(saved));
            Assert.That(saved.Cells[1].Sides, Is.EqualTo(9));
            Assert.That(m_Draft.IsEdited, Is.False);
            Object.DestroyImmediate(saved);
        }

        [Test]
        public void WithoutALevelNothingIsEdited()
        {
            var empty = new LevelDraft();
            Assert.That(empty.IsEmpty, Is.True);
            Assert.That(empty.IsEdited, Is.False);
            empty.Dispose();
        }
    }
}
