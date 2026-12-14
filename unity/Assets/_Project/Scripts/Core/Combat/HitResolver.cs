using BustWars.Core.Config;

namespace BustWars.Core.Combat
{
    public enum HitZone
    {
        Body,
        Head
    }

    public readonly struct HitOutcome
    {
        public HitOutcome(float damage, float knockbackM)
        {
            Damage = damage;
            KnockbackM = knockbackM;
        }

        public float Damage { get; }
        public float KnockbackM { get; }
    }

    /// <summary>
    /// Host-side damage and knockback of a hit (GDD section 4, "skill" rules).
    /// Deterministic: the same hit always gives the same result.
    /// </summary>
    public static class HitResolver
    {
        /// <summary>
        /// Momentum bonus factor (1 = none). Uses the attacker's horizontal speed and, when falling,
        /// its downward speed: sprinting or dropping onto someone pushes harder. Rising speed never counts.
        /// </summary>
        public static float MomentumFactor(BalanceConfig cfg, float horizontalSpeed, float verticalSpeed)
        {
            float walk = cfg.movement.walkSpeed;
            float full = cfg.combat.momentumFullSpeed;
            if (full <= walk) return 1f;

            float down = verticalSpeed < 0f ? -verticalSpeed : 0f;
            float h = horizontalSpeed < 0f ? 0f : horizontalSpeed;
            float speed = (float)System.Math.Sqrt(h * h + down * down);

            float t = (speed - walk) / (full - walk);
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return 1f + t * cfg.combat.momentumMaxBonus;
        }

        public static HitOutcome Melee(BalanceConfig cfg, MeleeWeaponConfig weapon, HitZone zone,
            float attackerHorizontalSpeed, float attackerVerticalSpeed)
        {
            float damage = weapon.damage * ZoneFactor(cfg, zone);
            float knockback = weapon.knockbackM * MomentumFactor(cfg, attackerHorizontalSpeed, attackerVerticalSpeed);
            return new HitOutcome(damage, knockback);
        }

        /// <summary>Arrow damage grows linearly with the charge (0..1). Jumping changes nothing.</summary>
        public static HitOutcome Arrow(BalanceConfig cfg, float charge01, HitZone zone)
        {
            BowConfig bow = cfg.weapons.bow;
            if (charge01 < 0f) charge01 = 0f;
            if (charge01 > 1f) charge01 = 1f;
            float damage = (bow.damageMin + (bow.damageMax - bow.damageMin) * charge01) * ZoneFactor(cfg, zone);
            return new HitOutcome(damage, bow.knockbackM);
        }

        private static float ZoneFactor(BalanceConfig cfg, HitZone zone) =>
            zone == HitZone.Head ? cfg.combat.headshotMultiplier : 1f;
    }
}
