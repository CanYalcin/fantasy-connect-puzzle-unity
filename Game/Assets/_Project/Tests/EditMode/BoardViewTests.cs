using System.Linq;
using Game.Core;
using Game.Runtime.Levels;
using Game.Runtime.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using static Game.Tests.Boards;
using Is = NUnit.Framework.Is;

namespace Game.Tests
{
    /// <summary>Two energies, short circuits and bridges on the screen.</summary>
    public class BoardViewTests : GameSceneTests
    {
        private const int k_Bridge = 4;

        private LevelDefinition m_Level;

        [TearDown]
        public void DestroyLevel() => Object.DestroyImmediate(m_Level);

        private void Open(int columns, params Cell[] cells)
        {
            m_Level = NewLevel(columns, cells);
            m_Game.Open(m_Level);
        }

        // Sun runs down the middle column, moon from upper right to lower left.
        private void OpenBridge(byte first = 9, byte second = 18)
        {
            var cells = new Cell[9];
            cells[3] = Sun(8);
            cells[5] = SunRune(1);
            cells[7] = Moon(16);
            cells[2] = MoonRune(2);
            cells[k_Bridge] = Bridge(first, second);
            Open(3, cells);
        }

        private static SpriteRenderer Part(Component piece, string name) =>
            piece.GetComponentsInChildren<SpriteRenderer>(true).Single(renderer => renderer.name == name);

        [Test]
        public void TheStoneFollowsTheLevels()
        {
            Palette first = View.Palette;
            m_Game.Open(5);
            Assert.That(View.Palette, Is.Not.SameAs(first));
            Assert.That(m_Game.Camera.backgroundColor, Is.EqualTo(View.Palette.Background));
            Assert.That(Part(View, "Wall").color, Is.EqualTo(View.Palette.Wall));
            int source = FirstCell(CellKind.Source);
            Assert.That(Part(View.PieceAt(source), "Tile").color, Is.EqualTo(View.Palette.PoweredTile), "pieces are reused");
            m_Game.Open(4);
            Assert.That(View.Palette, Is.SameAs(first));

            Bounds wall = Part(View, "Wall").bounds;
            float height = m_Game.Camera.orthographicSize;
            Assert.That(wall.extents.y, Is.GreaterThanOrEqualTo(height));
            Assert.That(wall.extents.x, Is.GreaterThanOrEqualTo(height * m_Game.Camera.aspect));
        }

        [Test]
        public void SparksTakeTheColoursOfTheStone()
        {
            Open(1, Sun(8), Pipe(9), Pipe(9), Moon(1));
            m_Game.Open(19);
            Assert.That(View.SparkCount, Is.GreaterThan(0));
            Assert.That(Part(View.SparkAt(0), "Sun").color, Is.EqualTo(View.Palette.SunGlow));
            Assert.That(Part(View.SparkAt(0), "Moon").color, Is.EqualTo(View.Palette.MoonGlow));
        }

        [Test]
        public void EachEnergyHasItsOwnColourAndSymbols()
        {
            Open(1, Sun(8), SunRune(1), MoonRune(8), Moon(1));
            m_Game.Tick(1);
            SpriteRenderer[] symbols = Enumerable.Range(0, 4).Select(cell => Part(View.PieceAt(cell), "Symbol")).ToArray();
            SpriteRenderer[] marks = Enumerable.Range(0, 4).Select(cell => Part(View.PieceAt(cell), "Mark")).ToArray();
            Assert.That(symbols[0].sprite, Is.Not.EqualTo(symbols[3].sprite), "sources");
            Assert.That(marks[1].sprite, Is.Not.EqualTo(marks[2].sprite), "runes");
            Assert.That(symbols[0].color, Is.EqualTo(View.Palette.LineOf(EnergyType.Sun)));
            Assert.That(symbols[3].color, Is.EqualTo(View.Palette.LineOf(EnergyType.Moon)));
            Assert.That(View.PieceAt(1).IsRuneLit && View.PieceAt(2).IsRuneLit, Is.True);
        }

        [Test]
        public void ChangedEnergyTakesItsColourAtOnce()
        {
            Open(1, Sun(8), Pipe(9), SunRune(1));
            PieceView piece = View.PieceAt(1);
            piece.SetEnergy(0, EnergyType.Moon, 0.2f);
            Assert.That(Part(piece, "Line").color, Is.EqualTo(View.Palette.LineOf(EnergyType.Moon)));
            piece.SetEnergy(0, EnergyType.None, 0.2f);
            Assert.That(Part(piece, "Line").color, Is.EqualTo(View.Palette.DimLine));
            piece.SetEnergy(0, EnergyType.Sun, 0.2f);
            Assert.That(Part(piece, "Line").color, Is.EqualTo(View.Palette.DimLine), "new energy needs time to arrive");
            piece.Tick(0.2f);
            piece.Tick(1);
            Assert.That(Part(piece, "Line").color, Is.EqualTo(View.Palette.LineOf(EnergyType.Sun)));
        }

