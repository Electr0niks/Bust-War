using BustWars.Core.Localization;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.UI
{
    /// <summary>
    /// Loads the text tables (Localization/fr.json and en.json) once at startup: the language chosen in the
    /// settings, else French when Steam is in French (or Windows, without Steam) and English otherwise.
    /// A change applies at the next launch.
    /// Missing keys fall back to English (GDD: French and English at launch).
    /// </summary>
    [DefaultExecutionOrder(-990)]
    [NoAutoStaticsCleanup] // Table is reset by ResetStatics below.
    public sealed class Localizer : MonoBehaviour
    {
        [SerializeField] private TextAsset french;
        [SerializeField] private TextAsset english;

        public static LocalizationTable Table { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Table = null;

        /// <summary>A number written the way the game's language writes it.</summary>
        public static string Number(float value, string format) => Table != null ? Table.Number(value, format) : value.ToString(format);

        /// <summary>Text for a key, or the key itself when no table is loaded (never null).</summary>
        public static string Get(string key) => Table != null ? Table.Get(key) : key;

        private void Awake()
        {
            if (french == null || english == null)
            {
                Debug.LogError("Localizer: drag fr.json and en.json into the fields.", this);
                return;
            }
            var en = JsonUtility.FromJson<LanguageFile>(english.text);
            var fr = JsonUtility.FromJson<LanguageFile>(french.text);
            string chosen = Settings.SettingsStore.Current.language; // "" = automatic
            string steam = Network.SteamSession.Language;
            bool automaticFrench = steam.Length > 0 ? steam == "french" : Application.systemLanguage == SystemLanguage.French;
            bool useFrench = chosen == "fr" || (chosen == "" && automaticFrench);
            Table = new LocalizationTable(useFrench ? fr : en, en);
        }
    }
}
