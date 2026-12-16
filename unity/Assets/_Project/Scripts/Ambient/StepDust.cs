using BustWars.Game.Feel;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Ambient
{
    /// <summary>
    /// A little dust behind running feet and under a landing, for every player. Deduced from how the body moves,
    /// nothing is sent. Walking crouched leaves none.
    /// </summary>
    public sealed class StepDust : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private float minSpeed = 4f;
        [SerializeField] private float everyM = 1.5f;
        [SerializeField] private float landingSpeed = 5f;
        [SerializeField] private Color color = new Color(0.86f, 0.82f, 0.73f, 0.35f);

        private Vector3 _last;
        private float _since, _rise, _standHeight;

        private void OnEnable() => _last = transform.position;

        private void Start() => _standHeight = motor.Controller != null ? motor.Controller.height : 0f;

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 step = transform.position - _last;
            _last = transform.position;
            if (step.sqrMagnitude > 4f) { _rise = 0f; return; } // sent home or swapped
            float before = _rise;
            _rise = Mathf.Lerp(_rise, step.y / dt, 1f - Mathf.Exp(-dt * 25f));
            if (before < -landingSpeed && step.y / dt > before * 0.3f)
            {
                _rise = 0f;
                if (TryGetGround(out Vector3 ground)) ImpactFx.Emit(Fx.Dust, ground, 5, color);
            }

            step.y = 0f;
            float moved = step.magnitude;
            CharacterController cc = motor.Controller;
            bool crouched = cc != null && cc.height < _standHeight * 0.85f;
            if (moved / dt < minSpeed || crouched) return;
            _since += moved;
            if (_since < everyM) return;
            _since = 0f;
            if (TryGetGround(out Vector3 foot)) ImpactFx.Emit(Fx.Dust, foot - step.normalized * 0.3f, 1, color);
        }

        // Looks down from inside the body: its own collider does not count.
        private bool TryGetGround(out Vector3 at)
        {
            bool hit = Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, out RaycastHit ground, 0.7f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            at = ground.point + Vector3.up * 0.08f;
            return hit;
        }
    }
}
