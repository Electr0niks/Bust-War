using BustWars.Core.Config;

namespace BustWars.Core.Bust
{
    /// <summary>Bustus facial expression, derived from the tilt (GDD section 11.1).</summary>
    public enum BustMood
    {
        Haughty,
        Worried,
        Panicked,
        Terrified,
        Fallen
    }

    public static class BustMoodRules
    {
        /// <summary>Each client computes the mood from the tilt it already receives: no extra sync.</summary>
        public static BustMood FromAngle(BustConfig cfg, float angleDeg, bool hasFallen)
        {
            if (hasFallen) return BustMood.Fallen;
            float[] t = cfg.moodThresholdsDeg;
            if (t.Length < 3) return BustMood.Haughty;
            if (angleDeg < t[0]) return BustMood.Haughty;
            if (angleDeg < t[1]) return BustMood.Worried;
            if (angleDeg < t[2]) return BustMood.Panicked;
            return BustMood.Terrified;
        }
    }
}
