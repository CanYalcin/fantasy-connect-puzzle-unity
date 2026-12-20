using System;
using System.IO;
using Game.Runtime.Saving;
using Game.Runtime.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public class TextTests
    {
        private string m_Folder;

        [SetUp]
        public void CreateFolder() =>
            m_Folder = Directory.CreateDirectory(Path.Combine(Application.temporaryCachePath, "TextTests", TestContext.CurrentContext.Test.ID)).FullName;

        [TearDown]
        public void DeleteFolder()
        {
            Directory.Delete(m_Folder, true);
            Texts.Language = Language.English;
        }

        [Test]
        public void EveryTextIsInBothLanguagesAndInTheFont()
        {
            foreach (TextId id in Enum.GetValues(typeof(TextId)))
            {
                bool isInTable = id == TextId.Level || id == TextId.Time || id == TextId.Taps;
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"Assets/_Project/Fonts/{(isInTable ? "Game Font" : "Cinzel")} SDF.asset");
                foreach (Language language in Enum.GetValues(typeof(Language)))
                {
                    Texts.Language = language;
                    string text = Texts.Get(id);
                    Assert.That(text, Is.Not.Null.And.Not.Empty, $"{id}, {language}");
                    Assert.That(font.HasCharacters(text.Replace("{", "").Replace("}", "") + "0123456789", out uint[] missing, false, false), Is.True, $"{id}, {language}: {missing?.Length} letters missing");
                    var culture = new System.Globalization.CultureInfo(language == Language.Turkish ? "tr-TR" : "en-US");
                    Assert.That(isInTable || text == text.ToUpper(culture), Is.True, $"{text}: capitals only");
                }
            }
        }

        [Test]
        public void SettingsSurviveANewStart()
        {
            Settings settings = new SettingsStore(m_Folder, SystemLanguage.Turkish).Load();
            Assert.That(settings.Language, Is.EqualTo(Language.Turkish), "the language of the device");
            Assert.That(settings.HasSound && settings.HasMusic && settings.HasVibration, Is.True);
            settings.Language = Language.English;
            settings.HasMusic = false;
            new SettingsStore(m_Folder, SystemLanguage.Turkish).Save(settings);
            settings = new SettingsStore(m_Folder, SystemLanguage.Turkish).Load();
            Assert.That(settings.Language, Is.EqualTo(Language.English), "only the first time");
            Assert.That(settings.HasMusic, Is.False);
            File.WriteAllText(Path.Combine(m_Folder, "settings.json"), "{\"Version\":1,\"Language\":9}");
            Assert.That(new SettingsStore(m_Folder, SystemLanguage.German).Load().Language, Is.EqualTo(Language.English));
        }
    }
}
