namespace BustWars.Core.Match
{
    /// <summary>A moment worth finding again in the Steam game recording (GDD section 11.2), seen by the host.</summary>
    public enum MomentKind
    {
        BustFell,        // team: the bust that fell (end of match)
        SafetyNetSaved,  // team: the bust the net caught
        BustAlarm,       // team: the bust that went past the alarm angle
        VoidFall,        // actor: who pushed (may be nobody), target: who fell
        Swap,            // actor: thrower, target: the player hit
        MagnetGold       // actor: the magnet carrier who pulled gold
    }

    /// <summary>One Steam timeline marker: a text key, a built-in Steam icon and how much it matters.</summary>
    public readonly struct TimelineMarker
    {
        public readonly string TitleKey;
        public readonly string Icon;
        public readonly uint Priority; // 0..1000: higher shows first when the timeline is crowded
        public readonly bool Featured; // "mise en avant": Steam offers it as a clip first

        public TimelineMarker(string titleKey, string icon, uint priority, bool featured)
        {
            TitleKey = titleKey;
            Icon = icon;
            Priority = priority;
            Featured = featured;
        }
    }

    /// <summary>
    /// Which marker each machine adds for a moment (GDD section 11.2): bust moments for everyone, player
    /// moments only for the players involved ("sent into the void by the local player", "local player fell").
    /// </summary>
    public static class TimelineMarkers
    {
        public static bool TryFor(MomentKind kind, bool localIsActor, bool localIsTarget, Team team, out TimelineMarker marker)
        {
            switch (kind)
            {
                case MomentKind.BustFell:
                    marker = new TimelineMarker("marker.bustFell." + team, "steam_crown", 1000, true);
                    return true;
                case MomentKind.SafetyNetSaved:
                    marker = new TimelineMarker("marker.netSaved." + team, "steam_defend", 800, true);
                    return true;
                case MomentKind.BustAlarm:
                    marker = new TimelineMarker("marker.alarm." + team, "steam_caution", 300, false);
                    return true;
                case MomentKind.VoidFall when localIsActor:
                    marker = new TimelineMarker("marker.sentToVoid", "steam_attack", 400, false);
                    return true;
                case MomentKind.VoidFall when localIsTarget:
                    marker = new TimelineMarker("marker.fellIntoVoid", "steam_death", 200, false);
                    return true;
                case MomentKind.Swap when localIsActor || localIsTarget:
                    marker = new TimelineMarker("marker.swap", "steam_transfer", 300, false);
                    return true;
                case MomentKind.MagnetGold when localIsActor:
                    marker = new TimelineMarker("marker.magnetGold", "steam_gem", 300, false);
                    return true;
                default:
                    marker = default;
                    return false;
            }
        }

        /// <summary>Alarm angle: the "terrified" mood, when Bustus screams (GDD section 11.1).</summary>
        public static float AlarmAngleDeg(Config.BustConfig cfg) =>
            cfg.moodThresholdsDeg != null && cfg.moodThresholdsDeg.Length >= 3 ? cfg.moodThresholdsDeg[2] : 30f;
    }
}
