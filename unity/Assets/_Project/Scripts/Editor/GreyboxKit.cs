using UnityEditor;
using UnityEngine;

namespace BustWars.Editor
{
    /// <summary>Shared helpers for the greybox scene builders: primitives, materials, light, build settings.</summary>
    public static class GreyboxKit
    {
        public const string Root = "Assets/_Project";
        public const string BalancePath = Root + "/Config/balance.json";
        private const string MaterialDir = Root + "/Materials";

        /// <summary>Static box with its center and full size in meters.</summary>
        public static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, Material mat,
            Quaternion? rotation = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Place(go, parent, name, center, size, mat, rotation ?? Quaternion.identity);
            return go;
        }

        /// <summary>Static upright cylinder: center, diameter and height in meters (exact mesh collider).</summary>
        public static GameObject Cylinder(Transform parent, string name, Vector3 center, float diameter, float height, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            // The primitive is 2 m high with a capsule collider (rounded top): swap it for the real shape.
            Object.DestroyImmediate(go.GetComponent<CapsuleCollider>());
            go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            Place(go, parent, name, center, new Vector3(diameter, height * 0.5f, diameter), mat, Quaternion.identity);
            return go;
        }

        public static Material GetMaterial(string name, Color color)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            Material template = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null
                ? UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.defaultMaterial
                : null;
            mat = template != null ? new Material(template) : new Material(Shader.Find("Standard"));
            mat.color = color;
            System.IO.Directory.CreateDirectory(MaterialDir);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        public static void CreateSun()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.5f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.28f, 0.25f);
        }

        public static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
            {
                Debug.LogError($"Greybox builder: field '{field}' not found on {target.GetType().Name}.");
                return;
            }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void AddToBuildSettings(string path)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void Place(GameObject go, Transform parent, string name, Vector3 center, Vector3 scale,
            Material mat, Quaternion rotation)
        {
            go.name = name;
            go.isStatic = true;
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(center, rotation);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
