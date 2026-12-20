using System;

namespace Game.LevelTools
{
    /// <summary>What a level may ask of a player. Both numbers come from the first playtest and get adjusted with testers.</summary>
    public static class LevelLimits
    {
        public const int WhatIfSteps = 1;
        public const float NearMissesPerPiece = 16;

        /// <summary>Null for a level that may ship, otherwise the first problem.</summary>
        public static string Check(SolveReport report)
        {
            switch (report.Solutions)
            {
                case SolutionCount.None: return "no solution";
                case SolutionCount.Several: return "more than one solution";
                case SolutionCount.Unknown: return "the solver gave up";
                case SolutionCount.NotRated: return "the open sides do not add up to one tree per source";
            }
            if (report.Taps != null && Array.TrueForAll(report.Taps, taps => taps == 0))
                return "already solved at the start";
            if (report.NeedsNestedWhatIf)
                return "needs a what-if inside a what-if";
            if (report.WhatIfSteps > WhatIfSteps)
                return $"{report.WhatIfSteps} what-if steps, at most {WhatIfSteps} allowed";
            if (report.NearMissesPerPiece > NearMissesPerPiece)
                return $"{report.NearMissesPerPiece:0.0} near misses per piece, at most {NearMissesPerPiece} allowed";
            if (report.CanLookSolved)
                return "all runes can be lit with pieces left over";
            return null;
        }
    }
}
