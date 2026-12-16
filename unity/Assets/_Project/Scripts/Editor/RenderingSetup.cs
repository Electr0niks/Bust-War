using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BustWars.Editor
{
    /// <summary>
    /// M6: the final look (GDD section 11): opaque materials use the game's shader with the surface of what they
    /// are (stone, metal, cloth...), both URP renderers get the discreet outlines and contact shadows, scenes get the
    /// sky, depth fog and color grading. Safe to run again: the values here always win.
    /// </summary>
    [NoAutoStaticsCleanup] // constant lists
    public static class RenderingSetup
    {
        private const string MaterialDir = "Assets/_Project/Materials";
        private const string OutlineMaterialPath = MaterialDir + "/Render_Outline.mat";
        private const string SkyMaterialPath = MaterialDir + "/Render_Sky.mat";
        private const string VolumePath = MaterialDir + "/Render_Volume.asset";
        private const string FeatureName = "BustWars Outline";
        private static readonly string[] RendererPaths = { "Assets/Settings/PC_Renderer.asset", "Assets/Settings/Mobile_Renderer.asset" };

        public static Shader GameShader => Shader.Find("BustWars/Stylized");

        [MenuItem("Bust Wars/Apply Rendering")]
        public static void Apply()
        {
            int converted = ConvertMaterials();
            Material outline = GetOrCreate(OutlineMaterialPath, "BustWars/Outline");
            outline.SetColor("_OutlineColor", new Color(0.35f, 0.3f, 0.4f, 0.45f));
            outline.SetFloat("_NormalThreshold", 1f); // silhouettes only, no line on every edge
            outline.SetFloat("_FadeStart", 25f);
            outline.SetFloat("_FadeEnd", 90f);
            EditorUtility.SetDirty(outline);
            foreach (string path in RendererPaths)
            {
                AddOutlineFeature(path, outline);
                SetContactShadows(path);
            }
            SetShadows();
            Material sky = GetOrCreate(SkyMaterialPath, "BustWars/SkyGradient");
            sky.SetColor("_TopColor", new Color(0.12f, 0.36f, 0.8f)); // same as PhaseAmbience's clear sky
            sky.SetColor("_HorizonColor", new Color(0.6f, 0.8f, 0.95f));
            sky.SetColor("_BottomColor", new Color(0.3f, 0.52f, 0.82f));
            EditorUtility.SetDirty(sky);
            GetVolumeProfile();
            AssetDatabase.SaveAssets();
            Debug.Log($"Rendering applied: {converted} materials converted.");
        }

        /// <summary>Scene part, called by the scene builders after the sun: sky, fog, bloom.</summary>
        public static void SetUpScene()
        {
            RenderSettings.skybox = GetOrCreate(SkyMaterialPath, "BustWars/SkyGradient");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 260f;
            RenderSettings.fogColor = new Color(0.6f, 0.8f, 0.95f);
            RenderSettings.ambientSkyColor = new Color(0.5f, 0.64f, 0.92f); // cool blue in the shadows
            var volume = new GameObject("PostProcessing").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = GetVolumeProfile();
        }

        private static int ConvertMaterials()
        {
            Shader toon = GameShader;
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { MaterialDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;
                if (mat.shader == toon) { SetSurface(mat); continue; }
                if (mat.shader.name != "Universal Render Pipeline/Lit") continue;
                if (mat.name == "Greybox_Template") continue; // the Lit template for see-through materials
                if (mat.HasProperty("_Surface") && mat.GetFloat("_Surface") > 0.5f) continue; // see-through previews stay Lit
                Color color = mat.GetColor("_BaseColor");
                Texture map = mat.GetTexture("_BaseMap");
                Color emission = mat.IsKeywordEnabled("_EMISSION") ? mat.GetColor("_EmissionColor") : Color.black;
                int queue = mat.renderQueue;
                mat.shader = toon;
                mat.SetColor("_BaseColor", color);
                mat.SetTexture("_BaseMap", map);
                mat.SetColor("_EmissionColor", emission);
                mat.renderQueue = queue <= (int)RenderQueue.GeometryLast ? -1 : queue;
                mat.shaderKeywords = new string[0];
                SetSurface(mat);
                EditorUtility.SetDirty(mat);
                count++;
            }
            return count;
        }

        private static Material GetOrCreate(string path, string shaderName)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find(shaderName));
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void AddOutlineFeature(string rendererPath, Material outline)
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (data == null || data.rendererFeatures.Any(f => f != null && f.name == FeatureName)) return;
            var feature = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
            feature.name = FeatureName;
            feature.passMaterial = outline;
            feature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents;
            feature.fetchColorBuffer = true;
            feature.requirements = ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal;
            AssetDatabase.AddObjectToAsset(feature, data);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

            var so = new SerializedObject(data);
            SerializedProperty list = so.FindProperty("m_RendererFeatures");
            SerializedProperty map = so.FindProperty("m_RendererFeatureMap");
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feature;
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
            so.ApplyModifiedPropertiesWithoutUndo();
            data.SetDirty();
            EditorUtility.SetDirty(data);
        }

        // Name contains -> smoothness, metallic, grain per meter, grain color, grain relief (m). First match wins.
        private static readonly (string name, float smooth, float metal, float scale, float color, float bump)[] Surfaces =
        {
            ("Eye_", 0.85f, 0f, 1f, 0f, 0f),
            ("Water", 0.92f, 0f, 1.5f, 0.12f, 0.004f),
            ("Sweat", 0.95f, 0f, 1f, 0f, 0f),
            ("Blade", 0.1f, 0f, 1f, 0f, 0f),
            ("Petal", 0.1f, 0f, 1f, 0f, 0f),
            ("Cypress", 0.1f, 0f, 1f, 0f, 0f),
            ("Bush", 0.1f, 0f, 1f, 0f, 0f),
            ("Cloth", 0.15f, 0f, 6f, 0.1f, 0f),
            ("Cloud", 0f, 0f, 0.2f, 0.04f, 0f),
            ("Gold", 0.68f, 0.3f, 5f, 0.06f, 0.0006f),
            ("Metal", 0.68f, 0.8f, 6f, 0.12f, 0.0006f),
            ("Pickaxe", 0.5f, 0.5f, 6f, 0.12f, 0.0006f),
            ("Bomb", 0.6f, 0.4f, 5f, 0.1f, 0.0006f),
            ("Ball", 0.9f, 0f, 2f, 0.05f, 0f),
            ("Grass", 0.08f, 0f, 3.5f, 0.42f, 0.02f),
            ("Dirt", 0.08f, 0f, 2.5f, 0.45f, 0.025f),
            ("Rock", 0.15f, 0f, 1.4f, 0.4f, 0.03f),
            ("Wood", 0.22f, 0f, 4f, 0.35f, 0.004f),
            ("Crate", 0.22f, 0f, 5f, 0.35f, 0.004f),
            ("Plank", 0.22f, 0f, 5f, 0.35f, 0.004f),
            ("Brick", 0.15f, 0f, 7f, 0.35f, 0.004f),
            ("Clay", 0.35f, 0f, 5f, 0.2f, 0.002f),
            ("Pave", 0.28f, 0f, 3f, 0.24f, 0.006f),
            ("Stone", 0.2f, 0f, 3f, 0.24f, 0.008f),
            ("Sandstone", 0.2f, 0f, 3f, 0.22f, 0.006f),
            ("Marble", 0.45f, 0f, 2.2f, 0.14f, 0.0025f),
            ("Shade", 0.45f, 0f, 2.2f, 0.14f, 0.0025f),
            ("Roof", 0.4f, 0f, 3f, 0.14f, 0.003f),
            ("Leather", 0.35f, 0f, 9f, 0.25f, 0.001f),
            ("", 0.3f, 0f, 4f, 0.08f, 0.0015f),
        };

        /// <summary>Gives an opaque material the surface its name says.</summary>
        public static void SetSurface(Material mat)
        {
            foreach (var s in Surfaces)
            {
                if (!mat.name.Contains(s.name)) continue;
                mat.SetFloat("_Smoothness", s.smooth);
                mat.SetFloat("_Metallic", s.metal);
                mat.SetFloat("_GrainScale", s.scale);
                mat.SetFloat("_GrainAmount", s.color);
                mat.SetFloat("_GrainBump", s.bump);
                EditorUtility.SetDirty(mat);
                return;
            }
        }

        /// <summary>Every camera of the game: color grading and smooth edges.</summary>
        public static void SetUpCamera(Camera camera)
        {
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
        }

        // Soft darkening where things touch: what seats them on the ground.
        private static void SetContactShadows(string rendererPath)
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            ScriptableRendererFeature ao = data == null ? null : data.rendererFeatures.FirstOrDefault(f => f != null && f.name == "ScreenSpaceAmbientOcclusion");
            if (ao == null) return;
            var so = new SerializedObject(ao);
            so.FindProperty("m_Settings.Intensity").floatValue = 1.6f;
            so.FindProperty("m_Settings.Radius").floatValue = 0.6f;
            so.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.2f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetShadows()
        {
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            var so = new SerializedObject(urp);
            so.FindProperty("m_MainLightShadowmapResolution").intValue = 4096;
            so.FindProperty("m_ShadowDistance").floatValue = 60f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Filmic contrast, a little more color, bloom on bright things, and slightly darker corners.
        private static VolumeProfile GetVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumePath);
            }
            T Effect<T>() where T : VolumeComponent
            {
                if (profile.TryGet(out T effect)) return effect;
                effect = profile.Add<T>(true);
                effect.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(effect, profile);
                return effect;
            }
            var bloom = Effect<Bloom>();
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.45f);
            bloom.scatter.Override(0.65f);
            Effect<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var grading = Effect<ColorAdjustments>();
            grading.postExposure.Override(0.1f);
            grading.contrast.Override(14f);
            grading.saturation.Override(6f);
            var corners = Effect<Vignette>();
            corners.intensity.Override(0.2f);
            corners.smoothness.Override(0.45f);
            foreach (VolumeComponent c in profile.components) EditorUtility.SetDirty(c);
            EditorUtility.SetDirty(profile);
            return profile;
        }
    }
}
