using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.Feel
{
    /// <summary>
    /// Full-screen color fade drawn over everything (respawn, later scene transitions).
    /// Builds its own overlay canvas, so it needs no prefab.
    /// </summary>
    public sealed class ScreenFade : MonoBehaviour
    {
        [SerializeField] private Color color = Color.black;
        [SerializeField] private int sortingOrder = 1000;

        private Image _image;
        private float _alpha;
        private float _target;
        private float _speed;

        /// <summary>True while the screen is fully covered.</summary>
        public bool IsOpaque => _alpha >= 1f;

        public void FadeOut(float seconds) => StartFade(1f, seconds);
        public void FadeIn(float seconds) => StartFade(0f, seconds);

        private void Awake()
        {
            var canvasGo = new GameObject("ScreenFadeCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var imageGo = new GameObject("Fade");
            imageGo.transform.SetParent(canvasGo.transform, false);
            _image = imageGo.AddComponent<Image>();
            _image.raycastTarget = false;
            var rect = _image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Apply();
        }

        private void Update()
        {
            if (Mathf.Approximately(_alpha, _target)) return;
            _alpha = Mathf.MoveTowards(_alpha, _target, _speed * Time.unscaledDeltaTime);
            Apply();
        }

        private void StartFade(float target, float seconds)
        {
            _target = target;
            if (seconds <= 0f)
            {
                _alpha = target;
                Apply();
                return;
            }
            _speed = 1f / seconds;
        }

        private void Apply()
        {
            Color c = color;
            c.a = _alpha;
            _image.color = c;
            _image.enabled = _alpha > 0f;
        }
    }
}
