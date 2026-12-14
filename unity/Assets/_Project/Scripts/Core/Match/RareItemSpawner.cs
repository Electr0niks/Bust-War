using System;
using BustWars.Core.Config;

namespace BustWars.Core.Match
{
    /// <summary>
    /// Center rare item spawns (GDD section 7): one item from the pool at each interval.
    /// The timer only runs while the pedestal is empty, so items never pile up.
    /// </summary>
    public sealed class RareItemSpawner
    {
        private readonly string[] _pool;
        private readonly Random _random;
        private float _timerSec;

        public RareItemSpawner(BalanceConfig cfg, Random random)
        {
            _pool = cfg.rareItems.pool;
            _random = random;
        }

        /// <summary>Returns the item id to spawn this tick, or null.</summary>
        /// <param name="intervalSec">Current interval, from MatchClock.RareSpawnIntervalSec.</param>
        /// <param name="pedestalFree">False while the last item has not been picked up.</param>
        public string Tick(float deltaSec, float intervalSec, bool pedestalFree)
        {
            if (!pedestalFree || _pool.Length == 0) return null;
            _timerSec += deltaSec;
            if (_timerSec < intervalSec) return null;
            _timerSec = 0f;
            return _pool[_random.Next(_pool.Length)];
        }
    }
}
