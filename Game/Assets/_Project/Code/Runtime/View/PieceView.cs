using Game.Core;
using UnityEngine;

namespace Game.Runtime.View
{
    /// <summary>Draws one piece. <see cref="BoardView"/> ticks it, so it has no Update of its own.</summary>
    public sealed class PieceView : MonoBehaviour
    {
        private const float k_StepAngle = -60;
        private const float k_TurnTime = 0.12f;
        private const float k_FadeTime = 0.1f;
        private const float k_PulseTime = 0.4f;
        private const float k_PulseSize = 0.1f;
        private const float k_ShakeTime = 0.3f;
        private const float k_ShakeAngle = 8;
        private const float k_ShakeSwings = 3;
        private const float k_FlickerStrength = 0.45f;

        [SerializeField] private SpriteRenderer m_Tile;
        [SerializeField] private SpriteRenderer m_Rim;
        [SerializeField] private Transform m_Rotor;
        [SerializeField] private SpriteRenderer m_Deck;
        [SerializeField] private Channel m_First;
        [SerializeField] private Channel m_Second;
        [SerializeField] private SpriteRenderer m_Symbol;
        [SerializeField] private SpriteRenderer m_Mark;

        private Palette m_Palette;
        private CellKind m_Kind;
        private EnergyType m_Needs;
        private float m_Side;
        private float m_FromAngle;
        private float m_Angle;
        private float m_TurnClock;
        private float m_PulseClock;
        private float m_ShakeClock;
        private float m_FlickerClock;

        [System.Serializable]
        private sealed class Channel
        {
            public SpriteRenderer Glow;
            public SpriteRenderer Line;

            [System.NonSerialized] public EnergyType Type;
            [System.NonSerialized] public float Power;
            [System.NonSerialized] public float Delay;
        }

        /// <summary>Where the piece is turning to, in degrees. It keeps counting, so a piece never turns back.</summary>
        public float TargetAngle { get; private set; }

        public bool IsPowered => m_First.Type != EnergyType.None || m_Second.Type != EnergyType.None;

        /// <summary>A rune lights up only with its own energy.</summary>
        public bool IsRuneLit => m_Kind == CellKind.Rune && m_First.Type == m_Needs;

        /// <summary>A fixed piece has a rim, so that it looks different before anyone taps it.</summary>
        public bool IsFixed => m_Rim.enabled;

        private bool IsFlickering => m_Kind == CellKind.Rune && m_First.Type != EnergyType.None && m_First.Type != m_Needs;

        /// <summary>The energy in a channel; only bridges have a second one.</summary>
        public EnergyType TypeOf(int channel) => ChannelAt(channel).Type;

        public void Show(Cell cell, int rotation, EnergyType first, EnergyType second, LineArt art, Palette palette, float side)
        {
            m_Palette = palette;
            m_Kind = cell.Kind;
            m_Needs = cell.Type;
            m_Side = side;
            m_Tile.sprite = art.Tile;
            m_Rim.sprite = art.Rim;
            m_Rim.color = palette.Rim;
            m_Rim.enabled = cell.Fixed;
            bool isMoon = cell.Type == EnergyType.Moon;
            m_Symbol.sprite = cell.Kind == CellKind.Rune ? art.Rune : cell.Kind != CellKind.Source ? null : isMoon ? art.MoonSource : art.SunSource;
            m_Mark.sprite = cell.Kind == CellKind.Rune ? (isMoon ? art.MoonMark : art.SunMark) : cell.Kind == CellKind.Source && isMoon ? art.MoonShade : null;

            int steps = ShowLines(cell, art);
            TargetAngle = m_FromAngle = m_Angle = k_StepAngle * (steps + rotation);
            m_TurnClock = k_TurnTime;
            m_PulseClock = k_PulseTime;
            m_ShakeClock = k_ShakeTime;
            m_FlickerClock = 0;
            transform.localRotation = Quaternion.identity;
            m_First.Type = first;
            m_First.Power = first == EnergyType.None ? 0 : 1;
            m_Second.Type = second;
            m_Second.Power = second == EnergyType.None ? 0 : 1;
            transform.localScale = new Vector3(side, side, 1);
            m_Rotor.localRotation = Quaternion.Euler(0, 0, m_Angle);
            ApplyColours();
        }

