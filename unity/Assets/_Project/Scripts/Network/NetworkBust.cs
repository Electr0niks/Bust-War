using BustWars.Core.Bust;
using BustWars.Game.Bust;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>
    /// M2: a bust seen by everyone. The host runs BustTilt and publishes the angle and the fall; its lean
    /// and fall are moved by a server-driven NetworkTransform. Hits, falls and resets are announced to
    /// every machine so all players see and hear them (gauge, "Victoire !").
    /// </summary>
    [RequireComponent(typeof(BustController))]
    public sealed class NetworkBust : NetworkBehaviour
    {
        private readonly SyncVar<float> _angle = new SyncVar<float>();
        private readonly SyncVar<bool> _fallen = new SyncVar<bool>();
        private BustController _bust;

        public float Angle => _angle.Value;
        public bool Fallen => _fallen.Value;

        private void Awake() => _bust = GetComponent<BustController>();

        public override void OnStartClient()
        {
            base.OnStartClient();
            if (IsServerInitialized) return;
            GetComponent<Rigidbody>().isKinematic = true; // the host moves it
            // A player joining after the fall still gets the "Victoire !" banner (announcements are not replayed).
            if (_fallen.Value) _bust.PlayFallFeedback();
            _fallen.OnChange += OnFallenChanged;
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            _fallen.OnChange -= OnFallenChanged;
        }

        private void OnFallenChanged(bool previous, bool next, bool asServer)
        {
            if (!asServer && next) _bust.PlayFallFeedback();
        }

        /// <summary>Host: latest state of the rules.</summary>
        public void Publish(float angle, bool fallen)
        {
            if (!IsServerInitialized) return;
            if (!Mathf.Approximately(_angle.Value, angle)) _angle.Value = angle;
            if (_fallen.Value != fallen) _fallen.Value = fallen;
        }

        public void AnnounceHit(BustHitResult result, Vector3 point) => HitRpc((int)result, point);
        public void AnnounceFall() => FallRpc();
        public void AnnounceReset() => ResetRpc();

        [ObserversRpc]
        private void HitRpc(int result, Vector3 point) => _bust.PlayHitFeedback((BustHitResult)result, point);

        [ObserversRpc]
        private void FallRpc() => _bust.PlayFallFeedback();

        [ObserversRpc]
        private void ResetRpc() => _bust.RaiseReset();
    }
}
