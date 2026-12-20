using Game.Runtime.Saving;
using Game.Runtime.View;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>A stone plate over the game with everything that can be switched.</summary>
    public sealed class SettingsWindow : MonoBehaviour
    {
        private const float k_Faint = 0.4f;

        [SerializeField] private Button m_Outside;
        [SerializeField] private Image m_Plate;
        [SerializeField] private Switch m_Sound;
        [SerializeField] private Switch m_Music;
        [SerializeField] private Switch m_Vibration;
        [SerializeField] private Button m_English;
        [SerializeField] private Button m_Turkish;

        private Color m_Light;

        [System.Serializable]
        private struct Switch
        {
            public Button Button;
            public Image Icon;
            public Image Strike;
        }

        /// <summary>Everything around the plate.</summary>
        public Button Outside => m_Outside;
        public Button Sound => m_Sound.Button;
        public Button Music => m_Music.Button;
        public Button Vibration => m_Vibration.Button;
        public Button English => m_English;
        public Button Turkish => m_Turkish;

        public bool IsShown => gameObject.activeSelf;

        public void Show(Settings settings, Palette palette)
        {
            m_Plate.color = palette.Wall;
            m_Light = palette.PoweredLine;
            gameObject.SetActive(true);
            Refresh(settings);
        }

        public void Hide() => gameObject.SetActive(false);

        public void Refresh(Settings settings)
        {
            Refresh(m_Sound, settings.HasSound);
            Refresh(m_Music, settings.HasMusic);
            Refresh(m_Vibration, settings.HasVibration);
            m_English.GetComponent<TMP_Text>().color = Shade(settings.Language == Language.English);
            m_Turkish.GetComponent<TMP_Text>().color = Shade(settings.Language == Language.Turkish);
        }

        private void Refresh(Switch shown, bool isOn)
        {
            shown.Icon.color = Shade(isOn);
            shown.Strike.enabled = !isOn; // never colour alone
        }

        private Color Shade(bool isOn) => isOn ? m_Light : new Color(1, 1, 1, k_Faint);
    }
}
