using Game.Core;
using Game.Runtime.Audio;
using Game.Runtime.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static Game.Tests.Boards;

namespace Game.Tests
{
    public class AudioTests : GameSceneTests
    {
        private LevelDefinition m_Level;

        [TearDown]
        public void DestroyLevel() => Object.DestroyImmediate(m_Level);

        private GameAudio Audio => m_Game.Audio;

        private void Open(params Cell[] cells)
        {
            m_Level = ColumnLevel(cells);
            m_Game.Open(m_Level);
        }

        [Test]
        public void EachTapPlaysOneSound()
        {
            Cell locked = Pipe(9);
            locked.Fixed = true;
            Open(Sun(8), locked, Pipe(36), Pipe(36), SunRune(1));
            m_Game.Tap(1);
            AssertCounts(0, 1, 0);
            m_Game.Tap(2); // energy flows on
            AssertCounts(1, 1, 0);
            m_Game.Tap(3);
            Assert.That(m_Game.Session.IsSolved, Is.True);
            AssertCounts(1, 1, 1);
        }

        private void AssertCounts(int turn, int locked, int win)
        {
            Assert.That(Audio.CountOf(Sound.Turn), Is.EqualTo(turn));
            Assert.That(Audio.CountOf(Sound.Locked), Is.EqualTo(locked));
            Assert.That(Audio.CountOf(Sound.Win), Is.EqualTo(win));
        }

        [Test]
        public void MusicFollowsTheStonesWithoutStartingAgain()
        {
            AudioClip first = Audio.Music;
            Assert.That(first, Is.Not.Null);
            m_Game.Open(7);
            Assert.That(Audio.Music, Is.SameAs(first), "two stones share it");
            m_Game.Open(10);
            AudioClip second = Audio.Music;
            Assert.That(second, Is.Not.SameAs(first));
            m_Game.Open(29);
            Assert.That(Audio.Music, Is.Not.SameAs(first).And.Not.SameAs(second));
        }

        [Test]
        public void EveryClipIsThereAndReadyAtOnce()
        {
            var list = AssetDatabase.LoadAssetAtPath<LevelList>("Assets/_Project/Content/Levels.asset");
            for (int i = 0; i < list.Levels.Length; i++)
            {
                (AudioClip clip, float loudness) = list.MusicOf(i);
                Assert.That(clip, Is.Not.Null);
                Assert.That(loudness, Is.InRange(0.2f, 3));
                Assert.That(clip.loadType, Is.EqualTo(AudioClipLoadType.Streaming), "music must not fill the memory");
            }
            var audio = new SerializedObject(Audio);
            SerializedProperty clips = audio.FindProperty("m_Clips");
            Assert.That(clips.arraySize, Is.EqualTo(System.Enum.GetValues(typeof(Sound)).Length));
            for (int i = 1; i < clips.arraySize; i++)
                AssertReady(clips.GetArrayElementAtIndex(i));
            SerializedProperty turns = audio.FindProperty("m_Turns");
            Assert.That(turns.arraySize, Is.EqualTo(3));
            for (int i = 0; i < turns.arraySize; i++)
                AssertReady(turns.GetArrayElementAtIndex(i));
        }

        private static void AssertReady(SerializedProperty property)
        {
            var clip = (AudioClip)property.objectReferenceValue;
            Assert.That(clip, Is.Not.Null, property.propertyPath);
            Assert.That(clip.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad), clip.name);
        }
    }
}
