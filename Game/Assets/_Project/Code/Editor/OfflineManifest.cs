#if UNITY_ANDROID
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Android;

namespace Game.Editor
{
    /// <summary>
    /// The game never goes online, so it must not ask for the internet. Unity adds that permission by itself, because
    /// its own modules could use the network. Development builds keep it for the profiler.
    /// </summary>
    public sealed class OfflineManifest : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string libraryPath)
        {
            if (EditorUserBuildSettings.development)
                return;
            string path = Path.Combine(libraryPath, "src", "main", "AndroidManifest.xml");
            File.WriteAllText(path, WithoutInternet(File.ReadAllText(path)));
        }

        private static string WithoutInternet(string manifest) =>
            Regex.Replace(manifest, @"\s*<uses-permission[^>]*android\.permission\.(INTERNET|ACCESS_NETWORK_STATE)""[^>]*/>", "");
    }
}
#endif
