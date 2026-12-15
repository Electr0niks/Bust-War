using System;
using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>
    /// Cartoon ragdoll for a single-body character (M1 dummy, later players): the body tumbles freely for
    /// a while, then stands back up. Upright the whole time otherwise (rotations frozen).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Ragdoll : MonoBehaviour
    {
        [SerializeField] private float getUpSec = 0.3f;

        private Rigidbody _body;
        private float _downUntil;
        private float _getUpT = -1f;
        private Quaternion _fallenRotation;

        public bool IsDown { get; private set; }
        public event Action WentDown;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.freezeRotation = true;
        }

        /// <summary>Knock down for seconds with a push (m/s) and a spin; ignored if already down.</summary>
        public bool KnockDown(float seconds, Vector3 velocityChange, Vector3 spinRad)
        {
            if (IsDown) return false;
            IsDown = true;
            _downUntil = Time.time + seconds;
            _getUpT = -1f;
            _body.freezeRotation = false;
            _body.AddForce(velocityChange, ForceMode.VelocityChange);
            _body.AddTorque(spinRad, ForceMode.VelocityChange);
            WentDown?.Invoke();
            return true;
        }

        /// <summary>Instantly upright (respawn).</summary>
        public void ResetUpright()
        {
            IsDown = false;
            _getUpT = -1f;
            _body.freezeRotation = true;
            _body.angularVelocity = Vector3.zero;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        }

        private void FixedUpdate()
        {
            if (!IsDown || !BustWars.Game.Network.Net.HasAuthority) return;
            if (_getUpT < 0f)
            {
                if (Time.time < _downUntil) return;
                _getUpT = 0f;
                _fallenRotation = transform.rotation;
                _body.freezeRotation = true;
                _body.angularVelocity = Vector3.zero;
            }

            _getUpT += Time.fixedDeltaTime / getUpSec;
            Quaternion upright = Quaternion.Euler(0f, _fallenRotation.eulerAngles.y, 0f);
            _body.MoveRotation(Quaternion.Slerp(_fallenRotation, upright, Mathf.SmoothStep(0f, 1f, _getUpT)));
            if (_getUpT >= 1f) IsDown = false;
        }
    }
}
