using BustWars.Core.Inventory;
using BustWars.Game.Inventory;
using UnityEditor;
using BustWars.Core.Building;
using BustWars.Game.Building;
using UnityEngine;

namespace BustWars.Editor
{
    /// <summary>Creates (or rebuilds) the M1 item prefabs and the item catalog asset.</summary>
    public static class ItemPrefabBuilder
    {
        private const string PrefabDir = GreyboxKit.Root + "/Prefabs/Items";
        private const string CatalogPath = GreyboxKit.Root + "/Data/ItemCatalog.asset";

        public static readonly Color CrateColor = new Color(0.72f, 0.52f, 0.3f);
        public static readonly Color PlankColor = new Color(0.86f, 0.72f, 0.48f);
        public static readonly Color BrickColor = new Color(0.72f, 0.33f, 0.24f);
        public static readonly Color PickaxeColor = new Color(0.55f, 0.58f, 0.62f);
        public static readonly Color BatColor = new Color(0.8f, 0.6f, 0.35f);
        public static readonly Color MalletColor = new Color(0.55f, 0.35f, 0.2f);
        public static readonly Color BowColor = new Color(0.45f, 0.3f, 0.18f);
        public static readonly Color ArrowColor = new Color(0.9f, 0.9f, 0.85f);
        public static readonly Color GoldColor = new Color(1f, 0.8f, 0.2f);
        public static readonly Color StoneColor = new Color(0.62f, 0.62f, 0.66f);
        public static readonly Color IceColor = new Color(0.62f, 0.86f, 0.97f);
        public static readonly Color SpringColor = new Color(0.9f, 0.32f, 0.42f);
        public static readonly Color FanColor = new Color(0.5f, 0.55f, 0.62f);
        public static readonly Color GlassColor = new Color(0.75f, 0.92f, 1f, 0.35f);
        public static readonly Color RopeColor = new Color(0.85f, 0.78f, 0.6f);
        public static readonly Color BombColor = new Color(0.12f, 0.12f, 0.14f);
        public static readonly Color BowlingColor = new Color(0.15f, 0.25f, 0.6f);
        public static readonly Color MagnetColor = new Color(0.85f, 0.15f, 0.15f);
        public static readonly Color SwapColor = new Color(0.65f, 0.3f, 0.95f);

        public const string ArrowProjectilePath = PrefabDir + "/Arrow_Projectile.prefab";

