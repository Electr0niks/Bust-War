using System;
using BustWars.Core.Config;
using BustWars.Core.Inventory;

namespace BustWars.Core.Building
{
    /// <summary>Size of a piece in its own frame: width across, height up, depth along its facing.</summary>
    public readonly struct PieceSize
    {
        public PieceSize(float widthM, float heightM, float depthM)
        {
            WidthM = widthM;
            HeightM = heightM;
            DepthM = depthM;
        }

        public float WidthM { get; }
        public float HeightM { get; }
        public float DepthM { get; }
    }

    /// <summary>
    /// M4: which item places which piece, how big it is (balance.json, building) and the placement grid:
    /// every piece snaps to the same grid and turns by the same step, so neighbors line up without gaps.
    /// </summary>
    public static class Pieces
    {
        public static bool TryKindOf(string itemId, out StructureKind kind)
        {
            switch (itemId)
            {
                case ItemIds.Plank: kind = StructureKind.Plank; return true;
                case ItemIds.StoneWall: kind = StructureKind.StoneWall; return true;
                case ItemIds.Platform: kind = StructureKind.Platform; return true;
                case ItemIds.Ramp: kind = StructureKind.Ramp; return true;
                case ItemIds.TeamDoor: kind = StructureKind.TeamDoor; return true;
                case ItemIds.SlipperyFloor: kind = StructureKind.SlipperyFloor; return true;
                case ItemIds.Trampoline: kind = StructureKind.Trampoline; return true;
                case ItemIds.Fan: kind = StructureKind.Fan; return true;
                case ItemIds.GlassBell: kind = StructureKind.GlassBell; return true;
                case ItemIds.SafetyNet: kind = StructureKind.SafetyNet; return true;
                default: kind = StructureKind.Plank; return false;
            }
        }

        public static PieceSize Size(BalanceConfig cfg, StructureKind kind)
        {
            BuildingConfig b = cfg.building;
            switch (kind)
            {
                case StructureKind.StoneWall: return new PieceSize(b.pieceWidthM, b.stoneWallHeightM, b.stoneWallThicknessM);
                case StructureKind.Platform: return new PieceSize(b.pieceWidthM, b.platformThicknessM, b.pieceWidthM);
                case StructureKind.Ramp: return new PieceSize(b.pieceWidthM, b.rampRiseM, b.rampRunM);
                case StructureKind.TeamDoor: return new PieceSize(b.pieceWidthM, b.stoneWallHeightM, b.doorThicknessM);
                case StructureKind.SlipperyFloor: return new PieceSize(b.pieceWidthM, b.slipperyThicknessM, b.pieceWidthM);
                case StructureKind.Trampoline: return new PieceSize(b.pieceWidthM, b.trampolineHeightM, b.pieceWidthM);
                case StructureKind.Fan: return new PieceSize(b.fanWidthM, b.fanHeightM, b.fanDepthM);
                case StructureKind.GlassBell: return new PieceSize(b.glassBellWidthM, b.glassBellHeightM, b.glassBellWidthM);
                case StructureKind.SafetyNet: return new PieceSize(b.safetyNetWidthM, b.safetyNetHeightM, b.safetyNetThicknessM);
                default: return new PieceSize(b.pieceWidthM, b.plankHeightM, b.plankThicknessM);
            }
        }

        /// <summary>
        /// The bust's own defenses (glass bell, safety net) are not aimed: they fit themselves onto the bust of
        /// the builder's team, the bell over it and the net on the void side of the pedestal.
        /// </summary>
        public static bool AttachesToBust(StructureKind kind) => kind == StructureKind.GlassBell || kind == StructureKind.SafetyNet;

        /// <summary>
        /// A plank against a pedestal (a wedge): the direction from the bust's center, snapped to the rotation
        /// step, in degrees [0, 360). Its yaw is the same, so the plank lies flat against the pedestal.
        /// </summary>
        public static float WedgeYawDeg(float dx, float dz, float stepDeg)
        {
            float yaw = (float)(System.Math.Atan2(dx, dz) * 180.0 / System.Math.PI);
            return AutoYawDeg(yaw, stepDeg > 0f ? stepDeg * 0.5f : 45f, 0);
        }

        /// <summary>Pieces that stand up and follow each other in a line.</summary>
        public static bool IsUpright(StructureKind kind) =>
            kind == StructureKind.StoneWall || kind == StructureKind.Plank || kind == StructureKind.TeamDoor;

        /// <summary>
        /// Two pieces whose spaces overlap may still stand together, so that nothing built leaves a hole: where they
        /// meet (a corner, a wall on the edge of a floor), and when two of the same kind cover each other in part to
        /// close a gap narrower than a piece. Half sizes and offsets along the same two axes.
        /// </summary>
        public static bool MayJoin(BuildingConfig b, StructureKind a, float halfXa, float halfZa, StructureKind other, float halfXb, float halfZb,
            float dx, float dz)
        {
            float ax = System.Math.Abs(dx), az = System.Math.Abs(dz);
            float into = System.Math.Min(halfXa + halfXb - ax, halfZa + halfZb - az);
            if (into <= b.jointOverlapM) return true;
            bool fills = a == StructureKind.StoneWall || a == StructureKind.Plank || a == StructureKind.Platform;
            bool sameWay = System.Math.Abs(halfXa - halfXb) < 0.01f;
            return fills && a == other && sameWay && System.Math.Max(ax, az) >= b.gridM * 0.9f;
        }

        /// <summary>
        /// Along a row: where a piece aimed at <paramref name="at"/> sits against a neighbor centered at
        /// <paramref name="neighbor"/>, edge to edge; unchanged when it does not cover it.
        /// </summary>
        public static float BesideInRow(float at, float neighbor, float widthM)
        {
            float off = at - neighbor, far = System.Math.Abs(off);
            if (far < 0.1f || far > widthM - 0.1f) return at;
            return neighbor + (off > 0f ? widthM : -widthM);
        }

        /// <summary>Nearest grid line.</summary>
        public static float Snap(float valueM, float gridM) =>
            gridM <= 0f ? valueM : (float)System.Math.Round(valueM / gridM, MidpointRounding.AwayFromZero) * gridM;

        /// <summary>
        /// Automatic orientation: the look direction rounded to the rotation step, plus the R corrections.
        /// Always in [0, 360).
        /// </summary>
        public static float AutoYawDeg(float lookYawDeg, float stepDeg, int extraSteps)
        {
            if (stepDeg <= 0f) stepDeg = 90f;
            float yaw = Snap(lookYawDeg, stepDeg) + extraSteps * stepDeg;
            yaw %= 360f;
            return yaw < 0f ? yaw + 360f : yaw;
        }
    }
}
