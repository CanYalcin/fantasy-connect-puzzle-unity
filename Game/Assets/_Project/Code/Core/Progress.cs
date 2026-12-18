using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>How a level went when it was last solved.</summary>
    [Serializable]
    public sealed class LevelResult
    {
        public string Level;
        public float Seconds;
        public int Taps;
    }

    /// <summary>What the game remembers between starts.</summary>
    [Serializable]
    public sealed class Progress
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;

        /// <summary>Place in the list of the first level that is not solved.</summary>
        public int NextLevel;

        // The level being played. The stamp tells whether it has been changed since.
        public string Level;
        public int Stamp;
        public byte[] Rotations;
        public float Seconds;
        public int Taps;

        public List<LevelResult> Results = new List<LevelResult>();

        /// <summary>Remembers how the pieces lie.</summary>
        public void Store(string level, int stamp, LevelSession session, float seconds)
        {
            Level = level;
            Stamp = stamp;
            Seconds = seconds;
            Taps = session.Taps;
            Rotations = new byte[session.Board.Count];
            for (int cell = 0; cell < Rotations.Length; cell++)
                Rotations[cell] = (byte)session.Board.RotationOf(cell);
        }

        /// <summary>Brings the pieces back. False, with the session unchanged, for any other or a changed level.</summary>
        public bool Restore(string level, int stamp, LevelSession session, out float seconds)
        {
            bool isRestored = Level == level && Stamp == stamp && session.Restore(Rotations, Taps);
            seconds = isRestored ? Seconds : 0;
            return isRestored;
        }

        /// <summary>Notes the result and moves on to the next level.</summary>
        public void Solve(int index, string level, float seconds, int taps)
        {
            LevelResult result = Results.Find(other => other.Level == level);
            if (result == null)
            {
                result = new LevelResult { Level = level };
                Results.Add(result);
            }
            result.Seconds = seconds;
            result.Taps = taps;
            GoTo(index + 1);
        }

        /// <summary>Continues at this level. The results stay.</summary>
        public void GoTo(int index)
        {
            NextLevel = index;
            Level = null;
            Rotations = null;
        }
    }
}
