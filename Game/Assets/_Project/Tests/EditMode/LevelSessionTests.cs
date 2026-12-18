using Game.Core;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using static Game.Tests.Boards;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Game.Tests
{
    public class LevelSessionTests
    {
        // One turn of the middle piece (36 to 9) solves it.
        private static LevelSession OneTapLevel() =>
            new LevelSession(Column(Sun(8), Pipe(36), SunRune(1)), WinRule.NoOpenEnds);

        [Test]
        public void TapSolves()
        {
            LevelSession session = OneTapLevel();
            Assert.That(session.IsSolved, Is.False);
            Assert.That(session.Tap(1), Is.EqualTo(TapResult.Solved));
            Assert.That(session.IsSolved, Is.True);
            Assert.That(session.Taps, Is.EqualTo(1));
            Assert.That(session.Tap(1), Is.EqualTo(TapResult.Ignored));
            Assert.That(session.Board.RotationOf(1), Is.EqualTo(1));
            Assert.That(session.Taps, Is.EqualTo(1));
        }

        [Test]
        public void TapOnAnotherPieceRotates()
        {
            LevelSession session = OneTapLevel();
            Assert.That(session.Tap(2), Is.EqualTo(TapResult.Rotated));
            Assert.That(session.Board.SidesOf(2, 0), Is.EqualTo(2));
        }

        [Test]
        public void SixTurnsComeBackToTheStart()
        {
            LevelSession session = OneTapLevel();
            for (int i = 0; i < 6; i++)
                session.Tap(2);
            Assert.That(session.Board.RotationOf(2), Is.Zero);
            Assert.That(session.Taps, Is.EqualTo(6));
        }

        [Test]
        public void FixedPieceIsLocked()
        {
            Cell pipe = Pipe(36);
            pipe.Fixed = true;
            var session = new LevelSession(Column(Sun(8), pipe, SunRune(1)), WinRule.NoOpenEnds);
            Assert.That(session.Tap(1), Is.EqualTo(TapResult.Locked));
            Assert.That(session.Board.RotationOf(1), Is.Zero);
            Assert.That(session.Taps, Is.Zero);
        }

        [Test]
        public void TapsOutsideAndOnEmptyCellsAreIgnored()
        {
            var session = new LevelSession(Column(Sun(8), Pipe(36), SunRune(1), default), WinRule.NoOpenEnds);
            foreach (int cell in new[] { -1, 3, 4 })
                Assert.That(session.Tap(cell), Is.EqualTo(TapResult.Ignored));
            Assert.That(session.Taps, Is.Zero);
        }

        [Test]
        public void TapAllocatesNothing()
        {
            LevelSession session = OneTapLevel();
            Assert.That(() => { session.Tap(2); }, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void RestartGoesBack()
        {
            LevelSession session = OneTapLevel();
            session.Tap(1);
            session.Restart();
            Assert.That(session.IsSolved, Is.False);
            Assert.That(session.Taps, Is.Zero);
            Assert.That(session.Board.RotationOf(1), Is.Zero);
            Assert.That(session.Flow.TypeOf(2, 0), Is.EqualTo(EnergyType.None));
        }
    }
}
