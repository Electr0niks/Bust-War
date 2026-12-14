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

        public ParticleSystem ArrivalPuff => arrivalPuff;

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
