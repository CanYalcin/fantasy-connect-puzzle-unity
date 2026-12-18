using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEngine.Rendering.Universal;

namespace Game.Tests
{
    public class ProjectSettingsTests
    {
        [Test]
        public void AndroidIsPortrait64BitIl2Cpp()
        {
            Assert.That(PlayerSettings.defaultInterfaceOrientation, Is.EqualTo(UIOrientation.Portrait));
            Assert.That(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android), Is.EqualTo(ScriptingImplementation.IL2CPP));
            Assert.That(PlayerSettings.Android.targetArchitectures, Is.EqualTo(AndroidArchitecture.ARM64));
        }

        [Test]
        public void HdrIsOffInEveryPipelineAsset()
        {
            string[] guids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
            Assert.That(guids, Is.Not.Empty);
            foreach (string guid in guids)
            {
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(asset.supportsHDR, Is.False, asset.name);
            }
        }

        [Test]
        public void FramePacingIsOff()
        {
            // Measured on the test phone: 60.0 fps without it, 58.6 fps with 2% late frames with it.
            Assert.That(PlayerSettings.Android.optimizedFramePacing, Is.False);
        }

        [TestCase("Dev", true)]
        [TestCase("Tester", false)]
        public void OnlyTheDevProfileHasDeveloperTools(string name, bool expected)
        {
            string path = $"Assets/Settings/Build Profiles/Android – {name}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(path);
            Assert.That(profile, Is.Not.Null, path);
            // The define counts only while the profile's own switch for it is on, so check both.
            using var data = new SerializedObject(profile);
            bool isActive = data.FindProperty("m_HasScriptingDefines").boolValue;
            Assert.That(isActive && System.Array.IndexOf(profile.scriptingDefines, "GAME_DEVTOOLS") >= 0, Is.EqualTo(expected));
            SerializedProperty platform = data.FindProperty("m_PlatformBuildProfile");
            Assert.That(platform.FindPropertyRelative("m_Development").boolValue, Is.EqualTo(expected), "development build");
        }

        [Test]
        public void DevToolsDefineIsNotProjectWide()
        {
            Assert.That(PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android), Does.Not.Contain("GAME_DEVTOOLS"));
        }
    }
}
