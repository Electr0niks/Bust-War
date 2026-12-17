using BustWars.Core.Config;
using BustWars.Game.Config;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>
    /// M3 step 4: the swap ball (GDD section 7), thrown on a curve. The first player it hits, enemy or teammate,
    /// swaps places with the thrower. Anything else, or flying past rareItems.swapBall.maxRangeM, and it is lost.
    /// </summary>
    [RequireComponent(typeof(WorldItem))]
    public sealed class SwapBall : MonoBehaviour
    {
        private BalanceConfig _balance;
        private WorldItem _item;
        private bool _flying;
        private Vector3 _from;

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            _item = GetComponent<WorldItem>();
            _item.Thrown += OnThrown;
        }

        private void OnDestroy() => _item.Thrown -= OnThrown;

        private void OnEnable() => _flying = false;

        private void OnThrown()
        {
            if (!Net.HasAuthority || _item.Thrower == null || _balance == null) return;
            // Dropped at one's feet (G) it is just an object again: only a real throw flies.
            if (_item.Body.linearVelocity.magnitude < _balance.throwing.minSpeed * 0.9f) return;
            _flying = true;
            _from = transform.position;
            _item.Locked = true;
        }

        private void Update()
        {
            if (!_flying || !Net.HasAuthority || _balance == null) return;
            float max = _balance.rareItems.swapBall.maxRangeM;
            if ((transform.position - _from).sqrMagnitude > max * max) Lose();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!_flying || !Net.HasAuthority) return;
            Meet(collision.collider.GetComponentInParent<PlayerVitals>());
        }

        /// <summary>Rules: it met a player (they swap places), or anything else (null: it is lost).</summary>
        public void Meet(PlayerVitals target)
        {
            if (!_flying) return;
            PlayerVitals thrower = _item.Thrower;
            if (target == null || target == thrower || target.IsDead || thrower == null || thrower.IsDead)
            {
                Lose();
                return;
            }
            Swap(thrower, target);
        }

        private void Swap(PlayerVitals a, PlayerVitals b)
        {
            _flying = false;
            Transform ta = a.transform, tb = b.transform;
            Vector3 pa = ta.position, pb = tb.position;
            Quaternion ra = ta.rotation, rb = tb.rotation;
            // Each keeps the way it was facing: only the places change.
            a.GetComponent<PlayerMotor>().Teleport(pb, ra);
            b.GetComponent<PlayerMotor>().Teleport(pa, rb);
            Physics.SyncTransforms();
            RareItemFx.Announce(gameObject, RareFx.Swap, pa, pb);
            Match.MatchMoments.AuthorityReport(Core.Match.MomentKind.Swap, a, b);
            Net.Despawn(gameObject);
        }

        private void Lose()
        {
            _flying = false;
            RareItemFx.Announce(gameObject, RareFx.Lost, transform.position, transform.position);
            Net.Despawn(gameObject);
        }
    }
}
