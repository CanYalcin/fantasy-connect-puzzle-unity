using Game.Core;
using Game.Runtime;
using Game.Runtime.Input;
using Game.Runtime.UI;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;

namespace Game.DevTools
{
    /// <summary>
    /// Developer panel, opened and closed by touching the top left corner. Only in the Dev build profile.
    /// It draws nothing while closed, so it does not disturb measurements.
    /// </summary>
    /// <remarks>OnGUI only draws here: it gets no touches with the Input System, so the panel tests them itself.</remarks>
    public sealed class DevPanel : MonoBehaviour
    {
        private const float k_CornerDp = 64;
        private const float k_BaselineDpi = 160;
        private const float k_RowHeight = 48;

        private static readonly Rect s_Panel = new Rect(8, 64, 210, 6 * k_RowHeight);

        private GameRoot m_Game;
        private AutoTapper m_Tapper;
        private float m_Clock;
        private int m_Frames;
        private float m_Fps;

        private static float DpScale => (Screen.dpi > 0 ? Screen.dpi : k_BaselineDpi) / k_BaselineDpi;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var game = FindAnyObjectByType<GameRoot>();
            if (game == null)
                return;
            var panel = game.gameObject.AddComponent<DevPanel>();
            panel.m_Game = game;
            panel.m_Tapper = game.gameObject.AddComponent<AutoTapper>();
            panel.m_Tapper.enabled = WasStartedWithTapping();
            panel.enabled = false;
            game.GetComponent<TapReader>().Tapped += panel.OnTapped;
        }

        /// <summary>Lets a measurement start without touching the phone: adb shell am start -n … --ez autotap true</summary>
        private static bool WasStartedWithTapping()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var intent = activity.Call<AndroidJavaObject>("getIntent");
            return intent.Call<bool>("getBooleanExtra", "autotap", false);
#else
            return false;
#endif
        }

        private void OnTapped(Vector2 screenPoint)
        {
            Rect safe = Screen.safeArea;
            var point = new Vector2(screenPoint.x - safe.xMin, safe.yMax - screenPoint.y) / DpScale;
            float fromMiddle = Mathf.Abs(point.x - safe.width / DpScale / 2); // the level number; both corners have buttons
            if (fromMiddle < k_CornerDp / 2 && point.y < k_CornerDp)
            {
                enabled = !enabled;
                m_Game.AcceptsTouches = !enabled;
            }
            else if (enabled && s_Panel.Contains(point))
            {
                Press((int)((point.y - s_Panel.y) / k_RowHeight));
            }
        }

        private void Press(int row)
        {
            switch (row)
            {
                case 2: m_Game.Open((m_Game.LevelIndex + m_Game.LevelCount - 1) % m_Game.LevelCount); break;
                case 3: m_Game.Open((m_Game.LevelIndex + 1) % m_Game.LevelCount); break;
                case 4: m_Tapper.enabled = !m_Tapper.enabled; break;
                case 5: m_Game.ResetProgress(); break;
            }
        }

        private void Update()
        {
            m_Clock += Time.unscaledDeltaTime;
            m_Frames++;
            if (m_Clock < 0.5f)
                return;
            m_Fps = m_Frames / m_Clock;
            m_Clock = 0;
            m_Frames = 0;
        }

        private void OnGUI()
        {
            Rect safe = Screen.safeArea;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.xMin, Screen.height - safe.yMax), Quaternion.identity, new Vector3(DpScale, DpScale, 1));
            DrawRow(0, $"{m_Fps:0.0} fps");
            DrawRow(1, $"{m_Game.Level.name}: {m_Game.LevelTime:0} s, {m_Game.Session.Taps} taps");
            DrawRow(2, "Previous level");
            DrawRow(3, "Next level");
            DrawRow(4, m_Tapper.enabled ? "Stop tapping" : "Tap by itself");
            DrawRow(5, "Reset progress");
        }

        private static void DrawRow(int row, string text)
        {
            var rect = new Rect(s_Panel.x, s_Panel.y + row * k_RowHeight, s_Panel.width, k_RowHeight - 2);
            GUI.Box(rect, GUIContent.none);
            GUI.Box(rect, text); // twice, so the board does not shine through
        }

        /// <summary>
        /// Turns random pieces eight times a second, so that performance runs are alike, and logs the averages.
        /// </summary>
        private sealed class AutoTapper : MonoBehaviour
        {
            private const float k_Interval = 0.125f;
            private const int k_Frames = 600;

            private float m_TapClock;
            private ProfilerRecorder m_MainThread;
            private ProfilerRecorder m_RenderThread;
            private long m_UsedMemory;
            private int m_FrameCount;

            private void OnEnable()
            {
                m_MainThread = ProfilerRecorder.StartNew(ProfilerCategory.Render, "CPU Main Thread Frame Time", k_Frames);
                m_RenderThread = ProfilerRecorder.StartNew(ProfilerCategory.Render, "CPU Render Thread Frame Time", k_Frames);
                m_UsedMemory = Profiler.GetMonoUsedSizeLong();
                m_FrameCount = 0;
            }

            private void OnDisable()
            {
                m_MainThread.Dispose();
                m_RenderThread.Dispose();
            }

            private static (double Average, long Largest) Read(ProfilerRecorder recorder)
            {
                double sum = 0;
                long largest = 0;
                for (int i = 0; i < recorder.Count; i++)
                {
                    long value = recorder.GetSample(i).Value;
                    sum += value;
                    largest = System.Math.Max(largest, value);
                }
                return (sum / System.Math.Max(1, recorder.Count), largest);
            }

            private void LogAverages()
            {
                (double main, long mainMax) = Read(m_MainThread);
                (double render, _) = Read(m_RenderThread);
                // The per-frame garbage and GPU counters report nothing on the test phone, so watch the heap grow
                // instead. It moves in steps of 4 KB, and this message accounts for some of it.
                long used = Profiler.GetMonoUsedSizeLong();
                Debug.Log($"PERF main {main / 1e6:0.0} ms (max {mainMax / 1e6:0.0}), render {render / 1e6:0.0} ms, heap {used - m_UsedMemory:+0;-0;0} B in {k_Frames} frames");
                m_UsedMemory = used;
            }

            private void Update()
            {
                if (++m_FrameCount % k_Frames == 0)
                    LogAverages();
                m_TapClock += Time.deltaTime;
                if (m_TapClock < k_Interval)
                    return;
                m_TapClock -= k_Interval;
                var shell = GetComponent<Shell>();
                if (shell.IsMenuShown)
                    shell.Play(); // measure the level, not the menu over it
                var game = GetComponent<GameRoot>();
                int cell;
                do
                    cell = Random.Range(0, game.Session.Board.Count);
                while (game.Session.Board[cell].Kind == CellKind.Empty);
                game.Tap(cell);
            }
        }
    }
}
