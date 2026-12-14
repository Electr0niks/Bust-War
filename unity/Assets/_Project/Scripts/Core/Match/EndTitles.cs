using System.Collections.Generic;

namespace BustWars.Core.Match
{
    /// <summary>Funny end-of-match titles (GDD section 11.2). Display names live in the UI.</summary>
    public enum EndTitle
    {
        FinishingBlow,      // "Coup de grâce"
        TravelAgent,        // "Agent de voyage"
        SkydiverNoChute,    // "Parachutiste sans parachute"
        BustusPhysio,       // "Kiné de Bustus"
        Sculptor,           // "Sculpteur"
        Architect,          // "Architecte"
        Demolisher,         // "Démolisseur"
        Banker,             // "Banquier"
        DubiousFriend,      // "Ami douteux"
        Pacifist            // "Pacifiste"
    }

    /// <summary>Per-player counters, filled by the host during the match.</summary>
    public sealed class PlayerMatchStats
    {
        public string PlayerId;
        public bool GaveFinishingBlow;
        public int EnemiesKnockedIntoVoid;
        public int VoidFalls;
        public float TiltRemovedFromOwnBust;
        public float TiltDealtToEnemyBust;
        public int PiecesPlaced;
        public int EnemyPiecesDestroyed;
        public int GoldCollected;
        public int TeammatesPushed;
        public int HitsGiven;
    }

    public readonly struct AwardedTitle
    {
        public readonly string PlayerId;
        public readonly EndTitle Title;

        public AwardedTitle(string playerId, EndTitle title)
        {
            PlayerId = playerId;
            Title = title;
        }
    }

    public static class EndTitles
    {
        /// <summary>
        /// Picks up to <paramref name="count"/> titles, at most one per player. The finishing blow
        /// always comes first; other titles are ranked by how far the winner stands above the average.
        /// </summary>
        public static List<AwardedTitle> Pick(IReadOnlyList<PlayerMatchStats> players, int count)
        {
            var result = new List<AwardedTitle>();
            var titled = new HashSet<string>();

            foreach (PlayerMatchStats p in players)
            {
                if (!p.GaveFinishingBlow) continue;
                Award(result, titled, p.PlayerId, EndTitle.FinishingBlow);
                break;
            }

            var candidates = new List<(float score, int order, string playerId, EndTitle title)>();
            AddMax(candidates, players, EndTitle.TravelAgent, s => s.EnemiesKnockedIntoVoid);
            AddMax(candidates, players, EndTitle.SkydiverNoChute, s => s.VoidFalls);
            AddMax(candidates, players, EndTitle.BustusPhysio, s => s.TiltRemovedFromOwnBust);
            AddMax(candidates, players, EndTitle.Sculptor, s => s.TiltDealtToEnemyBust);
            AddMax(candidates, players, EndTitle.Architect, s => s.PiecesPlaced);
            AddMax(candidates, players, EndTitle.Demolisher, s => s.EnemyPiecesDestroyed);
            AddMax(candidates, players, EndTitle.Banker, s => s.GoldCollected);
            AddMax(candidates, players, EndTitle.DubiousFriend, s => s.TeammatesPushed);
            AddPacifist(candidates, players);

            // Highest score first; on a tie, keep the declaration order above.
            candidates.Sort((a, b) => a.score != b.score ? b.score.CompareTo(a.score) : a.order.CompareTo(b.order));

            foreach (var c in candidates)
            {
                if (result.Count >= count) break;
                if (!titled.Contains(c.playerId)) Award(result, titled, c.playerId, c.title);
            }
            return result;
        }

        private static void Award(List<AwardedTitle> result, HashSet<string> titled, string playerId, EndTitle title)
        {
            result.Add(new AwardedTitle(playerId, title));
            titled.Add(playerId);
        }

        private static void AddMax(
            List<(float, int, string, EndTitle)> candidates,
            IReadOnlyList<PlayerMatchStats> players,
            EndTitle title,
            System.Func<PlayerMatchStats, float> stat)
        {
            if (players.Count == 0) return;
            PlayerMatchStats best = null;
            float bestValue = 0f, sum = 0f;
            foreach (PlayerMatchStats p in players)
            {
                float v = stat(p);
                sum += v;
                if (v > bestValue)
                {
                    bestValue = v;
                    best = p;
                }
            }
            if (best == null) return; // nobody did it: no title
            float average = sum / players.Count;
            candidates.Add((bestValue / average, candidates.Count, best.PlayerId, title));
        }

        private static void AddPacifist(List<(float, int, string, EndTitle)> candidates, IReadOnlyList<PlayerMatchStats> players)
        {
            if (players.Count < 2) return;
            PlayerMatchStats calmest = players[0];
            float sum = 0f;
            foreach (PlayerMatchStats p in players)
            {
                sum += p.HitsGiven;
                if (p.HitsGiven < calmest.HitsGiven) calmest = p;
            }
            float average = sum / players.Count;
            if (average <= 0f) return;
            candidates.Add((average / (calmest.HitsGiven + 1f), candidates.Count, calmest.PlayerId, EndTitle.Pacifist));
        }
    }
}
