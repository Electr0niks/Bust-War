using System.IO;
using BustWars.Game.Bust;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace BustWars.Editor
{
    /// <summary>
    /// The game's icon: the blue Bustus, haughty, photographed in Unity with the game's own look. Needs the arena
    /// scene open. Run it again after a change of his face.
    /// </summary>
    public static class IconBuilder
    {
        private const string IconPath = "Assets/_Project/Art/Icon.png";
        private const int Size = 1024;

        [MenuItem("Bust Wars/Make Icon")]
        public static void Make()
        {
            BustController bust = null;
            foreach (BustController b in Object.FindObjectsByType<BustController>())
                if (b.transform.position.x < 0f) bust = b; // the blue base is on this side; b.Team is only filled in Play mode
            if (bust == null) { Debug.LogError("IconBuilder: open the arena scene first."); return; }

            Directory.CreateDirectory(Path.GetDirectoryName(IconPath));
            File.WriteAllBytes(IconPath, Photo(bust.gameObject));
            AssetDatabase.ImportAsset(IconPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(IconPath);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            AssetDatabase.SaveAssets();
        }

        // A copy far from the scene, so nothing else is in the picture.
        private static byte[] Photo(GameObject bust)
        {
            var studio = new GameObject("IconStudio") { hideFlags = HideFlags.HideAndDontSave };
            studio.transform.position = new Vector3(0f, -600f, 0f);
            BustusBuilder.CopyLook(bust, studio.transform);

            // The blue bust looks along +X: the camera stands in front, a little to the side.
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(studio.transform, false);
            camera.transform.localPosition = new Vector3(8.2f, 2.5f, -3.4f);
            camera.transform.LookAt(studio.transform.position + new Vector3(0.1f, 2.85f, 0f));
            camera.fieldOfView = 17f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.98f, 0.72f, 0.16f);
            camera.farClipPlane = 60f;

            var target = new RenderTexture(Size, Size, 24);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            RenderTexture.active = null;
            camera.targetTexture = null;
            byte[] png = picture.EncodeToPNG();
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(studio);
            return png;
        }
    }
}
