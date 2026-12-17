using BustWars.Core.Match;
using BustWars.Game.Inventory;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static BustWars.Editor.GreyboxKit;

namespace BustWars.Editor
{
    /// <summary>
    /// Menu "Bust Wars > Create Arena Greybox" (M1 step 2): the map of docs/MAP.md in grey boxes.
    /// Meters, Unity axes: X from the blue base (west, negative) to the orange base (east), Z north, Y up.
    /// The orange half mirrors the blue half in X. Layout only: gameplay objects (bust, generators,
    /// launch pads) are flat markers until their own M1 steps. Keep in sync with tools/map_svg.py.
    /// </summary>
    public static class ArenaGreyboxBuilder
    {
        private const string ScenePath = Root + "/Scenes/Arena_Greybox.unity";

        private const float IslandThickness = 4f;
        private const float BaseInnerX = 38f, BaseOuterX = 62f, BaseHalfZ = 15f;
        private const float BridgeOuterX = 38f, BridgeInnerX = 12f, BridgeHalfWidth = 2f;
        private const float BridgeRampLength = 6f, BridgeRise = 2f;
        private const float CenterRadius = 12f, CenterTopY = 2f;

        [MenuItem("Bust Wars/Create Arena Greybox")]
        public static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<TextAsset>(BalancePath) == null)
            {
                Debug.LogError($"Arena greybox: {BalancePath} not found.");
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var mats = new Palette
            {
                Ground = GetMaterial("Greybox_Floor", new Color(0.55f, 0.57f, 0.6f)),
                Block = GetMaterial("Greybox_Block", new Color(0.78f, 0.76f, 0.72f)),
                Blue = GetMaterial("Greybox_TeamBlue", new Color(0.23f, 0.51f, 0.96f)),
                Orange = GetMaterial("Greybox_TeamOrange", new Color(0.98f, 0.45f, 0.09f)),
                Gold = GetMaterial("Greybox_Gold", new Color(0.98f, 0.8f, 0.08f)),
                Pad = GetMaterial("Greybox_LaunchPad", new Color(0.2f, 0.75f, 0.45f)),
            };

            CreateSun();
            var arena = new GameObject("Arena").transform;
            CreateBase(arena, -1, mats.Blue, mats);
            CreateBase(arena, +1, mats.Orange, mats);
            CreateCenter(arena, mats);
            DecorBuilder.Dress(arena, mats.Blue, mats.Orange);

            // M2: players join over the network and appear on the blue then the orange spawn, facing the center.
            var catalog = PlayerRigBuilder.CreateServices();
            // Three spawn points per base (3v3), 2.5 m apart around the marker, taken blue, orange, blue...
            // so no two players ever appear inside each other.
            var spawns = new Transform[6];
            for (int i = 0; i < 3; i++)
            {
                float dz = (i - 1) * 2.5f;
                spawns[i * 2] = PlayerRigBuilder.CreateSpawnPoint($"SpawnPoint_Blue_{i + 1}", new Vector3(-50f, 0f, -9f + dz), 90f, BustWars.Core.Match.Team.Blue);
                spawns[i * 2 + 1] = PlayerRigBuilder.CreateSpawnPoint($"SpawnPoint_Orange_{i + 1}", new Vector3(50f, 0f, -9f + dz), -90f, BustWars.Core.Match.Team.Orange);
            }
            // Order: blue 1, orange 1, blue 2, orange 2... with the middle points first.
            PlayerRigBuilder.CreateNetworking(catalog, new[] { spawns[2], spawns[3], spawns[0], spawns[1], spawns[4], spawns[5] });

            // M1 props: both busts on their pedestals (the orange one is the target), a dummy, item piles.
            Material marble = GetMaterial("Greybox_Marble", new Color(0.93f, 0.92f, 0.88f));
            var props = new GameObject("Props").transform;
            var blueBust = PropBuilder.CreateBust(props, "Bust_Blue", new Vector3(-58f, 1f, 0f), marble, mats.Blue);
            var target = PropBuilder.CreateBust(props, "Bust_Orange", new Vector3(58f, 1f, 0f), marble, mats.Orange);
            PropBuilder.CreateDummy(props, new Vector3(-5f, CenterTopY, -7f), mats.Block, GetMaterial("Legion_DummyDark", new Color(0.55f, 0.5f, 0.44f)));
            PropBuilder.CreatePile(props, "Pile_BlueBase", catalog, new Vector3(-48f, 0f, -4f), 12, 6, 6);
            PropBuilder.CreatePile(props, "Pile_Center", catalog, new Vector3(-2f, CenterTopY, 7.5f), 12, 3, 3);
            PropBuilder.CreatePile(props, "Pile_OrangeBase", catalog, new Vector3(48f, 0f, -4f), 12, 6, 6, mirrored: true);
            CreateEconomy(arena, catalog, blueBust, target, mats);
            CreateMatch(arena);
            PlayerRigBuilder.CreateHud(target);
            CreateMenuBackdrop(blueBust.gameObject, target.gameObject);

            System.IO.Directory.CreateDirectory(Root + "/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            ReserializeSceneNetworkObjects(scene); // scene ids for the shared busts, dummy and items (needs the saved path)
            AddToBuildSettings(ScenePath);
            Debug.Log($"Arena greybox created: {ScenePath}. Press Play.");
        }

        // Main menu (docs/UI.md): the two Bustus face to face, high over the south edge, the map behind them.
        private static void CreateMenuBackdrop(GameObject blueBust, GameObject orangeBust)
        {
            var backdrop = new GameObject("MenuBackdrop").AddComponent<BustWars.Game.UI.MenuBackdrop>();
            var stage = new GameObject("Stage");
            stage.transform.SetParent(backdrop.transform, false);
            stage.transform.position = new Vector3(0f, 30f, -80f);

            Transform Bust(string name, GameObject source, float side)
            {
                var bust = new GameObject(name).transform;
                bust.SetParent(stage.transform, false);
                bust.localPosition = new Vector3(side * 5.2f, -5.2f, 12f);
                bust.localRotation = Quaternion.Euler(0f, -side * 28f, 0f); // a little toward the camera
                bust.localScale = Vector3.one * 1.8f;
                BustusBuilder.CopyLook(source, bust);
                return bust;
            }

            SetRef(backdrop, "stage", stage);
            SetRef(backdrop, "blue", Bust("Bustus_Blue", blueBust, -1f));
            SetRef(backdrop, "orange", Bust("Bustus_Orange", orangeBust, 1f));

            var camera = new GameObject("MenuCamera").AddComponent<Camera>();
            camera.transform.SetParent(stage.transform, false);
            camera.fieldOfView = 40f;
            camera.farClipPlane = 400f;
            camera.gameObject.AddComponent<AudioListener>();
            RenderingSetup.SetUpCamera(camera);
        }

        /// <summary>
        /// M3 step 3: team purchases (shared over the network), the gold generators on their markers and
        /// the shop counters of both bases.
        /// </summary>
        private static void CreateEconomy(Transform arena, ItemCatalog catalog, BustWars.Game.Bust.BustController blueBust,
            BustWars.Game.Bust.BustController orangeBust, Palette mats)
        {
            var teamsGo = new GameObject("TeamEconomy");
            var teams = teamsGo.AddComponent<BustWars.Game.Economy.TeamEconomy>();
            SetRef(teams, "blueBust", blueBust);
            SetRef(teams, "orangeBust", orangeBust);
            teamsGo.AddComponent<FishNet.Object.NetworkObject>();
            teamsGo.AddComponent<BustWars.Game.Network.NetworkTeamEconomy>();

            SetupGenerator(arena.Find("Base_Blue/Generator_Marker"), false, Team.Blue, catalog, teams, mats.Gold);
            SetupGenerator(arena.Find("Base_Orange/Generator_Marker"), false, Team.Orange, catalog, teams, mats.Gold);
            SetupGenerator(arena.Find("Center/Generator_Marker"), true, Team.Blue, catalog, teams, mats.Gold);

            // M3 step 4: rare items appear on the center pedestal (announced to everyone).
            GameObject pedestal = arena.Find("Center/RareItem_Pedestal").gameObject;
            var rare = pedestal.AddComponent<BustWars.Game.Match.RarePedestal>();
            SetRef(rare, "catalog", catalog);
            pedestal.AddComponent<FishNet.Object.NetworkObject>();
            pedestal.AddComponent<BustWars.Game.Network.NetworkRarePedestal>();

            foreach (Team team in new[] { Team.Blue, Team.Orange })
            {
                Transform marker = arena.Find($"Base_{team}/Shop_Marker");
                marker.name = "ShopCounter";
                var counter = marker.gameObject.AddComponent<BustWars.Game.Economy.ShopCounter>();
                var so = new SerializedObject(counter);
                so.FindProperty("team").enumValueIndex = (int)team;
                so.ApplyModifiedPropertiesWithoutUndo();
                // A gold coin sign on top, so the counter reads as a shop from afar.
                GameObject sign = Cylinder(marker, "Sign", Vector3.zero, 1f, 1f, mats.Gold);
                Object.DestroyImmediate(sign.GetComponent<Collider>());
                sign.transform.localPosition = new Vector3(0f, 3.4f, 0f); // over the awning
                sign.transform.localScale = new Vector3(0.5f, 0.05f, 0.5f);
                sign.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }

        /// <summary>
        /// M5 step 1: the match clock (shared over the network), the base zones that limit building during
        /// the preparation, the barrier around the central island and the sky that follows the phases.
        /// </summary>
        private static void CreateMatch(Transform arena)
        {
            var director = new GameObject("MatchDirector");
            director.AddComponent<BustWars.Game.Match.MatchDirector>();
            director.AddComponent<FishNet.Object.NetworkObject>();
            director.AddComponent<BustWars.Game.Network.NetworkMatch>();
            director.AddComponent<BustWars.Game.Match.FallReplay>();
            // On its own: the network switches the director off when the session stops, and the menu's sky must clear.
            new GameObject("PhaseAmbience").AddComponent<BustWars.Game.Match.PhaseAmbience>();

            foreach (Team team in new[] { Team.Blue, Team.Orange })
            {
                int side = team == Team.Blue ? -1 : 1;
                var zone = new GameObject($"BaseZone_{team}");
                zone.transform.SetParent(arena.Find($"Base_{team}"), false);
                zone.transform.position = new Vector3(side * (BaseInnerX + BaseOuterX) * 0.5f, 0f, 0f);
                var z = zone.AddComponent<BustWars.Game.Match.BaseZone>();
                var so = new SerializedObject(z);
                so.FindProperty("team").enumValueIndex = (int)team;
                so.FindProperty("size").vector2Value = new Vector2(BaseOuterX - BaseInnerX, BaseHalfZ * 2f);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // A ring of glass panels just outside the central island, tall enough not to be jumped over.
            const int panels = 32;
            const float radius = CenterRadius + 0.6f, height = 10f;
            Material glass = GetTransparentMaterial("Greybox_PrepBarrier", new Color(0.7f, 0.9f, 1f, 0.22f));
            var ring = new GameObject("PrepBarrier").transform;
            ring.SetParent(arena.Find("Center"), false);
            float width = 2f * Mathf.PI * radius / panels + 0.3f;
            for (int i = 0; i < panels; i++)
            {
                float a = i * 360f / panels;
                Quaternion rot = Quaternion.Euler(0f, a, 0f);
                GameObject panel = Box(ring, $"Panel_{i}", rot * Vector3.forward * radius + Vector3.up * (CenterTopY - 1f + height * 0.5f),
                    new Vector3(width, height, 0.3f), glass, rot);
                panel.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            ring.gameObject.AddComponent<BustWars.Game.Match.PrepBarrier>();
        }

        private static void SetupGenerator(Transform marker, bool center, Team team, ItemCatalog catalog,
            BustWars.Game.Economy.TeamEconomy teams, Material gold)
        {
            marker.name = center ? "Generator_Center" : "Generator";
            GameObject spinner = Cylinder(marker, "Spinner", Vector3.zero, 1f, 1f, gold);
            Object.DestroyImmediate(spinner.GetComponent<Collider>());
            spinner.transform.localPosition = new Vector3(0f, center ? 1.2f : 2.2f, 0f); // over the little Bustus of the fountains
            spinner.transform.localScale = new Vector3(0.6f, 0.05f, 0.6f);
            spinner.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var gen = marker.gameObject.AddComponent<BustWars.Game.Economy.GoldGeneratorView>();
            var so = new SerializedObject(gen);
            so.FindProperty("center").boolValue = center;
            so.FindProperty("team").enumValueIndex = (int)team;
            so.ApplyModifiedPropertiesWithoutUndo();
            SetRef(gen, "catalog", catalog);
            SetRef(gen, "teamEconomy", teams);
            SetRef(gen, "spinner", spinner.transform);
        }

        private struct Palette
        {
            public Material Ground, Block, Blue, Orange, Gold, Pad;
        }

        /// <summary>One base island and its bridge; side = -1 for blue (west), +1 for orange (east).</summary>
        private static void CreateBase(Transform parent, int side, Material team, Palette mats)
        {
            string tag = side < 0 ? "Blue" : "Orange";
            var root = new GameObject($"Base_{tag}").transform;
            root.SetParent(parent, false);

            // Island: X 38..62, Z -15..15, top at Y = 0.
            float islandX = side * (BaseInnerX + BaseOuterX) * 0.5f;
            Box(root, "Island", new Vector3(islandX, -IslandThickness * 0.5f, 0f),
                new Vector3(BaseOuterX - BaseInnerX, IslandThickness, BaseHalfZ * 2f), mats.Ground);

            // Bust pedestal (3 m wide, 1 m high), 2.5 m from the back edge. The bust itself comes at step 8.
            Cylinder(root, "BustPedestal", new Vector3(side * 58f, 0.5f, 0f), 3f, 1f, team);

            // Flat markers (no-build zones, M4): spawn, shop, base generator, launch pad.
            Cylinder(root, "Spawn_Marker", new Vector3(side * 50f, 0.025f, -9f), 2f, 0.05f, team);
            Box(root, "Shop_Marker", new Vector3(side * 50f, 0.5f, 9f), new Vector3(2f, 1f, 2f), team);
            Box(root, "Generator_Marker", new Vector3(side * 44f, 0.5f, 0f), new Vector3(1f, 1f, 1f), mats.Gold);
            CreateLaunchPad(root, side, mats.Pad);

            CreateBridge(root, side, mats.Block);
        }

        /// <summary>
        /// Launch pad at the front of the base (M1 step 3b): a bell-shaped flight onto the central island.
        /// The landing spot is a green disc, so the arrival is readable from the pad.
        /// </summary>
        private static void CreateLaunchPad(Transform parent, int side, Material mat)
        {
            GameObject pad = Cylinder(parent, "LaunchPad", new Vector3(side * 40f, 0.05f, 12f), 2.5f, 0.1f, mat);
            Cylinder(parent, "LaunchPad_Landing_Marker", new Vector3(side * 6f, CenterTopY + 0.025f, 6f), 1.5f, 0.05f, mat);

            var landing = new GameObject("LaunchPad_Landing").transform;
            landing.SetParent(parent, false);
            landing.localPosition = new Vector3(side * 6f, CenterTopY, 6f);

            // Trigger volume above the pad (the disc itself stays solid to stand on).
            var trigger = new GameObject("LaunchPad_Trigger");
            trigger.transform.SetParent(parent, false);
            trigger.transform.localPosition = new Vector3(side * 40f, 0.6f, 12f);
            var box = trigger.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2.2f, 1f, 2.2f);

            var audio = trigger.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f; // heard from the pad, louder up close
            audio.minDistance = 4f;
            audio.maxDistance = 60f;

            ParticleSystem burst = CreateBurst(pad.transform.parent, "LaunchPad_Burst", new Color(0.7f, 1f, 0.8f, 0.8f), 30, 3f, 6f);
            burst.transform.localPosition = new Vector3(side * 40f, 0.1f, 12f);

            var launch = trigger.AddComponent<BustWars.Game.Player.LaunchPad>();
            SetRef(launch, "landing", landing);
            SetRef(launch, "launchBurst", burst);
            SetRef(launch, "audioSource", audio);
        }

        /// <summary>
        /// The only fixed route: 26 m long, 4 m wide, no railing. Flat from the base, then rises 2 m
        /// over its last 6 m up to the central island.
        /// </summary>
        private static void CreateBridge(Transform parent, int side, Material mat)
        {
            const float deck = 0.5f;
            float rampStartX = BridgeInnerX + BridgeRampLength;

            float flatLength = BridgeOuterX - rampStartX;
            Box(parent, "Bridge_Flat", new Vector3(side * (rampStartX + flatLength * 0.5f), -deck * 0.5f, 0f),
                new Vector3(flatLength, deck, BridgeHalfWidth * 2f), mat);

            // Ramp: a tilted box whose top surface goes from (rampStartX, 0) to (BridgeInnerX, BridgeRise).
            // It is 0.4 m longer at the low end (hidden under the flat deck) so there is no seam to trip on.
            float angle = Mathf.Atan2(BridgeRise, BridgeRampLength);
            float length = Mathf.Sqrt(BridgeRampLength * BridgeRampLength + BridgeRise * BridgeRise) + 0.4f;
            float midX = BridgeInnerX + BridgeRampLength * 0.5f + Mathf.Cos(angle) * 0.2f;
            float midY = BridgeRise * 0.5f - Mathf.Sin(angle) * 0.2f;
            // Rising toward the center: blue (west) climbs toward +X, orange toward -X.
            float rollDeg = -side * angle * Mathf.Rad2Deg;
            Quaternion rot = Quaternion.Euler(0f, 0f, rollDeg);
            Vector3 topMid = new Vector3(side * midX, midY, 0f);
            Box(parent, "Bridge_Ramp", topMid - rot * Vector3.up * (deck * 0.5f),
                new Vector3(length, deck, BridgeHalfWidth * 2f), mat, rot);

            // Landing flush with the central island: its mesh is a polygon, so its edge dips inward
            // between vertices and would leave a thin gap at the bridge corners.
            const float landing = 1.2f;
            Box(parent, "Bridge_Landing", new Vector3(side * (BridgeInnerX - landing * 0.5f), CenterTopY - deck * 0.5f, 0f),
                new Vector3(landing, deck, BridgeHalfWidth * 2f), mat);
        }

        private static void CreateCenter(Transform parent, Palette mats)
        {
            var root = new GameObject("Center").transform;
            root.SetParent(parent, false);

            // Central island: radius 12 m, top at Y = +2.
            Cylinder(root, "Island", new Vector3(0f, CenterTopY - IslandThickness * 0.5f, 0f), CenterRadius * 2f, IslandThickness, mats.Ground);
            Box(root, "Generator_Marker", new Vector3(0f, CenterTopY + 0.5f, -4f), new Vector3(1f, 1f, 1f), mats.Gold);
            Cylinder(root, "RareItem_Pedestal", new Vector3(0f, CenterTopY + 0.3f, 4f), 1.2f, 0.6f, mats.Block);
        }
    }
}
