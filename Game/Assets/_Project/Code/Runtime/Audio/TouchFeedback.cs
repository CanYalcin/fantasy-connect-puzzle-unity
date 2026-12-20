#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
#endif

namespace Game.Runtime.Audio
{
    /// <summary>Android's own feedback for a long press. It needs no permission and respects the phone's setting.</summary>
    internal static class TouchFeedback
    {
        public static void Play()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            const int longPress = 0; // android.view.HapticFeedbackConstants
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
            {
                using (activity)
                using (var window = activity.Call<AndroidJavaObject>("getWindow"))
                using (var view = window.Call<AndroidJavaObject>("getDecorView"))
                    view.Call<bool>("performHapticFeedback", longPress);
            }));
#endif
        }
    }
}
