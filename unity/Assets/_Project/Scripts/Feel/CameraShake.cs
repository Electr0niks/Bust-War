using BustWars.Game.Settings;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Feel
{
    /// <summary>
    /// Screen shake on the local camera (position only, so it never fights the camera roll of CameraFeel).
    /// Strength 0..1 is scaled by the player's comfort setting; 0 turns it off (GDD: can be disabled).
    /// </summary>
    [NoAutoStaticsCleanup] // Instance is reset by ResetStatics below.
    public sealed class CameraShake : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float shakeSetting = 1f;
        [SerializeField] private float maxOffsetM = 0.12f;
        [SerializeField] private float frequency = 28f;
        [SerializeField] private float decayPerSec = 6f;

        private float _trauma;
        private float _seed;

        public static CameraShake Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        public float Setting { get => shakeSetting; set => shakeSetting = Mathf.Clamp01(value); }

        public static void Add(float strength)
        {
            if (Instance != null) Instance._trauma = Mathf.Min(1f, Instance._trauma + strength);
        }

        private void Awake()
        {
            Instance = this;
            _seed = Random.value * 100f;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void LateUpdate()
        {
            if (_trauma <= 0f)
            {
                transform.localPosition = Vector3.zero;
                return;
            }
            float t = Time.unscaledTime * frequency;
            float amount = _trauma * _trauma * maxOffsetM * shakeSetting * SettingsStore.Current.CameraEffects; // squared: small hits stay subtle
            transform.localPosition = new Vector3(
                (Mathf.PerlinNoise(_seed, t) - 0.5f) * 2f * amount,
                (Mathf.PerlinNoise(_seed + 7f, t) - 0.5f) * 2f * amount,
                0f);
            _trauma = Mathf.Max(0f, _trauma - decayPerSec * Time.unscaledDeltaTime * 0.25f);
        }
    }
}
