using BustWars.Game.Settings;

namespace BustWars.Game.Audio
{
    /// <summary>
    /// The player's separate volumes (docs/UI.md), multiplied into each source by the script that owns it.
    /// The overall volume is applied once, on the listener (SettingsApplier).
    /// </summary>
    public static class AudioLevels
    {
        public static float Effects => SettingsStore.Current.volumeSfx;
        public static float Music => SettingsStore.Current.volumeMusic;
        public static float Bustus => SettingsStore.Current.volumeBustus;

        /// <summary>The volume that rules this sound: Bustus's voice has its own.</summary>
        public static float Of(Sfx sfx) => sfx >= Sfx.BustHmpf && sfx <= Sfx.BustSnicker ? Bustus : Effects;
    }
}
