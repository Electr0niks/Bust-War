using BustWars.Game.Building;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>
    /// M4: under the crosshair while a piece is in hand (docs/UI.md): how to place it, or in red why it
    /// cannot go there ("Too close to a spawn"...).
    /// </summary>
    public sealed class BuildHintView : MonoBehaviour
    {
        private const string HowToPlaceKey = "build.hint";

        [SerializeField] private Color hintColor = new Color(1f, 1f, 1f, 0.85f);
        [SerializeField] private Color refusalColor = new Color(1f, 0.4f, 0.35f);

        private Text _text;
        private PlayerBuilder _builder;
        private string _shownKey;
        private int _shownVersion;

        private void Start()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "BuildHintCanvas", 6);
            _text = UiFactory.Text(canvas.transform, "BuildHint", new Vector2(0.5f, 0.5f), new Vector2(0f, -45f),
                new Vector2(600f, 30f), 20);
            LocalPlayer.Changed += Bind;
            Bind();
        }

        private void OnDestroy() => LocalPlayer.Changed -= Bind;

        private void Bind() => _builder = LocalPlayer.Root != null ? LocalPlayer.Root.GetComponent<PlayerBuilder>() : null;

        private void Update()
        {
            string key = _builder != null && _builder.isActiveAndEnabled ? _builder.HintKey : null;
            if (key == _shownKey && _shownVersion == PlayerControls.Version && (key == null || _text.color == (_builder.HintIsRefusal ? refusalColor : hintColor))) return;
            _shownKey = key;
            _shownVersion = PlayerControls.Version;
            if (key == HowToPlaceKey && Localizer.Table != null)
                _text.text = Localizer.Table.Format(key, KeyNames.Of(PlayerControls.Attack), KeyNames.Of(PlayerControls.Rotate));
            else _text.text = key != null ? Localizer.Get(key) : string.Empty;
            _text.color = key != null && _builder.HintIsRefusal ? refusalColor : hintColor;
        }
    }
}
