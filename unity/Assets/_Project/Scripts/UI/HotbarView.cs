using BustWars.Core.Inventory;
using BustWars.Game.Config;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>
    /// Bottom-center hotbar (docs/UI.md): numbered slots with the item's picture and count, the gold-only
    /// slot set apart on the right, the active slot bigger and highlighted, a pulse when a slot receives an item, the selected item's name above.
    /// </summary>
    public sealed class HotbarView : MonoBehaviour
    {
        [SerializeField] private float slotSize = 72f;
        [SerializeField] private float spacing = 10f;

        private const float PurseGap = 16f;
        private static readonly Color EmptyPurse = new Color(1f, 1f, 1f, 0.3f);

        private int _purse = -1;
        private Image[] _frames;
        private Image[] _selection;
        private Image[] _icons;
        private Text[] _counts;
        private Text _name;
        private float[] _pulse;
        private string[] _shownIds;
        private int[] _shownCounts;
        private PlayerInventoryHolder holder;

        private void Start()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "HotbarCanvas", 10);
            int items = BalanceLoader.Current != null ? BalanceLoader.Current.player.inventorySlots : 5;
            int n = items + (BalanceLoader.Current != null && BalanceLoader.Current.player.goldSlot ? 1 : 0);
            _frames = new Image[n];
            _selection = new Image[n];
            _icons = new Image[n];
            _counts = new Text[n];
            _pulse = new float[n];
            _shownIds = new string[n];
            _shownCounts = new int[n];
            float width = items * slotSize + (items - 1) * spacing;
            var bottom = new Vector2(0.5f, 0f);
            for (int i = 0; i < n; i++)
            {
                float x = -width * 0.5f + slotSize * 0.5f + i * (slotSize + spacing) + (i == items ? PurseGap : 0f);
                _frames[i] = UiFactory.Panel(canvas.transform, $"Slot{i + 1}", bottom, new Vector2(x, 60f),
                    new Vector2(slotSize, slotSize), UiStyle.Hud);
                _selection[i] = UiFactory.Panel(_frames[i].transform, "Selected", new Vector2(0.5f, 0.5f), Vector2.zero,
                    Vector2.one * (slotSize + 6f), UiStyle.Gold);
                _selection[i].sprite = UiStyle.Frame;
                _icons[i] = UiFactory.Image(_frames[i].transform, "Icon", new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(slotSize * 0.86f, slotSize * 0.86f), Color.white);
                if (i == items) _purse = i;
                Text number = UiFactory.Text(_frames[i].transform, "Number", new Vector2(0f, 1f), new Vector2(13f, -13f),
                    new Vector2(22f, 24f), 18);
                number.color = UiStyle.Soft;
                number.text = (i + 1).ToString();
                _counts[i] = UiFactory.Text(_frames[i].transform, "Count", new Vector2(1f, 0f), new Vector2(-33f, 16f),
                    new Vector2(56f, 40f), 28, TextAnchor.MiddleRight); // a lower box hides the number
                UiFactory.AddOutline(_counts[i], 2f);
                if (i == _purse) _counts[i].color = UiStyle.Gold;
            }
            _name = UiFactory.Text(canvas.transform, "SelectedName", bottom, new Vector2(0f, 60f + slotSize * 0.5f + 34f),
                new Vector2(400f, 30f), 24);
            UiFactory.AddOutline(_name, 1.5f);

            LocalPlayer.Changed += Bind;
            Bind();
        }

        // Follows the local player: it only exists once this machine has joined a game.
        private void Bind()
        {
            Unbind();
            holder = LocalPlayer.Holder;
            if (holder == null || holder.Inventory == null) { holder = null; return; }
            holder.Changed += Refresh;
            holder.SlotFilled += OnSlotFilled;
            for (int i = 0; i < _shownIds.Length; i++) { _shownIds[i] = null; _shownCounts[i] = -1; }
            Refresh();
        }

        private void Unbind()
        {
            if (holder == null) return;
            holder.Changed -= Refresh;
            holder.SlotFilled -= OnSlotFilled;
            holder = null;
        }

        private void OnDestroy()
        {
            LocalPlayer.Changed -= Bind;
            Unbind();
        }

        private void OnSlotFilled(int index) => _pulse[index] = 1f;

        private void Refresh()
        {
            if (holder == null) return;
            PlayerInventory inv = holder.Inventory;
            for (int i = 0; i < inv.SlotCount; i++)
            {
                ItemStack s = inv[i];
                if (s.ItemId == _shownIds[i] && s.Count == _shownCounts[i]) continue;
                _shownIds[i] = s.ItemId;
                _shownCounts[i] = s.Count;
                ItemCatalog.Entry entry = default;
                bool has = !s.IsEmpty && holder.Catalog.TryGet(s.ItemId, out entry);
                _icons[i].enabled = has;
                if (has)
                {
                    _icons[i].sprite = UiTheme.IconOf(s.ItemId);
                    _icons[i].color = _icons[i].sprite != null ? Color.white : entry.iconColor;
                }
                if (i == _purse && !has) // says what the empty slot is for
                {
                    _icons[i].enabled = true;
                    _icons[i].sprite = UiTheme.IconOf(ItemIds.Gold);
                    _icons[i].color = EmptyPurse;
                }
                _counts[i].text = s.Count > 1 || i == _purse ? s.Count.ToString() : string.Empty;
            }
            ItemStack sel = inv.Selected;
            _name.text = sel.IsEmpty ? string.Empty : Localizer.Get("item." + sel.ItemId);
        }

        private void Update()
        {
            if (holder == null) return;
            int selected = holder.Inventory.SelectedIndex;
            for (int i = 0; i < _frames.Length; i++)
            {
                _pulse[i] = Mathf.Max(0f, _pulse[i] - Time.unscaledDeltaTime * 4f);
                float scale = (i == selected ? 1.18f : 1f) + 0.15f * _pulse[i];
                _frames[i].rectTransform.localScale = new Vector3(scale, scale, 1f);
                if (_selection[i].enabled != (i == selected)) _selection[i].enabled = i == selected;
            }
        }
    }
}
