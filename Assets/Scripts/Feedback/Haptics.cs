using UnityEngine;

namespace DuckWash.Feedback
{
    /// <summary>
    /// Short vibrations. Android uses VibrationEffect (API 26+, our minimum) for light, controllable taps.
    /// iOS only gets the strong pulse via Handheld.Vibrate until a native haptics plugin is added.
    /// Does nothing in the Editor.
    /// </summary>
    public static class Haptics
    {
        const string PrefKey = "haptics_on";

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(PrefKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static void Light()
        {
            if (!Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidVibrate(12, 60);
#endif
        }

        public static void Strong()
        {
            if (!Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidVibrate(45, 220);
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator;
        static AndroidJavaClass vibrationEffect;
        static bool initialized;

        static void AndroidVibrate(long milliseconds, int amplitude)
        {
            if (!initialized) InitAndroid();
            if (vibrator == null)
            {
                // Also makes Unity add the VIBRATE permission to the Android manifest.
                Handheld.Vibrate();
                return;
            }

            try
            {
                using AndroidJavaObject effect = vibrationEffect.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, amplitude);
                vibrator.Call("vibrate", effect);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"Haptics failed: {e.Message}");
                vibrator = null;
            }
        }

        static void InitAndroid()
        {
            initialized = true;
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                vibrationEffect = new AndroidJavaClass("android.os.VibrationEffect");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"Haptics unavailable: {e.Message}");
                vibrator = null;
            }
        }
#endif
    }
}
