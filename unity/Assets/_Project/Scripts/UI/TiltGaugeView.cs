using BustWars.Game.Bust;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>
    /// Top-center gauge of the enemy bust's tilt (docs/UI.md): fills toward the fall angle, turns red and
    /// blinks above the last mood threshold (30°).
    /// </summary>
    public sealed class TiltGaugeView : MonoBehaviour
    {
        [SerializeField] private BustController bust;
        [SerializeField] private Color teamColor = new Color(0.98f, 0.45f, 0.09f);
        [SerializeField] private float width = 360f;
        [SerializeField] private float blinkFromDeg = 30f;

        private Image _fill;
        private Text _label;
        private int _shownTenths = -1;

        private void Start()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "GaugeCanvas", 10);
            var top = new Vector2(0.5f, 1f);
            UiFactory.Image(canvas.transform, "GaugeBack", top, new Vector2(0f, -50f), new Vector2(width + 8f, 26f), new Color(0f, 0f, 0f, 0.5f));
            _fill = UiFactory.Image(canvas.transform, "GaugeFill", top, new Vector2(0f, -50f), new Vector2(width, 18f), teamColor);
            _fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _fill.rectTransform.anchoredPosition = new Vector2(-width * 0.5f, -50f);
            _label = UiFactory.Text(canvas.transform, "GaugeLabel", top, new Vector2(0f, -82f), new Vector2(400f, 26f), 20);
        }

        private void Update()
        {
            if (bust == null) return;
            float w = width * Mathf.Clamp01(bust.Angle / bust.FallAngle);
            if (!Mathf.Approximately(_fill.rectTransform.sizeDelta.x, w)) _fill.rectTransform.sizeDelta = new Vector2(w, 18f);
            bool danger = bust.Angle >= blinkFromDeg && !bust.HasFallen;
            bool blinkOn = !danger || Mathf.Repeat(Time.unscaledTime * 4f, 1f) < 0.6f;
            _fill.color = danger ? (blinkOn ? Color.red : teamColor) : teamColor;

            int tenths = Mathf.RoundToInt(bust.Angle * 10f);
            if (tenths == _shownTenths) return; // rebuild the text only when the value changes
            _shownTenths = tenths;
            _label.text = Localizer.Table != null
                ? Localizer.Table.Format("hud.enemyBust", (tenths / 10f).ToString("0.0"))
                : (tenths / 10f).ToString("0.0");
        }
    }
}
