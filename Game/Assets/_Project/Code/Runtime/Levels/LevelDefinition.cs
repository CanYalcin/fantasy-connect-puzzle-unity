using Game.Core;
using UnityEngine;

namespace Game.Runtime.Levels
{
    /// <summary>One authored level in its starting orientation.</summary>
    [CreateAssetMenu(menuName = "Game/Level")]
    public sealed class LevelDefinition : ScriptableObject
    {
        [SerializeField] private int m_Columns = 5;
        [SerializeField] private int m_Rows = 7;
        [SerializeField] private Cell[] m_Cells;

        [Tooltip("Taps that bring each cell from its start to the solution.")]
        [SerializeField] private byte[] m_SolutionTaps;

        public int Columns => m_Columns;
        public int Rows => m_Rows;
        public Cell[] Cells => m_Cells;
        public byte[] SolutionTaps => m_SolutionTaps;

        /// <summary>Changes whenever the pieces do, so that an old save is not put on a changed level.</summary>
        public int Stamp
        {
            get
            {
                var hash = 17;
                unchecked
                {
                    hash = hash * 31 + m_Columns;
                    foreach (Cell cell in m_Cells)
                        hash = hash * 31 + ((int)cell.Kind | cell.Sides << 4 | cell.SecondSides << 10 | (int)cell.Type << 16 | (cell.Fixed ? 1 << 20 : 0));
                }
                return hash;
            }
        }

        public Board CreateBoard() => new Board(m_Columns, m_Rows, m_Cells);

#if UNITY_EDITOR
        /// <summary>Replaces the content; for the level tools.</summary>
        public void Set(int columns, int rows, Cell[] cells, byte[] solutionTaps)
        {
            m_Columns = columns;
            m_Rows = rows;
            m_Cells = cells;
            m_SolutionTaps = solutionTaps;
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}
