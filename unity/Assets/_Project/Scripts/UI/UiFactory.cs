using BustWars.Core.Match;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>
    /// Builds the interface from code (uGUI, never OnGUI) in the look of UiStyle: canvas, panels, texts, buttons.
    /// </summary>
    [NoAutoStaticsCleanup] // the sprites are only caches, rebuilt when they are gone
    public static class UiFactory
    {
        private static Sprite _ring, _disc;

        /// <summary>White disc shared by the whole interface.</summary>
        public static Sprite Disc => _disc != null ? _disc : _disc = RoundSprite(128, 0f);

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

        public static Canvas CreateCanvas(Transform parent, string name, int sortingOrder, bool clickable = false)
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
            if (clickable) go.AddComponent<GraphicRaycaster>(); // without it, its buttons never feel the mouse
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

        /// <summary>Plain rounded panel.</summary>
        public static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            Image img = Image(parent, name, anchor, position, size, color, UiStyle.Rounded);
            img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        /// <summary>Panel of a menu: it stops the clicks, throws a shadow and pops in when shown.</summary>
        public static Image Window(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image img = Panel(parent, name, anchor, position, size, UiStyle.Panel);
            img.raycastTarget = true;
            var shadow = img.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
            shadow.effectDistance = new Vector2(0f, -10f);
            img.gameObject.AddComponent<UiPopIn>();
            return img;
        }

        /// <summary>Dark veil over the whole screen: nothing behind it can be clicked.</summary>
        public static Image Veil(Transform parent, Color color)
        {
            Image img = Image(parent, "Veil", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, color);
            img.rectTransform.anchorMin = Vector2.zero;
            img.rectTransform.anchorMax = Vector2.one;
            img.raycastTarget = true;
            return img;
        }

        /// <summary>Square picture that keeps its proportions, hidden without a sprite.</summary>
        public static Image Picture(Transform parent, string name, Vector2 anchor, Vector2 position, float size, Sprite sprite)
        {
            Image img = Image(parent, name, anchor, position, Vector2.one * size, Color.white, sprite);
            img.preserveAspect = true;
            img.enabled = sprite != null;
            return img;
        }

        /// <summary>Text on a rounded backing that fits it and hides when it is empty.</summary>
        public static Text Pill(Transform parent, string name, Vector2 anchor, Vector2 position, float height, int fontSize)
        {
            Image back = Panel(parent, name, anchor, position, new Vector2(100f, height), UiStyle.Hud);
            Text text = Text(back.transform, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, height), fontSize);
            back.gameObject.AddComponent<UiPill>().Follow(back, text);
            return text;
        }

        /// <summary>Thick dark outline, for titles and figures over the scenery.</summary>
        public static void AddOutline(Text text, float px)
        {
            Object.Destroy(text.GetComponent<Shadow>());
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = UiStyle.Ink;
            outline.effectDistance = new Vector2(px, -px);
            var drop = text.gameObject.AddComponent<Shadow>();
            drop.effectColor = UiStyle.Ink;
            drop.effectDistance = new Vector2(0f, -px * 1.6f);
        }

        public static Text Text(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, int fontSize,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var text = Rect(parent, name, anchor, position, size).gameObject.AddComponent<Text>();
            text.font = UiTheme.Current != null && UiTheme.Current.Font != null
                ? UiTheme.Current.Font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = UiStyle.Cream;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(UiStyle.Ink.r, UiStyle.Ink.g, UiStyle.Ink.b, 0.8f);
            shadow.effectDistance = new Vector2(0f, -2f);
            return text;
        }

        /// <summary>Clickable button with a centered label.</summary>
        public static Button Button(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, string label,
            Color? color = null)
        {
            Image bg = Image(parent, name, anchor, position, size, Color.white, UiStyle.Button);
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.raycastTarget = true;
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            ColorBlock tint = button.colors;
            tint.highlightedColor = Color.white;
            tint.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            tint.selectedColor = Color.white;
            tint.disabledColor = new Color(0.75f, 0.75f, 0.8f, 0.75f);
            button.colors = tint;
            bg.gameObject.AddComponent<UiButtonFeel>();
            // Centered on the face of the key, above its lower edge.
            Text text = Text(bg.transform, "Label", new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), size - new Vector2(16f, 6f),
                size.y >= 56f ? 28 : 23);
            text.text = label;
            Object.Destroy(text.GetComponent<Shadow>());
            Paint(button, color ?? UiStyle.Gold);
            return button;
        }

        /// <summary>Changes the color of a button, and its label to one that reads on it.</summary>
        public static void Paint(Button button, Color color)
        {
            button.GetComponent<Image>().color = color;
            button.GetComponentInChildren<Text>(true).color = UiStyle.TextOn(color);
        }

        /// <summary>Horizontal slider: a track, a gold fill and a round handle.</summary>
        public static Slider Slider(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size,
            float min, float max)
        {
            RectTransform root = Rect(parent, name, anchor, position, size);
            var center = new Vector2(0.5f, 0.5f);
            Image track = Panel(root, "Track", center, Vector2.zero, new Vector2(size.x, 14f), UiStyle.Ink);
            track.raycastTarget = true; // clicking the track jumps there

            RectTransform fillArea = Rect(root, "FillArea", center, Vector2.zero, new Vector2(size.x, 14f));
            Image fill = Panel(fillArea, "Fill", center, Vector2.zero, Vector2.zero, UiStyle.Gold);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;

            float handleW = size.y;
            RectTransform handleArea = Rect(root, "HandleArea", center, Vector2.zero, new Vector2(size.x - handleW, size.y));
            Image handle = Image(handleArea, "Handle", center, Vector2.zero, new Vector2(handleW, 0f), UiStyle.Cream, Disc);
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
            Image bg = Panel(parent, name, anchor, position, size, UiStyle.Cream);
            bg.raycastTarget = true;
            var field = bg.gameObject.AddComponent<InputField>();
            Text text = Text(bg.transform, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(16f, 0f), 20,
                TextAnchor.MiddleLeft);
            text.color = UiStyle.Ink;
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
