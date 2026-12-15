using System.Collections.Generic;
using BustWars.Core.Config;
using BustWars.Core.Math;

namespace BustWars.Core.Building
{
    public enum PlacementResult
    {
        Ok,
        TooCloseToProtectedPoint,  // spawn, shop or launch pad
        TooHigh,
        TeamPieceLimitReached,
        OutsideOwnBaseDuringPreparation,
        Blocked,                   // something in the way (player, bust, another piece): checked by the game
        NotNearOwnBust,            // a glass bell or safety net goes on the builder's own bust, from close by
        PlayerInTheWay             // a player stands where the glass bell would go: checked by the game
    }

    /// <summary>
    /// The only limits on building (GDD sections 9 and 10). Anything else is allowed,
    /// including building on enemy pieces and around the enemy bust.
    /// </summary>
    public static class PlacementRules
    {
        /// <param name="position">Ground position of the piece.</param>
        /// <param name="heightM">Height of the piece's top above the islands' ground (Y = 0).</param>
        /// <param name="teamPiecesPlaced">Pieces this team currently has standing.</param>
        /// <param name="isPreparation">True during the preparation phase.</param>
        /// <param name="insideOwnBase">True when the position is on the builder's own base island.</param>
        /// <param name="protectedPoints">Spawn points, shops and launch pads of both teams.</param>
        public static PlacementResult Check(
            BalanceConfig cfg,
            FlatVector position,
            float heightM,
            int teamPiecesPlaced,
            bool isPreparation,
            bool insideOwnBase,
            IEnumerable<FlatVector> protectedPoints)
        {
            BuildingConfig b = cfg.building;

            if (teamPiecesPlaced >= b.maxPiecesPerTeam) return PlacementResult.TeamPieceLimitReached;
            if (isPreparation && !insideOwnBase) return PlacementResult.OutsideOwnBaseDuringPreparation;
            if (heightM > b.maxHeightM) return PlacementResult.TooHigh;

            foreach (FlatVector point in protectedPoints)
            {
                if ((position - point).Magnitude < b.noBuildRadiusM)
                {
                    return PlacementResult.TooCloseToProtectedPoint;
                }
            }
            return PlacementResult.Ok;
        }
    }
}
