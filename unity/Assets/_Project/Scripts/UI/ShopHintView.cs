using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>The hint under the crosshair when the player looks at its own shop counter (docs/UI.md).</summary>
    public sealed class ShopHintView : MonoBehaviour
    {
        private Text _hint;
        private Economy.PlayerShopper _shopper;
        private bool _shown;
        private int _version;

        private void Start()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "ShopHintCanvas", 11);
            _hint = UiFactory.Pill(canvas.transform, "ShopHint", new Vector2(0.5f, 0.5f), new Vector2(0f, -76f), 38f, 22);
            LocalPlayer.Changed += Bind;
            Bind();
        }

        private void Bind() => _shopper = LocalPlayer.Root != null ? LocalPlayer.Root.GetComponent<Economy.PlayerShopper>() : null;

        private void OnDestroy() => LocalPlayer.Changed -= Bind;

        private void Update()
        {
            bool show = _shopper != null && !_shopper.IsOpen && _shopper.LooksAtOwnCounter;
            if (show == _shown && (!show || _version == PlayerControls.Version)) return;
            _shown = show;
            _version = PlayerControls.Version;
            _hint.text = show && Localizer.Table != null ? Localizer.Table.Format("shop.openHint", KeyNames.Of(PlayerControls.Interact)) : string.Empty;
        }
    }
}
