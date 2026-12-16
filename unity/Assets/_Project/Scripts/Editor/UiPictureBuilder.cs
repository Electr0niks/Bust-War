using System;
using System.IO;
using BustWars.Core.Bust;
using BustWars.Game.Bust;
using BustWars.Game.UI;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BustWars.Editor
{
    /// <summary>
    /// Photographs the items and the faces of Bustus with the game's own look, as stickers: cut out, with a dark
    /// outline that reads on any color. Fills the theme of the interface. Needs the arena scene open.
    /// </summary>
    public static class UiPictureBuilder
    {
        private const string PictureDir = GreyboxKit.Root + "/Art/Icons";
        private const string ThemePath = GreyboxKit.Root + "/Resources/" + UiTheme.ResourceName + ".asset";
        private const string FontPath = GreyboxKit.Root + "/Art/Fonts/LilitaOne-Regular.ttf";
        private const string TempMesh = "Temp_Icon";
        private const int Size = 256;
        private const int Oversample = 4;
        private const int OutlinePx = 7;
        private const float Margin = 1.12f;

        private static readonly Vector3 StudioAt = new Vector3(0f, -600f, 0f);

        [MenuItem("Bust Wars/Make Interface Pictures")]
        public static void Make()
        {
            BustController blue = null, orange = null;
            foreach (BustController b in Object.FindObjectsByType<BustController>())
                if (b.transform.position.x < 0f) blue = b;
                else orange = b;
            if (blue == null || orange == null) { Debug.LogError("UiPictureBuilder: open the arena scene first."); return; }
            Directory.CreateDirectory(PictureDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ThemePath));

            string[] ids = ItemModels.Ids();
            foreach (string id in ids) PhotographItem(id);
            AssetDatabase.DeleteAsset($"{GreyboxKit.Root}/Meshes/{TempMesh}.asset");
            PhotographFaces(blue, "Blue");
            PhotographFaces(orange, "Orange");
            AssetDatabase.Refresh();

            var icons = new UiTheme.Icon[ids.Length];
            for (int i = 0; i < ids.Length; i++) icons[i] = new UiTheme.Icon { id = ids[i], sprite = Import(ids[i]) };
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<UiTheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }
            SetUpFont();
            theme.Set(AssetDatabase.LoadAssetAtPath<Font>(FontPath), icons, Faces("Blue"), Faces("Orange"));
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
        }

        // Unhinted: hinting squeezed the spaces between words at small sizes.
        private static void SetUpFont()
        {
            var importer = (TrueTypeFontImporter)AssetImporter.GetAtPath(FontPath);
            if (importer.fontRenderingMode == FontRenderingMode.Smooth) return;
            importer.fontRenderingMode = FontRenderingMode.Smooth;
            importer.SaveAndReimport();
        }

        private static Sprite[] Faces(string team)
        {
            string[] moods = Enum.GetNames(typeof(BustMood));
            return Array.ConvertAll(moods, mood => Import($"Bustus_{team}_{mood}"));
        }

        private static void PhotographItem(string id)
        {
            GameObject studio = NewStudio();
            Renderer r = ItemModels.Make(id).Build(studio.transform, id, TempMesh);
            Camera camera = AddCamera(studio, Quaternion.Euler(22f, -28f, 0f));

            // Framed on what the camera sees of the model, whatever its shape.
            Bounds seen = default;
            bool first = true;
            foreach (Vector3 v in r.GetComponent<MeshFilter>().sharedMesh.vertices)
            {
                Vector3 p = camera.transform.InverseTransformPoint(r.transform.TransformPoint(v));
                if (first) seen = new Bounds(p, Vector3.zero);
                else seen.Encapsulate(p);
                first = false;
            }
            camera.transform.position += camera.transform.right * seen.center.x + camera.transform.up * seen.center.y;
            camera.orthographicSize = Mathf.Max(seen.extents.x, seen.extents.y) * Margin;
            Save(camera, id);
            Object.DestroyImmediate(studio);
        }

        private static void PhotographFaces(BustController bust, string team)
        {
            foreach (BustMood mood in Enum.GetValues(typeof(BustMood)))
            {
                GameObject studio = NewStudio();
                GameObject copy = Object.Instantiate(bust.gameObject, studio.transform);
                copy.GetComponent<BustusFace>().PoseForPicture(mood);
                Transform head = copy.transform.Find("Model/Head");
                foreach (MeshRenderer r in copy.GetComponentsInChildren<MeshRenderer>())
                    if (!r.transform.IsChildOf(head)) r.enabled = false;

                // He faces the camera, turned a little toward the middle of the screen where the other one is.
                float yaw = team == "Blue" ? -18f : 18f;
                copy.transform.rotation = Quaternion.Euler(0f, 180f + yaw, 0f) * Quaternion.Inverse(head.parent.localRotation);
                copy.transform.position += StudioAt - head.position;
                Camera camera = AddCamera(studio, Quaternion.Euler(4f, 0f, 0f));
                camera.transform.position += Vector3.up * 0.02f;
                camera.orthographicSize = 1.42f;
                Save(camera, $"Bustus_{team}_{mood}");
                Object.DestroyImmediate(studio);
            }
        }

        private static GameObject NewStudio()
        {
            var studio = new GameObject("IconStudio") { hideFlags = HideFlags.HideAndDontSave };
            studio.transform.position = StudioAt;
            return studio;
        }

        private static Camera AddCamera(GameObject studio, Quaternion direction)
        {
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(studio.transform, false);
            camera.transform.SetPositionAndRotation(StudioAt - direction * Vector3.forward * 6f, direction);
            camera.orthographic = true;
            camera.nearClipPlane = 0.5f;
            camera.farClipPlane = 14f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            return camera;
        }

        // Shot over black, then over white: the difference is how much shows through, glass included.
        private static void Save(Camera camera, string name)
        {
            Color[] black = Shoot(camera, Color.black);
            Color[] white = Shoot(camera, Color.white);
            var sum = new Color[Size * Size]; // premultiplied
            const int big = Size * Oversample;
            for (int i = 0; i < black.Length; i++)
            {
                Color b = black[i].linear, w = white[i].linear;
                float alpha = Mathf.Clamp01(1f - ((w.r - b.r) + (w.g - b.g) + (w.b - b.b)) / 3f);
                int at = i / big / Oversample * Size + i % big / Oversample;
                sum[at] += new Color(b.r, b.g, b.b, alpha) / (Oversample * Oversample);
            }
            var picture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            Color ink = UiStyle.Ink.linear;
            var pixels = new Color[sum.Length];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                Color c = sum[y * Size + x];
                float outline = OutlineAt(sum, x, y);
                float alpha = c.a + outline * (1f - c.a);
                Color mixed = alpha > 0.001f ? (new Color(c.r, c.g, c.b) + ink * (outline * (1f - c.a))) / alpha : ink;
                mixed = mixed.gamma;
                mixed.a = alpha;
                pixels[y * Size + x] = mixed;
            }
            picture.SetPixels(pixels);
            File.WriteAllBytes($"{PictureDir}/{name}.png", picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
        }

        private static float OutlineAt(Color[] sum, int x, int y)
        {
            float best = 0f;
            for (int dy = -OutlinePx; dy <= OutlinePx; dy++)
            for (int dx = -OutlinePx; dx <= OutlinePx; dx++)
            {
                int px = x + dx, py = y + dy;
                if (px < 0 || py < 0 || px >= Size || py >= Size) continue;
                float reach = Mathf.Clamp01(OutlinePx + 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
                best = Mathf.Max(best, reach * Mathf.Clamp01(sum[py * Size + px].a * 2f));
            }
            return best;
        }

        private static Color[] Shoot(Camera camera, Color background)
        {
            const int big = Size * Oversample;
            camera.backgroundColor = background;
            var target = new RenderTexture(big, big, 24);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(big, big, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, big, big), 0, 0);
            RenderTexture.active = null;
            camera.targetTexture = null;
            Color[] pixels = picture.GetPixels();
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(target);
            return pixels;
        }

        private static Sprite Import(string name)
        {
            string path = $"{PictureDir}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite || !importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true; // shown much smaller than drawn
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
