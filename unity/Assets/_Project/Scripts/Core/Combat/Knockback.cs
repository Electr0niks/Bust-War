using System;
using BustWars.Core.Math;
using BustWars.Core.Player;

namespace BustWars.Core.Combat
{
    /// <summary>
    /// Turns a knockback distance (GDD section 6: "2 m", "12 m"...) into a short ballistic hop: the body
    /// leaves the ground at a fixed angle and lands that far away on flat ground. Same hit, same flight.
    /// </summary>
    public static class Knockback
    {
        /// <param name="direction">Horizontal push direction (any length; zero gives no push).</param>
        /// <param name="distanceM">Where the body lands on flat ground, in meters.</param>
        /// <param name="angleDeg">Take-off angle above the horizon.</param>
        /// <param name="gravity">Gravity of the flight (the model flies with constant gravity).</param>
        public static LaunchVelocity Velocity(FlatVector direction, float distanceM, float angleDeg, float gravity)
        {
            if (distanceM <= 0f || direction.Magnitude < 1e-5f || gravity <= 0f)
                return new LaunchVelocity(FlatVector.Zero, 0f);
            float tan = MathF.Tan(Clamp(angleDeg, 5f, 80f) * (MathF.PI / 180f));
            // Flat ground: d = h * t and t = 2v / g with v = h * tan, so h = sqrt(d g / (2 tan)).
            float horizontal = MathF.Sqrt(distanceM * gravity / (2f * tan));
            return new LaunchVelocity(direction.Normalized * horizontal, horizontal * tan);
        }

        private static float Clamp(float v, float min, float max) => v < min ? min : v > max ? max : v;
    }
}
