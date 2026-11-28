using UnityEngine;
using UnityEngine.UI;

namespace Gravito
{
    /// <summary>Builds uGUI elements in code with procedural rounded sprites (no art assets).</summary>
    public static class UIFactory
    {
        public static readonly Color Panel = new Color(0.02f, 0.06f, 0.11f, 0.86f);
        public static readonly Color PanelEdge = new Color(0.2f, 0.85f, 1f, 0.35f);
        public static readonly Color Accent = new Color(0.2f, 0.95f, 1f, 1f);
        public static readonly Color AccentDim = new Color(0.2f, 0.95f, 1f, 0.16f);
        public static readonly Color Violet = new Color(0.75f, 0.45f, 1f, 1f);
        public static readonly Color TextMain = new Color(0.88f, 0.98f, 1f, 1f);
        public static readonly Color TextDim = new Color(0.55f, 0.75f, 0.85f, 1f);

        private static Sprite rounded;
        private static Sprite circle;
        private static Font font;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            rounded = null;
            circle = null;
            font = null;
        }

        public static Font Font
        {
            get
            {
                if (font == null)
                {
                    font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (font == null)
                    {
                        font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    }
                }
                return font;
            }
        }

        /// <summary>64x64 rounded rectangle, 9-sliced (border 24).</summary>
        public static Sprite Rounded
        {
            get
            {
                if (rounded == null)
                {
                    rounded = BuildRounded(64, 24f);
                }
                return rounded;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (circle == null)
                {
                    circle = BuildRounded(64, 32f);
                }
                return circle;
            }
        }

        private static Sprite BuildRounded(int size, float radius)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float dx = x + 0.5f - cx;
                    float dy = y + 0.5f - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            float b = Mathf.Min(radius, size * 0.5f - 1f);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Sets anchors and pivot, then position/size in reference units.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = sizeDelta;
            return rt;
        }

        public static void Stretch(RectTransform rt, float left, float right, float bottom, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static Image Image(string name, Transform parent, Color color, Sprite sprite)
        {
            RectTransform rt = Rect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.color = color;
            return img;
        }

        public static Text Text(string name, Transform parent, string value, int size, TextAnchor anchor, Color color)
        {
            RectTransform rt = Rect(name, parent);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = value;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Button Button(string name, Transform parent, string label, int fontSize, out Text text, out Image background)
        {
            background = Image(name, parent, AccentDim, Rounded);
            Button b = background.gameObject.AddComponent<Button>();
            b.targetGraphic = background;
            ColorBlock cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            cb.pressedColor = new Color(0.7f, 0.85f, 0.9f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.45f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            b.colors = cb;
            Navigation nav = b.navigation;
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;

            text = Text("Label", background.transform, label, fontSize, TextAnchor.MiddleCenter, TextMain);
            text.fontStyle = FontStyle.Bold;
            Stretch((RectTransform)text.transform, 0f, 0f, 0f, 0f);
            return b;
        }

        public static Slider Slider(string name, Transform parent, float min, float max, float value)
        {
            RectTransform root = Rect(name, parent);
            // Transparent hit area so the whole row (>= 44 dp tall) is touchable.
            Image hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);

            Image track = Image("Track", root, new Color(0.15f, 0.35f, 0.45f, 0.55f), Rounded);
            RectTransform trt = (RectTransform)track.transform;
            trt.anchorMin = new Vector2(0f, 0.5f);
            trt.anchorMax = new Vector2(1f, 0.5f);
            trt.sizeDelta = new Vector2(-40f, 16f);
            trt.anchoredPosition = Vector2.zero;
            track.raycastTarget = false;

            RectTransform fillArea = Rect("FillArea", root);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(-40f, 16f);
            fillArea.anchoredPosition = Vector2.zero;
            Image fill = Image("Fill", fillArea, Accent, Rounded);
            fill.raycastTarget = false;
            RectTransform frt = (RectTransform)fill.transform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(0.5f, 1f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;

            RectTransform handleArea = Rect("HandleArea", root);
            Stretch(handleArea, 20f, 20f, 0f, 0f);
            Image handle = Image("Handle", handleArea, Color.white, Circle);
            RectTransform hrt = (RectTransform)handle.transform;
            hrt.anchorMin = new Vector2(0.5f, 0f);
            hrt.anchorMax = new Vector2(0.5f, 1f);
            hrt.sizeDelta = new Vector2(64f, -24f);

            Slider s = root.gameObject.AddComponent<Slider>();
            s.fillRect = frt;
            s.handleRect = hrt;
            s.targetGraphic = handle;
            s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue = min;
            s.maxValue = max;
            s.value = value;
            Navigation nav = s.navigation;
            nav.mode = Navigation.Mode.None;
            s.navigation = nav;
            return s;
        }
    }
}
