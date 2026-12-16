using BustWars.Core.Match;
using BustWars.Game.Match;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using static BustWars.Editor.GreyboxKit;

namespace BustWars.Editor
{
    /// <summary>
    /// M6 step 4d: "the little empire of Bustus" over the greybox (GDD section 11, mockups docs/art/empire_*.png).
    /// The greybox colliders of <see cref="ArenaGreyboxBuilder"/> keep the gameplay; this only dresses them and adds
    /// a few solid ruins (columns, temple, gate, the father's head). Both halves are exact mirrors.
    /// </summary>
    [NoAutoStaticsCleanup] // the materials are loaded again by every Dress call
    public static class DecorBuilder
    {
        private const float CenterY = 2f;
        private const float TileTop = 0.03f;
        private const float ColumnRadius = 0.34f;

        private sealed class TeamLook
        {
            public Team Team;
            public Material Color, Cloth, Stone, Shade, Roof;
            public Material[] Paving;
        }

        private static Material _grass, _dirt, _rock, _rockDark, _wood, _woodLight, _leaf, _leafLight, _gold, _water, _clay, _white, _dark, _cloud, _violet, _old, _oldShade, _blade, _bladeLight;
        private static Material _clothWhite;
        private static Material[] _petals;

        public static void Dress(Transform arena, Material blue, Material orange)
        {
            LoadMaterials();
            DressBase(arena.Find("Base_Blue"), -1, new TeamLook
            {
                Team = Team.Blue,
                Color = blue,
                Cloth = Windy("Decor_ClothBlue", blue.color, 0.16f),
                Stone = Mat("Decor_Marble", 0xdedad3),
                Shade = GetMaterial("Bustus_Shade", new Color(0.84f, 0.83f, 0.82f)),
                Roof = Mat("Decor_RoofBlue", 0x1d4ed8),
                Paving = new[] { Mat("Decor_PaveBlueA", 0xbfbbb4), Mat("Decor_PaveBlueB", 0xb3afa8), Mat("Decor_PaveBlueC", 0xcac6bf) },
            });
            DressBase(arena.Find("Base_Orange"), +1, new TeamLook
            {
                Team = Team.Orange,
                Color = orange,
                Cloth = Windy("Decor_ClothOrange", orange.color, 0.16f),
                Stone = Mat("Decor_Sandstone", 0xefd5ab),
                Shade = Mat("Decor_SandstoneShade", 0xdcbd8e),
                Roof = Mat("Decor_RoofOrange", 0xb8461f),
                Paving = new[] { Mat("Decor_PaveOrangeA", 0xd9b98c), Mat("Decor_PaveOrangeB", 0xcdac7e), Mat("Decor_PaveOrangeC", 0xe2c59b) },
            });
            DressCenter(arena.Find("Center"));
            CreateHorizon(arena);
            CreateCliffCrumble(arena);
        }

