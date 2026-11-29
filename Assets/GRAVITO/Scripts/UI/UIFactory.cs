using UnityEngine;
using UnityEngine.UI;

namespace Gravito
{
    /// <summary>Builds uGUI elements in code: FUI frames, glyphs, bars and rulers drawn as meshes (no art assets).</summary>
    public static class UIFactory
    {
        // FUI palette: dark translucent glass, cyan lines, amber / red / green only where they mean something.
        public static readonly Color Panel = new Color(0.01f, 0.045f, 0.075f, 0.82f);
        public static readonly Color PanelEdge = new Color(0.3f, 0.95f, 1f, 0.35f);
        public static readonly Color Accent = new Color(0.3f, 0.95f, 1f, 1f);
        public static readonly Color AccentDim = new Color(0.3f, 0.95f, 1f, 0.09f);
        public static readonly Color AccentFill = new Color(0.3f, 0.95f, 1f, 0.82f);
        public static readonly Color Line = new Color(0.3f, 0.95f, 1f, 0.62f);
        public static readonly Color LineDim = new Color(0.3f, 0.95f, 1f, 0.26f);
        public static readonly Color Violet = new Color(0.75f, 0.45f, 1f, 1f);
        public static readonly Color TextMain = new Color(0.86f, 0.98f, 1f, 1f);
        public static readonly Color TextDim = new Color(0.5f, 0.72f, 0.8f, 1f);
        public static readonly Color TextOnAccent = new Color(0.01f, 0.06f, 0.09f, 1f);

        public static readonly Color Gold = new Color(1f, 0.76f, 0.28f, 1f);
        public static readonly Color Green = new Color(0.35f, 1f, 0.62f, 1f);
        public static readonly Color Warn = new Color(1f, 0.55f, 0.28f, 1f);
        public static readonly Color Red = new Color(1f, 0.33f, 0.3f, 1f);
        public static readonly Color StarOff = new Color(0.3f, 0.42f, 0.5f, 0.55f);

        private static Sprite rounded;
        private static Sprite circle;
        private static Sprite star;
        private static Font font;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            rounded = null;
            circle = null;
            star = null;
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

        /// <summary>Five-point star (anti-aliased by supersampling).</summary>
        public static Sprite Star
        {
            get
            {
                if (star == null)
                {
                    star = BuildStar(64);
                }
                return star;
            }
        }

