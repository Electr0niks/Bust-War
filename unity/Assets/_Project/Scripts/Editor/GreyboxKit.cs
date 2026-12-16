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
            // M6: opaque materials use the game's own shader; the Lit template stays for see-through ones.
            bool own = name != "Greybox_Template" && RenderingSetup.GameShader != null;
            mat = own ? new Material(RenderingSetup.GameShader)
                : template != null ? new Material(template) : new Material(Shader.Find("Standard"));
            mat.color = color;
            mat.name = name;
            if (own) RenderingSetup.SetSurface(mat);
            System.IO.Directory.CreateDirectory(MaterialDir);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>See-through material (URP Lit, alpha blended), for previews.</summary>
        public static Material GetTransparentMaterial(string name, Color color)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(GetMaterial("Greybox_Template", Color.white)) { name = name };
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetShaderPassEnabled("ShadowCaster", false);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.color = color;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        public static void CreateSun()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.82f);
            sun.intensity = 1.9f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(46f, -38f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.5f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.28f, 0.25f);
            RenderingSetup.SetUpScene();
        }

        /// <summary>One-shot particle burst (call Play on it), using the render pipeline's particle material.</summary>
        public static ParticleSystem CreateBurst(Transform parent, string name, Color color, int count, float minSpeed, float maxSpeed)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startColor = color;
            main.gravityModifier = -0.1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.5f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            if (pipeline != null) renderer.sharedMaterial = pipeline.defaultParticleMaterial;
            return ps;
        }

        /// <summary>M2: makes an object shared by everyone, moved by the host (server-driven NetworkTransform).</summary>
        public static void AddHostDrivenNetworking(GameObject go)
        {
            go.AddComponent<FishNet.Object.NetworkObject>();
            var nt = go.AddComponent<FishNet.Component.Transforming.NetworkTransform>();
            var so = new SerializedObject(nt);
            so.FindProperty("_clientAuthoritative").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// FishNet only initializes NetworkObjects that went through its "Reserialize NetworkObjects" tool
        /// (Tools > Fish-Networking > Utility). Objects built by script never did, so this runs the same step:
        /// on scene objects with a scene id, on prefabs without. The method is internal to FishNet.
        /// </summary>
        public static void ReserializeNetworkObjects(System.Collections.Generic.IEnumerable<FishNet.Object.NetworkObject> objects, bool sceneObjects)
        {
            var method = typeof(FishNet.Object.NetworkObject).GetMethod("ReserializeEditorSetValues",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (method == null)
            {
                Debug.LogError("FishNet's ReserializeEditorSetValues was not found: run Tools > Fish-Networking > Utility > Reserialize NetworkObjects by hand.");
                return;
            }
            foreach (var nob in objects)
            {
                method.Invoke(nob, new object[] { true, sceneObjects });
                EditorUtility.SetDirty(nob);
            }
        }

        /// <summary>
        /// Rebuilds FishNet's list of network prefabs (Assets/DefaultPrefabObjects.asset) with their asset
        /// path hashes. FishNet does it on asset import; prefabs saved by script need it forced. Internal API.
        /// </summary>
        public static void RegenerateNetworkPrefabList()
        {
            var type = typeof(FishNet.Object.NetworkObject).Assembly.GetType("FishNet.Editing.PrefabCollectionGenerator.Generator");
            var method = type?.GetMethod("GenerateFull", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            if (method == null)
            {
                Debug.LogError("FishNet's prefab Generator was not found: regenerate DefaultPrefabObjects from the Fish-Networking menu.");
                return;
            }
            method.Invoke(null, new object[] { null, true, true });
        }

        /// <summary>
        /// Gives every NetworkObject of a saved scene its scene id (FishNet's per-scene generator; the
        /// per-object one only runs every 250 ms), then saves the scene again. Internal API.
        /// </summary>
        public static void ReserializeSceneNetworkObjects(UnityEngine.SceneManagement.Scene scene)
        {
            ReserializeNetworkObjects(Object.FindObjectsByType<FishNet.Object.NetworkObject>(FindObjectsInactive.Include), false);
            var method = typeof(FishNet.Object.NetworkObject).GetMethod("CreateSceneId",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic, null,
                new[] { typeof(UnityEngine.SceneManagement.Scene), typeof(bool), typeof(int).MakeByRefType() }, null);
            if (method == null)
            {
                Debug.LogError("FishNet's CreateSceneId was not found: run Tools > Fish-Networking > Utility > Reserialize NetworkObjects (scenes) by hand.");
                return;
            }
            var args = new object[] { scene, true, 0 };
            method.Invoke(null, args);
            Debug.Log($"Scene ids set on {args[2]} network objects in {scene.path}.");
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Reserializes the NetworkObject of a saved prefab asset.</summary>
        public static void ReserializePrefab(GameObject prefabAsset)
        {
            ReserializeNetworkObjects(prefabAsset.GetComponentsInChildren<FishNet.Object.NetworkObject>(true), false);
            AssetDatabase.SaveAssets();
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
