using Game.Core;
using Game.Runtime.View;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    public class LineArtTests
    {
        [Test]
        public void EveryAllowedShapeHasASprite()
        {
            var art = AssetDatabase.LoadAssetAtPath<LineArt>("Assets/_Project/Art/LineArt.asset");
            Assert.That(art, Is.Not.Null, "LineArt.asset is missing");
            foreach (byte shape in PieceShapes.All)
            {
                for (int turn = 0; turn < Hex.Sides; turn++)
                {
                    byte sides = Hex.Rotate(shape, turn);
                    LineArt.Shape found = art.Find(sides, out int steps);
                    Assert.That(Hex.Rotate(found.Sides, steps), Is.EqualTo(sides));
                    Assert.That(found.Line, Is.Not.Null);
                    Assert.That(found.Glow, Is.Not.Null);
                }
            }
            Assert.That(art.Tile && art.Rim && art.Rune && art.SunMark && art.MoonMark && art.SunSource && art.MoonSource && art.MoonShade && art.SparkBeam && art.SparkCore && art.SparkRing && art.BridgeDeck && art.BridgeUnder && art.BridgeUnderGlow && art.Wall, Is.True, "a symbol is missing");
        }
    }
}
