using BustWars.Core.Match;
using BustWars.Game.Combat;
using UnityEngine;

namespace BustWars.Game.Player
{
    /// <summary>
    /// M6: the little legionnaire every player wears (GDD section 11): team colors, walking legs, crouching,
    /// the right arm holding what is in hand. Deduced on each machine from how the body moves, nothing is
    /// sent. Purely visual: the hit zone stays the CharacterController.
    /// </summary>
    public sealed class LegionnaireLook : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private HeldItemView held;
        [SerializeField] private Transform body;       // everything above the legs
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform cape;
        [SerializeField] private Transform hand;       // where the held object is
        [SerializeField] private Renderer[] renderers = new Renderer[0];
        [Tooltip("Same order in both lists: cloth, dark cloth.")]
        [SerializeField] private Material[] blueMaterials = new Material[0];
        [SerializeField] private Material[] orangeMaterials = new Material[0];
        [Tooltip("Ring or diamond: the team without its color.")]
        [SerializeField] private GameObject[] blueSigns = new GameObject[0];
        [SerializeField] private GameObject[] orangeSigns = new GameObject[0];
        [Header("Motion")]
        [SerializeField] private float strideM = 1.5f;
        [SerializeField] private float legSwingDeg = 42f;
        [SerializeField] private float fullSwingSpeed = 5f;
        [SerializeField] private float armLengthM = 0.4f;
        [Tooltip("Two-handed objects: each hand this far from the middle.")]
        [SerializeField] private Vector3 carryingHand = new Vector3(0.24f, -0.08f, -0.06f);
        [SerializeField] private float airSpeed = 2f;
        [Tooltip("Crouched: how far the top goes down, and how much it is squashed.")]
        [SerializeField] private float crouchDropM = 0.2f;
        [SerializeField] private float crouchSquash = 0.8f;

        private Team? _team;
        private float _standHeight;
        private Vector3 _last;
        private float _speed, _rise, _stride, _crouch, _air;

        public Team? ShownTeam => _team;

        private void Start()
        {
            _last = transform.position;
            _standHeight = motor.Controller != null ? motor.Controller.height : 0f;
        }

        private void LateUpdate()
        {
            if (_team != motor.Team) Dress(motor.Team);
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 step = transform.position - _last;
            _last = transform.position;
            if (step.sqrMagnitude > 4f) step = Vector3.zero; // sent home or swapped, not walking
            float ease = 1f - Mathf.Exp(-dt * 12f);
            _speed = Mathf.Lerp(_speed, new Vector2(step.x, step.z).magnitude / dt, ease);
            _rise = Mathf.Lerp(_rise, step.y / dt, ease);
            CharacterController cc = motor.Controller;
            bool crouched = cc != null && cc.height < _standHeight * 0.85f;
            _crouch = Mathf.Lerp(_crouch, crouched ? 1f : 0f, ease);
            _air = Mathf.Lerp(_air, Mathf.Abs(_rise) > airSpeed ? 1f : 0f, ease);

            _stride = Mathf.Repeat(_stride + _speed * dt / strideM, 1f);
            float amount = Mathf.Clamp01(_speed / fullSwingSpeed);
            float swing = Mathf.Sin(_stride * Mathf.PI * 2f) * legSwingDeg * amount * (1f - _air);

            float bob = Mathf.Abs(Mathf.Cos(_stride * Mathf.PI * 2f)) * 0.04f * amount * (1f - _crouch);
            body.localPosition = Vector3.up * (bob - crouchDropM * _crouch);
            body.localScale = new Vector3(1f, Mathf.Lerp(1f, crouchSquash, _crouch), 1f);
            Legs(leftLeg, swing + 35f * _air);
            Legs(rightLeg, -swing - 20f * _air);
            if (cape != null) cape.localRotation = Quaternion.Euler(10f + 35f * amount - Mathf.Clamp(_rise * 4f, -60f, 10f), 0f, 0f);

            leftArm.localRotation = Quaternion.Euler(-swing * 0.8f - 60f * _air, 0f, -14f - 30f * _air);
            leftArm.localScale = Vector3.one;
            if (held != null && held.TwoHanded)
            {
                Reach(rightArm, hand.localPosition + carryingHand);
                Reach(leftArm, hand.localPosition + Vector3.Scale(carryingHand, new Vector3(-1f, 1f, 1f)));
            }
            else if (held != null && held.HandBusy) Reach(rightArm, hand.localPosition);
            else
            {
                rightArm.localRotation = Quaternion.Euler(swing * 0.8f - 60f * _air, 0f, 14f + 30f * _air);
                rightArm.localScale = Vector3.one;
            }
        }

        private void Legs(Transform leg, float deg)
        {
            leg.localRotation = Quaternion.Euler(-deg, 0f, 0f);
            leg.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.45f, _crouch), 1f);
        }

        // The arm hangs along -Y: turn it to the hand's spot, a bit longer or shorter if needed.
        private void Reach(Transform arm, Vector3 target)
        {
            Vector3 to = target - arm.localPosition;
            arm.localRotation = Quaternion.FromToRotation(Vector3.down, to);
            arm.localScale = new Vector3(1f, Mathf.Clamp(to.magnitude / armLengthM, 0.8f, 1.3f), 1f);
        }

        private void Dress(Team team)
        {
            _team = team;
            foreach (GameObject sign in blueSigns) sign.SetActive(team == Team.Blue);
            foreach (GameObject sign in orangeSigns) sign.SetActive(team == Team.Orange);
            Material[] from = team == Team.Blue ? orangeMaterials : blueMaterials;
            Material[] to = team == Team.Blue ? blueMaterials : orangeMaterials;
            foreach (Renderer r in renderers)
            {
                Material[] worn = r.sharedMaterials;
                for (int i = 0; i < worn.Length; i++)
                {
                    int k = System.Array.IndexOf(from, worn[i]);
                    if (k >= 0) worn[i] = to[k];
                }
                r.sharedMaterials = worn;
            }
        }
    }
}
