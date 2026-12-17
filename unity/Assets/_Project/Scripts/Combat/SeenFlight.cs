using System;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>
    /// Host only, on a projectile sent by a player on another machine: it is compared with the players where that
    /// shooter saw them (a moment ago), not where they are now. While it lasts, the bodies of today are ignored.
    /// </summary>
    public sealed class SeenFlight : MonoBehaviour
    {
        private PlayerVitals _shooter;
        private float _lagSec;
        private float _radius;
        private Vector3 _from;
        private Collider[] _colliders;
        private Rigidbody _body;
        private Action<PlayerVitals, Vector3, Vector3> _onHit;
        private bool _active;

        /// <param name="from">Where the flight starts being checked (the eyes: someone very close counts too).</param>
        /// <param name="onHit">The player hit, the point on the body, the way the projectile was going.</param>
        public static void Begin(GameObject projectile, PlayerVitals shooter, Vector3 from, float lagSec, Action<PlayerVitals, Vector3, Vector3> onHit)
        {
            if (lagSec <= 0f) return;
            if (!projectile.TryGetComponent(out SeenFlight flight)) flight = projectile.AddComponent<SeenFlight>();
            flight.End();
            flight._shooter = shooter;
            flight._lagSec = lagSec;
            flight._from = from;
            flight._radius = RadiusOf(projectile);
            flight._onHit = onHit;
            flight._colliders = projectile.GetComponentsInChildren<Collider>();
            flight._body = projectile.GetComponent<Rigidbody>();
            flight._active = true;
            flight.IgnoreBodies(true);
        }

        public static void End(GameObject projectile)
        {
            if (projectile.TryGetComponent(out SeenFlight flight)) flight.End();
        }

        /// <summary>Thickness of a projectile, from its collision shape (also read on a prefab).</summary>
        public static float RadiusOf(GameObject projectile)
        {
            switch (projectile.GetComponentInChildren<Collider>(true))
            {
                case SphereCollider ball: return ball.radius;
                case BoxCollider box: return Mathf.Min(box.size.x, box.size.y, box.size.z) * 0.5f;
                default: return 0.1f;
            }
        }

        private void End()
        {
            if (!_active) return;
            _active = false;
            _onHit = null;
            IgnoreBodies(false);
        }

        private void OnDisable() => End();

        private void IgnoreBodies(bool ignore)
        {
            foreach (PlayerMotor body in PlayerMotor.All)
            {
                if (_shooter != null && body.gameObject == _shooter.gameObject) continue; // looked after by the projectile itself
                foreach (Collider c in _colliders) if (c != null) Physics.IgnoreCollision(c, body.Controller, ignore);
            }
        }

        private void FixedUpdate()
        {
            if (!_active || _body == null) return;
            // The step physics is about to take: a hit must be found before the wall this step may also reach.
            float dt = Time.fixedDeltaTime;
            Vector3 to = _body.position + _body.linearVelocity * dt + Physics.gravity * (0.5f * dt * dt), way = to - _from;
            float length = way.magnitude;
            if (length < 1e-4f) return;
            Vector3 dir = way / length, from = _from;
            _from = to;

            PlayerVitals hit = null;
            float nearest = float.MaxValue, height = 0f;
            foreach (PlayerMotor body in PlayerMotor.All)
            {
                if (!body.TryGetComponent(out PlayerVitals vitals) || vitals == _shooter || vitals.IsDead) continue;
                if (!body.TryGetComponent(out PredictedMotor past) || !past.TryPast(_lagSec, out Vector3 feet, out float tall)) continue;
                if (!BodySweep.Touches(from, dir, length, _radius, feet, tall, body.Controller.radius, out float along, out float h)
                    || along >= nearest) continue;
                nearest = along;
                hit = vitals;
                height = h;
            }
            // Shown on the body where it is now, at the height it was hit.
            if (hit != null) _onHit?.Invoke(hit, hit.transform.position + Vector3.up * height, dir);
        }
    }
}
