using BustWars.Core.Settings;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BustWars.Game.Settings
{
    /// <summary>
    /// Applies the settings that live outside gameplay scripts: overall volume, fullscreen or windowed,
    /// graphics quality. Quality works on a runtime copy of the render pipeline asset, so the project's
    /// asset is never changed. One per scene (on the services object).
    /// </summary>
    public sealed class SettingsApplier : MonoBehaviour
    {
        [System.Serializable]
        private struct QualityPreset
        {
            public float renderScale;
            public float shadowDistance;
            public int msaa;
        }

        [Tooltip("Low, medium, high. Medium is the look the game was tuned with.")]
        [SerializeField] private QualityPreset[] presets =
        {
            new QualityPreset { renderScale = 0.75f, shadowDistance = 25f, msaa = 1 },
            new QualityPreset { renderScale = 1f, shadowDistance = 50f, msaa = 1 },
            new QualityPreset { renderScale = 1f, shadowDistance = 90f, msaa = 4 },
        };
        [SerializeField, Range(0.3f, 1f)] private float windowedScreenShare = 0.75f;

        [Tooltip("Frames per second never go above this, or above the screen's own rate if it is higher: no need to heat the PC.")]
        [SerializeField] private int maxFrameRate = 144;

        private RenderPipelineAsset _original;
        private UniversalRenderPipelineAsset _copy;
        private bool _ownsCopy;
        private bool? _appliedFullscreen;

        private void Awake()
        {
            Application.targetFrameRate = Mathf.Max(maxFrameRate, Mathf.CeilToInt((float)Screen.currentResolution.refreshRateRatio.value));
            _original = QualitySettings.renderPipeline;
            if (_original is UniversalRenderPipelineAsset urp)
            {
                _copy = Instantiate(urp);
                _copy.name = urp.name + " (settings)";
                QualitySettings.renderPipeline = _copy;
                _ownsCopy = true;
            }
            Apply();
        }

        private void OnEnable() => SettingsStore.Changed += Apply;

        private void OnDisable() => SettingsStore.Changed -= Apply;

        private void OnDestroy()
        {
            if (!_ownsCopy) return;
            if (QualitySettings.renderPipeline == _copy) QualitySettings.renderPipeline = _original;
            Destroy(_copy);
        }

        private void Apply()
        {
            GameSettings s = SettingsStore.Current;
            AudioListener.volume = s.volumeMaster;
            ApplyQuality(s.graphicsQuality);
            ApplyScreen(s.fullscreen);
        }

        private void ApplyQuality(int level)
        {
            if (_copy == null || presets.Length == 0) return;
            QualityPreset p = presets[Mathf.Clamp(level, 0, presets.Length - 1)];
            _copy.renderScale = p.renderScale;
            _copy.shadowDistance = p.shadowDistance;
            _copy.msaaSampleCount = p.msaa;
        }

        private void ApplyScreen(bool fullscreen)
        {
            if (Application.isEditor) return; // the Game view has its own size
            if (_appliedFullscreen == fullscreen) return; // another setting changed: leave the window as the player put it (Alt+Enter)
            _appliedFullscreen = fullscreen;
            bool isFull = Screen.fullScreenMode != FullScreenMode.Windowed;
            if (isFull == fullscreen) return;
            int w = Display.main.systemWidth, h = Display.main.systemHeight;
            if (fullscreen) Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(Mathf.RoundToInt(w * windowedScreenShare), Mathf.RoundToInt(h * windowedScreenShare),
                FullScreenMode.Windowed);
        }
    }
}
