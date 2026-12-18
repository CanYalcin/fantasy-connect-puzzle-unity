using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.LevelTools
{
    /// <summary>A level as it starts, with the taps that solve it.</summary>
    public sealed class GeneratedLevel
    {
        public int Columns;
        public int Rows;
        public Cell[] Cells;
        public byte[] SolutionTaps;

        /// <summary>The same settings and seed make the same level again.</summary>
        public int Seed;

        public Board CreateBoard() => new Board(Columns, Rows, Cells);
    }

    /// <summary>
    /// Grows a tree from the source over the whole board and turns the pieces away from their solution. Whether
    /// the level has one solution and how hard it is, is for the <see cref="Solver"/> to say.
    /// </summary>
    public static class LevelGenerator
    {
        private const double k_StartsCorrect = 0.15; // otherwise "no piece is right yet" would be a clue
        private const int k_MaxTaps = 3;

        private readonly struct Step
        {
            public readonly int From, Side, To;

            public Step(int from, int side, int to)
            {
                From = from;
                Side = side;
                To = to;
            }
        }

        /// <summary>Null when this seed leads to a dead end; just try the next one.</summary>
        public static GeneratedLevel Create(GeneratorSettings settings, int seed)
        {
            string problem = settings.Problem();
            if (problem != null)
                throw new ArgumentException(problem, nameof(settings));

            var random = new Random(seed);
            bool[] isFree = settings.UsableCells();
            int source = settings.Symmetry > 1 ? settings.Centre : PickCell(isFree, random);
            isFree[source] = false;
            LeaveCellsOut(settings, isFree, random);
            byte[] sides = Grow(settings, isFree, source, random);
            if (Array.IndexOf(isFree, true) >= 0)
                return null;

            var level = new GeneratedLevel
            {
                Columns = settings.Columns,
                Rows = settings.Rows,
                Cells = new Cell[sides.Length],
                SolutionTaps = new byte[sides.Length],
                Seed = seed
            };
            for (int cell = 0; cell < sides.Length; cell++)
            {
                if (sides[cell] == 0)
                    continue;
                int taps = random.NextDouble() < k_StartsCorrect ? 0 : 1 + random.Next(k_MaxTaps);
                taps = Math.Min(taps, Orientations(sides[cell]) - 1);
                bool isEnd = (sides[cell] & (sides[cell] - 1)) == 0;
                level.SolutionTaps[cell] = (byte)taps;
                level.Cells[cell].Sides = Hex.Rotate(sides[cell], -taps);
                level.Cells[cell].Kind = cell == source ? CellKind.Source : isEnd ? CellKind.Rune : CellKind.Channel;
                level.Cells[cell].Type = cell == source || isEnd ? EnergyType.Sun : EnergyType.None;
            }
            return new LevelSession(level.CreateBoard()).IsSolved ? null : level;
        }

        private static void LeaveCellsOut(GeneratorSettings settings, bool[] isFree, Random random)
        {
            for (int left = settings.EmptyCells; left >= settings.Symmetry; left -= settings.Symmetry)
            {
                foreach (int copy in Copies(settings, PickCell(isFree, random)))
                    isFree[copy] = false;
            }
        }

        /// <summary>Adds one piece at a time, for all arms at once, until no free cell can be reached.</summary>
        private static byte[] Grow(GeneratorSettings settings, bool[] isFree, int source, Random random)
        {
            var sides = new byte[isFree.Length];
            var steps = new List<Step>();
            while (true)
            {
                steps.Clear();
                for (int cell = 0; cell < sides.Length; cell++)
                {
                    if (cell == source || sides[cell] != 0)
                        FindSteps(settings, isFree, sides, cell, steps);
                }
                if (steps.Count == 0)
                    return sides;
                Step step = steps[random.Next(steps.Count)];
                int[] from = Copies(settings, step.From);
                int[] to = Copies(settings, step.To);
                for (int arm = 0; arm < settings.Symmetry; arm++)
                {
                    int side = (step.Side + arm * Hex.Sides / settings.Symmetry) % Hex.Sides;
                    sides[from[arm]] |= (byte)(1 << side);
                    sides[to[arm]] = (byte)(1 << Hex.Opposite(side));
                    isFree[to[arm]] = false;
                }
            }
        }

        private static void FindSteps(GeneratorSettings settings, bool[] isFree, byte[] sides, int from, List<Step> steps)
        {
            bool isCentre = settings.Symmetry > 1 && from == settings.Centre;
            for (int side = 0; side < Hex.Sides; side++)
            {
                int to = Hex.Neighbour(from, side, settings.Columns, settings.Rows);
                if (to < 0 || !isFree[to])
                    continue;
                byte grown = (byte)(sides[from] | 1 << side);
                for (int arm = 1; arm < settings.Symmetry && isCentre; arm++)
                    grown |= Hex.Rotate((byte)(1 << side), arm * Hex.Sides / settings.Symmetry);
                if (!PieceShapes.IsAllowed(grown))
                    continue;
                steps.Add(new Step(from, side, to));
                // Branches count twice: more of them make harder boards.
                bool isBranch = (sides[from] & (sides[from] - 1)) != 0;
                if (isBranch)
                    steps.Add(new Step(from, side, to));
            }
        }

        /// <summary>The cell itself, then its turned copies.</summary>
        private static int[] Copies(GeneratorSettings settings, int cell)
        {
            var copies = new int[settings.Symmetry];
            for (int arm = 0; arm < copies.Length; arm++)
                copies[arm] = HexRotation.Turn(cell, settings.Centre, arm * Hex.Sides / settings.Symmetry, settings.Columns, settings.Rows);
            return copies;
        }

        private static int PickCell(bool[] isFree, Random random)
        {
            int cell;
            do
                cell = random.Next(isFree.Length);
            while (!isFree[cell]);
            return cell;
        }

        private static int Orientations(byte sides)
        {
            int count = 1;
            while (Hex.Rotate(sides, count) != sides)
                count++;
            return count;
        }
    }
}
