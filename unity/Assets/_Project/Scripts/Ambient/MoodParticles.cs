using BustWars.Game.Match;
using UnityEngine;

namespace BustWars.Game.Ambient
{
    /// <summary>Particles that follow the sky: leaves in the wind, fireflies at sunset. Can stay around the camera.</summary>
    public sealed class MoodParticles : MonoBehaviour
    {
        [SerializeField] private ParticleSystem[] systems = new ParticleSystem[0];
        [Tooltip("Particles per second in the clear sky, at sunset and in the storm.")]
        [SerializeField] private Vector3 ratePerSec = Vector3.one;
        [Tooltip("How fast they go in the storm, compared to a clear day.")]
        [SerializeField] private float stormSpeed = 1f;
        [SerializeField] private bool aroundCamera;
        [SerializeField] private Vector3 cameraOffset;

        private void Update()
        {
            float mood = PhaseAmbience.MoodNow;
            float rate = mood <= 1f ? Mathf.Lerp(ratePerSec.x, ratePerSec.y, mood) : Mathf.Lerp(ratePerSec.y, ratePerSec.z, mood - 1f);
            Transform view = aroundCamera ? Viewpoint.Current : null;
            if (view != null) transform.position = view.position + cameraOffset;
            foreach (ParticleSystem system in systems)
            {
                ParticleSystem.EmissionModule emission = system.emission;
                emission.rateOverTime = rate;
                ParticleSystem.MainModule main = system.main;
                main.simulationSpeed = Mathf.Lerp(1f, stormSpeed, mood - 1f);
            }
        }
    }
}
