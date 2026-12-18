using Game.Core;

namespace Game.LevelTools
{
    /// <summary>Finds out whether a level has exactly one solution and what it takes to find it.</summary>
    public static class Solver
    {
        /// <summary>Looks at the level as it starts; the board's current rotations are neither used nor changed.</summary>
        public static SolveReport Solve(Board level, int maxBranches = 20000)
        {
            var board = new SolverBoard(level);
            var report = new SolveReport { Pieces = board.Pieces };
            byte[] candidates = board.StartCandidates();
            var deduction = new Deduction(board);
            if (!board.AddsUpToTrees)
            {
                report.Solutions = SolutionCount.NotRated;
                return report;
            }
            if (!deduction.Run(candidates))
                return report;

            byte[] solution = null;
            report.Solutions = Search(new Deduction(board), (byte[])candidates.Clone(), ref solution, ref maxBranches);
            if (report.Solutions != SolutionCount.One)
                return report;

            report.Taps = Taps(solution);
            report.NearMisses = NearMisses.Count(board);
            report.NetworkSteps = deduction.NetworkSteps;
            while (!Deduction.IsSettled(candidates) && !report.NeedsNestedWhatIf)
            {
                candidates = BestWhatIf(board, candidates);
                if (candidates != null)
                    report.WhatIfSteps++;
                else
                    report.NeedsNestedWhatIf = true;
            }
            report.HardestTier = report.WhatIfSteps > 0 || report.NeedsNestedWhatIf ? Tier.WhatIf : deduction.Hardest;
            return report;
        }

        /// <summary>Counts solutions up to two, trying the piece with the fewest orientations first.</summary>
        private static SolutionCount Search(Deduction deduction, byte[] candidates, ref byte[] solution, ref int branchesLeft)
        {
            if (--branchesLeft < 0)
                return SolutionCount.Unknown;
            if (!deduction.Run(candidates))
                return SolutionCount.None;
            if (Deduction.IsSettled(candidates))
            {
                solution = candidates;
                return SolutionCount.One;
            }
            int cell = FewestOrientations(candidates);
            SolutionCount found = SolutionCount.None;
            for (int rotation = 0; rotation < Hex.Sides; rotation++)
            {
                if ((candidates[cell] >> rotation & 1) == 0)
                    continue;
                SolutionCount next = Search(deduction, Assume(candidates, cell, rotation), ref solution, ref branchesLeft);
                if (next == SolutionCount.None)
                    continue;
                if (next != SolutionCount.One)
                    return next;
                if (found == SolutionCount.One)
                    return SolutionCount.Several;
                found = SolutionCount.One;
            }
            return found;
        }

        /// <summary>
        /// Tries every assumption, drops the orientation whose refutation settles the most and returns what is left
        /// then; null when no single assumption leads to a contradiction.
        /// </summary>
        private static byte[] BestWhatIf(SolverBoard board, byte[] candidates)
        {
            var deduction = new Deduction(board);
            byte[] best = null;
            int fewestLeft = int.MaxValue;
            for (int cell = 0; cell < candidates.Length; cell++)
            {
                if (candidates[cell] == 0 || Deduction.IsSingle(candidates[cell]))
                    continue;
                for (int rotation = 0; rotation < Hex.Sides; rotation++)
                {
                    if ((candidates[cell] >> rotation & 1) == 0 || deduction.Run(Assume(candidates, cell, rotation)))
                        continue;
                    var left = (byte[])candidates.Clone();
                    left[cell] &= (byte)~(1 << rotation);
                    deduction.Run(left);
                    int count = OrientationsIn(left);
                    if (count >= fewestLeft)
                        continue;
                    fewestLeft = count;
                    best = left;
                }
            }
            return best;
        }

        private static byte[] Assume(byte[] candidates, int cell, int rotation)
        {
            var assumed = (byte[])candidates.Clone();
            assumed[cell] = (byte)(1 << rotation);
            return assumed;
        }

        private static int FewestOrientations(byte[] candidates)
        {
            int best = -1;
            int fewest = int.MaxValue;
            for (int cell = 0; cell < candidates.Length; cell++)
            {
                int count = OrientationsIn(candidates[cell]);
                if (count > 1 && count < fewest)
                {
                    best = cell;
                    fewest = count;
                }
            }
            return best;
        }

        private static int OrientationsIn(byte[] candidates)
        {
            int count = 0;
            foreach (byte set in candidates)
                count += OrientationsIn(set);
            return count;
        }

        private static int OrientationsIn(byte set)
        {
            int count = 0;
            for (int rotation = 0; rotation < Hex.Sides; rotation++)
                count += set >> rotation & 1;
            return count;
        }

        private static int[] Taps(byte[] solution)
        {
            var taps = new int[solution.Length];
            for (int cell = 0; cell < taps.Length; cell++)
            {
                while (solution[cell] >> taps[cell] > 1)
                    taps[cell]++;
            }
            return taps;
        }
    }
}
