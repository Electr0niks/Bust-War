using System;
using BustWars.Core.Config;
using BustWars.Core.Match;
using BustWars.Game.Bust;
using BustWars.Game.Config;
using BustWars.Game.Network;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Match
{
    /// <summary>
    /// M5 step 1: the match clock and its phases (GDD section 3). Where the rules run (offline or host) it
    /// counts the time and ends the match when a bust falls; online clients follow the host. Scenes without
    /// a director (test scenes) behave like the middle of a match: no limits.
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
            if (Net.HasAuthority)
            {
                _clock.Tick(Time.deltaTime);
                CheckFallenBusts();
                if (Time.unscaledTime >= _nextSync) Publish();
            }
            else
            {
                _clock.Tick(Time.deltaTime); // count between the host's updates
            }
            ShowChanges();
        }

        // Rules: the first bust to fall decides the winner.
        private void CheckFallenBusts()
        {
            if (_clock.IsOver) return;
            var busts = BustController.All;
            for (int i = 0; i < busts.Count; i++)
            {
                if (!busts[i].HasFallen || !_clock.EndWithFallOf(busts[i].Team)) continue;
                Publish();
                return;
            }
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
            if (_net != null && _net.IsSpawned) _net.Publish(_clock.ElapsedSec, _clock.IsOver, _clock.Winner);
        }

        /// <summary>Online clients: the host's clock.</summary>
        public void Follow(float elapsedSec, bool isOver, Team winner)
        {
            if (Net.HasAuthority) return;
            // The host's time arrives a little late: never step back across a phase start (banner twice).
            if (elapsedSec < _clock.ElapsedSec && _clock.ElapsedSec - elapsedSec < 2f) elapsedSec = _clock.ElapsedSec;
            _clock.Follow(elapsedSec, isOver, winner);
            ShowChanges(announced: _followed);
            _followed = true;
        }

        // Phase and end events, once each, on every machine. Sudden death changes the busts' rules.
        private void ShowChanges(bool announced = true)
        {
            MatchPhase phase = _clock.Phase;
            if (phase != _shownPhase)
            {
                _shownPhase = phase;
                foreach (BustController bust in BustController.All)
                {
                    if (Net.HasAuthority) bust.SetSuddenDeath(phase == MatchPhase.SuddenDeath);
                    if (phase == MatchPhase.SuddenDeath) bust.PlayCrumble();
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
