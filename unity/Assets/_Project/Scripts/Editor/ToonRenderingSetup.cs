using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BustWars.Editor
{
    /// <summary>
    /// M6: the final look (GDD section 11): opaque materials switch to the cel-shading shader, both URP renderers
    /// get the screen-space outline pass, and scenes get the gradient sky, depth fog and a light bloom.
    /// Safe to run again.
    /// </summary>
    public static class ToonRenderingSetup
    {
        private const string MaterialDir = "Assets/_Project/Materials";
        private const string OutlineMaterialPath = MaterialDir + "/Render_Outline.mat";
        private const string SkyMaterialPath = MaterialDir + "/Render_Sky.mat";
        private const string VolumePath = MaterialDir + "/Render_Volume.asset";
        private const string FeatureName = "BustWars Outline";
        private static readonly string[] RendererPaths = { "Assets/Settings/PC_Renderer.asset", "Assets/Settings/Mobile_Renderer.asset" };

        public static Shader ToonShader => Shader.Find("BustWars/Toon");

        [MenuItem("Bust Wars/Apply Toon Rendering")]
        public static void Apply()
        {
            int converted = ConvertMaterials();
            Material outline = GetOrCreate(OutlineMaterialPath, "BustWars/Outline");
            foreach (string path in RendererPaths) AddOutlineFeature(path, outline);
            GetOrCreate(SkyMaterialPath, "BustWars/SkyGradient");
            GetVolumeProfile();
            AssetDatabase.SaveAssets();
            Debug.Log($"Toon rendering applied: {converted} materials converted.");
        }

        /// <summary>Scene part, called by the scene builders after the sun: sky, fog, bloom.</summary>
        public static void SetUpScene()
        {
            RenderSettings.skybox = GetOrCreate(SkyMaterialPath, "BustWars/SkyGradient");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 260f;
            RenderSettings.fogColor = new Color(0.66f, 0.8f, 0.95f);
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.92f); // cool blue in the shadows
            var volume = new GameObject("PostProcessing").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = GetVolumeProfile();
        }

        private static int ConvertMaterials()
        {
            Shader toon = ToonShader;
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { MaterialDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == toon || mat.shader.name != "Universal Render Pipeline/Lit") continue;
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

        // Light bloom, kept for glowing things only (threshold above plain white).
        private static VolumeProfile GetVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumePath);
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.6f);
            bloom.name = "Bloom";
            AssetDatabase.AddObjectToAsset(bloom, profile);
            EditorUtility.SetDirty(profile);
            return profile;
        }
    }
}
