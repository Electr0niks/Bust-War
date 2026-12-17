using BustWars.Game.Inventory;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>
    /// On the machine of a player who is not the host: the projectile leaves the hand at once instead of after a
    /// round trip. Only a picture, on the same curve as the real one, which stays hidden until it has caught up.
    /// </summary>
    public sealed class FlightGhost : MonoBehaviour
    {
        private const float CaughtUpM = 0.7f;
        private const float NoAnswerSec = 2f;

        private GameObject _shooter;
        private Vector3 _velocity;
        private float _radius;
        private float _lagSec;
        private bool _pointsForward;
        private Vector3 _spinDeg;
        private float _hitDamage;
        private GameObject _real;
        private Renderer[] _hidden = new Renderer[0];
        private bool _answered;
        private float _startedAt;
        private float _landedAt = -1f;
        private readonly RaycastHit[] _hits = new RaycastHit[16];

        /// <param name="hitDamage">Shown when it meets an enemy; 0 for an object that hurts nobody.</param>
        public static FlightGhost Launch(GameObject prefab, GameObject shooter, Vector3 eye, Vector3 at, Vector3 velocity, float lagSec,
            bool pointsForward, Vector3 spinDeg, float hitDamage)
        {
            var go = new GameObject("FlightGhost");
            go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(velocity.sqrMagnitude > 1e-4f ? velocity : Vector3.forward));
            foreach (MeshFilter mesh in prefab.GetComponentsInChildren<MeshFilter>())
            {
                if (!mesh.TryGetComponent(out MeshRenderer look) || !look.enabled) continue;
                var part = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetParent(go.transform, false);
                Transform root = prefab.transform;
                part.transform.localPosition = root.InverseTransformPoint(mesh.transform.position);
                part.transform.localRotation = Quaternion.Inverse(root.rotation) * mesh.transform.rotation;
                part.transform.localScale = mesh.transform.lossyScale;
                part.GetComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                part.GetComponent<MeshRenderer>().sharedMaterials = look.sharedMaterials;
            }
            var ghost = go.AddComponent<FlightGhost>();
            ghost._shooter = shooter;
            ghost._velocity = velocity;
            ghost._radius = SeenFlight.RadiusOf(prefab);
            ghost._lagSec = lagSec;
            ghost._pointsForward = pointsForward;
            ghost._spinDeg = spinDeg;
            ghost._hitDamage = hitDamage;
            ghost._startedAt = Time.time;
            ghost.Meet(eye, at); // someone or something right in front of the eyes
            return ghost;
        }

        /// <summary>The host's answer: the real projectile, or null when it refused.</summary>
        public void Follow(GameObject real)
        {
            _answered = true;
            _real = real;
            if (real == null) return;
            _hidden = System.Array.FindAll(real.GetComponentsInChildren<Renderer>(), r => r.enabled);
            foreach (Renderer r in _hidden) r.enabled = false;
        }

        private void OnDestroy()
        {
            foreach (Renderer r in _hidden) if (r != null) r.enabled = true;
        }

        private void Update()
        {
            bool gone = _answered ? _real == null || !_real.activeInHierarchy : Time.time - _startedAt > NoAnswerSec;
            if (gone)
            {
                Destroy(gameObject);
                return;
            }
            if (_landedAt < 0f)
            {
                float dt = Time.deltaTime;
                Vector3 from = transform.position, to = from + _velocity * dt + Physics.gravity * (0.5f * dt * dt);
                _velocity += Physics.gravity * dt;
                transform.position = to;
                if (_pointsForward) transform.rotation = Quaternion.LookRotation(_velocity);
                else transform.Rotate(_spinDeg * dt, Space.World);
                Meet(from, to);
                return;
            }
            // It waits where it landed; the real one gets there a moment later and takes over.
            if (_real == null) return;
            bool close = (_real.transform.position - transform.position).sqrMagnitude < CaughtUpM * CaughtUpM;
            if (close || Time.time - _landedAt > _lagSec + 0.15f) Destroy(gameObject);
        }

        private void Meet(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            float length = way.magnitude, nearest = float.MaxValue;
            if (length < 1e-5f) return;
            Vector3 dir = way / length;
            int n = Physics.SphereCastNonAlloc(from, _radius, dir, _hits, length, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = _hits[i].collider;
                if (_hits[i].distance <= 0f || c is CharacterController || (_real != null && c.transform.IsChildOf(_real.transform))) continue;
                nearest = Mathf.Min(nearest, _hits[i].distance);
            }
            PlayerVitals met = null;
            foreach (PlayerMotor body in PlayerMotor.All)
            {
                if (body.gameObject == _shooter || !body.TryGetComponent(out PlayerVitals vitals) || vitals.IsDead) continue;
                Vector3 feet = body.TryGetComponent(out PlayerLook look) ? look.Drawn.position : body.transform.position;
                if (!BodySweep.Touches(from, dir, length, _radius, feet, body.Controller.height, body.Controller.radius, out float along, out _)
                    || along >= nearest) continue;
                nearest = along;
                met = vitals;
            }
            if (nearest == float.MaxValue) return;
            transform.position = from + dir * nearest;
            _landedAt = Time.time;
            if (met == null) return;
            foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false; // never hangs in front of a body
            bool enemy = _shooter.TryGetComponent(out PlayerVitals me) && me.Team != met.Team;
            if (_hitDamage > 0f && enemy && !met.IsInvulnerable) met.PlayHurtAhead(_hitDamage, transform.position);
        }
    }
}
