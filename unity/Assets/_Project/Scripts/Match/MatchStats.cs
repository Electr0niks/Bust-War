using System.Collections.Generic;
using BustWars.Core.Match;
using BustWars.Game.Building;
using BustWars.Game.Bust;
using BustWars.Game.Combat;
using BustWars.Game.Network;
using Unity.Scripting.LifecycleManagement;

namespace BustWars.Game.Match
{
    /// <summary>
    /// M5: what each player did during the match, counted where the rules run (offline or host), for the
    /// end-of-match titles (GDD section 11.2). Nothing counts once the match is over.
    /// </summary>
    [NoAutoStaticsCleanup] // Stats is cleared by ResetStatics below.
    public static class MatchStats
    {
        private static readonly Dictionary<PlayerVitals, PlayerMatchStats> Stats = new Dictionary<PlayerVitals, PlayerMatchStats>();

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Stats.Clear();

        private static bool Counting =>
            Net.HasAuthority && (MatchDirector.Current == null
                || (!MatchDirector.Current.Clock.IsOver && !MatchDirector.Current.IsTrainingOrLobby));

        public static void Clear() => Stats.Clear();

        /// <summary>The counters of a player (created on first use).</summary>
        public static PlayerMatchStats For(PlayerVitals player)
        {
            if (!Stats.TryGetValue(player, out PlayerMatchStats s))
            {
                s = new PlayerMatchStats { PlayerId = "p" + Stats.Count };
                Stats.Add(player, s);
            }
            return s;
        }

        /// <summary>Every player still in the game, with their counters (a player who never did anything counts too).</summary>
        public static List<(PlayerVitals player, PlayerMatchStats stats)> Snapshot()
        {
            var list = new List<(PlayerVitals, PlayerMatchStats)>();
            foreach (PlayerVitals v in UnityEngine.Object.FindObjectsByType<PlayerVitals>())
                list.Add((v, For(v)));
            return list;
        }

        public static void BustHit(BustController bust, PlayerVitals by, float before, float after, bool fell)
        {
            if (by == null || !Counting || by.Team == bust.Team) return;
            PlayerMatchStats s = For(by);
            s.HitsGiven++;
            if (after > before) s.TiltDealtToEnemyBust += after - before;
            if (fell) s.GaveFinishingBlow = true;
        }

        public static void BustPushed(BustController bust, PlayerVitals by, float removedDeg)
        {
            if (by == null || !Counting || by.Team != bust.Team || removedDeg <= 0f) return;
            For(by).TiltRemovedFromOwnBust += removedDeg;
        }

        public static void PlayerHit(PlayerVitals target, PlayerVitals attacker)
        {
            if (attacker == null || attacker == target || !Counting) return;
            if (attacker.Team == target.Team) For(attacker).TeammatesPushed++;
            else For(attacker).HitsGiven++;
        }

        public static void FellIntoVoid(PlayerVitals victim, PlayerVitals pushedBy)
        {
            if (!Counting) return;
            For(victim).VoidFalls++;
            if (pushedBy != null && pushedBy != victim && pushedBy.Team != victim.Team) For(pushedBy).EnemiesKnockedIntoVoid++;
        }

        public static void PiecePlaced(PlayerVitals by)
        {
            if (by != null && Counting) For(by).PiecesPlaced++;
        }

        public static void PieceBroken(Structure piece, PlayerVitals by)
        {
            if (by == null || !Counting || piece.Team == by.Team) return;
            For(by).EnemyPiecesDestroyed++;
        }

        public static void GoldCollected(PlayerVitals by, int amount)
        {
            if (by != null && amount > 0 && Counting) For(by).GoldCollected += amount;
        }
    }
}
