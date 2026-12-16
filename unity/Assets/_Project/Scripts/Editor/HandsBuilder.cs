using System.Collections.Generic;
using BustWars.Core.Inventory;
using BustWars.Game.Combat;
using BustWars.Game.Feel;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BustWars.Editor
{
    /// <summary>The player's hands: objects at hand size, first-person arms and how each object is held; also the shapes of the hit effects.</summary>
    public static class HandsBuilder
    {
        private static readonly Vector3 Forward = new Vector3(90f, 0f, 0f); // turns +Y shapes along +Z

        /// <summary>Everything that shows in hand.</summary>
        public static readonly string[] HeldIds =
        {
            ItemIds.Pickaxe, ItemIds.Bat, ItemIds.Mallet, ItemIds.Bow, ItemIds.Arrow, ItemIds.Crate, ItemIds.Plank, ItemIds.Brick,
            ItemIds.Gold, ItemIds.Bomb, ItemIds.BowlingBall, ItemIds.Magnet, ItemIds.SwapBall, ItemIds.StoneWall, ItemIds.Platform,
            ItemIds.Ramp, ItemIds.TeamDoor, ItemIds.SlipperyFloor, ItemIds.Trampoline, ItemIds.Fan, ItemIds.GlassBell, ItemIds.SafetyNet
        };

        public static bool IsTwoHanded(string id) =>
            id == ItemIds.Crate || id == ItemIds.BowlingBall || ItemIds.IsPlaceable(id);

        // ---- Objects ----

        /// <summary>An object at hand size, held at the origin; tools point up (+Y), their working side forward.</summary>
        public static GameObject BuildHeld(string id, Transform pivot)
        {
            var root = new GameObject("Held_" + id);
            root.transform.SetParent(pivot, false);
            Transform model = ItemModels.Make(id, true).Build(root.transform, "Model", "Item_" + id).transform;
            Vector3 scale, grip = Vector3.zero, euler = Vector3.zero;
            switch (id)
            {
                case ItemIds.Bat: scale = Vector3.one * 0.6f; grip = new Vector3(0f, -0.42f, 0f); break;
                case ItemIds.Mallet: scale = new Vector3(0.48f, 0.56f, 0.48f); grip = new Vector3(0f, -0.5f, 0f); euler = new Vector3(0f, 90f, 0f); break;
                case ItemIds.Pickaxe: scale = Vector3.one * 0.6f; grip = new Vector3(0f, -0.5f, 0f); euler = new Vector3(0f, 90f, 0f); break;
                case ItemIds.Bow:
                    // The string upright, the wood in front, less round than in the picture.
                    scale = new Vector3(0.65f, 0.34f, 0.65f);
                    grip = new Vector3(0f, 0.46f, 0f);
                    euler = Quaternion.LookRotation(Vector3.right, Vector3.forward).eulerAngles;
                    AddBowString(root);
                    break;
                case ItemIds.Arrow: scale = Vector3.one * 0.5f; grip = new Vector3(0f, -0.2f, 0f); break;
                case ItemIds.Crate: scale = Vector3.one * 0.34f; break;
                case ItemIds.Plank: scale = Vector3.one * 0.36f; euler = new Vector3(0f, 12f, 0f); break;
                case ItemIds.Brick: scale = Vector3.one * 0.42f; euler = new Vector3(0f, 70f, 0f); break;
                case ItemIds.Gold: scale = Vector3.one * 0.17f; grip = new Vector3(0f, -0.6f, 0f); euler = new Vector3(0f, 20f, 0f); break;
                case ItemIds.Bomb: scale = Vector3.one * 0.34f; grip = new Vector3(0f, -0.5f, 0f); break;
                case ItemIds.SwapBall: scale = Vector3.one * 0.28f; grip = new Vector3(0f, -0.5f, 0f); break;
                case ItemIds.BowlingBall: scale = Vector3.one * 0.36f; euler = new Vector3(0f, 180f, 0f); break;
                case ItemIds.Magnet: scale = Vector3.one * 0.42f; grip = new Vector3(0f, 0.36f, 0f); euler = new Vector3(180f, 0f, 0f); break;
                default: scale = Vector3.one * 0.34f; euler = new Vector3(0f, -18f, 0f); break;
            }
            model.localScale = scale;
            model.localRotation = Quaternion.Euler(euler);
            model.localPosition = -(model.localRotation * Vector3.Scale(scale, grip));
            model.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            if (id == ItemIds.Bat) AddTrail(root, new Vector3(0f, 0.55f, 0f), 0.3f);
            if (id == ItemIds.Mallet) AddTrail(root, new Vector3(0f, 0.49f, 0f), 0.32f);
            if (id == ItemIds.Pickaxe) AddTrail(root, new Vector3(0f, 0.55f, 0.25f), 0.14f);
            root.SetActive(false);
            return root;
        }

        private static void AddTrail(GameObject root, Vector3 tip, float width)
        {
            var trail = new GameObject("SwingTrail").AddComponent<TrailRenderer>();
            trail.transform.SetParent(root.transform, false);
            trail.transform.localPosition = tip;
            trail.time = 0.1f;
            trail.minVertexDistance = 0.02f;
            trail.widthCurve = AnimationCurve.Linear(0f, width, 1f, width * 0.2f);
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.4f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = gradient;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.emitting = false;
            trail.sharedMaterial = FxMaterial("Fx_Flat", 0f, 0f);
        }

        private static void AddBowString(GameObject root)
        {
            const float half = 0.42f, rest = -0.22f;
            var line = new GameObject("String").AddComponent<LineRenderer>();
            line.transform.SetParent(root.transform, false);
            line.useWorldSpace = false;
            line.positionCount = 3;
            line.SetPositions(new[] { new Vector3(0f, half, rest), new Vector3(0f, 0f, rest), new Vector3(0f, -half, rest) });
            line.widthMultiplier = 0.012f;
            line.sharedMaterial = GreyboxKit.GetMaterial("Item_Arrow", ItemPrefabBuilder.ArrowColor);
            line.shadowCastingMode = ShadowCastingMode.Off;

            Material wood = GreyboxKit.GetMaterial("Item_Bat", ItemPrefabBuilder.BatColor), metal = GreyboxKit.GetMaterial("Item_Pickaxe", ItemPrefabBuilder.PickaxeColor);
            Material red = GreyboxKit.GetMaterial("Item_Magnet", ItemPrefabBuilder.MagnetColor);
            Renderer arrow = new LowPolyModel()
                .Frustum(wood, new Vector3(0f, 0f, 0.35f), 0.011f, 0.011f, 0.7f, 8, Forward)
                .Frustum(metal, new Vector3(0f, 0f, 0.74f), 0.032f, 0f, 0.1f, 4, Forward)
                .Box(red, new Vector3(0f, 0f, 0.09f), new Vector3(0.075f, 0.006f, 0.12f), default, 0f)
                .Box(red, new Vector3(0f, 0f, 0.09f), new Vector3(0.006f, 0.075f, 0.12f), default, 0f)
                .Build(root.transform, "Arrow", "Held_NockedArrow", new Vector3(0.02f, 0.02f, rest));
            arrow.shadowCastingMode = ShadowCastingMode.Off;
            var bow = root.AddComponent<BowString>();
            GreyboxKit.SetRef(bow, "line", line);
            GreyboxKit.SetRef(bow, "arrow", arrow.transform);
        }

        // ---- Arms ----

        /// <summary>The first-person rig under the camera. Returns the arms' renderers: they wear the team's color.</summary>
        public static List<Renderer> BuildFirstPerson(Transform camera, Material cloth, out Transform pivot, out FirstPersonHands hands)
        {
            var root = new GameObject("Hands").transform;
            root.SetParent(camera, false);
            pivot = new GameObject("HeldFirstPerson").transform;
            pivot.SetParent(root, false);
            hands = root.gameObject.AddComponent<FirstPersonHands>();
            var renderers = new List<Renderer>();
            var forearms = new List<Object>();
            var fists = new List<Object>();
            var palms = new List<Object>();
            for (int side = 1; side >= -1; side -= 2)
            {
                var arm = new GameObject(side > 0 ? "RightArm" : "LeftArm").transform;
                arm.SetParent(root, false);
                var hand = new GameObject("Hand").transform;
                hand.SetParent(arm, false);
                hand.localScale = new Vector3(side, 1f, 1f);
                Renderer forearm = Forearm(cloth).Build(arm, "Forearm", "Hand_Forearm");
                Renderer fist = Fist().Build(hand, "Fist", "Hand_Fist");
                Renderer palm = Palm().Build(hand, "Palm", "Hand_Palm");
                foreach (Renderer r in new[] { forearm, fist, palm })
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    renderers.Add(r);
                }
                palm.gameObject.SetActive(false);
                forearms.Add(forearm.transform);
                fists.Add(fist.gameObject);
                palms.Add(palm.gameObject);
                GreyboxKit.SetRef(hands, side > 0 ? "rightArm" : "leftArm", arm);
            }
            GreyboxKit.SetRef(hands, "pivot", pivot);
            var so = new SerializedObject(hands);
            SetArray(so.FindProperty("forearms"), forearms);
            SetArray(so.FindProperty("fists"), fists);
            SetArray(so.FindProperty("palms"), palms);
            WritePoses(so.FindProperty("poses"));
            so.ApplyModifiedPropertiesWithoutUndo();
            return renderers;
        }

        /// <summary>The replay of a fall has its own camera: it must not see two arms floating at the player's eyes.</summary>
        public static void HideFromReplays(Transform root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = LayerMask.NameToLayer(FirstPersonHands.Layer);
        }

        private static Material Skin => GreyboxKit.GetMaterial("Legion_Skin", new Color(0.95f, 0.89f, 0.78f));

        private static LowPolyModel Forearm(Material cloth)
        {
            Material leather = GreyboxKit.GetMaterial("Legion_Leather", new Color(0.42f, 0.26f, 0.15f));
            Material metal = GreyboxKit.GetMaterial("Legion_Metal", new Color(0.73f, 0.75f, 0.79f));
            return new LowPolyModel()
                .Frustum(Skin, new Vector3(0f, 0f, -0.06f), 0.042f, 0.038f, 0.06f, 10, Forward)
                .Frustum(leather, new Vector3(0f, 0f, -0.12f), 0.06f, 0.052f, 0.09f, 10, Forward)
                .Frustum(metal, new Vector3(0f, 0f, -0.078f), 0.057f, 0.056f, 0.014f, 10, Forward)
                .Frustum(metal, new Vector3(0f, 0f, -0.163f), 0.065f, 0.064f, 0.014f, 10, Forward)
                .Frustum(cloth, new Vector3(0f, 0f, -0.39f), 0.12f, 0.076f, 0.44f, 12, Forward);
        }

        // Right hand closed around a handle along Y.
        private static LowPolyModel Fist()
        {
            var m = new LowPolyModel().Box(Skin, new Vector3(0.012f, 0f, -0.012f), new Vector3(0.085f, 0.115f, 0.09f), default, 0.028f);
            for (int i = 0; i < 4; i++)
                m.Box(Skin, new Vector3(-0.008f, 0.043f - i * 0.0285f, 0.04f), new Vector3(0.09f, 0.0265f, 0.044f), new Vector3(0f, -6f, 0f), 0.011f);
            return m.Box(Skin, new Vector3(-0.042f, 0.036f, 0.012f), new Vector3(0.034f, 0.034f, 0.09f), new Vector3(8f, 18f, 0f), 0.013f);
        }

        // Right hand flat, palm up, under something.
        private static LowPolyModel Palm()
        {
            var m = new LowPolyModel().Box(Skin, new Vector3(0f, -0.022f, 0.01f), new Vector3(0.105f, 0.04f, 0.11f), default, 0.017f);
            for (int i = 0; i < 4; i++)
                m.Box(Skin, new Vector3(0.039f - i * 0.026f, -0.012f, 0.1f), new Vector3(0.024f, 0.027f, 0.085f), new Vector3(-16f, 0f, 0f), 0.01f);
            return m.Box(Skin, new Vector3(-0.066f, -0.008f, 0.02f), new Vector3(0.03f, 0.03f, 0.08f), new Vector3(-14f, -24f, 0f), 0.011f);
        }

        // ---- Poses (tuned on captures at a 90 degree view; adjustable in the inspector) ----

        private static void WritePoses(SerializedProperty list)
        {
            var poses = new List<HandPose>
            {
                // First: bare hands, and anything without its own pose.
                new HandPose
                {
                    position = new Vector3(0f, -0.4f, 0.55f), rightGrip = new Vector3(0.33f, 0f, 0f), leftGrip = new Vector3(-0.33f, -0.02f, 0f), leftHand = true,
                    raisedMove = new Vector3(0.05f, 0.02f, -0.12f), struckMove = new Vector3(-0.24f, 0.26f, 0.4f)
                },
                Tool(ItemIds.Pickaxe, new Vector3(0.36f, -0.36f, 0.56f), new Vector3(12f, -12f, 4f), false,
                    new Vector3(0.02f, 0.2f, -0.08f), new Vector3(-45f, 0f, -12f), new Vector3(-0.2f, 0.1f, 0.2f), new Vector3(72f, -14f, 14f)),
                Tool(ItemIds.Bat, new Vector3(0.36f, -0.36f, 0.56f), new Vector3(14f, -10f, -6f), false,
                    new Vector3(0.14f, 0.14f, -0.06f), new Vector3(-18f, 0f, -62f), new Vector3(-0.42f, 0.12f, 0.16f), new Vector3(66f, 0f, 62f)),
                Tool(ItemIds.Mallet, new Vector3(0.38f, -0.42f, 0.6f), new Vector3(16f, -14f, -4f), true,
                    new Vector3(-0.02f, 0.3f, -0.08f), new Vector3(-58f, 0f, -8f), new Vector3(-0.22f, 0.12f, 0.2f), new Vector3(78f, -8f, 8f)),
                new HandPose
                {
                    itemId = ItemIds.Bow, position = new Vector3(0f, -0.28f, 0.84f), euler = new Vector3(0f, -4f, -32f), leftHand = true,
                    raisedMove = Vector3.zero, struckMove = new Vector3(0f, 0.02f, 0.05f), struckEuler = new Vector3(-5f, 0f, 0f)
                },
                Small(ItemIds.Arrow, new Vector3(0.34f, -0.36f, 0.56f), new Vector3(24f, -8f, -8f), false),
                Small(ItemIds.Brick, new Vector3(0.34f, -0.3f, 0.56f), Vector3.zero, true, 0.055f),
                Small(ItemIds.Gold, new Vector3(0.34f, -0.36f, 0.56f), Vector3.zero, true),
                Small(ItemIds.Bomb, new Vector3(0.36f, -0.4f, 0.6f), Vector3.zero, true),
                Small(ItemIds.SwapBall, new Vector3(0.35f, -0.37f, 0.58f), Vector3.zero, true),
                Small(ItemIds.Magnet, new Vector3(0.35f, -0.37f, 0.58f), new Vector3(35f, -8f, 0f), false),
                Carried(ItemIds.Crate, 0.08f, 0.19f, -0.4f),
                Carried(ItemIds.BowlingBall, 0.09f, 0.18f, -0.4f),
                Carried(ItemIds.Plank, 0.03f, 0.2f, -0.4f),
            };
            foreach (string id in HeldIds)
                if (!poses.Exists(p => p.itemId == id)) poses.Add(Carried(id, 0.18f, 0.15f, -0.48f));

            list.arraySize = poses.Count;
            for (int i = 0; i < poses.Count; i++) list.GetArrayElementAtIndex(i).boxedValue = poses[i];
        }

        private static HandPose Tool(string id, Vector3 at, Vector3 euler, bool leftHand, Vector3 raisedMove, Vector3 raisedEuler, Vector3 struckMove, Vector3 struckEuler) =>
            new HandPose
            {
                itemId = id, position = at, euler = euler, leftHand = leftHand, leftGrip = new Vector3(0f, -0.15f, 0f),
                raisedMove = raisedMove, raisedEuler = raisedEuler, struckMove = struckMove, struckEuler = struckEuler
            };

        private static HandPose Small(string id, Vector3 at, Vector3 euler, bool open, float below = 0f) => new HandPose
        {
            itemId = id, position = at, euler = euler, openHands = open, rightGrip = Vector3.down * below, leftGrip = Vector3.zero,
            raisedMove = new Vector3(0.06f, 0.16f, -0.16f), raisedEuler = new Vector3(-28f, 0f, -8f),
            struckMove = new Vector3(-0.16f, 0.2f, 0.3f), struckEuler = new Vector3(38f, 0f, 0f)
        };

        private static HandPose Carried(string id, float below, float apart, float height) => new HandPose
        {
            itemId = id, position = new Vector3(0.05f, height + below * 0.5f, 0.62f), euler = new Vector3(6f, 0f, 0f), openHands = true, leftHand = true,
            rightGrip = new Vector3(apart, -below, -0.02f), leftGrip = new Vector3(-apart, -below, -0.02f),
            raisedMove = new Vector3(0f, 0.16f, -0.14f), raisedEuler = new Vector3(-24f, 0f, 0f),
            struckMove = new Vector3(0f, 0.16f, 0.26f), struckEuler = new Vector3(24f, 0f, 0f)
        };

        // ---- Hit effects ----

        public static void SetUpImpactFx(ImpactFx fx)
        {
            Material solid = FxMaterial("Fx_Solid", 1f, 1f);
            GreyboxKit.SetRef(fx, "solid", solid);
            GreyboxKit.SetRef(fx, "flat", FxMaterial("Fx_Flat", 0f, 0f));
            GreyboxKit.SetRef(fx, "chip", Shape("Fx_Chip", new LowPolyModel()
                .Frustum(solid, new Vector3(0f, 0.05f, 0f), 0.5f, 0.28f, 0.45f, 5, new Vector3(0f, 0f, 12f), new Vector3(1f, 1f, 0.7f))));
            GreyboxKit.SetRef(fx, "puff", Shape("Fx_Puff", new LowPolyModel()
                .Ball(solid, Vector3.zero, Vector3.one * 0.42f, 8, 4)
                .Ball(solid, new Vector3(0.26f, 0.14f, 0.1f), Vector3.one * 0.27f, 8, 3)
                .Ball(solid, new Vector3(-0.22f, 0.2f, -0.12f), Vector3.one * 0.25f, 8, 3)));
            GreyboxKit.SetRef(fx, "ring", Shape("Fx_Ring", new LowPolyModel().Ring(solid, Vector3.zero, 0.84f, 1f, 32)));
            GreyboxKit.SetRef(fx, "star", Star());
        }

        private static Mesh Shape(string name, LowPolyModel model)
        {
            Renderer r = model.Build(null, name, name);
            Mesh mesh = r.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(r.gameObject);
            return mesh;
        }

        // A flat star with uneven points.
        private static Mesh Star()
        {
            const int points = 9;
            string path = $"{GreyboxKit.Root}/Meshes/Fx_Star.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh { name = "Fx_Star" };
            else mesh.Clear(false);
            var at = new List<Vector3> { Vector3.zero };
            var normals = new List<Vector3> { Vector3.back };
            var triangles = new List<int>();
            for (int i = 0; i < points * 2; i++)
            {
                float a = i * Mathf.PI / points, r = i % 2 == 1 ? 0.2f : (i % 4 == 0 ? 0.5f : 0.36f);
                at.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r);
                normals.Add(Vector3.back);
                triangles.AddRange(new[] { 0, (i + 1) % (points * 2) + 1, i + 1 });
            }
            mesh.SetVertices(at);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Material FxMaterial(string name, float lit, float solid)
        {
            string path = $"{GreyboxKit.Root}/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("BustWars/Fx"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetFloat("_Lit", lit);
            mat.SetFloat("_ZWrite", solid);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SetArray(SerializedProperty list, List<Object> values)
        {
            list.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
