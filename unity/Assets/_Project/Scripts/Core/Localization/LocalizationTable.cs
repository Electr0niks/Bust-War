using System;
using System.Collections.Generic;
using System.Globalization;

namespace BustWars.Core.Localization
{
    /// <summary>One language file (Localization/fr.json, en.json). Array layout so Unity's JsonUtility can read it.</summary>
    [Serializable]
    public class LanguageFile
    {
        public string language;
        public LocalizedEntry[] entries = new LocalizedEntry[0];
    }

    [Serializable]
    public class LocalizedEntry
    {
        public string key;
        public string text;
    }

    /// <summary>
    /// Looks up UI texts by key. No player-facing text is ever written in code: it always goes through here.
    /// Falls back to the fallback language, then to the key itself so a missing text is visible, never a crash.
    /// </summary>
    public sealed class LocalizationTable
    {
        private readonly Dictionary<string, string> _texts = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _fallback = new Dictionary<string, string>();

        public LocalizationTable(LanguageFile current, LanguageFile fallback)
        {
            Language = current.language;
            Fill(_texts, current);
            if (fallback != null) Fill(_fallback, fallback);
        }

        public string Language { get; }

        public bool Has(string key) => _texts.ContainsKey(key);

        public string Get(string key)
        {
            if (_texts.TryGetValue(key, out string text)) return text;
            if (_fallback.TryGetValue(key, out text)) return text;
            return key;
        }

        /// <summary>Text with {0}, {1}… placeholders, e.g. "Il manque {0} or". Numbers follow the language (1,5 in French).</summary>
        public string Format(string key, params object[] args)
        {
            return string.Format(Culture, Get(key), args);
        }

        /// <summary>A number on its own, written as the language does.</summary>
        public string Number(float value, string format) => value.ToString(format, Culture);

        // GetCultureInfo caches the culture: no static field needed here.
        private CultureInfo Culture => Language == "fr" ? CultureInfo.GetCultureInfo("fr-FR") : CultureInfo.InvariantCulture;

        /// <summary>Convention for enums shown to players: "prefix.EnumValue", e.g. "placement.TooHigh".</summary>
        public static string KeyFor<TEnum>(string prefix, TEnum value) where TEnum : Enum
        {
            return prefix + "." + value;
        }

        private static void Fill(Dictionary<string, string> target, LanguageFile file)
        {
            foreach (LocalizedEntry e in file.entries)
            {
                if (!string.IsNullOrEmpty(e.key)) target[e.key] = e.text ?? "";
            }
        }
    }
}
