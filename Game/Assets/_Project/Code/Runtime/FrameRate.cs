using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// 60 frames per second, also on faster screens. Unity times them in software, so on a 120 Hz screen about
    /// one frame in ten came a refresh early or late. Asking Android for a 60 Hz screen fixes that at no extra
    /// cost. Drawing 120 frames would too, but needs about 60% more processor time.
    /// </summary>
    internal static class FrameRate
    {
        private const int k_FramesPerSecond = 60;

        public static void Apply()
        {
            Application.targetFrameRate = k_FramesPerSecond; // Android renders at 30 unless told otherwise
#if UNITY_ANDROID && !UNITY_EDITOR
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
            {
                using (activity)
                using (var window = activity.Call<AndroidJavaObject>("getWindow"))
                using (var attributes = window.Call<AndroidJavaObject>("getAttributes"))
                {
                    attributes.Set("preferredRefreshRate", (float)k_FramesPerSecond); // a wish; Android may ignore it
                    window.Call("setAttributes", attributes);
                }
            }));
#endif
        }
    }
}
