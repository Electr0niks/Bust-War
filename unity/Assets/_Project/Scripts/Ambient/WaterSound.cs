using BustWars.Game.Audio;
using UnityEngine;

namespace BustWars.Game.Ambient
{
    /// <summary>The quiet trickle of a fountain, heard from close by.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class WaterSound : MonoBehaviour
    {
        [SerializeField] private float volume = 0.14f;

        private AudioSource _source;
        private AudioClip _clip;

        private void Start()
        {
            _source = GetComponent<AudioSource>();
            _source.clip = _clip = ProceduralSfx.WaterLoop(2.5f, 0.8f);
            _source.loop = true;
            _source.volume = 0f;
            _source.Play();
        }

        private void Update() => _source.volume = volume * AudioLevels.Effects;

        private void OnDestroy()
        {
            if (_clip != null) Destroy(_clip);
        }
    }
}
