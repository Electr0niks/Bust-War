using BustWars.Game.Audio;
using BustWars.Game.Feel;
using BustWars.Game.Network;
using UnityEngine;

namespace BustWars.Game.Building
{
    /// <summary>
    /// M4: an ejector trampoline (GDD section 9). The throw itself is in the movement simulation (PlayerMotor);
    /// this plays the boing and the squash for everyone: the host announces it, the thrown player hears it at once.
    /// </summary>
    [RequireComponent(typeof(Structure))]
    public sealed class Trampoline : MonoBehaviour
    {
        private const float EchoSec = 0.5f; // the host's announcement of a bounce already played here

        private Structure _piece;
        private NetworkStructure _net;
        private float _playedAt = -10f;

        private void Awake()
        {
            _piece = GetComponent<Structure>();
            _net = GetComponent<NetworkStructure>();
        }

        /// <summary>A player was thrown (from the movement simulation, never during a replay).</summary>
        public void OnBounced()
        {
            if (Net.HasAuthority && _net != null && _net.IsSpawned) _net.AnnounceBounce();
            else PlayBounce();
        }

        /// <summary>The host's announcement: skipped where the bounce was just played.</summary>
        public void PlayAnnounced()
        {
            if (Time.time - _playedAt < EchoSec) return;
            PlayBounce();
        }

        private void PlayBounce()
        {
            _playedAt = Time.time;
            _piece.Squash();
            Vector3 top = transform.position + Vector3.up * 0.5f;
            SfxPlayer.PlayAt(Sfx.Spring, top);
            ImpactFx.Emit(Fx.Dust, top, 8, new Color(1f, 0.95f, 0.8f, 0.7f));
        }
    }
}