        public static ItemCatalog BuildAll()
        {
            System.IO.Directory.CreateDirectory(PrefabDir);
            System.IO.Directory.CreateDirectory(GreyboxKit.Root + "/Data");

            WorldItem crate = BuildPrefab(ItemIds.Crate, new Vector3(0.8f, 0.8f, 0.8f), GreyboxKit.GetMaterial("Item_Crate", CrateColor));
            WorldItem plank = BuildPrefab(ItemIds.Plank, new Vector3(0.4f, 0.1f, 2f), GreyboxKit.GetMaterial("Item_Plank", PlankColor));
            WorldItem brick = BuildPrefab(ItemIds.Brick, new Vector3(0.4f, 0.2f, 0.25f), GreyboxKit.GetMaterial("Item_Brick", BrickColor));
            // M3: weapons and arrows lie on the ground as simple shapes (a dead player drops them).
            WorldItem pickaxe = BuildPrefab(ItemIds.Pickaxe, new Vector3(0.5f, 0.12f, 0.9f), GreyboxKit.GetMaterial("Item_Pickaxe", PickaxeColor));
            WorldItem bat = BuildPrefab(ItemIds.Bat, new Vector3(0.14f, 0.14f, 1f), GreyboxKit.GetMaterial("Item_Bat", BatColor));
            WorldItem mallet = BuildPrefab(ItemIds.Mallet, new Vector3(0.5f, 0.5f, 1.2f), GreyboxKit.GetMaterial("Item_Mallet", MalletColor));
            WorldItem bow = BuildPrefab(ItemIds.Bow, new Vector3(0.12f, 0.12f, 1.1f), GreyboxKit.GetMaterial("Item_Bow", BowColor));
            WorldItem arrows = BuildPrefab(ItemIds.Arrow, new Vector3(0.2f, 0.12f, 0.8f), GreyboxKit.GetMaterial("Item_Arrow", ArrowColor));
            BuildArrowProjectile();
            // M3 step 3: a gold coin, flat and shiny, picked up by walking over it.
            // M3 step 4: the rare items of the center pedestal.
            WorldItem bomb = BuildPrefab(ItemIds.Bomb, Vector3.one * 0.45f, GreyboxKit.GetMaterial("Item_Bomb", BombColor), true, go =>
            {
                var fuse = go.AddComponent<BustWars.Game.Combat.TimeBomb>();
                GreyboxKit.SetRef(fuse, "blinkRenderer", go.transform.Find("Visual").GetComponent<Renderer>());
                go.AddComponent<BustWars.Game.Network.NetworkRareItem>();
            });
            WorldItem bowling = BuildPrefab(ItemIds.BowlingBall, Vector3.one * 0.7f, GreyboxKit.GetMaterial("Item_BowlingBall", BowlingColor), true, go =>
            {
                go.AddComponent<BustWars.Game.Combat.BowlingBall>();
                go.AddComponent<BustWars.Game.Network.NetworkRareItem>();
            });
            WorldItem magnet = BuildPrefab(ItemIds.Magnet, new Vector3(0.6f, 0.5f, 0.2f), GreyboxKit.GetMaterial("Item_Magnet", MagnetColor));
            WorldItem swap = BuildPrefab(ItemIds.SwapBall, Vector3.one * 0.35f, GreyboxKit.GetMaterial("Item_SwapBall", SwapColor), true, go =>
            {
                go.AddComponent<BustWars.Game.Combat.SwapBall>();
                go.AddComponent<BustWars.Game.Network.NetworkRareItem>();
            });
            // M4: pieces lie on the ground as small kits (bought, dropped with G, lost at death), and each has
            // its placed form, a static network piece built from balance.json at runtime.
            Material wood = GreyboxKit.GetMaterial("Item_Plank", PlankColor);
            Material stone = GreyboxKit.GetMaterial("Item_Stone", StoneColor);
            WorldItem wallKit = BuildPrefab(ItemIds.StoneWall, new Vector3(0.6f, 0.45f, 0.3f), stone);
            WorldItem platformKit = BuildPrefab(ItemIds.Platform, new Vector3(0.8f, 0.1f, 0.8f), wood);
            WorldItem rampKit = BuildPrefab(ItemIds.Ramp, new Vector3(0.6f, 0.25f, 0.8f), wood);
            Material ice = GreyboxKit.GetMaterial("Piece_Ice", IceColor);
            Material spring = GreyboxKit.GetMaterial("Piece_Spring", SpringColor);
            Material metal = GreyboxKit.GetMaterial("Piece_Fan", FanColor);
            Material light = GreyboxKit.GetMaterial("Piece_Light", new Color(0.95f, 0.97f, 1f));
            WorldItem doorKit = BuildPrefab(ItemIds.TeamDoor, new Vector3(0.6f, 0.6f, 0.15f), wood);
            WorldItem iceKit = BuildPrefab(ItemIds.SlipperyFloor, new Vector3(0.7f, 0.06f, 0.7f), ice);
            WorldItem springKit = BuildPrefab(ItemIds.Trampoline, new Vector3(0.6f, 0.2f, 0.6f), spring);
            WorldItem fanKit = BuildPrefab(ItemIds.Fan, new Vector3(0.45f, 0.5f, 0.3f), metal);
            Material glass = GreyboxKit.GetTransparentMaterial("Piece_Glass", GlassColor);
            Material rope = GreyboxKit.GetMaterial("Piece_Rope", RopeColor);
            WorldItem bellKit = BuildPrefab(ItemIds.GlassBell, new Vector3(0.5f, 0.6f, 0.5f), glass);
            WorldItem netKit = BuildPrefab(ItemIds.SafetyNet, new Vector3(0.6f, 0.3f, 0.3f), rope);
            System.IO.Directory.CreateDirectory(PieceDir);
            Material trim = GreyboxKit.GetMaterial("Piece_TeamTrim", Color.white);
            Structure plankPiece = BuildPiece(StructureKind.Plank, wood, trim);
            Structure wallPiece = BuildPiece(StructureKind.StoneWall, stone, trim);
            Structure platformPiece = BuildPiece(StructureKind.Platform, wood, trim);
            Structure rampPiece = BuildPiece(StructureKind.Ramp, wood, trim);
            Structure doorPiece = BuildPiece(StructureKind.TeamDoor, wood, trim, go => go.AddComponent<TeamDoor>());
            Structure icePiece = BuildPiece(StructureKind.SlipperyFloor, ice, trim, go => SetMaterial(go.AddComponent<SlipperyFloor>(), "chevronMaterial", light));
            Structure springPiece = BuildPiece(StructureKind.Trampoline, spring, trim, go => go.AddComponent<Trampoline>());
            Structure bellPiece = BuildPiece(StructureKind.GlassBell, glass, trim);
            Structure netPiece = BuildPiece(StructureKind.SafetyNet, rope, trim);
            Structure fanPiece = BuildPiece(StructureKind.Fan, metal, trim, go => SetMaterial(go.AddComponent<Fan>(), "bladeMaterial", light));
            WorldItem gold = BuildPrefab(ItemIds.Gold, new Vector3(0.3f, 0.3f, 0.07f), GreyboxKit.GetMaterial("Item_Gold", GoldColor));

            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ItemCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.SetEntries(new[]
            {
                new ItemCatalog.Entry { itemId = ItemIds.Crate, prefab = crate, iconColor = CrateColor },
                new ItemCatalog.Entry { itemId = ItemIds.Plank, prefab = plank, iconColor = PlankColor, structure = plankPiece },
                new ItemCatalog.Entry { itemId = ItemIds.StoneWall, prefab = wallKit, iconColor = StoneColor, structure = wallPiece },
                new ItemCatalog.Entry { itemId = ItemIds.Platform, prefab = platformKit, iconColor = PlankColor, structure = platformPiece },
                new ItemCatalog.Entry { itemId = ItemIds.Ramp, prefab = rampKit, iconColor = PlankColor, structure = rampPiece },
                new ItemCatalog.Entry { itemId = ItemIds.TeamDoor, prefab = doorKit, iconColor = PlankColor, structure = doorPiece },
                new ItemCatalog.Entry { itemId = ItemIds.SlipperyFloor, prefab = iceKit, iconColor = IceColor, structure = icePiece },
                new ItemCatalog.Entry { itemId = ItemIds.Trampoline, prefab = springKit, iconColor = SpringColor, structure = springPiece },
                new ItemCatalog.Entry { itemId = ItemIds.Fan, prefab = fanKit, iconColor = FanColor, structure = fanPiece },
                new ItemCatalog.Entry { itemId = ItemIds.GlassBell, prefab = bellKit, iconColor = new Color(0.75f, 0.92f, 1f), structure = bellPiece },
                new ItemCatalog.Entry { itemId = ItemIds.SafetyNet, prefab = netKit, iconColor = RopeColor, structure = netPiece },
                new ItemCatalog.Entry { itemId = ItemIds.Brick, prefab = brick, iconColor = BrickColor },
                new ItemCatalog.Entry { itemId = ItemIds.Pickaxe, prefab = pickaxe, iconColor = PickaxeColor },
                new ItemCatalog.Entry { itemId = ItemIds.Bat, prefab = bat, iconColor = BatColor },
                new ItemCatalog.Entry { itemId = ItemIds.Mallet, prefab = mallet, iconColor = MalletColor },
                new ItemCatalog.Entry { itemId = ItemIds.Bow, prefab = bow, iconColor = BowColor },
                new ItemCatalog.Entry { itemId = ItemIds.Arrow, prefab = arrows, iconColor = ArrowColor },
                new ItemCatalog.Entry { itemId = ItemIds.Gold, prefab = gold, iconColor = GoldColor },
                new ItemCatalog.Entry { itemId = ItemIds.Bomb, prefab = bomb, iconColor = BombColor },
                new ItemCatalog.Entry { itemId = ItemIds.BowlingBall, prefab = bowling, iconColor = BowlingColor },
                new ItemCatalog.Entry { itemId = ItemIds.Magnet, prefab = magnet, iconColor = MagnetColor },
                new ItemCatalog.Entry { itemId = ItemIds.SwapBall, prefab = swap, iconColor = SwapColor },
            });
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        private const string PieceDir = GreyboxKit.Root + "/Prefabs/Pieces";

        // A placed piece: no physics body, no moving transform; its shape comes from balance.json (Structure).
        private static Structure BuildPiece(StructureKind kind, Material mat, Material trim, System.Action<GameObject> extra = null)
        {
            var root = new GameObject($"Piece_{kind}");
            var piece = root.AddComponent<Structure>();
            extra?.Invoke(root);
            var so = new SerializedObject(piece);
            so.FindProperty("kind").enumValueIndex = (int)kind;
            so.FindProperty("material").objectReferenceValue = mat;
            so.FindProperty("trimMaterial").objectReferenceValue = trim;
            so.FindProperty("blueSign").objectReferenceValue = TeamSigns.SignMesh(Core.Match.Team.Blue, trim);
            so.FindProperty("orangeSign").objectReferenceValue = TeamSigns.SignMesh(Core.Match.Team.Orange, trim);
            so.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<FishNet.Object.NetworkObject>();
            root.AddComponent<BustWars.Game.Network.NetworkStructure>();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PieceDir}/Piece_{kind}.prefab");
            Object.DestroyImmediate(root);
            GreyboxKit.ReserializePrefab(prefab);
            return prefab.GetComponent<Structure>();
        }

