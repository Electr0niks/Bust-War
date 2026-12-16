using BustWars.Core.Combat;
using BustWars.Game.Combat;
using BustWars.Game.Network;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>
    /// M3 (docs/UI.md): the local player's health bar at the bottom left (red when low, a white "lost"
    /// part that drains behind it), a red flash at the screen edges when hurt, a note while invulnerable,
    /// and the knocked-out screen with the respawn countdown.
    /// </summary>
    public sealed class HealthView : MonoBehaviour
    {
        [SerializeField] private Vector2 barSize = new Vector2(280f, 34f);
        [SerializeField] private float lostDrainPerSec = 40f;
        [SerializeField] private float flashSec = 0.35f;

        private static readonly Color FullColor = new Color(0.35f, 0.85f, 0.4f);
        private static readonly Color LowColor = new Color(0.95f, 0.25f, 0.2f);

        private RectTransform _fill;
        private RectTransform _lost;
        private Image _fillImage;
        private Text _hpText;
        private Text _invulnText;
        private Image _flash;
        private Image _deathShade;
        private Text _deathTitle;
        private Text _countdown;

        private PlayerVitals _vitals;
        private float _shownHp = -1f;
        private float _lostHp;
        private float _flashLeft;
        private int _shownSeconds = -1;
        private bool _shownDead;

        private void Start()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "HealthCanvas", 15);
            var bottomLeft = new Vector2(0f, 0f);
            Image back = UiFactory.Panel(canvas.transform, "HealthBar", bottomLeft, new Vector2(64f + barSize.x * 0.5f, 60f),
                barSize + new Vector2(10f, 10f), UiStyle.Hud);
            _lost = BarPart(back.transform, "Lost", new Color(1f, 1f, 1f, 0.8f)).rectTransform;
            _fillImage = BarPart(back.transform, "Fill", FullColor);
            _fill = _fillImage.rectTransform;
            _hpText = UiFactory.Text(back.transform, "Hp", new Vector2(0.5f, 0.5f), Vector2.zero, barSize, 24);
            UiFactory.AddOutline(_hpText, 1.5f);
            UiFactory.Picture(back.transform, "Heart", new Vector2(0f, 0.5f), new Vector2(-4f, 0f), 70f, UiTheme.IconOf("heart"));
            _invulnText = UiFactory.Pill(canvas.transform, "Invulnerable", bottomLeft, new Vector2(64f + barSize.x * 0.5f, 112f), 34f, 20);
            _invulnText.color = new Color(0.75f, 0.9f, 1f);
            _invulnText.text = Localizer.Get("hud.invulnerable");
            _invulnText.enabled = false;

            _flash = FullScreen(canvas.transform, "HurtFlash", new Color(0.9f, 0.05f, 0.05f, 0f));
            _flash.sprite = UiFactory.VignetteSprite(128, 0.45f); // clear in the middle, red at the edges
            _flash.raycastTarget = false;

            _deathShade = FullScreen(canvas.transform, "KnockedOut", new Color(0.05f, 0.03f, 0.08f, 0.7f));
            _deathTitle = UiFactory.Text(_deathShade.transform, "Title", new Vector2(0.5f, 0.5f), new Vector2(0f, 40f),
                new Vector2(900f, 110f), 88);
            _deathTitle.color = UiStyle.Red;
            UiFactory.AddOutline(_deathTitle, 4f);
            _countdown = UiFactory.Text(_deathShade.transform, "Countdown", new Vector2(0.5f, 0.5f), new Vector2(0f, -40f),
                new Vector2(600f, 50f), 36);
            _deathShade.gameObject.SetActive(false);

            LocalPlayer.Changed += Bind;
            Bind();
        }

        private void OnDestroy()
        {
            LocalPlayer.Changed -= Bind;
            if (_vitals != null) _vitals.Hurt -= OnHurt;
            if (_flash != null && _flash.sprite != null) Destroy(_flash.sprite.texture);
        }

        // Follows the local player: it only exists once this machine has joined a game.
        private void Bind()
        {
            if (_vitals != null) _vitals.Hurt -= OnHurt;
            _vitals = LocalPlayer.Root != null ? LocalPlayer.Root.GetComponent<PlayerVitals>() : null;
            if (_vitals != null) _vitals.Hurt += OnHurt;
            _shownHp = -1f;
            _lostHp = _vitals != null ? _vitals.Hp : 0f;
            _fill.parent.gameObject.SetActive(_vitals != null);
        }

        private void OnHurt(float amount, Vector3 point) => _flashLeft = flashSec;

        private void Update()
        {
            if (_vitals == null) return;
            float max = Mathf.Max(1f, _vitals.MaxHp);
            float hp = _vitals.Hp;

            if (!Mathf.Approximately(hp, _shownHp))
            {
                _shownHp = hp;
                float k = Mathf.Clamp01(hp / max);
                _fill.anchorMax = new Vector2(k, 1f);
                _fillImage.color = Color.Lerp(LowColor, FullColor, Mathf.InverseLerp(0.2f, 0.6f, k));
                _hpText.text = string.Format(Localizer.Get("hud.hp"), Mathf.CeilToInt(hp));
            }
            // The lost part catches up after a hit; healing moves it at once.
            _lostHp = hp >= _lostHp ? hp : Mathf.MoveTowards(_lostHp, hp, lostDrainPerSec * Time.deltaTime);
            _lost.anchorMax = new Vector2(Mathf.Clamp01(_lostHp / max), 1f);

            _invulnText.enabled = _vitals.IsInvulnerable && !_vitals.IsDead;

            if (_flashLeft > 0f)
            {
                _flashLeft -= Time.deltaTime;
                Color c = _flash.color;
                c.a = (Settings.SettingsStore.Current.reduceFlashes ? 0.2f : 0.55f) * Mathf.Clamp01(_flashLeft / flashSec);
                _flash.color = c;
            }

            UpdateDeathScreen();
        }

        private void UpdateDeathScreen()
        {
            bool dead = _vitals.IsDead;
            if (dead != _shownDead)
            {
                _shownDead = dead;
                _deathShade.gameObject.SetActive(dead);
                _shownSeconds = -1;
                if (dead)
                    _deathTitle.text = Localizer.Get(_vitals.LastDeathCause == DeathCause.Void ? "death.fell" : "death.knockedOut");
            }
            if (!dead) return;
            int seconds = Mathf.CeilToInt(_vitals.RespawnRemainingSec);
            if (seconds == _shownSeconds) return;
            _shownSeconds = seconds;
            _countdown.text = string.Format(Localizer.Get("hud.respawnIn"), Mathf.Max(1, seconds));
        }

        private Image BarPart(Transform parent, string name, Color color)
        {
            Image img = UiFactory.Panel(parent, name, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, color);
            RectTransform r = img.rectTransform;
            r.anchorMin = new Vector2(0f, 0f);
            r.anchorMax = new Vector2(1f, 1f);
            r.offsetMin = new Vector2(5f, 5f);
            r.offsetMax = new Vector2(-5f, -5f);
            r.pivot = new Vector2(0f, 0.5f);
            return img;
        }

        private static Image FullScreen(Transform parent, string name, Color color)
        {
            Image img = UiFactory.Image(parent, name, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, color);
            RectTransform r = img.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            return img;
        }
    }
}
