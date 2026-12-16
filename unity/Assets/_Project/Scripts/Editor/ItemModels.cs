using BustWars.Core.Inventory;
using BustWars.Core.Match;
using UnityEngine;

namespace BustWars.Editor
{
    /// <summary>One recognizable little model per item and team upgrade, drawn for the pictures of the interface;
    /// the same ones are held in hand and lie on the ground.</summary>
    public static class ItemModels
    {
        public const string Heart = "heart";

        /// <summary>Everything that has a picture.</summary>
        public static string[] Ids() => new[]
        {
            ItemIds.Gold, ItemIds.Arrow, ItemIds.Brick, ItemIds.Crate, ItemIds.Plank, ItemIds.Fan, ItemIds.StoneWall, ItemIds.TeamDoor,
            ItemIds.SlipperyFloor, ItemIds.Trampoline, ItemIds.GlassBell, ItemIds.SafetyNet, ItemIds.Platform, ItemIds.Ramp,
            ItemIds.Bat, ItemIds.Mallet, ItemIds.Pickaxe, ItemIds.Bow, ItemIds.Bomb, ItemIds.BowlingBall, ItemIds.Magnet, ItemIds.SwapBall,
            "baseGenUpgrade", "reinforcedPedestal", Heart
        };

        // Long things lie across the picture, along its rising diagonal.
        private static readonly Vector3 Across = new Vector3(0f, 0f, -45f);

