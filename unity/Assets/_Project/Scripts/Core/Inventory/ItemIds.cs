namespace BustWars.Core.Inventory
{
    /// <summary>Item identifiers and the stacking rule: everything stacks except weapons (GDD section 4).</summary>
    public static class ItemIds
    {
        public const string Gold = "gold";
        public const string Arrow = "arrow";
        public const string Brick = "brick";
        public const string Crate = "crate";
        public const string Plank = "plank";
        public const string Fan = "fan";
        public const string StoneWall = "stoneWall";
        public const string TeamDoor = "teamDoor";
        public const string SlipperyFloor = "slipperyFloor";
        public const string Trampoline = "trampoline";
        public const string GlassBell = "glassBell";
        public const string SafetyNet = "safetyNet";
        public const string Platform = "platform";
        public const string Ramp = "ramp";

        public const string Bat = "bat";
        public const string Mallet = "mallet";
        public const string Pickaxe = "pickaxe";
        public const string Bow = "bow";
        public const string Bomb = "bomb";
        public const string BowlingBall = "bowlingBall";
        public const string Magnet = "magnet";
        public const string SwapBall = "swapBall";

        // No static collection: Unity 6.7 requires a cleanup attribute on static fields (UAL0010),
        // and Core must stay free of UnityEngine.
        public static bool IsWeapon(string itemId)
        {
            switch (itemId)
            {
                case Bat:
                case Mallet:
                case Pickaxe:
                case Bow:
                case Bomb:
                case BowlingBall:
                case Magnet:
                case SwapBall:
                    return true;
                default:
                    return false;
            }
        }
        public static bool IsStackable(string itemId) => !IsWeapon(itemId);

        /// <summary>Rare items used with a left click from the hand: the bowling ball is rolled, the magnet switched on.</summary>
        public static bool IsUsedOnClick(string itemId) => itemId == BowlingBall || itemId == Magnet;

        /// <summary>Pieces placed with a left click (GDD section 9). The plank is still thrown with the right button.</summary>
        public static bool IsPlaceable(string itemId) =>
            itemId == Plank || itemId == StoneWall || itemId == Platform || itemId == Ramp
            || itemId == TeamDoor || itemId == SlipperyFloor || itemId == Trampoline || itemId == Fan
            || itemId == GlassBell || itemId == SafetyNet;

        /// <summary>Rare items of the center pedestal (GDD section 7).</summary>
        public static bool IsRare(string itemId) => itemId == Bomb || itemId == BowlingBall || itemId == Magnet || itemId == SwapBall;

        /// <summary>Objects that leave the hand as a physical projectile (crate, plank, brick; bomb and swap ball, M3).</summary>
        public static bool IsThrowable(string itemId)
        {
            switch (itemId)
            {
                case Crate:
                case Plank:
                case Brick:
                case Bomb:
                case SwapBall:
                    return true;
                default:
                    return false;
            }
        }
    }
}
