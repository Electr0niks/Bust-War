using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static BustWars.Editor.GreyboxKit;

namespace BustWars.Editor
{
    /// <summary>
    /// Menu "Bust Wars > Create Movement Test Scene": builds the M1 step 3 test course
    /// (same obstacles as tools/movement_lab) and a fully wired player, so nothing has to be set up by hand.
    /// </summary>
    public static class MovementTestSceneBuilder
    {
        private const string ScenePath = Root + "/Scenes/Movement_Test.unity";

        [MenuItem("Bust Wars/Create Movement Test Scene")]
        public static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<TextAsset>(BalancePath) == null)
            {
                Debug.LogError($"Movement test scene: {BalancePath} not found.");
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Material floor = GetMaterial("Greybox_Floor", new Color(0.55f, 0.57f, 0.6f));
            Material block = GetMaterial("Greybox_Block", new Color(0.78f, 0.76f, 0.72f));
            Material accent = GetMaterial("Greybox_Accent", new Color(0.29f, 0.47f, 0.85f));

            CreateSun();
            CreateCourse(floor, block, accent);
            // Offline scene: tuning the movement needs no network.
            var catalog = PlayerRigBuilder.CreateServices();
            Transform spawn = PlayerRigBuilder.CreateSpawnPoint("SpawnPoint", new Vector3(0f, 0f, -4f), 0f);
            PlayerRigBuilder.CreateOfflinePlayer(spawn, catalog);
            PlayerRigBuilder.CreateHud(null);
            PropBuilder.CreatePile(null, "Pile", catalog, new Vector3(-16f, 0f, -2f), 6, 3, 3);

            System.IO.Directory.CreateDirectory(Root + "/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Debug.Log($"Movement test scene created: {ScenePath}. Press Play.");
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
    }
}
