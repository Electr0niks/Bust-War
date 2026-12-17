using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>
    /// Does a melee swing touch a body standing there? Pure geometry (a thick line against an upright capsule),
    /// so it also works on a place where the body is drawn or where it was a moment ago.
    /// </summary>
    public static class BodySweep
    {
        /// <param name="along">Distance along the swing where it touches.</param>
        /// <param name="heightOnBody">Height of the contact above the feet (head or body).</param>
        public static bool Touches(Vector3 eye, Vector3 dir, float rangeM, float thicknessM, Vector3 feet, float height, float radius,
            out float along, out float heightOnBody)
        {
            Vector3 low = feet + Vector3.up * radius;
            float axis = Mathf.Max(0f, height - 2f * radius);
            // Closest points of the swing and of the body's axis, refined from one to the other.
            float t = Mathf.Clamp(Vector3.Dot(low + Vector3.up * (axis * 0.5f) - eye, dir), 0f, rangeM), s = 0f;
            for (int i = 0; i < 8; i++)
            {
                s = Mathf.Clamp(eye.y + dir.y * t - low.y, 0f, axis);
                t = Mathf.Clamp(Vector3.Dot(low + Vector3.up * s - eye, dir), 0f, rangeM);
            }
            float reach = radius + thicknessM, gap = Vector3.Distance(eye + dir * t, low + Vector3.up * s);
            along = Mathf.Max(0f, t - Mathf.Sqrt(Mathf.Max(0f, reach * reach - gap * gap)));
            heightOnBody = Mathf.Clamp(eye.y + dir.y * along - feet.y, 0f, height);
            return gap <= reach;
        }
    }
}
