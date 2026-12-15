using BustWars.Game.Bust;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>Short reason messages ("Inventaire plein") and announcements. The end of the match is ResultsView.</summary>
    public sealed class MessageView : MonoBehaviour
    {
        [SerializeField] private float toastSec = 1.5f;

        private Text _toast;
        private float _toastUntil;
        private PlayerInventoryHolder _holder;
        private Economy.TeamEconomy _teams;
        private Match.RarePedestal _pedestal;
        private BustController[] _busts;

        private void Start()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "MessageCanvas", 20);
            _toast = UiFactory.Text(canvas.transform, "Toast", new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(600f, 32f), 24);
            _toast.text = string.Empty;

            LocalPlayer.Changed += BindPlayer;
            BindPlayer();
            // Scene network objects stay inactive until the game starts: look for inactive ones too.
            _teams = FindAnyObjectByType<Economy.TeamEconomy>(FindObjectsInactive.Include);
            if (_teams != null) _teams.Bought += ShowTeamPurchase;
            _pedestal = FindAnyObjectByType<Match.RarePedestal>(FindObjectsInactive.Include);
            if (_pedestal != null) _pedestal.Spawned += ShowRareSpawn;
            _busts = FindObjectsByType<BustController>(FindObjectsInactive.Include);
            foreach (BustController bust in _busts) bust.Hit += ShowBustHit;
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

        private void Update()
        {
            if (_toast.text.Length > 0 && Time.unscaledTime >= _toastUntil) _toast.text = string.Empty;
        }
    }
}
