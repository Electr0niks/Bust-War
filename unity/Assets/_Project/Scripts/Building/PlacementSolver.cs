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
    /// at the same level as the piece it touches; a floor aimed at a floor or at the void carries on from the one
    /// underfoot. Everything snaps to the grid and to the rotation step, and pieces may sink a little into each
    /// other and into the scenery, so nothing leaves a hole. Then the three limits and "something in the way".
    /// Used by the local preview and again by the host, from the same position and yaw.
    /// </summary>
    [NoAutoStaticsCleanup] // only scratch buffers, nothing to reset between plays
    public static class PlacementSolver
    {
        private const float FloorNormalY = 0.7f;
        private const float DropSearchM = 3f;
        private const float ClearanceM = 0.06f;
        private const float SameLevelM = 0.15f;   // bases this close are brought to the same height
        private const float VoidBelowM = 0.6f;    // aimed this far under the feet: the void, or another level
        private const float GroundReliefM = 0.3f; // bumps of the ground never stop a piece
        private const int MaxChain = 4;

        private static readonly RaycastHit[] Hits = new RaycastHit[32];
        private static readonly Collider[] Overlaps = new Collider[48];

        public static bool TryAim(BalanceConfig cfg, StructureKind kind, Vector3 eye, Vector3 look, int extraSteps,
            Collider self, out Placement placement)
        {
            placement = default;
            BuildingConfig b = cfg.building;
            bool aimed = Nearest(eye, look, b.reachM, self, out RaycastHit hit);
            float lookYaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
            float yaw = Pieces.AutoYawDeg(lookYaw, b.rotateStepDeg, extraSteps);
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            PieceSize size = Pieces.Size(cfg, kind);
            if ((kind == StructureKind.Platform || kind == StructureKind.Ramp)
                && TryCarryOn(cfg, kind, eye, lookYaw, yaw, aimed, hit, self, out placement)) return true;
            if (IsWall(kind) && TryStack(cfg, kind, eye, look, self, out placement)) return true;
            if (!aimed) return false;

            if (Pieces.IsUpright(kind) && hit.normal.y < FloorNormalY && TryCarryOnRow(cfg, kind, yaw, hit, out placement)) return true;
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
                if (touched != null) at.y = LevelBeside(cfg, kind, touched, hit.point.y);
                else if (Physics.Raycast(at + Vector3.up * 0.2f, Vector3.down, out RaycastHit floor, DropSearchM, ~0, QueryTriggerInteraction.Ignore))
                    at.y = floor.point.y;
            }
            at.x = Pieces.Snap(at.x, b.gridM);
            at.z = Pieces.Snap(at.z, b.gridM);
            at.y = SameLevel(at);
            if (Pieces.IsUpright(kind)) at = InRow(cfg, kind, at, yaw);
            placement = new Placement(kind, at, yaw);
            return true;
        }

        private static bool IsWall(StructureKind kind) => kind == StructureKind.StoneWall || kind == StructureKind.TeamDoor;

        // A wall goes on top of another when aiming at the upper part of that wall, or at the empty place above it:
        // its top cannot be seen from below, and the third one is far above the eyes.
        private static bool TryStack(BalanceConfig cfg, StructureKind kind, Vector3 eye, Vector3 look, Collider self, out Placement placement)
        {
            placement = default;
            BuildingConfig b = cfg.building;
            float height = Pieces.Size(cfg, kind).HeightM;
            float nearest = float.MaxValue;
            Structure under = null;
            if (Nearest(eye, look, b.stackReachM, self, out RaycastHit hit))
            {
                nearest = hit.distance;
                var touched = hit.collider.GetComponentInParent<Structure>();
                if (touched != null && IsWall(touched.Kind) && hit.normal.y < FloorNormalY
                    && hit.point.y > touched.transform.position.y + height * b.stackAimFraction) under = touched;
            }
            if (under == null)
            {
                var pieces = Structure.Active;
                for (int i = 0; i < pieces.Count; i++)
                {
                    Structure s = pieces[i];
                    float top = s.transform.position.y + height;
                    if (!IsWall(s.Kind) || top < eye.y - 0.2f || WallOn(s, height) != null) continue; // low enough: its top is in sight
                    PieceSize size = Pieces.Size(cfg, s.Kind);
                    Quaternion back = Quaternion.Inverse(s.transform.rotation);
                    var place = new Bounds(new Vector3(0f, height * 1.5f, 0f), new Vector3(size.WidthM, height, size.DepthM));
                    var ray = new Ray(back * (eye - s.transform.position), back * look);
                    if (!place.IntersectRay(ray, out float at) || at >= nearest) continue;
                    nearest = at;
                    under = s;
                }
            }
            if (under == null || nearest > b.stackReachM) return false;
            for (Structure above = WallOn(under, height); above != null; above = WallOn(under, height)) under = above;
            placement = new Placement(kind, under.transform.position + Vector3.up * height, under.transform.eulerAngles.y);
            return true;
        }

        private static Structure WallOn(Structure under, float height)
        {
            Vector3 at = under.transform.position + Vector3.up * height;
            var pieces = Structure.Active;
            for (int i = 0; i < pieces.Count; i++)
                if (IsWall(pieces[i].Kind) && (pieces[i].transform.position - at).sqrMagnitude < 0.3f * 0.3f) return pieces[i];
            return null;
        }

        // Against a piece: its own base, or a roof when a floor is aimed at the upper half of a wall.
        private static float LevelBeside(BalanceConfig cfg, StructureKind kind, Structure touched, float aimedY)
        {
            float foot = touched.transform.position.y, height = Pieces.Size(cfg, touched.Kind).HeightM;
            bool wall = touched.Kind == StructureKind.StoneWall || touched.Kind == StructureKind.TeamDoor;
            return kind == StructureKind.Platform && wall && aimedY > foot + height * 0.5f ? foot + height : foot;
        }

        // The ground is never quite flat: a piece takes the exact level of the closest one around it.
        private static float SameLevel(Vector3 at)
        {
            var pieces = Structure.Active;
            float best = 3f * 3f, y = at.y;
            for (int i = 0; i < pieces.Count; i++)
            {
                Vector3 d = pieces[i].transform.position - at;
                float flat = d.x * d.x + d.z * d.z;
                if (Mathf.Abs(d.y) > SameLevelM || flat >= best) continue;
                best = flat;
                y = pieces[i].transform.position.y;
            }
            return y;
        }

        // Walls in a row go edge to edge, unless the place is too narrow: then they cover each other in part.
        private static Vector3 InRow(BalanceConfig cfg, StructureKind kind, Vector3 at, float yaw)
        {
            bool alongX = IsAlongX(yaw);
            float width = Pieces.Size(cfg, kind).WidthM;
            Vector3 beside = at;
            if (!NeighborInRow(at, alongX, width, out float neighbor)) return at;
            float moved = Pieces.BesideInRow(alongX ? at.x : at.z, neighbor, width);
            if (alongX) beside.x = moved; else beside.z = moved;
            return NeighborInRow(beside, alongX, width, out _) ? at : beside;
        }

        // The closest upright piece of the same row that a piece centered there would cover.
        private static bool NeighborInRow(Vector3 at, bool alongX, float width, out float center)
        {
            center = 0f;
            bool found = false;
            float closest = width - 0.1f;
            var pieces = Structure.Active;
            for (int i = 0; i < pieces.Count; i++)
            {
                Structure s = pieces[i];
                if (!IsUprightAlong(s, alongX)) continue;
                Vector3 d = s.transform.position - at;
                float along = Mathf.Abs(alongX ? d.x : d.z), across = Mathf.Abs(alongX ? d.z : d.x);
                if (across > 0.3f || Mathf.Abs(d.y) > SameLevelM || along >= closest) continue;
                found = true;
                closest = along;
                center = alongX ? s.transform.position.x : s.transform.position.z;
            }
            return found;
        }

        private static bool IsUprightAlong(Structure s, bool alongX) =>
            Pieces.IsUpright(s.Kind) && IsSquare(s.transform.eulerAngles.y) && IsAlongX(s.transform.eulerAngles.y) == alongX;

        // A wall aimed at the face of a wall carries it on, on the side aimed at, instead of standing in front of it.
        private static bool TryCarryOnRow(BalanceConfig cfg, StructureKind kind, float yaw, RaycastHit hit, out Placement placement)
        {
            placement = default;
            var touched = hit.collider.GetComponentInParent<Structure>();
            bool alongX = IsAlongX(yaw);
            if (touched == null || !IsUprightAlong(touched, alongX)) return false;
            Vector3 at = touched.transform.position;
            float width = Pieces.Size(cfg, kind).WidthM, off = alongX ? hit.point.x - at.x : hit.point.z - at.z;
            if (Mathf.Abs(alongX ? hit.normal.x : hit.normal.z) > 0.5f) return false; // its end: right next to it already
            Vector3 step = (alongX ? Vector3.right : Vector3.forward) * (off >= 0f ? width : -width);
            if (NeighborInRow(at + step, alongX, width, out _)) return false;
            placement = new Placement(kind, at + step, yaw);
            return true;
        }

        private static bool IsSquare(float yawDeg) => Mathf.Abs(Mathf.DeltaAngle(Mathf.Round(yawDeg / 90f) * 90f, yawDeg)) < 1f;

        private static bool IsAlongX(float yawDeg) => Mathf.Abs(Mathf.Cos(yawDeg * Mathf.Deg2Rad)) > 0.5f;

        // A floor or a ramp that carries on from a floor: the one aimed at, or the one underfoot when looking at the
        // void (the edge to build from cannot be seen from above). From the ground, the first place past its edge.
        private static bool TryCarryOn(BalanceConfig cfg, StructureKind kind, Vector3 eye, float lookYaw, float yaw, bool aimed, RaycastHit hit,
            Collider self, out Placement placement)
        {
            placement = default;
            Structure from = null;
            RaycastHit under = default;
            float feetY = self != null ? self.bounds.min.y : eye.y - 1.6f;
            if (aimed && hit.normal.y >= FloorNormalY && hit.point.y > feetY - VoidBelowM)
            {
                var on = hit.collider.GetComponentInParent<Structure>();
                if (on != null && (on.Kind == StructureKind.Ramp || (on.Kind == StructureKind.Platform && kind == StructureKind.Platform))) from = on;
            }
            if (from == null)
            {
                if (aimed && (hit.normal.y < FloorNormalY || hit.point.y > feetY - VoidBelowM)) return false;
                if (!Nearest(eye, Vector3.down, eye.y - feetY + 0.6f, self, out under)) return false;
                from = under.collider.GetComponentInParent<Structure>();
            }
            BuildingConfig b = cfg.building;
            float way = Pieces.AutoYawDeg(lookYaw, 90f, 0);
            Vector3 dir = Quaternion.Euler(0f, way, 0f) * Vector3.forward;
            if (from == null) return TryPastEdge(cfg, kind, eye, dir, under.point.y, yaw, out placement);

            float newHalf = Pieces.Size(cfg, kind).DepthM * 0.5f;
            for (int i = 0; i < MaxChain; i++)
            {
                if (!TryTopAlong(cfg, from, dir, out float top)) return false;
                Vector3 at = from.transform.position + dir * (Pieces.Size(cfg, from.Kind).DepthM * 0.5f + newHalf);
                at.y = kind == StructureKind.Platform ? top - b.platformThicknessM : top;
                Vector3 flat = new Vector3(at.x - eye.x, 0f, at.z - eye.z);
                if (flat.magnitude - newHalf > b.reachM) return false;
                Structure there = FloorAt(at, kind == StructureKind.Platform ? at.y : top - b.platformThicknessM);
                if (there == null)
                {
                    placement = new Placement(kind, at, yaw);
                    return true;
                }
                from = there;
            }
            return false;
        }

        // Level to walk on when leaving a floor that way: a ramp is left by its high or its low end.
        private static bool TryTopAlong(BalanceConfig cfg, Structure from, Vector3 dir, out float top)
        {
            top = from.transform.position.y;
            if (from.Kind == StructureKind.Platform) { top += cfg.building.platformThicknessM; return true; }
            if (from.Kind != StructureKind.Ramp) return false;
            float up = Vector3.Dot(from.transform.forward, dir);
            if (up > 0.9f) top += cfg.building.rampRiseM;
            return Mathf.Abs(up) > 0.9f;
        }

        private static Structure FloorAt(Vector3 at, float baseY)
        {
            var pieces = Structure.Active;
            for (int i = 0; i < pieces.Count; i++)
            {
                Vector3 d = pieces[i].transform.position - at;
                if (pieces[i].Kind == StructureKind.Platform && Mathf.Abs(d.x) < 0.9f && Mathf.Abs(d.z) < 0.9f
                    && Mathf.Abs(pieces[i].transform.position.y - baseY) < SameLevelM) return pieces[i];
            }
            return null;
        }

        private static bool TryPastEdge(BalanceConfig cfg, StructureKind kind, Vector3 eye, Vector3 dir, float groundY, float yaw, out Placement placement)
        {
            placement = default;
            BuildingConfig b = cfg.building;
            for (float d = b.reachM; d > 0.5f; d -= 0.25f)
            {
                Vector3 at = eye + dir * d;
                at.x = Pieces.Snap(at.x, b.gridM);
                at.z = Pieces.Snap(at.z, b.gridM);
                at.y = groundY;
                if (Ground(at) || !Ground(at - dir * (b.pieceWidthM * 0.5f + 0.15f))) continue;
                if (kind == StructureKind.Platform) at.y -= b.platformThicknessM;
                placement = new Placement(kind, at, yaw);
                return true;
            }
            return false;

            bool Ground(Vector3 p) => Physics.Raycast(p + Vector3.up * 0.4f, Vector3.down, 0.8f, ~0, QueryTriggerInteraction.Ignore);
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

        // Players, the bust, a gold generator or another piece inside the space it takes. Loose objects get pushed.
        // Pieces may meet (Pieces.MayJoin) and the scenery only stops a piece that would be deep inside it.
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
                var piece = Overlaps[i].GetComponentInParent<Structure>();
                if (piece != null ? MayJoin(cfg, p, piece) : IsScenery(Overlaps[i])) continue;
                return true;
            }

            float side = cfg.building.sceneryOverlapM, relief = Mathf.Min(GroundReliefM, box.size.y * 0.5f);
            Vector3 core = new Vector3(Mathf.Max(half.x - side, 0.01f), Mathf.Max(half.y - relief * 0.5f, 0.01f), Mathf.Max(half.z - side, 0.01f));
            n = Physics.OverlapBoxNonAlloc(center + Vector3.up * (relief * 0.5f), core, Overlaps, p.Rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (Overlaps[i].attachedRigidbody == null && Overlaps[i].GetComponentInParent<Structure>() == null) return true;
            return false;
        }

        private static bool IsScenery(Collider c) => c.attachedRigidbody == null && !(c is CharacterController)
            && c.GetComponentInParent<Bust.BustController>() == null && c.GetComponentInParent<Economy.GoldGeneratorView>() == null
            && c.GetComponentInParent<Match.RarePedestal>() == null;

        private static bool MayJoin(BalanceConfig cfg, Placement p, Structure other)
        {
            float otherYaw = other.transform.eulerAngles.y;
            if (!IsSquare(p.YawDeg) || !IsSquare(otherYaw)) return false; // a wedge lies at an angle
            PieceSize a = Pieces.Size(cfg, p.Kind), o = Pieces.Size(cfg, other.Kind);
            bool ax = IsAlongX(p.YawDeg), ox = IsAlongX(otherYaw);
            Vector3 d = p.Position - other.transform.position;
            if (d.y > o.HeightM - SameLevelM || -d.y > a.HeightM - SameLevelM) return true; // one stands on the other
            return Pieces.MayJoin(cfg.building, p.Kind, (ax ? a.WidthM : a.DepthM) * 0.5f, (ax ? a.DepthM : a.WidthM) * 0.5f,
                other.Kind, (ox ? o.WidthM : o.DepthM) * 0.5f, (ox ? o.DepthM : o.WidthM) * 0.5f, d.x, d.z);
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
