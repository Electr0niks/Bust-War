using BustWars.Core.Bust;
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
    /// the right, each with its Bustus's face, its team sign and whose it is for the local player. A gauge fills toward the fall
    /// angle, turns red and blinks from the alarm angle on (the last mood threshold, when Bustus screams).
    /// </summary>
    public sealed class TiltGaugeView : MonoBehaviour
    {
        [SerializeField] private Color blue = UiStyle.Blue;
        [SerializeField] private Color orange = UiStyle.Orange;
        [SerializeField] private float width = 300f;
        [SerializeField] private float gapPx = 60f;
        [Tooltip("Under 3 per second: the limit usually advised for photosensitive players.")]
        [SerializeField] private float blinkHz = 2.5f;

        private const float FillHeight = 24f;

        private sealed class Gauge
        {
            public Team Team;
            public Color Color;
            public RectTransform Root;
            public Image Fill;
            public Image Face;
            public Vector2 FaceAt;
            public BustMood Mood = (BustMood)(-1);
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
            UiFactory.Panel(g.Root, "Back", middle, Vector2.zero, new Vector2(width + 10f, 34f), UiStyle.Hud);
            g.Fill = UiFactory.Panel(g.Root, "Fill", middle, Vector2.zero, new Vector2(0f, FillHeight), color);
            g.Fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            g.Fill.rectTransform.anchoredPosition = new Vector2(-width * 0.5f, 0f);
            // His portrait at the outer end, spilling a little over its medal, with the sign of the team on its corner.
            g.FaceAt = new Vector2(side * (width * 0.5f + 36f), -8f);
            UiFactory.Image(g.Root, "MedalEdge", middle, g.FaceAt, Vector2.one * 88f, UiStyle.Ink, UiFactory.Disc);
            UiFactory.Image(g.Root, "Medal", middle, g.FaceAt, Vector2.one * 80f, Color.Lerp(color, UiStyle.Ink, 0.45f), UiFactory.Disc);
            g.Face = UiFactory.Picture(g.Root, "Face", middle, g.FaceAt, 96f, null);
            Vector2 badge = g.FaceAt + new Vector2(side * 32f, -30f);
            UiFactory.Image(g.Root, "Badge", middle, badge, Vector2.one * 32f, UiStyle.Ink, UiFactory.Disc);
            UiFactory.TeamSign(g.Root, team, middle, badge, 20f, color);
            g.Label = UiFactory.Text(g.Root, "Label", middle, new Vector2(0f, -32f), new Vector2(width, 26f), 22);
            UiFactory.AddOutline(g.Label, 1.5f);
            return g;
        }

        private void Update()
        {
            if (_me == null && LocalPlayer.Root != null) _me = LocalPlayer.Root.GetComponent<PlayerMotor>();
            foreach (Gauge g in _gauges) Refresh(g);
        }

        // Same mood as the real one, and he trembles once he may fall.
        private static void ShowFace(Gauge g, BustController bust, bool danger)
        {
            if (BalanceLoader.Current == null) return;
            BustMood mood = BustMoodRules.FromAngle(BalanceLoader.Current.bust, bust.Angle, bust.HasFallen);
            if (mood != g.Mood)
            {
                g.Mood = mood;
                g.Face.sprite = UiTheme.FaceOf(g.Team, mood);
                g.Face.enabled = g.Face.sprite != null;
            }
            float shake = danger ? Mathf.Sin(Time.unscaledTime * 45f) * 1.5f : 0f;
            g.Face.rectTransform.anchoredPosition = g.FaceAt + new Vector2(shake, 0f);
        }

        private void Refresh(Gauge g)
        {
            BustController bust = BustController.Of(g.Team);
            if (g.Root.gameObject.activeSelf != (bust != null)) g.Root.gameObject.SetActive(bust != null);
            if (bust == null) return;

            float w = width * Mathf.Clamp01(bust.Angle / bust.FallAngle);
            if (!Mathf.Approximately(g.Fill.rectTransform.sizeDelta.x, w)) g.Fill.rectTransform.sizeDelta = new Vector2(w, FillHeight);
            bool danger = bust.Angle >= _alarmDeg && !bust.HasFallen;
            bool red = danger && (SettingsStore.Current.reduceFlashes || Mathf.Repeat(Time.unscaledTime * blinkHz, 1f) < 0.6f);
            g.Fill.color = red ? UiStyle.Red : g.Color;
            ShowFace(g, bust, danger);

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
