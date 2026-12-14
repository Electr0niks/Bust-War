using BustWars.Core.Config;

namespace BustWars.Core.Inventory
{
    /// <summary>
    /// Throwing (M1 step 6): left click throws at the minimum speed, holding right click charges up to
    /// the maximum. No aim assist and no randomness: the same charge always gives the same throw.
    /// </summary>
    public static class ThrowRules
    {
        /// <summary>0..1 charge after holding the charge button for heldSec.</summary>
        public static float ChargeFraction(ThrowingConfig cfg, float heldSec)
        {
            if (cfg.chargeSec <= 0f || heldSec <= 0f) return heldSec > 0f ? 1f : 0f;
            float c = heldSec / cfg.chargeSec;
            return c > 1f ? 1f : c;
        }

        /// <summary>Launch speed in m/s for a 0..1 charge.</summary>
        public static float Speed(ThrowingConfig cfg, float charge01)
        {
            float c = charge01 < 0f ? 0f : charge01 > 1f ? 1f : charge01;
            return cfg.minSpeed + (cfg.maxSpeed - cfg.minSpeed) * c;
        }
    }
}