        private static void SetMaterial(Object component, string field, Material mat)
        {
            var so = new SerializedObject(component);
            so.FindProperty(field).objectReferenceValue = mat;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // The flying arrow: a thin shaft with a light head, moved by the host (M3 step 2).
        private static void BuildArrowProjectile()
        {
            var root = new GameObject("Arrow_Projectile");
            var body = root.AddComponent<Rigidbody>();
            body.mass = 0.1f;
            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(0.06f, 0.06f, 0.8f);
            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(shaft.GetComponent<BoxCollider>());
            shaft.name = "Shaft";
            shaft.transform.SetParent(root.transform, false);
            shaft.transform.localScale = new Vector3(0.03f, 0.03f, 0.8f);
            shaft.GetComponent<Renderer>().sharedMaterial = GreyboxKit.GetMaterial("Item_Arrow", ArrowColor);
            var tip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(tip.GetComponent<BoxCollider>());
            tip.name = "Tip";
            tip.transform.SetParent(root.transform, false);
            tip.transform.localPosition = new Vector3(0f, 0f, 0.4f);
            tip.transform.localScale = new Vector3(0.07f, 0.07f, 0.1f);
            tip.GetComponent<Renderer>().sharedMaterial = GreyboxKit.GetMaterial("Item_Pickaxe", PickaxeColor);
            root.AddComponent<BustWars.Game.Combat.Arrow>();
            GreyboxKit.AddHostDrivenNetworking(root);
            root.AddComponent<BustWars.Game.Network.NetworkArrow>();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ArrowProjectilePath);
            Object.DestroyImmediate(root);
            GreyboxKit.ReserializePrefab(prefab);
        }

