using BustWars.Core.Math;

namespace BustWars.Core.Player
{
    /// <summary>Launch speed that makes a ballistic flight land on a target after a fixed time.</summary>
    public readonly struct LaunchVelocity
    {
        public readonly FlatVector Horizontal;
        public readonly float Vertical;

        public LaunchVelocity(FlatVector horizontal, float vertical)
        {
            Horizontal = horizontal;
            Vertical = vertical;
        }
    }

    /// <summary>
    /// Launch pads (GDD section 10): a bell-shaped flight that always lands on the same spot after the
    /// same time, whatever the player was doing. Pure math, so the host and clients compute the same arc.
    /// </summary>
    public static class LaunchArc
    {
        /// <summary>
        /// Initial speed to go from start to target in flightSec under a constant gravity (m/s², positive).
        /// Heights are world Y; horizontal points are on the ground plane.
        /// </summary>
        public static LaunchVelocity Solve(FlatVector start, float startY, FlatVector target, float targetY,
            float flightSec, float gravity)
        {
            FlatVector horizontal = (target - start) * (1f / flightSec);
            float vertical = (targetY - startY + 0.5f * gravity * flightSec * flightSec) / flightSec;
            return new LaunchVelocity(horizontal, vertical);
        }

        /// <summary>Highest point of the arc above the start height.</summary>
        public static float ApexHeight(LaunchVelocity v, float gravity) =>
            v.Vertical > 0f ? v.Vertical * v.Vertical / (2f * gravity) : 0f;
    }
}
