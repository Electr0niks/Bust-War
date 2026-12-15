using BustWars.Core.Match;
using UnityEngine;

namespace BustWars.Game.Match
{
    /// <summary>
    /// M5: the sky follows the phases (GDD section 11, no effect on the game): clear in the first part, an
    /// orange sunset in the tension, a dark storm with lightning in the sudden death.
    /// </summary>
    public sealed class PhaseAmbience : MonoBehaviour
    {
        [SerializeField] private Light sun;
        [SerializeField] private float blendSec = 6f;
        [SerializeField] private Color tensionSun = new Color(1f, 0.62f, 0.35f);
        [SerializeField] private float tensionIntensity = 0.85f;
        [SerializeField] private Color stormSun = new Color(0.55f, 0.6f, 0.75f);
        [SerializeField] private float stormIntensity = 0.45f;
        [SerializeField] private Vector2 lightningEverySec = new Vector2(4f, 9f);

        private Color _startColor, _sky, _equator, _ground;
        private float _startIntensity;
        private float _blend;      // 0 clear .. 1 tension .. 2 storm
        private float _nextFlash;
        private float _flash;

        private void Awake()
        {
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
                _flash = 1f;
            }
            _flash = Mathf.Max(0f, _flash - Time.deltaTime * 5f);

            sun.color = Color.Lerp(color, Color.white, _flash);
            sun.intensity = intensity + _flash * 1.5f;
            float dim = Mathf.Lerp(1f, 0.6f, Mathf.Clamp01(_blend - 1f));
            Color flash = Color.white * (_flash * 0.3f);
            RenderSettings.ambientSkyColor = _sky * dim + flash;
            RenderSettings.ambientEquatorColor = _equator * dim + flash;
            RenderSettings.ambientGroundColor = _ground * dim;
        }

        private void OnDestroy()
        {
            if (sun == null) return;
            sun.color = _startColor;
            sun.intensity = _startIntensity;
            RenderSettings.ambientSkyColor = _sky;
            RenderSettings.ambientEquatorColor = _equator;
            RenderSettings.ambientGroundColor = _ground;
        }
    }
}
