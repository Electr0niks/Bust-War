using UnityEngine;

namespace BustWars.Game.Ambient
{
    /// <summary>Turns around the middle of the map: the drifting clouds.</summary>
    public sealed class SlowTurn : MonoBehaviour
    {
        [SerializeField] private float degPerSec = 0.25f;

        private void Update() => transform.localRotation = Quaternion.Euler(0f, Time.time * degPerSec, 0f);
    }
}
