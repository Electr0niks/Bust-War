using System.Collections.Generic;
using BustWars.Core.Config;

namespace BustWars.Core.Match
{
    /// <summary>Why the host cannot launch the match yet (shown in the lobby).</summary>
    public enum LaunchCheck
    {
        Ok,
        TeamEmpty,      // each team needs at least one player
        TeamTooBig,     // a team has more players than the format allows
        NotReady        // someone has not clicked "Prêt"
    }

    /// <summary>
    /// The lobby (docs/UI.md): teams of up to N players (1v1, 2v2 or 3v3, chosen by the host), players pick
    /// their side, everyone says they are ready, then the host launches. Teams may be uneven within the format.
    /// </summary>
    public static class LobbyRules
    {
        public static int ClampTeamSize(BalanceConfig cfg, int teamSize) =>
            System.Math.Max(1, System.Math.Min(cfg.match.maxTeamSize, teamSize));

        /// <summary>A newcomer joins the smaller team (blue on a tie).</summary>
        public static Team AutoTeam(int blue, int orange) => orange < blue ? Team.Orange : Team.Blue;

        /// <summary>A player can move to a team that still has room.</summary>
        public static bool CanSwitchTo(int playersInTarget, int teamSize) => playersInTarget < teamSize;

        public static LaunchCheck CanLaunch(int blue, int orange, int teamSize, bool everyoneReady)
        {
            if (blue == 0 || orange == 0) return LaunchCheck.TeamEmpty;
            if (blue > teamSize || orange > teamSize) return LaunchCheck.TeamTooBig;
            return everyoneReady ? LaunchCheck.Ok : LaunchCheck.NotReady;
        }

        /// <summary>
        /// "Revanche, équipes mélangées" (GDD section 3): random teams, as even as possible (sizes differ by at most one).
        /// </summary>
        public static Team[] Shuffle(int players, System.Random random)
        {
            var order = new List<int>(players);
            for (int i = 0; i < players; i++) order.Add(i);
            for (int i = players - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            var teams = new Team[players];
            bool blueFirst = random.Next(2) == 0; // with an odd count, either side may get the extra player
            for (int k = 0; k < players; k++)
                teams[order[k]] = (k % 2 == 0) == blueFirst ? Team.Blue : Team.Orange;
            return teams;
        }
    }
}
