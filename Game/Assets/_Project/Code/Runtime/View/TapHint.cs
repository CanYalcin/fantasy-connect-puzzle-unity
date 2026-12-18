using UnityEngine;

namespace Game.Runtime.View
{
    /// <summary>A pulsing ring over the piece to tap first. It teaches the only gesture of the game without words.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class TapHint : MonoBehaviour
    {
        private const float k_PulseTime = 1.2f;
        private const float k_StartSize = 0.5f;
        private const float k_EndSize = 1.4f;

        [SerializeField] private SpriteRenderer m_Ring;

        private float m_Side;
        private float m_Clock;

        public bool IsShown => m_Ring.enabled;

        public void Show(Vector2 position, float side)
        {
            transform.position = position;
            m_Side = side;
            m_Clock = 0;
            m_Ring.enabled = true;
            Tick(0);
        }

        public void Hide() => m_Ring.enabled = false;

        public void Tick(float deltaTime)
        {
            if (!IsShown)
                return;
            m_Clock = Mathf.Repeat(m_Clock + deltaTime / k_PulseTime, 1);
            float size = m_Side * Mathf.Lerp(k_StartSize, k_EndSize, m_Clock);
            transform.localScale = new Vector3(size, size, 1);
            Color colour = m_Ring.color;
            colour.a = Mathf.Sin(m_Clock * Mathf.PI);
            m_Ring.color = colour;
        }
    }
}
