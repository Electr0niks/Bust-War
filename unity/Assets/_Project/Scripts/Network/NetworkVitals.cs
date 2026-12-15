using BustWars.Core.Combat;
using BustWars.Game.Combat;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>
    /// M3: a player's health seen by everyone. The host runs the rules (PlayerVitals) and publishes the
    /// state; hurts, deaths and respawns are announced to every machine so all players see and hear them.
    /// </summary>
    [RequireComponent(typeof(PlayerVitals))]
    public sealed class NetworkVitals : NetworkBehaviour
    {
        private readonly SyncVar<float> _hp = new SyncVar<float>(100f);
        private readonly SyncVar<bool> _dead = new SyncVar<bool>();
        private readonly SyncVar<bool> _invulnerable = new SyncVar<bool>();
        private PlayerVitals _vitals;

        public float Hp => _hp.Value;
        public bool Dead => _dead.Value;
        public bool Invulnerable => _invulnerable.Value;

        private void Awake() => _vitals = GetComponent<PlayerVitals>();

        /// <summary>Host: latest state of the rules (health is sent rounded to a tenth, regeneration is smooth).</summary>
        public void Publish(float hp, bool dead, bool invulnerable)
        {
            if (!IsServerInitialized) return;
            float rounded = Mathf.Round(hp * 10f) / 10f;
            if (!Mathf.Approximately(_hp.Value, rounded)) _hp.Value = rounded;
            if (_dead.Value != dead) _dead.Value = dead;
            if (_invulnerable.Value != invulnerable) _invulnerable.Value = invulnerable;
        }

        public void AnnounceHurt(float amount, Vector3 point) => HurtRpc(amount, point);
        public void AnnounceDeath(DeathCause cause, Vector3 point) => DeathRpc((int)cause, point);
        public void AnnounceRevive() => ReviveRpc();

        [ObserversRpc]
        private void HurtRpc(float amount, Vector3 point) => _vitals.PlayHurt(amount, point);

        [ObserversRpc]
        private void DeathRpc(int cause, Vector3 point) => _vitals.PlayDeath((DeathCause)cause, point);

        [ObserversRpc]
        private void ReviveRpc() => _vitals.PlayRevive();
    }
}
