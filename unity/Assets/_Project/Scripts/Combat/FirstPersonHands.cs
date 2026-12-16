using System;
using BustWars.Core.Inventory;
using BustWars.Game.Player;
using BustWars.Game.Settings;
using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>How one object is held and used in first person. Camera space: X right, Y up, Z forward, in meters.</summary>
    [Serializable]
    public struct HandPose
    {
        [Tooltip("Empty: bare hands.")]
        public string itemId;
        public Vector3 position;
        public Vector3 euler;
        [Tooltip("Where each hand holds the object, in its own space.")]
        public Vector3 rightGrip, leftGrip;
        public bool leftHand;
        [Tooltip("Palms under the object instead of fists around it.")]
        public bool openHands;
        [Header("Raised (preparation, charge), then struck")]
        public Vector3 raisedMove;
        public Vector3 raisedEuler;
        public Vector3 struckMove;
        public Vector3 struckEuler;
    }

    /// <summary>
    /// The local player's hands: arms in the team's color that hold whatever is in hand, swing it, throw it, draw
    /// the bow or punch. They lag a little behind the view, walk with the steps and step back from walls.
    /// Only for show, on this machine; what the others see is HeldItemView and LegionnaireLook.
    /// </summary>
    public sealed class FirstPersonHands : MonoBehaviour
    {
        /// <summary>Only the player's own camera sees this layer.</summary>
        public const string Layer = "TransparentFX";

        [SerializeField] private HeldItemView held;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerVitals vitals;
        [SerializeField] private CameraFeel feel;
        [SerializeField] private Camera view;
        [SerializeField] private Transform pivot; // holds the object
        [Header("Arms: the hand at the origin, the forearm behind it along -Z")]
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform[] forearms = new Transform[0];
        [SerializeField] private GameObject[] fists = new GameObject[0];
        [SerializeField] private GameObject[] palms = new GameObject[0];
        [Tooltip("Off screen, where the right forearm comes from (mirrored for the left).")]
        [SerializeField] private Vector3 elbow = new Vector3(0.5f, -0.72f, 0.05f);
        [SerializeField] private float forearmM = 0.6f;
        [SerializeField] private HandPose[] poses = new HandPose[0];
        [Header("Motion")]
        [SerializeField] private float equipSec = 0.2f;
        [SerializeField] private float equipDropM = 0.4f;
        [SerializeField] private float lagPerDeg = 0.0022f;
        [SerializeField] private float lagMaxM = 0.05f;
        [SerializeField] private float lagReturn = 11f;
        [SerializeField] private float stepMoveM = 0.022f;
        [SerializeField] private float fallMovePerSpeed = 0.006f;
        [SerializeField] private float sprintDropM = 0.05f;
        [Tooltip("A wall closer than this pushes the hands back.")]
        [SerializeField] private float wallFromM = 0.95f;
        [SerializeField] private float wallBackM = 0.3f;
        [Tooltip("Bow: how the whole arm moves at full draw.")]
        [SerializeField] private Vector3 drawMove = new Vector3(-0.18f, 0.1f, 0.06f);

        private readonly RaycastHit[] _walls = new RaycastHit[8];
        private HandPose _pose;
        private string _item = "\0";
        private float _equip;
        private float _wall, _sprint, _fall;
        private Vector2 _lag;
        private float _yaw, _pitch;
        private bool _leftPunch;
        private int _swings;

        private void OnEnable()
        {
            _yaw = view.transform.eulerAngles.y;
            _pitch = view.transform.eulerAngles.x;
            _item = "\0";
        }

        private void LateUpdate()
        {
            bool show = (vitals == null || !vitals.IsDead) && view.isActiveAndEnabled;
            if (rightArm.gameObject.activeSelf != show) rightArm.gameObject.SetActive(show);
            if (pivot.gameObject.activeSelf != show) pivot.gameObject.SetActive(show);
            if (!show)
            {
                leftArm.gameObject.SetActive(false);
                return;
            }
            Pick();
            float dt = Time.deltaTime;
            _equip = Mathf.MoveTowards(_equip, 0f, dt / equipSec);
            Vector3 drift = Drift(dt);

            Motion(out Vector3 move, out Quaternion turn);
            bool bare = string.IsNullOrEmpty(_item);
            float draw = held.Draw;
            float drop = Mathf.SmoothStep(0f, 1f, _equip) * equipDropM;
            pivot.localPosition = _pose.position + drift + Vector3.down * drop + (bare ? Vector3.zero : move) + drawMove * draw;
            pivot.localRotation = (bare ? Quaternion.identity : turn) * Quaternion.Euler(_pose.euler) * Quaternion.Euler(0f, 0f, 14f * draw);

            Vector3 right = pivot.localPosition + pivot.localRotation * _pose.rightGrip;
            Vector3 left = pivot.localPosition + pivot.localRotation * _pose.leftGrip;
            if (bare)
            {
                // Punches alternate; the other fist stays on guard.
                if (_leftPunch) left += new Vector3(-move.x, move.y, move.z);
                else right += move;
            }
            else if (held.Bow != null) right = transform.InverseTransformPoint(held.Bow.Nock);
            Vector3 grip = bare || _pose.openHands ? Vector3.up : pivot.localRotation * Vector3.up;
            Arm(rightArm, 0, right, elbow, grip);
            if (leftArm.gameObject.activeSelf != _pose.leftHand) leftArm.gameObject.SetActive(_pose.leftHand);
            if (_pose.leftHand) Arm(leftArm, 1, left, new Vector3(-elbow.x, elbow.y, elbow.z), grip);
        }

        // The pose of what is in hand; a new object comes up from below.
        private void Pick()
        {
            if (held.Swings != _swings)
            {
                _swings = held.Swings;
                _leftPunch = !_leftPunch;
            }
            string item = held.ShownItem ?? string.Empty;
            if (item == _item) return;
            bool first = _item == "\0";
            _item = item;
            if (!first && !held.Swinging) _equip = 1f; // a throw goes to its end with the empty hand
            _pose = poses.Length > 0 ? poses[0] : default;
            foreach (HandPose p in poses)
                if (p.itemId == item) { _pose = p; break; }
            for (int i = 0; i < fists.Length; i++)
            {
                fists[i].SetActive(!_pose.openHands);
                palms[i].SetActive(_pose.openHands);
            }
        }

        // Where the blow, the preparation or the charge of a throw is now.
        private void Motion(out Vector3 move, out Quaternion turn)
        {
            float raised = Mathf.Max(held.Raised01, held.ThrowCharge);
            Quaternion up = Quaternion.Euler(_pose.raisedEuler), down = Quaternion.Euler(_pose.struckEuler);
            if (!held.Swinging)
            {
                move = _pose.raisedMove * raised;
                turn = Quaternion.Slerp(Quaternion.identity, up, raised);
                return;
            }
            float strike = held.Strike01, recover = Mathf.SmoothStep(0f, 1f, held.Recover01);
            strike *= strike; // gathers speed until the hit
            move = Vector3.Lerp(Vector3.Lerp(_pose.raisedMove, _pose.struckMove, strike), Vector3.zero, recover);
            turn = Quaternion.Slerp(Quaternion.Slerp(up, down, strike), Quaternion.identity, recover);
        }

        // Everything that is not an action: late on the view, steps, falls, sprint, walls.
        private Vector3 Drift(float dt)
        {
            float comfort = SettingsStore.Current.CameraEffects;
            Vector3 angles = view.transform.eulerAngles;
            float turnX = Mathf.DeltaAngle(_yaw, angles.y), turnY = Mathf.DeltaAngle(_pitch, angles.x);
            _yaw = angles.y;
            _pitch = angles.x;
            if (Mathf.Abs(turnX) < 60f) _lag += new Vector2(-turnX, turnY) * lagPerDeg; // not when sent home
            _lag = Vector2.ClampMagnitude(_lag, lagMaxM) * Mathf.Exp(-dt * lagReturn);

            float ease = 1f - Mathf.Exp(-dt * 10f);
            Vector3 v = motor.Velocity;
            bool sprint = motor.Model.Sprinting && motor.Model.Grounded && new Vector2(v.x, v.z).sqrMagnitude > 25f;
            _sprint = Mathf.Lerp(_sprint, sprint && !held.Swinging && held.Raised01 <= 0f ? 1f : 0f, ease);
            _fall = Mathf.Lerp(_fall, Mathf.Clamp(-v.y * fallMovePerSpeed, -0.05f, 0.07f), ease);

            _wall = Mathf.Lerp(_wall, held.Swinging ? 0f : 1f - WallDistance() / wallFromM, ease);

            float step = stepMoveM * feel.BobWeight * comfort;
            return new Vector3(_lag.x * comfort + Mathf.Cos(feel.Phase) * step,
                _lag.y * comfort - Mathf.Abs(Mathf.Sin(feel.Phase)) * step + _fall * comfort - _sprint * sprintDropM - _wall * wallBackM * 0.25f,
                -_wall * wallBackM);
        }

        // The eyes are at the edge of the player's own capsule: it is not a wall.
        private float WallDistance()
        {
            Transform eye = view.transform;
            int n = Physics.RaycastNonAlloc(eye.position, eye.forward, _walls, wallFromM, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float closest = wallFromM;
            for (int i = 0; i < n; i++)
                if (_walls[i].collider != motor.Controller) closest = Mathf.Min(closest, _walls[i].distance);
            return closest;
        }

        private void Arm(Transform arm, int side, Vector3 hand, Vector3 from, Vector3 up)
        {
            Vector3 along = hand - from;
            arm.localPosition = hand;
            arm.localRotation = Quaternion.LookRotation(along, up);
            forearms[side].localScale = new Vector3(1f, 1f, along.magnitude / forearmM);
        }
    }
}
