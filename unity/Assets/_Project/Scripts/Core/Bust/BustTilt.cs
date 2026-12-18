using System.Collections.Generic;
using BustWars.Core.Config;
using BustWars.Core.Math;

namespace BustWars.Core.Bust
{
    /// <summary>Sources of tilt on the bust (GDD section 5).</summary>
    public enum BustHitKind
    {
        MalletTop,
        MalletBase,
        Light,        // thrown crate or brick
        Bat,
        BowlingBall,
        Hand,
        Bomb          // explosion within bust.bombRangeM
    }

    public enum BustHitResult
    {
        Ignored,             // no effect (zero tilt, glass bell, already fallen, out of range)
        Tilted,
        SafetyNetTriggered,  // would have fallen, net consumed instead
        Fallen               // victory for the other team
    }

    /// <summary>
    /// Host-authoritative tilt of one bust. The tilt is a horizontal vector:
    /// its length is the angle in degrees, its direction is where the bust leans.
    /// </summary>
    public sealed class BustTilt
    {
        // A wedge only helps against hits within 45 degrees of its direction.
        private const float WedgeConeCos = 0.70710678f;
        private const float AngleEpsilon = 1e-3f;

        private readonly BalanceConfig _cfg;
        private readonly List<FlatVector> _wedges = new List<FlatVector>();
        private float _secondsSinceHit;

        public BustTilt(BalanceConfig cfg)
        {
            _cfg = cfg;
        }

        public FlatVector Tilt { get; private set; } = FlatVector.Zero;
        public float Angle => Tilt.Magnitude;
        public bool HasFallen { get; private set; }

        public bool Reinforced { get; set; }
        public bool HasSafetyNet { get; set; }
        public bool GlassBellIntact { get; set; }
        public bool SuddenDeath { get; set; }

        /// <summary>Directions (from the bust outward) of planks wedged against the pedestal.</summary>
        public void SetWedges(IReadOnlyList<FlatVector> directions)
        {
            _wedges.Clear();
            for (int i = 0; i < directions.Count; i++) // every physics step: no enumerator
            {
                FlatVector n = directions[i].Normalized;
                if (n.Magnitude > 0f) _wedges.Add(n);
            }
        }

        public float BaseDegreesFor(BustHitKind kind)
        {
            BustConfig b = _cfg.bust;
            switch (kind)
            {
                case BustHitKind.MalletTop: return b.malletTopDeg;
                case BustHitKind.MalletBase: return b.malletBaseDeg;
                case BustHitKind.Light: return b.lightHitDeg;
                case BustHitKind.Bat: return b.batHitDeg;
                case BustHitKind.BowlingBall: return _cfg.rareItems.bowlingBall.bustDeg;
                case BustHitKind.Bomb: return b.bombDeg;
                default: return b.handHitDeg;
            }
        }

        /// <summary>A hit pushing the bust along <paramref name="direction"/> (attacker to bust).</summary>
        public BustHitResult ApplyHit(BustHitKind kind, FlatVector direction)
        {
            return ApplyTilt(BaseDegreesFor(kind), direction);
        }

        /// <summary>A bomb exploding <paramref name="distanceM"/> away; pushes away from the bomb.</summary>
        public BustHitResult ApplyExplosion(FlatVector bombToBust, float distanceM)
        {
            if (distanceM > _cfg.bust.bombRangeM) return BustHitResult.Ignored;
            return ApplyTilt(_cfg.bust.bombDeg, bombToBust);
        }

        /// <summary>A player pushing the bust back. Only ever reduces the tilt.</summary>
        public void ApplyPush(float deltaSec)
        {
            if (HasFallen) return;
            Reduce(_cfg.bust.pushBackDegPerSec * deltaSec);
        }

        /// <summary>Advance time: the bust straightens itself after a quiet period (not in sudden death).</summary>
        public void Tick(float deltaSec)
        {
            if (HasFallen) return;
            _secondsSinceHit += deltaSec;
            if (!SuddenDeath && _secondsSinceHit >= _cfg.bust.recoverDelaySec)
            {
                Reduce(_cfg.bust.recoverDegPerSec * deltaSec);
            }
        }

        private BustHitResult ApplyTilt(float degrees, FlatVector direction)
        {
            FlatVector dir = direction.Normalized;
            if (HasFallen || GlassBellIntact || degrees <= 0f || dir.Magnitude == 0f)
            {
                return BustHitResult.Ignored;
            }

            float added = degrees * ModifierFor(dir);
            Tilt = Tilt + dir * added;
            _secondsSinceHit = 0f;

            if (Angle + AngleEpsilon < _cfg.bust.fallAngleDeg) return BustHitResult.Tilted;

            if (HasSafetyNet)
            {
                HasSafetyNet = false;
                Tilt = Tilt.Normalized * _cfg.bust.safetyNetResetDeg;
                return BustHitResult.SafetyNetTriggered;
            }

            HasFallen = true;
            return BustHitResult.Fallen;
        }

        private float ModifierFor(FlatVector dir)
        {
            BustConfig b = _cfg.bust;
            // In sudden death the reinforced pedestal no longer counts.
            float factor = SuddenDeath ? b.suddenDeathFactor : (Reinforced ? b.reinforcedFactor : 1f);
            foreach (FlatVector wedge in _wedges)
            {
                if (FlatVector.Dot(wedge, dir) >= WedgeConeCos)
                {
                    factor *= b.wedgeFactor; // not cumulative: one wedge is enough
                    break;
                }
            }
            return factor;
        }

        private void Reduce(float degrees)
        {
            float angle = Angle;
            Tilt = angle <= degrees ? FlatVector.Zero : Tilt * ((angle - degrees) / angle);
        }
    }
}
