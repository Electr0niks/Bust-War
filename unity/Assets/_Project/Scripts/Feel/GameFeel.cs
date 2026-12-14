using BustWars.Core.Config;
using BustWars.Game.Config;

namespace BustWars.Game.Feel
{
    /// <summary>One place that turns impacts into hit-stop and shake, with the values of balance.json (feel).</summary>
    public static class GameFeel
    {
        /// <summary>Strong impact: ragdoll, bust fall. Freeze + full shake.</summary>
        public static void Heavy()
        {
            FeelConfig f = BalanceLoader.Current?.feel;
            if (f == null) return;
            HitStop.Trigger(f.hitStopHeavySec);
            CameraShake.Add(f.screenShakeHeavy * 2f);
        }

        /// <summary>Light impact: a hit that lands (bust tilt, punch). Small shake, no freeze.</summary>
        public static void Light()
        {
            FeelConfig f = BalanceLoader.Current?.feel;
            if (f == null) return;
            CameraShake.Add(f.screenShakeHeavy);
        }
    }
}
