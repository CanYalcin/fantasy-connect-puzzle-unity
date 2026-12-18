using Game.Core;
using UnityEngine;

namespace Game.Runtime.View
{
    /// <summary>Draws one piece. <see cref="BoardView"/> ticks it, so it has no Update of its own.</summary>
    // shortcut: one channel and the sun's colour only; bridges, the moon, sparks and fixed rims come with the levels that use them
    public sealed class PieceView : MonoBehaviour
    {
        private const float k_StepAngle = -60;
        private const float k_TurnTime = 0.12f;
        private const float k_FadeTime = 0.1f;
        private const float k_PulseTime = 0.4f;
        private const float k_PulseSize = 0.1f;

        [SerializeField] private SpriteRenderer m_Tile;
        [SerializeField] private Transform m_Rotor;
        [SerializeField] private SpriteRenderer m_Glow;
        [SerializeField] private SpriteRenderer m_Line;
        [SerializeField] private SpriteRenderer m_Symbol;
        [SerializeField] private SpriteRenderer m_Mark;

        private Palette m_Palette;
        private float m_Side;
        private float m_FromAngle;
        private float m_Angle;
        private float m_TurnClock;
        private float m_Power;
        private float m_PowerDelay;
        private float m_PulseClock;

        /// <summary>Where the piece is turning to, in degrees. It keeps counting, so a piece never turns back.</summary>
        public float TargetAngle { get; private set; }

        public bool IsPowered { get; private set; }

        public void Show(Cell cell, int rotation, bool powered, LineArt art, Palette palette, float side)
        {
            m_Palette = palette;
            m_Side = side;
            LineArt.Shape shape = art.Find(cell.Sides, out int steps);
            m_Tile.sprite = art.Tile;
            m_Line.sprite = shape.Line;
            m_Glow.sprite = shape.Glow;
            m_Symbol.sprite = cell.Kind == CellKind.Source ? art.Source : cell.Kind == CellKind.Rune ? art.Rune : null;
            m_Mark.sprite = cell.Kind == CellKind.Rune ? art.RuneMark : null;

            TargetAngle = m_FromAngle = m_Angle = k_StepAngle * (steps + rotation);
            m_TurnClock = k_TurnTime;
            m_PulseClock = k_PulseTime;
            IsPowered = powered;
            m_Power = powered ? 1 : 0;
            m_PowerDelay = 0;
            transform.localScale = new Vector3(side, side, 1);
            m_Rotor.localRotation = Quaternion.Euler(0, 0, m_Angle);
            ApplyColours();
        }

        public void Turn()
        {
            TargetAngle += k_StepAngle;
            m_FromAngle = m_Angle;
            m_TurnClock = 0;
        }

        /// <summary>New energy fades in after the delay; lost energy is gone at once.</summary>
        public void SetPower(bool powered, float delay)
        {
            if (powered == IsPowered)
                return;
            IsPowered = powered;
            m_PowerDelay = delay;
            if (!powered)
            {
                m_Power = 0;
                ApplyColours();
            }
        }

        /// <summary>A short bounce after the delay, for the win wave.</summary>
        public void Pulse(float delay) => m_PulseClock = -delay;

        public void Tick(float deltaTime)
        {
            if (m_TurnClock < k_TurnTime)
            {
                m_TurnClock += deltaTime;
                float left = 1 - Mathf.Clamp01(m_TurnClock / k_TurnTime);
                m_Angle = Mathf.Lerp(m_FromAngle, TargetAngle, 1 - left * left);
                m_Rotor.localRotation = Quaternion.Euler(0, 0, m_Angle);
            }
            if (IsPowered && m_Power < 1)
            {
                m_PowerDelay -= deltaTime;
                if (m_PowerDelay <= 0)
                {
                    m_Power = Mathf.Min(1, m_Power + deltaTime / k_FadeTime);
                    ApplyColours();
                }
            }
            if (m_PulseClock < k_PulseTime)
            {
                m_PulseClock += deltaTime;
                float bounce = Mathf.Sin(Mathf.Clamp01(m_PulseClock / k_PulseTime) * Mathf.PI);
                float size = m_Side * (1 + k_PulseSize * bounce);
                transform.localScale = new Vector3(size, size, 1);
            }
        }

        private void ApplyColours()
        {
            Color line = Color.Lerp(m_Palette.DimLine, m_Palette.PoweredLine, m_Power);
            m_Tile.color = Color.Lerp(m_Palette.Tile, m_Palette.PoweredTile, m_Power);
            m_Line.color = line;
            m_Symbol.color = line;
            m_Mark.color = Color.Lerp(m_Palette.DimMark, m_Palette.PoweredMark, m_Power);
            Color glow = m_Palette.PoweredLine;
            glow.a = m_Power;
            m_Glow.color = glow;
            m_Glow.enabled = m_Power > 0;
        }
    }
}
