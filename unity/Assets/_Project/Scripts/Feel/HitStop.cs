using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Feel
{
    /// <summary>
    /// Micro-freeze on heavy impacts (docs/QUALITY.md: 40 to 80 ms). Solo prototype only: it slows the
    /// local time scale. At M2 it must become a view-only freeze, since the host simulation never pauses.
    /// </summary>
    [NoAutoStaticsCleanup] // Instance is reset by ResetStatics below.
    public sealed class HitStop : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float frozenTimeScale = 0.05f;

        private float _until;
        private bool _active;

        public static HitStop Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        public static void Trigger(float seconds)
        {
            if (Instance == null || seconds <= 0f) return;
            Instance._until = Mathf.Max(Instance._until, Time.unscaledTime + seconds);
            Instance._active = true;
            Time.timeScale = Instance.frozenTimeScale;
        }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_active) Time.timeScale = 1f;
        }

        private void Update()
        {
            if (!_active || Time.unscaledTime < _until) return;
            _active = false;
            Time.timeScale = 1f;
        }
    }
}