        // Unlike GetMaterial alone, a color changed here reaches a material that already exists.
        private static Material Mat(string name, int rgb)
        {
            Material mat = GetMaterial(name, Hex(rgb));
            mat.color = Hex(rgb);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Moves in the wind, by up to sway meters where the mesh is free; seen from both sides.</summary>
        private static Material Windy(string name, Color color, float sway)
        {
            Material mat = GetMaterial(name, color);
            mat.color = color;
            mat.SetFloat("_Sway", sway);
            mat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Color Hex(int rgb) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

        private static void LoadMaterials()
        {
            _grass = Mat("Decor_Grass", 0x6aa544);
            _blade = Windy("Decor_BladeA", Hex(0x74b347), 0.05f);
            _bladeLight = Windy("Decor_BladeB", Hex(0x93c657), 0.05f);
            _petals = new[] { Windy("Decor_PetalWhite", Hex(0xfff8ea), 0.05f), Windy("Decor_PetalYellow", Hex(0xf7d34a), 0.05f), Windy("Decor_PetalPink", Hex(0xe886b4), 0.05f) };
            _dirt = Mat("Decor_Dirt", 0x7a4a2b);
            _rock = Mat("Decor_Rock", 0x8d7f6d);
            _rockDark = Mat("Decor_RockDark", 0x75695b);
            _wood = Mat("Decor_Wood", 0xb8794a);
            _woodLight = Mat("Decor_WoodLight", 0xa86c40);
            _leaf = Windy("Decor_Cypress", Hex(0x35703c), 0.14f);
            _leafLight = Windy("Decor_Bush", Hex(0x5b9a45), 0.05f);
            _gold = GetMaterial("Greybox_Gold", new Color(0.98f, 0.8f, 0.08f));
            _water = Mat("Decor_Water", 0x5ec4ee);
            _clay = Mat("Decor_Clay", 0xc2703d);
            _white = GetMaterial("Eye_White", Color.white);
            _clothWhite = Windy("Decor_ClothWhite", Color.white, 0.16f);
            _dark = GetMaterial("Bustus_Mouth", new Color(0.2f, 0.16f, 0.18f));
            _cloud = Mat("Decor_Cloud", 0xf8fafc);
            _cloud.SetColor("_EmissionColor", new Color(0.07f, 0.08f, 0.1f)); // light goes through a cloud
            _violet = Mat("Decor_Violet", 0x8b5cf6);
            _old = Mat("Decor_OldStone", 0xcfc8b8);
            _oldShade = Mat("Decor_OldStoneShade", 0xb9b1a0);
        }

        // ---- Bases ----

        private static void DressBase(Transform root, int side, TeamLook look)
        {
            string tag = side < 0 ? "Blue" : "Orange";
            float inward = side < 0 ? 90f : -90f; // yaw looking at the middle of the map
            var decor = new GameObject("Decor").transform;
            decor.SetParent(root, false);
            foreach (string hidden in new[] { "Island", "Generator_Marker", "Shop_Marker", "Bridge_Flat", "Bridge_Ramp", "Bridge_Landing" })
                HideLook(root.Find(hidden));
            root.Find("BustPedestal").GetComponent<Renderer>().sharedMaterial = look.Stone;

            // Same seed on both sides: the ruins are mirrored, nobody has more cover.
            var rng = new System.Random(7);
            BuildGround(decor, side, tag, look, rng);
            BuildBridge(decor, side, tag);
            BuildColonnade(decor, side, tag, look);
            BuildTemple(decor, side, tag, look);
            BuildGate(decor, side, tag, look, inward);
            BuildStall(decor, side, tag, look);

            var props = new LowPolyModel();
            // Gold generator: a fountain where a little Bustus spits the coins (they land just around the basin, never in it).
            var fountain = new Vector3(side * 44f, 0f, 0f);
            props.Frustum(look.Stone, fountain + Vector3.up * 0.07f, 1.24f, 1.16f, 0.14f, 12)
                .Frustum(_water, fountain + Vector3.up * 0.125f, 1.02f, 1.02f, 0.05f, 12)
                .Box(look.Stone, fountain + Vector3.up * 0.5f, new Vector3(1.02f, 1f, 1.02f), default, 0.1f)
                .Box(look.Color, fountain + Vector3.up * 0.86f, new Vector3(1.06f, 0.1f, 1.06f), default, 0.02f);
            StatueHead(props, look.Stone, look.Shade, look.Color, look.Color, fountain + Vector3.up * 1.52f, Quaternion.Euler(0f, inward, 0f), 0.55f, look.Team == Team.Orange);

            // Launch pad: the emperor's open stone hand, flat on the ground, fingers up toward the center.
            Matrix4x4 hand = Matrix4x4.TRS(new Vector3(side * 40f, 0f, 12f), Quaternion.Euler(0f, inward, 0f), Vector3.one);
            props.Place = hand;
            props.Box(look.Stone, new Vector3(0f, -0.02f, -0.1f), new Vector3(3f, 0.22f, 3.1f), default, 0.08f)
                .Box(look.Stone, new Vector3(0f, -0.1f, -2f), new Vector3(1.9f, 0.5f, 1.4f), new Vector3(8f, 0f, 0f), 0.12f);
            for (int i = 0; i < 4; i++)
                props.Box(look.Stone, new Vector3(-1.08f + i * 0.72f, 0.2f, 1.75f + (i == 1 || i == 2 ? 0.12f : 0f)), new Vector3(0.6f, 0.42f, 1.2f), new Vector3(-24f - i % 2 * 5f, 0f, 0f), 0.1f);
            props.Box(look.Stone, new Vector3(side * 1.65f, 0.15f, 0.1f), new Vector3(0.55f, 0.42f, 1.1f), new Vector3(-12f, side * 35f, 0f), 0.1f);
            props.Place = Matrix4x4.identity;

            // Greenery along the edges, out of the way.
            foreach (Vector3 c in new[] { new Vector3(60.8f, 5.5f, 13.6f), new Vector3(60.8f, 6f, -13.6f), new Vector3(55f, 4.6f, 14.1f), new Vector3(56.5f, 5f, -14.1f), new Vector3(43.6f, 4.4f, -14.1f) })
            {
                Cypress(props, new Vector3(side * c.x, 0f, c.z), c.y, rng);
                Solid(decor, "CypressTrunk", new Vector3(side * c.x, 1f, c.z), new Vector3(0.4f, 2f, 0.4f));
            }
            foreach (Vector3 b in new[] { new Vector3(47f, 0.75f, 14.1f), new Vector3(52.2f, 0.6f, -14.2f), new Vector3(60.9f, 0.8f, 9.4f), new Vector3(39.1f, 0.6f, 6.6f), new Vector3(60.9f, 0.7f, -9f), new Vector3(39.1f, 0.65f, -7.4f) })
                Bush(props, new Vector3(side * b.x, 0f, b.z), b.y, rng);

            // Big banners down the cliffs, visible from everywhere.
            foreach (float x in new[] { 44f, 56f })
                for (int z = -1; z <= 1; z += 2)
                    Banner(props, look, new Vector3(side * x, -3.4f, z * 15.1f), z > 0 ? 0f : 180f, 2.2f, 5.6f);
            props.Build(decor, "Props", $"Decor_{tag}_Props");
        }

        private static void BuildGround(Transform decor, int side, string tag, TeamLook look, System.Random rng)
        {
            var m = new LowPolyModel();
            var mid = new Vector3(side * 50f, 0f, 0f);
            m.Box(_grass, mid + Vector3.down * 0.4f, new Vector3(24f, 0.8f, 30f), default, 0f)
                .Box(_dirt, mid + Vector3.down * 1.4f, new Vector3(23.8f, 1.2f, 29.8f), default, 0f);
            Rock(m, mid + Vector3.down * 2f, 11.8f, 14.8f, 24f, 4, rng);
            // Uneven edge: boulders and clods under the lawn, never above the ground or under the bridge.
            var edge = new System.Random(5);
            float E(float from, float to) => Mathf.Lerp(from, to, (float)edge.NextDouble());
            for (float d = 0f; d < 108f; d += E(1.1f, 2.1f))
            {
                // Walk around the 24 x 30 rectangle.
                Vector3 at = d < 24f ? new Vector3(38f + d, 0f, 15f) : d < 54f ? new Vector3(62f, 0f, 39f - d)
                    : d < 78f ? new Vector3(116f - d, 0f, -15f) : new Vector3(38f, 0f, d - 93f);
                if (d >= 78f && Mathf.Abs(at.z) < 2.8f) continue;
                if (Mathf.Abs(at.z) == 15f && (Mathf.Abs(at.x - 44f) < 2.2f || Mathf.Abs(at.x - 56f) < 2.2f)) continue; // the big banners
                float r = E(0.5f, 1.25f);
                at.y = -0.75f - r * 0.75f;
                Material stuff = edge.Next(3) == 0 ? _dirt : edge.Next(2) == 0 ? _rock : _rockDark;
                m.Ball(stuff, new Vector3(side * at.x, at.y, at.z), new Vector3(r * E(0.8f, 1.1f), r * 0.85f, r * E(0.8f, 1.1f)), 6, 4);
            }

            var slabs = new System.Collections.Generic.HashSet<Vector2Int>();
            // Paved forum, more ruined toward the edges (grass between the slabs).
            for (int x = 40; x <= 60; x += 2)
                for (int z = -12; z <= 12; z += 2)
                {
                    bool missing = rng.NextDouble() < 0.05 + Mathf.Abs(z) / 12f * 0.35f;
                    float yaw = (float)(rng.NextDouble() - 0.5) * 3f;
                    Material pave = look.Paving[rng.Next(look.Paving.Length)];
                    if (missing) continue;
                    slabs.Add(new Vector2Int(x, z));
                    m.Box(pave, new Vector3(side * x, 0f, z), new Vector3(1.88f, TileTop * 2f, 1.88f), new Vector3(0f, side * yaw, 0f), 0.02f);
                }
            // Wild grass wherever there is no stone, joints included; kept low, nothing can hide in it.
            bool Free(float x, float z)
            {
                if (slabs.Contains(new Vector2Int(Mathf.RoundToInt(x * 0.5f) * 2, Mathf.RoundToInt(z * 0.5f) * 2))
                    && Mathf.Abs(x - Mathf.Round(x * 0.5f) * 2f) < 0.96f && Mathf.Abs(z - Mathf.Round(z * 0.5f) * 2f) < 0.96f) return false;
                bool Near(float cx, float cz, float radius) => (x - cx) * (x - cx) + (z - cz) * (z - cz) < radius * radius;
                return !(Near(58f, 0f, 3.75f) || Near(50f, -9f, 3.95f) || Near(44f, 0f, 1.4f) || Near(50f, 9f, 1.5f) || Near(40f, 12f, 2.7f) || x < 39.8f && Mathf.Abs(z) < 2.2f);
            }
            var plants = new LowPolyModel();
            for (int i = 0; i < 4200; i++)
            {
                float x = 38.15f + (float)rng.NextDouble() * 23.7f, z = -14.85f + (float)rng.NextDouble() * 29.7f;
                if (Free(x, z)) Tuft(plants, new Vector3(side * x, 0f, z), side, rng);
            }
            plants.Build(decor, "Plants", $"Decor_{tag}_Plants").shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Team mosaic around the pedestal, and the band that tells whose bust it is.
            var bust = new Vector3(side * 58f, 0f, 0f);
            Vector3 floor = bust + Vector3.up * 0.045f;
            m.Frustum(look.Color, bust, 3.6f, 3.6f, 0.089f, 24)
                .Ring(look.Color, floor, 3.15f, 3.6f, 24)
                .Ring(look.Paving[2], floor, 2.2f, 3.15f, 24)
                .Ring(look.Color, floor, 1.4f, 2.2f, 24)
                .Frustum(look.Color, bust + Vector3.up * 0.82f, 1.53f, 1.53f, 0.2f, 24);
            m.Build(decor, "Ground", $"Decor_{tag}_Ground");
        }

        private static void BuildBridge(Transform decor, int side, string tag)
        {
            var m = new LowPolyModel();
            const float step = 1f, thick = 0.22f;
            float slope = Mathf.Atan2(2f, 6f);
            int n = 0;
            void Plank(Vector3 top, float roll)
            {
                Quaternion rot = Quaternion.Euler(0f, 0f, roll);
                m.Box(n++ % 2 == 0 ? _wood : _woodLight, top - rot * Vector3.up * (thick * 0.5f), new Vector3(step - 0.06f, thick, 4f), rot.eulerAngles, 0.03f);
            }
            for (float x = 37.5f; x > 18f; x -= step) Plank(new Vector3(side * x, 0f, 0f), 0f);
            float length = Mathf.Sqrt(40f);
            for (float d = step * 0.5f; d < length; d += length / 6f)
                Plank(new Vector3(side * (18f - Mathf.Cos(slope) * d), Mathf.Sin(slope) * d, 0f), -side * slope * Mathf.Rad2Deg);
            Plank(new Vector3(side * 11.4f, CenterY + 0.02f, 0f), 0f);
            for (int z = -1; z <= 1; z += 2)
            {
                m.Box(_dirt, new Vector3(side * 28f, -0.36f, z * 1.5f), new Vector3(20f, 0.28f, 0.3f), default, 0f)
                    .Box(_dirt, new Vector3(side * 15f, 0.63f, z * 1.5f), new Vector3(length, 0.28f, 0.3f), new Vector3(0f, 0f, -side * slope * Mathf.Rad2Deg), 0f);
                foreach (float x in new[] { 37.8f, 18f }) // low posts beside the deck, no railing
                    m.Frustum(_dirt, new Vector3(side * x, 0f, z * 2.14f), 0.14f, 0.12f, 1.3f, 6);
            }
            m.Build(decor, "Bridge", $"Decor_{tag}_Bridge");
        }

        // A temple nave around the bust, half fallen. Wide enough for him to fall, and for the bell and the net.
        private static void BuildColonnade(Transform decor, int side, string tag, TeamLook look)
        {
            var m = new LowPolyModel();
            const float z = 5.7f, height = 4.4f;
            foreach (float x in new[] { 53.6f, 56f, 58.4f, 60.8f }) Column(m, decor, look.Stone, new Vector3(side * x, 0f, z), height, false);
            Column(m, decor, look.Stone, new Vector3(side * 56f, 0f, -z), height, true);
            foreach (float x in new[] { 58.4f, 60.8f }) Column(m, decor, look.Stone, new Vector3(side * x, 0f, -z), height, false);
            Beam(m, decor, look, new Vector3(side * 57.2f, height + 0.22f, z), 8.2f);
            Beam(m, decor, look, new Vector3(side * 59.6f, height + 0.22f, -z), 3.4f);
            foreach (float x in new[] { 54.8f, 59.6f }) Banner(m, look, new Vector3(side * x, 2.9f, z), 180f, 1.1f, 2.1f);
            // Drums of the fallen columns.
            for (int i = 0; i < 2; i++)
            {
                var at = new Vector3(side * (55.2f - i * 0.9f), 0.32f, -7.3f - i * 1.1f);
                float yaw = side * (20f + 50f * i);
                m.Frustum(look.Stone, at, 0.34f, 0.34f, 0.9f, 8, new Vector3(90f, yaw, 0f));
                Solid(decor, "Drum", at, new Vector3(0.6f, 0.6f, 0.9f), Quaternion.Euler(0f, yaw, 0f));
            }
            m.Build(decor, "Colonnade", $"Decor_{tag}_Colonnade");
        }

        private static void Beam(LowPolyModel m, Transform decor, TeamLook look, Vector3 center, float length)
        {
            m.Box(look.Stone, center, new Vector3(length, 0.44f, 0.95f), default, 0.05f)
                .Box(look.Color, center, new Vector3(length - 0.2f, 0.16f, 1f), default, 0.01f);
            Solid(decor, "Beam", center, new Vector3(length, 0.44f, 0.95f));
        }

        // Respawn: a small round temple, open on every side.
        private static void BuildTemple(Transform decor, int side, string tag, TeamLook look)
        {
            var m = new LowPolyModel();
            var at = new Vector3(side * 50f, 0f, -9f);
            const float ring = 3.3f, height = 3.4f;
            Vector3 floor = at + Vector3.up * 0.045f;
            m.Frustum(look.Shade, at, 3.8f, 3.8f, 0.089f, 16)
                .Ring(look.Shade, floor, 3f, 3.8f, 16)
                .Ring(look.Color, floor, 2.7f, 3f, 16)
                .Ring(look.Paving[2], floor, 0f, 2.7f, 16);
            for (int i = 0; i < 6; i++)
            {
                float a = (30f + i * 60f) * Mathf.Deg2Rad;
                Column(m, decor, look.Stone, at + new Vector3(Mathf.Cos(a) * ring, 0f, Mathf.Sin(a) * ring), height, false, 0.22f);
            }
            m.Frustum(look.Stone, at + Vector3.up * (height + 0.18f), 3.65f, 3.75f, 0.36f, 16)
                .Ball(look.Roof, at + Vector3.up * (height + 0.34f), new Vector3(3.45f, 2.3f, 3.45f), 12, 5, 0f)
                .Ball(_gold, at + Vector3.up * (height + 2.75f), Vector3.one * 0.3f);
            GameObject roof = Cylinder(decor, "TempleRoof", at + Vector3.up * (height + 0.18f), 7.3f, 0.36f, look.Stone);
            HideLook(roof.transform);
            GameObject dome = Cylinder(decor, "TempleDome", at + Vector3.up * (height + 1.1f), 5.4f, 1.6f, look.Stone);
            HideLook(dome.transform);
            m.Build(decor, "Temple", $"Decor_{tag}_Temple");
        }

        // Gate at the bridge, with two more busts of himself.
        private static void BuildGate(Transform decor, int side, string tag, TeamLook look, float inward)
        {
            var m = new LowPolyModel();
            float x = side * 39f;
            for (int z = -1; z <= 1; z += 2)
            {
                var pillar = new Vector3(x, 2.1f, z * 2.9f);
                var size = new Vector3(1.1f, 4.2f, 1.1f);
                m.Box(look.Stone, pillar, size, default, 0.07f)
                    .Box(look.Shade, new Vector3(x, 0.2f, z * 2.9f), new Vector3(1.24f, 0.4f, 1.24f), default, 0.05f);
                Solid(decor, "GatePillar", pillar, size);
                Banner(m, look, new Vector3(x - side * 0.58f, 2.4f, z * 2.9f), inward, 0.8f, 2.2f);
                StatueHead(m, look.Stone, look.Shade, look.Color, look.Color, new Vector3(x, 5.5f, z * 2.9f), Quaternion.Euler(0f, inward, 0f), 0.55f, look.Team == Team.Orange);
                Solid(decor, "GateHead", new Vector3(x, 5.45f, z * 2.9f), new Vector3(0.75f, 1.1f, 0.85f));
            }
            var lintel = new Vector3(x, 4.55f, 0f);
            m.Box(look.Stone, lintel, new Vector3(1.3f, 0.7f, 7.1f), default, 0.07f)
                .Box(look.Color, new Vector3(x, 4.36f, 0f), new Vector3(1.34f, 0.18f, 6.9f), default, 0.01f);
            Solid(decor, "GateLintel", lintel, new Vector3(1.3f, 0.7f, 7.1f));
            m.Build(decor, "Gate", $"Decor_{tag}_Gate");
        }

        // Shop: the counter keeps its size; a striped awning and amphoras around it.
        private static void BuildStall(Transform decor, int side, string tag, TeamLook look)
        {
            var m = new LowPolyModel();
            var at = new Vector3(side * 50f, 0f, 9f);
            m.Box(_wood, at + Vector3.up * 0.46f, new Vector3(1.96f, 0.92f, 1.96f), default, 0.04f)
                .Box(_dirt, at + Vector3.up * 0.95f, new Vector3(2.06f, 0.1f, 2.06f), default, 0.02f)
                .Box(look.Color, at + Vector3.up * 0.55f, new Vector3(2f, 0.3f, 2f), default, 0.01f);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    m.Frustum(_dirt, at + new Vector3(x * 1.45f, 1.5f, z * 1.35f), 0.07f, 0.07f, 3f + z * 0.25f, 6);
            for (int i = 0; i < 6; i++)
                m.Box(i % 2 == 0 ? look.Color : _white, at + new Vector3(-1.5f + i * 0.6f, 3.05f, 0f), new Vector3(0.6f, 0.1f, 3.3f), new Vector3(-10f, 0f, 0f), 0f);
            Solid(decor, "Awning", at + Vector3.up * 3.05f, new Vector3(3.6f, 0.1f, 3.3f), Quaternion.Euler(-10f, 0f, 0f));
            Amphora(m, at + new Vector3(side * 1.9f, 0f, 0.7f), 1.1f);
            Amphora(m, at + new Vector3(side * 2.1f, 0f, -0.1f), 0.8f);
            Amphora(m, at + new Vector3(side * -1.9f, 0f, 0.9f), 0.95f);
            m.Ball(_gold, at + new Vector3(0.55f, 1.12f, -0.5f), new Vector3(0.24f, 0.2f, 0.24f), 7, 4)
                .Ball(_gold, at + new Vector3(0.2f, 1.08f, -0.62f), new Vector3(0.16f, 0.12f, 0.16f), 7, 4);
            m.Build(decor, "Stall", $"Decor_{tag}_Stall");
        }

        // ---- Center ----

        // An old forum where the statue of the twins' father lies in pieces. Mirrored left and right.
        private static void DressCenter(Transform root)
        {
            var decor = new GameObject("Decor").transform;
            decor.SetParent(root, false);
            var island = root.Find("Island");
            HideLook(island);
            HideLook(root.Find("Generator_Marker"));
            HideLook(root.Find("RareItem_Pedestal"));
            // Same primitive as the collider, so the grass stops exactly where the ground does.
            foreach (var (name, y, h, mat) in new[] { ("Grass", CenterY - 0.4f, 0.8f, _grass), ("Dirt", CenterY - 1.4f, 1.2f, _dirt) })
            {
                GameObject slab = Cylinder(decor, name, new Vector3(0f, y, 0f), mat == _grass ? 24f : 23.9f, h, mat);
                Object.DestroyImmediate(slab.GetComponent<Collider>());
            }

            var rng = new System.Random(11);
            var m = new LowPolyModel();
            var top = Vector3.up * CenterY;
            Rock(m, top + Vector3.down * 2f, 11.4f, 11.4f, 20f, 3, rng);
            Material pave = Mat("Decor_PaveCenterA", 0xcfc8b8), paveIn = Mat("Decor_PaveCenterB", 0xd8d2c4);
            Vector3 floor = top + Vector3.up * 0.03f;
            m.Frustum(pave, top, 8.2f, 8.2f, 0.059f, 22)
                .Ring(pave, floor, 6.6f, 8.2f, 22)
                .Ring(_violet, floor, 6f, 6.6f, 22)
                .Ring(paveIn, floor, 0f, 6f, 22);

            // Ruins: never under the launch pads' flight (it comes down along x = +-6..12, z = +6..7).
            for (int s = -1; s <= 1; s += 2)
            {
                Column(m, decor, _old, top + new Vector3(s * 4.6f, 0f, 9.6f), 4f, false, 0.4f);
                Column(m, decor, _old, top + new Vector3(s * 9.4f, 0f, -4.6f), 4f, false, 0.4f);
                Column(m, decor, _old, top + new Vector3(s * 6.6f, 0f, -8.2f), 4f, true, 0.4f);
                Column(m, decor, _old, top + new Vector3(s * 9.8f, 0f, 3.8f), 3.2f, true, 0.4f);
                var drum = top + new Vector3(s * 8.3f, 0.38f, -6.6f);
                m.Frustum(_old, drum, 0.4f, 0.4f, 1.5f, 8, new Vector3(90f, s * 40f, 0f));
                Solid(decor, "Drum", drum, new Vector3(0.72f, 0.74f, 1.5f), Quaternion.Euler(0f, s * 40f, 0f));
                Bush(m, top + new Vector3(s * 3.4f, 0f, -10.6f), 0.55f, rng);
                Bush(m, top + new Vector3(s * 7.4f, 0f, 8.4f), 0.6f, rng);
            }

            // The father's head on its side, half sunk: climb on the beard, then on the head.
            var headAt = top + new Vector3(0f, 0.3f, -9.1f); // each step stays under the 1.2 m of a jump
            Quaternion lying = Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(-6f, 0f, 0f);
            const float big = 2.4f;
            StatueHead(m, _old, _oldShade, _gold, _oldShade, headAt, lying, big);
            Solid(decor, "FatherSkull", headAt + lying * new Vector3(0f, 0.2f, 0f) * big, new Vector3(1.3f, 1.35f, 1.35f) * big, lying);
            Solid(decor, "FatherJaw", headAt + lying * new Vector3(0f, -0.55f, 0.1f) * big, new Vector3(1.6f, 0.72f, 1.25f) * big, lying);
            var beard = top + new Vector3(3.35f, 0.45f, -8.9f);
            var beardSize = new Vector3(1.6f, 1.3f, 2.2f);
            m.Box(_oldShade, beard, beardSize, new Vector3(0f, 8f, 0f), 0.18f);
            Solid(decor, "FatherBeard", beard, beardSize, Quaternion.Euler(0f, 8f, 0f));

            // His open hand rises from the ground and holds the rare item (same size as the pedestal under it).
            m.Place = Matrix4x4.Translate(top + new Vector3(0f, 0f, 4f));
            m.Frustum(_old, new Vector3(0f, 0.15f, 0f), 0.62f, 0.5f, 0.4f, 8)
                .Box(_old, new Vector3(0f, 0.42f, 0f), new Vector3(1.25f, 0.36f, 1.2f), default, 0.08f);
            for (int i = 0; i < 4; i++)
                m.Box(_old, new Vector3(-0.48f + i * 0.32f, 0.66f, 0.74f), new Vector3(0.27f, 0.25f, 0.62f), new Vector3(-42f - i % 2 * 7f, 0f, 0f), 0.05f);
            m.Box(_old, new Vector3(0.78f, 0.6f, -0.1f), new Vector3(0.28f, 0.28f, 0.6f), new Vector3(-35f, 40f, 0f), 0.05f);
            // Center generator: an altar of old stone.
            m.Place = Matrix4x4.Translate(top + new Vector3(0f, 0f, -4f));
            m.Frustum(_old, new Vector3(0f, 0.06f, 0f), 1.1f, 1.05f, 0.12f, 8)
                .Box(_old, new Vector3(0f, 0.5f, 0f), new Vector3(1.02f, 1f, 1.02f), default, 0.1f)
                .Box(_gold, new Vector3(0f, 0.8f, 0f), new Vector3(1.06f, 0.12f, 1.06f), default, 0.02f);
            m.Place = Matrix4x4.identity;
            m.Build(decor, "Ruins", "Decor_Center");

            var plants = new LowPolyModel();
            for (int i = 0; i < 1100; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI, d = Mathf.Sqrt(Mathf.Lerp(8.35f * 8.35f, 11.8f * 11.8f, (float)rng.NextDouble()));
                int seed = rng.Next();
                for (int s = -1; s <= 1; s += 2) // the same on both sides
                    Tuft(plants, top + new Vector3(s * Mathf.Sin(a) * d, 0f, Mathf.Cos(a) * d), s, new System.Random(seed));
            }
            plants.Build(decor, "Plants", "Decor_CenterPlants").shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ---- Around the map ----

        // Islets and clouds, far from any flight or bridge: only there for depth.
        private static void CreateHorizon(Transform arena)
        {
            var rng = new System.Random(3);
            var m = new LowPolyModel();
            foreach (Vector4 i in new[] { new Vector4(-20f, -14f, -50f, 4f), new Vector4(-92f, 12f, 42f, 5f), new Vector4(95f, -6f, -44f, 4.5f), new Vector4(34f, 12f, -105f, 7f), new Vector4(18f, -10f, 62f, 5f), new Vector4(-50f, 16f, 100f, 7f) })
            {
                var at = new Vector3(i.x, i.y, i.z);
                m.Frustum(_grass, at, i.w, i.w, 0.7f, 10).Frustum(_dirt, at + Vector3.down * 0.9f, i.w * 0.9f, i.w * 0.98f, 1.2f, 10);
                Rock(m, at + Vector3.down * 1.4f, i.w * 0.9f, i.w * 0.9f, i.w * 2.2f, 2, rng);
                Cypress(m, at + new Vector3(i.w * 0.35f, 0.3f, 0f), i.w, rng);
                Bush(m, at + new Vector3(-i.w * 0.4f, 0.3f, i.w * 0.2f), i.w * 0.2f, rng);
            }
            for (int c = 0; c < 22; c++)
            {
                float a = c / 22f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.2f;
                float far = 105f + (float)rng.NextDouble() * 60f;
                var at = new Vector3(Mathf.Cos(a) * far, -30f + (float)rng.NextDouble() * 62f, Mathf.Sin(a) * far);
                float s = 4f + (float)rng.NextDouble() * 4f;
                Quaternion along = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f);
                for (int b = 0; b < 4; b++)
                {
                    float r = s * (b == 1 || b == 2 ? 1f : 0.65f);
                    m.Ball(_cloud, at + along * new Vector3((b - 1.5f) * s * 1.15f, (b % 2) * s * 0.15f, 0f), new Vector3(r, r * 0.7f, r), 7, 4);
                }
            }
            Renderer r0 = m.Build(arena, "Horizon", "Decor_Horizon");
            r0.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Sudden death: bits of cliff fall from under the islands (GDD section 11, cosmetic).
        private static void CreateCliffCrumble(Transform arena)
        {
            Renderer chunk = new LowPolyModel().Box(_rock, Vector3.zero, new Vector3(1f, 0.8f, 0.9f), default, 0.25f).Build(arena, "CliffCrumble", "Decor_CliffChunk");
            var crumble = chunk.gameObject.AddComponent<CliffCrumble>();
            SetRef(crumble, "mesh", chunk.GetComponent<MeshFilter>().sharedMesh);
            SetRef(crumble, "material", _rock);
            Object.DestroyImmediate(chunk);
            Object.DestroyImmediate(crumble.GetComponent<MeshFilter>());
        }

        // ---- Shapes ----

        private static void Column(LowPolyModel m, Transform decor, Material stone, Vector3 foot, float height, bool broken, float r = ColumnRadius)
        {
            float shaft = broken ? height * 0.42f : height - 0.6f;
            m.Box(stone, foot + Vector3.up * 0.15f, new Vector3(r * 2.7f, 0.3f, r * 2.7f), default, 0.04f)
                .Frustum(stone, foot + Vector3.up * (0.3f + shaft * 0.5f), r, r * 0.88f, shaft, 8);
            if (broken) m.Frustum(stone, foot + new Vector3(0.04f, 0.42f + shaft, 0f), r * 0.85f, r * 0.35f, 0.4f, 6, new Vector3(0f, 0f, 14f));
            else m.Box(stone, foot + Vector3.up * (height - 0.15f), new Vector3(r * 2.8f, 0.3f, r * 2.8f), default, 0.04f);
            float solid = broken ? shaft + 0.4f : height;
            Solid(decor, "Column", foot + Vector3.up * (solid * 0.5f), new Vector3(r * 1.8f, solid, r * 1.8f));
            Solid(decor, "ColumnBase", foot + Vector3.up * 0.15f, new Vector3(r * 2.7f, 0.3f, r * 2.7f));
        }

        // Tapered, uneven underside of an island, always inside its footprint.
        private static void Rock(LowPolyModel m, Vector3 top, float halfX, float halfZ, float depth, int bands, System.Random rng)
        {
            const int points = 12;
            var rings = new Vector3[bands + 2][];
            for (int b = 0; b < rings.Length; b++)
            {
                float t = (float)b / (bands + 1);
                float wide = Mathf.Lerp(1f, 0.1f, Mathf.Pow(t, 0.8f));
                rings[b] = new Vector3[points];
                for (int i = 0; i < points; i++)
                {
                    float a = (i + 0.5f) / points * Mathf.PI * 2f;
                    // Between a circle and a box, so the corners of a square island are held up too.
                    float c = Mathf.Cos(a), s = Mathf.Sin(a);
                    float square = 1f / Mathf.Max(Mathf.Abs(c), Mathf.Abs(s));
                    float k = Mathf.Lerp(1f, square, halfX == halfZ ? 0f : 0.75f * (1f - t)) * wide * (b == 0 ? 1f : 0.8f + 0.2f * (float)rng.NextDouble());
                    float dy = b == 0 ? 0f : ((float)rng.NextDouble() - 0.5f) * depth * 0.12f;
                    rings[b][i] = top + new Vector3(c * halfX * k, -depth * t + dy, s * halfZ * k);
                }
            }
            for (int b = 0; b + 1 < rings.Length; b++) m.Band(b % 2 == 0 ? _rock : _rockDark, rings[b], rings[b + 1], b + 2 == rings.Length);
        }

        private static void Cypress(LowPolyModel m, Vector3 foot, float height, System.Random rng)
        {
            float w = Mathf.Min(0.9f, height * 0.17f);
            float yaw = (float)rng.NextDouble() * 90f;
            (m.WindRoot, m.WindHeight, m.WindPhase) = (foot.y, height + 0.6f, yaw / 90f);
            m.Frustum(_dirt, foot + Vector3.up * 0.4f, 0.2f, 0.15f, 0.9f, 5)
                .Ball(_leaf, foot + Vector3.up * (0.6f + height * 0.28f), new Vector3(w, height * 0.3f, w), 7, 4)
                .Ball(_leaf, foot + Vector3.up * (0.6f + height * 0.52f), new Vector3(w * 0.82f, height * 0.3f, w * 0.82f), 7, 4)
                .Ball(_leaf, foot + Vector3.up * (0.6f + height * 0.74f), new Vector3(w * 0.52f, height * 0.28f, w * 0.52f), 7, 4);
            // Tufts of leaves break the smooth outline.
            for (int i = 0; i < 46; i++)
            {
                float t = (float)rng.NextDouble(), a = (float)rng.NextDouble() * 360f;
                float radius = w * Mathf.Sqrt(Mathf.Max(0.02f, 1f - t * t)) * 0.92f;
                Vector3 at = foot + Quaternion.Euler(0f, a, 0f) * Vector3.forward * radius + Vector3.up * (0.55f + height * (0.1f + t * 0.8f));
                m.Frustum(_leaf, at, 0.13f, 0f, 0.5f, 4, new Vector3(24f, a, 0f));
            }
            m.WindHeight = 0f;
        }

        private static void Bush(LowPolyModel m, Vector3 foot, float r, System.Random rng)
        {
            float lean = (float)rng.NextDouble() * 0.4f;
            (m.WindRoot, m.WindHeight, m.WindPhase) = (foot.y, r * 1.2f, lean);
            m.Ball(_leafLight, foot + Vector3.up * r * 0.4f, new Vector3(r, r * 0.8f, r), 7, 4)
                .Ball(_leafLight, foot + new Vector3(r * 0.7f, r * 0.25f, r * lean), Vector3.one * r * 0.6f, 8, 4);
            m.WindHeight = 0f;
        }

        // A few blades of grass, sometimes a flower or a pebble.
        private static void Tuft(LowPolyModel m, Vector3 foot, int side, System.Random rng)
        {
            float R(float from, float to) => Mathf.Lerp(from, to, (float)rng.NextDouble());
            float kind = R(0f, 1f);
            if (kind < 0.025f)
            {
                float r = R(0.05f, 0.13f);
                m.Ball(_rock, foot + Vector3.up * r * 0.2f, new Vector3(r, r * 0.6f, r * 0.8f), 6, 3);
                return;
            }
            float tall = R(0.12f, 0.28f);
            (m.WindRoot, m.WindHeight, m.WindPhase) = (foot.y, 0.26f, R(0f, 1f));
            int blades = 4 + rng.Next(3);
            for (int b = 0; b < blades; b++)
            {
                var off = new Vector3(side * R(-0.09f, 0.09f), -0.01f, R(-0.09f, 0.09f));
                m.Blade(rng.Next(3) == 0 ? _bladeLight : _blade, foot + off, side * R(0f, 360f), R(0.03f, 0.055f), tall * R(0.6f, 1.1f), R(0.02f, 0.1f));
            }
            if (kind > 0.955f)
            {
                Material petal = _petals[rng.Next(_petals.Length)];
                Vector3 at = foot + Vector3.up * (tall + 0.06f);
                m.Blade(_blade, foot, side * R(0f, 360f), 0.02f, tall + 0.06f, 0f)
                    .Frustum(petal, at, 0.015f, 0.055f, 0.035f, 6);
            }
            m.WindHeight = 0f;
        }

        private static void Amphora(LowPolyModel m, Vector3 foot, float s) =>
            m.Frustum(_clay, foot + Vector3.up * 0.15f * s, 0.16f * s, 0.32f * s, 0.3f * s, 8)
                .Frustum(_clay, foot + Vector3.up * 0.5f * s, 0.32f * s, 0.34f * s, 0.4f * s, 8)
                .Frustum(_clay, foot + Vector3.up * 0.82f * s, 0.34f * s, 0.12f * s, 0.26f * s, 8)
                .Frustum(_clay, foot + Vector3.up * 1.02f * s, 0.11f * s, 0.17f * s, 0.16f * s, 8);

        // Hanging cloth with the team's white sign, facing yaw.
        private static void Banner(LowPolyModel m, TeamLook look, Vector3 center, float yawDeg, float w, float h)
        {
            Matrix4x4 before = m.Place;
            m.Place = before * Matrix4x4.TRS(center, Quaternion.Euler(0f, yawDeg, 0f), Vector3.one);
            Material cloth = look.Cloth;
            // Held by the pole: the lower, the freer. World heights, as the mesh is built in place.
            (m.WindRoot, m.WindHeight, m.WindPhase) = (center.y + h * 0.5f, -h, center.x * 0.37f);
            // In strips, so the cloth can bend.
            const int strips = 8;
            for (int i = 0; i < strips; i++)
                m.Box(cloth, new Vector3(0f, h * (0.5f - (i + 0.5f) / strips), 0f), new Vector3(w, h / strips, 0.04f), default, 0f);
            m.Frustum(_gold, new Vector3(0f, h * 0.5f, 0f), 0.06f, 0.06f, w + 0.3f, 6, new Vector3(0f, 0f, 90f))
                .Box(cloth, new Vector3(0f, -h * 0.5f, 0f), new Vector3(w * 0.7f, w * 0.7f, 0.035f), new Vector3(0f, 0f, 45f), 0f);
            TeamSigns.Add(m, _clothWhite, look.Team, new Vector3(0f, h * 0.12f, 0.04f), w * 0.26f, w * 0.06f);
            m.WindHeight = 0f;
            m.Place = before;
        }

        // A still head of Bustus (or of his father) for the statues.
        private static void StatueHead(LowPolyModel m, Material stone, Material shade, Material laurel, Material eyes, Vector3 at, Quaternion rot, float scale, bool broadLeaves = false)
        {
            Matrix4x4 before = m.Place;
            m.Place = before * Matrix4x4.TRS(at, rot, Vector3.one * scale);
            BustusBuilder.AddSkull(m, stone, shade, laurel, broadLeaves);
            m.Box(stone, new Vector3(0f, -0.82f, 0.72f), new Vector3(0.85f, 0.36f, 0.42f), default, 0.08f)
                .Frustum(stone, new Vector3(0f, 0.02f, 0.98f), 0.38f, 0.13f, 0.95f, 4, new Vector3(116f, 0f, 0f), new Vector3(0.85f, 1f, 1.1f))
                .Box(_dark, new Vector3(0f, -0.46f, 0.71f), new Vector3(0.55f, 0.08f, 0.12f), new Vector3(0f, 0f, 7f), 0f);
            for (int s = -1; s <= 1; s += 2)
                m.Ball(eyes, new Vector3(s * 0.34f, 0.24f, 0.62f), Vector3.one * 0.17f, 8, 5)
                    .Box(shade, new Vector3(s * 0.34f, 0.37f, 0.72f), new Vector3(0.44f, 0.16f, 0.3f), default, 0.03f)
                    .Box(shade, new Vector3(s * 0.34f, 0.5f, 0.74f), new Vector3(0.5f, 0.13f, 0.22f), new Vector3(0f, 0f, s * 14f), 0.03f);
            m.Place = before;
        }

        // ---- Helpers ----

        // Collider only: what it covers is drawn by the merged decor meshes.
        private static void Solid(Transform parent, string name, Vector3 center, Vector3 size, Quaternion? rotation = null)
        {
            var go = new GameObject("Solid_" + name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(center, rotation ?? Quaternion.identity);
            go.AddComponent<BoxCollider>().size = size;
        }

        private static void HideLook(Transform t)
        {
            Object.DestroyImmediate(t.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(t.GetComponent<MeshFilter>());
        }
    }
}
