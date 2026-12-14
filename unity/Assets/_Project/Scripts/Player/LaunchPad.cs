using BustWars.Core.Config;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using UnityEngine;

namespace BustWars.Game.Player
{
    /// <summary>
    /// M1 step 3b: stepping on the pad throws the player in a bell-shaped flight onto the landing spot
    /// (GDD section 10: about 2 s, no control). Part of the map: never destroyed.
    /// Needs a trigger collider on this object.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class LaunchPad : MonoBehaviour
    {
        [SerializeField] private Transform landing;
        [SerializeField] private ParticleSystem launchBurst;
        [SerializeField] private AudioSource audioSource;

        private float _flightSec;
        private float _pitchVariation;
        private AudioClip _boing;

        public Transform Landing => landing;

        private void Awake()
        {
            BalanceConfig balance = BalanceLoader.Current;
            if (balance == null || landing == null)
            {
                Debug.LogError("LaunchPad: needs a BalanceLoader in the scene and a landing point.", this);
                enabled = false;
                return;
            }
            _flightSec = balance.arena.launchFlightSec;
            _pitchVariation = balance.feel.soundPitchVariation;
            _boing = ProceduralSfx.Boing();
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnDestroy()
        {
            if (_boing != null) Destroy(_boing);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!enabled || !other.TryGetComponent(out PlayerMotor motor)) return;
            if (!motor.Launch(landing.position, _flightSec)) return;

            if (launchBurst != null) launchBurst.Play();
            if (audioSource != null)
            {
                audioSource.pitch = 1f + Random.Range(-_pitchVariation, _pitchVariation);
                audioSource.PlayOneShot(_boing);
            }
        }

        private void OnDrawGizmos()
        {
            if (landing == null) return;
            // Preview of the arc in the Scene view (shape only: the real one is solved at launch).
            Gizmos.color = new Color(0.2f, 0.9f, 0.5f);
            Vector3 a = transform.position, b = landing.position;
            Vector3 prev = a;
            for (int i = 1; i <= 24; i++)
            {
                float t = i / 24f;
                Vector3 p = Vector3.Lerp(a, b, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 10f);
                Gizmos.DrawLine(prev, p);
                prev = p;
            }
        }
    }
}
