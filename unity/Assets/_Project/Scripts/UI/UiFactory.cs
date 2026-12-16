using BustWars.Core.Match;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>
    /// Builds the M1 greybox HUD from code (uGUI, never OnGUI): canvas, panels, texts and round sprites.
    /// Placeholder look until the real HUD of docs/UI.md.
    /// </summary>
    [NoAutoStaticsCleanup] // the ring sprite is only a cache, rebuilt when it is gone
    public static class UiFactory
    {
        private static Sprite _ring;

        /// <summary>
        /// The sign of a team, for those who cannot rely on its color (docs/QUALITY.md, section 7): a ring for
        /// blue, a diamond for orange, as on the banners and the capes.
        /// </summary>
        public static Image TeamSign(Transform parent, Team team, Vector2 anchor, Vector2 position, float size, Color color)
        {
            Image sign = Image(parent, "Sign_" + team, anchor, position, Vector2.one * size, color);
            SetTeamSign(sign, team, size);
            return sign;
        }

        /// <summary>Changes the team an existing sign stands for.</summary>
        public static void SetTeamSign(Image sign, Team team, float size)
        {
            if (_ring == null) _ring = RoundSprite(64, 0.6f);
            bool blue = team == Team.Blue;
            sign.sprite = blue ? _ring : null;
            sign.rectTransform.sizeDelta = Vector2.one * (blue ? size : size * 0.72f);
            sign.rectTransform.localRotation = Quaternion.Euler(0f, 0f, blue ? 0f : 45f);
        }

        public static Canvas CreateCanvas(Transform parent, string name, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f; // same readability in 1080p and 1440p (docs/QUALITY.md)
            return canvas;
        }

        /// <summary>Rect anchored at a point of the parent (0..1), centered on its own pivot.</summary>
        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Image(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color,
            Sprite sprite = null)
        {
            var img = Rect(parent, name, anchor, position, size).gameObject.AddComponent<Image>();
            img.color = color;
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        public static Text Text(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, int fontSize,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var text = Rect(parent, name, anchor, position, size).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }

        /// <summary>Clickable button with a centered label.</summary>
        public static Button Button(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, string label)
        {
            Image bg = Image(parent, name, anchor, position, size, new Color(1f, 0.85f, 0.3f, 0.9f));
            bg.raycastTarget = true;
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            Text text = Text(bg.transform, "Label", new Vector2(0.5f, 0.5f), Vector2.zero, size, 22);
            text.color = new Color(0.1f, 0.1f, 0.1f);
            text.fontStyle = FontStyle.Bold; // thin dark letters on yellow were hard to read in 1080p
            text.text = label;
            Object.Destroy(text.GetComponent<Shadow>());
            return button;
        }

        /// <summary>Horizontal slider: a thin track, a yellow fill and a square handle.</summary>
        public static Slider Slider(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size,
            float min, float max)
        {
            RectTransform root = Rect(parent, name, anchor, position, size);
            var center = new Vector2(0.5f, 0.5f);
            Image track = Image(root, "Track", center, Vector2.zero, new Vector2(size.x, 8f), new Color(1f, 1f, 1f, 0.25f));
            track.raycastTarget = true; // clicking the track jumps there

            RectTransform fillArea = Rect(root, "FillArea", center, Vector2.zero, new Vector2(size.x, 8f));
            Image fill = Image(fillArea, "Fill", center, Vector2.zero, Vector2.zero, new Color(1f, 0.85f, 0.3f, 0.9f));
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;

            float handleW = Mathf.Min(22f, size.y);
            RectTransform handleArea = Rect(root, "HandleArea", center, Vector2.zero, new Vector2(size.x - handleW, size.y));
            Image handle = Image(handleArea, "Handle", center, Vector2.zero, new Vector2(handleW, 0f), Color.white);
            handle.raycastTarget = true;
            handle.rectTransform.anchorMin = new Vector2(0f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0f, 1f);

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            return slider;
        }

        /// <summary>One-line text field with a grey placeholder.</summary>
        public static InputField InputField(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size,
            string value, string placeholder)
        {
            Image bg = Image(parent, name, anchor, position, size, new Color(1f, 1f, 1f, 0.9f));
            bg.raycastTarget = true;
            var field = bg.gameObject.AddComponent<InputField>();
            Text text = Text(bg.transform, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(16f, 0f), 20,
                TextAnchor.MiddleLeft);
            text.color = Color.black;
            text.supportRichText = false;
            Object.Destroy(text.GetComponent<Shadow>());
            Text hint = Text(bg.transform, "Placeholder", new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(16f, 0f), 20,
                TextAnchor.MiddleLeft);
            hint.color = new Color(0f, 0f, 0f, 0.4f);
            hint.text = placeholder;
            Object.Destroy(hint.GetComponent<Shadow>());
            field.textComponent = text;
            field.placeholder = hint;
            field.targetGraphic = bg;
            field.text = value;
            return field;
        }

        /// <summary>White anti-aliased disc (inner = 0) or ring sprite; destroy the texture with its owner.</summary>
        public static Sprite RoundSprite(int size, float innerRadius01)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float r = size * 0.5f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float outer = Mathf.Clamp01((1f - d) * r);
                float inner = innerRadius01 > 0f ? Mathf.Clamp01((d - innerRadius01) * r) : 1f;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255f * outer * inner));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    
        /// <summary>White screen-edge vignette: clear in the middle, opaque in the corners; destroy the texture with its owner.</summary>
        public static Sprite VignetteSprite(int size, float clearRadius01)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float r = size * 0.5f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / (r * 1.4142f);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(clearRadius01, 1f, d));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255f * a));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
}
}
