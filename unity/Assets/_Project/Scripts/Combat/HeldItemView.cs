using BustWars.Core.Inventory;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>
    /// M3 step 2: the selected object is visible in hand (GDD section 4). The local player sees it in first person
    /// (moved by FirstPersonHands), the others see it at the body's side. Weapons are raised during their
    /// preparation (readable by the target), swing on the hit, and the bow is pulled back while drawn.
    /// Keeps the time of each gesture for both views. Purely visual.
    /// </summary>
    public sealed class HeldItemView : MonoBehaviour
    {
        [SerializeField] private PlayerInventoryHolder holder;
        [SerializeField] private PlayerRigToggle rig;
        [SerializeField] private PlayerVitals vitals;
        [SerializeField] private Transform thirdPersonPivot;
        [SerializeField] private string[] itemIds = new string[0];
        [Tooltip("Same order: carried in front with both hands.")]
        [SerializeField] private bool[] twoHands = new bool[0];
        [SerializeField] private GameObject[] firstPersonModels = new GameObject[0];
        [SerializeField] private GameObject[] thirdPersonModels = new GameObject[0];
        [Header("Third person: the weapon goes up over the shoulder, then down in front")]
        [SerializeField] private Vector3 raisedEuler = new Vector3(-75f, 0f, 20f);
        [SerializeField] private Vector3 struckEuler = new Vector3(55f, 0f, -10f);
        [Tooltip("How far the hand itself moves.")]
        [SerializeField] private Vector3 raisedOffsetM = new Vector3(0f, 0.4f, -0.3f);
        [SerializeField] private Vector3 struckOffsetM = new Vector3(-0.1f, -0.05f, 0.1f);
        [Tooltip("Where a two-handed object is carried, in front of the body.")]
        [SerializeField] private Vector3 carriedAt = new Vector3(0f, 0.8f, 0.52f);
        [Header("Time")]
        [SerializeField] private float swingSec = 0.09f;
        [SerializeField] private float recoverSec = 0.26f;
        [Tooltip("The weapon stays stuck a moment in what it hits: light, then heavy.")]
        [SerializeField] private Vector2 hitPauseSec = new Vector2(0.04f, 0.1f);

        private PlayerActions _actions;
        private string _shown = "\0";
        private bool _shownLocal;
        private bool _twoHands;
        private TrailRenderer _trail;
        private Quaternion _tpRest;
        private Vector3 _tpRestPos;
        private float _windupSec, _windupT = -1f;
        private float _swingT = -1f;
        private float _pause;

        /// <summary>Something is in hand or a bare hand is hitting: the arm follows the hand's spot.</summary>
        public bool HandBusy => !string.IsNullOrEmpty(_shown) && _shown != "\0" || _windupT >= 0f || _swingT >= 0f;

        public bool TwoHanded => _twoHands;

        /// <summary>What is seen in hand, null for nothing.</summary>
        public string ShownItem => _shown == "\0" ? null : _shown;

        /// <summary>The bow in hand, null with anything else.</summary>
        public BowString Bow { get; private set; }

        /// <summary>Bow draw, 0..1.</summary>
        public float Draw { get; private set; }

        /// <summary>Charge of the throw being prepared, 0..1.</summary>
        public float ThrowCharge { get; private set; }

        /// <summary>How far the weapon is up for its preparation: fast, then it holds, so it reads at a glance.</summary>
        public float Raised01 => _windupT < 0f ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_windupT / (_windupSec * 0.6f)));

        public bool Swinging => _swingT >= 0f;
        public float Strike01 => Mathf.Clamp01(_swingT / swingSec);
        public float Recover01 => Mathf.Clamp01((_swingT - swingSec) / recoverSec);

        /// <summary>How many gestures since the start.</summary>
        public int Swings { get; private set; }

        private void Awake()
        {
            _actions = GetComponent<PlayerActions>();
            _tpRest = thirdPersonPivot.localRotation;
            _tpRestPos = thirdPersonPivot.localPosition;
        }

        /// <summary>The weapon goes up for its preparation (seen by everyone).</summary>
        public void PlayWindup(float windupSec)
        {
            _windupSec = Mathf.Max(0.01f, windupSec);
            _windupT = 0f;
            _swingT = -1f;
        }

        /// <summary>The hit, the throw or the placing: a fast gesture forward, then back to rest.</summary>
        public void PlaySwing()
        {
            _windupT = -1f;
            _swingT = 0f;
            _pause = 0f;
            Swings++;
        }

        /// <summary>The blow landed: the weapon stops for an instant.</summary>
        public void PlayHit(bool heavy) => _pause = heavy ? hitPauseSec.y : hitPauseSec.x;

        public void SetDraw(float draw01) => Draw = Mathf.Clamp01(draw01);

        public void SetThrowCharge(float charge01) => ThrowCharge = Mathf.Clamp01(charge01);

        private void Update()
        {
            bool local = rig != null && rig.IsLocal;
            string id = CurrentItem(local);
            if (id != _shown || local != _shownLocal) Show(id, local);
            Advance(Time.deltaTime);
            if (_trail != null) _trail.emitting = _swingT >= 0f && _swingT <= swingSec * 1.3f;
            if (Bow != null) Bow.Show(Draw, local && holder.Inventory != null && holder.Inventory.CountOf(ItemIds.Arrow) > 0);
            if (!local) AnimateThirdPerson();
        }

        private void Advance(float dt)
        {
            if (_windupT >= 0f)
            {
                _windupT += dt;
                if (_windupT > _windupSec + 0.5f) _windupT = -1f; // the hit never came (refused, died)
            }
            if (_swingT < 0f) return;
            if (_swingT >= swingSec && _pause > 0f) { _pause -= dt; return; }
            _swingT += dt;
            if (_pause > 0f) _swingT = Mathf.Min(_swingT, swingSec);
            if (_swingT >= swingSec + recoverSec) _swingT = -1f;
        }

        private string CurrentItem(bool local)
        {
            if (vitals != null && vitals.IsDead) return null;
            if (local || _actions == null || !_actions.IsSpawned)
                return holder != null && holder.Inventory != null ? holder.Inventory.Selected.ItemId : null;
            string held = _actions.HeldItem;
            return string.IsNullOrEmpty(held) ? null : held;
        }

        private void Show(string id, bool local)
        {
            _shown = id;
            _shownLocal = local;
            _twoHands = false;
            GameObject shown = null;
            for (int i = 0; i < itemIds.Length; i++)
            {
                bool match = itemIds[i] == id;
                firstPersonModels[i].SetActive(match && local);
                thirdPersonModels[i].SetActive(match && !local);
                if (!match) continue;
                _twoHands = twoHands[i];
                shown = local ? firstPersonModels[i] : thirdPersonModels[i];
            }
            Bow = shown != null ? shown.GetComponentInChildren<BowString>(true) : null;
            _trail = shown != null ? shown.GetComponentInChildren<TrailRenderer>(true) : null;
            if (_trail != null)
            {
                _trail.emitting = false;
                _trail.Clear();
            }
        }

        private void AnimateThirdPerson()
        {
            Quaternion raised = _tpRest * Quaternion.Euler(raisedEuler);
            Quaternion rot = Quaternion.Slerp(_tpRest, raised, Raised01);
            Vector3 move = raisedOffsetM * Raised01;
            if (Swinging)
            {
                Quaternion struck = _tpRest * Quaternion.Euler(struckEuler);
                rot = Quaternion.Slerp(Quaternion.Slerp(raised, struck, Strike01), _tpRest, Recover01);
                move = Vector3.Lerp(Vector3.Lerp(raisedOffsetM, struckOffsetM, Strike01), Vector3.zero, Recover01);
            }
            thirdPersonPivot.localRotation = rot;
            thirdPersonPivot.localPosition = (_twoHands ? carriedAt : _tpRestPos) + move;
        }
    }
}
