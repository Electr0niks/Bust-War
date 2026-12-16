using BustWars.Core.Match;
using BustWars.Game.Bust;
using BustWars.Game.Config;
using BustWars.Game.Network;
using BustWars.Game.Player;
using BustWars.Game.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>
    /// Top-center gauges of the tilt of both busts (GDD section 5, docs/UI.md): blue on the left, orange on
    /// the right, each with its team sign and whose it is for the local player. A gauge fills toward the fall
    /// angle, turns red and blinks from the alarm angle on (the last mood threshold, when Bustus screams).
    /// </summary>
    public sealed class TiltGaugeView : MonoBehaviour
    {
        [SerializeField] private Color blue = new Color(0.3f, 0.58f, 1f);
        [SerializeField] private Color orange = new Color(0.98f, 0.45f, 0.09f);
        [SerializeField] private float width = 300f;
        [SerializeField] private float gapPx = 70f;
        [Tooltip("Under 3 per second: the limit usually advised for photosensitive players.")]
        [SerializeField] private float blinkHz = 2.5f;

        private sealed class Gauge
        {
            public Team Team;
            public Color Color;
            public RectTransform Root;
            public Image Fill;
            public Text Label;
            public int ShownTenths = -1;
            public bool ShownOwn;
        }

        private Gauge[] _gauges;
        private float _alarmDeg = 30f;
        private PlayerMotor _me;

        private void Start()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "GaugeCanvas", 10);
            if (BalanceLoader.Current != null) _alarmDeg = TimelineMarkers.AlarmAngleDeg(BalanceLoader.Current.bust);
            _gauges = new[] { Build(canvas.transform, Team.Blue, blue, -1f), Build(canvas.transform, Team.Orange, orange, 1f) };
        }

        private Gauge Build(Transform canvas, Team team, Color color, float side)
        {
            var middle = new Vector2(0.5f, 0.5f);
            var g = new Gauge { Team = team, Color = color };
            g.Root = UiFactory.Rect(canvas, "Gauge_" + team, new Vector2(0.5f, 1f), new Vector2(side * (width + gapPx) * 0.5f, -50f), new Vector2(width, 26f));
            UiFactory.Image(g.Root, "Back", middle, Vector2.zero, new Vector2(width + 8f, 26f), new Color(0f, 0f, 0f, 0.5f));
            g.Fill = UiFactory.Image(g.Root, "Fill", middle, Vector2.zero, new Vector2(0f, 18f), color);
            g.Fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            g.Fill.rectTransform.anchoredPosition = new Vector2(-width * 0.5f, 0f);
            UiFactory.TeamSign(g.Root, team, middle, new Vector2(side * (width * 0.5f + 30f), 0f), 30f, color);
            g.Label = UiFactory.Text(g.Root, "Label", middle, new Vector2(0f, -30f), new Vector2(width, 26f), 20);
            return g;
        }

        private void Update()
        {
            if (_me == null && LocalPlayer.Root != null) _me = LocalPlayer.Root.GetComponent<PlayerMotor>();
            foreach (Gauge g in _gauges) Refresh(g);
        }

        private void Refresh(Gauge g)
        {
            BustController bust = BustController.Of(g.Team);
            if (g.Root.gameObject.activeSelf != (bust != null)) g.Root.gameObject.SetActive(bust != null);
            if (bust == null) return;

            float w = width * Mathf.Clamp01(bust.Angle / bust.FallAngle);
            if (!Mathf.Approximately(g.Fill.rectTransform.sizeDelta.x, w)) g.Fill.rectTransform.sizeDelta = new Vector2(w, 18f);
            bool danger = bust.Angle >= _alarmDeg && !bust.HasFallen;
            bool red = danger && (SettingsStore.Current.reduceFlashes || Mathf.Repeat(Time.unscaledTime * blinkHz, 1f) < 0.6f);
            g.Fill.color = red ? Color.red : g.Color;

            int tenths = Mathf.RoundToInt(bust.Angle * 10f);
            bool own = _me != null && _me.Team == g.Team;
            if (tenths == g.ShownTenths && own == g.ShownOwn) return; // rebuild the text only when it changes
            g.ShownTenths = tenths;
            g.ShownOwn = own;
            string value = Localizer.Number(tenths / 10f, "0.0");
            g.Label.text = Localizer.Table != null ? Localizer.Table.Format(own ? "hud.ownBust" : "hud.enemyBust", value) : value;
        }
    }
}
