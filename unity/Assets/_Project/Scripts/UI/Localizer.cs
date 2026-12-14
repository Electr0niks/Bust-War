using BustWars.Core.Localization;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.UI
{
    /// <summary>
    /// Loads the text tables (Localization/fr.json and en.json) once at startup. French when the system is
    /// in French, English otherwise; missing keys fall back to English (GDD: French and English at launch).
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
            bool useFrench = Application.systemLanguage == SystemLanguage.French;
            Table = new LocalizationTable(useFrench ? fr : en, en);
        }
    }
}
