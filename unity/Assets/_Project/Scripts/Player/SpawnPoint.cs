using BustWars.Core.Match;
using UnityEngine;

namespace BustWars.Game.Player
{
    /// <summary>
    /// Where players appear and come back after a fall, with its arrival puff. A player created by the
    /// network finds the nearest one when it starts (prefabs cannot point at scene objects).
    /// </summary>
    public sealed class SpawnPoint : MonoBehaviour
    {
        [SerializeField] private ParticleSystem arrivalPuff;
        [SerializeField] private Team team = Team.Blue;

        /// <summary>The side of the players who start here (their base).</summary>
        public Team Team => team;

        public ParticleSystem ArrivalPuff => arrivalPuff;

        /// <summary>Every spawn point of the map, in name order (the same list and indexes on every machine).</summary>
        public static SpawnPoint[] Sorted()
        {
            SpawnPoint[] all = FindObjectsByType<SpawnPoint>();
            System.Array.Sort(all, (a, b) => string.CompareOrdinal(a.name, b.name));
            return all;
        }

        public static SpawnPoint Nearest(Vector3 position)
        {
            SpawnPoint best = null;
            float bestSqr = float.MaxValue;
            foreach (SpawnPoint s in FindObjectsByType<SpawnPoint>())
            {
                float d = (s.transform.position - position).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = s; }
            }
            return best;
        }
    }
}
