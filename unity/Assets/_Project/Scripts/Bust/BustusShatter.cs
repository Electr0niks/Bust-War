using BustWars.Game.Audio;
using BustWars.Game.Feel;
using UnityEngine;

namespace BustWars.Game.Bust
{
    /// <summary>
    /// M6: after his fall, Bustus breaks into a few big pieces on impact (GDD section 11.1). Every machine sees
    /// the impact by itself (the falling bust suddenly stops). The pieces are only for show: they hop and lie
    /// on the ground without pushing anyone. Over the void there is no impact, he just disappears below.
    /// </summary>
    [RequireComponent(typeof(BustController))]
    public sealed class BustusShatter : MonoBehaviour
    {
        [SerializeField] private Transform model;
        [SerializeField] private Transform head;
        [SerializeField] private Transform pieces;
        [SerializeField] private float minImpactSpeed = 3f;
        [SerializeField] private float stoppedSec = 0.06f;
        [Tooltip("Fallen but held up by a column or a wall: he breaks once he has been still this long.")]
        [SerializeField] private float leaningSec = 0.4f;
        [SerializeField] private float stillSpeed = 0.3f;
        [SerializeField] private float burstSpeed = 3.5f;
        [SerializeField] private float gravity = 18f;
        [SerializeField] private float restHeightM = 0.5f;

        private sealed class Chunk
        {
            public Transform Body;
            public Vector3 Velocity;
            public Vector3 Spin;
            public bool Resting;
        }

        private BustController _bust;
        private Transform _broken;
        private Chunk[] _chunks;
        private Vector3 _lastHeadPos;
        private float _topSpeed;
        private float _slowSec;
        private float _stillSec;
        private bool _replaying;

        public bool IsBroken => _broken != null;

        private void Awake() => _bust = GetComponent<BustController>();
        private void OnEnable() => _bust.WasReset += Repair;
        private void OnDisable() => _bust.WasReset -= Repair;

        private void FixedUpdate()
        {
            if (_broken == null) return;
            if (_bust.HasFallen) MoveChunks(Time.fixedDeltaTime);
            else Repair();
        }

        // The head travels the furthest: its speed tells the impact, even when he topples on the spot. Watched
        // per frame: online the bust moves with the frames, not with the physics steps.
        private void LateUpdate()
        {
            Vector3 pos = head.position;
            float dt = Time.deltaTime;
            float speed = dt > 0f ? (pos - _lastHeadPos).magnitude / dt : 0f;
            _lastHeadPos = pos;
            if (_broken != null || _replaying || dt <= 0f) return;
            if (!_bust.HasFallen || Time.timeScale < 0.99f) // standing, or the hit-stop is playing
            {
                _topSpeed = 0f;
                _slowSec = 0f;
                _stillSec = 0f;
                return;
            }
            _topSpeed = Mathf.Max(speed, _topSpeed * Mathf.Exp(-dt * 2f));
            _slowSec = speed < _topSpeed * 0.45f ? _slowSec + dt : 0f;
            _stillSec = speed < stillSpeed ? _stillSec + dt : 0f;
            // Rocking on the edge of the pedestal is not an impact: he must be lying down.
            bool down = transform.up.y < 0.5f;
            bool impact = down && _topSpeed > minImpactSpeed && _slowSec >= stoppedSec;
            if (impact || _stillSec >= leaningSec) Break();
        }

        private void Break()
        {
            _broken = new GameObject(name + "_Broken").transform;
            Transform rest = Instantiate(pieces, pieces.position, pieces.rotation, _broken);
            rest.gameObject.SetActive(true);
            Instantiate(head, head.position, head.rotation, rest);
            _chunks = new Chunk[rest.childCount];
            for (int i = 0; i < _chunks.Length; i++)
            {
                Transform body = rest.GetChild(i);
                Vector3 outward = body.position - transform.position;
                outward.y = 0f;
                _chunks[i] = new Chunk
                {
                    Body = body,
                    Velocity = outward.normalized * (burstSpeed * Random.Range(0.4f, 1f)) + Vector3.up * (burstSpeed * Random.Range(0.6f, 1.2f)),
                    Spin = Random.insideUnitSphere * 220f
                };
            }
            model.gameObject.SetActive(false);
            foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false; // nothing invisible left behind
            GetComponent<Rigidbody>().isKinematic = true;
            SfxPlayer.PlayAt(Sfx.BreakStone, head.position);
            ImpactFx.Emit(Fx.Chips, head.position, 24, new Color(0.93f, 0.92f, 0.88f));
            ImpactFx.Emit(Fx.Dust, head.position, 20, new Color(0.9f, 0.88f, 0.82f, 0.7f));
        }

        private void MoveChunks(float dt)
        {
            foreach (Chunk c in _chunks)
            {
                if (c.Resting || c.Body.position.y < -200f) continue;
                c.Velocity += Vector3.down * (gravity * dt);
                Vector3 step = c.Velocity * dt;
                if (c.Velocity.y < 0f && HitsGround(c.Body.position, restHeightM - step.y, out float groundY))
                {
                    c.Body.position = new Vector3(c.Body.position.x, groundY + restHeightM, c.Body.position.z);
                    c.Velocity = new Vector3(c.Velocity.x * 0.5f, -c.Velocity.y * 0.3f, c.Velocity.z * 0.5f);
                    c.Spin *= 0.4f;
                    if (c.Velocity.y < 1f) c.Resting = true;
                    continue;
                }
                c.Body.position += step;
                c.Body.Rotate(c.Spin * dt, Space.World);
            }
        }

        // Anything solid below, except the invisible body of the fallen bust itself.
        private bool HitsGround(Vector3 from, float distance, out float groundY)
        {
            groundY = 0f;
            foreach (RaycastHit hit in Physics.RaycastAll(from, Vector3.down, distance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.rigidbody != null || hit.collider is CharacterController) continue;
                groundY = hit.point.y;
                return true;
            }
            return false;
        }

        /// <summary>Whole again (rematch, debug reset).</summary>
        private void Repair()
        {
            _topSpeed = 0f;
            _slowSec = 0f;
            _stillSec = 0f;
            if (_broken == null) return;
            model.gameObject.SetActive(true);
            foreach (Collider c in GetComponentsInChildren<Collider>(true)) c.enabled = true;
            Destroy(_broken.gameObject);
            _broken = null;
        }

        /// <summary>The slow-motion replay needs the whole bust to copy, and no pieces around it.</summary>
        public void ShowForReplay(bool whole)
        {
            _replaying = whole;
            if (_broken == null) return;
            model.gameObject.SetActive(whole);
            _broken.gameObject.SetActive(!whole);
        }
    }
}
