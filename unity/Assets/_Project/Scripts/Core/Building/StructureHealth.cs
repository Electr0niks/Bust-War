using BustWars.Core.Config;

namespace BustWars.Core.Building
{
    /// <summary>Every placeable piece (GDD section 9).</summary>
    public enum StructureKind
    {
        Plank,
        StoneWall,
        TeamDoor,
        SlipperyFloor,
        Trampoline,
        GlassBell,
        SafetyNet,
        Fan,
        Platform,
        Ramp
    }

    /// <summary>What hit a structure. Bombs hit everything in their radius.</summary>
    public enum DamageSource
    {
        Hand,
        Bat,
        Mallet,
        Pickaxe,
        Arrow,
        Brick,
        Crate,
        Bomb,
        BowlingBall
    }

    public static class StructureRules
    {
        public static float MaxHp(BalanceConfig cfg, StructureKind kind)
        {
            StructureHpConfig hp = cfg.structureHp;
            switch (kind)
            {
                case StructureKind.Plank: return hp.plank;
                case StructureKind.StoneWall: return hp.stoneWall;
                case StructureKind.TeamDoor: return hp.teamDoor;
                case StructureKind.SlipperyFloor: return hp.slipperyFloor;
                case StructureKind.Trampoline: return hp.trampoline;
                case StructureKind.GlassBell: return hp.glassBell;
                case StructureKind.SafetyNet: return hp.safetyNet;
                case StructureKind.Fan: return hp.fan;
                case StructureKind.Platform: return hp.platform;
                default: return hp.ramp;
            }
        }

        /// <summary>A melee swing with this item in hand (anything that is not a melee weapon hits as the hand).</summary>
        public static DamageSource MeleeSource(string itemId)
        {
            switch (itemId)
            {
                case Inventory.ItemIds.Bat: return DamageSource.Bat;
                case Inventory.ItemIds.Mallet: return DamageSource.Mallet;
                case Inventory.ItemIds.Pickaxe: return DamageSource.Pickaxe;
                default: return DamageSource.Hand;
            }
        }

        /// <summary>A thrown object that damages pieces (crate or brick), false for anything else.</summary>
        public static bool ThrownSource(string itemId, out DamageSource source)
        {
            source = itemId == Inventory.ItemIds.Brick ? DamageSource.Brick : DamageSource.Crate;
            return itemId == Inventory.ItemIds.Brick || itemId == Inventory.ItemIds.Crate;
        }

        /// <summary>Fraction of resistance left, 0..1 (cracks show it).</summary>
        public static float Fraction(BalanceConfig cfg, StructureKind kind, float hp)
        {
            float max = MaxHp(cfg, kind);
            return max <= 0f ? 0f : System.Math.Max(0f, System.Math.Min(1f, hp / max));
        }

        public static float DamageFrom(BalanceConfig cfg, DamageSource source)
        {
            WeaponsConfig w = cfg.weapons;
            switch (source)
            {
                case DamageSource.Hand: return w.hand.structureDamage;
                case DamageSource.Bat: return w.bat.structureDamage;
                case DamageSource.Mallet: return w.mallet.structureDamage;
                case DamageSource.Pickaxe: return w.pickaxe.structureDamage;
                case DamageSource.Arrow: return w.bow.structureDamage;
                case DamageSource.Brick: return w.brick.structureDamage;
                case DamageSource.Crate: return w.crate.structureDamage;
                case DamageSource.Bomb: return w.bomb.structureDamage;
                default: return cfg.rareItems.bowlingBall.structureDamage;
            }
        }
    }

    /// <summary>Resistance points of one placed piece. Static while standing, debris once destroyed.</summary>
    public sealed class StructureHealth
    {
        private readonly BalanceConfig _cfg;

        public StructureHealth(BalanceConfig cfg, StructureKind kind)
        {
            _cfg = cfg;
            Kind = kind;
            Hp = StructureRules.MaxHp(cfg, kind);
        }

        public StructureKind Kind { get; }
        public float Hp { get; private set; }
        public bool IsDestroyed => Hp <= 0f;

        /// <summary>Returns true on the hit that destroys the piece.</summary>
        public bool ApplyHit(DamageSource source)
        {
            if (IsDestroyed) return false;
            Hp -= StructureRules.DamageFrom(_cfg, source);
            if (Hp < 0f) Hp = 0f;
            return IsDestroyed;
        }
    }
}
