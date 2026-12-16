using System.Collections.Generic;
using BustWars.Game.Ambient;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static BustWars.Editor.DecorBuilder;
using static BustWars.Editor.GreyboxKit;

namespace BustWars.Editor
{
    /// <summary>
    /// Everything that moves around the match without playing a part in it: birds, butterflies, drifting clouds, the
    /// balloon, leaves, fireflies, torches, water and the storm (GDD section 11). No collider, nothing networked.
    /// </summary>
    public static class LifeBuilder
    {
        private const float CenterY = 2f;

        public static void Build(Transform arena)
        {
            var life = new GameObject("Life").transform;
            life.SetParent(arena, false);
            BuildClouds(life);
            BuildBalloon(life);
            BuildBirds(life);
            BuildButterflies(life);
            BuildLeaves(life);
            BuildFireflies(life);
            BuildTorches(life);
            for (int side = -1; side <= 1; side += 2) BuildFountain(life, side);
            BuildStorm(life);
        }

        // ---- Sky ----

        // Two rings of clouds at different speeds, outside the islets.
        private static void BuildClouds(Transform life)
        {
            Material cloud = Mat("Decor_Cloud", 0xf8fafc);
            cloud.SetColor("_EmissionColor", new Color(0.07f, 0.08f, 0.1f)); // light goes through a cloud
            var rng = new System.Random(3);
            for (int ring = 0; ring < 2; ring++)
            {
                var m = new LowPolyModel();
                for (int c = 0; c < 11; c++)
                {
                    float a = (c + ring * 0.5f) / 11f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.3f;
                    float far = (ring == 0 ? 128f : 152f) + (float)rng.NextDouble() * 18f;
                    var at = new Vector3(Mathf.Cos(a) * far, -30f + (float)rng.NextDouble() * 66f, Mathf.Sin(a) * far);
                    float s = 4.5f + (float)rng.NextDouble() * 4f;
                    Quaternion along = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f);
                    for (int b = 0; b < 4; b++)
                    {
                        float r = s * (b == 1 || b == 2 ? 1f : 0.65f);
                        m.Ball(cloud, at + along * new Vector3((b - 1.5f) * s * 1.15f, (b % 2) * s * 0.15f, 0f), new Vector3(r, r * 0.7f, r), 7, 4);
                    }
                }
                Renderer clouds = NoShadow(m.Build(life, "Clouds_" + ring, "Life_Clouds" + ring));
                SetFloat(clouds.gameObject.AddComponent<SlowTurn>(), "degPerSec", ring == 0 ? 0.35f : 0.22f);
            }
        }

        private static void BuildBalloon(Transform life)
        {
            Material cream = Mat("Life_ClothCream", 0xf3e9d2), violet = Mat("Life_ClothViolet", 0x8b5cf6), dark = GetMaterial("Bustus_Mouth", Color.black);
            Material white = GetMaterial("Eye_White", Color.white), gold = GetMaterial("Greybox_Gold", Color.yellow), wood = Mat("Decor_Wood", 0xb8794a);
            const float r = 7f;
            var m = new LowPolyModel();
            const int bands = 9;
            for (int i = 0; i < bands; i++)
            {
                float from = Mathf.Lerp(-62f, 90f, (float)i / bands) * Mathf.Deg2Rad, to = Mathf.Lerp(-62f, 90f, (i + 1f) / bands) * Mathf.Deg2Rad;
                float low = Mathf.Sin(from) * r * 1.08f, high = Mathf.Sin(to) * r * 1.08f;
                m.Frustum(i % 2 == 0 ? violet : cream, Vector3.up * (low + high) * 0.5f, Mathf.Cos(from) * r, Mathf.Cos(to) * r, high - low, 14);
            }
            // His face, drawn big: it must read from the other side of the map.
            for (int s = -1; s <= 1; s += 2)
                m.Ball(white, new Vector3(s * 2.2f, 1.1f, 6.1f), Vector3.one * 1.15f)
                    .Ball(dark, new Vector3(s * 2.1f, 0.8f, 7f), Vector3.one * 0.5f)
                    .Box(dark, new Vector3(s * 2.2f, 2.5f, 6.5f), new Vector3(2.7f, 0.6f, 0.9f), new Vector3(0f, s * 15f, s * 14f), 0.1f);
            m.Frustum(cream, new Vector3(0f, -0.3f, 7.4f), 1.5f, 0.5f, 3.6f, 4, new Vector3(116f, 0f, 0f), new Vector3(0.85f, 1f, 1.1f))
                .Box(dark, new Vector3(0f, -3f, 6.3f), new Vector3(3f, 0.5f, 0.8f), new Vector3(20f, 0f, 7f), 0.1f);
            for (int i = 0; i < 22; i++)
            {
                float a = (i + 0.5f) / 22f * 360f;
                if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 14f) continue;
                Vector3 around = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                m.Frustum(gold, around * 5.4f + Vector3.up * (5.1f + 0.3f * (i % 2)), 0.85f, 0f, 2.6f, 3, new Vector3(62f, a + 35f, 0f));
            }
            const float basket = -12f;
            m.Frustum(gold, new Vector3(0f, -6.9f, 0f), 2.3f, 3.2f, 0.9f, 14)
                .Box(wood, new Vector3(0f, basket, 0f), new Vector3(2.6f, 1.8f, 2.6f), default, 0.2f)
                .Box(gold, new Vector3(0f, basket + 0.9f, 0f), new Vector3(2.9f, 0.3f, 2.9f), default, 0.1f);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    m.Frustum(wood, new Vector3(x * 1.45f, (basket - 6.3f) * 0.5f, z * 1.45f), 0.06f, 0.06f, 5f, 4, new Vector3(z * 4f, 0f, -x * 4f));
            Renderer envelope = NoShadow(m.Build(life, "Balloon", "Life_Balloon"));

