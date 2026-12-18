using System;
using System.Linq;
using Game.Core;
using Game.Runtime.Levels;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Editor
{
    /// <summary>
    /// A working copy of a level. Edits and undo touch only the copy; the level itself changes when it is saved.
    /// </summary>
    [Serializable]
    public sealed class LevelDraft : IDisposable
    {
        [SerializeField] private LevelDefinition m_Copy;
        [SerializeField] private LevelDefinition m_Source;
        [SerializeField] private Cell[] m_LastSaved;

        /// <summary>The copy itself, for playing it. Null while nothing is open.</summary>
        public LevelDefinition Level => m_Copy;

        /// <summary>The level that saving overwrites; null for one that was just found.</summary>
        public LevelDefinition Source => m_Source;

        public bool IsEmpty => m_Copy == null || m_Copy.Cells == null;

        /// <summary>Compared, not remembered, so that undo and redo are always right.</summary>
        public bool IsEdited => !IsEmpty && m_LastSaved != null && !m_Copy.Cells.SequenceEqual(m_LastSaved);

        public Cell[] CopyCells() => (Cell[])m_Copy.Cells.Clone();

        public void Open(LevelDefinition level)
        {
            Open(level.Columns, level.Rows, level.Cells, level.SolutionTaps, level.name);
            m_Source = level;
        }

        public void Open(int columns, int rows, Cell[] cells, byte[] solutionTaps, string title)
        {
            if (m_Copy == null)
            {
                m_Copy = ScriptableObject.CreateInstance<LevelDefinition>();
                m_Copy.hideFlags = HideFlags.HideAndDontSave;
            }
            Undo.ClearUndo(m_Copy); // undo must not mix two levels
            m_Source = null;
            m_Copy.name = title;
            m_Copy.Set(columns, rows, (Cell[])cells.Clone(), (byte[])solutionTaps.Clone());
            m_LastSaved = CopyCells();
        }

        public void Edit(Cell[] cells)
        {
            Undo.RecordObject(m_Copy, "Edit level");
            m_Copy.Set(m_Copy.Columns, m_Copy.Rows, cells, new byte[cells.Length]);
        }

        public void SetSolution(int[] taps) =>
            m_Copy.Set(m_Copy.Columns, m_Copy.Rows, m_Copy.Cells, Array.ConvertAll(taps, count => (byte)count));

        /// <summary>Writes the copy into its source. On purpose without undo: Git keeps the old version.</summary>
        public void Save()
        {
            m_Source.Set(m_Copy.Columns, m_Copy.Rows, CopyCells(), (byte[])m_Copy.SolutionTaps.Clone());
            AssetDatabase.SaveAssetIfDirty(m_Source);
            m_LastSaved = CopyCells();
        }

        public void SaveAs(LevelDefinition level)
        {
            m_Source = level;
            m_Copy.name = level.name;
            Save();
        }

        public void Dispose()
        {
            if (m_Copy != null)
                Object.DestroyImmediate(m_Copy);
        }
    }
}
