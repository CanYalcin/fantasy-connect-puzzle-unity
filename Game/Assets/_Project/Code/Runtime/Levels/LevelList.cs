using UnityEngine;

namespace Game.Runtime.Levels
{
    /// <summary>The levels in playing order.</summary>
    [CreateAssetMenu(menuName = "Game/Level List")]
    public sealed class LevelList : ScriptableObject
    {
        [SerializeField] private LevelDefinition[] m_Levels;

        public LevelDefinition[] Levels => m_Levels;

#if UNITY_EDITOR
        /// <summary>Replaces the order; for the level tools.</summary>
        public void Set(LevelDefinition[] levels)
        {
            m_Levels = levels;
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}
