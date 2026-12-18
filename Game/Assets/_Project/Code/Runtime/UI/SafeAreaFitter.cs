using UnityEngine;

namespace Game.Runtime.UI
{
    /// <summary>Keeps this rect inside <see cref="Screen.safeArea"/>. Place it directly under an overlay canvas.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private Rect m_Applied;
        private Vector2 m_AppliedScreen;

        private void Awake() => Apply();

        private void Update()
        {
            if (Screen.safeArea != m_Applied || m_AppliedScreen.x != Screen.width || m_AppliedScreen.y != Screen.height)
                Apply();
        }

        private void Apply()
        {
            var screen = new Vector2(Screen.width, Screen.height);
            if (screen.x <= 0 || screen.y <= 0)
                return;
            m_Applied = Screen.safeArea;
            m_AppliedScreen = screen;
            var rect = (RectTransform)transform;
            rect.anchorMin = m_Applied.min / screen;
            rect.anchorMax = m_Applied.max / screen;
        }
    }
}
