using BustWars.Game.Bust;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>Short reason messages ("Inventaire plein") and the big "Victoire !" banner when the bust falls.</summary>
    public sealed class MessageView : MonoBehaviour
    {
        [SerializeField] private BustController enemyBust;
        [SerializeField] private float toastSec = 1.5f;

        private Text _toast;
        private Text _banner;
        private float _toastUntil;
        private PlayerInventoryHolder _holder;
        private Economy.TeamEconomy _teams;
        private Match.RarePedestal _pedestal;
        private BustController[] _busts;

        private void Start()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "MessageCanvas", 20);
            _toast = UiFactory.Text(canvas.transform, "Toast", new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(600f, 32f), 24);
            _banner = UiFactory.Text(canvas.transform, "Banner", new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(900f, 120f), 96);
            _banner.color = new Color(1f, 0.85f, 0.3f);
            _toast.text = string.Empty;
            _banner.text = string.Empty;

            LocalPlayer.Changed += BindPlayer;
            BindPlayer();
            // Scene network objects stay inactive until the game starts: look for inactive ones too.
            _teams = FindAnyObjectByType<Economy.TeamEconomy>(FindObjectsInactive.Include);
            if (_teams != null) _teams.Bought += ShowTeamPurchase;
            _pedestal = FindAnyObjectByType<Match.RarePedestal>(FindObjectsInactive.Include);
            if (_pedestal != null) _pedestal.Spawned += ShowRareSpawn;
            _busts = FindObjectsByType<BustController>(FindObjectsInactive.Include);
            foreach (BustController bust in _busts) bust.Hit += ShowBustHit;
            if (enemyBust != null)
            {
                enemyBust.Fallen += ShowVictory;
                enemyBust.WasReset += HideBanner;
            }
        }

        private void OnDestroy()
        {
            LocalPlayer.Changed -= BindPlayer;
            if (_holder != null) _holder.Denied -= ShowToast;
            if (_teams != null) _teams.Bought -= ShowTeamPurchase;
            if (_pedestal != null) _pedestal.Spawned -= ShowRareSpawn;
            if (_busts != null)
                foreach (BustController bust in _busts)
                    if (bust != null) bust.Hit -= ShowBustHit;
            if (enemyBust != null)
            {
                enemyBust.Fallen -= ShowVictory;
                enemyBust.WasReset -= HideBanner;
            }
        }

        private void BindPlayer()
        {
            if (_holder != null) _holder.Denied -= ShowToast;
            _holder = LocalPlayer.Holder;
            if (_holder != null) _holder.Denied += ShowToast;
        }

        private void ShowToast(string key)
        {
            _toast.text = Localizer.Get(key);
            _toastUntil = Time.unscaledTime + toastSec;
        }

        // A team purchase is announced to the team that made it (and the rival hears nothing).
        private void ShowTeamPurchase(Core.Match.Team team, Core.Economy.TeamUpgrade upgrade)
        {
            var vitals = LocalPlayer.Root != null ? LocalPlayer.Root.GetComponent<Combat.PlayerVitals>() : null;
            if (vitals == null || vitals.Team != team) return;
            ShowToast("shop.teamBought." + upgrade);
            Audio.SfxPlayer.Play2D(Audio.Sfx.Jingle, 0.5f);
        }

        // "Rare item in the center: Bomb!" for everyone, a little longer than a refusal.
        private void ShowRareSpawn(string itemId)
        {
            if (Localizer.Table == null) return;
            _toast.text = Localizer.Table.Format("rare.spawned", Localizer.Get("item." + itemId));
            _toastUntil = Time.unscaledTime + toastSec * 2f;
        }

        // A safety net saved a bust: everyone sees it (GDD section 11, a highlight).
        private void ShowBustHit(Core.Bust.BustHitResult result, Vector3 point)
        {
            if (result != Core.Bust.BustHitResult.SafetyNetTriggered) return;
            _toast.text = Localizer.Get("bust.netSaved");
            _toastUntil = Time.unscaledTime + toastSec * 2f;
        }

        private void ShowVictory()
        {
            _banner.text = Localizer.Get("results.victory");
            _banner.rectTransform.localScale = Vector3.one * 1.6f;
        }

        private void HideBanner() => _banner.text = string.Empty;

        private void Update()
        {
            if (_toast.text.Length > 0 && Time.unscaledTime >= _toastUntil) _toast.text = string.Empty;
            // Banner pops in, then settles.
            Transform b = _banner.rectTransform;
            if (b.localScale.x > 1f) b.localScale = Vector3.one * Mathf.MoveTowards(b.localScale.x, 1f, Time.unscaledDeltaTime * 3f);
        }
    }
}
