using BustWars.Core.Config;

namespace BustWars.Core.Combat
{
    public enum DeathCause
    {
        None,
        Damage,  // inventory drops on the ground
        Void     // inventory is lost
    }

    /// <summary>
    /// Host-side health of one player (GDD section 4): damage, regeneration after a quiet delay,
    /// death, respawn timer and the short spawn invulnerability.
    /// </summary>
    public sealed class PlayerHealth
    {
        private readonly PlayerConfig _cfg;
        private float _secondsSinceDamage;
        private float _invulnRemaining;

        public PlayerHealth(BalanceConfig cfg)
        {
            _cfg = cfg.player;
            Hp = _cfg.maxHp;
        }

        public float Hp { get; private set; }
        public bool IsDead { get; private set; }
        public DeathCause LastDeathCause { get; private set; }
        public float RespawnRemainingSec { get; private set; }
        public bool IsInvulnerable => _invulnRemaining > 0f;

        /// <summary>Returns the damage actually applied. Teammates only push, they never hurt.</summary>
        public float ApplyDamage(float amount, bool fromTeammate)
        {
            if (IsDead || IsInvulnerable || amount <= 0f) return 0f;
            if (fromTeammate && !_cfg.friendlyDamage) return 0f;

            float applied = amount < Hp ? amount : Hp;
            Hp -= applied;
            _secondsSinceDamage = 0f;
            if (Hp <= 0f) Die(DeathCause.Damage);
            return applied;
        }

        /// <summary>Falling below the kill plane: instant death, even when invulnerable.</summary>
        public void FallIntoVoid()
        {
            if (!IsDead) Die(DeathCause.Void);
        }

        /// <summary>Hitting, throwing or placing ends the spawn invulnerability.</summary>
        public void NotifyAction() => _invulnRemaining = 0f;

        /// <summary>Advances time. Returns true on the tick the player respawns.</summary>
        public bool Tick(float deltaSec)
        {
            if (IsDead)
            {
                RespawnRemainingSec -= deltaSec;
                if (RespawnRemainingSec > 0f) return false;
                Respawn();
                return true;
            }

            if (_invulnRemaining > 0f) _invulnRemaining -= deltaSec;

            _secondsSinceDamage += deltaSec;
            if (_secondsSinceDamage >= _cfg.regenDelaySec && Hp < _cfg.maxHp)
            {
                Hp += _cfg.regenPerSec * deltaSec;
                if (Hp > _cfg.maxHp) Hp = _cfg.maxHp;
            }
            return false;
        }

        private void Die(DeathCause cause)
        {
            Hp = 0f;
            IsDead = true;
            LastDeathCause = cause;
            RespawnRemainingSec = _cfg.respawnSec;
            _invulnRemaining = 0f;
        }

        private void Respawn()
        {
            IsDead = false;
            Hp = _cfg.maxHp;
            RespawnRemainingSec = 0f;
            _secondsSinceDamage = 0f;
            _invulnRemaining = _cfg.respawnInvulnSec;
        }
    }
}
