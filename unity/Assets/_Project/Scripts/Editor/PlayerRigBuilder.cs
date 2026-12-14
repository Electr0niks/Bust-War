using BustWars.Game.Config;
using BustWars.Game.Feel;
using BustWars.Game.Player;
using UnityEditor;
using UnityEngine;

namespace BustWars.Editor
{
    /// <summary>Builds the balance loader, a spawn point and a fully wired first-person player.</summary>
    public static class PlayerRigBuilder
    {
        /// <summary>Adds the BalanceLoader, the spawn point and the player standing on it.</summary>
        public static GameObject CreateWithSpawn(Vector3 feet, float yawDeg)
        {
            var balance = AssetDatabase.LoadAssetAtPath<TextAsset>(GreyboxKit.BalancePath);
            var loader = new GameObject("BalanceLoader").AddComponent<BalanceLoader>();
            GreyboxKit.SetRef(loader, "balanceJson", balance);

            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetPositionAndRotation(feet, Quaternion.Euler(0f, yawDeg, 0f));
            ParticleSystem puff = CreateArrivalPuff(spawn);

            return CreatePlayer(spawn, puff);
        }

        private static GameObject CreatePlayer(Transform spawn, ParticleSystem puff)
        {
            var player = new GameObject("Player");
            player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            player.AddComponent<CharacterController>();
            var input = player.AddComponent<PlayerInputReader>();
            var motor = player.AddComponent<PlayerMotor>();
            var look = player.AddComponent<PlayerLook>();
            var fade = player.AddComponent<ScreenFade>();
            var audio = player.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f; // the player's own sounds are not positioned
            var respawn = player.AddComponent<FallRespawn>();

            var rig = new GameObject("CameraRig");
            rig.transform.SetParent(player.transform, false);
            rig.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            var feel = rig.AddComponent<CameraFeel>();

            var pivot = new GameObject("PitchPivot");
            pivot.transform.SetParent(rig.transform, false);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(pivot.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            camGo.AddComponent<AudioListener>();

            GreyboxKit.SetRef(motor, "input", input);
            GreyboxKit.SetRef(look, "input", input);
            GreyboxKit.SetRef(look, "pitchPivot", pivot.transform);
            GreyboxKit.SetRef(feel, "motor", motor);
            GreyboxKit.SetRef(feel, "view", cam);
            GreyboxKit.SetRef(respawn, "motor", motor);
            GreyboxKit.SetRef(respawn, "look", look);
            GreyboxKit.SetRef(respawn, "fade", fade);
            GreyboxKit.SetRef(respawn, "spawnPoint", spawn);
            GreyboxKit.SetRef(respawn, "arrivalPuff", puff);
            GreyboxKit.SetRef(respawn, "audioSource", audio);
            return player;
        }

        // Small white smoke burst on arrival (docs/AUDIO_VFX.md: "petit nuage").
        private static ParticleSystem CreateArrivalPuff(Transform parent)
        {
            var go = new GameObject("ArrivalPuff");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startColor = new Color(1f, 1f, 1f, 0.8f);
            main.gravityModifier = -0.1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 24) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.5f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            if (pipeline != null) renderer.sharedMaterial = pipeline.defaultParticleMaterial;
            return ps;
        }
    }
}
