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

        public static bool Fullscreen => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;

        /// <summary>Saved resolution, or the current screen size when none is saved.</summary>
        public static Vector2Int Resolution => new Vector2Int(
            PlayerPrefs.GetInt(WidthKey, Screen.width),
            PlayerPrefs.GetInt(HeightKey, Screen.height));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySaved()
        {
            AudioListener.volume = Volume;
            if (PlayerPrefs.HasKey(WidthKey))
            {
                Screen.SetResolution(Resolution.x, Resolution.y, Fullscreen);
            }
            else if (PlayerPrefs.HasKey(FullscreenKey))
            {
                Screen.fullScreen = Fullscreen;
            }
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
            Screen.fullScreen = fullscreen;
            PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void SetResolution(int width, int height)
        {
            Screen.SetResolution(width, height, Fullscreen);
            PlayerPrefs.SetInt(WidthKey, width);
            PlayerPrefs.SetInt(HeightKey, height);
            PlayerPrefs.Save();
        }
    }
}
