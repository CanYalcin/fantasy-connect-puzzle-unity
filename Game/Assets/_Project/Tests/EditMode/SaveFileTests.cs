using System.IO;
using Game.Core;
using Game.Runtime.Saving;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class SaveFileTests
    {
        private string m_Folder;

        [SetUp]
        public void CreateFolder() =>
            m_Folder = Directory.CreateDirectory(Path.Combine(Application.temporaryCachePath, "SaveFileTests", TestContext.CurrentContext.Test.ID)).FullName;

        [TearDown]
        public void DeleteFolder() => Directory.Delete(m_Folder, true);

        private string Main => Path.Combine(m_Folder, "progress.json");

        private static Progress At(int level)
        {
            var progress = new Progress();
            progress.Solve(level - 1, "Level", 1, 1);
            return progress;
        }

        [Test]
        public void ProgressSurvivesANewStart()
        {
            Assert.That(new ProgressStore(m_Folder).Save(At(3)), Is.True);
            Progress loaded = new ProgressStore(m_Folder).Load();
            Assert.That(loaded.NextLevel, Is.EqualTo(3));
            Assert.That(loaded.Results.Count, Is.EqualTo(1));
        }

        [Test]
        public void NoFileIsAFreshStart()
        {
            Progress progress = new ProgressStore(m_Folder).Load();
            Assert.That(progress.NextLevel, Is.Zero);
            Assert.That(progress.Results, Is.Empty);
        }

        [TestCase("")]
        [TestCase("{\"Version\":1,\"NextLe")]
        [TestCase("not json")]
        [TestCase("{\"Version\":99,\"NextLevel\":5}")]
        [TestCase("{\"Version\":1,\"NextLevel\":-4}")]
        public void ABrokenFileFallsBackToTheBackup(string content)
        {
            var store = new ProgressStore(m_Folder);
            store.Save(At(2));
            store.Save(At(3));
            File.WriteAllText(Main, content);
            Assert.That(new ProgressStore(m_Folder).Load().NextLevel, Is.EqualTo(2));
            File.WriteAllText(Main + ".bak", content);
            File.WriteAllText(Main, content);
            Assert.That(new ProgressStore(m_Folder).Load().NextLevel, Is.Zero, "a fresh start when nothing is whole");
        }

        [Test]
        public void ABrokenFileNeverReplacesTheBackup()
        {
            var store = new ProgressStore(m_Folder);
            store.Save(At(2));
            store.Save(At(3));
            File.WriteAllText(Main, "broken");
            store = new ProgressStore(m_Folder);
            Progress loaded = store.Load();
            store.Save(loaded);
            File.WriteAllText(Main, "broken again");
            Assert.That(new ProgressStore(m_Folder).Load().NextLevel, Is.EqualTo(2));
        }

        [Test]
        public void ACrashBetweenTheTwoRenamesLosesNothing()
        {
            var store = new ProgressStore(m_Folder);
            store.Save(At(2));
            store.Save(At(3));
            File.Move(Main, Main + ".tmp"); // the old file is the backup already, the new one not yet in place
            store = new ProgressStore(m_Folder);
            Assert.That(store.Load().NextLevel, Is.EqualTo(3));
            File.WriteAllText(Main + ".tmp", "cut o"); // the next save is killed while it writes
            Assert.That(new ProgressStore(m_Folder).Load().NextLevel, Is.EqualTo(3));
        }

        [Test]
        public void AFailedSaveKeepsTheOldFile()
        {
            var store = new ProgressStore(m_Folder);
            store.Save(At(2));
            Directory.CreateDirectory(Main + ".tmp"); // nothing can be written there now
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("could not be written"));
            Assert.That(store.Save(At(3)), Is.False);
            Assert.That(new ProgressStore(m_Folder).Load().NextLevel, Is.EqualTo(2));
        }

        [Test]
        public void DeletingStartsOver()
        {
            var store = new ProgressStore(m_Folder);
            store.Save(At(2));
            store.Save(At(3));
            store.Delete();
            Assert.That(new ProgressStore(m_Folder).Load().NextLevel, Is.Zero);
        }
    }
}