        private static Sprite BuildStar(int size)
        {
            Vector2[] poly = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float r = (i % 2 == 0 ? 0.48f : 0.2f) * size;
                poly[i] = new Vector2(size * 0.5f + Mathf.Cos(a) * r, size * 0.5f + Mathf.Sin(a) * r - size * 0.02f);
            }
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[size * size];
            const int ss = 4;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int inside = 0;
                    for (int sy = 0; sy < ss; sy++)
                    {
                        for (int sx = 0; sx < ss; sx++)
                        {
                            if (InPolygon(poly, new Vector2(x + (sx + 0.5f) / ss, y + (sy + 0.5f) / ss)))
                            {
                                inside++;
                            }
                        }
                    }
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(255 * inside / (ss * ss)));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static bool InPolygon(Vector2[] poly, Vector2 p)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                {
                    c = !c;
                }
            }
            return c;
        }

        /// <summary>Multi-line text that wraps inside its rect.</summary>
        public static Text WrapText(string name, Transform parent, string value, int size, TextAnchor anchor, Color color)
        {
            Text t = Text(name, parent, value, size, anchor, color);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.12f;
            return t;
        }

        public static Image StarImage(string name, Transform parent, float size)
        {
            Image img = Image(name, parent, StarOff, Star);
            img.type = UnityEngine.UI.Image.Type.Simple;
            img.preserveAspect = true;
            img.raycastTarget = false;
            ((RectTransform)img.transform).sizeDelta = new Vector2(size, size);
            return img;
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

        /// <summary>Procedurally drawn chamfered frame (see FuiFrame).</summary>
        public static FuiFrame Frame(string name, Transform parent, Color fill, Color line, int cutCorners)
        {
            RectTransform rt = Rect(name, parent);
            FuiFrame f = rt.gameObject.AddComponent<FuiFrame>();
            f.cutCorners = cutCorners;
            f.Set(fill, line);
            return f;
        }

        public static FuiGlyph Glyph(string name, Transform parent, FuiGlyphKind kind, Color color)
        {
            RectTransform rt = Rect(name, parent);
            FuiGlyph g = rt.gameObject.AddComponent<FuiGlyph>();
            g.Kind = kind;
            g.color = color;
            g.raycastTarget = false;
            return g;
        }

        public static FuiBar Bar(string name, Transform parent, int segments)
        {
            RectTransform rt = Rect(name, parent);
            FuiBar b = rt.gameObject.AddComponent<FuiBar>();
            b.segments = segments;
            b.raycastTarget = false;
            return b;
        }

        public static FuiRuler Ruler(string name, Transform parent, int divisions, int majorEvery)
        {
            RectTransform rt = Rect(name, parent);
            FuiRuler r = rt.gameObject.AddComponent<FuiRuler>();
            r.divisions = divisions;
            r.majorEvery = majorEvery;
            r.raycastTarget = false;
            return r;
        }

        /// <summary>Small caps label used for FUI field names ("ANGLE", "// BRIEFING").</summary>
        public static Text Caption(string name, Transform parent, string value, int size, TextAnchor anchor)
        {
            Text t = Text(name, parent, value, size, anchor, TextDim);
            return t;
        }

        public static Button Button(string name, Transform parent, string label, int fontSize, out Text text, out FuiFrame background)
        {
            background = Frame(name, parent, AccentDim, Line, Fui.TL | Fui.BR);
            background.cut = 14f;
            Button b = background.gameObject.AddComponent<Button>();
            b.targetGraphic = background;
            ColorBlock cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
            cb.pressedColor = new Color(0.65f, 0.85f, 0.9f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.4f);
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

        /// <summary>FUI slider: tick ruler track, thin lit fill and a diamond handle. Whole row is touchable.</summary>
        public static Slider Slider(string name, Transform parent, float min, float max, float value)
        {
            RectTransform root = Rect(name, parent);
            Image hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);

            FuiRuler track = Ruler("Track", root, 24, 4);
            RectTransform trt = (RectTransform)track.transform;
            trt.anchorMin = new Vector2(0f, 0.5f);
            trt.anchorMax = new Vector2(1f, 0.5f);
            trt.sizeDelta = new Vector2(-40f, 34f);
            trt.anchoredPosition = Vector2.zero;
            track.lineColor = LineDim;

            RectTransform fillArea = Rect("FillArea", root);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(-40f, 4f);
            fillArea.anchoredPosition = Vector2.zero;
            Image fill = Image("Fill", fillArea, Accent, null);
            fill.raycastTarget = false;
            RectTransform frt = (RectTransform)fill.transform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(0.5f, 1f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;

            RectTransform handleArea = Rect("HandleArea", root);
            Stretch(handleArea, 20f, 20f, 0f, 0f);
            FuiGlyph handle = Glyph("Handle", handleArea, FuiGlyphKind.Diamond, Accent);
            handle.raycastTarget = true;
            RectTransform hrt = (RectTransform)handle.transform;
            hrt.anchorMin = new Vector2(0.5f, 0.5f);
            hrt.anchorMax = new Vector2(0.5f, 0.5f);
            hrt.sizeDelta = new Vector2(46f, 46f);
            FuiFrame stem = Frame("Stem", handle.transform, Accent, new Color(0f, 0f, 0f, 0f), 0);
            stem.raycastTarget = false;
            RectTransform srt = (RectTransform)stem.transform;
            srt.anchorMin = new Vector2(0.5f, 0.5f);
            srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.sizeDelta = new Vector2(2f, 70f);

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
