using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>Rounded backing that fits its text and disappears with it, so a message reads on any scenery.</summary>
    public sealed class UiPill : MonoBehaviour
    {
        private const float PaddingPx = 18f;

        private Image _back;
        private Text _text;
        private string _shown;

        public void Follow(Image back, Text text)
        {
            _back = back;
            _text = text;
            _back.enabled = false;
        }

        private void LateUpdate()
        {
            bool show = _text.enabled && !string.IsNullOrEmpty(_text.text);
            if (_back.enabled != show) _back.enabled = show;
            if (!show || _shown == _text.text) return;
            _shown = _text.text;
            _back.rectTransform.sizeDelta = new Vector2(_text.preferredWidth + PaddingPx * 2f, _back.rectTransform.sizeDelta.y);
        }
    }
}
