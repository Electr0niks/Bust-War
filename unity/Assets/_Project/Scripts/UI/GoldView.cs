using BustWars.Core.Inventory;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>
    /// M3 step 3: the player's gold, right of the hotbar (docs/UI.md). It pops when gold comes in and
    /// counts up, so a pickup is seen even in the middle of a fight. Also the hint at the counter.
    /// </summary>
    public sealed class GoldView : MonoBehaviour
    {
        [SerializeField] private float countUpPerSec = 30f;

        private Image _coin;
        private Text _amount;
        private Text _hint;
        private PlayerInventoryHolder _holder;
        private Economy.PlayerShopper _shopper;
        private float _shown;
        private int _target;
        private int _shownAmount = -1;
        private float _pulse;
        private bool _hintShown;
        private int _hintVersion;

        private void Start()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "GoldCanvas", 11);
            var bottom = new Vector2(0.5f, 0f);
            _coin = UiFactory.Image(canvas.transform, "Coin", bottom, new Vector2(270f, 60f), new Vector2(30f, 30f),
                new Color(1f, 0.82f, 0.2f));
            _coin.sprite = UiFactory.RoundSprite(64, 0f);
            _amount = UiFactory.Text(canvas.transform, "Amount", bottom, new Vector2(330f, 60f), new Vector2(80f, 34f), 26,
                TextAnchor.MiddleLeft);
            _amount.color = new Color(1f, 0.88f, 0.4f);
            _hint = UiFactory.Text(canvas.transform, "ShopHint", new Vector2(0.5f, 0.5f), new Vector2(0f, -70f),
                new Vector2(500f, 30f), 20);
            LocalPlayer.Changed += Bind;
            Bind();
        }

        private void Bind()
        {
            if (_holder != null) _holder.Changed -= OnChanged;
            _holder = LocalPlayer.Holder;
            _shopper = LocalPlayer.Root != null ? LocalPlayer.Root.GetComponent<Economy.PlayerShopper>() : null;
            if (_holder == null || _holder.Inventory == null) { _holder = null; return; }
            _holder.Changed += OnChanged;
            _target = _holder.Inventory.CountOf(ItemIds.Gold);
            _shown = _target;
        }

        private void OnDestroy()
        {
            LocalPlayer.Changed -= Bind;
            if (_holder != null) _holder.Changed -= OnChanged;
        }

        private void OnChanged()
        {
            int gold = _holder.Inventory.CountOf(ItemIds.Gold);
            if (gold > _target) _pulse = 1f;
            _target = gold;
            if (gold < _shown) _shown = gold; // spending shows at once
        }

        private void Update()
        {
            _shown = Mathf.MoveTowards(_shown, _target, countUpPerSec * Time.unscaledDeltaTime);
            int amount = Mathf.RoundToInt(_shown);
            if (amount != _shownAmount)
            {
                _shownAmount = amount;
                _amount.text = amount.ToString();
            }
            _pulse = Mathf.Max(0f, _pulse - Time.unscaledDeltaTime * 3f);
            float s = 1f + 0.4f * _pulse;
            _coin.rectTransform.localScale = new Vector3(s, s, 1f);
            _amount.rectTransform.localScale = new Vector3(1f + 0.2f * _pulse, 1f + 0.2f * _pulse, 1f);
            ShowHint(_shopper != null && !_shopper.IsOpen && _shopper.LooksAtOwnCounter);
        }

        private void ShowHint(bool show)
        {
            if (show == _hintShown && (!show || _hintVersion == PlayerControls.Version)) return;
            _hintShown = show;
            _hintVersion = PlayerControls.Version;
            _hint.text = show && Localizer.Table != null ? Localizer.Table.Format("shop.openHint", KeyNames.Of(PlayerControls.Interact)) : string.Empty;
        }
    }
}
