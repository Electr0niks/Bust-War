using BustWars.Core.Config;
using BustWars.Core.Economy;
using BustWars.Core.Inventory;
using BustWars.Core.Match;
using BustWars.Game.Config;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Economy
{
    /// <summary>
    /// M3 step 3: a gold generator (GDD section 8). Where the rules run (offline or host) it pops physical
    /// coins at its rhythm: base generators follow the team size (same gold per player in every format) and
    /// the team's upgrade; the center one is faster and the same for everyone. Coins belong to whoever
    /// walks over them first. It pauses while too many of its coins lie around (performance).
    /// </summary>
    public sealed class GoldGeneratorView : MonoBehaviour
    {
        [SerializeField] private bool center;
        [SerializeField] private Team team;
        [SerializeField] private ItemCatalog catalog;
        [SerializeField] private TeamEconomy teamEconomy;
        [Tooltip("Spinning coin on top, purely visual.")]
        [SerializeField] private Transform spinner;
        [SerializeField] private float spinDegPerSec = 120f;
        [SerializeField] private float popSpeed = 3.5f;
        [SerializeField] private float nearbyRadiusM = 4f;

        private BalanceConfig _balance;
        private GoldGenerator _generator;
        private WorldItem _coinPrefab;
        private int _popCount;
        private float _pulse;
        private Vector3 _spinnerScale;

        public bool IsCenter => center;
        public Team Team => team;
        public float IntervalSec => _generator != null ? _generator.IntervalSec : 0f;

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            if (_balance == null || catalog == null || !catalog.TryGet(ItemIds.Gold, out ItemCatalog.Entry entry) || entry.prefab == null)
            {
                Debug.LogError("GoldGeneratorView: needs the balance and a gold coin prefab in the catalog.", this);
                enabled = false;
                return;
            }
            _coinPrefab = entry.prefab;
            _generator = center ? GoldGenerator.ForCenter(_balance) : GoldGenerator.ForBase(_balance, 1, false);
            if (spinner != null) _spinnerScale = spinner.localScale;
        }

        private void Update()
        {
            if (spinner != null)
            {
                spinner.Rotate(0f, spinDegPerSec * Time.deltaTime, 0f, Space.World);
                _pulse = Mathf.Max(0f, _pulse - Time.deltaTime * 4f);
                spinner.localScale = _spinnerScale * (1f + 0.35f * _pulse);
            }
            if (!Net.HasAuthority) return;

            if (!center)
            {
                bool upgraded = teamEconomy != null && teamEconomy.Has(team, TeamUpgrade.BaseGenerator);
                _generator.SetInterval(GoldGenerator.BaseInterval(_balance, TeamSize(), upgraded));
            }
            // Phases: in the preparation only the bases give gold; x1.5 from the tension on (GDD sections 3 and 8).
            var director = Match.MatchDirector.Current;
            if (director != null && (director.InLobby || director.Clock.IsOver || (center && director.Clock.IsPreparation))) return;
            float speed = director != null ? director.Clock.GeneratorSpeedFactor : 1f;
            int coins = _generator.Tick(Time.deltaTime, speed);
            for (int i = 0; i < coins; i++)
                if (CoinsNearby() < _balance.economy.generatorMaxCoins) Pop();
        }

        // Players of this team in the game (at least one, so a lone tester still earns).
        private int TeamSize()
        {
            int n = 0;
            var players = PlayerMotor.All; // asked every frame: never search the scene here
            for (int i = 0; i < players.Count; i++)
                if (players[i].Team == team) n++;
            return Mathf.Max(1, n);
        }

        private int CoinsNearby()
        {
            int n = 0;
            float r2 = nearbyRadiusM * nearbyRadiusM;
            var items = WorldItem.Active;
            for (int i = 0; i < items.Count; i++)
                if (items[i].ItemId == ItemIds.Gold && (items[i].transform.position - transform.position).sqrMagnitude <= r2) n++;
            return n;
        }

        // A coin jumps out of the top and lands around the generator (golden angle: evenly spread, no randomness).
        private void Pop()
        {
            float angle = _popCount++ * 137.5f;
            Vector3 side = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            Vector3 at = transform.position + Vector3.up * 0.9f;
            WorldItem coin = Net.Spawn(_coinPrefab, at, Quaternion.Euler(90f, angle, 0f));
            if (coin == null) return;
            coin.Count = 1;
            coin.Body.linearVelocity = side * (popSpeed * 0.45f) + Vector3.up * popSpeed;
            _pulse = 1f;
        }
    }
}