        private static WorldItem BuildPrefab(string itemId, Vector3 size, Material mat, bool sphere = false,
            System.Action<GameObject> extra = null)
        {
            var root = new GameObject($"Item_{itemId}");
            var body = root.AddComponent<Rigidbody>();
            body.mass = 5f; // replaced at runtime by balance.json (items)
            if (sphere) root.AddComponent<SphereCollider>().radius = size.x * 0.5f;
            else root.AddComponent<BoxCollider>().size = size;

            var visual = GameObject.CreatePrimitive(sphere ? PrimitiveType.Sphere : PrimitiveType.Cube);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.name = "Visual";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = size;
            visual.GetComponent<Renderer>().sharedMaterial = mat;

            var trailGo = new GameObject("ThrowTrail");
            trailGo.transform.SetParent(root.transform, false);
            var trail = trailGo.AddComponent<TrailRenderer>();
            trail.time = 0.2f;
            trail.widthCurve = AnimationCurve.Linear(0f, Mathf.Min(size.x, size.y) * 0.8f, 1f, 0f);
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.45f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = gradient;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            if (pipeline != null) trail.sharedMaterial = pipeline.defaultParticleMaterial;

            var item = root.AddComponent<WorldItem>();
            GreyboxKit.AddHostDrivenNetworking(root);
            root.AddComponent<BustWars.Game.Network.NetworkItem>();
            var so = new SerializedObject(item);
            so.FindProperty("itemId").stringValue = itemId;
            so.FindProperty("throwTrail").objectReferenceValue = trail;
            so.ApplyModifiedPropertiesWithoutUndo();
            extra?.Invoke(root);

            string path = $"{PrefabDir}/Item_{itemId}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            GreyboxKit.ReserializePrefab(prefab);
            return prefab.GetComponent<WorldItem>();
        }
    }
}
