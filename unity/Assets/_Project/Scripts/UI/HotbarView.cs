using BustWars.Core.Inventory;
using BustWars.Game.Config;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>
    /// Bottom-center hotbar (docs/UI.md): numbered slots with the item color and count, the active slot
    /// bigger and highlighted, a pulse when a slot receives an item, the selected item's name above.
    /// </summary>
    public sealed class HotbarView : MonoBehaviour
    {
        [SerializeField] private float slotSize = 72f;
        [SerializeField] private float spacing = 10f;

        private Image[] _frames;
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
            int n = BalanceLoader.Current != null ? BalanceLoader.Current.player.inventorySlots : 5;
            _frames = new Image[n];
            _icons = new Image[n];
            _counts = new Text[n];
            _pulse = new float[n];
            _shownIds = new string[n];
            _shownCounts = new int[n];
            float width = n * slotSize + (n - 1) * spacing;
            var bottom = new Vector2(0.5f, 0f);
            for (int i = 0; i < n; i++)
            {
                float x = -width * 0.5f + slotSize * 0.5f + i * (slotSize + spacing);
                _frames[i] = UiFactory.Image(canvas.transform, $"Slot{i + 1}", bottom, new Vector2(x, 60f),
                    new Vector2(slotSize, slotSize), new Color(0f, 0f, 0f, 0.45f));
                _icons[i] = UiFactory.Image(_frames[i].transform, "Icon", new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(slotSize * 0.55f, slotSize * 0.55f), Color.white);
                Text number = UiFactory.Text(_frames[i].transform, "Number", new Vector2(0f, 1f), new Vector2(12f, -12f),
                    new Vector2(20f, 20f), 16);
                number.text = (i + 1).ToString();
                _counts[i] = UiFactory.Text(_frames[i].transform, "Count", new Vector2(1f, 0f), new Vector2(-16f, 14f),
                    new Vector2(30f, 20f), 18, TextAnchor.MiddleRight);
            }
            _name = UiFactory.Text(canvas.transform, "SelectedName", bottom, new Vector2(0f, 60f + slotSize * 0.5f + 34f),
                new Vector2(400f, 30f), 22);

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
                if (has) _icons[i].color = entry.iconColor;
                _counts[i].text = s.Count > 1 ? s.Count.ToString() : string.Empty;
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
                _frames[i].color = i == selected ? new Color(1f, 0.85f, 0.3f, 0.75f) : new Color(0f, 0f, 0f, 0.45f);
            }
        }
    }
}
