using BustWars.Core.Bust;
using BustWars.Core.Config;
using BustWars.Core.Inventory;

namespace BustWars.Core.Combat
{
    /// <summary>
    /// Which weapon an item is and what its hits do (GDD section 6). Anything that is not a melee weapon or
    /// the bow is used as a bare hand (left click punches), unless it can be thrown.
    /// </summary>
    public static class WeaponRules
    {
        public static bool IsMelee(string itemId) =>
            itemId == ItemIds.Pickaxe || itemId == ItemIds.Bat || itemId == ItemIds.Mallet;

        /// <summary>The melee stats used when this item is in hand: its own, or the bare hand's.</summary>
        public static MeleeWeaponConfig Melee(BalanceConfig cfg, string itemId)
        {
            switch (itemId)
            {
                case ItemIds.Pickaxe: return cfg.weapons.pickaxe;
                case ItemIds.Bat: return cfg.weapons.bat;
                case ItemIds.Mallet: return cfg.weapons.mallet;
                default: return cfg.weapons.hand;
            }
        }

        /// <summary>
        /// The effect of a melee hit on a bust: only heavy hits really move it (GDD section 5). The pickaxe is a
        /// demolition tool and does nothing to busts. Returns false when the hit has no effect.
        /// </summary>
        /// <param name="upperHalf">True when the hit lands on the top half of the bust (mallet on the head).</param>
        public static bool BustHit(string itemId, bool upperHalf, out BustHitKind kind)
        {
            switch (itemId)
            {
                case ItemIds.Mallet:
                    kind = upperHalf ? BustHitKind.MalletTop : BustHitKind.MalletBase;
                    return true;
                case ItemIds.Bat:
                    kind = BustHitKind.Light;
                    return true;
                case ItemIds.Pickaxe:
                    kind = BustHitKind.Hand;
                    return false;
                default:
                    kind = BustHitKind.Hand;
                    return true;
            }
        }

        /// <summary>Arrow speed for a charge (0..1): a quick shot flies slower and drops sooner.</summary>
        public static float ArrowSpeed(BalanceConfig cfg, float charge01)
        {
            BowConfig bow = cfg.weapons.bow;
            if (charge01 < 0f) charge01 = 0f;
            if (charge01 > 1f) charge01 = 1f;
            return bow.arrowSpeedMin + (bow.arrowSpeedMax - bow.arrowSpeedMin) * charge01;
        }

        /// <summary>Bow draw: 0 when the button goes down, 1 after chargeSec. Same on the ground and in the air.</summary>
        public static float BowCharge(BalanceConfig cfg, float heldSec)
        {
            float full = cfg.weapons.bow.chargeSec;
            if (full <= 0f) return 1f;
            float c = heldSec / full;
            return c < 0f ? 0f : c > 1f ? 1f : c;
        }
    }
}
