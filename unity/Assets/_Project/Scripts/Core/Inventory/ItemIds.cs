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

        /// <summary>Objects that leave the hand as a physical projectile (M1: crate, plank, brick).</summary>
        public static bool IsThrowable(string itemId)
        {
            switch (itemId)
            {
                case Crate:
                case Plank:
                case Brick:
                    return true;
                default:
                    return false;
            }
        }
    }
}
