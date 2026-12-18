using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.LevelTools;
using NUnit.Framework;

namespace Game.Tests
{
    public class LevelGeneratorTests
    {
        private static readonly GeneratorSettings[] s_Settings =
        {
            new GeneratorSettings(),
            new GeneratorSettings { Columns = 3, Rows = 3 },
            new GeneratorSettings { Columns = 7, Rows = 11 },
            new GeneratorSettings { EmptyCells = 5 },
            new GeneratorSettings { Columns = 7, Rows = 7, Shape = BoardShape.Hexagon },
            new GeneratorSettings { Columns = 7, Rows = 7, Shape = BoardShape.Hexagon, Symmetry = 3 },
            new GeneratorSettings { Columns = 7, Rows = 10, Symmetry = 2 },
            new GeneratorSettings { Columns = 5, Rows = 7, Symmetry = 2, EmptyCells = 2 }
        };

        private static IEnumerable<(GeneratorSettings Settings, GeneratedLevel Level)> Levels(int seeds)
        {
            foreach (GeneratorSettings settings in s_Settings)
            {
                Assert.That(settings.Problem(), Is.Null);
                int made = 0;
                for (int seed = 0; seed < seeds; seed++)
                {
                    GeneratedLevel level = LevelGenerator.Create(settings, seed);
                    if (level == null)
                        continue;
                    made++;
                    yield return (settings, level);
                }
                Assert.That(made, Is.GreaterThan(seeds / 4), $"{settings.Columns} × {settings.Rows}, {settings.Shape}, symmetry {settings.Symmetry}");
            }
        }

        [TestCase(24)]
        [TestCase(30)]
        public void TurningMatchesTheGrid(int centre)
        {
            const int columns = 7, rows = 7;
            for (int cell = 0; cell < columns * rows; cell++)
            {
                int turned = HexRotation.Turn(cell, centre, 1, columns, rows);
                if (turned < 0)
                    continue;
                Assert.That(HexRotation.Turn(turned, centre, 5, columns, rows), Is.EqualTo(cell));
                for (int side = 0; side < Hex.Sides; side++)
                {
                    int neighbour = Hex.Neighbour(cell, side, columns, rows);
                    int turnedNeighbour = neighbour < 0 ? -1 : HexRotation.Turn(neighbour, centre, 1, columns, rows);
                    if (turnedNeighbour >= 0)
                        Assert.That(Hex.Neighbour(turned, (side + 1) % Hex.Sides, columns, rows), Is.EqualTo(turnedNeighbour));
                }
            }
            Assert.That(HexRotation.Turn(centre, centre, 1, columns, rows), Is.EqualTo(centre));
        }

        [Test]
        public void LevelsAreTreesOfAllowedShapes()
        {
            foreach ((GeneratorSettings settings, GeneratedLevel level) in Levels(40))
            {
                Assert.That(level.Cells.Length, Is.EqualTo(settings.Columns * settings.Rows));
                Assert.That(level.Cells.Count(c => c.Kind == CellKind.Source), Is.EqualTo(1));
                foreach (Cell cell in level.Cells)
                    Assert.That(cell.Kind == CellKind.Empty || PieceShapes.IsAllowed(cell.Sides), Is.True);
                var session = new LevelSession(level.CreateBoard());
                for (int cell = 0; cell < level.Cells.Length; cell++)
                {
                    for (int tap = 0; tap < level.SolutionTaps[cell]; tap++)
                        session.Tap(cell);
                }
                Assert.That(session.IsSolved, Is.True);
                Assert.That(Solver.Solve(level.CreateBoard()).Solutions, Is.EqualTo(SolutionCount.One).Or.EqualTo(SolutionCount.Several));
                if (settings.Shape == BoardShape.Rectangle && settings.Symmetry == 1)
                    Assert.That(level.Cells.Count(c => c.Kind == CellKind.Empty), Is.EqualTo(settings.EmptyCells));
            }
        }

        [Test]
        public void ScrambleKeepsTheTapBudget()
        {
            int pieces = 0;
            int untouched = 0;
            foreach ((_, GeneratedLevel level) in Levels(40))
            {
                Assert.That(level.SolutionTaps, Is.All.LessThanOrEqualTo(3));
                Assert.That(new LevelSession(level.CreateBoard()).IsSolved, Is.False);
                pieces += level.Cells.Count(c => c.Kind != CellKind.Empty);
                untouched += level.Cells.Where((c, i) => c.Kind != CellKind.Empty && level.SolutionTaps[i] == 0).Count();
            }
            Assert.That((double)untouched / pieces, Is.InRange(0.08, 0.22));
        }

        [Test]
        public void EmptyCellsAreCountedWithSymmetryToo()
        {
            foreach (int symmetry in new[] { 2, 3 })
            {
                var full = new GeneratorSettings { Columns = 7, Rows = 7, Symmetry = symmetry };
                var holes = new GeneratorSettings { Columns = 7, Rows = 7, Symmetry = symmetry, EmptyCells = 6 };
                Assert.That(Pieces(holes), Is.EqualTo(Pieces(full) - 6));
            }
        }

        private static int Pieces(GeneratorSettings settings)
        {
            GeneratedLevel level = null;
            for (int seed = 0; level == null; seed++)
                level = LevelGenerator.Create(settings, seed);
            return level.Cells.Count(c => c.Kind != CellKind.Empty);
        }

        [Test]
        public void SameSeedSameLevel()
        {
            var settings = new GeneratorSettings();
            GeneratedLevel first = LevelGenerator.Create(settings, 5);
            Assert.That(LevelGenerator.Create(settings, 5).Cells, Is.EqualTo(first.Cells));
            Assert.That(LevelGenerator.Create(settings, 6).Cells, Is.Not.EqualTo(first.Cells));
        }

        [Test]
        public void SymmetricSolutionsLookTheSameTurned()
        {
            foreach ((GeneratorSettings settings, GeneratedLevel level) in Levels(20))
            {
                if (settings.Symmetry == 1)
                    continue;
                int steps = Hex.Sides / settings.Symmetry;
                int centre = System.Array.FindIndex(level.Cells, c => c.Kind == CellKind.Source);
                for (int cell = 0; cell < level.Cells.Length; cell++)
                {
                    if (level.Cells[cell].Kind == CellKind.Empty)
                        continue;
                    int turned = HexRotation.Turn(cell, centre, steps, level.Columns, level.Rows);
                    Assert.That(turned, Is.Not.Negative);
                    Assert.That(Solved(level, turned), Is.EqualTo(Hex.Rotate(Solved(level, cell), steps)));
                }
            }
        }

        private static byte Solved(GeneratedLevel level, int cell) => Hex.Rotate(level.Cells[cell].Sides, level.SolutionTaps[cell]);

        [Test]
        public void ImpossibleSettingsAreExplained()
        {
            foreach (GeneratorSettings settings in new[]
            {
                new GeneratorSettings { Columns = 1, Rows = 1 },
                new GeneratorSettings { Columns = 8 },
                new GeneratorSettings { Rows = 12 },
                new GeneratorSettings { Columns = 2, Rows = 2, Symmetry = 3 },
                new GeneratorSettings { EmptyCells = 34 },
                new GeneratorSettings { EmptyCells = -1 },
                new GeneratorSettings { Symmetry = 4 },
                new GeneratorSettings { Columns = 7, Rows = 7, Symmetry = 3, EmptyCells = 2 } // only whole groups of three
            })
            {
                Assert.That(settings.Problem(), Is.Not.Null.And.Not.Empty);
                Assert.That(() => LevelGenerator.Create(settings, 0), Throws.ArgumentException);
            }
        }
    }
}
