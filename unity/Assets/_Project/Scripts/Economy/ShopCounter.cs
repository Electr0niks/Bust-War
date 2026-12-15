using BustWars.Core.Match;
using UnityEngine;

namespace BustWars.Game.Economy
{
    /// <summary>M3 step 3: the shop counter of a base (GDD section 8). Only its own team buys here.</summary>
    public sealed class ShopCounter : MonoBehaviour
    {
        [SerializeField] private Team team;

        public Team Team => team;

        /// <summary>The counter of a team, if the scene has one.</summary>
        public static ShopCounter Of(Team team)
        {
            foreach (ShopCounter c in FindObjectsByType<ShopCounter>())
                if (c.team == team) return c;
            return null;
        }

        /// <summary>Distance from a point to the counter's surface (0 inside).</summary>
        public float DistanceTo(Vector3 point)
        {
            var col = GetComponentInChildren<Collider>();
            if (col == null) return Vector3.Distance(point, transform.position);
            return Vector3.Distance(point, col.ClosestPoint(point));
        }
    }
}
