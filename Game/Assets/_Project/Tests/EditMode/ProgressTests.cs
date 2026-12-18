using System.Linq;
using Game.Core;
using NUnit.Framework;
using static Game.Tests.Boards;

namespace Game.Tests
{
    public class ProgressTests
    {
        private static LevelSession Session() => new LevelSession(Column(Sun(8), Pipe(36), SunRune(2), default));

        [Test]
        public void ALevelInProgressComesBack()
        {
            LevelSession played = Session();
            played.Tap(2);
            played.Tap(0);
            played.Tap(0);
            var progress = new Progress();
            progress.Store("Two", 7, played, 12.5f);

            LevelSession again = Session();
            Assert.That(progress.Restore("Two", 7, again, out float seconds), Is.True);
            Assert.That(seconds, Is.EqualTo(12.5f));
            Assert.That(again.Taps, Is.EqualTo(3));
            for (int cell = 0; cell < 4; cell++)
                Assert.That(again.Board.RotationOf(cell), Is.EqualTo(played.Board.RotationOf(cell)));
            Assert.That(again.Flow.TypeOf(0, 0), Is.EqualTo(EnergyType.Sun), "the energy is up to date");
        }

        [Test]
        public void AChangedLevelStartsFresh()
        {
            LevelSession played = Session();
            played.Tap(2);
            var progress = new Progress();
            progress.Store("Two", 7, played, 5);
            AssertRefused(progress, "Two", 8, Session());
            AssertRefused(progress, "Three", 7, Session());
            AssertRefused(progress, "Two", 7, new LevelSession(Column(Sun(8), SunRune(1))));
            progress.Rotations[1] = 6;
            AssertRefused(progress, "Two", 7, Session());
            progress.Rotations = null;
            AssertRefused(progress, "Two", 7, Session());
        }

        [Test]
        public void FixedAndEmptyCellsCannotBeTurnedBySaves()
        {
            Cell locked = Pipe(9);
            locked.Fixed = true;
            var progress = new Progress { Level = "A", Rotations = new byte[] { 0, 1, 0 }, Taps = 1 };
            AssertRefused(progress, "A", 0, new LevelSession(Column(Sun(8), locked, SunRune(2))));
            AssertRefused(progress, "A", 0, new LevelSession(Column(Sun(8), default, SunRune(2))));
        }

        private static void AssertRefused(Progress progress, string level, int stamp, LevelSession session)
        {
            Assert.That(progress.Restore(level, stamp, session, out float seconds), Is.False);
            Assert.That(seconds, Is.Zero);
            Assert.That(session.Taps, Is.Zero);
            for (int cell = 0; cell < session.Board.Count; cell++)
                Assert.That(session.Board.RotationOf(cell), Is.Zero);
        }

        [Test]
        public void SolvingMovesOnAndKeepsTheResult()
        {
            var progress = new Progress();
            progress.Store("One", 1, Session(), 3);
            progress.Solve(0, "One", 61.5f, 20);
            Assert.That(progress.NextLevel, Is.EqualTo(1));
            Assert.That(progress.Rotations, Is.Null);
            progress.Solve(1, "Two", 10, 5);
            progress.Solve(0, "One", 30, 12); // played again
            Assert.That(progress.NextLevel, Is.EqualTo(1));
            Assert.That(progress.Results.Select(r => r.Level), Is.EqualTo(new[] { "One", "Two" }));
            Assert.That(progress.Results[0].Seconds, Is.EqualTo(30));
            Assert.That(progress.Results[0].Taps, Is.EqualTo(12));
        }

        [Test]
        public void OneTapAwayIsStillUnsolvedAfterRestoring()
        {
            LevelSession played = Session();
            for (int i = 0; i < 5; i++)
                played.Tap(2);
            Assert.That(played.IsSolved, Is.False);
            var progress = new Progress();
            progress.Store("Two", 7, played, 1);
            LevelSession again = Session();
            progress.Restore("Two", 7, again, out _);
            Assert.That(again.Tap(1), Is.EqualTo(TapResult.Solved));
        }
    }
}
