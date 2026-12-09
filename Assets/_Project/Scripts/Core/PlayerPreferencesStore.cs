using UnityEngine;

namespace WaterParty.Core
{
    public static class PlayerPreferencesStore
    {
        public static string PlayerName
        {
            get => PlayerPrefs.GetString("WP_Name", "Oyuncu");
            set { PlayerPrefs.SetString("WP_Name", string.IsNullOrWhiteSpace(value) ? "Oyuncu" : value.Trim()); PlayerPrefs.Save(); }
        }

        public static int SelectedTeam
        {
            get => PlayerPrefs.GetInt("WP_Team", 0);
            set { PlayerPrefs.SetInt("WP_Team", Mathf.Clamp(value, 0, 1)); PlayerPrefs.Save(); }
        }

        public static int SelectedMascot
        {
            get => PlayerPrefs.GetInt("WP_Mascot", 0);
            set { PlayerPrefs.SetInt("WP_Mascot", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int SelectedArena
        {
            get => PlayerPrefs.GetInt("WP_Arena", 0);
            set { PlayerPrefs.SetInt("WP_Arena", Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
        }

        public static string JoinIp
        {
            get => PlayerPrefs.GetString("WP_JoinIp", "127.0.0.1");
            set { PlayerPrefs.SetString("WP_JoinIp", string.IsNullOrWhiteSpace(value) ? "127.0.0.1" : value.Trim()); PlayerPrefs.Save(); }
        }

        public static float MouseSensitivity
        {
            get => PlayerPrefs.GetFloat("WP_Sens", 1.0f);
            set { PlayerPrefs.SetFloat("WP_Sens", Mathf.Clamp(value, 0.2f, 3.0f)); PlayerPrefs.Save(); }
        }

        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat("WP_Vol", 0.85f);
            set
            {
                float v = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat("WP_Vol", v);
                PlayerPrefs.Save();
                AudioListener.volume = v;
            }
        }
    }
}