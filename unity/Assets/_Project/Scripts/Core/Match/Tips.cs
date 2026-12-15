using System;
using System.Collections.Generic;
using BustWars.Core.Config;

namespace BustWars.Core.Match
{
    /// <summary>One short tip: a text key and the numbers it shows, taken from the balance file.</summary>
    public readonly struct Tip
    {
        public readonly string Key;
        public readonly object[] Args;

        public Tip(string key, params object[] args)
        {
            Key = key;
            Args = args;
        }
    }

    /// <summary>
    /// Short tips shown while connecting, in the lobby and during the preparation (GDD section 13, M6): they
    /// teach the game without a tutorial. Numbers come from balance.json so a tip never lies after tuning.
    /// Tips never name a key: keys can be remapped.
    /// </summary>
    public static class Tips
    {
        public static Tip[] All(BalanceConfig cfg)
        {
            BustConfig bust = cfg.bust;
            MeleeWeaponConfig pickaxe = cfg.weapons.pickaxe;
            MeleeWeaponConfig mallet = cfg.weapons.mallet;
            // Structure damage per second: the pickaxe is the demolition tool.
            double pickaxeVsMallet = (pickaxe.structureDamage / pickaxe.cooldownSec) / (mallet.structureDamage / mallet.cooldownSec);
            return new[]
            {
                new Tip("tip.pickaxe", Round(pickaxeVsMallet)),
                new Tip("tip.push", Round(bust.pushBackDegPerSec)),
                new Tip("tip.recover", Round(bust.recoverDelaySec)),
                new Tip("tip.malletTop", Round(bust.malletTopDeg), Round(bust.malletBaseDeg)),
                new Tip("tip.wedge"),
                new Tip("tip.safetyNet", Round(bust.safetyNetResetDeg)),
                new Tip("tip.glassBell"),
                new Tip("tip.reinforced", Round((1 - bust.reinforcedFactor) * 100)),
                new Tip("tip.suddenDeath", Round(cfg.match.suddenDeathAtSec / 60f), Round(bust.suddenDeathFactor)),
                new Tip("tip.headshot", cfg.combat.headshotMultiplier),
                new Tip("tip.momentum", Round(cfg.combat.momentumMaxBonus * 100)),
                new Tip("tip.crouch"),
                new Tip("tip.void"),
                new Tip("tip.teammates"),
                new Tip("tip.detour"),
                new Tip("tip.climb"),
                new Tip("tip.gold"),
                new Tip("tip.rare", Round(cfg.economy.rareSpawnSec)),
                new Tip("tip.chargedThrow"),
            };
        }

        private static int Round(double value) => (int)System.Math.Round(value, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Deals tips in a shuffled order: every tip once before any comes back, and never the same tip twice in a row.
    /// </summary>
    public sealed class TipDeck
    {
        private readonly Tip[] _tips;
        private readonly Random _random;
        private readonly List<int> _order = new List<int>();
        private int _last = -1;

        public TipDeck(Tip[] tips, Random random)
        {
            if (tips == null || tips.Length == 0) throw new ArgumentException("A deck needs at least one tip.", nameof(tips));
            _tips = tips;
            _random = random;
        }

        public Tip Next()
        {
            if (_order.Count == 0) Shuffle();
            int index = _order[_order.Count - 1];
            _order.RemoveAt(_order.Count - 1);
            _last = index;
            return _tips[index];
        }

        private void Shuffle()
        {
            for (int i = 0; i < _tips.Length; i++) _order.Add(i);
            for (int i = _order.Count - 1; i > 0; i--)
            {
                int j = _random.Next(i + 1);
                (_order[i], _order[j]) = (_order[j], _order[i]);
            }
            // The next tip is the last item: never repeat the one just shown across two rounds.
            if (_order.Count > 1 && _order[_order.Count - 1] == _last)
                (_order[0], _order[_order.Count - 1]) = (_order[_order.Count - 1], _order[0]);
        }
    }
}
