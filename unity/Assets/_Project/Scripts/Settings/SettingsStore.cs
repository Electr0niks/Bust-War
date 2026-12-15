using System;
using BustWars.Core.Settings;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Settings
{
    /// <summary>
    /// Loads the player's settings once (PlayerPrefs, as JSON) and saves them when the settings panel closes.
    /// Gameplay scripts read Current directly; Changed tells the ones that apply a setting once (sound, screen).
    /// </summary>
    [NoAutoStaticsCleanup] // Reset by ResetStatics below.
    public static class SettingsStore
    {
        private const string PrefsKey = "BustWars.Settings";

        private static GameSettings _current;

        /// <summary>Raised after a setting changed (not saved yet).</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _current = null;
            Changed = null;
        }

        public static GameSettings Current => _current ??= Load();

        /// <summary>Call after changing a field of Current.</summary>
        public static void NotifyChanged()
        {
            Current.Sanitize();
            Changed?.Invoke();
        }

        public static void Save()
        {
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(Current));
            PlayerPrefs.Save();
        }

        private static GameSettings Load()
        {
            var settings = new GameSettings();
            string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
            {
                try { JsonUtility.FromJsonOverwrite(json, settings); }
                catch (ArgumentException) { settings = new GameSettings(); } // damaged save: back to defaults
            }
            settings.Sanitize();
            return settings;
        }
    }
}
