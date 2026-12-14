using UnityEngine;

namespace BustWars.Game.Bust
{
    /// <summary>Which part of Bustus a collider is: the mallet (M3) hits harder on the top than on the base.</summary>
    public enum BustZone
    {
        Top,   // head
        Base,  // shoulders
    }

    /// <summary>
    /// Marks a collider of the bust with its zone. Collisions are handled by <see cref="BustController"/>:
    /// Unity only sends them to the object that owns the rigidbody, not to child colliders.
    /// </summary>
    public sealed class BustHitZone : MonoBehaviour
    {
        [SerializeField] private BustZone zone = BustZone.Base;

        public BustZone Zone => zone;
    }
}
