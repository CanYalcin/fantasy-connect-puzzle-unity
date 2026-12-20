using UnityEngine;

namespace Game.Runtime.View
{
    /// <summary>Two beams of energy meet: soft light from both sides, a white core and rings that spread from it.</summary>
    public sealed class SparkView : MonoBehaviour
    {
        private const float k_RingTime = 1.3f;
        private const float k_RingStart = 0.25f;
        private const float k_RingEnd = 1.15f;
        private const float k_RingLight = 0.55f;

        [SerializeField] private SpriteRenderer m_Sun;
        [SerializeField] private SpriteRenderer m_Moon;
        [SerializeField] private SpriteRenderer m_Core;
        [SerializeField] private SpriteRenderer m_Ring;

        private float m_Side;
        private float m_Clock;

        public void Dress(LineArt art, Palette palette)
        {
            m_Sun.sprite = m_Moon.sprite = art.SparkBeam;
            m_Core.sprite = art.SparkCore;
            m_Ring.sprite = art.SparkRing;
            m_Sun.color = palette.SunGlow;
            m_Moon.color = palette.MoonGlow;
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

        /// <summary>The two lights push each other slowly back and forth.</summary>
        public void Tick(float deltaTime)
        {
            m_Clock += deltaTime;
            float push = 0.12f * Mathf.Sin(m_Clock * 3.1f) + 0.05f * Mathf.Sin(m_Clock * 7.3f);
            m_Sun.transform.localScale = Vector3.one * (m_Side * (1 + push));
            m_Moon.transform.localScale = Vector3.one * (m_Side * (1 - push));
            m_Core.transform.localScale = Vector3.one * (m_Side * (1 + 0.08f * Mathf.Sin(m_Clock * 9)));
            float spread = Mathf.Repeat(m_Clock / k_RingTime, 1);
            m_Ring.transform.localScale = Vector3.one * (m_Side * Mathf.Lerp(k_RingStart, k_RingEnd, spread));
            m_Ring.color = new Color(1, 1, 1, k_RingLight * (1 - spread) * (1 - spread));
        }
    }
}
