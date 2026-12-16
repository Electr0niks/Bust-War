using UnityEngine;

namespace BustWars.Game.UI
{
    /// <summary>A panel that opens pops in: it fades and grows with a small overshoot, in a fifth of a second.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UiPopIn : MonoBehaviour
    {
        private const float Seconds = 0.2f;
        private const float StartScale = 0.9f;
        private const float Overshoot = 1.7f;

        private CanvasGroup _group;
        private float _t;

        private void Awake() => _group = GetComponent<CanvasGroup>();

        private void OnEnable()
        {
            _t = 0f;
            Show();
        }

        private void Update()
        {
            if (_t >= 1f) return;
            _t = Mathf.Min(1f, _t + Time.unscaledDeltaTime / Seconds);
            Show();
        }

        private void Show()
        {
            float back = _t - 1f;
            float k = 1f + (Overshoot + 1f) * back * back * back + Overshoot * back * back;
            float s = Mathf.LerpUnclamped(StartScale, 1f, k);
            transform.localScale = new Vector3(s, s, 1f);
            _group.alpha = Mathf.Clamp01(_t * 2f);
        }
    }
}
