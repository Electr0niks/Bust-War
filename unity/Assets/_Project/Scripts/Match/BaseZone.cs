using System.Collections.Generic;
using BustWars.Core.Match;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Match
{
    /// <summary>
    /// M5: one team's base island, seen from above (docs/MAP.md). During the preparation a team only builds
    /// inside its own base (GDD section 10). Without zones in the scene, everywhere counts as one's base.
    /// </summary>
    [NoAutoStaticsCleanup] // Zones is cleared by ResetStatics below.
    public sealed class BaseZone : MonoBehaviour
    {
        private static readonly List<BaseZone> Zones = new List<BaseZone>(2);

        [SerializeField] private Team team;
        [Tooltip("Size of the base island seen from above (X, Z), centered on this object.")]
        [SerializeField] private Vector2 size = new Vector2(24f, 30f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Zones.Clear();

        private void OnEnable() => Zones.Add(this);
        private void OnDisable() => Zones.Remove(this);

        public static bool IsInOwnBase(Team team, Vector3 position)
        {
            bool any = false;
            for (int i = 0; i < Zones.Count; i++)
            {
                if (Zones[i].team != team) continue;
                any = true;
                Vector3 local = position - Zones[i].transform.position;
                if (Mathf.Abs(local.x) <= Zones[i].size.x * 0.5f && Mathf.Abs(local.z) <= Zones[i].size.y * 0.5f) return true;
            }
            return !any;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = team == Team.Blue ? new Color(0.2f, 0.5f, 1f, 0.6f) : new Color(1f, 0.5f, 0.1f, 0.6f);
            Gizmos.DrawWireCube(transform.position, new Vector3(size.x, 0.1f, size.y));
        }
    }
}