            var burner = new GameObject("Burner").transform;
            burner.SetParent(envelope.transform, false);
            burner.localPosition = new Vector3(0f, -10f, 0f);
            burner.localScale = Vector3.one * 5f;
            Transform flame = BuildFlame(burner);
            SetRef(envelope.gameObject.AddComponent<Balloon>(), "flame", flame);
        }

        // ---- Animals ----

        private static void BuildBirds(Transform life)
        {
            Material white = Mat("Life_BirdWhite", 0xf6f3ec), grey = Mat("Life_BirdGrey", 0xc4cad2), dark = Mat("Life_BirdDark", 0x3f444d), beak = Mat("Life_BirdBeak", 0xf2a52a);
            // Feet at the origin, beak toward +Z, 40 cm long.
            Renderer body = NoShadow(new LowPolyModel()
                .Ball(white, new Vector3(0f, 0.13f, 0f), new Vector3(0.075f, 0.08f, 0.15f))
                .Ball(white, new Vector3(0f, 0.22f, 0.12f), Vector3.one * 0.062f)
                .Frustum(beak, new Vector3(0f, 0.215f, 0.2f), 0.022f, 0f, 0.07f, 4, new Vector3(90f, 0f, 0f))
                .Ball(dark, new Vector3(0.05f, 0.235f, 0.145f), Vector3.one * 0.013f, 6, 4)
                .Ball(dark, new Vector3(-0.05f, 0.235f, 0.145f), Vector3.one * 0.013f, 6, 4)
                .Box(grey, new Vector3(0f, 0.14f, -0.19f), new Vector3(0.09f, 0.018f, 0.15f), new Vector3(8f, 0f, 0f), 0f)
                .Box(beak, new Vector3(0.03f, 0.03f, 0.01f), new Vector3(0.012f, 0.07f, 0.012f), default, 0f)
                .Box(beak, new Vector3(-0.03f, 0.03f, 0.01f), new Vector3(0.012f, 0.07f, 0.012f), default, 0f)
                .Build(life, "BirdTemplate", "Life_BirdBody"));
            var bird = body.gameObject.AddComponent<Bird>();
            for (int side = -1; side <= 1; side += 2)
            {
                // Toward +X; the left one is its mirror.
                Transform wing = NoShadow(new LowPolyModel()
                    .Frustum(grey, new Vector3(0.12f, 0f, 0f), 0.085f, 0.07f, 0.24f, 4, new Vector3(0f, 0f, -90f), new Vector3(0.13f, 1f, 1f))
                    .Frustum(dark, new Vector3(0.32f, 0f, -0.02f), 0.07f, 0.012f, 0.16f, 4, new Vector3(0f, 0f, -90f), new Vector3(0.12f, 1f, 1f))
                    .Build(body.transform, side < 0 ? "Wing_L" : "Wing_R", "Life_BirdWing")).transform;
                wing.localPosition = new Vector3(side * 0.05f, 0.17f, 0.03f);
                wing.localScale = new Vector3(side, 1f, 1f);
                SetRef(bird, side < 0 ? "leftWing" : "rightWing", wing);
            }
            body.gameObject.SetActive(false);

            AddUnder(life, new GameObject("Flocks").AddComponent<Flocks>(), "birdTemplate", bird);

            var perches = new List<Vector3>();
            for (int s = -1; s <= 1; s += 2)
            {
                perches.Add(new Vector3(s * 55.1f, 4.84f, 5.8f));
                perches.Add(new Vector3(s * 55.7f, 4.84f, 5.55f));
                perches.Add(new Vector3(s * 59.9f, 4.84f, -5.75f));
                perches.Add(new Vector3(s * 39f, 4.9f, 1.1f));
                perches.Add(new Vector3(s * 39.2f, 4.9f, -0.7f));
                perches.Add(new Vector3(s * 4.6f, CenterY + 4f, 9.6f));
                perches.Add(new Vector3(s * 9.4f, CenterY + 4f, -4.6f));
            }
            var perched = new GameObject("PerchedBirds").AddComponent<PerchedBirds>();
            AddUnder(life, perched, "birdTemplate", bird);
            SetPoints(perched, "perches", perches);
        }

        private static void BuildButterflies(Transform life)
        {
            var root = new GameObject("Butterflies").AddComponent<Butterflies>();
            root.transform.SetParent(life, false);
            var templates = new List<Object>();
            foreach (var (name, rgb) in new[] { ("Yellow", 0xf9dc4a), ("White", 0xfffaf0), ("Pink", 0xf08cc0) })
            {
                Material color = Mat("Life_Butterfly" + name, rgb), dark = Mat("Life_BirdDark", 0x3f444d);
                var one = new GameObject("Butterfly" + name).transform;
                one.SetParent(root.transform, false);
                for (int side = -1; side <= 1; side += 2)
                {
                    Transform wing = NoShadow(new LowPolyModel()
                        .Ball(color, new Vector3(0.062f, 0f, 0.035f), new Vector3(0.062f, 0.004f, 0.05f), 8, 4)
                        .Ball(color, new Vector3(0.045f, 0f, -0.04f), new Vector3(0.045f, 0.004f, 0.04f), 8, 4)
                        .Ball(dark, new Vector3(0.1f, 0f, 0.05f), new Vector3(0.02f, 0.006f, 0.024f), 6, 4)
                        .Build(one, side < 0 ? "Wing_L" : "Wing_R", "Life_Butterfly" + name)).transform;
                    wing.localScale = new Vector3(side, 1f, 1f);
                }
                one.gameObject.SetActive(false);
                templates.Add(one);
            }
            SetList(root, "templates", templates);

            var gardens = new List<Vector3>();
            for (int s = -1; s <= 1; s += 2)
            {
                foreach (Vector2 g in new[] { new Vector2(46.5f, 12.8f), new Vector2(60f, 11f), new Vector2(42f, -9f), new Vector2(55f, -12.5f), new Vector2(41.5f, 5.5f) })
                    gardens.Add(new Vector3(s * g.x, 0f, g.y));
                gardens.Add(new Vector3(s * 8.2f, CenterY, 6.5f));
                gardens.Add(new Vector3(s * 5.5f, CenterY, -9f));
            }
            SetPoints(root, "gardens", gardens);
        }

        // ---- In the wind, at sunset ----

        private static void BuildLeaves(Transform life)
        {
            var root = new GameObject("WindLeaves").AddComponent<MoodParticles>();
            root.transform.SetParent(life, false);
            var systems = new List<Object>();
            foreach (var (name, rgb, size) in new[] { ("Leaf", 0x8fb84a, new Vector3(0.055f, 0.07f, 0.1f)), ("Petal", 0xf3a3c6, new Vector3(0.04f, 0.05f, 0.04f)) })
            {
                Material mat = Mat("Life_" + name, rgb);
                Renderer shape = new LowPolyModel()
                    // Flat and pointed: half width, then the length on each side of the widest part.
                    .Frustum(mat, Vector3.back * size.y * 0.5f, 0f, size.x, size.y, 6, new Vector3(90f, 0f, 0f), new Vector3(1f, 1f, 0.06f))
                    .Frustum(mat, Vector3.forward * size.z * 0.5f, size.x, 0f, size.z, 6, new Vector3(90f, 0f, 0f), new Vector3(1f, 1f, 0.06f))
                    .Build(root.transform, "Shape", "Life_" + name);
                Mesh mesh = shape.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(shape.gameObject);

                ParticleSystem ps = Particles(root.transform, name, mat, 250, 6f, 8f, 0.7f, 1.4f, Color.white, new Vector3(36f, 7f, 36f));
                var main = ps.main;
                main.startRotation3D = true;
                var turn = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startRotationX = turn; main.startRotationY = turn; main.startRotationZ = turn;
                var spin = ps.rotationOverLifetime;
                spin.enabled = true;
                spin.separateAxes = true;
                var spins = new ParticleSystem.MinMaxCurve(-3f, 3f);
                spin.x = spins; spin.y = spins; spin.z = spins;
                var wind = ps.velocityOverLifetime;
                wind.enabled = true;
                wind.space = ParticleSystemSimulationSpace.World;
                wind.x = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
                wind.y = new ParticleSystem.MinMaxCurve(-0.75f, -0.35f);
                wind.z = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
                Wander(ps, 0.7f);
                GrowAndShrink(ps);
                var renderer = ps.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.mesh = mesh;
                renderer.alignment = ParticleSystemRenderSpace.World;
                renderer.enableGPUInstancing = false; // the game's shader does not read instanced particles
                systems.Add(ps);
            }
            SetList(root, "systems", systems);
            SetVector(root, "ratePerSec", new Vector3(3f, 4f, 14f));
            SetFloat(root, "stormSpeed", 2.6f);
            SetBool(root, "aroundCamera", true);
            SetVector(root, "cameraOffset", new Vector3(-7f, 3f, -3f)); // upwind
        }

        private static void BuildFireflies(Transform life)
        {
            Material glow = Glow("Life_Firefly", new Color(1.7f, 2.2f, 0.45f, 1f), 1f);
            var root = new GameObject("Fireflies").AddComponent<MoodParticles>();
            root.transform.SetParent(life, false);
            var systems = new List<Object>();
            foreach (var (at, box) in new[] { (new Vector3(-50f, 0.9f, 0f), new Vector3(23f, 1.5f, 29f)), (new Vector3(50f, 0.9f, 0f), new Vector3(23f, 1.5f, 29f)), (new Vector3(0f, CenterY + 0.9f, 0f), new Vector3(16f, 1.5f, 16f)) })
            {
                ParticleSystem ps = Particles(root.transform, "Fireflies", glow, 120, 5f, 8f, 0.12f, 0.2f, Color.white, box);
                ps.transform.localPosition = at;
                Wander(ps, 0.5f);
                // They glow softly, twice in their life.
                var fade = ps.colorOverLifetime;
                fade.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.1f, 0.45f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
                fade.color = gradient;
                systems.Add(ps);
            }
            SetList(root, "systems", systems);
            SetVector(root, "ratePerSec", new Vector3(0f, 13f, 0f));
        }

        private static void BuildTorches(Transform life)
        {
            Material wood = Mat("Decor_Dirt", 0x7a4a2b), gold = GetMaterial("Greybox_Gold", Color.yellow);
            var root = new GameObject("Torches").AddComponent<Torches>();
            root.transform.SetParent(life, false);
            var m = new LowPolyModel();
            var flames = new List<Object>();

            void Torch(Vector3 wall, Vector3 outward)
            {
                // Held out from the wall, leaning a little.
                Vector3 bowl = wall + outward * 0.34f + Vector3.up * 0.3f;
                Vector3 lean = Quaternion.FromToRotation(Vector3.up, outward * 0.34f + Vector3.up * 0.45f).eulerAngles;
                m.Frustum(wood, wall + outward * 0.19f + Vector3.up * 0.06f, 0.035f, 0.05f, 0.56f, 6, lean)
                    .Box(gold, wall + outward * 0.04f + Vector3.down * 0.08f, new Vector3(0.18f, 0.22f, 0.18f), default, 0.03f)
                    .Frustum(gold, bowl, 0.07f, 0.14f, 0.16f, 8);
                var at = new GameObject("Torch").transform;
                at.SetParent(root.transform, false);
                at.localPosition = bowl + Vector3.up * 0.06f;
                flames.Add(BuildFlame(at));
            }

            for (int s = -1; s <= 1; s += 2)
            {
                var back = new Vector3(s, 0f, 0f); // toward the base, away from the middle of the map
                for (int z = -1; z <= 1; z += 2) Torch(new Vector3(s * 39.55f, 2.3f, z * 2.9f), back);
                Torch(new Vector3(s * 53.6f, 2.3f, 5.38f), Vector3.back);
                Torch(new Vector3(s * 58.4f, 2.3f, 5.38f), Vector3.back);
                Torch(new Vector3(s * 58.4f, 2.3f, -5.38f), Vector3.forward);
                Torch(new Vector3(s * 4.6f, CenterY + 2.3f, 9.23f), Vector3.back);
                Torch(new Vector3(s * 9.4f, CenterY + 2.3f, -4.23f), Vector3.forward);
            }
            m.Build(root.transform, "Brackets", "Life_Torches");
            SetList(root, "flames", flames);
        }

        /// <summary>A little fire standing on the parent, with its halo. Scaled by whoever lights it.</summary>
        private static Transform BuildFlame(Transform parent)
        {
            Material inside = Mat("Life_FlameInside", 0xffd84a), outside = Mat("Life_FlameOutside", 0xff7d1f);
            inside.SetColor("_EmissionColor", new Color(1.5f, 0.8f, 0.08f));
            outside.SetColor("_EmissionColor", new Color(1.5f, 0.3f, 0.02f));
            Renderer flame = NoShadow(new LowPolyModel()
                .Ball(inside, new Vector3(0f, 0.1f, 0f), new Vector3(0.1f, 0.12f, 0.1f))
                .Frustum(outside, new Vector3(0f, 0.28f, 0f), 0.095f, 0f, 0.36f, 6)
                .Frustum(outside, new Vector3(0.05f, 0.2f, 0.03f), 0.06f, 0f, 0.26f, 5, new Vector3(0f, 0f, -16f))
                .Frustum(outside, new Vector3(-0.05f, 0.19f, -0.02f), 0.06f, 0f, 0.24f, 5, new Vector3(0f, 0f, 18f))
                .Build(parent, "Flame", "Life_Flame"));
            ParticleSystem halo = Particles(flame.transform, "Halo", Glow("Life_Halo", new Color(1.3f, 0.6f, 0.16f, 1f), 1f), 8, 0.8f, 1.2f, 1.5f, 2.1f, new Color(1f, 1f, 1f, 0.16f), Vector3.zero);
            halo.transform.localPosition = Vector3.up * 0.2f;
            var main = halo.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = halo.emission;
            emission.rateOverTime = 5f;
            GrowAndShrink(halo);
            return flame.transform;
        }

        // ---- Water ----

        private static void BuildFountain(Transform life, int side)
        {
            Material water = Mat("Decor_Water", 0x5ec4ee), gold = GetMaterial("Greybox_Gold", Color.yellow);
            water.SetFloat("_Ripple", 0.006f);
            var at = new Vector3(side * 44f, 0f, 0f);
            // Around its own origin: the rings start from the middle of the basin.
            Renderer basin = NoShadow(new LowPolyModel().Ring(water, Vector3.zero, 0f, 1.06f, 24).Build(life, "FountainWater", "Life_FountainWater", at + Vector3.up * 0.15f));
            var source = basin.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1.5f;
            source.maxDistance = 9f;
            basin.gameObject.AddComponent<WaterSound>();

            var spouts = new LowPolyModel();
            for (int z = -1; z <= 1; z += 2)
            {
                spouts.Frustum(gold, new Vector3(0f, 0.5f, z * 0.54f), 0.08f, 0.05f, 0.12f, 8, new Vector3(z * 90f, 0f, 0f));
                ParticleSystem jet = Particles(basin.transform, "Jet", Glow("Life_Spray", new Color(0.75f, 0.92f, 1f, 1f), 1f), 60, 0.36f, 0.42f, 0.07f, 0.13f, new Color(1f, 1f, 1f, 0.75f), Vector3.zero);
                jet.transform.localPosition = new Vector3(0f, 0.5f, z * 0.6f);
                jet.transform.localRotation = Quaternion.Euler(z > 0 ? -25f : 205f, 0f, 0f);
                var main = jet.main;
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1f);
                main.gravityModifier = 0.9f;
                var emission = jet.emission;
                emission.rateOverTime = 70f;
                var shape = jet.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 4f;
                shape.radius = 0.015f;
            }
            spouts.Build(basin.transform, "Spouts", "Life_Spouts");
        }

        // ---- Storm ----

        private static void BuildStorm(Transform life)
        {
            var storm = new GameObject("Storm").AddComponent<Storm>();
            storm.transform.SetParent(life, false);
            Material rain = Glow("Life_Rain", new Color(0.7f, 0.82f, 1f, 0.22f), 0f);
            ParticleSystem drops = Particles(storm.transform, "Drops", rain, 3000, 1f, 1f, 0.009f, 0.016f, Color.white, Vector3.zero);
            var stretched = drops.GetComponent<ParticleSystemRenderer>();
            stretched.renderMode = ParticleSystemRenderMode.Stretch;
            stretched.velocityScale = 0.03f;
            stretched.lengthScale = 1f;

            ParticleSystem splashes = Particles(storm.transform, "Splashes", Glow("Life_RainSplash", new Color(0.7f, 0.82f, 1f, 0.55f), 1f), 900, 0.14f, 0.24f, 0.05f, 0.09f, Color.white, Vector3.zero);
            var main = splashes.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            main.gravityModifier = 0.9f;
            var shape = splashes.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.02f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            foreach (ParticleSystem ps in new[] { drops, splashes })
            {
                var emission = ps.emission;
                emission.enabled = false; // the script sends every drop
            }

            Material light = Glow("Life_Lightning", new Color(1.7f, 2.2f, 5f, 1f), 0f);
            var bolts = new List<Object>();
            for (int i = 0; i < 4; i++)
            {
                var bolt = new GameObject(i == 0 ? "Bolt" : "Branch_" + i).AddComponent<LineRenderer>();
                bolt.transform.SetParent(storm.transform, false);
                bolt.sharedMaterial = light;
                bolt.shadowCastingMode = ShadowCastingMode.Off;
                bolt.receiveShadows = false;
                bolt.widthMultiplier = i == 0 ? 1.1f : 0.5f;
                bolt.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0.25f);
                bolt.enabled = false;
                bolts.Add(bolt);
            }

            var sound = storm.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 0f;
            SetRef(storm, "rainSource", sound);
            SetRef(storm, "drops", drops);
            SetRef(storm, "splashes", splashes);
            SetList(storm, "bolts", bolts);
        }

        // ---- Helpers ----

        // Endless system in the world, emitting nothing by itself until its rate is set.
        private static ParticleSystem Particles(Transform parent, string name, Material mat, int max, float minLife, float maxLife,
            float minSize, float maxSize, Color color, Vector3 box)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = max;
            main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startSpeed = 0f;
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = box != Vector3.zero;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box == Vector3.zero ? Vector3.one : box;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        private static void Wander(ParticleSystem ps, float strength)
        {
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = strength;
            noise.frequency = 0.35f;
            noise.scrollSpeed = 0.2f;
            noise.quality = ParticleSystemNoiseQuality.Medium;
        }

        private static void GrowAndShrink(ParticleSystem ps)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.85f, 1f), new Keyframe(1f, 0f)));
        }

        private static Material Glow(string name, Color color, float soft)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("BustWars/Glow"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Soft", soft);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Renderer NoShadow(Renderer r)
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }

        private static void AddUnder(Transform parent, Component target, string field, Object value)
        {
            target.transform.SetParent(parent, false);
            SetRef(target, field, value);
        }

        private static void Set(Object target, string field, System.Action<SerializedProperty> write)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
            {
                Debug.LogError($"Life builder: field '{field}' not found on {target.GetType().Name}.");
                return;
            }
            write(p);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Object target, string field, float value) => Set(target, field, p => p.floatValue = value);
        private static void SetBool(Object target, string field, bool value) => Set(target, field, p => p.boolValue = value);
        private static void SetVector(Object target, string field, Vector3 value) => Set(target, field, p => p.vector3Value = value);

        private static void SetPoints(Object target, string field, List<Vector3> values) => Set(target, field, p =>
        {
            p.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) p.GetArrayElementAtIndex(i).vector3Value = values[i];
        });

        private static void SetList(Object target, string field, List<Object> values) => Set(target, field, p =>
        {
            p.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        });
    }
}
