using BustWars.Core.Config;
using BustWars.Core.Inventory;
using BustWars.Game.Audio;
using BustWars.Game.Config;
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
        [SerializeField] private AudioSource tensionSource;
        [SerializeField] private float spawnDistanceM = 0.7f;
        [SerializeField] private float itemRadiusM = 0.35f;

        private readonly Collider[] _overlaps = new Collider[8];
        private ThrowingConfig _cfg;
        private CharacterController _body;
        private float _heldSec;
        private bool _charging;
        private AudioClip _tension;

        /// <summary>0..1 while the charge button is held, 0 otherwise.</summary>
        public float Charge01 => _charging ? ThrowRules.ChargeFraction(_cfg, _heldSec) : 0f;

        /// <summary>Frame of the last throw: the same click must not also punch (HandAttack).</summary>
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
            bool canThrow = HasThrowableSelected && !motor.Model.Launched;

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
                tensionSource.volume = 0.35f;
                tensionSource.Play();
            }
            else if (canThrow && input.AttackPressed)
            {
                Throw(0f);
            }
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

        private void Throw(float charge)
        {
            Vector3 dir = view.forward;
            Vector3 at = view.position + dir * spawnDistanceM;
            // Never spawn into a wall: the whole object must fit between the eyes and the spawn point.
            bool blocked = false;
            if (Physics.Linecast(view.position, at + dir * itemRadiusM, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider != _body)
            {
                blocked = hit.distance < itemRadiusM * 1.5f;
                at = view.position + dir * (hit.distance - itemRadiusM);
            }
            if (blocked || !OnlyOwnBody(at))
            {
                SfxPlayer.Play2D(Sfx.Denied, 0.5f); // pressed against a wall: keep the object
                return;
            }

            string id = holder.TakeSelectedThrowable();
            if (id == null) return;
            WorldItem item = holder.Spawn(id, at, Quaternion.LookRotation(dir));
            if (item == null)
            {
                holder.Inventory.Add(id, 1); // no prefab: give the object back
                return;
            }

            float speed = ThrowRules.Speed(_cfg, charge);
            Vector3 velocity = dir * speed + motor.Velocity; // the thrower's own speed carries over
            Vector3 spin = view.right * (_cfg.spinDegPerSec * Mathf.Deg2Rad);
            item.Throw(_body, velocity, spin);
            ThrewFrame = Time.frameCount;

            SfxPlayer.Play2D(Sfx.Whoosh, 0.35f + 0.65f * charge);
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
