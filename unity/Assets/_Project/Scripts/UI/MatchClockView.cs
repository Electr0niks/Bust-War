using BustWars.Core.Match;
using BustWars.Game.Audio;
using BustWars.Game.Match;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>
    /// M5: the match clock under the bust gauge (docs/UI.md): "Préparation 1:42", then the elapsed time.
    /// The last 3 s of the preparation count down in the middle of the screen, and each new phase gets a
    /// banner and its sound (docs/AUDIO_VFX.md).
    /// </summary>
    public sealed class MatchClockView : MonoBehaviour
    {
        [SerializeField] private float bannerSec = 2.5f;
        [SerializeField] private Color tensionColor = new Color(1f, 0.65f, 0.25f);
        [SerializeField] private Color suddenDeathColor = new Color(1f, 0.3f, 0.25f);

        private Text _clock;
        private Text _countdown;
        private Text _banner;
        private MatchDirector _director;
        private int _shownSec = -1;
        private int _shownCount;
        private float _bannerUntil;

        private void Start()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "ClockCanvas", 15);
            _clock = UiFactory.Pill(canvas.transform, "Clock", new Vector2(0.5f, 1f), new Vector2(0f, -122f), 40f, 26);
            _countdown = UiFactory.Text(canvas.transform, "Countdown", new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(300f, 260f), 220);
            UiFactory.AddOutline(_countdown, 6f);
            _banner = UiFactory.Text(canvas.transform, "PhaseBanner", new Vector2(0.5f, 0.5f), new Vector2(0f, 180f), new Vector2(1400f, 130f), 100);
            UiFactory.AddOutline(_banner, 5f);
            _banner.color = new Color(1f, 0.9f, 0.5f);
            _clock.text = _countdown.text = _banner.text = string.Empty;
        }

        private void OnDestroy()
        {
            if (_director != null) _director.PhaseChanged -= OnPhaseChanged;
        }

        private void Update()
        {
            if (_director == null)
            {
                _director = MatchDirector.Current;
                if (_director == null) return;
                _director.PhaseChanged += OnPhaseChanged;
            }
            MatchClock clock = _director.Clock;
            if (_director.IsTrainingMode)
            {
                if (_shownSec != -2) { _shownSec = -2; _clock.text = Localizer.Get("menu.training"); _clock.color = Color.white; }
                return;
            }
            if (_director.InLobby) // the clock starts with the match, not in the lobby
            {
                if (_shownSec != -3) { _shownSec = -3; _clock.text = _countdown.text = string.Empty; }
                return;
            }
            ShowClock(clock);
            ShowCountdown(clock);
            if (_banner.text.Length > 0 && Time.unscaledTime >= _bannerUntil) _banner.text = string.Empty;
            Transform b = _banner.rectTransform;
            if (b.localScale.x > 1f) b.localScale = Vector3.one * Mathf.MoveTowards(b.localScale.x, 1f, Time.unscaledDeltaTime * 2f);
        }

        // Text rebuilt only when the shown second changes.
        private void ShowClock(MatchClock clock)
        {
            bool prep = clock.IsPreparation;
            int sec = Mathf.CeilToInt(prep ? clock.PreparationLeftSec : clock.ElapsedSec);
            if (sec == _shownSec) return;
            _shownSec = sec;
            string time = $"{sec / 60}:{sec % 60:00}";
            if (Localizer.Table == null) { _clock.text = time; return; }
            string key = prep ? "match.clock.preparation" : clock.IsSuddenDeath ? "match.clock.suddenDeath" : "match.clock.elapsed";
            _clock.text = Localizer.Table.Format(key, time);
            _clock.color = clock.IsSuddenDeath ? suddenDeathColor : clock.Phase == MatchPhase.Tension ? tensionColor : Color.white;
        }

        // 3, 2, 1 in big letters with a tick each, then the gong comes with the phase change.
        private void ShowCountdown(MatchClock clock)
        {
            int count = clock.IsPreparation && !clock.IsOver ? Mathf.CeilToInt(clock.PreparationLeftSec) : 0;
            if (count > 3) count = 0;
            if (count == _shownCount) return;
            _shownCount = count;
            _countdown.text = count > 0 ? count.ToString() : string.Empty;
            if (count > 0) SfxPlayer.Play2D(Sfx.CountTick, 0.8f);
        }

        private void OnPhaseChanged(MatchPhase phase, bool announced)
        {
            _shownSec = -1;
            if (!announced) return;
            switch (phase)
            {
                case MatchPhase.Midgame: Banner("match.phase.go", Color.white); SfxPlayer.Play2D(Sfx.Gong, 0.9f); break;
                case MatchPhase.Tension: Banner("match.phase.tension", tensionColor); SfxPlayer.Play2D(Sfx.Horn, 0.7f); break;
                case MatchPhase.SuddenDeath: Banner("match.phase.suddenDeath", suddenDeathColor); SfxPlayer.Play2D(Sfx.Alarm, 0.8f); break;
            }
        }

        private void Banner(string key, Color color)
        {
            _banner.text = Localizer.Get(key);
            _banner.color = color;
            _banner.rectTransform.localScale = Vector3.one * 1.5f;
            _bannerUntil = Time.unscaledTime + bannerSec;
        }
    }
}
