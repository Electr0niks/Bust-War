using BustWars.Core.Bust;
using BustWars.Core.Inventory;
using BustWars.Game.Bust;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using BustWars.Game.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BustWars.Game.DebugTools
{
    /// <summary>
    /// M1 step 10: measures for the acceptance criteria. Frame rate, bust angle, a timer from the first
    /// bust hit to its fall (criterion 2: 1 to 2 minutes), physics objects and how many sleep (criterion 3).
    /// F1 hides it, F5 drops 50 crates, F6 stands the bust back up, F7 gives every player the weapons. Text refreshes 4 times a second.
    /// </summary>
    public sealed class DebugOverlay : MonoBehaviour
    {
        [SerializeField] private BustController bust;
        [SerializeField] private Vector3 crateDropCenter = new Vector3(0f, 12f, 0f);
        [SerializeField] private float refreshSec = 0.25f;

#if UNITY_EDITOR || DEBUG
        private static bool Developer => true;
#else
        private static bool Developer => false;
#endif

        private Text _text;
        private GameObject _panel;
        private float _nextRefresh;
        private int _frames;
        private float _frameTime;
        private float _fps;
        private float _timerStart = -1f;
        private float _timerEnd = -1f;
        private readonly System.Text.StringBuilder _sb = new System.Text.StringBuilder(256);

        private void Start()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "DebugCanvas", 30);
            _panel = UiFactory.Image(canvas.transform, "Panel", new Vector2(0f, 1f), new Vector2(190f, -80f),
                new Vector2(360f, 140f), new Color(0f, 0f, 0f, 0.45f)).gameObject;
            _text = UiFactory.Text(_panel.transform, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(340f, 130f), 16,
                TextAnchor.UpperLeft);
            _text.horizontalOverflow = HorizontalWrapMode.Wrap;
            _panel.SetActive(Developer); // a player may still ask for it with F1
            if (bust != null)
            {
                bust.Hit += OnBustHit;
                bust.WasReset += OnBustReset;
            }
        }

        private void OnDestroy()
        {
            if (bust == null) return;
            bust.Hit -= OnBustHit;
            bust.WasReset -= OnBustReset;
        }

        private void OnBustHit(BustHitResult result, Vector3 point)
        {
            if (_timerStart < 0f) _timerStart = Time.time;
            if (result == BustHitResult.Fallen) _timerEnd = Time.time;
        }

        private void OnBustReset()
        {
            _timerStart = -1f;
            _timerEnd = -1f;
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f1Key.wasPressedThisFrame) _panel.SetActive(!_panel.activeSelf);
#if UNITY_EDITOR || DEBUG
                // Cheats for measuring: never in a release build.
                if (kb.f5Key.wasPressedThisFrame) DropCrates(50);
                if (kb.f6Key.wasPressedThisFrame && bust != null) bust.ResetBust();
                if (kb.f7Key.wasPressedThisFrame) GiveWeaponKit();
                if (kb.f8Key.wasPressedThisFrame) SpawnRareItem();
                if (kb.f9Key.wasPressedThisFrame && Match.MatchDirector.Current != null) Match.MatchDirector.Current.AuthoritySkipPhase();
#endif
            }

            _frames++;
            _frameTime += Time.unscaledDeltaTime;
            if (Time.unscaledTime < _nextRefresh || !_panel.activeSelf) return;
            _nextRefresh = Time.unscaledTime + refreshSec;
            _fps = _frameTime > 0f ? _frames / _frameTime : 0f;
            _frames = 0;
            _frameTime = 0f;
            Refresh();
        }

        private void Refresh()
        {
            int asleep = 0;
            var items = WorldItem.Active;
            for (int i = 0; i < items.Count; i++)
                if (items[i].Body.IsSleeping()) asleep++;

            float timer = _timerStart < 0f ? 0f : (_timerEnd >= 0f ? _timerEnd : Time.time) - _timerStart;
            _sb.Clear();
            _sb.AppendLine(Localizer.Table != null ? Localizer.Table.Format("debug.fps", Mathf.RoundToInt(_fps)) : "");
            if (bust != null)
            {
                _sb.AppendLine(Localizer.Table?.Format("debug.bustAngle", bust.Angle, bust.FallAngle));
                _sb.AppendLine(Localizer.Table?.Format("debug.timer", timer));
            }
            _sb.AppendLine(Localizer.Table?.Format("debug.objects", items.Count, asleep));
            if (Developer) _sb.Append(Localizer.Get("debug.help"));
            _text.text = _sb.ToString();
        }

        // Until the shop (M3 step 3): every player gets one of each weapon and 20 arrows.
        private void GiveWeaponKit()
        {
            if (!Net.HasAuthority) return; // the host changes everyone's inventory
            foreach (var h in FindObjectsByType<PlayerInventoryHolder>())
            {
                if (h.Inventory == null) continue;
                foreach (string id in new[] { ItemIds.Bat, ItemIds.Mallet, ItemIds.Pickaxe, ItemIds.Bow })
                    if (h.Inventory.CountOf(id) == 0) h.Inventory.Add(id, 1);
                h.Inventory.Add(ItemIds.Arrow, 20);
                h.OnContentsChanged(-1);
                if (Net.IsOnline && h.TryGetComponent(out PlayerActions actions)) actions.SendInventoryToOwner();
            }
        }

        // A rare item on the center pedestal now, each press the next one of the pool.
        private int _nextRare;

        private void SpawnRareItem()
        {
            if (!Net.HasAuthority || BustWars.Game.Config.BalanceLoader.Current == null) return;
            var pedestal = FindAnyObjectByType<BustWars.Game.Match.RarePedestal>();
            string[] pool = BustWars.Game.Config.BalanceLoader.Current.rareItems.pool;
            if (pedestal == null || pool.Length == 0) return;
            pedestal.SpawnNow(pool[_nextRare++ % pool.Length]);
        }

        private void DropCrates(int count)
        {
            if (!Net.HasAuthority) return; // the host spawns for everyone
            int side = Mathf.CeilToInt(Mathf.Sqrt(count));
            for (int i = 0; i < count; i++)
            {
                int x = i % side, z = i / side;
                Vector3 p = crateDropCenter + new Vector3((x - side * 0.5f) * 1.1f, (i % 3) * 1.2f, (z - side * 0.5f) * 1.1f);
                LocalPlayer.Holder?.Spawn(ItemIds.Crate, p, Quaternion.Euler(0f, i * 17f, 0f));
            }
        }
    }
}
