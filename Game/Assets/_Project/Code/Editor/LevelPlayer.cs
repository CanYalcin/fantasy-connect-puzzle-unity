using Game.Runtime;
using Game.Runtime.Levels;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>Starts the game with any level, saved or not. The open scene is back when Play Mode ends.</summary>
    [InitializeOnLoad]
    public static class LevelPlayer
    {
        private const string k_GameScene = "Assets/_Project/Scenes/Game.unity";
        private const string k_LevelKey = "Game.LevelPlayer.Level"; // survives the domain reload

        static LevelPlayer() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        public static void Play(LevelDefinition level)
        {
            if (EditorUtility.scriptCompilationFailed)
            {
                EditorUtility.DisplayDialog("Cannot play", "The scripts have compile errors.", "OK");
                return;
            }
            SessionState.SetString(k_LevelKey, EditorJsonUtility.ToJson(level));
            if (EditorApplication.isPlaying)
            {
                OpenStoredLevel();
                return;
            }
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(k_GameScene);
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode)
                OpenStoredLevel();
            else if (change == PlayModeStateChange.EnteredEditMode)
                EditorSceneManager.playModeStartScene = null;
        }

        private static void OpenStoredLevel()
        {
            string json = SessionState.GetString(k_LevelKey, null);
            SessionState.EraseString(k_LevelKey);
            var game = Object.FindAnyObjectByType<GameRoot>();
            if (string.IsNullOrEmpty(json) || game == null)
                return;
            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            EditorJsonUtility.FromJsonOverwrite(json, level);
            game.Open(level);
        }
    }
}
