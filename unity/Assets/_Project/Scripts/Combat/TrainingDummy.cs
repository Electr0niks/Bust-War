using BustWars.Core.Config;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Feel;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>
    /// M1 step 7 target: a hand hit pushes it by the knockback distance; an object thrown hard enough
    /// (combat.ragdollMinHitSpeed) knocks it into ragdoll for player.ragdollSec. Comes back home if it
    /// falls into the void.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(Ragdoll))]
    public sealed class TrainingDummy : MonoBehaviour
    {
        [SerializeField] private float pushSec = 0.25f;

        private Rigidbody _body;
        private Ragdoll _ragdoll;
        private BalanceConfig _balance;
        private Vector3 _home;
        private Quaternion _homeRotation;
        private Vector3 _pushDir;
        private float _pushRemainingM;
        private float _pushTimeLeft;

        public Ragdoll Ragdoll => _ragdoll;
        public int HitsTaken { get; private set; }

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _ragdoll = GetComponent<Ragdoll>();
            _balance = BalanceLoader.Current;
            if (_balance == null) { enabled = false; return; }
            _home = transform.position;
            _homeRotation = transform.rotation;
        }

        /// <summary>Slides the dummy by distanceM along dir (flat) over a short, eased push.</summary>
        public void Push(Vector3 dir, float distanceM)
        {
            HitsTaken++;
            if (_ragdoll.IsDown) return; // a body on the ground is not pushed (and keeps no push for later)
            _pushDir = new Vector3(dir.x, 0f, dir.z).normalized;
            _pushRemainingM = distanceM;
            _pushTimeLeft = pushSec;
            ImpactFx.Emit(Fx.Dust, transform.position, 4, new Color(0.85f, 0.82f, 0.75f, 0.6f));
        }

        private void FixedUpdate()
        {
            if (!Net.HasAuthority) return; // online clients: the host moves it
            if (transform.position.y < _balance.arena.deathHeightY) ReturnHome();

            if (_pushTimeLeft <= 0f || _ragdoll.IsDown) return;
            // Ease out: speed falls linearly to zero, so the dummy covers exactly the distance in pushSec.
            float elapsed = pushSec - _pushTimeLeft;
            float speed = 2f * _pushRemainingM / pushSec * Mathf.Max(0f, 1f - elapsed / pushSec);
            _pushTimeLeft -= Time.fixedDeltaTime;
            Vector3 horizontal = _pushTimeLeft > 0f ? _pushDir * speed : Vector3.zero;
            _body.linearVelocity = new Vector3(horizontal.x, _body.linearVelocity.y, horizontal.z);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!Net.HasAuthority || collision.rigidbody == null || collision.rigidbody.GetComponent<WorldItem>() == null) return;
            Vector3 rel = collision.relativeVelocity;
            if (rel.magnitude < _balance.combat.ragdollMinHitSpeed) return;

            HitsTaken++;
            Vector3 push = -rel.normalized * 4f + Vector3.up * 2f;
            Vector3 spin = Vector3.Cross(Vector3.up, -rel.normalized) * 8f;
            if (_ragdoll.KnockDown(_balance.player.ragdollSec, push, spin))
            {
                _pushTimeLeft = 0f;
                if (Net.IsOnline && TryGetComponent(out NetworkDummy net)) net.AnnounceKnockDown();
                else PlayKnockDownFeedback();
            }
        }

        /// <summary>Cartoon scream and a heavy hit-stop, on every machine.</summary>
        public void PlayKnockDownFeedback()
        {
            SfxPlayer.PlayAt(Sfx.Scream, transform.position);
            GameFeel.Heavy();
        }

        private void ReturnHome()
        {
            _pushTimeLeft = 0f;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.position = _home;
            transform.SetPositionAndRotation(_home, _homeRotation);
            _ragdoll.ResetUpright();
            SfxPlayer.PlayAt(Sfx.Pop, _home);
            ImpactFx.Emit(Fx.Dust, _home + Vector3.up, 12, Color.white);
        }
    }
}
