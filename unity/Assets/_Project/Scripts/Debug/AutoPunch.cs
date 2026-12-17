#if UNITY_EDITOR || DEBUG
using System;
using System.Globalization;
using BustWars.Game.Combat;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.DebugTools
{
    /// <summary>
    /// Test only: "-bwautopunch 3" makes the host push every player on another machine that often, to see how a
    /// knockback looks for a joining player (automated network tests).
    /// </summary>
    public sealed class AutoPunch : MonoBehaviour
    {
        private const float KnockbackM = 6f;
        private float _everySec;
        private float _next;
        private float _side = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-bwautopunch");
            if (at < 0 || at + 1 >= args.Length || !float.TryParse(args[at + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float sec)) return;
            var punch = new GameObject("AutoPunch").AddComponent<AutoPunch>();
            DontDestroyOnLoad(punch.gameObject);
            punch._everySec = sec;
        }

        private void Update()
        {
            if (!Net.IsOnline || !Net.HasAuthority || Time.time < _next) return;
            _next = Time.time + _everySec;
            _side = -_side;
            foreach (PlayerMotor m in PlayerMotor.All)
                if (m.gameObject != LocalPlayer.Root && m.TryGetComponent(out PlayerVitals vitals))
                    vitals.AuthorityHit(0f, Vector3.right * _side, KnockbackM, null, m.transform.position + Vector3.up);
        }
    }
}
#endif
