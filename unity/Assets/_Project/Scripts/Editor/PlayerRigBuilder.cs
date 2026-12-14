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
            // Small white smoke burst on arrival (docs/AUDIO_VFX.md: "petit nuage").
            ParticleSystem puff = GreyboxKit.CreateBurst(spawn, "ArrivalPuff", new Color(1f, 1f, 1f, 0.8f), 24, 1.5f, 3f);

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
            AddLaunchEffects(player, motor);
            return player;
        }

        // Launch pad flight: wind sound and a wind trail (docs/AUDIO_VFX.md).
        private static void AddLaunchEffects(GameObject player, PlayerMotor motor)
        {
            var windGo = new GameObject("WindAudio");
            windGo.transform.SetParent(player.transform, false);
            var wind = windGo.AddComponent<AudioSource>();
            wind.playOnAwake = false;
            wind.spatialBlend = 0f;

            var trailGo = new GameObject("WindTrail");
            trailGo.transform.SetParent(player.transform, false);
            trailGo.transform.localPosition = new Vector3(0f, 1f, 0f);
            var trail = trailGo.AddComponent<TrailRenderer>();
            trail.time = 0.35f;
            trail.minVertexDistance = 0.2f;
            trail.widthCurve = AnimationCurve.Linear(0f, 0.6f, 1f, 0f);
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.5f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = gradient;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            if (pipeline != null) trail.sharedMaterial = pipeline.defaultParticleMaterial;

            var fx = player.AddComponent<LaunchEffects>();
            GreyboxKit.SetRef(fx, "motor", motor);
            GreyboxKit.SetRef(fx, "windSource", wind);
            GreyboxKit.SetRef(fx, "trail", trail);
        }
    }
}
