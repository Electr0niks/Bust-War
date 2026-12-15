using System.Collections.Generic;
using BustWars.Core.Building;
using BustWars.Core.Config;
using BustWars.Core.Match;
using BustWars.Core.Math;
using BustWars.Game.Inventory;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Building
{
    /// <summary>Where a piece would go: bottom center, yaw, and what it is.</summary>
    public readonly struct Placement
    {
        public Placement(StructureKind kind, Vector3 position, float yawDeg, bool wedge = false)
        {
            Kind = kind;
            Position = position;
            YawDeg = yawDeg;
            Wedge = wedge;
        }

        /// <summary>A plank fitted against a bust's pedestal.</summary>
        public bool Wedge { get; }

        public StructureKind Kind { get; }
        public Vector3 Position { get; }
        public float YawDeg { get; }
        public Quaternion Rotation => Quaternion.Euler(0f, YawDeg, 0f);
    }

    /// <summary>
    /// M4: turns "this player looks there" into a placement (GDD section 9, building comfort): on a floor the
    /// piece sits where the crosshair is; against a side (a wall, the edge of a platform) it goes next to it,
    /// at the same level as the piece it touches, so bridges and walls extend without gaps. Everything snaps
    /// to the grid and to the rotation step. Then the three limits and "something in the way".
    /// Used by the local preview and again by the host, from the same position and yaw.
    /// </summary>
    [NoAutoStaticsCleanup] // only scratch buffers, nothing to reset between plays
    public static class PlacementSolver
    {
        private const float FloorNormalY = 0.7f;
        private const float DropSearchM = 3f;
        private const float ClearanceM = 0.06f;

        private static readonly RaycastHit[] Hits = new RaycastHit[16];
        private static readonly Collider[] Overlaps = new Collider[16];

        public static bool TryAim(BalanceConfig cfg, StructureKind kind, Vector3 eye, Vector3 look, int extraSteps,
            Collider self, out Placement placement)
        {
            placement = default;
            BuildingConfig b = cfg.building;
            if (!Nearest(eye, look, b.reachM, self, out RaycastHit hit)) return false;

            float lookYaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
            float yaw = Pieces.AutoYawDeg(lookYaw, b.rotateStepDeg, extraSteps);
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            PieceSize size = Pieces.Size(cfg, kind);

            if (kind == StructureKind.Plank && TryWedge(cfg, hit.point, out placement)) return true;

            Vector3 at = hit.point;
            if (hit.normal.y < FloorNormalY)
            {
                // Against a side: right next to it, on the same level as the piece touched (or the ground below).
                Vector3 n = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
                float half = Mathf.Abs(Vector3.Dot(n, rot * Vector3.right)) * size.WidthM * 0.5f
                           + Mathf.Abs(Vector3.Dot(n, rot * Vector3.forward)) * size.DepthM * 0.5f;
                at += n * (half + 0.02f);
                var touched = hit.collider.GetComponentInParent<Structure>();
                if (touched != null) at.y = touched.transform.position.y;
                else if (Physics.Raycast(at + Vector3.up * 0.2f, Vector3.down, out RaycastHit floor, DropSearchM, ~0, QueryTriggerInteraction.Ignore))
                    at.y = floor.point.y;
            }
            at.x = Pieces.Snap(at.x, b.gridM);
            at.z = Pieces.Snap(at.z, b.gridM);
            placement = new Placement(kind, at, yaw);
            return true;
        }

        // A plank aimed at a pedestal, or at the ground right next to it, lies flat against it as a wedge
        // (GDD section 9, smart snapping).
        private static bool TryWedge(BalanceConfig cfg, Vector3 aimed, out Placement placement)
        {
            placement = default;
            BuildingConfig b = cfg.building;
            var busts = Bust.BustController.All;
            for (int i = 0; i < busts.Count; i++)
            {
                Vector3 baseAt = busts[i].PedestalBase;
                Vector3 flat = new Vector3(aimed.x - baseAt.x, 0f, aimed.z - baseAt.z);
                if (flat.magnitude > b.pedestalRadiusM + b.wedgeSnapRangeM || aimed.y > baseAt.y + b.pedestalHeightM + 0.05f) continue;
                if (flat.sqrMagnitude < 1e-4f) continue;
                float yaw = Pieces.WedgeYawDeg(flat.x, flat.z, b.rotateStepDeg);
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                Vector3 at = baseAt + dir * (b.pedestalRadiusM + b.plankThicknessM * 0.5f + 0.02f);
                placement = new Placement(StructureKind.Plank, at, yaw, wedge: true);
                return true;
            }
            return false;
        }

        /// <summary>
        /// The glass bell or the safety net of a team: on its bust, if the builder stands close enough.
        /// With no bust on this map, never near enough.
        /// </summary>
        public static bool TryBustAnchor(BalanceConfig cfg, StructureKind kind, Team team, Vector3 builder, out Placement placement,
            out bool nearEnough)
        {
            placement = default;
            nearEnough = false;
            Bust.BustController bust = Bust.BustController.Of(team);
            if (bust == null) return true; // no bust on this map: never near enough (the refusal says why)
            placement = bust.AnchorFor(kind);
            Vector3 d = builder - bust.PedestalBase;
            d.y = 0f;
            nearEnough = d.magnitude <= cfg.building.bustPieceRangeM;
            return true;
        }

        /// <summary>The rules (offline or host) and the local preview: OK, or why not.</summary>
        public static PlacementResult Check(BalanceConfig cfg, Placement p, Team team, IEnumerable<FlatVector> protectedPoints)
        {
            float top = p.Position.y + Pieces.Size(cfg, p.Kind).HeightM; // the islands' ground is Y = 0
            PlacementResult rules = PlacementRules.Check(cfg, new FlatVector(p.Position.x, p.Position.z), top,
                Structure.CountOf(team), Match.MatchDirector.IsPreparation, Match.BaseZone.IsInOwnBase(team, p.Position), protectedPoints);
            if (rules != PlacementResult.Ok) return rules;
            if (p.Kind == StructureKind.GlassBell) return BellCheck(cfg, p);
            return InTheWay(cfg, p) ? PlacementResult.Blocked : PlacementResult.Ok;
        }

        // The bell goes over the bust: only another bell, or a player standing where its glass would be, is in
        // its way (said plainly: the players around the bust must step back).
        private static PlacementResult BellCheck(BalanceConfig cfg, Placement p)
        {
            var pieces = Structure.Active;
            for (int i = 0; i < pieces.Count; i++)
                if (pieces[i].Kind == StructureKind.GlassBell && (pieces[i].transform.position - p.Position).sqrMagnitude < 0.25f)
                    return PlacementResult.Blocked;
            foreach (PieceBox glass in PieceShapes.Boxes(cfg, p.Kind))
            {
                Vector3 center = p.Position + p.Rotation * glass.Center;
                int n = Physics.OverlapBoxNonAlloc(center, glass.Size * 0.5f, Overlaps, p.Rotation * glass.Rotation, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                    if (Overlaps[i] is CharacterController) return PlacementResult.PlayerInTheWay;
            }
            return PlacementResult.Ok;
        }

        // Players, the bust, the islands' rock or another piece inside the space it takes. Loose objects get pushed.
        private static bool InTheWay(BalanceConfig cfg, Placement p)
        {
            Bounds box = PieceShapes.Footprint(cfg, p.Kind);
            Vector3 center = p.Position + p.Rotation * box.center;
            Vector3 half = Vector3.Max(box.extents - Vector3.one * ClearanceM, Vector3.one * 0.01f);
            int n = Physics.OverlapBoxNonAlloc(center, half, Overlaps, p.Rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Rigidbody body = Overlaps[i].attachedRigidbody;
                if (body != null && !body.isKinematic && body.GetComponent<WorldItem>() != null) continue;
                return true;
            }
            return false;
        }

        // First thing hit that is not the builder's own body or a loose object.
        private static bool Nearest(Vector3 eye, Vector3 look, float reach, Collider self, out RaycastHit best)
        {
            best = default;
            int n = Physics.RaycastNonAlloc(eye, look, Hits, reach, ~0, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = Hits[i];
                if (h.collider == self || h.distance >= bestDist) continue;
                if (h.collider.attachedRigidbody != null && h.collider.attachedRigidbody.GetComponent<WorldItem>() != null) continue;
                best = h;
                bestDist = h.distance;
            }
            return bestDist < float.MaxValue;
        }

        /// <summary>Text key of a refusal (placement.&lt;Result&gt;, like every player-facing enum), null when OK.</summary>
        public static string ReasonKey(PlacementResult result) => result == PlacementResult.Ok ? null : "placement." + result;
    }
}