        [Test]
        public void RuneWithTheWrongEnergyStaysDarkAndFlickers()
        {
            Open(1, Sun(8), MoonRune(1));
            PieceView rune = View.PieceAt(1);
            Assert.That(rune.IsPowered, Is.True);
            Assert.That(rune.IsRuneLit, Is.False);
            Assert.That(Part(rune, "Line").color, Is.EqualTo(View.Palette.LineOf(EnergyType.Sun)));
            Assert.That(Part(rune, "Mark").color, Is.EqualTo(View.Palette.DimMark));
            var seen = new System.Collections.Generic.HashSet<Color>();
            for (int i = 0; i < 60; i++)
            {
                m_Game.Tick(0.016f);
                seen.Add(Part(rune, "Symbol").color);
            }
            Assert.That(seen.Count, Is.GreaterThan(5));
            Assert.That(seen, Has.No.Member(View.Palette.LineOf(EnergyType.Sun)));
        }

        [Test]
        public void SparksShowWhereTheEnergiesMeet()
        {
            Open(1, Sun(8), Pipe(9), Pipe(9), Moon(1));
            Assert.That(View.SparkCount, Is.EqualTo(1));
            Vector3 middle = (View.PieceAt(1).transform.position + View.PieceAt(2).transform.position) / 2;
            Assert.That(Vector3.Distance(View.SparkAt(0).transform.position, middle), Is.LessThan(0.01f));
            Assert.That(Part(View.SparkAt(0), "Sun").transform.right.y, Is.EqualTo(1).Within(0.01), "the sun comes from above");
            Assert.That(Part(View.SparkAt(0), "Moon").transform.right.y, Is.EqualTo(-1).Within(0.01));
            m_Game.Tap(1);
            Assert.That(View.SparkCount, Is.Zero);
            Assert.That(View.GetComponentsInChildren<SparkView>(), Is.Empty);
            m_Game.Tap(1);
            m_Game.Tap(1);
            Assert.That(View.SparkCount, Is.EqualTo(1));
            m_Game.Open(0);
            Assert.That(View.SparkCount, Is.Zero, "not in the next level");
        }

        [Test]
        public void PieceReachedByBothAtOnceStaysDarkWithASpark()
        {
            Open(1, Sun(8), Pipe(9), Pipe(9), Pipe(9), Moon(1));
            Assert.That(View.PieceAt(2).IsPowered, Is.False);
            Assert.That(View.SparkCount, Is.EqualTo(1));
            Assert.That(Vector3.Distance(View.SparkAt(0).transform.position, View.PieceAt(2).transform.position), Is.LessThan(0.01f));
        }

        [Test]
        public void BridgeDrawsBothChannelsInTheirDirection([Values(9, 18, 36)] int first, [Values(9, 18, 36)] int second)
        {
            if (first == second)
                return;
            OpenBridge((byte)first, (byte)second);
            PieceView bridge = View.PieceAt(k_Bridge);
            int under = 0;
            foreach ((string name, int sides) in new[] { ("Line", first), ("Second Line", second) })
            {
                SpriteRenderer line = Part(bridge, name);
                Assert.That(line.enabled, Is.True);
                bool isUnder = line.sprite.name == "BridgeUnder"; // drawn one step further than the upper one
                under += isUnder ? 1 : 0;
                int side = sides == 9 ? 0 : sides == 18 ? 1 : 2;
                float angle = line.transform.eulerAngles.z - (isUnder ? 60 : 0) + 60 * side;
                Assert.That(Mathf.DeltaAngle(0, angle * 2), Is.Zero.Within(0.1), name);
            }
            Assert.That(under, Is.EqualTo(1), "one channel passes under the other");
            Assert.That(Part(bridge, "Deck").enabled, Is.True);
            m_Game.Open(0);
            foreach (PieceView piece in View.GetComponentsInChildren<PieceView>())
                Assert.That(Part(piece, "Second Line").enabled || Part(piece, "Deck").enabled, Is.False, "a reused piece is no bridge any more");
        }

        [Test]
        public void BridgeChannelsKeepTheirOwnLight()
        {
            OpenBridge(18, 36); // two turns before the solution
            PieceView bridge = View.PieceAt(k_Bridge);
            for (int tap = 0; tap < 3; tap++)
            {
                Assert.That(bridge.TypeOf(0), Is.EqualTo(m_Game.Session.Flow.TypeOf(k_Bridge, 0)), $"after {tap} taps");
                Assert.That(bridge.TypeOf(1), Is.EqualTo(m_Game.Session.Flow.TypeOf(k_Bridge, 1)), $"after {tap} taps");
                m_Game.Tap(k_Bridge); // the last one does nothing
            }
            Assert.That(m_Game.Session.IsSolved, Is.True);
            m_Game.Tick(1);
            Assert.That(Part(bridge, "Line").color, Is.EqualTo(View.Palette.LineOf(EnergyType.Sun)));
            Assert.That(Part(bridge, "Second Line").color, Is.EqualTo(View.Palette.LineOf(EnergyType.Moon)));
        }

        [Test]
        public void BothEnergiesAllocateNothing()
        {
            // The sparks come and go with the second piece, next to a bridge.
            var cells = new Cell[10];
            cells[0] = Sun(8);
            cells[1] = Pipe(9);
            cells[2] = Pipe(9);
            cells[3] = Moon(1);
            cells[4] = MoonRune(1);
            cells[6] = Bridge(9, 18);
            Open(2, cells);
            Vector2 point = ScreenPointOf(1);
            for (int i = 0; i < 6; i++)
                m_Game.TouchAt(point);
            Assert.That(() =>
            {
                for (int i = 0; i < 6; i++)
                {
                    m_Game.TouchAt(point);
                    m_Game.Tick(0.016f);
                }
            }, UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
        }
    }
}
