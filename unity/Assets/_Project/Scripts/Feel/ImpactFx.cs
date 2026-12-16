using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Feel
{
    public enum Fx
    {
        Dust,    // landing, impacts on the ground, bust fall
        Chips,   // crate / brick / marble chips
        Flash,   // bare hand hit
    }

    /// <summary>
    /// Placeholder hit effects (docs/AUDIO_VFX.md) emitted from three shared particle systems:
    /// no object is created per effect. One per scene.
    /// </summary>
    [NoAutoStaticsCleanup] // Instance is reset by ResetStatics below.
    public sealed class ImpactFx : MonoBehaviour
    {
        private ParticleSystem[] _systems;

        public static ImpactFx Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        public static void Emit(Fx fx, Vector3 position, int count, Color color)
        {
            if (Instance == null) return;
            if (fx == Fx.Flash && Settings.SettingsStore.Current.reduceFlashes) return; // the chips, dust and sounds stay
            var p = new ParticleSystem.EmitParams { position = position, startColor = color, applyShapeToPosition = true };
            Instance._systems[(int)fx].Emit(p, count);
        }

        private void Awake()
        {
            Instance = this;
            _systems = new[]
            {
                Create("Dust", 0.5f, 1.2f, 0.3f, 0.8f, -0.05f, 0.4f),
                Create("Chips", 0.4f, 0.8f, 0.06f, 0.15f, 1.5f, 4f),
                Create("Flash", 0.08f, 0.12f, 0.5f, 0.9f, 0f, 0.2f),
            };
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private ParticleSystem Create(string name, float minLife, float maxLife, float minSize, float maxSize, float gravity, float speed)
        {
            var go = new GameObject($"Fx_{name}");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 400;
            main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            if (pipeline != null) renderer.sharedMaterial = pipeline.defaultParticleMaterial;
            main.loop = true;
            ps.Play(); // keeps simulating emitted particles; emission is off, so it spawns nothing by itself
            return ps;
        }
    }
}
