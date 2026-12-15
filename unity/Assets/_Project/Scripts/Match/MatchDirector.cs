using System;
using System.Collections.Generic;
using BustWars.Core.Config;
using BustWars.Core.Match;
using BustWars.Game.Building;
using BustWars.Game.Bust;
using BustWars.Game.Combat;
using BustWars.Game.Config;
using BustWars.Game.Economy;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using BustWars.Game.UI;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Match
{
    /// <summary>
    /// M5: the match clock and its phases (GDD section 3). Where the rules run (offline or host) it counts the
    /// time, ends the match when a bust falls, picks the end-of-match titles and starts a rematch; online
    /// clients follow the host. Scenes without a director (test scenes) behave like the middle of a match.
    /// </summary>
    [NoAutoStaticsCleanup] // Current is cleared by ResetStatics below.
    public sealed class MatchDirector : MonoBehaviour
    {
        [Tooltip("How often the host sends its clock to the clients (they count in between).")]
        [SerializeField] private float syncEverySec = 1f;

        private BalanceConfig _balance;
        private MatchClock _clock;
        private NetworkMatch _net;
        private MatchPhase _shownPhase;
        private bool _shownOver;
        private float _nextSync;
        private bool _followed;
        private string _results = string.Empty;

        public static MatchDirector Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        /// <summary>The phase now (the middle of a match when there is no director).</summary>
        public static MatchPhase PhaseNow => Current != null && Current._clock != null ? Current._clock.Phase : MatchPhase.Midgame;

        public static bool IsPreparation => PhaseNow == MatchPhase.Preparation;

        public MatchClock Clock => _clock;

        /// <summary>
        /// A new phase started, on every machine. Not announced (no banner, no sound) when a client joins a
        /// match already under way.
        /// </summary>
        public event Action<MatchPhase, bool> PhaseChanged;

        /// <summary>A bust fell: the winning team (every machine).</summary>
        public event Action<Team> Ended;

        /// <summary>A rematch started (every machine).</summary>
        public event Action Restarted;

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            if (_balance == null) { enabled = false; return; }
            _clock = new MatchClock(_balance);
            _net = GetComponent<NetworkMatch>();
            _shownPhase = _clock.Phase;
            Current = this;
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        private void Update()
        {
            _clock.Tick(Time.deltaTime); // clients count between the host's updates
            if (Net.HasAuthority)
            {
                CheckFallenBusts();
                if (Time.unscaledTime >= _nextSync) Publish();
            }
            ShowChanges();
        }

        // ---- Results ----

        /// <summary>The titles of the match that just ended (title, player name), in the order to show them.</summary>
        public List<(EndTitle title, string player)> Results()
        {
            var list = new List<(EndTitle, string)>();
            foreach (string line in _results.Split('\n'))
            {
                int tab = line.IndexOf('\t');
                if (tab <= 0 || !int.TryParse(line.Substring(0, tab), out int t) || !Enum.IsDefined(typeof(EndTitle), t)) continue;
                list.Add(((EndTitle)t, line.Substring(tab + 1)));
            }
            return list;
        }

        // Rules: the first bust to fall decides the winner; the titles are picked at once.
        private void CheckFallenBusts()
        {
            if (_clock.IsOver) return;
            var busts = BustController.All;
            for (int i = 0; i < busts.Count; i++)
            {
                if (!busts[i].HasFallen || !_clock.EndWithFallOf(busts[i].Team)) continue;
                _results = PickResults();
                Publish();
                return;
            }
        }

        private string PickResults()
        {
            var players = MatchStats.Snapshot();
            var stats = new List<PlayerMatchStats>(players.Count);
            var names = new Dictionary<string, string>();
            foreach (var (player, s) in players)
            {
                stats.Add(s);
                names[s.PlayerId] = PlayerNames.Of(player);
            }
            var sb = new System.Text.StringBuilder();
            foreach (AwardedTitle a in EndTitles.Pick(stats, _balance.match.endTitlesCount))
                sb.Append((int)a.Title).Append('\t').Append(names[a.PlayerId]).Append('\n');
            return sb.ToString();
        }

        // ---- Rematch (GDD section 3) ----

        /// <summary>
        /// Rules: same lobby, same teams, everything back to the start: clock, busts, pieces, loose objects,
        /// team purchases, rare items, players (health, home, starting stock) and the statistics.
        /// </summary>
        public void AuthorityRematch()
        {
            if (!Net.HasAuthority || !_clock.IsOver) return;
            _clock.Restart();
            _results = string.Empty;
            MatchStats.Clear();

            var pieces = new List<Structure>(Structure.Active);
            foreach (Structure piece in pieces) Net.Despawn(piece.gameObject);
            var items = new List<WorldItem>(WorldItem.Active);
            foreach (WorldItem item in items)
                if (!item.TryGetComponent(out FishNet.Object.NetworkObject nob) || !nob.IsSceneObject) Net.Despawn(item.gameObject);

            TeamEconomy teams = FindAnyObjectByType<TeamEconomy>();
            if (teams != null) teams.AuthorityReset();
            RarePedestal pedestal = FindAnyObjectByType<RarePedestal>();
            if (pedestal != null) pedestal.AuthorityReset();
            foreach (BustController bust in BustController.All)
            {
                bust.SetSuddenDeath(false);
                bust.ResetBust();
            }
            foreach (PlayerVitals player in FindObjectsByType<PlayerVitals>()) player.AuthorityResetForMatch();

            Publish();
            ShowChanges();
        }

        /// <summary>Test and debug (F9, host or offline): the next phase starts now.</summary>
        public void AuthoritySkipPhase()
        {
            if (!Net.HasAuthority) return;
            _clock.SkipToNextPhase();
            Publish();
            ShowChanges();
        }

        private void Publish()
        {
            _nextSync = Time.unscaledTime + syncEverySec;
            if (_net != null && _net.IsSpawned) _net.Publish(_clock.ElapsedSec, _clock.IsOver, _clock.Winner, _results);
        }

        /// <summary>Online clients: the host's clock and results.</summary>
        public void Follow(float elapsedSec, bool isOver, Team winner, string results)
        {
            if (Net.HasAuthority) return;
            // The host's time arrives a little late: never step back across a phase start (banner twice).
            // A big step back is a rematch.
            if (elapsedSec < _clock.ElapsedSec && _clock.ElapsedSec - elapsedSec < 2f) elapsedSec = _clock.ElapsedSec;
            _results = results ?? string.Empty;
            _clock.Follow(elapsedSec, isOver, winner);
            ShowChanges(announced: _followed);
            _followed = true;
        }

        // Phase, end and rematch events, once each, on every machine. Sudden death changes the busts' rules.
        private void ShowChanges(bool announced = true)
        {
            if (!_clock.IsOver && _shownOver)
            {
                _shownOver = false;
                Restarted?.Invoke();
            }
            MatchPhase phase = _clock.Phase;
            if (phase != _shownPhase)
            {
                _shownPhase = phase;
                foreach (BustController bust in BustController.All)
                {
                    if (Net.HasAuthority) bust.SetSuddenDeath(phase == MatchPhase.SuddenDeath);
                    if (phase == MatchPhase.SuddenDeath) bust.PlayCrumble();
                    else bust.ClearCrumble();
                }
                PhaseChanged?.Invoke(phase, announced);
            }
            if (_clock.IsOver && !_shownOver)
            {
                _shownOver = true;
                Ended?.Invoke(_clock.Winner);
            }
        }
    }
}
