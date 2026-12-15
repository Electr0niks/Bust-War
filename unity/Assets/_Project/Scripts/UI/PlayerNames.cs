using BustWars.Game.Combat;
using BustWars.Game.Network;

namespace BustWars.Game.UI
{
    /// <summary>M5: the name shown for a player: their own (Steam), or "Joueur N".</summary>
    public static class PlayerNames
    {
        public static string Of(PlayerVitals player)
        {
            if (player == null) return string.Empty;
            var net = player.GetComponent<NetworkPlayer>();
            if (net != null && net.IsSpawned && !string.IsNullOrEmpty(net.PlayerName)) return net.PlayerName;
            int number = net != null && net.IsSpawned ? net.Number : 1;
            return Localizer.Table != null ? Localizer.Table.Format("player.numbered", number) : "#" + number;
        }
    }
}
