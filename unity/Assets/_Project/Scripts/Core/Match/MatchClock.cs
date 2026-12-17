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

        /// <summary>A bust fell: the match is over and the clock stops.</summary>
        public bool IsOver { get; private set; }

        /// <summary>The team whose enemy bust fell first (only meaningful once <see cref="IsOver"/>).</summary>
        public Team Winner { get; private set; }

        public void Tick(float deltaSec)
        {
            if (!IsOver && deltaSec > 0f) ElapsedSec += deltaSec;
        }

        /// <summary>A team's bust fell: the other team wins. Only the first fall counts.</summary>
        public bool EndWithFallOf(Team fallenBust)
        {
            if (IsOver) return false;
            IsOver = true;
            Winner = fallenBust == Team.Blue ? Team.Orange : Team.Blue;
            return true;
        }

        /// <summary>Rematch: back to the start of the preparation.</summary>
        public void Restart()
        {
            ElapsedSec = 0f;
            IsOver = false;
            Winner = Team.Blue;
        }

        /// <summary>Online clients follow the host's clock.</summary>
        public void Follow(float elapsedSec, bool isOver, Team winner)
        {
            ElapsedSec = System.Math.Max(0f, elapsedSec);
            IsOver = isOver;
            Winner = winner;
        }

        /// <summary>Seconds left in the preparation (0 once it is over).</summary>
        public float PreparationLeftSec => System.Math.Max(0f, _cfg.match.prepSec - ElapsedSec);

        /// <summary>When a phase starts, in seconds since the match started.</summary>
        public float StartOf(MatchPhase phase)
        {
            MatchConfig m = _cfg.match;
            switch (phase)
            {
                case MatchPhase.Midgame: return m.prepSec;
                case MatchPhase.Tension: return m.tensionAtSec;
                case MatchPhase.SuddenDeath: return m.suddenDeathAtSec;
                default: return 0f;
            }
        }

        /// <summary>Test and debug tool: jumps to the start of the next phase.</summary>
        public void SkipToNextPhase()
        {
            if (IsOver || Phase == MatchPhase.SuddenDeath) return;
            ElapsedSec = StartOf(Phase + 1);
        }

        /// <summary>Sudden death: the pedestals crumble (GDD section 3).</summary>
        public bool IsSuddenDeath => Phase == MatchPhase.SuddenDeath;

        public MatchPhase PhaseAt(float elapsedSec)
        {
            MatchConfig m = _cfg.match;
            if (elapsedSec < m.prepSec) return MatchPhase.Preparation;
            if (elapsedSec < m.tensionAtSec) return MatchPhase.Midgame;
            if (elapsedSec < m.suddenDeathAtSec) return MatchPhase.Tension;
            return MatchPhase.SuddenDeath;
        }

        /// <summary>Gold generators have their own speed in the preparation and speed up from the tension phase on.</summary>
        public float GeneratorSpeedFactor => Phase >= MatchPhase.Tension ? _cfg.economy.tensionGenFactor
            : IsPreparation ? _cfg.economy.prepGenFactor : 1f;

        public float RareSpawnIntervalSec =>
            Phase >= MatchPhase.Tension ? _cfg.economy.rareSpawnTensionSec : _cfg.economy.rareSpawnSec;

        /// <summary>
        /// The center barrier is up, launch pads are off, building stays in one's own base, and the center
        /// generator and rare items wait during preparation (GDD sections 3 and 10).
        /// </summary>
        public bool IsPreparation => Phase == MatchPhase.Preparation;
    }
}
