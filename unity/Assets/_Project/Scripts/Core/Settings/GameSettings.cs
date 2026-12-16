using System;

namespace BustWars.Core.Settings
{
    /// <summary>
    /// The player's own settings (docs/UI.md, "Réglages"): saved on this PC, never sent to others and not
    /// balance values. Fields are public for Unity's JsonUtility; call Sanitize after loading.
    /// </summary>
    [Serializable]
    public sealed class GameSettings
    {
        public const float MinSensitivity = 0.1f;
        public const float MaxSensitivity = 10f;
        public const float MinFov = 60f;   // vertical degrees
        public const float MaxFov = 100f;
        public const int QualityLevels = 3; // low, medium, high

        /// <summary>Languages offered; "" means automatic (the system's language).</summary>
        public static readonly string[] Languages = { "", "fr", "en" };

        public float sensitivity = 2f;
        public bool invertY;
        public float fov = 90f;
        public bool reduceCameraEffects;
        /// <summary>Photosensitivity: no lightning, no blinking, softer hurt effect.</summary>
        public bool reduceFlashes;
        public float volumeMaster = 1f;
        public float volumeSfx = 1f;
        public float volumeMusic = 1f;
        public float volumeBustus = 1f;
        public int graphicsQuality = 1; // medium: the look the game was tuned with
        public bool fullscreen = true;
        public string language = "";
        /// <summary>Key remapping, as written by PlayerControls (empty: default keys).</summary>
        public string bindings = "";

        /// <summary>Brings every value back into its range (hand-edited or older save files).</summary>
        public void Sanitize()
        {
            sensitivity = Clamp(sensitivity, MinSensitivity, MaxSensitivity, 2f);
            fov = Clamp(fov, MinFov, MaxFov, 90f);
            volumeMaster = Clamp(volumeMaster, 0f, 1f, 1f);
            volumeSfx = Clamp(volumeSfx, 0f, 1f, 1f);
            volumeMusic = Clamp(volumeMusic, 0f, 1f, 1f);
            volumeBustus = Clamp(volumeBustus, 0f, 1f, 1f);
            graphicsQuality = System.Math.Max(0, System.Math.Min(QualityLevels - 1, graphicsQuality));
            if (Array.IndexOf(Languages, language) < 0) language = "";
            if (bindings == null) bindings = "";
        }

        /// <summary>The language after this one in the list (the settings button cycles through them).</summary>
        public static string NextLanguage(string current)
        {
            int i = System.Math.Max(0, Array.IndexOf(Languages, current)); // unknown counts as automatic
            return Languages[(i + 1) % Languages.Length];
        }

        /// <summary>Camera comfort multiplier for head bob, tilt, FOV kick and screen shake (GDD: can be reduced).</summary>
        public float CameraEffects => reduceCameraEffects ? 0f : 1f;

        private static float Clamp(float value, float min, float max, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : System.Math.Max(min, System.Math.Min(max, value));
    }
}
