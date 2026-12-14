using BustWars.Game.Audio;
using BustWars.Game.Bust;
using BustWars.Game.Combat;
using BustWars.Game.Config;
using BustWars.Game.DebugTools;
using BustWars.Game.Feel;
using BustWars.Game.Inventory;
using BustWars.Game.Player;
using BustWars.Game.UI;
using UnityEditor;
using UnityEngine;

namespace BustWars.Editor
{
    /// <summary>Builds the scene services, a spawn point, a fully wired first-person player and the HUD.</summary>
    public static class PlayerRigBuilder
    {
        public sealed class Rig
        {
            public GameObject Player;
            public PlayerInventoryHolder Holder;
            public ItemThrower Thrower;
        }

        /// <summary>Adds the services (config, texts, sounds, effects), the spawn point and the player on it.</summary>
        public static Rig CreateWithSpawn(Vector3 feet, float yawDeg)
        {
            CreateServices();
            ItemCatalog catalog = ItemPrefabBuilder.BuildAll();

            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetPositionAndRotation(feet, Quaternion.Euler(0f, yawDeg, 0f));
            // Small white smoke burst on arrival (docs/AUDIO_VFX.md: "petit nuage").
            ParticleSystem puff = GreyboxKit.CreateBurst(spawn, "ArrivalPuff", new Color(1f, 1f, 1f, 0.8f), 24, 1.5f, 3f);

            return CreatePlayer(spawn, puff, catalog);
        }

        /// <summary>HUD: hotbar, crosshair, messages, and when a target bust is given, its gauge and the debug overlay.</summary>
        public static void CreateHud(Rig rig, BustController enemyBust)
        {
            var hud = new GameObject("HUD");
            var hotbar = hud.AddComponent<HotbarView>();
            GreyboxKit.SetRef(hotbar, "holder", rig.Holder);
            var crosshair = hud.AddComponent<CrosshairView>();
            GreyboxKit.SetRef(crosshair, "thrower", rig.Thrower);
            GreyboxKit.SetRef(crosshair, "holder", rig.Holder);
            var messages = hud.AddComponent<MessageView>();
            GreyboxKit.SetRef(messages, "holder", rig.Holder);
            if (enemyBust != null) GreyboxKit.SetRef(messages, "enemyBust", enemyBust);
            if (enemyBust != null)
            {
                var gauge = hud.AddComponent<TiltGaugeView>();
                GreyboxKit.SetRef(gauge, "bust", enemyBust);
            }
            var overlay = hud.AddComponent<DebugOverlay>();
            GreyboxKit.SetRef(overlay, "holder", rig.Holder);
            if (enemyBust != null) GreyboxKit.SetRef(overlay, "bust", enemyBust);
        }

        private static void CreateServices()
        {
            var services = new GameObject("Services");
            var loader = services.AddComponent<BalanceLoader>();
            GreyboxKit.SetRef(loader, "balanceJson", AssetDatabase.LoadAssetAtPath<TextAsset>(GreyboxKit.BalancePath));
            var localizer = services.AddComponent<Localizer>();
            GreyboxKit.SetRef(localizer, "french", AssetDatabase.LoadAssetAtPath<TextAsset>(GreyboxKit.Root + "/Localization/fr.json"));
            GreyboxKit.SetRef(localizer, "english", AssetDatabase.LoadAssetAtPath<TextAsset>(GreyboxKit.Root + "/Localization/en.json"));
            services.AddComponent<SfxPlayer>();
            services.AddComponent<ImpactFx>();
            services.AddComponent<HitStop>();
        }

        private static Rig CreatePlayer(Transform spawn, ParticleSystem puff, ItemCatalog catalog)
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
            camGo.AddComponent<CameraShake>();

            // M1 steps 5 to 8: hotbar, throwing, bare hand, pushing busts, own sounds.
            var holder = player.AddComponent<PlayerInventoryHolder>();
            GreyboxKit.SetRef(holder, "input", input);
            GreyboxKit.SetRef(holder, "view", camGo.transform);
            GreyboxKit.SetRef(holder, "catalog", catalog);

            var tensionGo = new GameObject("ThrowTension");
            tensionGo.transform.SetParent(player.transform, false);
            var tension = tensionGo.AddComponent<AudioSource>();
            var thrower = player.AddComponent<ItemThrower>();
            GreyboxKit.SetRef(thrower, "input", input);
            GreyboxKit.SetRef(thrower, "holder", holder);
            GreyboxKit.SetRef(thrower, "motor", motor);
            GreyboxKit.SetRef(thrower, "view", camGo.transform);
            GreyboxKit.SetRef(thrower, "tensionSource", tension);

            var hand = player.AddComponent<HandAttack>();
            GreyboxKit.SetRef(hand, "input", input);
            GreyboxKit.SetRef(hand, "motor", motor);
            GreyboxKit.SetRef(hand, "thrower", thrower);
            GreyboxKit.SetRef(hand, "view", camGo.transform);

            player.AddComponent<BustPusher>();
            var sounds = player.AddComponent<PlayerSounds>();
            GreyboxKit.SetRef(sounds, "motor", motor);
            GreyboxKit.SetRef(sounds, "cameraFeel", feel);

            return new Rig { Player = player, Holder = holder, Thrower = thrower };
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
