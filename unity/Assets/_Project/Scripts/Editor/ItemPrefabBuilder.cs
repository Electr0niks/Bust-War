using BustWars.Core.Inventory;
using BustWars.Game.Inventory;
using UnityEditor;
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

        public static ItemCatalog BuildAll()
        {
            System.IO.Directory.CreateDirectory(PrefabDir);
            System.IO.Directory.CreateDirectory(GreyboxKit.Root + "/Data");

            WorldItem crate = BuildPrefab(ItemIds.Crate, new Vector3(0.8f, 0.8f, 0.8f), GreyboxKit.GetMaterial("Item_Crate", CrateColor));
            WorldItem plank = BuildPrefab(ItemIds.Plank, new Vector3(0.4f, 0.1f, 2f), GreyboxKit.GetMaterial("Item_Plank", PlankColor));
            WorldItem brick = BuildPrefab(ItemIds.Brick, new Vector3(0.4f, 0.2f, 0.25f), GreyboxKit.GetMaterial("Item_Brick", BrickColor));

            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ItemCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.SetEntries(new[]
            {
                new ItemCatalog.Entry { itemId = ItemIds.Crate, prefab = crate, iconColor = CrateColor },
                new ItemCatalog.Entry { itemId = ItemIds.Plank, prefab = plank, iconColor = PlankColor },
                new ItemCatalog.Entry { itemId = ItemIds.Brick, prefab = brick, iconColor = BrickColor },
            });
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        private static WorldItem BuildPrefab(string itemId, Vector3 size, Material mat)
        {
            var root = new GameObject($"Item_{itemId}");
            var body = root.AddComponent<Rigidbody>();
            body.mass = 5f; // replaced at runtime by balance.json (items)
            var box = root.AddComponent<BoxCollider>();
            box.size = size;

            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(visual.GetComponent<BoxCollider>());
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

            string path = $"{PrefabDir}/Item_{itemId}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            GreyboxKit.ReserializePrefab(prefab);
            return prefab.GetComponent<WorldItem>();
        }
    }
}
