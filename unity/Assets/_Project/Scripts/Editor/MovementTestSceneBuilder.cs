using BustWars.Game.Config;
using BustWars.Game.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BustWars.Editor
{
    /// <summary>
    /// Menu "Bust Wars > Create Movement Test Scene": builds the M1 step 3 test course
    /// (same obstacles as tools/movement_lab) and a fully wired player, so nothing has to be set up by hand.
    /// </summary>
    public static class MovementTestSceneBuilder
    {
        private const string Root = "Assets/_Project";
        private const string ScenePath = Root + "/Scenes/Movement_Test.unity";
        private const string BalancePath = Root + "/Config/balance.json";
        private const string MaterialDir = Root + "/Materials";

        [MenuItem("Bust Wars/Create Movement Test Scene")]
        public static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var balance = AssetDatabase.LoadAssetAtPath<TextAsset>(BalancePath);
            if (balance == null)
            {
                Debug.LogError($"Movement test scene: {BalancePath} not found.");
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Material floor = GetMaterial("Greybox_Floor", new Color(0.55f, 0.57f, 0.6f));
            Material block = GetMaterial("Greybox_Block", new Color(0.78f, 0.76f, 0.72f));
            Material accent = GetMaterial("Greybox_Accent", new Color(0.29f, 0.47f, 0.85f));

            CreateLight();
            CreateCourse(floor, block, accent);

            var loader = new GameObject("BalanceLoader").AddComponent<BalanceLoader>();
            SetRef(loader, "balanceJson", balance);

            CreatePlayer(new Vector3(0f, 0f, -4f));

            System.IO.Directory.CreateDirectory(Root + "/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Debug.Log($"Movement test scene created: {ScenePath}. Press Play.");
        }

        private static void CreatePlayer(Vector3 position)
        {
            var player = new GameObject("Player");
            player.transform.position = position;
            player.AddComponent<CharacterController>();
            var input = player.AddComponent<PlayerInputReader>();
            var motor = player.AddComponent<PlayerMotor>();
            var look = player.AddComponent<PlayerLook>();

            var rig = new GameObject("CameraRig");
            rig.transform.SetParent(player.transform, false);
            rig.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            var feel = rig.AddComponent<CameraFeel>();

            var pivot = new GameObject("PitchPivot");
            pivot.transform.SetParent(rig.transform, false);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(pivot.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            camGo.AddComponent<AudioListener>();

            SetRef(motor, "input", input);
            SetRef(look, "input", input);
            SetRef(look, "pitchPivot", pivot.transform);
            SetRef(feel, "motor", motor);
            SetRef(feel, "view", cam);
        }

        private static void CreateCourse(Material floor, Material block, Material accent)
        {
            var course = new GameObject("Course").transform;

            // Ground: 40 m wide, 110 m long, top at y = 0.
            Box(course, "Ground", new Vector3(0f, -0.5f, 45f), new Vector3(40f, 1f, 110f), floor);

            // Stairs: 0.5 m steps (climbable without jumping), up to 1.5 m.
            for (int i = 0; i < 3; i++)
                Box(course, $"Step_{i + 1}", new Vector3(-8f, 0.25f + i * 0.25f, 6f + i * 1.2f), new Vector3(4f, 0.5f + i * 0.5f, 1.2f), block);

            // Wall of 2.5 m: must not be climbable.
            Box(course, "Wall_2.5m", new Vector3(8f, 1.25f, 8f), new Vector3(6f, 2.5f, 1f), accent);

            // Jump boxes: 1 m (jumpable) and 1.5 m (not jumpable without a crate).
            Box(course, "Box_1m", new Vector3(0f, 0.5f, 14f), new Vector3(2f, 1f, 2f), block);
            Box(course, "Box_1.5m", new Vector3(4f, 0.75f, 14f), new Vector3(2f, 1.5f, 2f), accent);

            // Low tunnel (1.4 m): crouch to go through, cannot stand up inside.
            Box(course, "Tunnel_Roof", new Vector3(-8f, 1.65f, 22f), new Vector3(4f, 0.5f, 6f), block);
            Box(course, "Tunnel_Left", new Vector3(-10.25f, 0.7f, 22f), new Vector3(0.5f, 1.4f, 6f), block);
            Box(course, "Tunnel_Right", new Vector3(-5.75f, 0.7f, 22f), new Vector3(0.5f, 1.4f, 6f), block);

            // Ledge: a 3 m high platform with a stair, to test crouching at the edge and landing.
            Box(course, "Ledge", new Vector3(8f, 1.5f, 28f), new Vector3(8f, 3f, 8f), block);
            for (int i = 0; i < 6; i++)
                Box(course, $"Ledge_Stair_{i + 1}", new Vector3(8f, 0.25f * (i + 1), 22.5f + i * 0.5f), new Vector3(3f, 0.5f * (i + 1), 0.5f), block);

            // Gaps: 4 m (walk jump), 5.5 m (sprint jump) between platforms at 1 m height.
            Box(course, "Gap_A", new Vector3(0f, 0.5f, 40f), new Vector3(4f, 1f, 6f), block);
            Box(course, "Gap_B", new Vector3(0f, 0.5f, 50f), new Vector3(4f, 1f, 6f), block);
            Box(course, "Gap_C", new Vector3(0f, 0.5f, 61.5f), new Vector3(4f, 1f, 6f), accent);

            // Long straight for sprint and stop tests, with 10 m markers.
            for (int i = 0; i <= 3; i++)
                Box(course, $"Marker_{i * 10}m", new Vector3(14f, 0.02f, 65f + i * 10f), new Vector3(4f, 0.04f, 0.3f), accent);
        }

        private static void CreateLight()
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

        private static void Box(Transform parent, string name, Vector3 center, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.isStatic = true;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static Material GetMaterial(string name, Color color)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader) { color = color };
            System.IO.Directory.CreateDirectory(MaterialDir);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
            {
                Debug.LogError($"Movement test scene: field '{field}' not found on {target.GetType().Name}.");
                return;
            }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddToBuildSettings(string path)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
