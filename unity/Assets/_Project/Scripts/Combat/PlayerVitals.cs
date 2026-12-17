using System;
using BustWars.Core.Combat;
using BustWars.Core.Config;
using BustWars.Core.Match;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Feel;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>
    /// M3 step 1, on every player: health, team, death and respawn (GDD section 4). The rules
    /// (Core.Combat.PlayerHealth) run where the game runs (offline or on the host); the other machines
    /// mirror the state through NetworkVitals and only play the feedback.
    /// Death: hits drop the whole inventory where the player fell; the void loses it. Back home after
    /// player.respawnSec, with a short invulnerability that ends as soon as the player acts.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class PlayerVitals : MonoBehaviour
    {
        private const float DropSpacingM = 0.6f;

        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerInventoryHolder holder;
        [SerializeField] private Renderer[] bodyRenderers = new Renderer[0];
        [SerializeField] private float invulnBlinkHz = 8f;

        private BalanceConfig _balance;
        private PlayerHealth _health; // the rules: offline or host only
        private PlayerVitals _lastEnemyHitBy; // who gets the credit for a fall into the void (titles)
        private float _lastEnemyHitAt;
        private NetworkVitals _net;
        private bool _shownDead;
        private bool _shownVisible = true;

        /// <summary>The team of the player's base (it can change in the lobby).</summary>
        public Team Team => motor != null ? motor.Team : Team.Blue;
        public float MaxHp => _balance != null ? _balance.player.maxHp : 100f;
        public float Hp { get; private set; }
        public bool IsDead { get; private set; }
        public bool IsInvulnerable { get; private set; }
        public DeathCause LastDeathCause { get; private set; }
        /// <summary>Seconds before coming back (counted down on every machine).</summary>
        public float RespawnRemainingSec { get; private set; }

        /// <summary>Damage taken (amount, where it landed), on every machine.</summary>
        public event Action<float, Vector3> Hurt;
        public event Action<DeathCause> Died;
        public event Action Revived;

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            if (_balance == null) { enabled = false; return; }
            _net = GetComponent<NetworkVitals>();
            _health = new PlayerHealth(_balance);
            Hp = _health.Hp;
        }

        private void Start()
        {
            motor.Respawned += OnFellIntoVoid;
        }

        private void OnDestroy()
        {
            if (motor != null) motor.Respawned -= OnFellIntoVoid;
        }

        private bool Authority => Net.HasAuthority;

        private void Update()
        {
            float dt = Time.deltaTime;
            if (Authority)
            {
                if (_health.Tick(dt)) AuthorityRevive();
                Hp = _health.Hp;
                IsDead = _health.IsDead;
                IsInvulnerable = _health.IsInvulnerable;
                RespawnRemainingSec = _health.RespawnRemainingSec;
                if (_net != null) _net.Publish(Hp, IsDead, IsInvulnerable);
            }
            else if (_net != null && _net.IsSpawned)
            {
                Hp = _net.Hp;
                IsInvulnerable = _net.Invulnerable;
                if (_net.Dead != IsDead)
                {
                    IsDead = _net.Dead;
                    // Joined while this player was dead: the exact time left is unknown, show the full delay.
                    if (IsDead && RespawnRemainingSec <= 0f) RespawnRemainingSec = _balance.player.respawnSec;
                }
                if (IsDead) RespawnRemainingSec = Mathf.Max(0f, RespawnRemainingSec - dt);
            }
            ShowState();
        }

        // ---- Rules (offline or host) ----

        /// <summary>
        /// A hit on this player: damage (none from a teammate, none while invulnerable) and knockback
        /// (teammates are still pushed). The push is skipped while invulnerable so nobody is thrown off
        /// their own spawn.
        /// </summary>
        public void AuthorityHit(float damage, Vector3 pushDirection, float knockbackM, PlayerVitals attacker, Vector3 point)
        {
            if (!Authority || _health.IsDead || _health.IsInvulnerable) return;
            bool teammate = attacker != null && attacker != this && attacker.Team == Team;
            Match.MatchStats.PlayerHit(this, attacker);
            if (attacker != null && attacker != this && !teammate)
            {
                _lastEnemyHitBy = attacker;
                _lastEnemyHitAt = Time.time;
            }
            float applied = _health.ApplyDamage(damage, teammate);
            motor.Knockback(pushDirection, knockbackM);
            if (applied > 0f) AnnounceHurt(applied, point);
            if (_health.IsDead) AuthorityDie(DeathCause.Damage);
        }

        /// <summary>Rules, rematch: full health, back home, empty hands then the starting stock.</summary>
        public void AuthorityResetForMatch()
        {
            if (!Authority) return;
            bool wasDead = _health.IsDead;
            _health = new PlayerHealth(_balance);
            _lastEnemyHitBy = null;
            ClearInventory();
            GoHome();
            IsDead = false;
            if (wasDead)
            {
                if (_net != null && _net.IsSpawned) _net.AnnounceRevive();
                else PlayRevive();
            }
            if (TryGetComponent(out Economy.PlayerWallet wallet)) wallet.AuthorityGiveStartStock();
        }

        /// <summary>Hitting, throwing or placing something ends the spawn invulnerability.</summary>
        public void AuthorityNotifyAction()
        {
            if (Authority) _health.NotifyAction();
        }

        // The movement simulation already sent the player home after the fall: that is a death in M3.
        private void OnFellIntoVoid()
        {
            if (!Authority || _health.IsDead) return;
            // Pushed into the void by the last enemy who hit this player a moment ago (GDD section 11.2).
            bool recent = _lastEnemyHitBy != null && Time.time - _lastEnemyHitAt <= _balance.match.voidCreditSec;
            Match.MatchStats.FellIntoVoid(this, recent ? _lastEnemyHitBy : null);
            Match.MatchMoments.AuthorityReport(MomentKind.VoidFall, recent ? _lastEnemyHitBy : null, this);
            _lastEnemyHitBy = null;
            _health.FallIntoVoid();
            AuthorityDie(DeathCause.Void);
        }

        private void AuthorityDie(DeathCause cause)
        {
            Vector3 deathPoint = transform.position;
            if (cause == DeathCause.Damage) DropInventory(deathPoint);
            else ClearInventory();
            GoHome();
            IsDead = true;
            RespawnRemainingSec = _health.RespawnRemainingSec;
            if (_net != null && _net.IsSpawned) _net.AnnounceDeath(cause, deathPoint);
            else PlayDeath(cause, deathPoint);
        }

        private void AuthorityRevive()
        {
            GoHome();
            IsDead = false;
            if (_net != null && _net.IsSpawned) _net.AnnounceRevive();
            else PlayRevive();
        }

        private void GoHome()
        {
            Transform home = motor.Home;
            if (home != null) motor.Teleport(home.position, Quaternion.Euler(0f, home.eulerAngles.y, 0f));
        }

        // Every stack falls as one object that keeps its count (GDD section 4), in a small ring.
        private void DropInventory(Vector3 at)
        {
            var inv = holder.Inventory;
            int n = inv.SlotCount;
            for (int i = 0; i < n; i++)
            {
                if (inv[i].IsEmpty) continue;
                float angle = i * (360f / n);
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * DropSpacingM;
                WorldItem item = holder.SpawnStack(inv[i].ItemId, inv[i].Count, at + Vector3.up * 0.8f + offset);
                if (item != null && item.Body != null) item.Body.linearVelocity = offset.normalized * 2f + Vector3.up * 3f;
            }
            ClearInventory();
        }

        private void ClearInventory()
        {
            var inv = holder.Inventory;
            for (int i = 0; i < inv.SlotCount; i++) inv.SetSlot(i, null, 0);
            holder.OnContentsChanged(-1);
            if (Net.IsOnline && TryGetComponent(out PlayerActions actions)) actions.SendInventoryToOwner();
        }

        private void AnnounceHurt(float amount, Vector3 point)
        {
            if (_net != null && _net.IsSpawned) _net.AnnounceHurt(amount, point);
            else PlayHurt(amount, point);
        }

        // ---- Feedback (every machine) ----

        private float _shownAheadUntil;

        /// <summary>The local player just hit this one, not confirmed by the host yet: shown without waiting.</summary>
        public void PlayHurtAhead(float amount, Vector3 point)
        {
            ShowHit(amount, point);
            _shownAheadUntil = Time.time + 1f;
        }

        private static void ShowHit(float amount, Vector3 point)
        {
            SfxPlayer.PlayAt(Sfx.HitPlayer, point);
            ImpactFx.Blow(point, new Color(1f, 0.42f, 0.3f), 1f + Mathf.Clamp01(amount / 40f));
        }

        public void PlayHurt(float amount, Vector3 point)
        {
            bool local = LocalPlayer.Root == gameObject;
            if (local)
            {
                SfxPlayer.Play2D(Sfx.Hurt, 0.9f);
                GameFeel.Light();
            }
            else if (Time.time < _shownAheadUntil) _shownAheadUntil = 0f; // already seen and heard
            else ShowHit(amount, point);
            Hurt?.Invoke(amount, point);
        }

        public void PlayDeath(DeathCause cause, Vector3 point)
        {
            IsDead = true;
            LastDeathCause = cause;
            if (RespawnRemainingSec <= 0f) RespawnRemainingSec = _balance.player.respawnSec;
            if (cause == DeathCause.Damage)
            {
                SfxPlayer.PlayAt(Sfx.KnockOut, point);
                ImpactFx.Emit(Fx.Dust, point + Vector3.up, 12, new Color(0.9f, 0.9f, 0.95f, 0.8f));
            }
            ShowState();
            Died?.Invoke(cause);
        }

        public void PlayRevive()
        {
            IsDead = false;
            RespawnRemainingSec = 0f;
            Transform home = motor.Home;
            SpawnPoint point = home != null ? home.GetComponent<SpawnPoint>() : null;
            if (point != null && point.ArrivalPuff != null) point.ArrivalPuff.Play();
            if (LocalPlayer.Root == gameObject) SfxPlayer.Play2D(Sfx.Revive, 0.7f);
            else SfxPlayer.PlayAt(Sfx.Pop, transform.position);
            ShowState();
            Revived?.Invoke();
        }

        // Dead: frozen and hidden. Invulnerable: the body blinks.
        private void ShowState()
        {
            if (_shownDead != IsDead)
            {
                _shownDead = IsDead;
                motor.Frozen = IsDead;
            }
            float blinkHz = Settings.SettingsStore.Current.reduceFlashes ? Mathf.Min(invulnBlinkHz, 2f) : invulnBlinkHz;
            bool blink = IsInvulnerable && !IsDead && Mathf.Repeat(Time.time * blinkHz, 1f) < 0.5f;
            bool visible = !IsDead && !blink;
            if (_shownVisible == visible) return;
            _shownVisible = visible;
            foreach (Renderer r in bodyRenderers) if (r != null) r.enabled = visible;
        }
    }
}
