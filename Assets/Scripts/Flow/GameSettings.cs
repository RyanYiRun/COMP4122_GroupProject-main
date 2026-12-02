using UnityEngine;

namespace COMP4122.Flow
{
    /// <summary>
    /// Player settings kept in PlayerPrefs and applied once at startup. Fullscreen and
    /// resolution only take effect in a build; the editor's Game view ignores them.
    /// </summary>
    public static class GameSettings
    {
        private const string VolumeKey = "settings.volume";
        private const string FullscreenKey = "settings.fullscreen";
        private const string WidthKey = "settings.width";
        private const string HeightKey = "settings.height";

        public static float Volume => PlayerPrefs.GetFloat(VolumeKey, 1f);

        // Screen.fullScreen is false for windowed-fullscreen on Windows, so the checkbox used
        // to read "off" in a build that was already fullscreen. The mode is the honest source.
        public static bool Fullscreen => PlayerPrefs.GetInt(
            FullscreenKey,
            Screen.fullScreenMode != FullScreenMode.Windowed ? 1 : 0) == 1;

        /// <summary>Saved resolution, or the current screen size when none is saved.</summary>
        public static Vector2Int Resolution => new Vector2Int(
            PlayerPrefs.GetInt(WidthKey, Screen.width),
            PlayerPrefs.GetInt(HeightKey, Screen.height));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySaved()
        {
            AudioListener.volume = Volume;
            if (Fullscreen)
            {
                // Fullscreen always takes the panel's native size. Reusing a saved window size
                // here is what produced a letterboxed, upscaled picture on a different monitor.
                ApplyNativeFullscreen();
            }
            else if (PlayerPrefs.HasKey(WidthKey))
            {
                Screen.SetResolution(Resolution.x, Resolution.y, FullScreenMode.Windowed);
            }
        }

        /// <summary>Sizes the window to the display and enters windowed fullscreen.</summary>
        private static void ApplyNativeFullscreen()
        {
            // systemWidth/Height is the panel's own size; Screen.currentResolution reports the
            // mode the engine is already in, which may be the small one we are trying to leave.
            Vector2Int native = NativeDisplaySize();
            Screen.SetResolution(native.x, native.y, FullScreenMode.FullScreenWindow);
            PlayerPrefs.SetInt(FullscreenKey, 1);
            PlayerPrefs.Save();
        }

        private static Vector2Int NativeDisplaySize()
        {
            int width = Display.main.systemWidth;
            int height = Display.main.systemHeight;
            if (width <= 0 || height <= 0)
            {
                Resolution fallback = Screen.currentResolution;
                width = fallback.width;
                height = fallback.height;
            }

            return new Vector2Int(width, height);
        }

        public static void SetVolume(float volume)
        {
            volume = Mathf.Clamp01(volume);
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat(VolumeKey, volume);
            PlayerPrefs.Save();
        }

        public static void SetFullscreen(bool fullscreen)
        {
            if (fullscreen)
            {
                ApplyNativeFullscreen();
            }
            else
            {
                Screen.fullScreenMode = FullScreenMode.Windowed;
            }

            PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void SetResolution(int width, int height)
        {
            if (Fullscreen)
            {
                ApplyNativeFullscreen();
            }
            else
            {
                Screen.SetResolution(width, height, FullScreenMode.Windowed);
            }

            PlayerPrefs.SetInt(WidthKey, width);
            PlayerPrefs.SetInt(HeightKey, height);
            PlayerPrefs.Save();
        }
    }
}
