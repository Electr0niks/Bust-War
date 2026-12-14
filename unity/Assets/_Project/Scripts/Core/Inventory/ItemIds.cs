using System.Collections.Generic;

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

        private static readonly HashSet<string> Weapons = new HashSet<string>
        {
            Bat, Mallet, Pickaxe, Bow, Bomb, BowlingBall, Magnet, SwapBall
        };

        public static bool IsWeapon(string itemId) => Weapons.Contains(itemId);
        public static bool IsStackable(string itemId) => !IsWeapon(itemId);
    }
}
