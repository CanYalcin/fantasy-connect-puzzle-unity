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

        public Shape[] Shapes;
        public Sprite Tile;
        public Sprite Rim;
        public Sprite HintRing;
        public Sprite Rune;
        public Sprite RuneMark;
        public Sprite Source;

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
