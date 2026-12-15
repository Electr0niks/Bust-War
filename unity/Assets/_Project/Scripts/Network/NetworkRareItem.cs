using BustWars.Game.Combat;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>
    /// M3: a rare item seen by everyone: its effects (explosion, swap, strike) are announced to every machine,
    /// and a lit bomb blinks on clients too.
    /// </summary>
    public sealed class NetworkRareItem : NetworkBehaviour
    {
        private readonly SyncVar<bool> _lit = new SyncVar<bool>();

        public bool Lit => _lit.Value;

        public void SetLit(bool lit)
        {
            if (IsServerInitialized && _lit.Value != lit) _lit.Value = lit;
        }

        public void AnnounceFx(RareFx kind, Vector3 a, Vector3 b) => FxRpc((int)kind, a, b);

        [ObserversRpc]
        private void FxRpc(int kind, Vector3 a, Vector3 b) => RareItemFx.Play((RareFx)kind, a, b);
    }
}
