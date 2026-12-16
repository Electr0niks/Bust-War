using BustWars.Core.Match;
using BustWars.Game.Settings;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Match
{
    /// <summary>
    /// M5: the sky follows the phases (GDD section 11, no effect on the game): clear in the first part, an
    /// orange sunset in the tension, a dark storm with lightning in the sudden death. M6: the gradient sky and the
    /// fog follow too.
    /// </summary>
    [NoAutoStaticsCleanup] // Current is reset by ResetStatics below.
    public sealed class PhaseAmbience : MonoBehaviour
    {
        public static PhaseAmbience Current { get; private set; }

        /// <summary>What the sky shows now: 0 clear .. 1 sunset .. 2 storm.</summary>
        public static float MoodNow => Current != null ? Current._blend : 0f;

        /// <summary>Lightning strikes (raised too for players who turned the flash off).</summary>
        public event System.Action Struck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        [SerializeField] private Light sun;
        [SerializeField] private float blendSec = 6f;
        [SerializeField] private Color tensionSun = new Color(1f, 0.62f, 0.35f);
        [SerializeField] private float tensionIntensity = 1.5f;
        [SerializeField] private Color stormSun = new Color(0.55f, 0.6f, 0.75f);
        [SerializeField] private float stormIntensity = 1.15f;
        [SerializeField] private Vector2 lightningEverySec = new Vector2(4f, 9f);
        [Header("Sky (M6): zenith, horizon, void below; the fog takes the horizon color")]
        [SerializeField] private Color[] clearSky = { new Color(0.12f, 0.36f, 0.8f), new Color(0.6f, 0.8f, 0.95f), new Color(0.3f, 0.52f, 0.82f) };
        [SerializeField] private Color[] tensionSky = { new Color(0.22f, 0.25f, 0.55f), new Color(0.95f, 0.58f, 0.45f), new Color(0.98f, 0.76f, 0.5f) };
        [SerializeField] private Color[] stormSky = { new Color(0.1f, 0.11f, 0.17f), new Color(0.3f, 0.32f, 0.4f), new Color(0.17f, 0.19f, 0.27f) };
        [SerializeField] private float stormFogEndM = 170f;

        private Color _startColor, _sky, _equator, _ground;
        private float _startIntensity;
        private float _blend;      // 0 clear .. 1 tension .. 2 storm
        private float _nextFlash;
        private float _flash;
        private Material _skyOriginal, _sky3;
        private Color _fogColor;
        private float _fogEnd;
        private static readonly int[] SkyIds = { Shader.PropertyToID("_TopColor"), Shader.PropertyToID("_HorizonColor"), Shader.PropertyToID("_BottomColor") };

        private void Awake()
        {
            Current = this;
            if (sun == null) sun = RenderSettings.sun;
            if (sun == null)
                foreach (Light l in FindObjectsByType<Light>())
                    if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null) { enabled = false; return; }
            _startColor = sun.color;
            _startIntensity = sun.intensity;
            _sky = RenderSettings.ambientSkyColor;
            _equator = RenderSettings.ambientEquatorColor;
            _ground = RenderSettings.ambientGroundColor;
            _fogColor = RenderSettings.fogColor;
            _fogEnd = RenderSettings.fogEndDistance;
            _skyOriginal = RenderSettings.skybox;
            // A copy, so the sky asset itself never changes while playing in the editor.
            if (_skyOriginal != null && _skyOriginal.HasProperty(SkyIds[0])) RenderSettings.skybox = _sky3 = Instantiate(_skyOriginal);
        }

        private void Update()
        {
            MatchPhase phase = MatchDirector.PhaseNow;
            float target = phase == MatchPhase.SuddenDeath ? 2f : phase == MatchPhase.Tension ? 1f : 0f;
            _blend = Mathf.MoveTowards(_blend, target, Time.deltaTime / Mathf.Max(0.01f, blendSec));

            Color color = _blend <= 1f ? Color.Lerp(_startColor, tensionSun, _blend) : Color.Lerp(tensionSun, stormSun, _blend - 1f);
            float intensity = _blend <= 1f ? Mathf.Lerp(_startIntensity, tensionIntensity, _blend) : Mathf.Lerp(tensionIntensity, stormIntensity, _blend - 1f);

            // Lightning: a short bright flash now and then once the storm is in.
            if (_blend > 1.9f && Time.time >= _nextFlash)
            {
                _nextFlash = Time.time + Random.Range(lightningEverySec.x, lightningEverySec.y);
                _flash = SettingsStore.Current.reduceFlashes ? 0f : 1f;
                Struck?.Invoke();
            }
            _flash = Mathf.Max(0f, _flash - Time.deltaTime * 5f);

            sun.color = Color.Lerp(color, Color.white, _flash);
            sun.intensity = intensity + _flash * 1.5f;
            float dim = Mathf.Lerp(1f, 0.6f, Mathf.Clamp01(_blend - 1f));
            Color flash = Color.white * (_flash * 0.3f);
            RenderSettings.ambientSkyColor = _sky * dim + flash;
            RenderSettings.ambientEquatorColor = _equator * dim + flash;
            RenderSettings.ambientGroundColor = _ground * dim;
            ApplySky(flash);
        }

        private void ApplySky(Color flash)
        {
            Color Pick(int i) => _blend <= 1f ? Color.Lerp(clearSky[i], tensionSky[i], _blend) : Color.Lerp(tensionSky[i], stormSky[i], _blend - 1f);
            if (_sky3 != null)
                for (int i = 0; i < 3; i++) _sky3.SetColor(SkyIds[i], Pick(i) + flash * 0.6f);
            RenderSettings.fogColor = Pick(1);
            RenderSettings.fogEndDistance = Mathf.Lerp(_fogEnd, stormFogEndM, Mathf.Clamp01(_blend - 1f));
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
            if (sun == null) return;
            sun.color = _startColor;
            sun.intensity = _startIntensity;
            RenderSettings.ambientSkyColor = _sky;
            RenderSettings.ambientEquatorColor = _equator;
            RenderSettings.ambientGroundColor = _ground;
            RenderSettings.fogColor = _fogColor;
            RenderSettings.fogEndDistance = _fogEnd;
            if (_sky3 != null) { RenderSettings.skybox = _skyOriginal; Destroy(_sky3); }
        }
    }
}
