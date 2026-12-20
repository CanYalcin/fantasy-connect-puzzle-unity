using System;
using Game.Core;
using UnityEngine;

namespace Game.Runtime.View
{
    /// <summary>The baked sprites. Each shape is drawn once and turned to fit.</summary>
    public sealed class LineArt : ScriptableObject
    {
        [Serializable]
        public struct Shape
        {
            public byte Sides;
            public Sprite Line;
            public Sprite Glow;
        }

        /// <summary>How much of the palette's tile colour is left on average, because the tile has a grey relief.</summary>
        public const float TileShade = 0.72f;

        public Shape[] Shapes;
        public Sprite Wall;
        public Sprite Tile;
        public Sprite Rim;
        public Sprite HintRing;
        public Sprite Rune;
        public Sprite SunMark;
        public Sprite MoonMark;
        public Sprite SunSource;
        public Sprite MoonSource;
        public Sprite MoonShade; // the dark part of it; the rest looks like a crescent
        public Sprite SparkBeam; // the light of one side, towards +x
        public Sprite SparkCore;
        public Sprite SparkRing;

        public Sprite BridgeDeck; // lies under the upper channel

        // The lower channel of a bridge, one step clockwise from the upper one. It disappears under the deck.
        public Sprite BridgeUnder;
        public Sprite BridgeUnderGlow;

        /// <summary>The shape for these sides and the clockwise steps that turn it into place.</summary>
        public Shape Find(byte sides, out int steps)
        {
            foreach (Shape shape in Shapes)
            {
                for (steps = 0; steps < Hex.Sides; steps++)
                {
                    if (Hex.Rotate(shape.Sides, steps) == sides)
                        return shape;
                }
            }
            throw new ArgumentException($"No line art for sides {sides}.", nameof(sides));
        }
    }
}
