using BustWars.Core.Inventory;
using BustWars.Game.Bust;
using BustWars.Game.Combat;
using BustWars.Game.Inventory;
using UnityEditor;
using UnityEngine;

namespace BustWars.Editor
{
    /// <summary>Greybox gameplay props of M1: busts, training dummy and piles of items.</summary>
    public static class PropBuilder
    {
        /// <summary>
        /// Bust standing on a pedestal top: shoulders (base zone) and head (top zone), about 4.5 m tall in all
        /// with the pedestal. The root is the tilt pivot, at the bottom of the shoulders.
        /// </summary>
        public static BustController CreateBust(Transform parent, string name, Vector3 pedestalTop, Material marble, Material team)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pedestalTop;
            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.mass = 400f;
            var bust = root.AddComponent<BustController>();
            GreyboxKit.AddHostDrivenNetworking(root);
            root.AddComponent<BustWars.Game.Network.NetworkBust>();

            // Shoulders slightly wider than the 3 m pedestal: a player on the ground can lean on them to push.
            // Invisible hit zones; BustusBuilder adds what is seen.
            Part(root.transform, bust, "Shoulders", PrimitiveType.Cube, new Vector3(0f, 0.8f, 0f), new Vector3(3.6f, 1.6f, 3.4f), BustZone.Base);
            Part(root.transform, bust, "Neck", PrimitiveType.Cylinder, new Vector3(0f, 1.8f, 0f), new Vector3(0.7f, 0.25f, 0.7f), BustZone.Top);
            Part(root.transform, bust, "Head", PrimitiveType.Sphere, new Vector3(0f, 2.75f, 0f), new Vector3(1.6f, 1.8f, 1.6f), BustZone.Top);
            // He looks at the middle of the map, where the trouble comes from.
            BustusBuilder.AddModel(root, marble, team, pedestalTop.x < 0f ? "Blue" : "Orange", pedestalTop.x < 0f ? 90f : -90f);
            return bust;
        }

        private static void Part(Transform parent, BustController bust, string name, PrimitiveType type, Vector3 pos, Vector3 scale, BustZone zone)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(go.GetComponent<MeshFilter>());
            var hitZone = go.AddComponent<BustHitZone>();
            var so = new SerializedObject(hitZone);
            so.FindProperty("zone").enumValueIndex = (int)zone;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Capsule-shaped training dummy standing with its feet at the given point.</summary>
        public static TrainingDummy CreateDummy(Transform parent, Vector3 feet, Material bodyMat, Material darkMat)
        {
            var root = new GameObject("TrainingDummy");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = feet;
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = 1.8f;
            capsule.radius = 0.35f;
            capsule.center = new Vector3(0f, 0.9f, 0f);
            // No friction: its push is driven by speed, and it must not stick to walls.
            capsule.sharedMaterial = NoFriction();
            var body = root.AddComponent<Rigidbody>();
            body.mass = 70f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            root.AddComponent<Ragdoll>();
            var dummy = root.AddComponent<TrainingDummy>();
            GreyboxKit.AddHostDrivenNetworking(root);
            root.AddComponent<BustWars.Game.Network.NetworkDummy>();

            LegionnaireBuilder.Build(root.transform, "LegionDummy_", bodyMat, darkMat); // a recruit without a team
            return dummy;
        }

        private static PhysicsMaterial NoFriction()
        {
            const string path = GreyboxKit.Root + "/Data/NoFriction.asset";
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (mat != null) return mat;
            System.IO.Directory.CreateDirectory(GreyboxKit.Root + "/Data");
            mat = new PhysicsMaterial("NoFriction")
            {
                dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum,
            };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>A neat pile: crates in a 2-high block, planks and bricks in rows next to it.</summary>
        public static void CreatePile(Transform parent, string name, ItemCatalog catalog, Vector3 corner, int crates, int planks, int bricks,
            bool mirrored = false)
        {
            float side = mirrored ? -1f : 1f; // the other base gets the same pile, seen in a mirror
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            for (int i = 0; i < crates; i++)
                Place(root, catalog, ItemIds.Crate, corner + new Vector3(side * (i / 2 % 3) * 0.9f, 0.41f + (i % 2) * 0.82f, (i / 6) * 0.9f));
            for (int i = 0; i < planks; i++)
                Place(root, catalog, ItemIds.Plank, corner + new Vector3(side * (3f + (i % 3) * 0.5f), 0.06f + (i / 3) * 0.11f, 1f));
            for (int i = 0; i < bricks; i++)
                Place(root, catalog, ItemIds.Brick, corner + new Vector3(side * (5f + (i % 3) * 0.45f), 0.11f + (i / 3) * 0.21f, 0f));
        }

        private static void Place(Transform parent, ItemCatalog catalog, string itemId, Vector3 position)
        {
            if (!catalog.TryGet(itemId, out ItemCatalog.Entry entry)) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(entry.prefab.gameObject, parent);
            go.transform.position = position;
        }
    }
}
