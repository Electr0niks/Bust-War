using BustWars.Core.Inventory;
using UnityEngine;

namespace BustWars.Game.Player
{
    /// <summary>
    /// Who blocks whom. Players never block each other, and small objects on the ground (gold, weapons, arrows)
    /// never block players: each machine sees the others and the objects a little late, so a body bumping into them
    /// ended up elsewhere than on the host, and was pulled back many times per second. Hits are not concerned.
    /// </summary>
    public static class PhysicsLayers
    {
        // Named in the project settings (Tags and Layers).
        public const int Player = 8;
        public const int LooseItem = 9;

        /// <summary>Layers nobody stands on.</summary>
        public const int NotGround = (1 << Player) | (1 << LooseItem);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            Physics.IgnoreLayerCollision(Player, Player);
            Physics.IgnoreLayerCollision(Player, LooseItem);
        }

        /// <summary>Crates, planks and bricks stay solid (thrown, climbed on), like the rare objects.</summary>
        public static bool IsLoose(string itemId) => !ItemIds.IsThrowable(itemId) && !ItemIds.IsUsedOnClick(itemId);
    }
}