        /// <summary>For a picture: long things lie across it, with everything that tells them apart. Held: upright, as in a hand.</summary>
        public static LowPolyModel Make(string id, bool held = false)
        {
            Material wood = GreyboxKit.GetMaterial("Item_Bat", ItemPrefabBuilder.BatColor);
            Material darkWood = GreyboxKit.GetMaterial("Item_Mallet", ItemPrefabBuilder.MalletColor);
            Material plank = GreyboxKit.GetMaterial("Item_Plank", ItemPrefabBuilder.PlankColor);
            Material metal = GreyboxKit.GetMaterial("Item_Pickaxe", ItemPrefabBuilder.PickaxeColor);
            Material light = GreyboxKit.GetMaterial("Item_Arrow", ItemPrefabBuilder.ArrowColor);
            Material gold = GreyboxKit.GetMaterial("Item_Gold", ItemPrefabBuilder.GoldColor);
            Material stone = GreyboxKit.GetMaterial("Item_Stone", ItemPrefabBuilder.StoneColor);
            Material red = GreyboxKit.GetMaterial("Item_Magnet", ItemPrefabBuilder.MagnetColor);
            Material black = GreyboxKit.GetMaterial("Item_Bomb", ItemPrefabBuilder.BombColor);
            var flat = new Vector3(90f, 0f, 0f);
            var m = new LowPolyModel();
            switch (id)
            {
                case ItemIds.Gold:
                    return m.Frustum(gold, Vector3.zero, 0.5f, 0.5f, 0.16f, 20, flat)
                        .Arc(gold, new Vector3(0f, 0f, -0.08f), 0.42f, 0.05f, 360f, 20, 5)
                        .Box(gold, new Vector3(0f, 0f, -0.09f), new Vector3(0.26f, 0.26f, 0.06f), new Vector3(0f, 0f, 45f), 0.02f);
                case ItemIds.Arrow:
                    m.Place = Turn(Across, held);
                    for (int i = -1; i <= 1; i++)
                    {
                        float x = i * 0.2f, y = i == 0 ? 0.08f : -0.04f;
                        m.Frustum(wood, new Vector3(x, y, 0f), 0.03f, 0.03f, 1f, 8)
                            .Frustum(metal, new Vector3(x, y + 0.58f, 0f), 0.09f, 0f, 0.2f, 4)
                            .Box(red, new Vector3(x, y - 0.4f, 0f), new Vector3(0.16f, 0.22f, 0.02f), default, 0.005f);
                    }
                    return m;
                case ItemIds.Brick:
                    Material brick = GreyboxKit.GetMaterial("Item_Brick", ItemPrefabBuilder.BrickColor);
                    if (held) return m.Box(brick, Vector3.zero, new Vector3(0.56f, 0.26f, 0.34f), default, 0.04f);
                    return m.Box(brick, new Vector3(-0.3f, 0f, 0f), new Vector3(0.56f, 0.26f, 0.34f), default, 0.04f)
                        .Box(brick, new Vector3(0.3f, 0f, 0f), new Vector3(0.56f, 0.26f, 0.34f), default, 0.04f)
                        .Box(brick, new Vector3(0f, 0.28f, 0f), new Vector3(0.56f, 0.26f, 0.34f), new Vector3(0f, 12f, 0f), 0.04f);
                case ItemIds.Crate:
                    Material crate = GreyboxKit.GetMaterial("Item_Crate", ItemPrefabBuilder.CrateColor);
                    m.Box(crate, Vector3.zero, Vector3.one * 0.86f, default, 0.02f);
                    for (int i = 0; i < 4; i++)
                    {
                        float sx = i % 2 == 0 ? -1f : 1f, sy = i < 2 ? -1f : 1f;
                        m.Box(plank, new Vector3(sx * 0.42f, sy * 0.42f, 0f), new Vector3(0.16f, 0.16f, 1f), default, 0.02f)
                            .Box(plank, new Vector3(sx * 0.42f, 0f, sy * 0.42f), new Vector3(0.16f, 1f, 0.16f), default, 0.02f)
                            .Box(plank, new Vector3(0f, sx * 0.42f, sy * 0.42f), new Vector3(1f, 0.16f, 0.16f), default, 0.02f);
                    }
                    return m.Box(plank, new Vector3(0f, 0f, -0.43f), new Vector3(0.14f, 1f, 0.08f), new Vector3(0f, 0f, 45f), 0.02f);
                case ItemIds.Plank:
                    for (int i = 0; i < 3; i++)
                        m.Box(plank, new Vector3(0f, i * 0.15f, 0f), new Vector3(1.5f, 0.12f, 0.36f), new Vector3(0f, (i - 1) * 14f, 0f), 0.025f);
                    return m;
                case ItemIds.Platform:
                    for (int i = -2; i <= 2; i++) m.Box(plank, new Vector3(i * 0.26f, 0f, 0f), new Vector3(0.24f, 0.12f, 1.28f), default, 0.025f);
                    return m.Box(darkWood, new Vector3(0f, -0.12f, -0.45f), new Vector3(1.3f, 0.14f, 0.14f), default, 0.02f)
                        .Box(darkWood, new Vector3(0f, -0.12f, 0.45f), new Vector3(1.3f, 0.14f, 0.14f), default, 0.02f);
                case ItemIds.Ramp:
                    var slope = new Vector3(0f, 0f, 30f);
                    for (int i = -2; i <= 2; i++)
                        m.Box(plank, Quaternion.Euler(slope) * new Vector3(i * 0.26f, 0f, 0f), new Vector3(0.24f, 0.1f, 0.8f), slope, 0.025f);
                    return m.Box(darkWood, new Vector3(0.48f, -0.1f, -0.3f), new Vector3(0.12f, 0.72f, 0.12f), default, 0.02f)
                        .Box(darkWood, new Vector3(0.48f, -0.1f, 0.3f), new Vector3(0.12f, 0.72f, 0.12f), default, 0.02f);
                case ItemIds.StoneWall:
                    for (int row = 0; row < 4; row++)
                    for (int i = 0; i < 3; i++)
                    {
                        float shift = row % 2 == 0 ? 0f : 0.17f;
                        m.Box(stone, new Vector3(-0.42f + i * 0.4f + shift - 0.08f, row * 0.27f, 0f), new Vector3(0.38f, 0.25f, 0.34f), default, 0.045f);
                    }
                    return m;
                case ItemIds.TeamDoor:
                    for (int i = -1; i <= 1; i++) m.Box(plank, new Vector3(i * 0.24f, 0f, 0f), new Vector3(0.23f, 1.2f, 0.1f), default, 0.02f);
                    return m.Box(darkWood, new Vector3(-0.44f, 0f, 0f), new Vector3(0.14f, 1.36f, 0.2f), default, 0.03f)
                        .Box(darkWood, new Vector3(0.44f, 0f, 0f), new Vector3(0.14f, 1.36f, 0.2f), default, 0.03f)
                        .Box(darkWood, new Vector3(0f, 0.66f, 0f), new Vector3(1.04f, 0.16f, 0.22f), default, 0.03f)
                        .Box(metal, new Vector3(0f, 0.32f, -0.06f), new Vector3(0.7f, 0.08f, 0.05f), default, 0.01f)
                        .Box(metal, new Vector3(0f, -0.36f, -0.06f), new Vector3(0.7f, 0.08f, 0.05f), default, 0.01f)
                        .Ball(gold, new Vector3(0.22f, -0.02f, -0.1f), Vector3.one * 0.07f);
                case ItemIds.SlipperyFloor:
                    Material ice = GreyboxKit.GetMaterial("Piece_Ice", ItemPrefabBuilder.IceColor);
                    m.Box(ice, Vector3.zero, new Vector3(1.3f, 0.16f, 1.1f), default, 0.06f);
                    for (int i = 0; i < 3; i++) // arrows: it carries people one way
                    {
                        float x = -0.34f + i * 0.34f;
                        m.Box(light, new Vector3(x, 0.09f, 0.11f), new Vector3(0.1f, 0.03f, 0.4f), new Vector3(0f, -45f, 0f), 0.01f)
                            .Box(light, new Vector3(x, 0.09f, -0.11f), new Vector3(0.1f, 0.03f, 0.4f), new Vector3(0f, 45f, 0f), 0.01f);
                    }
                    return m;
                case ItemIds.Trampoline:
                    Material spring = GreyboxKit.GetMaterial("Piece_Spring", ItemPrefabBuilder.SpringColor);
                    m.Frustum(spring, new Vector3(0f, 0.3f, 0f), 0.56f, 0.56f, 0.08f, 20)
                        .Arc(metal, new Vector3(0f, 0.32f, 0f), 0.58f, 0.07f, 360f, 20, 6, flat)
                        .Frustum(metal, new Vector3(0f, -0.22f, 0f), 0.5f, 0.5f, 0.1f, 20);
                    for (int i = 0; i < 4; i++) m.Arc(light, new Vector3(0f, -0.12f + i * 0.1f, 0f), 0.3f, 0.035f, 360f, 16, 5, flat);
                    return m;
                case ItemIds.Fan:
                    m.Arc(metal, Vector3.zero, 0.56f, 0.07f, 360f, 24, 6)
                        .Box(metal, new Vector3(0f, -0.7f, 0f), new Vector3(0.12f, 0.3f, 0.12f), default, 0.02f)
                        .Box(metal, new Vector3(0f, -0.86f, 0f), new Vector3(0.7f, 0.1f, 0.4f), default, 0.03f)
                        .Frustum(gold, new Vector3(0f, 0f, -0.06f), 0.13f, 0.13f, 0.16f, 12, flat);
                    for (int i = 0; i < 4; i++)
                    {
                        Quaternion around = Quaternion.Euler(0f, 0f, 45f + i * 90f);
                        m.Box(light, around * new Vector3(0f, 0.28f, 0f), new Vector3(0.24f, 0.36f, 0.05f), around.eulerAngles + new Vector3(0f, 25f, 0f), 0.02f);
                    }
                    return m;
                case ItemIds.GlassBell:
                    Material glass = GreyboxKit.GetTransparentMaterial("Icon_Glass", new Color(0.6f, 0.88f, 1f, 0.5f));
                    return m.Frustum(glass, new Vector3(0f, -0.05f, 0f), 0.46f, 0.46f, 0.6f, 20)
                        .Ball(glass, new Vector3(0f, 0.25f, 0f), new Vector3(0.46f, 0.42f, 0.46f), 20, 8, 0f)
                        .Ball(gold, new Vector3(0f, 0.74f, 0f), Vector3.one * 0.09f)
                        .Frustum(darkWood, new Vector3(0f, -0.4f, 0f), 0.6f, 0.56f, 0.14f, 20);
                case ItemIds.SafetyNet:
                    Material rope = GreyboxKit.GetMaterial("Piece_Rope", ItemPrefabBuilder.RopeColor);
                    for (int i = -2; i <= 2; i++)
                        m.Box(rope, new Vector3(i * 0.22f, 0f, 0f), new Vector3(0.05f, 1.02f, 0.05f), default, 0.01f)
                            .Box(rope, new Vector3(0f, i * 0.22f, 0f), new Vector3(1.1f, 0.05f, 0.05f), default, 0.01f);
                    return m.Box(darkWood, new Vector3(-0.58f, -0.04f, 0f), new Vector3(0.13f, 1.3f, 0.13f), default, 0.03f)
                        .Box(darkWood, new Vector3(0.58f, -0.04f, 0f), new Vector3(0.13f, 1.3f, 0.13f), default, 0.03f);
                case ItemIds.Bat:
                    m.Place = Turn(Across, held);
                    return m.Frustum(wood, new Vector3(0f, 0.28f, 0f), 0.08f, 0.16f, 0.9f, 14)
                        .Ball(wood, new Vector3(0f, 0.73f, 0f), new Vector3(0.16f, 0.1f, 0.16f), 14, 6)
                        .Frustum(red, new Vector3(0f, -0.36f, 0f), 0.07f, 0.08f, 0.4f, 12)
                        .Frustum(wood, new Vector3(0f, -0.6f, 0f), 0.12f, 0.1f, 0.08f, 12);
                case ItemIds.Mallet:
                    m.Place = Turn(new Vector3(0f, 0f, -32f), held);
                    var lying = new Vector3(0f, 0f, 90f);
                    return m.Frustum(wood, new Vector3(0f, -0.3f, 0f), 0.07f, 0.07f, 1.1f, 10)
                        .Frustum(darkWood, new Vector3(0f, 0.38f, 0f), 0.33f, 0.33f, 0.86f, 16, lying)
                        .Frustum(metal, new Vector3(-0.36f, 0.38f, 0f), 0.36f, 0.36f, 0.12f, 16, lying)
                        .Frustum(metal, new Vector3(0.36f, 0.38f, 0f), 0.36f, 0.36f, 0.12f, 16, lying);
                case ItemIds.Pickaxe:
                    m.Place = Turn(new Vector3(0f, 0f, -35f), held);
                    return m.Frustum(wood, new Vector3(0f, -0.15f, 0f), 0.06f, 0.06f, 1.3f, 10)
                        .Box(metal, new Vector3(0f, 0.46f, 0f), new Vector3(0.24f, 0.22f, 0.2f), default, 0.04f)
                        .Frustum(metal, new Vector3(-0.36f, 0.42f, 0f), 0.1f, 0.01f, 0.56f, 6, new Vector3(0f, 0f, 105f))
                        .Frustum(metal, new Vector3(0.36f, 0.42f, 0f), 0.1f, 0.01f, 0.56f, 6, new Vector3(0f, 0f, -105f));
                case ItemIds.Bow:
                    m.Place = Turn(new Vector3(0f, 0f, -45f), held);
                    m.Arc(darkWood, new Vector3(0f, -0.2f, 0f), 0.66f, 0.06f, 180f, 18, 6);
                    if (held) return m.Box(red, new Vector3(0f, 0.46f, 0f), new Vector3(0.3f, 0.15f, 0.15f), default, 0.04f); // its string moves
                    return m.Box(light, new Vector3(0f, -0.2f, 0f), new Vector3(1.3f, 0.025f, 0.025f), default, 0f)
                        .Frustum(wood, new Vector3(0f, 0.16f, 0f), 0.028f, 0.028f, 0.9f, 8)
                        .Frustum(metal, new Vector3(0f, 0.68f, 0f), 0.08f, 0f, 0.18f, 4)
                        .Box(red, new Vector3(0f, -0.18f, 0f), new Vector3(0.14f, 0.18f, 0.02f), default, 0.005f);
                case ItemIds.Bomb:
                    Material spark = GreyboxKit.GetMaterial("Greybox_TeamOrange", new Color(0.98f, 0.45f, 0.09f));
                    return m.Ball(black, Vector3.zero, Vector3.one * 0.5f, 20, 12)
                        .Frustum(metal, new Vector3(0.2f, 0.46f, 0f), 0.14f, 0.14f, 0.14f, 12, new Vector3(0f, 0f, -24f))
                        .Frustum(plank, new Vector3(0.3f, 0.64f, 0f), 0.03f, 0.03f, 0.26f, 8, new Vector3(0f, 0f, -30f))
                        .Ball(gold, new Vector3(0.38f, 0.79f, 0f), Vector3.one * 0.08f)
                        .Ball(spark, new Vector3(0.4f, 0.82f, 0.02f), Vector3.one * 0.1f, 5, 3);
                case ItemIds.BowlingBall:
                    Material ball = GreyboxKit.GetMaterial("Item_BowlingBall", ItemPrefabBuilder.BowlingColor);
                    return m.Ball(ball, Vector3.zero, Vector3.one * 0.5f, 20, 12)
                        .Ball(black, new Vector3(-0.12f, 0.26f, -0.4f), new Vector3(0.07f, 0.07f, 0.05f), 12, 6)
                        .Ball(black, new Vector3(0.08f, 0.28f, -0.4f), new Vector3(0.07f, 0.07f, 0.05f), 12, 6)
                        .Ball(black, new Vector3(0f, 0.08f, -0.48f), new Vector3(0.07f, 0.07f, 0.05f), 12, 6);
                case ItemIds.Magnet:
                    m.Place = Turn(new Vector3(0f, 0f, 145f), held);
                    return m.Arc(red, Vector3.zero, 0.36f, 0.15f, 180f, 16, 8)
                        .Frustum(red, new Vector3(-0.36f, -0.16f, 0f), 0.15f, 0.15f, 0.32f, 12)
                        .Frustum(red, new Vector3(0.36f, -0.16f, 0f), 0.15f, 0.15f, 0.32f, 12)
                        .Frustum(light, new Vector3(-0.36f, -0.42f, 0f), 0.155f, 0.155f, 0.2f, 12)
                        .Frustum(light, new Vector3(0.36f, -0.42f, 0f), 0.155f, 0.155f, 0.2f, 12);
                case ItemIds.SwapBall:
                    Material swap = GreyboxKit.GetMaterial("Item_SwapBall", ItemPrefabBuilder.SwapColor);
                    return m.Ball(swap, Vector3.zero, Vector3.one * 0.42f, 20, 12)
                        .Arc(light, Vector3.zero, 0.56f, 0.05f, 140f, 14, 6, new Vector3(0f, 0f, 20f))
                        .Arc(light, Vector3.zero, 0.56f, 0.05f, 140f, 14, 6, new Vector3(0f, 0f, 200f))
                        .Frustum(light, new Vector3(-0.57f, 0.12f, 0f), 0.14f, 0f, 0.24f, 8, new Vector3(0f, 0f, 170f))
                        .Frustum(light, new Vector3(0.57f, -0.12f, 0f), 0.14f, 0f, 0.24f, 8, new Vector3(0f, 0f, -10f));
                case "baseGenUpgrade":
                    for (int i = 0; i < 4; i++) m.Frustum(gold, new Vector3(-0.28f, -0.4f + i * 0.17f, 0f), 0.32f, 0.32f, 0.14f, 18);
                    return UpArrow(m, GreyboxKit.GetMaterial("Icon_Green", new Color(0.32f, 0.75f, 0.28f)), new Vector3(0.34f, 0f, -0.1f));
                case "reinforcedPedestal":
                    Material marble = GreyboxKit.GetMaterial("Bustus_Shade", new Color(0.84f, 0.83f, 0.82f));
                    return m.Box(marble, new Vector3(0f, -0.42f, 0f), new Vector3(1.1f, 0.2f, 1.1f), default, 0.04f)
                        .Box(marble, Vector3.zero, new Vector3(0.84f, 0.66f, 0.84f), default, 0.04f)
                        .Box(marble, new Vector3(0f, 0.42f, 0f), new Vector3(1.1f, 0.2f, 1.1f), default, 0.04f)
                        .Box(metal, new Vector3(0f, 0.16f, 0f), new Vector3(0.92f, 0.12f, 0.92f), default, 0.02f)
                        .Box(metal, new Vector3(0f, -0.16f, 0f), new Vector3(0.92f, 0.12f, 0.92f), default, 0.02f);
                default: // heart
                    m.Place = Turn(new Vector3(-90f, 0f, 0f), false);
                    return m.Band(red, HeartRing(0.02f, 0.24f), HeartRing(0.6f, 0.24f), false)
                        .Band(red, HeartRing(0.6f, 0.24f), HeartRing(0.86f, 0.17f), false)
                        .Band(red, HeartRing(0.86f, 0.17f), HeartRing(1f, 0f), false)
                        .Band(red, HeartRing(1f, 0f), HeartRing(0.8f, -0.2f), true);
            }
        }

