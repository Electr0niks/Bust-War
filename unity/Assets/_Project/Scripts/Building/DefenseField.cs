using BustWars.Core.Building;
using BustWars.Core.Config;
using BustWars.Core.Match;
using UnityEngine;

namespace BustWars.Game.Building
{
    /// <summary>What the defenses do to a player during one movement step.</summary>
    public struct DefenseEffect
    {
        public Vector3 Carry;        // m/s added on top of the player's own movement (slippery floor, fans)
        public float Control;        // share of their own movement the player keeps (1 = all)
        public Structure Slippery;   // the enemy slippery floor under the player, if any
        public Structure Trampoline; // the enemy trampoline under the player, if any
    }

    /// <summary>
    /// M4: effects of the slippery floor, the trampoline and the fan on a player (GDD section 9). Called by the
    /// movement simulation itself, so the host and a predicting client compute the same thing from the same
    /// pieces. Each piece pushes along its facing: the way its builder was looking when placing it.
    /// </summary>
    public static class DefenseField
    {
        private const float GroundProbeM = 0.3f;
        private static readonly RaycastHit[] Hits = new RaycastHit[8];

        public static DefenseEffect Sample(BalanceConfig cfg, Vector3 feet, float height, float radius, Team team, bool grounded)
        {
            var fx = new DefenseEffect { Control = 1f };
            if (cfg == null) return fx;
            DefensesConfig d = cfg.defenses;

            if (grounded && GroundPiece(feet) is Structure ground && DefenseRules.ActsOn(ground.Kind, ground.Team, team))
            {
                if (ground.Kind == StructureKind.SlipperyFloor)
                {
                    fx.Slippery = ground;
                    fx.Control = d.slipperyControl;
                    fx.Carry += Flat(ground.transform.forward) * d.slipperyPushSpeed;
                }
                else if (ground.Kind == StructureKind.Trampoline)
                    fx.Trampoline = ground;
            }

            Vector3 body = feet + Vector3.up * (height * 0.5f);
            var fans = Structure.Active;
            for (int i = 0; i < fans.Count; i++)
            {
                Structure fan = fans[i];
                if (fan.Kind != StructureKind.Fan || !InStream(cfg, fan, body, height, radius)) continue;
                fx.Carry += Flat(fan.transform.forward) * d.fanPlayerSpeed;
            }
            return fx;
        }

        /// <summary>The middle of a fan's front face, where its stream starts.</summary>
        public static Vector3 FanMouth(BalanceConfig cfg, Structure fan)
        {
            PieceSize s = Pieces.Size(cfg, StructureKind.Fan);
            return fan.transform.position + Vector3.up * (s.HeightM * 0.5f) + fan.transform.forward * (s.DepthM * 0.5f);
        }

        /// <summary>
        /// In front of the fan, within its range, at the height of its face, with no piece in between
        /// (a plank in front blocks it, GDD section 9).
        /// </summary>
        public static bool InStream(BalanceConfig cfg, Structure fan, Vector3 point, float bodyHeight, float radius)
        {
            PieceSize s = Pieces.Size(cfg, StructureKind.Fan);
            Vector3 mouth = FanMouth(cfg, fan);
            Vector3 to = point - mouth;
            float along = Vector3.Dot(to, fan.transform.forward);
            float across = Vector3.Dot(to, fan.transform.right);
            if (!DefenseRules.InFanStream(along, across, cfg.defenses.fanRangeM, s.WidthM * 0.5f + radius)) return false;
            if (Mathf.Abs(to.y) > (s.HeightM + bodyHeight) * 0.5f) return false;
            return !PieceInBetween(fan, mouth, point);
        }

        private static bool PieceInBetween(Structure fan, Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from;
            float dist = dir.magnitude;
            if (dist < 1e-3f) return false;
            int n = Physics.RaycastNonAlloc(from, dir / dist, Hits, dist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Structure piece = Hits[i].collider.GetComponentInParent<Structure>();
                if (piece != null && piece != fan) return true;
            }
            return false;
        }

        // The piece right under the feet (the nearest ground hit), if it is one.
        private static Structure GroundPiece(Vector3 feet)
        {
            int n = Physics.RaycastNonAlloc(feet + Vector3.up * 0.1f, Vector3.down, Hits, GroundProbeM, ~0, QueryTriggerInteraction.Ignore);
            int best = -1;
            for (int i = 0; i < n; i++)
            {
                if (Hits[i].collider is CharacterController) continue;
                if (best < 0 || Hits[i].distance < Hits[best].distance) best = i;
            }
            return best >= 0 ? Hits[best].collider.GetComponentInParent<Structure>() : null;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.zero;
        }
    }
}
