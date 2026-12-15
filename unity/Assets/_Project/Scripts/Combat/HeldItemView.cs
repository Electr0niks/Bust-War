using BustWars.Game.Inventory;
using BustWars.Game.Network;
using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>
    /// M3 step 2: the selected object is visible in hand (GDD section 4). The local player sees it in first
    /// person, the others see it at the body's side. Weapons are raised during their preparation (readable
    /// by the target), swing on the hit, and the bow is pulled back while drawn. Purely visual.
    /// </summary>
    public sealed class HeldItemView : MonoBehaviour
    {
        [SerializeField] private PlayerInventoryHolder holder;
        [SerializeField] private PlayerRigToggle rig;
        [SerializeField] private PlayerVitals vitals;
        [SerializeField] private Transform firstPersonPivot;
        [SerializeField] private Transform thirdPersonPivot;
        [SerializeField] private string[] itemIds = new string[0];
        [SerializeField] private GameObject[] firstPersonModels = new GameObject[0];
        [SerializeField] private GameObject[] thirdPersonModels = new GameObject[0];
        [Header("Motion")]
        [Tooltip("Third person: the weapon goes up over the shoulder, then down in front.")]
        [SerializeField] private Vector3 raisedEuler = new Vector3(-75f, 0f, 20f);
        [SerializeField] private Vector3 struckEuler = new Vector3(55f, 0f, -10f);
        [Tooltip("First person: raised to the side so the view stays clear.")]
        [SerializeField] private Vector3 firstPersonRaisedEuler = new Vector3(-20f, 0f, -55f);
        [SerializeField] private Vector3 firstPersonStruckEuler = new Vector3(45f, 0f, 15f);
        [SerializeField] private float swingSec = 0.09f;
        [SerializeField] private float recoverSec = 0.22f;
        [SerializeField] private float drawPullM = 0.18f;

        private PlayerActions _actions;
        private string _shown = "\0";
        private bool _shownLocal;
        private Quaternion _fpRest, _tpRest;
        private Vector3 _fpRestPos, _tpRestPos;
        private float _windupSec, _windupT = -1f;
        private float _swingT = -1f;
        private float _draw;

        private void Awake()
        {
            _actions = GetComponent<PlayerActions>();
            if (firstPersonPivot != null) { _fpRest = firstPersonPivot.localRotation; _fpRestPos = firstPersonPivot.localPosition; }
            if (thirdPersonPivot != null) { _tpRest = thirdPersonPivot.localRotation; _tpRestPos = thirdPersonPivot.localPosition; }
        }

        /// <summary>The weapon goes up for its preparation (seen by everyone).</summary>
        public void PlayWindup(float windupSec)
        {
            _windupSec = Mathf.Max(0.01f, windupSec);
            _windupT = 0f;
            _swingT = -1f;
        }

        /// <summary>The hit: a fast swing forward, then back to rest.</summary>
        public void PlaySwing()
        {
            _windupT = -1f;
            _swingT = 0f;
        }

        /// <summary>Bow draw, 0..1.</summary>
        public void SetDraw(float draw01) => _draw = Mathf.Clamp01(draw01);

        private void Update()
        {
            bool local = rig != null && rig.IsLocal;
            string id = CurrentItem(local);
            if (id != _shown || local != _shownLocal) Show(id, local);
            if (local) Animate(firstPersonPivot, _fpRest, _fpRestPos, firstPersonRaisedEuler, firstPersonStruckEuler);
            else Animate(thirdPersonPivot, _tpRest, _tpRestPos, raisedEuler, struckEuler);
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
            for (int i = 0; i < itemIds.Length; i++)
            {
                bool match = itemIds[i] == id;
                if (i < firstPersonModels.Length && firstPersonModels[i] != null) firstPersonModels[i].SetActive(match && local);
                if (i < thirdPersonModels.Length && thirdPersonModels[i] != null) thirdPersonModels[i].SetActive(match && !local);
            }
        }

        private void Animate(Transform pivot, Quaternion rest, Vector3 restPos, Vector3 raisedOffset, Vector3 struckOffset)
        {
            if (pivot == null) return;
            Quaternion raised = rest * Quaternion.Euler(raisedOffset);
            Quaternion struck = rest * Quaternion.Euler(struckOffset);
            Quaternion rot = rest;
            float dt = Time.deltaTime;

            if (_windupT >= 0f)
            {
                _windupT += dt;
                // Up fast, then hold: the preparation reads at a glance.
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_windupT / (_windupSec * 0.6f)));
                rot = Quaternion.Slerp(rest, raised, k);
                if (_windupT > _windupSec + 0.5f) _windupT = -1f; // the hit never came (refused, died)
            }
            else if (_swingT >= 0f)
            {
                _swingT += dt;
                if (_swingT < swingSec) rot = Quaternion.Slerp(raised, struck, _swingT / swingSec);
                else if (_swingT < swingSec + recoverSec) rot = Quaternion.Slerp(struck, rest, (_swingT - swingSec) / recoverSec);
                else _swingT = -1f;
            }
            pivot.localRotation = rot;
            pivot.localPosition = restPos + Vector3.back * (drawPullM * _draw);
        }
    }
}
