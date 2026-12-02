using UnityEngine;

namespace Showrunner.UI
{
    /// <summary>Player settings shared by the main menu scene and the in-game UI (stored in PlayerPrefs).</summary>
    public static class GameSettings
    {
        public const string PrefSensitivity = "Showrunner.UI.Sensitivity";
        public const string PrefFov = "Showrunner.UI.Fov";
        public const string PrefVolume = "Showrunner.UI.Volume";
        public const string PrefAddress = "Showrunner.UI.Address";
        public const string PrefPort = "Showrunner.UI.Port";
        public const string PrefPlayerName = "Showrunner.UI.PlayerName";

        public static string PlayerName
        {
            get => PlayerPrefs.GetString(PrefPlayerName, "");
            set => PlayerPrefs.SetString(PrefPlayerName, value ?? "");
        }

        public const float DefaultSensitivity = 1f;
        public const float DefaultFov = 90f;
        public const float DefaultVolume = 1f;

        public static float Sensitivity
        {
            get => PlayerPrefs.GetFloat(PrefSensitivity, DefaultSensitivity);
            set => PlayerPrefs.SetFloat(PrefSensitivity, Mathf.Max(0.01f, value));
        }

        public static float Fov
        {
            get => PlayerPrefs.GetFloat(PrefFov, DefaultFov);
            set => PlayerPrefs.SetFloat(PrefFov, Mathf.Clamp(value, 60f, 120f));
        }

        public static float Volume
        {
            get => PlayerPrefs.GetFloat(PrefVolume, DefaultVolume);
            set
            {
                PlayerPrefs.SetFloat(PrefVolume, Mathf.Clamp01(value));
                AudioListener.volume = Mathf.Clamp01(value);
            }
        }

        public static string Address
        {
            get => PlayerPrefs.GetString(PrefAddress, "127.0.0.1");
            set => PlayerPrefs.SetString(PrefAddress, value);
        }

        public static ushort Port
        {
            get => (ushort)Mathf.Clamp(PlayerPrefs.GetInt(PrefPort, 7777), 1, ushort.MaxValue);
            set => PlayerPrefs.SetInt(PrefPort, value);
        }

        public static void Save() => PlayerPrefs.Save();

        public static void ResetToDefaults()
        {
            Sensitivity = DefaultSensitivity;
            Fov = DefaultFov;
            Volume = DefaultVolume;
            Save();
        }
    }
}
