using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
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
        public void DevToolsDefineIsNotProjectWide()
        {
            Assert.That(PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android), Does.Not.Contain("GAME_DEVTOOLS"));
        }
    }
}
