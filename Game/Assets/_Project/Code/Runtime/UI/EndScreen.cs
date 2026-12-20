using System.Collections.Generic;
using System.Text;
using Game.Core;
using Game.Runtime.Levels;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>Time and taps for every level on one page, so that a tester can share a screenshot.</summary>
    public sealed class EndScreen : MonoBehaviour
    {
        private const string k_Row = "{0}<pos=34%>{1}<pos=67%>{2}\n";
        private const string k_NoResult = "–";
        private const float k_ButtonDelay = 1; // "Tap to continue" was in the same place: a second tap must not land here

        [SerializeField] private TMP_Text m_LeftColumn;
        [SerializeField] private TMP_Text m_RightColumn;
        [SerializeField] private Button m_PlayAgain;

        private float m_Wait;

        public Button PlayAgain => m_PlayAgain;

        public bool IsShown => gameObject.activeSelf;

        /// <summary>Everything in the table, for tests.</summary>
        public string Text => m_LeftColumn.text + m_RightColumn.text;

        public void Show(IReadOnlyList<LevelDefinition> levels, List<LevelResult> results)
        {
            int half = (levels.Count + 1) / 2;
            m_LeftColumn.text = Table(levels, results, 0, half);
            m_RightColumn.text = Table(levels, results, half, levels.Count);
            m_Wait = k_ButtonDelay;
            m_PlayAgain.interactable = false;
            gameObject.SetActive(true);
        }

        public void Tick(float deltaTime)
        {
            m_Wait -= deltaTime;
            if (IsShown && m_Wait <= 0)
                m_PlayAgain.interactable = true;
        }

        public void Hide() => gameObject.SetActive(false);

        private static string Table(IReadOnlyList<LevelDefinition> levels, List<LevelResult> results, int from, int to)
        {
            var text = new StringBuilder();
            if (from < to)
                text.AppendFormat(k_Row, Texts.Get(TextId.Level), Texts.Get(TextId.Time), Texts.Get(TextId.Taps));
            for (int i = from; i < to; i++)
            {
                LevelResult result = results.Find(other => other.Level == levels[i].name);
                int seconds = result == null ? 0 : Mathf.FloorToInt(result.Seconds);
                string time = result == null ? k_NoResult : $"{seconds / 60}:{seconds % 60:00}";
                string taps = result == null ? k_NoResult : result.Taps.ToString();
                text.AppendFormat(k_Row, i + 1, time, taps);
            }
            return text.ToString();
        }
    }
}
