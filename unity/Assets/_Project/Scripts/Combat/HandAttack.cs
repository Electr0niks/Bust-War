using BustWars.Core.Combat;
using BustWars.Core.Config;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Feel;
using BustWars.Game.Inventory;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>
    /// M1 step 7: left click with an empty or non-throwable slot punches. Knockback comes from
    /// Core.Combat.HitResolver (hand: 2 m, more with momentum). Pushes training dummies and loose objects.
    /// </summary>
    public sealed class HandAttack : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private ItemThrower thrower;
        [SerializeField] private Transform view;
        [SerializeField] private float rangeM = 2.2f;
        [SerializeField] private float radiusM = 0.3f;
        [Tooltip("Speed given to a loose object per meter of knockback.")]
        [SerializeField] private float objectSpeedPerKnockbackM = 2.5f;

        private readonly RaycastHit[] _hits = new RaycastHit[8];
        private BalanceConfig _balance;
        private CharacterController _body;
        private float _readyAt;

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            if (_balance == null) { enabled = false; return; }
            _body = GetComponent<CharacterController>();
        }

        private void Update()
        {
            if (!input.AttackPressed || thrower.HasThrowableSelected || motor.Model.Launched) return;
            if (Time.time < _readyAt) return;
            _readyAt = Time.time + _balance.weapons.hand.cooldownSec;
            Punch();
        }

        private void Punch()
        {
            Vector3 dir = view.forward;
            int n = Physics.SphereCastNonAlloc(view.position, radiusM, dir, _hits, rangeM, ~0, QueryTriggerInteraction.Ignore);
            int best = -1;
            for (int i = 0; i < n; i++)
            {
                if (_hits[i].collider == _body || _hits[i].distance <= 0f) continue;
                if (best < 0 || _hits[i].distance < _hits[best].distance) best = i;
            }
            if (best < 0)
            {
                SfxPlayer.Play2D(Sfx.Swing, 0.5f);
                return;
            }

            RaycastHit hit = _hits[best];
            Vector3 v = motor.Velocity;
            HitOutcome outcome = HitResolver.Melee(_balance, _balance.weapons.hand, HitZone.Body,
                new Vector2(v.x, v.z).magnitude, v.y);
            Vector3 push = Vector3.ProjectOnPlane(dir, Vector3.up).normalized;

            if (hit.collider.GetComponentInParent<TrainingDummy>() is TrainingDummy dummy)
                dummy.Push(push, outcome.KnockbackM);
            else if (hit.rigidbody != null && !hit.rigidbody.isKinematic)
                hit.rigidbody.AddForce((push + Vector3.up * 0.3f) * (outcome.KnockbackM * objectSpeedPerKnockbackM),
                    ForceMode.VelocityChange);

            SfxPlayer.PlayAt(Sfx.Paf, hit.point);
            ImpactFx.Emit(Fx.Flash, hit.point, 1, new Color(1f, 0.95f, 0.7f, 0.9f));
            GameFeel.Light();
        }
    }
}
