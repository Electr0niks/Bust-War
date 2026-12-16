using BustWars.Game.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>Buttons grow a little under the mouse, sink when pressed, and tick.</summary>
    public sealed class UiButtonFeel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private const float HoverScale = 1.05f;
        private const float PressedScale = 0.95f;
        private const float Speed = 18f;

        private Selectable _button;
        private bool _over, _down;

        private void Awake() => _button = GetComponent<Selectable>();

        private void OnDisable()
        {
            _over = _down = false;
            transform.localScale = Vector3.one;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            _over = true;
            if (_button.IsInteractable()) SfxPlayer.Play2D(Sfx.UiHover, 0.35f);
        }

        public void OnPointerExit(PointerEventData e) => _over = false;

        public void OnPointerDown(PointerEventData e)
        {
            _down = true;
            if (_button.IsInteractable()) SfxPlayer.Play2D(Sfx.UiClick, 0.5f);
        }

        public void OnPointerUp(PointerEventData e) => _down = false;

        private void Update()
        {
            float target = !_button.IsInteractable() ? 1f : _down && _over ? PressedScale : _over ? HoverScale : 1f;
            float now = transform.localScale.x;
            if (Mathf.Approximately(now, target)) return;
            float next = Mathf.Lerp(now, target, 1f - Mathf.Exp(-Speed * Time.unscaledDeltaTime));
            if (Mathf.Abs(next - target) < 0.001f) next = target;
            transform.localScale = new Vector3(next, next, 1f);
        }
    }
}
