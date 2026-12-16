using BustWars.Core.Match;
using UnityEngine;

namespace BustWars.Editor
{
    /// <summary>
    /// The sign of each team besides its color (docs/QUALITY.md, section 7): a ring for blue, a diamond for
    /// orange. Same signs in the interface (UiFactory.TeamSign).
    /// </summary>
    public static class TeamSigns
    {
        /// <summary>Saved mesh of a sign of radius 1 facing Z, for the pieces players build.</summary>
        public static Mesh SignMesh(Team team, Material mat)
        {
            var temp = new GameObject("Temp");
            Renderer r = Add(new LowPolyModel(), mat, team, Vector3.zero, 1f, 0.16f).Build(temp.transform, "Sign", "Piece_Sign_" + team);
            Mesh mesh = r.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temp);
            return mesh;
        }

        /// <summary>Flat sign seen from both sides, in the XY plane.</summary>
        public static LowPolyModel Add(LowPolyModel m, Material mat, Team team, Vector3 center, float radius, float thickness)
        {
            if (team == Team.Blue) return m.Arc(mat, center, radius, thickness, 360f, 12, 4);
            float side = radius * 1.65f;
            return m.Box(mat, center, new Vector3(side, side, thickness * 2f), new Vector3(0f, 0f, 45f), 0f);
        }
    }
}
