using BustWars.Core.Config;
using BustWars.Core.Inventory;
using BustWars.Game.Audio;
using BustWars.Game.Combat;
using BustWars.Game.Config;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Inventory
{
    /// <summary>
    /// M1 step 6: left click throws the selected object at once; holding right click charges a stronger
    /// throw released with the button. Real curved trajectory, no aim assist. Charge feedback: rising
    /// tension sound and the ring around the crosshair (UI reads <see cref="Charge01"/>).
    /// </summary>
    public sealed class ItemThrower : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerInventoryHolder holder;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private Transform view;
        [SerializeField] private HeldItemView held;
        [SerializeField] private AudioSource tensionSource;
        [SerializeField] private float spawnDistanceM = 0.7f;
        [SerializeField] private float itemRadiusM = 0.35f;

        private readonly Collider[] _overlaps = new Collider[8];
        private ThrowingConfig _cfg;
        private CharacterController _body;
        private PlayerVitals _vitals;
        private PlayerActions _actions; // online only: the requests sent to the host
        private float _heldSec;
        private bool _charging;
        private AudioClip _tension;

        /// <summary>0..1 while the charge button is held, 0 otherwise.</summary>
        public float Charge01 => _charging ? ThrowRules.ChargeFraction(_cfg, _heldSec) : 0f;

        /// <summary>Frame of the last throw: the same click must not also hit (MeleeAttack).</summary>
        public int ThrewFrame { get; private set; } = -1;

        /// <summary>True when the selected slot holds something to throw (the bare hand is used otherwise).</summary>
        public bool HasThrowableSelected => holder.Inventory != null && ItemIds.IsThrowable(holder.Inventory.Selected.ItemId);

        private void Awake()
        {
            BalanceConfig balance = BalanceLoader.Current;
            if (balance == null || input == null || holder == null || motor == null || view == null || tensionSource == null)
            {
                Debug.LogError("ItemThrower: needs a BalanceLoader and all its references.", this);
                enabled = false;
                return;
            }
            _cfg = balance.throwing;
            _body = GetComponent<CharacterController>();
            _actions = GetComponent<PlayerActions>();
            _vitals = GetComponent<PlayerVitals>();
            _tension = BuildTension();
            tensionSource.clip = _tension;
            tensionSource.loop = true;
            tensionSource.playOnAwake = false;
            tensionSource.spatialBlend = 0f;
        }

        private void OnDestroy()
        {
            if (_tension != null) Destroy(_tension);
        }

        private void Update()
        {
            bool canThrow = HasThrowableSelected && !motor.Model.Launched && (_vitals == null || !_vitals.IsDead);

            if (_charging)
            {
                _heldSec += Time.deltaTime;
                tensionSource.pitch = 0.8f + 0.8f * Charge01;
                if (!canThrow) StopCharge();
                else if (input.ChargeReleased || !input.ChargeHeld) Release(Charge01);
            }
            else if (canThrow && input.ChargeHeld)
            {
                _charging = true;
                _heldSec = 0f;
                tensionSource.volume = 0.35f * AudioLevels.Effects;
                tensionSource.Play();
            }
            else if (canThrow && input.AttackPressed && !ItemIds.IsPlaceable(holder.Inventory.Selected.ItemId)) // a piece is placed (PlayerBuilder)
            {
                Throw(0f);
            }
            if (held != null) held.SetThrowCharge(Charge01);
        }

        private void Release(float charge)
        {
            StopCharge();
            Throw(charge);
        }

        private void StopCharge()
        {
            _charging = false;
            _heldSec = 0f;
            tensionSource.Stop();
        }

        // Local player's throw: checked here for instant feedback, then run here (offline) or asked of the host.
        private void Throw(float charge)
        {
            Vector3 eye = view.position, dir = view.forward;
            if (!TrySpawnPoint(eye, dir, out _))
            {
                SfxPlayer.Play2D(Sfx.Denied, 0.5f); // pressed against a wall: keep the object
                return;
            }
            int selected = holder.Inventory.SelectedIndex;
            if (Net.HasAuthority) AuthorityThrow(selected, eye, dir, motor.Velocity, charge); // offline or host
            else
            {
                // Client: the object leaves the hand at once (a second click cannot throw it twice); the
                // host's inventory snapshot puts it back if the throw is refused.
                if (holder.TakeSelectedThrowable() == null) return;
                holder.OnContentsChanged(-1);
                _actions.RequestThrow(selected, eye, dir, motor.Velocity, charge);
            }
            ThrewFrame = Time.frameCount;
            if (held != null) held.PlaySwing();
            SfxPlayer.Play2D(Sfx.Whoosh, 0.35f + 0.65f * charge);
        }

        /// <summary>
        /// Rules of a throw (offline or on the host): takes one of the selected object and launches it from
        /// the eyes along dir. The thrower's own speed carries over. Refused if it would spawn in a wall.
        /// </summary>
        public bool AuthorityThrow(int selected, Vector3 eye, Vector3 dir, Vector3 throwerVelocity, float charge)
        {
            dir = dir.normalized;
            if (_vitals != null && _vitals.IsDead) return false;
            if (dir.sqrMagnitude < 0.5f || !TrySpawnPoint(eye, dir, out Vector3 at)) return false;
            holder.Inventory.Select(selected);
            string id = holder.TakeSelectedThrowable();
            if (id == null) return false;
            WorldItem item = holder.Spawn(id, at, Quaternion.LookRotation(dir));
            if (item == null)
            {
                holder.Inventory.Add(id, 1); // no prefab: give the object back
                holder.OnContentsChanged(-1);
                return false;
            }

            float speed = ThrowRules.Speed(_cfg, Mathf.Clamp01(charge));
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            Vector3 spin = right * (_cfg.spinDegPerSec * Mathf.Deg2Rad);
            item.Throw(_body, dir * speed + throwerVelocity, spin);
            if (_vitals != null) _vitals.AuthorityNotifyAction(); // throwing ends the spawn invulnerability
            holder.OnContentsChanged(-1);
            if (Net.IsOnline && _actions != null) _actions.AnnounceGesture();
            return true;
        }

        // Where the object appears: in front of the eyes, but never inside a wall right in front of the player.
        private bool TrySpawnPoint(Vector3 eye, Vector3 dir, out Vector3 at)
        {
            at = eye + dir * spawnDistanceM;
            if (Physics.Linecast(eye, at + dir * itemRadiusM, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider != _body)
            {
                if (hit.distance < itemRadiusM * 1.5f) return false;
                at = eye + dir * (hit.distance - itemRadiusM);
            }
            return OnlyOwnBody(at);
        }

        // True when the only collider at the spawn point is the thrower's own body.
        private bool OnlyOwnBody(Vector3 at)
        {
            int n = Physics.OverlapSphereNonAlloc(at, itemRadiusM * 0.9f, _overlaps, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (_overlaps[i] != _body) return false;
            return true;
        }

        // Rising hum used while charging: a steady tone whose pitch the script raises.
        private static AudioClip BuildTension()
        {
            const int rate = 44100;
            int n = rate / 2;
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / rate;
                d[i] = (Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.3f) * 0.25f;
            }
            var clip = AudioClip.Create("ThrowTension", n, 1, rate, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