        /// <summary>Returns the steps that turn the drawing into place.</summary>
        private int ShowLines(Cell cell, LineArt art)
        {
            bool isBridge = cell.Kind == CellKind.Bridge;
            m_Second.Line.enabled = isBridge;
            m_Deck.enabled = isBridge;
            m_Deck.sprite = art.BridgeDeck;
            m_Deck.color = m_Palette.Deck;
            if (!isBridge)
            {
                SetSprites(m_First, art.Find(cell.Sides, out int steps));
                return steps;
            }
            bool isFirstAbove = Hex.Rotate(cell.Sides, 1) == cell.SecondSides;
            SetSprites(isFirstAbove ? m_First : m_Second, art.Find(isFirstAbove ? cell.Sides : cell.SecondSides, out int bridgeSteps));
            SetSprites(isFirstAbove ? m_Second : m_First, new LineArt.Shape { Line = art.BridgeUnder, Glow = art.BridgeUnderGlow });
            return bridgeSteps;
        }

        private static void SetSprites(Channel channel, LineArt.Shape shape)
        {
            channel.Line.sprite = shape.Line;
            channel.Glow.sprite = shape.Glow;
        }

        public void Turn()
        {
            TargetAngle += k_StepAngle;
            m_FromAngle = m_Angle;
            m_TurnClock = 0;
        }

        /// <summary>Says no: the piece cannot be turned.</summary>
        public void Shake() => m_ShakeClock = 0;

        /// <summary>New energy fades in after the delay. Lost energy is gone and changed energy is there at once.</summary>
        public void SetEnergy(int channel, EnergyType type, float delay)
        {
            Channel changed = ChannelAt(channel);
            if (type == changed.Type)
                return;
            if (changed.Type == EnergyType.None)
                changed.Delay = delay;
            else if (type == EnergyType.None)
                changed.Power = 0;
            changed.Type = type;
            ApplyColours();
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
            bool isFading = FadeIn(m_First, deltaTime) | FadeIn(m_Second, deltaTime);
            if (IsFlickering)
                m_FlickerClock += deltaTime;
            if (isFading || IsFlickering)
                ApplyColours();
            if (m_ShakeClock < k_ShakeTime)
            {
                m_ShakeClock += deltaTime;
                float progress = Mathf.Clamp01(m_ShakeClock / k_ShakeTime);
                float angle = k_ShakeAngle * (1 - progress) * Mathf.Sin(progress * k_ShakeSwings * 2 * Mathf.PI);
                transform.localRotation = Quaternion.Euler(0, 0, angle);
            }
            if (m_PulseClock < k_PulseTime)
            {
                m_PulseClock += deltaTime;
                float bounce = Mathf.Sin(Mathf.Clamp01(m_PulseClock / k_PulseTime) * Mathf.PI);
                float size = m_Side * (1 + k_PulseSize * bounce);
                transform.localScale = new Vector3(size, size, 1);
            }
        }

        private Channel ChannelAt(int channel) => channel == 0 ? m_First : m_Second;

        private static bool FadeIn(Channel channel, float deltaTime)
        {
            if (channel.Type == EnergyType.None || channel.Power >= 1)
                return false;
            channel.Delay -= deltaTime;
            if (channel.Delay > 0)
                return false;
            channel.Power = Mathf.Min(1, channel.Power + deltaTime / k_FadeTime);
            return true;
        }

        private void ApplyColours()
        {
            ApplyColours(m_First);
            ApplyColours(m_Second);
            Color first = Color.Lerp(m_Palette.Tile, m_Palette.TileOf(m_First.Type), m_First.Power);
            Color second = Color.Lerp(m_Palette.Tile, m_Palette.TileOf(m_Second.Type), m_Second.Power);
            float both = m_First.Power + m_Second.Power;
            m_Tile.color = both <= 0 ? first : Color.Lerp(first, second, m_Second.Power / both);

            bool isDark = m_Kind == CellKind.Rune && !IsRuneLit;
            float power = !isDark ? m_First.Power : IsFlickering ? m_First.Power * Flicker(m_FlickerClock) : 0;
            m_Symbol.color = Color.Lerp(m_Palette.DimLine, m_Palette.LineOf(m_First.Type), power);
            m_Mark.color = Color.Lerp(m_Palette.DimMark, m_Palette.MarkOf(m_First.Type), isDark ? 0 : m_First.Power);
        }

        private void ApplyColours(Channel channel)
        {
            channel.Line.color = Color.Lerp(m_Palette.DimLine, m_Palette.LineOf(channel.Type), channel.Power);
            Color glow = m_Palette.GlowOf(channel.Type);
            glow.a = channel.Power;
            channel.Glow.color = glow;
            channel.Glow.enabled = channel.Power > 0;
        }

        // Uneven on purpose, like a lamp with a loose contact
        private static float Flicker(float time) => k_FlickerStrength * Mathf.Max(0, Mathf.Sin(time * 23) * Mathf.Sin(time * 7));
    }
}
