using BustWars.Core.Match;
using BustWars.Game.Config;
using Unity.Scripting.LifecycleManagement;

namespace BustWars.Game.UI
{
    /// <summary>
    /// The tips shown by the connection screen and the HUD, from one shuffled deck so both never repeat each
    /// other. Texts come from the language files, numbers from balance.json (Core/Match/Tips).
    /// </summary>
    [NoAutoStaticsCleanup] // Reset by ResetStatics below.
    public static class TipFeed
    {
        private static TipDeck _deck;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _deck = null;

        /// <summary>How long a tip stays on screen (balance.json, match.tipEverySec).</summary>
        public static float EverySec => BalanceLoader.Current != null ? UnityEngine.Mathf.Max(2f, BalanceLoader.Current.match.tipEverySec) : 8f;

        /// <summary>The next tip, ready to show ("Astuce : …"); empty without config or texts.</summary>
        public static string Next()
        {
            if (BalanceLoader.Current == null || Localizer.Table == null) return string.Empty;
            _deck ??= new TipDeck(Tips.All(BalanceLoader.Current), new System.Random());
            Tip tip = _deck.Next();
            return $"<color=#FFD84D>{Localizer.Get("tip.title")}</color>   {Localizer.Table.Format(tip.Key, tip.Args)}";
        }
    }
}
