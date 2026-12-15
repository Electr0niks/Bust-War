using BustWars.Core.Localization;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.UI
{
    /// <summary>
    /// Loads the text tables (Localization/fr.json and en.json) once at startup: the language chosen in the
    /// settings, else French when the system is in French and English otherwise (applied at the next launch).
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
            bool useFrench = chosen == "fr" || (chosen == "" && Application.systemLanguage == SystemLanguage.French);
            Table = new LocalizationTable(useFrench ? fr : en, en);
        }
    }
}
