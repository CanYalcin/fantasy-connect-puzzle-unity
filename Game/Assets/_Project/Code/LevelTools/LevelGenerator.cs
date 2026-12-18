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
    /// Grows a tree from each source over the whole board and turns the pieces away from their solution. Whether
    /// the level has one solution and how hard it is, is for the <see cref="Solver"/> to say.
    /// </summary>
    public static class LevelGenerator
    {
        private const double k_StartsCorrect = 0.15; // otherwise "no piece is right yet" would be a clue
        private const int k_MaxTaps = 3;

        private const int k_BridgeWeight = 4; // places for them are rare
        private const double k_SmallestShare = 1 / 3d; // of the channels, for each energy
        private const double k_CatchUpShare = 0.4; // below this only the smaller one grows, as long as it can

        private readonly struct Step
        {
            public readonly int From, Side, To;

            /// <summary>The straight piece that becomes a bridge, or −1.</summary>
            public readonly int Over;

            public Step(int from, int side, int to, int over = -1)
            {
                From = from;
                Side = side;
                To = to;
                Over = over;
            }
        }

        /// <summary>What has grown so far, as it lies in the solution.</summary>
        private sealed class Growth
        {
            public GeneratorSettings Settings;
            public bool[] IsFree;
            public byte[] Sides;
            public byte[] SecondSides;
            public EnergyType[] Owner;
            public int[] Sources;
            public int BridgesLeft;

            /// <summary>How many each energy has, by type.</summary>
            public readonly int[] Channels = new int[3];
        }

        /// <summary>Null when this seed leads to a dead end; just try the next one.</summary>
        public static GeneratedLevel Create(GeneratorSettings settings, int seed)
        {
            string problem = settings.Problem();
            if (problem != null)
                throw new ArgumentException(problem, nameof(settings));

            var random = new Random(seed);
            int cells = settings.Columns * settings.Rows;
            var growth = new Growth
            {
                Settings = settings,
                IsFree = settings.UsableCells(),
                Sides = new byte[cells],
                SecondSides = new byte[cells],
                Owner = new EnergyType[cells],
                BridgesLeft = settings.Bridges
            };
            growth.Sources = PlaceSources(growth, random);
            LeaveCellsOut(settings, growth.IsFree, random);
            Grow(growth, random);
            bool isWalledIn = Array.Exists(growth.Sources, source => growth.Sides[source] == 0);
            if (isWalledIn || growth.BridgesLeft > 0 || Array.IndexOf(growth.IsFree, true) >= 0 || Behind(growth, k_SmallestShare) != EnergyType.None)
                return null;

            var level = new GeneratedLevel
            {
                Columns = settings.Columns,
                Rows = settings.Rows,
                Cells = new Cell[cells],
                SolutionTaps = new byte[cells],
                Seed = seed
            };
            for (int cell = 0; cell < cells; cell++)
            {
                byte sides = growth.Sides[cell];
                byte second = growth.SecondSides[cell];
                if (sides == 0)
                    continue;
                int taps = random.NextDouble() < k_StartsCorrect ? 0 : 1 + random.Next(k_MaxTaps);
                taps = Math.Min(taps, Orientations((byte)(sides | second)) - 1);
                bool isSource = Array.IndexOf(growth.Sources, cell) >= 0;
                bool isEnd = (sides & (sides - 1)) == 0;
                level.SolutionTaps[cell] = (byte)taps;
                level.Cells[cell].Sides = Hex.Rotate(sides, -taps);
                level.Cells[cell].SecondSides = Hex.Rotate(second, -taps);
                level.Cells[cell].Kind = isSource ? CellKind.Source : second != 0 ? CellKind.Bridge : isEnd ? CellKind.Rune : CellKind.Channel;
                level.Cells[cell].Type = isSource || isEnd ? growth.Owner[cell] : EnergyType.None;
            }
            return new LevelSession(level.CreateBoard()).IsSolved ? null : level;
        }

        private static int[] PlaceSources(Growth growth, Random random)
        {
            GeneratorSettings settings = growth.Settings;
            if (settings.Symmetry > 1 && settings.TwoEnergies)
                growth.IsFree[settings.Centre] = false; // turned around, a piece here would have to change its energy
            int first = settings.HasSourceInCentre ? settings.Centre : PickCell(growth.IsFree, random);
            growth.IsFree[first] = false;
            growth.Owner[first] = EnergyType.Sun;
            growth.Channels[(int)EnergyType.Sun]++;
            if (!settings.TwoEnergies)
                return new[] { first };
            int second = settings.Symmetry > 1 ? Copies(settings, first)[1] : PickCell(growth.IsFree, random);
            growth.IsFree[second] = false;
            growth.Owner[second] = EnergyType.Moon;
            growth.Channels[(int)EnergyType.Moon]++;
            return new[] { first, second };
        }

        /// <summary>The energy with less than this share of the channels, or None.</summary>
        private static EnergyType Behind(Growth growth, double share)
        {
            if (!growth.Settings.TwoEnergies)
                return EnergyType.None;
            int sun = growth.Channels[(int)EnergyType.Sun];
            int moon = growth.Channels[(int)EnergyType.Moon];
            return Math.Min(sun, moon) >= (sun + moon) * share ? EnergyType.None : sun < moon ? EnergyType.Sun : EnergyType.Moon;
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
        private static void Grow(Growth growth, Random random)
        {
            GeneratorSettings settings = growth.Settings;
            var steps = new List<Step>();
            while (true)
            {
                steps.Clear();
                EnergyType behind = Behind(growth, k_CatchUpShare);
                if (behind != EnergyType.None)
                    FindSteps(growth, behind, steps);
                if (steps.Count == 0)
                    FindSteps(growth, EnergyType.None, steps);
                if (steps.Count == 0)
                    return;
                Step step = steps[random.Next(steps.Count)];
                int[] from = Copies(settings, step.From);
                int[] to = Copies(settings, step.To);
                int[] over = step.Over < 0 ? null : Copies(settings, step.Over);
                for (int arm = 0; arm < settings.Symmetry; arm++)
                {
                    int side = (step.Side + arm * Hex.Sides / settings.Symmetry) % Hex.Sides;
                    growth.Sides[from[arm]] |= (byte)(1 << side);
                    growth.Sides[to[arm]] = (byte)(1 << Hex.Opposite(side));
                    growth.Owner[to[arm]] = growth.Owner[from[arm]];
                    growth.IsFree[to[arm]] = false;
                    growth.Channels[(int)growth.Owner[to[arm]]] += over == null ? 1 : 2;
                    if (over == null)
                        continue;
                    growth.SecondSides[over[arm]] = (byte)(1 << side | 1 << Hex.Opposite(side));
                    growth.BridgesLeft--;
                }
            }
        }

        /// <summary>For one energy, or for all with None.</summary>
        private static void FindSteps(Growth growth, EnergyType only, List<Step> steps)
        {
            for (int cell = 0; cell < growth.Sides.Length; cell++)
            {
                bool isGrowing = growth.Owner[cell] != EnergyType.None && growth.SecondSides[cell] == 0;
                if (isGrowing && (only == EnergyType.None || growth.Owner[cell] == only))
                    FindSteps(growth, cell, steps);
            }
        }

        private static void FindSteps(Growth growth, int from, List<Step> steps)
        {
            GeneratorSettings settings = growth.Settings;
            bool isCentre = settings.HasSourceInCentre && from == settings.Centre;
            for (int side = 0; side < Hex.Sides; side++)
            {
                int to = Hex.Neighbour(from, side, settings.Columns, settings.Rows);
                int over = -1;
                if (to >= 0 && growth.BridgesLeft > 0 && CanBecomeBridge(growth, to, side))
                {
                    over = to;
                    to = Hex.Neighbour(over, side, settings.Columns, settings.Rows);
                }
                if (to < 0 || !growth.IsFree[to])
                    continue;
                byte sides = growth.Sides[from];
                byte grown = (byte)(sides | 1 << side);
                for (int arm = 1; arm < settings.Symmetry && isCentre; arm++)
                    grown |= Hex.Rotate((byte)(1 << side), arm * Hex.Sides / settings.Symmetry);
                if (!PieceShapes.IsAllowed(grown))
                    continue;
                // Branches count twice: more of them make harder boards.
                bool isBranch = (sides & (sides - 1)) != 0;
                for (int i = 0; i < (isBranch ? 2 : 1) * (over < 0 ? 1 : k_BridgeWeight); i++)
                    steps.Add(new Step(from, side, to, over));
            }
        }

        /// <summary>A straight piece that another channel can cross in this direction.</summary>
        private static bool CanBecomeBridge(Growth growth, int cell, int side)
        {
            byte sides = growth.Sides[cell];
            bool isStraight = sides != 0 && Hex.Rotate(sides, Hex.Sides / 2) == sides;
            return isStraight && Array.IndexOf(growth.Sources, cell) < 0 && growth.SecondSides[cell] == 0 && (sides >> side & 1) == 0;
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
