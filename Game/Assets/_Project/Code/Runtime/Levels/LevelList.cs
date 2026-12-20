using System;
using Game.Runtime.View;
using UnityEngine;

namespace Game.Runtime.Levels
{
    /// <summary>The levels in playing order.</summary>
    [CreateAssetMenu(menuName = "Game/Level List")]
    public sealed class LevelList : ScriptableObject
    {
        [SerializeField] private LevelDefinition[] m_Levels;

        [Tooltip("In order; the last one goes on to the end.")]
        [SerializeField] private Stone[] m_Stones;

        [Serializable]
        private struct Stone
        {
            public Palette Palette;
            public AudioClip Music;

            [Tooltip("Evens out how loud the pieces were recorded.")]
            public float Loudness;

            public int FirstLevel;
        }

        public LevelDefinition[] Levels => m_Levels;

        /// <summary>The colours of the level at this place in the list, counted from 0.</summary>
        public Palette PaletteOf(int index) => StoneOf(index).Palette;

        public (AudioClip Clip, float Loudness) MusicOf(int index) => (StoneOf(index).Music, StoneOf(index).Loudness);

        private Stone StoneOf(int index) => Array.FindLast(m_Stones, stone => stone.FirstLevel <= index + 1);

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
