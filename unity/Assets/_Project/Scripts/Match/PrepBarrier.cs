using BustWars.Core.Match;
using UnityEngine;

namespace BustWars.Game.Match
{
    /// <summary>
    /// M5: the ring around the central island during the preparation (docs/MAP.md). It blocks players and
    /// objects on every machine, then dissolves when the preparation ends (docs/AUDIO_VFX.md).
    /// </summary>
    public sealed class PrepBarrier : MonoBehaviour
    {
        [SerializeField] private float dissolveSec = 1.2f;
        [Tooltip("How much the glass shimmers while it stands.")]
        [SerializeField] private float shimmer = 0.08f;

        private Collider[] _colliders;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _block;
        private Color _baseColor;
        private float _fade = 1f;   // 1 standing, 0 gone
        private bool _up = true;

        private void Awake()
        {
            _colliders = GetComponentsInChildren<Collider>();
            _renderers = GetComponentsInChildren<Renderer>();
            _block = new MaterialPropertyBlock();
            _baseColor = _renderers.Length > 0 && _renderers[0].sharedMaterial != null
                ? _renderers[0].sharedMaterial.color
                : new Color(0.75f, 0.92f, 1f, 0.3f);
        }

        private void Update()
        {
            bool up = MatchDirector.Current != null && MatchDirector.PhaseNow == MatchPhase.Preparation;
            if (up != _up)
            {
                _up = up;
                foreach (Collider c in _colliders) c.enabled = up; // gone at once: only the look fades
                if (up) SetVisible(true);
            }
            float target = up ? 1f : 0f;
            if (Mathf.Approximately(_fade, target) && !up) return;
            _fade = Mathf.MoveTowards(_fade, target, Time.deltaTime / Mathf.Max(0.01f, dissolveSec));
            float wave = up ? 1f + shimmer * Mathf.Sin(Time.time * 2f) : 1f;
            Color c2 = _baseColor;
            c2.a = _baseColor.a * _fade * wave;
            _block.SetColor("_BaseColor", c2);
            foreach (Renderer r in _renderers) r.SetPropertyBlock(_block);
            if (_fade <= 0f) SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            foreach (Renderer r in _renderers) r.enabled = visible;
        }
    }
}
