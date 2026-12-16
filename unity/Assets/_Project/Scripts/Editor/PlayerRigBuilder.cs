using BustWars.Core.Inventory;
using BustWars.Game.Audio;
using BustWars.Game.Bust;
using BustWars.Game.Combat;
using BustWars.Game.Config;
using BustWars.Game.DebugTools;
using BustWars.Game.Feel;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using BustWars.Game.Player;
using BustWars.Game.UI;
using FishNet.Component.Spawning;
using FishNet.Component.Transforming;
using FishNet.Managing;
using FishNet.Object;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace BustWars.Editor
{
    /// <summary>
    /// Builds the scene services, spawn points, the first-person player and the HUD. Offline scenes get a
    /// player placed in the scene; networked scenes get a player prefab spawned per connection (M2).
    /// </summary>
    public static class PlayerRigBuilder
    {
        private const string PlayerPrefabPath = GreyboxKit.Root + "/Prefabs/Player.prefab";

        /// <summary>Services, item catalog and a spawn point; returns the catalog for item piles.</summary>
        public static ItemCatalog CreateServices()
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
            services.AddComponent<SteamSession>(); // M2: Steam if it runs, local network otherwise
            services.AddComponent<BustWars.Game.Settings.SettingsApplier>(); // M6: volume, screen, graphics quality
            CreateMusic(services);
            services.AddComponent<SteamTimelineMarkers>(); // M6: markers in Steam's game recording
            return ItemPrefabBuilder.BuildAll();
        }

        // M6: music rendered by tools/music.py. Kept compressed in memory: the layers must start on the same sample.
        private static void CreateMusic(GameObject services)
        {
            var music = services.AddComponent<BustWars.Game.Audio.MusicPlayer>();
            GreyboxKit.SetRef(music, "menu", Music("Menu"));
            GreyboxKit.SetRef(music, "victory", Music("Victory"));
            GreyboxKit.SetRef(music, "defeat", Music("Defeat"));
            var so = new SerializedObject(music);
            SerializedProperty layers = so.FindProperty("matchLayers");
            string[] names = { "Match_Base", "Match_Tension", "Match_Sudden" };
            layers.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++) layers.GetArrayElementAtIndex(i).objectReferenceValue = Music(names[i]);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static AudioClip Music(string name)
        {
            string path = $"{GreyboxKit.Root}/Audio/Music/{name}.ogg";
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            if (s.loadType != AudioClipLoadType.CompressedInMemory)
            {
                s.loadType = AudioClipLoadType.CompressedInMemory;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                importer.defaultSampleSettings = s;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        /// <summary>A spawn point with its arrival puff (docs/AUDIO_VFX.md: "petit nuage").</summary>
        public static Transform CreateSpawnPoint(string name, Vector3 feet, float yawDeg,
            BustWars.Core.Match.Team team = BustWars.Core.Match.Team.Blue)
        {
            var spawn = new GameObject(name).transform;
            spawn.SetPositionAndRotation(feet, Quaternion.Euler(0f, yawDeg, 0f));
            ParticleSystem puff = GreyboxKit.CreateBurst(spawn, "ArrivalPuff", new Color(1f, 1f, 1f, 0.8f), 24, 1.5f, 3f);
            var point = spawn.gameObject.AddComponent<SpawnPoint>();
            GreyboxKit.SetRef(point, "arrivalPuff", puff);
            var so = new SerializedObject(point);
            so.FindProperty("team").enumValueIndex = (int)team;
            so.ApplyModifiedPropertiesWithoutUndo();
            return spawn;
        }

        /// <summary>Offline scene: the player stands on the spawn point and is the local player.</summary>
        public static void CreateOfflinePlayer(Transform spawn, ItemCatalog catalog)
        {
            GameObject player = BuildPlayer(catalog);
            player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            player.AddComponent<OfflinePlayer>();
        }

        /// <summary>
        /// Networked scene (M2): the player prefab, a NetworkManager that spawns it for each connection on
        /// the given spawn points (taken in turn), the connection menu and the UI event system.
        /// </summary>
        public static void CreateNetworking(ItemCatalog catalog, Transform[] spawns)
        {
            GameObject built = BuildPlayer(catalog);
            var nob = built.AddComponent<NetworkObject>();
            // M2 step 3: movement predicted by the owner and checked by the host (no NetworkTransform).
            // The graphics (body and camera) are smoothed between ticks; the owner's view only smooths the
            // position, so turning with the mouse never lags.
            var so = new SerializedObject(nob);
            so.FindProperty("_enablePrediction").boolValue = true;
            so.FindProperty("_predictionType").enumValueIndex = 0; // Other: CharacterController, not a rigidbody
            so.FindProperty("_graphicalObject").objectReferenceValue = built.transform.Find("Graphics");
            so.FindProperty("_ownerSmoothedProperties").intValue = 1; // TransformPropertiesFlag.Position
            so.ApplyModifiedPropertiesWithoutUndo();
            built.AddComponent<PredictedMotor>();
            built.AddComponent<NetworkPlayer>();
            built.AddComponent<PlayerActions>();
            built.AddComponent<NetworkVitals>(); // M3: health seen by everyone
            System.IO.Directory.CreateDirectory(GreyboxKit.Root + "/Prefabs");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(built, PlayerPrefabPath);
            GreyboxKit.ReserializePrefab(prefab);
            GreyboxKit.RegenerateNetworkPrefabList(); // items and player now all have their hashes
            Object.DestroyImmediate(built);

            var netGo = new GameObject("NetworkManager");
            // M2 step 4: local network (Tugboat) and the Steam relay (FishySteamworks, peer to peer) side by side.
            var tugboat = netGo.AddComponent<FishNet.Transporting.Tugboat.Tugboat>();
            var steam = netGo.AddComponent<FishySteamworks.FishySteamworks>();
            var steamSo = new SerializedObject(steam);
            steamSo.FindProperty("_peerToPeer").boolValue = true;
            steamSo.FindProperty("_maximumClients").intValue = 8;
            steamSo.ApplyModifiedPropertiesWithoutUndo();
            var multipass = netGo.AddComponent<FishNet.Transporting.Multipass.Multipass>();
            var multipassSo = new SerializedObject(multipass);
            SetArray(multipassSo.FindProperty("_transports"), new Object[] { tugboat, steam });
            multipassSo.ApplyModifiedPropertiesWithoutUndo();
            var transportManager = netGo.AddComponent<FishNet.Managing.Transporting.TransportManager>();
            transportManager.Transport = multipass;
            var manager = netGo.AddComponent<NetworkManager>();
            // network.tickRate (60): movement runs on ticks online, 30 would feel coarse for a shooter.
            var time = netGo.AddComponent<FishNet.Managing.Timing.TimeManager>();
            var timeSo = new SerializedObject(time);
            var balance = JsonUtility.FromJson<BustWars.Core.Config.BalanceConfig>(
                AssetDatabase.LoadAssetAtPath<TextAsset>(GreyboxKit.BalancePath).text);
            timeSo.FindProperty("_tickRate").intValue = balance.network.tickRate;
            timeSo.ApplyModifiedPropertiesWithoutUndo();
            // FishNet keeps every NetworkObject prefab of the project in this generated list.
            var prefabs = AssetDatabase.LoadAssetAtPath<FishNet.Managing.Object.PrefabObjects>("Assets/DefaultPrefabObjects.asset");
            if (prefabs == null) Debug.LogError("Arena greybox: Assets/DefaultPrefabObjects.asset not found (FishNet generates it).");
            var managerSo = new SerializedObject(manager);
            managerSo.FindProperty("_spawnablePrefabs").objectReferenceValue = prefabs;
            managerSo.ApplyModifiedPropertiesWithoutUndo();
            var spawner = netGo.AddComponent<PlayerSpawner>();
            spawner.SetPlayerPrefab(prefab.GetComponent<NetworkObject>());
            var spawnerSo = new SerializedObject(spawner);
            SerializedProperty spawnsProp = spawnerSo.FindProperty("Spawns");
            spawnsProp.arraySize = spawns.Length;
            for (int i = 0; i < spawns.Length; i++) spawnsProp.GetArrayElementAtIndex(i).objectReferenceValue = spawns[i];
            spawnerSo.FindProperty("_playerPrefab").objectReferenceValue = prefab.GetComponent<NetworkObject>();
            spawnerSo.ApplyModifiedPropertiesWithoutUndo();

            var menuGo = new GameObject("ConnectionMenu");
            var lobby = menuGo.AddComponent<SteamLobby>();
            var menu = menuGo.AddComponent<ConnectionMenu>();
            GreyboxKit.SetRef(menu, "network", manager);
            GreyboxKit.SetRef(menu, "multipass", multipass);
            GreyboxKit.SetRef(menu, "local", tugboat);
            GreyboxKit.SetRef(menu, "steam", steam);
            GreyboxKit.SetRef(menu, "lobby", lobby);
            menuGo.AddComponent<SettingsView>(); // M6: opened from the main menu and the pause menu
            var pause = menuGo.AddComponent<PauseView>();
            GreyboxKit.SetRef(pause, "network", manager);

            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>();
        }

        /// <summary>HUD: hotbar, crosshair, messages and the debug overlay; with busts in the scene, their gauges too.</summary>
        public static void CreateHud(BustController enemyBust)
        {
            var hud = new GameObject("HUD");
            hud.AddComponent<HudVisibility>();
            hud.AddComponent<HotbarView>();
            hud.AddComponent<CrosshairView>();
            hud.AddComponent<HealthView>();
            hud.AddComponent<GoldView>();
            hud.AddComponent<BuildHintView>();
            hud.AddComponent<ShopView>();
            hud.AddComponent<MessageView>();
            hud.AddComponent<MatchClockView>();
            hud.AddComponent<ResultsView>();
            hud.AddComponent<LobbyView>();
            hud.AddComponent<TipView>(); // M6: tips in the lobby and during the preparation
            if (enemyBust != null) hud.AddComponent<TiltGaugeView>();
            var overlay = hud.AddComponent<DebugOverlay>();
            if (enemyBust != null) GreyboxKit.SetRef(overlay, "bust", enemyBust);
        }

        // The full player, saved in its "someone else's player" state: PlayerRigToggle switches the
        // local-only parts on for the player controlled on this machine.
        private static GameObject BuildPlayer(ItemCatalog catalog)
        {
            var player = new GameObject("Player");
            player.AddComponent<CharacterController>();
            var input = player.AddComponent<PlayerInputReader>();
            var motor = player.AddComponent<PlayerMotor>();
            var look = player.AddComponent<PlayerLook>();
            var fade = player.AddComponent<ScreenFade>();
            var audio = player.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f; // the player's own sounds are not positioned
            var respawn = player.AddComponent<FallRespawn>();

            // Everything drawn lives under Graphics: online it is smoothed between network ticks.
            var graphics = new GameObject("Graphics").transform;
            graphics.SetParent(player.transform, false);

            // Body seen by the others: a little legionnaire, dressed in its team's colors at runtime.
            Material blue = GreyboxKit.GetMaterial("Greybox_TeamBlue", new Color(0.23f, 0.51f, 0.96f));
            Material blueDark = GreyboxKit.GetMaterial("Legion_BlueDark", new Color(0.13f, 0.3f, 0.6f));
            Material orange = GreyboxKit.GetMaterial("Greybox_TeamOrange", new Color(0.98f, 0.45f, 0.09f));
            Material orangeDark = GreyboxKit.GetMaterial("Legion_OrangeDark", new Color(0.62f, 0.27f, 0.06f));
            LegionnaireBuilder.Parts legion = LegionnaireBuilder.Build(graphics, "Legion_", blue, blueDark);
            LegionnaireBuilder.AddTeamSigns(legion);
            Object[] bodyRenderers = legion.Renderers.ToArray();

            var rig = new GameObject("CameraRig");
            rig.transform.SetParent(graphics, false);
            rig.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            var feel = rig.AddComponent<CameraFeel>();
            var pivot = new GameObject("PitchPivot");
            pivot.transform.SetParent(rig.transform, false);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(pivot.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            RenderingSetup.SetUpCamera(cam);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraShake>();

            GreyboxKit.SetRef(motor, "input", input);
            GreyboxKit.SetRef(look, "input", input);
            GreyboxKit.SetRef(look, "pitchPivot", pivot.transform);
            GreyboxKit.SetRef(feel, "motor", motor);
            GreyboxKit.SetRef(feel, "view", cam);
            GreyboxKit.SetRef(respawn, "motor", motor);
            GreyboxKit.SetRef(respawn, "look", look);
            GreyboxKit.SetRef(respawn, "fade", fade);
            GreyboxKit.SetRef(respawn, "audioSource", audio);
            LaunchEffects launchFx = AddLaunchEffects(player, motor, out GameObject windGo);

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

            // M3 step 2: what is in hand is visible (first person for oneself, at the side for the others).
            var fpPivot = new GameObject("HeldFirstPerson").transform;
            fpPivot.SetParent(camGo.transform, false);
            fpPivot.localPosition = new Vector3(0.36f, -0.42f, 0.6f);
            fpPivot.localRotation = Quaternion.Euler(25f, -10f, -10f);
            fpPivot.localScale = Vector3.one * 0.6f; // smaller in first person: never hides the target
            var tpPivot = new GameObject("HeldThirdPerson").transform;
            tpPivot.SetParent(legion.Body, false);
            tpPivot.localPosition = new Vector3(0.4f, 0.82f, 0.32f);
            tpPivot.localRotation = Quaternion.Euler(20f, 0f, 0f);
            string[] heldIds = { ItemIds.Pickaxe, ItemIds.Bat, ItemIds.Mallet, ItemIds.Bow, ItemIds.Arrow,
                ItemIds.Crate, ItemIds.Plank, ItemIds.Brick, ItemIds.Gold,
                ItemIds.Bomb, ItemIds.BowlingBall, ItemIds.Magnet, ItemIds.SwapBall };
            var fpModels = new Object[heldIds.Length];
            var tpModels = new Object[heldIds.Length];
            for (int i = 0; i < heldIds.Length; i++)
            {
                fpModels[i] = BuildHeldModel(heldIds[i], fpPivot);
                tpModels[i] = BuildHeldModel(heldIds[i], tpPivot);
            }
            var heldView = player.AddComponent<HeldItemView>();
            GreyboxKit.SetRef(heldView, "holder", holder);
            GreyboxKit.SetRef(heldView, "firstPersonPivot", fpPivot);
            GreyboxKit.SetRef(heldView, "thirdPersonPivot", tpPivot);

            var hand = player.AddComponent<MeleeAttack>();
            GreyboxKit.SetRef(hand, "input", input);
            GreyboxKit.SetRef(hand, "motor", motor);
            GreyboxKit.SetRef(hand, "thrower", thrower);
            GreyboxKit.SetRef(hand, "holder", holder);
            GreyboxKit.SetRef(hand, "held", heldView);
            GreyboxKit.SetRef(hand, "view", camGo.transform);

            var bow = player.AddComponent<BowAttack>();
            GreyboxKit.SetRef(bow, "input", input);
            GreyboxKit.SetRef(bow, "motor", motor);
            GreyboxKit.SetRef(bow, "holder", holder);
            GreyboxKit.SetRef(bow, "held", heldView);
            GreyboxKit.SetRef(bow, "view", camGo.transform);
            GreyboxKit.SetRef(bow, "arrowPrefab",
                AssetDatabase.LoadAssetAtPath<GameObject>(ItemPrefabBuilder.ArrowProjectilePath).GetComponent<Arrow>());

            player.AddComponent<BustPusher>();

            GreyboxKit.SetRef(graphics.gameObject.AddComponent<BustWars.Game.Ambient.StepDust>(), "motor", motor);
            var legionLook = graphics.gameObject.AddComponent<LegionnaireLook>();
            GreyboxKit.SetRef(legionLook, "motor", motor);
            GreyboxKit.SetRef(legionLook, "held", heldView);
            GreyboxKit.SetRef(legionLook, "body", legion.Body);
            GreyboxKit.SetRef(legionLook, "leftLeg", legion.LeftLeg);
            GreyboxKit.SetRef(legionLook, "rightLeg", legion.RightLeg);
            GreyboxKit.SetRef(legionLook, "leftArm", legion.LeftArm);
            GreyboxKit.SetRef(legionLook, "rightArm", legion.RightArm);
            GreyboxKit.SetRef(legionLook, "cape", legion.Cape);
            GreyboxKit.SetRef(legionLook, "hand", tpPivot);
            var legionSo = new SerializedObject(legionLook);
            SetArray(legionSo.FindProperty("renderers"), bodyRenderers);
            SetArray(legionSo.FindProperty("blueSigns"), legion.BlueSigns.ToArray());
            SetArray(legionSo.FindProperty("orangeSigns"), legion.OrangeSigns.ToArray());
            SetArray(legionSo.FindProperty("blueMaterials"), new Object[] { blue, blueDark });
            SetArray(legionSo.FindProperty("orangeMaterials"), new Object[] { orange, orangeDark });
            legionSo.ApplyModifiedPropertiesWithoutUndo();

            // M3: health, team, death and respawn, on every player (the rules run where the game runs).
            var vitals = player.AddComponent<PlayerVitals>();
            GreyboxKit.SetRef(vitals, "motor", motor);
            GreyboxKit.SetRef(vitals, "holder", holder);
            var vitalsSo = new SerializedObject(vitals);
            SetArray(vitalsSo.FindProperty("bodyRenderers"), bodyRenderers);
            vitalsSo.ApplyModifiedPropertiesWithoutUndo();
            GreyboxKit.SetRef(respawn, "vitals", vitals);
            GreyboxKit.SetRef(heldView, "vitals", vitals);
            var heldSo = new SerializedObject(heldView);
            var idsProp = heldSo.FindProperty("itemIds");
            idsProp.arraySize = heldIds.Length;
            for (int i = 0; i < heldIds.Length; i++) idsProp.GetArrayElementAtIndex(i).stringValue = heldIds[i];
            SetArray(heldSo.FindProperty("firstPersonModels"), fpModels);
            SetArray(heldSo.FindProperty("thirdPersonModels"), tpModels);
            heldSo.ApplyModifiedPropertiesWithoutUndo();
            var sounds = player.AddComponent<PlayerSounds>();
            GreyboxKit.SetRef(sounds, "motor", motor);
            GreyboxKit.SetRef(sounds, "cameraFeel", feel);

            // Saved as someone else's player; the local one is switched on at runtime.
            // M3 step 3: gold (picked up by walking over it, rules side) and the base counter (local player).
            var wallet = player.AddComponent<BustWars.Game.Economy.PlayerWallet>();
            GreyboxKit.SetRef(wallet, "holder", holder);
            var shopper = player.AddComponent<BustWars.Game.Economy.PlayerShopper>();
            GreyboxKit.SetRef(shopper, "input", input);
            GreyboxKit.SetRef(shopper, "holder", holder);
            GreyboxKit.SetRef(shopper, "view", camGo.transform);

            // M3 step 4: rare items used with a click (local) and the magnet (rules and visuals, on every player).
            var magnetFx = player.AddComponent<PlayerMagnet>();
            GreyboxKit.SetRef(magnetFx, "sparkMaterial", GreyboxKit.GetMaterial("Item_Magnet", ItemPrefabBuilder.MagnetColor));
            var rare = player.AddComponent<RareItemUse>();
            GreyboxKit.SetRef(rare, "input", input);
            GreyboxKit.SetRef(rare, "motor", motor);
            GreyboxKit.SetRef(rare, "holder", holder);
            GreyboxKit.SetRef(rare, "view", camGo.transform);

            // M4: pieces placed from the hotbar, with a see-through preview (local player; the host runs the rules).
            var builder = player.AddComponent<BustWars.Game.Building.PlayerBuilder>();
            GreyboxKit.SetRef(builder, "input", input);
            GreyboxKit.SetRef(builder, "holder", holder);
            GreyboxKit.SetRef(builder, "view", camGo.transform);
            GreyboxKit.SetRef(builder, "catalog", catalog);
            GreyboxKit.SetRef(builder, "ghostMaterial", GreyboxKit.GetTransparentMaterial("Piece_Preview", new Color(1f, 1f, 1f, 0.4f)));

            Behaviour[] localOnly = { input, motor, look, fade, respawn, launchFx, holder, thrower, hand, bow, shopper, rare, builder, sounds };
            foreach (Behaviour b in localOnly) b.enabled = false;
            rig.SetActive(false);
            var toggle = player.AddComponent<PlayerRigToggle>();
            GreyboxKit.SetRef(heldView, "rig", toggle);
            var toggleSo = new SerializedObject(toggle);
            SetArray(toggleSo.FindProperty("localOnlyBehaviours"), localOnly);
            SetArray(toggleSo.FindProperty("localOnlyObjects"), new Object[] { rig, windGo, tensionGo });
            SetArray(toggleSo.FindProperty("bodyRenderers"), bodyRenderers);
            toggleSo.ApplyModifiedPropertiesWithoutUndo();
            return player;
        }

        // Greybox shapes held in the hand: the grip is at the pivot, the tool points up (+Y).
        private static GameObject BuildHeldModel(string itemId, Transform pivot)
        {
            var root = new GameObject("Held_" + itemId);
            root.transform.SetParent(pivot, false);
            root.SetActive(false);
            Material wood = GreyboxKit.GetMaterial("Item_Bat", ItemPrefabBuilder.BatColor);
            Material metal = GreyboxKit.GetMaterial("Item_Pickaxe", ItemPrefabBuilder.PickaxeColor);
            switch (itemId)
            {
                case ItemIds.Pickaxe:
                    HeldPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.25f, 0f), new Vector3(0.04f, 0.3f, 0.04f), Vector3.zero, wood);
                    HeldPart(root, PrimitiveType.Cube, new Vector3(0f, 0.55f, 0.04f), new Vector3(0.05f, 0.06f, 0.42f), new Vector3(-10f, 0f, 0f), metal);
                    break;
                case ItemIds.Bat:
                    HeldPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.12f, 0f), new Vector3(0.04f, 0.15f, 0.04f), Vector3.zero, wood);
                    HeldPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.45f, 0f), new Vector3(0.08f, 0.22f, 0.08f), Vector3.zero, wood);
                    break;
                case ItemIds.Mallet:
                    HeldPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.3f, 0f), new Vector3(0.05f, 0.35f, 0.05f), Vector3.zero, wood);
                    HeldPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.7f, 0f), new Vector3(0.32f, 0.25f, 0.32f), new Vector3(90f, 0f, 0f),
                        GreyboxKit.GetMaterial("Item_Mallet", ItemPrefabBuilder.MalletColor));
                    break;
                case ItemIds.Bow:
                    Material bowMat = GreyboxKit.GetMaterial("Item_Bow", ItemPrefabBuilder.BowColor);
                    HeldPart(root, PrimitiveType.Cube, new Vector3(0f, 0f, 0.1f), new Vector3(0.04f, 0.5f, 0.04f), Vector3.zero, bowMat);
                    HeldPart(root, PrimitiveType.Cube, new Vector3(0f, 0.36f, 0.03f), new Vector3(0.035f, 0.3f, 0.035f), new Vector3(-30f, 0f, 0f), bowMat);
                    HeldPart(root, PrimitiveType.Cube, new Vector3(0f, -0.36f, 0.03f), new Vector3(0.035f, 0.3f, 0.035f), new Vector3(30f, 0f, 0f), bowMat);
                    HeldPart(root, PrimitiveType.Cube, new Vector3(0f, 0f, -0.05f), new Vector3(0.01f, 1.0f, 0.01f), Vector3.zero,
                        GreyboxKit.GetMaterial("Item_Arrow", ItemPrefabBuilder.ArrowColor));
                    break;
                case ItemIds.Arrow:
                    HeldPart(root, PrimitiveType.Cube, new Vector3(0f, 0.25f, 0f), new Vector3(0.08f, 0.5f, 0.05f), Vector3.zero,
                        GreyboxKit.GetMaterial("Item_Arrow", ItemPrefabBuilder.ArrowColor));
                    break;
                case ItemIds.Plank:
                    HeldPart(root, PrimitiveType.Cube, new Vector3(0f, 0.2f, 0f), new Vector3(0.12f, 0.7f, 0.03f), Vector3.zero,
                        GreyboxKit.GetMaterial("Item_Plank", ItemPrefabBuilder.PlankColor));
                    break;
                case ItemIds.Brick:
                    HeldPart(root, PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), new Vector3(0.2f, 0.1f, 0.12f), Vector3.zero,
                        GreyboxKit.GetMaterial("Item_Brick", ItemPrefabBuilder.BrickColor));
                    break;
                case ItemIds.Gold:
                    HeldPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(0.14f, 0.012f, 0.14f), new Vector3(90f, 0f, 0f),
                        GreyboxKit.GetMaterial("Item_Gold", ItemPrefabBuilder.GoldColor));
                    break;
                case ItemIds.Bomb:
                    HeldPart(root, PrimitiveType.Sphere, new Vector3(0f, 0.15f, 0.05f), Vector3.one * 0.3f, Vector3.zero,
                        GreyboxKit.GetMaterial("Item_Bomb", ItemPrefabBuilder.BombColor));
                    HeldPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0.33f, 0.05f), new Vector3(0.03f, 0.05f, 0.03f), Vector3.zero,
                        GreyboxKit.GetMaterial("Item_Bat", ItemPrefabBuilder.BatColor));
                    break;
                case ItemIds.BowlingBall:
                    HeldPart(root, PrimitiveType.Sphere, new Vector3(0f, 0.2f, 0.1f), Vector3.one * 0.5f, Vector3.zero,
                        GreyboxKit.GetMaterial("Item_BowlingBall", ItemPrefabBuilder.BowlingColor));
                    break;
                case ItemIds.Magnet:
                    Material red = GreyboxKit.GetMaterial("Item_Magnet", ItemPrefabBuilder.MagnetColor);
                    HeldPart(root, PrimitiveType.Cube, new Vector3(-0.1f, 0.25f, 0f), new Vector3(0.07f, 0.3f, 0.07f), Vector3.zero, red);
                    HeldPart(root, PrimitiveType.Cube, new Vector3(0.1f, 0.25f, 0f), new Vector3(0.07f, 0.3f, 0.07f), Vector3.zero, red);
                    HeldPart(root, PrimitiveType.Cube, new Vector3(0f, 0.08f, 0f), new Vector3(0.27f, 0.07f, 0.07f), Vector3.zero, red);
                    break;
                case ItemIds.SwapBall:
                    HeldPart(root, PrimitiveType.Sphere, new Vector3(0f, 0.12f, 0.05f), Vector3.one * 0.22f, Vector3.zero,
                        GreyboxKit.GetMaterial("Item_SwapBall", ItemPrefabBuilder.SwapColor));
                    break;
                default: // crate
                    HeldPart(root, PrimitiveType.Cube, new Vector3(0f, 0.1f, 0.05f), new Vector3(0.3f, 0.3f, 0.3f), Vector3.zero,
                        GreyboxKit.GetMaterial("Item_Crate", ItemPrefabBuilder.CrateColor));
                    break;
            }
            return root;
        }

        private static void HeldPart(GameObject root, PrimitiveType shape, Vector3 position, Vector3 scale, Vector3 euler, Material mat)
        {
            var part = GameObject.CreatePrimitive(shape);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(root.transform, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(euler);
            part.transform.localScale = scale;
            var r = part.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void SetArray(SerializedProperty prop, Object[] values)
        {
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        // Launch pad flight: wind sound and a wind trail (docs/AUDIO_VFX.md).
        private static LaunchEffects AddLaunchEffects(GameObject player, PlayerMotor motor, out GameObject windGo)
        {
            windGo = new GameObject("WindAudio");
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
            trail.emitting = false;
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            if (pipeline != null) trail.sharedMaterial = pipeline.defaultParticleMaterial;

            var fx = player.AddComponent<LaunchEffects>();
            GreyboxKit.SetRef(fx, "motor", motor);
            GreyboxKit.SetRef(fx, "windSource", wind);
            GreyboxKit.SetRef(fx, "trail", trail);
            return fx;
        }
    }
}
