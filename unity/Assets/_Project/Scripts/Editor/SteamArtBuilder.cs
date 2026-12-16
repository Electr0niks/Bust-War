using System.IO;
using BustWars.Core.Bust;
using BustWars.Game.Bust;
using UnityEditor;
using UnityEngine;

namespace BustWars.Editor
{
    /// <summary>
    /// The pictures behind Steam's banners (docs/STEAM.md): the two Bustus forehead to forehead over the map, one
    /// framing per shape. tools/steam_art.py adds the name and cuts the final sizes. Needs the arena scene open.
    /// </summary>
    public static class SteamArtBuilder
    {
        private const string PlateDir = "../docs/steam/plates";

        // Over the south edge, like the backdrop of the menu: the map and its islands behind.
        private static readonly Vector3 StageAt = new Vector3(0f, 13f, -72f);

        [MenuItem("Bust Wars/Make Steam Pictures")]
        public static void Make()
        {
            BustController blue = null, orange = null;
            foreach (BustController b in Object.FindObjectsByType<BustController>())
                if (b.transform.position.x < 0f) blue = b;
                else orange = b;
            if (blue == null || orange == null) { Debug.LogError("SteamArtBuilder: open the arena scene first."); return; }
            Directory.CreateDirectory(PlateDir);
            var stage = new GameObject("SteamStage") { hideFlags = HideFlags.HideAndDontSave };
            stage.transform.position = StageAt;
            var menu = Object.FindAnyObjectByType<BustWars.Game.UI.MenuBackdrop>(); // its own busts stand right there
            if (menu != null) menu.gameObject.SetActive(false);
            Fighter(blue, stage.transform, -1f);
            Fighter(orange, stage.transform, 1f);

            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(stage.transform, false);
            camera.farClipPlane = 500f;
            RenderingSetup.SetUpCamera(camera);

            // Distance, and how far up the picture the faces are (0: middle), leaving room for the name.
            Shoot(camera, "wide", 1840, 860, 7.6f, 0.15f);       // headers, 2.14
            Shoot(camera, "small", 1848, 696, 7.2f, 0.15f);         // small capsule, 2.65
            Shoot(camera, "main", 2464, 1412, 8.4f, 0.17f);      // main capsule, 1.75
            Shoot(camera, "tall", 1496, 1792, 10.2f, 0.22f);        // vertical capsule, 0.83
            Shoot(camera, "library", 1200, 1800, 11.8f, 0.22f);     // library capsule, 0.67
            Shoot(camera, "hero", 3840, 1240, 10.5f, 0f);           // library background, no text
            Object.DestroyImmediate(stage);
            if (menu != null) menu.gameObject.SetActive(true);
        }

        private static void Fighter(BustController bust, Transform stage, float side)
        {
            GameObject copy = Object.Instantiate(bust.gameObject, stage);
            copy.GetComponent<BustusFace>().PoseForPicture(BustMood.Haughty);
            copy.transform.localScale = Vector3.one * 1.1f;
            // Leaning in, turned a little toward the camera so that both faces read.
            Quaternion facing = Quaternion.Euler(0f, -side * 90f, 0f);
            Transform head = copy.transform.Find("Model/Head");
            copy.transform.rotation = Quaternion.Euler(0f, 0f, side * 13f) * Quaternion.Euler(0f, side * 38f, 0f) * facing;
            copy.transform.position += stage.position + new Vector3(side * 1.02f, 0f, 0f) - head.position;
        }

        private static void Shoot(Camera camera, string name, int width, int height, float distance, float up)
        {
            camera.fieldOfView = 32f;
            float half = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * distance;
            camera.transform.localPosition = new Vector3(0f, -half * 2f * up + 0.25f, -distance);
            camera.transform.localRotation = Quaternion.identity;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            RenderTexture.active = null;
            camera.targetTexture = null;
            File.WriteAllBytes($"{PlateDir}/{name}.png", picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(target);
        }
    }
}
