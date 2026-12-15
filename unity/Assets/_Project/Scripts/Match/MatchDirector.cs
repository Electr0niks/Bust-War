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
using BustWars.Game.Player;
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
        private bool _inLobby; // offline (tests, solo) there is no lobby
        private bool _training;
        private readonly Dictionary<BustController, float> _standUpAt = new Dictionary<BustController, float>();
        private int _teamSize;
        private readonly System.Random _random = new System.Random();

        public static MatchDirector Current { get; private set; }

        /// <summary>Set by the menu before hosting: the session opens in "Entraînement" mode.</summary>
        public static bool TrainingRequested { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            TrainingRequested = false;
        }

        /// <summary>"Entraînement" (GDD section 13, M5): no clock, no opponent, a free shop, busts stand back up.</summary>
        public static bool IsTraining => Current != null && Current._training;

        public bool IsTrainingMode => _training;

        /// <summary>The phase now (the middle of a match when there is no director).</summary>
        public static MatchPhase PhaseNow => Current != null && Current._clock != null ? Current._clock.Phase : MatchPhase.Midgame;

        public static bool IsPreparation => PhaseNow == MatchPhase.Preparation;

        public MatchClock Clock => _clock;

        /// <summary>Players choose their teams; the match has not started (docs/UI.md, lobby).</summary>
        public bool InLobby => _inLobby;

        /// <summary>Players per team at most: 1 (1v1), 2 (2v2) or 3 (3v3), chosen by the host.</summary>
        public int TeamSize => _teamSize;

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
            _teamSize = LobbyRules.ClampTeamSize(_balance, _balance.match.defaultTeamSize);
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
            if (!_inLobby && !_training) _clock.Tick(Time.deltaTime); // clients count between the host's updates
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
            if (_training) { StandFallenBustsUp(); return; }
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

        // Training: a fallen bust stands back up on its pedestal after a short while.
        private void StandFallenBustsUp()
        {
            foreach (BustController bust in BustController.All)
            {
                if (!bust.HasFallen) { _standUpAt.Remove(bust); continue; }
                if (!_standUpAt.TryGetValue(bust, out float at))
                {
                    _standUpAt[bust] = Time.time + _balance.match.trainingBustResetSec;
                    continue;
                }
                if (Time.time < at) continue;
                _standUpAt.Remove(bust);
                bust.ResetBust();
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
        public void AuthorityRematch(bool shuffleTeams = false)
        {
            if (!Net.HasAuthority || !_clock.IsOver || _training) return;
            // More players than the format allows (late joiners): the lobby sorts the teams out instead.
            if (shuffleTeams && Players().Count > 2 * _teamSize) { AuthorityBackToLobby(); return; }
            if (shuffleTeams) ShuffleTeams();
            StartOver();
        }

        /// <summary>Rules: "Retour au lobby": the world is reset and players choose their teams again.</summary>
        public void AuthorityBackToLobby()
        {
            if (!Net.HasAuthority || !_clock.IsOver || _training) return;
            _inLobby = true;
            foreach (NetworkPlayer p in Players()) p.AuthoritySetReady(p.IsHostPlayer());
            StartOver();
        }

        /// <summary>Every machine, when the connection stops: the next session starts clean (no scene reload).</summary>
        public void ResetForNewSession()
        {
            _training = false;
            _inLobby = false;
            _results = string.Empty;
            _standUpAt.Clear();
            _followed = false;
            _clock.Restart();
            MatchStats.Clear();
            ShowChanges(announced: false);
        }

        /// <summary>Host: an online session opens on the lobby.</summary>
        public void AuthorityOpenLobby()
        {
            if (!Net.HasAuthority) return;
            if (TrainingRequested) { StartTraining(); return; }
            _inLobby = true;
            _clock.Restart();
            Publish();
        }

        // Training: straight into the middle of a match (barrier down, generators on) with the clock stopped.
        private void StartTraining()
        {
            _training = true;
            _inLobby = false;
            _clock.Follow(_clock.StartOf(MatchPhase.Midgame), false, Team.Blue);
            Publish();
            ShowChanges(announced: false);
        }

        /// <summary>Rules: the host launches the match from the lobby.</summary>
        public void AuthorityLaunch()
        {
            if (!Net.HasAuthority || !_inLobby || LaunchStatus() != LaunchCheck.Ok) return;
            _inLobby = false;
            StartOver();
        }

        // Everything back to the start of a match (clock, world, players, statistics).
        private void StartOver()
        {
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

        // ---- Lobby (docs/UI.md) ----

        /// <summary>Every connected player, host first.</summary>
        public static List<NetworkPlayer> Players()
        {
            var list = new List<NetworkPlayer>(FindObjectsByType<NetworkPlayer>());
            list.RemoveAll(p => !p.IsSpawned);
            list.Sort((a, b) => a.OwnerId.CompareTo(b.OwnerId));
            return list;
        }

        private static Team TeamOf(NetworkPlayer p) => p.GetComponent<PlayerMotor>().Team;

        private static int Count(Team team, NetworkPlayer except = null)
        {
            int n = 0;
            foreach (NetworkPlayer p in Players())
                if (p != except && TeamOf(p) == team) n++;
            return n;
        }

        /// <summary>What stops the host from launching, for the lobby screen (every machine).</summary>
        public LaunchCheck LaunchStatus()
        {
            bool ready = true;
            int blue = 0, orange = 0;
            foreach (NetworkPlayer p in Players())
            {
                if (!p.Ready) ready = false;
                if (TeamOf(p) == Team.Blue) blue++; else orange++;
            }
            return LobbyRules.CanLaunch(blue, orange, _teamSize, ready);
        }

        public bool IsTrainingOrLobby => _training || _inLobby;

        /// <summary>Host: a newcomer joins the smaller team, at a free spawn point of its base.</summary>
        public void AuthorityAdmit(NetworkPlayer player)
        {
            if (!Net.HasAuthority) return;
            // Training has no opponent: everyone shares the blue base.
            Team team = _training || TrainingRequested ? Team.Blue : LobbyRules.AutoTeam(Count(Team.Blue, player), Count(Team.Orange, player));
            Place(player, team);
            player.AuthoritySetReady(player.IsHostPlayer()); // the host launches: always ready
        }

        /// <summary>Host: a player asked for the other team (lobby only, if it has room).</summary>
        public void AuthoritySwitchTeam(NetworkPlayer player)
        {
            if (!Net.HasAuthority || !_inLobby || _training) return;
            Team other = TeamOf(player) == Team.Blue ? Team.Orange : Team.Blue;
            if (!LobbyRules.CanSwitchTo(Count(other), _teamSize)) return;
            Place(player, other);
            player.AuthoritySetReady(player.IsHostPlayer()); // the host launches: always ready
        }

        /// <summary>Host: the format (1v1, 2v2, 3v3).</summary>
        public void AuthoritySetTeamSize(int teamSize)
        {
            if (!Net.HasAuthority || !_inLobby) return;
            _teamSize = LobbyRules.ClampTeamSize(_balance, teamSize);
            Publish();
        }

        // The first spawn point of that base not taken by a teammate.
        private static void Place(NetworkPlayer player, Team team)
        {
            SpawnPoint[] spawns = SpawnPoint.Sorted();
            var taken = new HashSet<int>();
            foreach (NetworkPlayer p in Players())
                if (p != player && TeamOf(p) == team) taken.Add(p.HomeIndex);
            int chosen = -1;
            for (int i = 0; i < spawns.Length; i++)
            {
                if (spawns[i].Team != team) continue;
                if (chosen < 0) chosen = i; // all taken: share the first one
                if (!taken.Contains(i)) { chosen = i; break; }
            }
            player.AuthoritySetHome(chosen, teleport: true);
        }

        private void ShuffleTeams()
        {
            List<NetworkPlayer> players = Players();
            Team[] teams = LobbyRules.Shuffle(players.Count, _random);
            SpawnPoint[] spawns = SpawnPoint.Sorted();
            int nextBlue = 0, nextOrange = 0;
            for (int k = 0; k < players.Count; k++)
            {
                ref int next = ref teams[k] == Team.Blue ? ref nextBlue : ref nextOrange;
                int seen = 0, chosen = -1;
                for (int i = 0; i < spawns.Length; i++)
                {
                    if (spawns[i].Team != teams[k]) continue;
                    if (chosen < 0) chosen = i;
                    if (seen++ == next) { chosen = i; break; }
                }
                next++;
                players[k].AuthoritySetHome(chosen, teleport: false); // StartOver sends everyone home
            }
        }

        /// <summary>Test and debug (F9, host or offline): the next phase starts now.</summary>
        public void AuthoritySkipPhase()
        {
            if (!Net.HasAuthority || _inLobby || _training) return;
            _clock.SkipToNextPhase();
            Publish();
            ShowChanges();
        }

        private void Publish()
        {
            _nextSync = Time.unscaledTime + syncEverySec;
            if (_net != null && _net.IsSpawned) _net.Publish(_clock.ElapsedSec, _clock.IsOver, _clock.Winner, _results, _inLobby, _teamSize, _training);
        }

        /// <summary>Online clients: the host's clock and results.</summary>
        public void Follow(float elapsedSec, bool isOver, Team winner, string results, bool inLobby, int teamSize, bool training)
        {
            if (Net.HasAuthority) return;
            _inLobby = inLobby;
            _training = training;
            _teamSize = teamSize;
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
