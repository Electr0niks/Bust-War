using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Feel
{
    /// <summary>
    /// Micro-freeze on heavy impacts (docs/QUALITY.md: 40 to 80 ms). Solo prototype only: it slows the
    /// local time scale, then puts back the value it found (a pause or slow motion set elsewhere survives).
    /// At M2 it must become a view-only freeze, since the host simulation never pauses.
    /// </summary>
    [NoAutoStaticsCleanup] // Instance is reset by ResetStatics below.
    public sealed class HitStop : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float frozenTimeScale = 0.05f;

        private float _until;
        private bool _active;
        private float _savedScale = 1f;

        public static HitStop Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        public static void Trigger(float seconds)
        {
            HitStop h = Instance;
            if (h == null || seconds <= 0f || Time.timeScale <= 0f) return; // never wakes a paused game
            if (!h._active) h._savedScale = Time.timeScale;
            h._until = Mathf.Max(h._until, Time.unscaledTime + seconds);
            h._active = true;
            Time.timeScale = Mathf.Min(h._savedScale, h.frozenTimeScale);
        }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_active) Time.timeScale = _savedScale;
        }

        private void Update()
        {
            if (!_active || Time.unscaledTime < _until) return;
            _active = false;
            Time.timeScale = _savedScale;
        }
    }
}
