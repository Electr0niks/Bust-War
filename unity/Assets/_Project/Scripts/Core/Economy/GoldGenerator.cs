using System;
using BustWars.Core.Config;

namespace BustWars.Core.Economy
{
    /// <summary>
    /// Spawns physical gold coins at a fixed rhythm (GDD section 8). Host-side:
    /// Tick returns how many coins to spawn this frame.
    /// </summary>
    public sealed class GoldGenerator
    {
        private float _accumulatorSec;

        public GoldGenerator(float intervalSec)
        {
            IntervalSec = intervalSec;
        }

        public float IntervalSec { get; private set; }

        /// <summary>Base generator: same gold per player whatever the team size.</summary>
        public static GoldGenerator ForBase(BalanceConfig cfg, int teamSize, bool upgraded)
        {
            return new GoldGenerator(BaseInterval(cfg, teamSize, upgraded));
        }

        /// <summary>Center generator: faster than a 2v2 base generator, same in every format.</summary>
        public static GoldGenerator ForCenter(BalanceConfig cfg)
        {
            float twoVsTwoBase = BaseInterval(cfg, 2, false);
            return new GoldGenerator(twoVsTwoBase / cfg.economy.centerGenSpeedFactor);
        }

        public static float BaseInterval(BalanceConfig cfg, int teamSize, bool upgraded)
        {
            if (teamSize <= 0) throw new ArgumentOutOfRangeException(nameof(teamSize));
            float interval = cfg.economy.baseGenIntervalPerPlayerSec / teamSize;
            return upgraded ? interval / cfg.economy.baseGenUpgradeFactor : interval;
        }

        public void SetInterval(float intervalSec) => IntervalSec = intervalSec;

        /// <param name="speedFactor">Phase multiplier (1, or the tension factor).</param>
        public int Tick(float deltaSec, float speedFactor)
        {
            if (IntervalSec <= 0f) return 0;
            _accumulatorSec += deltaSec * speedFactor;
            int coins = (int)(_accumulatorSec / IntervalSec);
            _accumulatorSec -= coins * IntervalSec;
            return coins;
        }
    }
}
