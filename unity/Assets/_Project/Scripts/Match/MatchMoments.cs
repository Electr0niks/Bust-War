using System;
using BustWars.Core.Match;
using BustWars.Game.Combat;
using BustWars.Game.Network;
using FishNet.Object;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Match
{
    /// <summary>
    /// M6: moments worth a Steam timeline marker (GDD section 11.2). The rules run on the host, which reports
    /// each moment once; every machine then hears it with "was it me?" already worked out. Nothing in the
    /// lobby or in training (no match to remember there).
    /// </summary>
    [NoAutoStaticsCleanup] // Happened is reset by ResetStatics below.
    public static class MatchMoments
    {
        /// <summary>On every machine: the moment, whether the local player did it, whether it happened to them, the bust's team.</summary>
        public static event Action<MomentKind, bool, bool, Team> Happened;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Happened = null;

        /// <summary>Host (or offline): reports a moment. Actor and target may be null.</summary>
        public static void AuthorityReport(MomentKind kind, PlayerVitals actor = null, PlayerVitals target = null, Team team = Team.Blue)
        {
            if (!Net.HasAuthority) return;
            MatchDirector director = MatchDirector.Current;
            if (director == null || director.IsTrainingOrLobby) return;
            if (Net.IsOnline && director.TryGetComponent(out NetworkMatch net) && net.IsSpawned)
                net.AnnounceMoment(kind, OwnerOf(actor), OwnerOf(target), team);
            else
                Deliver(kind, IsLocal(actor), IsLocal(target), team);
        }

        /// <summary>Every machine: hand the moment to the listeners (the Steam markers).</summary>
        public static void Deliver(MomentKind kind, bool localIsActor, bool localIsTarget, Team team) =>
            Happened?.Invoke(kind, localIsActor, localIsTarget, team);

        private static int OwnerOf(PlayerVitals p) =>
            p != null && p.TryGetComponent(out NetworkObject nob) && nob.Owner != null ? nob.OwnerId : -1;

        private static bool IsLocal(PlayerVitals p) => p != null && LocalPlayer.Root == p.gameObject;
    }
}
