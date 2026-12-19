using DuckWash.Feedback;
using UnityEngine;

namespace DuckWash.Gameplay
{
    /// <summary>
    /// Mobile production defaults applied before the first frame:
    /// locks 60 FPS (Unity mobile defaults to 30), keeps the screen awake while washing,
    /// and restores saved mute/haptics preferences immediately.
    /// </summary>
    public static class MobileRuntimeConfig
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            AudioListener.volume = PlayerPrefs.GetInt("sound_on", 1) == 1 ? 1f : 0f;
            _ = Haptics.Enabled;
        }
    }
}
