using System;
using System.Collections.Generic;
using BustWars.Core.Settings;
using BustWars.Game.Audio;
using BustWars.Game.Player;
using BustWars.Game.Settings;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>
    /// The settings panel (docs/UI.md, "Réglages"), opened from the main menu and the pause menu.
    /// Four tabs: general (mouse, language), picture, sound, keys. Changes apply at once and are saved
    /// when the panel closes (Back button or Escape).
    /// </summary>
    [NoAutoStaticsCleanup] // Instance and EscapeHandledFrame are reset by ResetStatics below.
    public sealed class SettingsView : MonoBehaviour
    {
        private const int Tabs = 4;

        private GameObject _root;
        private readonly GameObject[] _pages = new GameObject[Tabs];
        private readonly Image[] _tabImages = new Image[Tabs];
        private readonly List<Action> _refreshers = new List<Action>();
        private readonly List<Text> _keyLabels = new List<Text>();
        private InputActionRebindingExtensions.RebindingOperation _rebind;
        private int _rebindEndedFrame = -1;
        private Action _onClosed;
        private bool _refreshing;

        public static SettingsView Instance { get; private set; }

        /// <summary>The frame Escape closed this panel: the pause menu ignores that press.</summary>
        public static int EscapeHandledFrame { get; private set; } = -1;

        public static bool IsOpen => Instance != null && Instance._root != null && Instance._root.activeSelf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            EscapeHandledFrame = -1;
        }

        public void Open(Action onClosed = null)
        {
            _onClosed = onClosed;
            _root.SetActive(true);
            ShowTab(0);
            Refresh();
            SfxPlayer.Play2D(Sfx.ShopOpen, 0.5f);
        }

        public void Close()
        {
            if (!IsOpen) return;
            _rebind?.Cancel();
            _root.SetActive(false);
            SettingsStore.Save();
            SfxPlayer.Play2D(Sfx.ShopClose, 0.5f);
            Action done = _onClosed;
            _onClosed = null;
            done?.Invoke();
        }

        private void Awake()
        {
            Instance = this;
            Build();
            _root.SetActive(false);
        }

        private void OnDestroy()
        {
            _rebind?.Dispose();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!IsOpen || _rebind != null || Time.frameCount == _rebindEndedFrame) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                EscapeHandledFrame = Time.frameCount;
                Close();
            }
        }

        private void ShowTab(int tab)
        {
            for (int i = 0; i < Tabs; i++)
            {
                _pages[i].SetActive(i == tab);
                _tabImages[i].color = i == tab ? new Color(1f, 0.85f, 0.3f, 0.95f) : new Color(1f, 1f, 1f, 0.55f);
            }
        }

        private void Refresh()
        {
            _refreshing = true; // setting a slider's value must not count as a change by the player
            foreach (Action refresh in _refreshers) refresh();
            RefreshKeys();
            _refreshing = false;
        }

        private static void Changed() => SettingsStore.NotifyChanged();

        // ---- Layout ----

        private void Build()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "SettingsCanvas", 60);
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            _root = canvas.gameObject;
            var center = new Vector2(0.5f, 0.5f);

            Image backdrop = UiFactory.Image(canvas.transform, "Backdrop", center, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.55f));
            backdrop.rectTransform.anchorMin = Vector2.zero;
            backdrop.rectTransform.anchorMax = Vector2.one;
            backdrop.raycastTarget = true; // blocks clicks on the menus behind
            Image panel = UiFactory.Image(canvas.transform, "Panel", center, Vector2.zero, new Vector2(1000f, 760f), new Color(0.08f, 0.09f, 0.12f, 1f));

            Text title = UiFactory.Text(panel.transform, "Title", center, new Vector2(0f, 335f), new Vector2(900f, 50f), 34);
            title.text = Localizer.Get("menu.settings");

            string[] tabKeys = { "settings.tabGeneral", "settings.tabPicture", "settings.tabSound", "settings.keys" };
            for (int i = 0; i < Tabs; i++)
            {
                int tab = i;
                Button b = UiFactory.Button(panel.transform, "Tab" + i, center, new Vector2(-345f + i * 230f, 265f), new Vector2(215f, 46f),
                    Localizer.Get(tabKeys[i]));
                b.onClick.AddListener(() => { ShowTab(tab); SfxPlayer.Play2D(Sfx.ShopOpen, 0.3f); });
                _tabImages[i] = b.GetComponent<Image>();
                _pages[i] = UiFactory.Rect(panel.transform, "Page" + i, center, new Vector2(0f, -20f), new Vector2(1000f, 520f)).gameObject;
            }

            BuildGeneral(_pages[0].transform);
            BuildPicture(_pages[1].transform);
            BuildSound(_pages[2].transform);
            BuildKeys(_pages[3].transform);

            Button back = UiFactory.Button(panel.transform, "Back", center, new Vector2(0f, -330f), new Vector2(260f, 50f),
                Localizer.Get("settings.back"));
            back.onClick.AddListener(Close);
        }

        private float _nextPreview;

        private void BuildGeneral(Transform page)
        {
            GameSettings s = SettingsStore.Current;
            SliderRow(page, 0, "settings.sensitivity", GameSettings.MinSensitivity, GameSettings.MaxSensitivity,
                () => s.sensitivity, v => s.sensitivity = Mathf.Round(v * 10f) / 10f, v => v.ToString("0.0"));
            ChoiceRow(page, 1, "settings.invertY", () => OnOff(s.invertY), () => s.invertY = !s.invertY);
            ChoiceRow(page, 2, "settings.language", () => LanguageName(s.language), () => s.language = GameSettings.NextLanguage(s.language));
            Text note = UiFactory.Text(page, "LanguageNote", new Vector2(0.5f, 0.5f), new Vector2(180f, RowY(2) - 34f), new Vector2(420f, 26f), 20);
            note.text = Localizer.Get("settings.languageNote");
            note.color = new Color(1f, 1f, 1f, 0.6f);
        }

        private void BuildPicture(Transform page)
        {
            GameSettings s = SettingsStore.Current;
            SliderRow(page, 0, "settings.fov", GameSettings.MinFov, GameSettings.MaxFov,
                () => s.fov, v => s.fov = Mathf.Round(v), v => v.ToString("0") + "°");
            ChoiceRow(page, 1, "settings.reduceCameraEffects", () => OnOff(s.reduceCameraEffects),
                () => s.reduceCameraEffects = !s.reduceCameraEffects);
            ChoiceRow(page, 2, "settings.graphicsQuality", () => Localizer.Get("settings.quality" + s.graphicsQuality),
                () => s.graphicsQuality = (s.graphicsQuality + 1) % GameSettings.QualityLevels);
            ChoiceRow(page, 3, "settings.displayMode", () => Localizer.Get(s.fullscreen ? "settings.fullscreen" : "settings.windowed"),
                () => s.fullscreen = !s.fullscreen);
            ChoiceRow(page, 4, "settings.reduceFlashes", () => OnOff(s.reduceFlashes), () => s.reduceFlashes = !s.reduceFlashes);
        }

        private void BuildSound(Transform page)
        {
            GameSettings s = SettingsStore.Current;
            SliderRow(page, 0, "settings.volumeMaster", 0f, 100f,
                () => s.volumeMaster * 100f, v => s.volumeMaster = Mathf.Round(v) / 100f, v => v.ToString("0") + " %");
            SliderRow(page, 1, "settings.volumeSfx", 0f, 100f,
                () => s.volumeSfx * 100f, v => { s.volumeSfx = Mathf.Round(v) / 100f; Preview(Sfx.KnockWood); }, v => v.ToString("0") + " %");
            SliderRow(page, 2, "settings.volumeMusic", 0f, 100f,
                () => s.volumeMusic * 100f, v => s.volumeMusic = Mathf.Round(v) / 100f, v => v.ToString("0") + " %");
            SliderRow(page, 3, "settings.volumeBustus", 0f, 100f,
                () => s.volumeBustus * 100f, v => { s.volumeBustus = Mathf.Round(v) / 100f; Preview(Sfx.BustHmpf); }, v => v.ToString("0") + " %");
        }

        // A sample while a volume slider moves (the music is already playing).
        private void Preview(Sfx sfx)
        {
            if (Time.unscaledTime < _nextPreview) return;
            _nextPreview = Time.unscaledTime + 0.5f;
            SfxPlayer.Play2D(sfx, 0.7f);
        }

        private void BuildKeys(Transform page)
        {
            var center = new Vector2(0.5f, 0.5f);
            IReadOnlyList<PlayerControls.Rebindable> keys = PlayerControls.Rebindables;
            int perColumn = (keys.Count + 1) / 2;
            for (int i = 0; i < keys.Count; i++)
            {
                int index = i;
                float x = i < perColumn ? -240f : 240f;
                float y = 235f - (i % perColumn) * 47f;
                PlayerControls.Rebindable k = keys[i];
                Text label = UiFactory.Text(page, "KeyLabel" + i, center, new Vector2(x - 85f, y), new Vector2(280f, 40f), 20, TextAnchor.MiddleLeft);
                label.text = k.LabelArg > 0 ? string.Format(Localizer.Get(k.LabelKey), k.LabelArg) : Localizer.Get(k.LabelKey);
                Button b = UiFactory.Button(page, "Key" + i, center, new Vector2(x + 140f, y), new Vector2(150f, 40f), string.Empty);
                b.onClick.AddListener(() => StartRebind(index));
                _keyLabels.Add(b.GetComponentInChildren<Text>());
            }
            Text hint = UiFactory.Text(page, "KeysHint", center, new Vector2(0f, -205f), new Vector2(900f, 26f), 20);
            hint.text = Localizer.Get("keys.hint");
            hint.color = new Color(1f, 1f, 1f, 0.65f);
            Button reset = UiFactory.Button(page, "ResetKeys", center, new Vector2(0f, -250f), new Vector2(320f, 44f), Localizer.Get("keys.reset"));
            reset.onClick.AddListener(() =>
            {
                if (_rebind != null) return;
                PlayerControls.ResetToDefaults();
                RefreshKeys();
                SfxPlayer.Play2D(Sfx.ShopOpen, 0.4f);
            });
        }

        private static float RowY(int row) => 200f - row * 95f;

        private void SliderRow(Transform page, int row, string labelKey, float min, float max,
            Func<float> get, Action<float> set, Func<float, string> format)
        {
            var center = new Vector2(0.5f, 0.5f);
            float y = RowY(row);
            Label(page, row, labelKey);
            Slider slider = UiFactory.Slider(page, "Slider" + row, center, new Vector2(150f, y), new Vector2(340f, 30f), min, max);
            Text value = UiFactory.Text(page, "Value" + row, center, new Vector2(385f, y), new Vector2(110f, 40f), 22);
            slider.onValueChanged.AddListener(v =>
            {
                value.text = format(v);
                if (_refreshing) return;
                set(v);
                Changed();
            });
            _refreshers.Add(() =>
            {
                slider.SetValueWithoutNotify(get());
                value.text = format(get());
            });
        }

        private void ChoiceRow(Transform page, int row, string labelKey, Func<string> show, Action next)
        {
            Label(page, row, labelKey);
            Button b = UiFactory.Button(page, "Choice" + row, new Vector2(0.5f, 0.5f), new Vector2(180f, RowY(row)), new Vector2(400f, 46f),
                string.Empty);
            Text text = b.GetComponentInChildren<Text>();
            b.onClick.AddListener(() =>
            {
                next();
                Changed();
                text.text = show();
                SfxPlayer.Play2D(Sfx.ShopOpen, 0.3f);
            });
            _refreshers.Add(() => text.text = show());
        }

        private static void Label(Transform page, int row, string key)
        {
            Text t = UiFactory.Text(page, "Label" + row, new Vector2(0.5f, 0.5f), new Vector2(-250f, RowY(row)), new Vector2(380f, 46f), 24,
                TextAnchor.MiddleLeft);
            t.text = Localizer.Get(key);
        }

        private static string OnOff(bool on) => Localizer.Get(on ? "settings.on" : "settings.off");

        private static string LanguageName(string code) =>
            Localizer.Get(code == "fr" ? "settings.languageFr" : code == "en" ? "settings.languageEn" : "settings.languageAuto");

        // ---- Keys ----

        private void RefreshKeys()
        {
            IReadOnlyList<PlayerControls.Rebindable> keys = PlayerControls.Rebindables;
            for (int i = 0; i < keys.Count && i < _keyLabels.Count; i++)
                _keyLabels[i].text = KeyName(keys[i]);
        }

        // Keyboard keys use the Input System's names (they follow the keyboard layout); mouse buttons are ours.
        private static string KeyName(PlayerControls.Rebindable k)
        {
            string path = k.Action.bindings[k.BindingIndex].effectivePath;
            switch (path)
            {
                case "<Mouse>/leftButton": return Localizer.Get("keys.mouseLeft");
                case "<Mouse>/rightButton": return Localizer.Get("keys.mouseRight");
                case "<Mouse>/middleButton": return Localizer.Get("keys.mouseMiddle");
                case "<Mouse>/backButton": return Localizer.Get("keys.mouseBack");
                case "<Mouse>/forwardButton": return Localizer.Get("keys.mouseForward");
                default: return k.Action.GetBindingDisplayString(k.BindingIndex);
            }
        }

        private void StartRebind(int index)
        {
            if (_rebind != null) return;
            PlayerControls.Rebindable k = PlayerControls.Rebindables[index];
            bool wasEnabled = PlayerControls.Map.enabled;
            PlayerControls.Map.Disable(); // an action must be off while it listens for a new key
            string oldPath = k.Action.bindings[k.BindingIndex].effectivePath;
            _keyLabels[index].text = Localizer.Get("keys.pressKey");
            _rebind = k.Action.PerformInteractiveRebinding(k.BindingIndex)
                .WithExpectedControlType("Button")
                .WithCancelingThrough("<Keyboard>/escape")
                .WithControlsExcluding("<Keyboard>/anyKey")
                .OnMatchWaitForAnother(0.1f)
                .OnComplete(_ => EndRebind(k, oldPath, wasEnabled, true))
                .OnCancel(_ => EndRebind(k, oldPath, wasEnabled, false))
                .Start();
        }

        private void EndRebind(PlayerControls.Rebindable k, string oldPath, bool wasEnabled, bool done)
        {
            _rebind?.Dispose();
            _rebind = null;
            _rebindEndedFrame = Time.frameCount;
            if (done)
            {
                ResolveConflicts(k, oldPath);
                PlayerControls.StoreOverrides();
                SfxPlayer.Play2D(Sfx.ShopOpen, 0.4f);
            }
            if (wasEnabled) PlayerControls.Map.Enable();
            RefreshKeys();
        }

        // A key does one thing: the action that had the new key takes the old one (a fixed second key is cleared).
        private static void ResolveConflicts(PlayerControls.Rebindable changed, string oldPath)
        {
            string newPath = changed.Action.bindings[changed.BindingIndex].effectivePath;
            if (string.IsNullOrEmpty(newPath) || newPath == oldPath) return;
            foreach (InputAction action in PlayerControls.Map.actions)
            {
                for (int j = 0; j < action.bindings.Count; j++)
                {
                    if (action == changed.Action && j == changed.BindingIndex) continue;
                    InputBinding b = action.bindings[j];
                    if (b.isComposite || b.effectivePath != newPath) continue;
                    action.ApplyBindingOverride(j, IsRebindable(action, j) ? oldPath : string.Empty);
                }
            }
        }

        private static bool IsRebindable(InputAction action, int bindingIndex)
        {
            foreach (PlayerControls.Rebindable r in PlayerControls.Rebindables)
                if (r.Action == action && r.BindingIndex == bindingIndex) return true;
            return false;
        }
    }
}
