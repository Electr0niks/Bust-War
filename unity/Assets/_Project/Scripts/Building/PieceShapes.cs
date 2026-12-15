using BustWars.Core.Building;
using BustWars.Core.Config;
using UnityEngine;

namespace BustWars.Game.Building
{
    /// <summary>One box of a piece, in the piece's frame (origin at the bottom center, +Z its facing).</summary>
    public readonly struct PieceBox
    {
        public PieceBox(Vector3 center, Vector3 size, Quaternion rotation, bool doorPanel = false)
        {
            Center = center;
            Size = size;
            Rotation = rotation;
            DoorPanel = doorPanel;
        }

        /// <summary>The leaf of a team door: only the other team bumps into it.</summary>
        public bool DoorPanel { get; }

        public Vector3 Center { get; }
        public Vector3 Size { get; }
        public Quaternion Rotation { get; }
    }

    /// <summary>
    /// M4: the shape of each piece, built from balance.json (Core.Building.Pieces), shared by the placed piece,
    /// its collider and the placement preview. A ramp is a slab rising along +Z.
    /// </summary>
    public static class PieceShapes
    {
        private const float RampThicknessM = 0.2f;
        private const float DoorPostM = 0.25f;
        private const float DoorLintelM = 0.3f;
        private const float DoorPanelM = 0.1f;
        private const float GlassM = 0.1f;
        private const float NetPostM = 0.12f;

        public static PieceBox[] Boxes(BalanceConfig cfg, StructureKind kind)
        {
            PieceSize s = Pieces.Size(cfg, kind);
            if (kind == StructureKind.TeamDoor) return DoorBoxes(s);
            if (kind == StructureKind.GlassBell) return BellBoxes(s);
            if (kind == StructureKind.SafetyNet) return NetBoxes(s);
            if (kind != StructureKind.Ramp)
                return new[] { new PieceBox(new Vector3(0f, s.HeightM * 0.5f, 0f), new Vector3(s.WidthM, s.HeightM, s.DepthM), Quaternion.identity) };

            float run = s.DepthM, rise = s.HeightM;
            float angle = Mathf.Atan2(rise, run);
            float length = Mathf.Sqrt(run * run + rise * rise);
            // The top face goes from the ground at the near end to the full rise at the far end.
            Vector3 center = new Vector3(0f, rise * 0.5f - RampThicknessM * 0.5f * Mathf.Cos(angle), RampThicknessM * 0.5f * Mathf.Sin(angle));
            return new[] { new PieceBox(center, new Vector3(s.WidthM, RampThicknessM, length), Quaternion.Euler(-angle * Mathf.Rad2Deg, 0f, 0f)) };
        }

        // Two posts and a lintel that block everyone, and a leaf between them that only blocks the other team.
        private static PieceBox[] DoorBoxes(PieceSize s)
        {
            float w = s.WidthM, h = s.HeightM, d = s.DepthM;
            float postX = w * 0.5f - DoorPostM * 0.5f;
            float open = h - DoorLintelM;
            return new[]
            {
                new PieceBox(new Vector3(-postX, h * 0.5f, 0f), new Vector3(DoorPostM, h, d), Quaternion.identity),
                new PieceBox(new Vector3(postX, h * 0.5f, 0f), new Vector3(DoorPostM, h, d), Quaternion.identity),
                new PieceBox(new Vector3(0f, h - DoorLintelM * 0.5f, 0f), new Vector3(w - 2f * DoorPostM, DoorLintelM, d), Quaternion.identity),
                new PieceBox(new Vector3(0f, open * 0.5f, 0f), new Vector3(w - 2f * DoorPostM, open, DoorPanelM), Quaternion.identity, doorPanel: true),
            };
        }

        // Four glass walls and a roof around the bust and its pedestal.
        private static PieceBox[] BellBoxes(PieceSize s)
        {
            float w = s.WidthM, h = s.HeightM, half = w * 0.5f - GlassM * 0.5f;
            return new[]
            {
                new PieceBox(new Vector3(0f, h * 0.5f, half), new Vector3(w, h, GlassM), Quaternion.identity),
                new PieceBox(new Vector3(0f, h * 0.5f, -half), new Vector3(w, h, GlassM), Quaternion.identity),
                new PieceBox(new Vector3(half, h * 0.5f, 0f), new Vector3(GlassM, h, w - 2f * GlassM), Quaternion.identity),
                new PieceBox(new Vector3(-half, h * 0.5f, 0f), new Vector3(GlassM, h, w - 2f * GlassM), Quaternion.identity),
                new PieceBox(new Vector3(0f, h - GlassM * 0.5f, 0f), new Vector3(w - 2f * GlassM, GlassM, w - 2f * GlassM), Quaternion.identity),
            };
        }

        // Two posts and the net stretched between them.
        private static PieceBox[] NetBoxes(PieceSize s)
        {
            float w = s.WidthM, h = s.HeightM, postX = w * 0.5f - NetPostM * 0.5f;
            return new[]
            {
                new PieceBox(new Vector3(-postX, h * 0.5f, 0f), new Vector3(NetPostM, h, NetPostM), Quaternion.identity),
                new PieceBox(new Vector3(postX, h * 0.5f, 0f), new Vector3(NetPostM, h, NetPostM), Quaternion.identity),
                new PieceBox(new Vector3(0f, h * 0.55f, 0f), new Vector3(w - 2f * NetPostM, h * 0.8f, s.DepthM * 0.4f), Quaternion.identity),
            };
        }

        /// <summary>The space a piece takes (for the "something in the way" check), in its own frame.</summary>
        public static Bounds Footprint(BalanceConfig cfg, StructureKind kind)
        {
            PieceSize s = Pieces.Size(cfg, kind);
            return new Bounds(new Vector3(0f, s.HeightM * 0.5f, 0f), new Vector3(s.WidthM, s.HeightM, s.DepthM));
        }
    }
}
