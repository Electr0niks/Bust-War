using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Feel
{
    public enum Fx
    {
        Dust,    // landing, impacts on the ground, bust fall: rolling puffs of smoke, or a light haze when faint
        Chips,   // crate / brick / marble chips
        Flash,   // a hit that lands: a star, as in comics
        Sparks,  // bright streaks leaving a hit
        Ring,    // shock wave on the ground
    }

    /// <summary>
    /// Hit effects (docs/AUDIO_VFX.md) emitted from a few shared particle systems: no object is created per
    /// effect. One per scene.
    /// </summary>
    [NoAutoStaticsCleanup] // Instance is reset by ResetStatics below.
    public sealed class ImpactFx : MonoBehaviour
    {
        [SerializeField] private Material solid;
        [SerializeField] private Material flat;
        [SerializeField] private Mesh chip;
        [SerializeField] private Mesh puff;
        [SerializeField] private Mesh star;
        [SerializeField] private Mesh ring;
        [Tooltip("Dust fainter than this is a light haze instead of solid puffs.")]
        [SerializeField, Range(0f, 1f)] private float hazeBelowAlpha = 0.5f;

        private sealed class Effect
        {
            public ParticleSystem System;
            public float MinSize, MaxSize;
        }

        private Effect[] _effects;
        private Effect _haze;

        public static ImpactFx Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        public static void Emit(Fx fx, Vector3 position, int count, Color color, float size = 1f)
        {
            if (Instance == null) return;
            if (fx == Fx.Flash && Settings.SettingsStore.Current.reduceFlashes) return; // the chips, dust and sounds stay
            bool faint = fx == Fx.Dust && color.a < Instance.hazeBelowAlpha;
            Effect effect = faint ? Instance._haze : Instance._effects[(int)fx];
            if (!faint) color.a = 1f;
            var p = new ParticleSystem.EmitParams { position = position, startColor = color, applyShapeToPosition = true };
            for (int i = 0; i < count; i++)
            {
                p.startSize = Random.Range(effect.MinSize, effect.MaxSize) * size;
                effect.System.Emit(p, 1);
            }
        }

        /// <summary>A blow that lands: the star and its sparks. Strength 1 is a punch, 2 a mallet.</summary>
        public static void Blow(Vector3 point, Color color, float strength)
        {
            Emit(Fx.Flash, point, 1, color, 0.7f + 0.4f * strength);
            Emit(Fx.Flash, point, 1, Color.Lerp(color, Color.white, 0.85f), 0.4f + 0.2f * strength); // white-hot middle
            Emit(Fx.Sparks, point, Mathf.RoundToInt(5 * strength), color, 0.8f + 0.2f * strength);
        }

        private void Awake()
        {
            Instance = this;
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            Material soft = pipeline != null ? pipeline.defaultParticleMaterial : null;
            _haze = Create("Haze", soft, null, 0.5f, 1.2f, 0.3f, 0.8f, -0.05f, 0.4f, 0.15f);
            _effects = new[]
            {
                Create("Dust", solid, puff, 0.35f, 0.75f, 0.16f, 0.42f, -0.06f, 1.5f, 0.2f),
                Create("Chips", solid, chip, 0.4f, 0.8f, 0.06f, 0.16f, 1.6f, 4.5f, 0.12f),
                Create("Flash", flat, star, 0.12f, 0.15f, 0.65f, 0.9f, 0f, 0f, 0f),
                Create("Sparks", flat, null, 0.12f, 0.28f, 0.035f, 0.06f, 0.8f, 8f, 0.05f),
                Create("Ring", flat, ring, 0.32f, 0.36f, 1f, 1.1f, 0f, 0f, 0f),
            };

            ParticleSystem dust = Of(Fx.Dust), stars = Of(Fx.Flash), sparks = Of(Fx.Sparks), rings = Of(Fx.Ring);
            var slow = dust.limitVelocityOverLifetime;
            slow.enabled = true;
            slow.limit = 0.25f;
            slow.dampen = 0.16f;

            // The star faces the camera, pops and shrinks.
            stars.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.View;
            Grow(stars, new Keyframe(0f, 0.35f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.15f));
            var streak = sparks.GetComponent<ParticleSystemRenderer>();
            streak.renderMode = ParticleSystemRenderMode.Stretch;
            streak.velocityScale = 0.035f;
            streak.lengthScale = 1.5f;

            // The ring lies flat, runs away and fades.
            rings.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.World;
            var main = rings.main;
            main.startRotation = 0f;
            Grow(rings, new Keyframe(0f, 0.15f, 0f, 3.5f), new Keyframe(1f, 1f, 0.2f, 0f));
            var fade = rings.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.6f, 0.4f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private ParticleSystem Of(Fx fx) => _effects[(int)fx].System;

        private static void Grow(ParticleSystem ps, params Keyframe[] keys)
        {
            var size = ps.sizeOverLifetime;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(keys));
        }

        private Effect Create(string name, Material material, Mesh mesh, float minLife, float maxLife, float minSize, float maxSize,
            float gravity, float speed, float radius)
        {
            var go = new GameObject($"Fx_{name}");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.maxParticles = 400;
            main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = speed > 0f;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0f)));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (material != null) renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (mesh != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.mesh = mesh;
                renderer.enableGPUInstancing = false; // the effects' shader does not read instanced particles
                if (speed > 0f)
                {
                    var spin = ps.rotationOverLifetime;
                    spin.enabled = true;
                    spin.z = new ParticleSystem.MinMaxCurve(-7f, 7f);
                }
            }
            main.loop = true;
            ps.Play(); // keeps simulating emitted particles; emission is off, so it spawns nothing by itself
            return new Effect { System = ps, MinSize = minSize, MaxSize = maxSize };
        }
    }
}