        // Outline of a heart, lying flat at a height.
        private static Vector3[] HeartRing(float scale, float height)
        {
            var ring = new Vector3[36];
            for (int i = 0; i < ring.Length; i++)
            {
                float a = -(i + 0.5f) / ring.Length * Mathf.PI * 2f, s = Mathf.Sin(a);
                float y = 13f * Mathf.Cos(a) - 5f * Mathf.Cos(2f * a) - 2f * Mathf.Cos(3f * a) - Mathf.Cos(4f * a);
                ring[i] = new Vector3(16f * s * s * s * scale / 28f, height, y * scale / 28f);
            }
            return ring;
        }

        private static LowPolyModel UpArrow(LowPolyModel m, Material mat, Vector3 at) =>
            m.Box(mat, at + new Vector3(0f, -0.2f, 0f), new Vector3(0.2f, 0.5f, 0.2f), default, 0.03f)
                .Frustum(mat, at + new Vector3(0f, 0.24f, 0f), 0.32f, 0f, 0.4f, 4, new Vector3(0f, 45f, 0f), new Vector3(1f, 1f, 1f));

        private static Matrix4x4 Turn(Vector3 euler, bool held) => held ? Matrix4x4.identity : Matrix4x4.Rotate(Quaternion.Euler(euler));
    }
}
