using BustWars.Game.Audio;
using BustWars.Game.Feel;
using BustWars.Game.Network;
using UnityEngine;

namespace BustWars.Game.Combat
{
    public enum RareFx
    {
        Explosion, // bomb: a: center
        Swap,      // swap ball: a and b are the two players' new feet
        Strike,    // bowling ball hits a player or a bust: a: point
        Lost,      // swap ball lost without hitting anyone: a: point
        Roll,      // bowling ball sent rolling: a: where
    }

    /// <summary>
    /// M3 step 4: what everyone sees and hears when a rare item acts (docs/AUDIO_VFX.md, placeholder effects).
    /// Called on every machine: offline directly, online through NetworkRareItem.
    /// </summary>
    public static class RareItemFx
    {
        public static void Play(RareFx kind, Vector3 a, Vector3 b)
        {
            switch (kind)
            {
                case RareFx.Explosion:
                    SfxPlayer.PlayAt(Sfx.Boom, a);
                    ImpactFx.Emit(Fx.Flash, a, 3, new Color(1f, 0.75f, 0.3f, 1f));
                    ImpactFx.Emit(Fx.Dust, a, 40, new Color(0.35f, 0.33f, 0.3f, 0.9f));
                    ImpactFx.Emit(Fx.Chips, a, 14, new Color(0.2f, 0.2f, 0.2f));
                    if (NearLocalPlayer(a, 12f)) GameFeel.Heavy();
                    break;
                case RareFx.Swap:
                    SfxPlayer.PlayAt(Sfx.Swap, a);
                    SfxPlayer.PlayAt(Sfx.Swap, b);
                    ImpactFx.Emit(Fx.Flash, a + Vector3.up, 2, new Color(0.75f, 0.4f, 1f, 1f));
                    ImpactFx.Emit(Fx.Flash, b + Vector3.up, 2, new Color(0.75f, 0.4f, 1f, 1f));
                    break;
                case RareFx.Strike:
                    SfxPlayer.PlayAt(Sfx.Strike, a);
                    ImpactFx.Emit(Fx.Flash, a, 1, new Color(1f, 0.95f, 0.8f, 1f));
                    if (NearLocalPlayer(a, 6f)) GameFeel.Light();
                    break;
                case RareFx.Roll:
                    SfxPlayer.PlayAt(Sfx.Roll, a, 0.8f);
                    break;
                case RareFx.Lost:
                    SfxPlayer.PlayAt(Sfx.Plop, a, 0.6f);
                    ImpactFx.Emit(Fx.Dust, a, 6, new Color(0.75f, 0.4f, 1f, 0.6f));
                    break;
            }
        }

        private static bool NearLocalPlayer(Vector3 point, float radius)
        {
            GameObject me = LocalPlayer.Root;
            return me != null && (me.transform.position - point).sqrMagnitude <= radius * radius;
        }

        /// <summary>Rules side: plays the effect everywhere, through the item's network part when online.</summary>
        public static void Announce(GameObject item, RareFx kind, Vector3 a, Vector3 b)
        {
            if (!Net.IsOnline) { Play(kind, a, b); return; }
            // Sent through the pedestal, which stays: the item itself is often despawned in the same frame.
            var pedestal = Object.FindAnyObjectByType<NetworkRarePedestal>();
            if (pedestal != null && pedestal.IsSpawned) pedestal.AnnounceFx(kind, a, b);
            else if (item != null && item.TryGetComponent(out NetworkRareItem net) && net.IsSpawned) net.AnnounceFx(kind, a, b);
            else Play(kind, a, b);
        }
    }
}
