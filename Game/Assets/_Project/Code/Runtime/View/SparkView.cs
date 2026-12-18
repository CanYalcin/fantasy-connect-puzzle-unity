using UnityEngine;

namespace Game.Runtime.View
{
    /// <summary>Two beams of energy clash: a white core, and on each side a burst in the colour that comes from there.</summary>
    public sealed class SparkView : MonoBehaviour
    {
        private const float k_JumpsPerSecond = 16;

        [SerializeField] private SpriteRenderer m_Sun;
        [SerializeField] private SpriteRenderer m_Moon;
        [SerializeField] private SpriteRenderer m_Core;

        private float m_Side;
        private float m_Clock;

        public void Dress(LineArt art, Palette palette)
        {
            m_Sun.sprite = m_Moon.sprite = art.SparkBurst;
            m_Core.sprite = art.SparkCore;
            m_Sun.color = palette.SunBurst;
            m_Moon.color = palette.MoonBurst;
        }

        /// <summary>The directions lead to the pieces from which the two energies come.</summary>
        public void Show(Vector3 position, Vector3 toSun, Vector3 toMoon, float side)
        {
            gameObject.SetActive(true);
            transform.position = position;
            m_Sun.transform.right = toSun;
            m_Moon.transform.right = toMoon;
            m_Side = side;
            Tick(0);
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>The bursts push each other back and forth and change their shape several times a second.</summary>
        public void Tick(float deltaTime)
        {
            m_Clock += deltaTime;
            int jump = Mathf.FloorToInt(m_Clock * k_JumpsPerSecond);
            m_Sun.flipY = jump % 2 == 0;
            m_Moon.flipY = jump % 3 == 0;
            float push = 0.14f * Mathf.Sin(m_Clock * 11);
            float shiver = 0.06f * Mathf.Sin(jump * 2.4f);
            m_Sun.transform.localScale = Vector3.one * (m_Side * (0.9f + push + shiver));
            m_Moon.transform.localScale = Vector3.one * (m_Side * (0.9f - push + shiver));
            m_Core.transform.localScale = Vector3.one * (m_Side * (0.9f + 0.1f * Mathf.Sin(m_Clock * 27)));
            m_Core.transform.localRotation = Quaternion.Euler(0, 0, jump * 47 % 360);
        }
    }
}
