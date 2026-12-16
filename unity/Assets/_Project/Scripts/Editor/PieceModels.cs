using BustWars.Core.Building;
using BustWars.Core.Config;
using BustWars.Game.Building;
using UnityEngine;

namespace BustWars.Editor
{
    /// <summary>
    /// The look of each placed piece: real boards, stones and ropes, exactly the size of its colliders
    /// (balance.json), so that neighbors still touch. Origin at the bottom center, +Z its facing.
    /// </summary>
    public static class PieceModels
    {
        private const float Gap = 0.015f;

        public static LowPolyModel Make(BalanceConfig cfg, StructureKind kind)
        {
            Material plank = GreyboxKit.GetMaterial("Item_Plank", ItemPrefabBuilder.PlankColor);
            Material dark = GreyboxKit.GetMaterial("Item_Mallet", ItemPrefabBuilder.MalletColor);
            Material stone = GreyboxKit.GetMaterial("Item_Stone", ItemPrefabBuilder.StoneColor);
            Material joint = GreyboxKit.GetMaterial("Piece_Joint", new Color(0.4f, 0.4f, 0.45f));
            Material metal = GreyboxKit.GetMaterial("Piece_Fan", ItemPrefabBuilder.FanColor);
            Material light = GreyboxKit.GetMaterial("Piece_Light", new Color(0.95f, 0.97f, 1f));
            Material gold = GreyboxKit.GetMaterial("Item_Gold", ItemPrefabBuilder.GoldColor);
            PieceSize s = Pieces.Size(cfg, kind);
            float w = s.WidthM, h = s.HeightM, d = s.DepthM;
            var flat = new Vector3(90f, 0f, 0f);
            var m = new LowPolyModel();
            switch (kind)
            {
                case StructureKind.Plank:
                    for (int i = 0; i < 3; i++)
                        m.Box(plank, new Vector3(0f, h * (i + 0.5f) / 3f, 0f), new Vector3(w, h / 3f - Gap, d * 0.6f), default, 0.02f);
                    foreach (float x in new[] { -w * 0.36f, w * 0.36f })
                        m.Box(dark, new Vector3(x, h * 0.5f, 0f), new Vector3(0.14f, h, d), default, 0.02f);
                    return m;

                case StructureKind.StoneWall:
                    const int rows = 5;
                    float rowH = h / rows, brick = w / 4f;
                    m.Box(joint, new Vector3(0f, h * 0.5f, 0f), new Vector3(w - 0.02f, h - 0.02f, d - 0.07f), default, 0f);
                    for (int r = 0; r < rows; r++)
                    {
                        float y = (r + 0.5f) * rowH;
                        if (r % 2 == 0)
                            for (int i = 0; i < 4; i++) Stone(-w * 0.5f + (i + 0.5f) * brick, y, brick);
                        else
                        {
                            Stone(-w * 0.5f + brick * 0.25f, y, brick * 0.5f);
                            for (int i = 1; i < 4; i++) Stone(-w * 0.5f + i * brick, y, brick);
                            Stone(w * 0.5f - brick * 0.25f, y, brick * 0.5f);
                        }
                    }
                    return m;
                    void Stone(float x, float y, float width) =>
                        m.Box(stone, new Vector3(x, y, 0f), new Vector3(width - Gap, rowH - Gap, d), default, 0.035f);

                case StructureKind.Platform:
                    for (int i = 0; i < 6; i++)
                        m.Box(plank, new Vector3(-w * 0.5f + (i + 0.5f) * w / 6f, h * 0.7f, 0f), new Vector3(w / 6f - Gap, h * 0.6f, d), default, 0.02f);
                    foreach (float z in new[] { -d * 0.34f, d * 0.34f })
                        m.Box(dark, new Vector3(0f, h * 0.22f, z), new Vector3(w, h * 0.44f, 0.18f), default, 0.02f);
                    return m;

                case StructureKind.Ramp:
                    PieceBox slab = PieceShapes.Boxes(cfg, kind)[0];
                    Vector3 tilt = slab.Rotation.eulerAngles, size = slab.Size;
                    for (int i = 0; i < 7; i++)
                        m.Box(plank, slab.Center + slab.Rotation * new Vector3(0f, size.y * 0.2f, size.z * ((i + 0.5f) / 7f - 0.5f)),
                            new Vector3(w, size.y * 0.6f, size.z / 7f - Gap), tilt, 0.02f);
                    foreach (float x in new[] { -w * 0.38f, w * 0.38f })
                        m.Box(dark, slab.Center + slab.Rotation * new Vector3(x, -size.y * 0.28f, 0f), new Vector3(0.16f, size.y * 0.44f, size.z), tilt, 0.02f);
                    return m;

                case StructureKind.TeamDoor:
                    foreach (PieceBox box in PieceShapes.Boxes(cfg, kind))
                        if (!box.DoorPanel) m.Box(dark, box.Center, box.Size, default, 0.04f);
                    foreach (float x in new[] { -1f, 1f })
                        foreach (float y in new[] { 0.25f, h * 0.5f })
                            m.Box(metal, new Vector3(x * (w * 0.5f - 0.125f), y, 0f), new Vector3(0.262f, 0.1f, d + 0.02f), default, 0.01f);
                    return m;

                case StructureKind.SlipperyFloor:
                    m.Box(GreyboxKit.GetMaterial("Piece_Ice", ItemPrefabBuilder.IceColor), new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), default, 0.035f);
                    foreach (float x in new[] { -0.78f, 0.82f }) // glints
                        m.Box(light, new Vector3(x * w * 0.5f, h, -x * d * 0.22f), new Vector3(0.05f, 0.006f, 0.55f), new Vector3(0f, 24f, 0f), 0f);
                    return m;

                case StructureKind.Trampoline:
                    Material spring = GreyboxKit.GetMaterial("Piece_Spring", ItemPrefabBuilder.SpringColor);
                    m.Box(spring, new Vector3(0f, h - 0.05f, 0f), new Vector3(w - 0.3f, 0.07f, d - 0.3f), default, 0.02f)
                        .Box(metal, new Vector3(0f, 0.04f, 0f), new Vector3(w, 0.08f, d), default, 0.03f);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        m.Box(light, new Vector3(side * (w * 0.5f - 0.08f), h - 0.06f, 0f), new Vector3(0.16f, 0.12f, d), default, 0.04f)
                            .Box(light, new Vector3(0f, h - 0.06f, side * (d * 0.5f - 0.08f)), new Vector3(w - 0.3f, 0.12f, 0.16f), default, 0.04f);
                        foreach (float z in new[] { -1f, 1f })
                            for (int i = 0; i < 3; i++)
                                m.Arc(metal, new Vector3(side * (w * 0.5f - 0.25f), 0.12f + i * 0.075f, z * (d * 0.5f - 0.25f)), 0.12f, 0.022f, 360f, 12, 5, flat);
                    }
                    return m;

