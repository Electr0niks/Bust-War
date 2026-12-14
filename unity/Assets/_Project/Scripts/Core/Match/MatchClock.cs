using BustWars.Core.Config;

namespace BustWars.Core.Match
{
    public enum MatchPhase
    {
        Preparation,
        Midgame,
        Tension,
        SuddenDeath
    }

    /// <summary>Match phases from the elapsed time since the match started (GDD section 3).</summary>
    public sealed class MatchClock
    {
        private readonly BalanceConfig _cfg;

        public MatchClock(BalanceConfig cfg)
        {
            _cfg = cfg;
        }

        public float ElapsedSec { get; private set; }
        public MatchPhase Phase => PhaseAt(ElapsedSec);

        public void Tick(float deltaSec) => ElapsedSec += deltaSec;

        public MatchPhase PhaseAt(float elapsedSec)
        {
            MatchConfig m = _cfg.match;
            if (elapsedSec < m.prepSec) return MatchPhase.Preparation;
            if (elapsedSec < m.tensionAtSec) return MatchPhase.Midgame;
            if (elapsedSec < m.suddenDeathAtSec) return MatchPhase.Tension;
            return MatchPhase.SuddenDeath;
        }

        /// <summary>Gold generators speed up from the tension phase on.</summary>
        public float GeneratorSpeedFactor =>
            Phase >= MatchPhase.Tension ? _cfg.economy.tensionGenFactor : 1f;

        public float RareSpawnIntervalSec =>
            Phase >= MatchPhase.Tension ? _cfg.economy.rareSpawnTensionSec : _cfg.economy.rareSpawnSec;

        /// <summary>The center barrier is up and generators are idle during preparation.</summary>
        public bool IsPreparation => Phase == MatchPhase.Preparation;
    }
}
