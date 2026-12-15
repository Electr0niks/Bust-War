using BustWars.Core.Match;
using BustWars.Game.Match;
using BustWars.Game.UI;
using Steamworks;
using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>
    /// M6: marks the funny moments in Steam's game recording (GDD section 11.2, Steamworks Timeline API) so
    /// players find them in one click. Also tells Steam where the player is (menu, lobby, playing) and makes
    /// each match a "game phase". Without Steam it does nothing. One per scene (services).
    /// </summary>
    public sealed class SteamTimelineMarkers : MonoBehaviour
    {
        private enum Mode { None, Menus, Staging, Playing }

        private Mode _mode;
        private bool _inPhase;

        /// <summary>Markers added since the start (for tests; Steam keeps the real ones).</summary>
        public int MarkersAdded { get; private set; }

        private void OnEnable() => MatchMoments.Happened += OnMoment;

        private void OnDisable()
        {
            MatchMoments.Happened -= OnMoment;
            if (_inPhase && SteamSession.Ready) SteamTimeline.EndGamePhase();
            _inPhase = false;
        }

        private void OnMoment(MomentKind kind, bool localIsActor, bool localIsTarget, Team team)
        {
            if (!TimelineMarkers.TryFor(kind, localIsActor, localIsTarget, team, out TimelineMarker m)) return;
            MarkersAdded++;
            if (!SteamSession.Ready) return;
            SteamTimeline.AddInstantaneousTimelineEvent(Localizer.Get(m.TitleKey), string.Empty, m.Icon, m.Priority, 0f,
                m.Featured ? ETimelineEventClipPriority.k_ETimelineEventClipPriority_Featured
                    : ETimelineEventClipPriority.k_ETimelineEventClipPriority_Standard);
        }

        private void Update()
        {
            if (!SteamSession.Ready) return;
            MatchDirector director = MatchDirector.Current;
            bool online = Net.IsOnline && director != null;
            bool playing = online && !director.InLobby && !director.Clock.IsOver;
            SetMode(!online ? Mode.Menus : director.InLobby ? Mode.Staging : Mode.Playing);

            // One phase per match (training included): Steam groups its recording and markers under it.
            if (playing && !_inPhase)
            {
                _inPhase = true;
                SteamTimeline.StartGamePhase();
                string format = director.IsTrainingMode ? Localizer.Get("menu.training")
                    : Localizer.Table != null ? Localizer.Table.Format("lobby.formatOption", director.TeamSize) : string.Empty;
                SteamTimeline.SetGamePhaseAttribute(Localizer.Get("marker.format"), format, 100);
            }
            else if (!playing && _inPhase)
            {
                _inPhase = false;
                SteamTimeline.EndGamePhase();
            }
        }

        private void SetMode(Mode mode)
        {
            if (mode == _mode) return;
            _mode = mode;
            SteamTimeline.SetTimelineGameMode(mode == Mode.Playing ? ETimelineGameMode.k_ETimelineGameMode_Playing
                : mode == Mode.Staging ? ETimelineGameMode.k_ETimelineGameMode_Staging
                : ETimelineGameMode.k_ETimelineGameMode_Menus);
        }
    }
}