                case StructureKind.Fan:
                    float round = Mathf.Min(w, h) * 0.5f;
                    var middle = new Vector3(0f, h * 0.5f, 0f);
                    m.Box(metal, new Vector3(0f, 0.05f, 0f), new Vector3(w, 0.1f, d), default, 0.03f)
                        .Box(metal, new Vector3(0f, h * 0.5f, -d * 0.28f), new Vector3(w * 0.5f, h * 0.5f, d * 0.4f), default, 0.06f)
                        .Arc(light, middle + Vector3.forward * (d * 0.5f - 0.03f), round - 0.06f, 0.06f, 360f, 24, 6)
                        .Arc(metal, middle, round - 0.05f, 0.05f, 360f, 24, 6)
                        .Arc(metal, middle - Vector3.forward * (d * 0.3f), round - 0.07f, 0.045f, 360f, 24, 6);
                    for (int i = 0; i < 4; i++)
                    {
                        Quaternion around = Quaternion.Euler(0f, 0f, 45f + i * 90f);
                        m.Box(metal, middle + around * new Vector3(0f, round - 0.06f, 0f), new Vector3(0.09f, 0.09f, d * 0.85f), around.eulerAngles, 0.02f);
                    }
                    return m;

                case StructureKind.GlassBell:
                    Material glass = GreyboxKit.GetTransparentMaterial("Piece_Glass", ItemPrefabBuilder.GlassColor);
                    foreach (PieceBox box in PieceShapes.Boxes(cfg, kind)) m.Box(glass, box.Center, box.Size, default, 0f);
                    float edge = w * 0.5f - 0.05f;
                    foreach (float a in new[] { -1f, 1f })
                    {
                        foreach (float y in new[] { 0.07f, h - 0.05f })
                            m.Box(gold, new Vector3(0f, y, a * edge), new Vector3(w + 0.04f, 0.14f, 0.14f), default, 0.03f)
                                .Box(gold, new Vector3(a * edge, y, 0f), new Vector3(0.14f, 0.14f, w + 0.04f), default, 0.03f);
                        foreach (float b in new[] { -1f, 1f })
                            m.Box(gold, new Vector3(a * edge, h * 0.5f, b * edge), new Vector3(0.12f, h, 0.12f), default, 0.03f);
                    }
                    return m.Frustum(gold, new Vector3(0f, h + 0.08f, 0f), 0.16f, 0.1f, 0.16f, 14).Ball(gold, new Vector3(0f, h + 0.28f, 0f), Vector3.one * 0.17f, 14, 8);

                default: // safety net
                    Material rope = GreyboxKit.GetMaterial("Piece_Rope", ItemPrefabBuilder.RopeColor);
                    foreach (float x in new[] { -1f, 1f })
                        m.Frustum(dark, new Vector3(x * (w * 0.5f - 0.06f), h * 0.5f, 0f), 0.07f, 0.06f, h, 10)
                            .Ball(gold, new Vector3(x * (w * 0.5f - 0.06f), h, 0f), Vector3.one * 0.08f);
                    for (int i = 0; i <= 14; i++)
                        m.Box(rope, new Vector3((w - 0.3f) * (i / 14f - 0.5f), h * 0.55f, 0f), new Vector3(0.035f, h * 0.8f, 0.035f), default, 0f);
                    for (int i = 0; i <= 4; i++)
                        m.Box(rope, new Vector3(0f, h * (0.15f + 0.2f * i), 0f), new Vector3(w - 0.2f, i % 4 == 0 ? 0.06f : 0.035f, i % 4 == 0 ? 0.06f : 0.035f), default, 0f);
                    return m;
            }
        }
    }
}
