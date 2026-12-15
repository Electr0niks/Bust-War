using BustWars.Core.Config;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using UnityEngine;

namespace BustWars.Game.Player
{
    /// <summary>
    /// M1 step 3b: a launch pad of the map (never destroyed). Its trigger marks where the pad is: the player's
    /// movement simulation launches anyone standing in it toward the landing point (GDD section 10: about 2 s,
    /// no control), so the host and a predicting client agree. This script only plays the boing and the burst.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class LaunchPad : MonoBehaviour
    {
        [SerializeField] private Transform landing;
        [SerializeField] private ParticleSystem launchBurst;
        [SerializeField] private AudioSource audioSource;

        private float _pitchVariation;
        private AudioClip _boing;

        public Transform Landing => landing;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            BalanceConfig balance = BalanceLoader.Current;
            if (balance == null || landing == null)
            {
                Debug.LogError("LaunchPad: needs a BalanceLoader in the scene and a landing point.", this);
                return;
            }
            _pitchVariation = balance.feel.soundPitchVariation;
            _boing = ProceduralSfx.Boing();
        }

        private void OnDestroy()
        {
            if (_boing != null) Destroy(_boing);
        }

        /// <summary>Boing and a burst of air at the pad.</summary>
        public void PlayLaunchFeedback()
        {
            if (launchBurst != null) launchBurst.Play();
            if (audioSource != null && _boing != null)
            {
                audioSource.pitch = 1f + Random.Range(-_pitchVariation, _pitchVariation);
                audioSource.PlayOneShot(_boing, AudioLevels.Effects);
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
