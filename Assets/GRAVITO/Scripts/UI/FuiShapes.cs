using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Gravito
{
    /// <summary>
    /// FUI ("fictional user interface") primitives drawn as meshes in OnPopulateMesh — no sprites,
    /// no textures. Colours are vertex colours multiplied by Graphic.color, so Button colour tints
    /// (which tint the CanvasRenderer) keep working.
    /// </summary>
    public static class Fui
    {
        public const int BL = 1, TL = 2, TR = 4, BR = 8;

        public static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 col)
        {
            int i = vh.currentVertCount;
            vh.AddVert(a, col, Vector2.zero);
            vh.AddVert(b, col, Vector2.zero);
            vh.AddVert(c, col, Vector2.zero);
            vh.AddVert(d, col, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        public static void Rect(VertexHelper vh, float x0, float y0, float x1, float y1, Color32 col)
        {
            Quad(vh, new Vector2(x0, y0), new Vector2(x0, y1), new Vector2(x1, y1), new Vector2(x1, y0), col);
        }

        /// <summary>Thick straight segment from a to b.</summary>
        public static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color32 col)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 1e-4f)
            {
                return;
            }
            Vector2 n = new Vector2(-d.y, d.x) * (0.5f * width / len);
            Quad(vh, a - n, a + n, b + n, b - n, col);
        }

        public static Color32 Tint(Color c, Color tint)
        {
            return new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a * tint.a);
        }
    }

    // Every custom Graphic needs its own CanvasRenderer: uGUI's Image/Text declare it themselves, the base
    // Graphic does not, and in the editor Graphic.canvasRenderer cannot add a missing one (GetComponent
    // returns a "fake null"), so the raycaster throws MissingComponentException and nothing is drawn.
    /// <summary>Chamfered panel: fill, mitred outline, optional corner brackets, edge ticks and a top accent notch.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class FuiFrame : MaskableGraphic
    {
        [SerializeField] private Color fillColor = new Color(0.01f, 0.05f, 0.08f, 0.78f);
        [SerializeField] private Color lineColor = new Color(0.3f, 0.95f, 1f, 0.55f);
        [SerializeField] private Color accentColor = new Color(0.3f, 0.95f, 1f, 0.95f);
        public float lineWidth = 2f;
        public float cut = 18f;
        public int cutCorners = Fui.TL | Fui.BR;
        /// <summary>Arm length of the corner brackets drawn just outside the frame (0 = none).</summary>
        public float bracket;
        public float bracketWidth = 3f;
        public float bracketOffset = 7f;
        /// <summary>Small ticks along the inside of the bottom edge (0 = none).</summary>
        public int ticks;
        public float tickLength = 7f;
        /// <summary>Length of the bright accent bar inside the top edge (0 = none).</summary>
        public float notch;

        private static readonly List<Vector2> Outer = new List<Vector2>(8);
        private static readonly List<Vector2> Inner = new List<Vector2>(8);

        public Color FillColor { get { return fillColor; } set { if (fillColor != value) { fillColor = value; SetVerticesDirty(); } } }
        public Color LineColor { get { return lineColor; } set { if (lineColor != value) { lineColor = value; SetVerticesDirty(); } } }
        public Color AccentColor { get { return accentColor; } set { if (accentColor != value) { accentColor = value; SetVerticesDirty(); } } }

        public void Set(Color fill, Color line)
        {
            fillColor = fill;
            lineColor = line;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            float x0 = r.xMin, y0 = r.yMin, x1 = r.xMax, y1 = r.yMax;
            float c = Mathf.Min(cut, Mathf.Min(r.width, r.height) * 0.45f);

            // Clockwise outline (y up): left edge up, top edge right, right edge down, bottom edge left.
            Outer.Clear();
            if ((cutCorners & Fui.BL) != 0) { Outer.Add(new Vector2(x0 + c, y0)); Outer.Add(new Vector2(x0, y0 + c)); } else Outer.Add(new Vector2(x0, y0));
            if ((cutCorners & Fui.TL) != 0) { Outer.Add(new Vector2(x0, y1 - c)); Outer.Add(new Vector2(x0 + c, y1)); } else Outer.Add(new Vector2(x0, y1));
            if ((cutCorners & Fui.TR) != 0) { Outer.Add(new Vector2(x1 - c, y1)); Outer.Add(new Vector2(x1, y1 - c)); } else Outer.Add(new Vector2(x1, y1));
            if ((cutCorners & Fui.BR) != 0) { Outer.Add(new Vector2(x1, y0 + c)); Outer.Add(new Vector2(x1 - c, y0)); } else Outer.Add(new Vector2(x1, y0));
            int n = Outer.Count;

            Color32 fill = Fui.Tint(fillColor, color);
            Color32 line = Fui.Tint(lineColor, color);
            Color32 accent = Fui.Tint(accentColor, color);

            if (fill.a > 0)
            {
                int start = vh.currentVertCount;
                vh.AddVert(new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f), fill, Vector2.zero);
                for (int i = 0; i < n; i++)
                {
                    vh.AddVert(Outer[i], fill, Vector2.zero);
                }
                for (int i = 0; i < n; i++)
                {
                    vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % n);
                }
            }

            if (lineWidth > 0f && line.a > 0)
            {
                Inner.Clear();
                for (int i = 0; i < n; i++)
                {
                    Vector2 prev = Outer[(i + n - 1) % n], p = Outer[i], next = Outer[(i + 1) % n];
                    Vector2 d1 = (p - prev).normalized, d2 = (next - p).normalized;
                    Vector2 n1 = new Vector2(d1.y, -d1.x), n2 = new Vector2(d2.y, -d2.x);
                    float k = 1f + Vector2.Dot(n1, n2);
                    Inner.Add(p + (n1 + n2) * (lineWidth / Mathf.Max(0.2f, k)));
                }
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    Fui.Quad(vh, Outer[i], Outer[j], Inner[j], Inner[i], line);
                }
            }

            if (bracket > 0f)
            {
                float o = bracketOffset, w = bracketWidth, L = bracket;
                // top-left
                Fui.Rect(vh, x0 - o, y1 + o - w, x0 - o + L, y1 + o, accent);
                Fui.Rect(vh, x0 - o, y1 + o - L, x0 - o + w, y1 + o - w, accent);
                // top-right
                Fui.Rect(vh, x1 + o - L, y1 + o - w, x1 + o, y1 + o, accent);
                Fui.Rect(vh, x1 + o - w, y1 + o - L, x1 + o, y1 + o - w, accent);
                // bottom-left
                Fui.Rect(vh, x0 - o, y0 - o, x0 - o + L, y0 - o + w, accent);
                Fui.Rect(vh, x0 - o, y0 - o + w, x0 - o + w, y0 - o + L, accent);
                // bottom-right
                Fui.Rect(vh, x1 + o - L, y0 - o, x1 + o, y0 - o + w, accent);
                Fui.Rect(vh, x1 + o - w, y0 - o + w, x1 + o, y0 - o + L, accent);
            }

            if (ticks > 0)
            {
                Color32 tick = Fui.Tint(new Color(lineColor.r, lineColor.g, lineColor.b, lineColor.a * 0.75f), color);
                float left = x0 + c + 14f, right = x1 - c - 14f, by = y0 + lineWidth + 4f;
                for (int i = 0; i < ticks; i++)
                {
                    float x = ticks == 1 ? (left + right) * 0.5f : Mathf.Lerp(left, right, i / (float)(ticks - 1));
                    float h = i % 4 == 0 ? tickLength * 1.7f : tickLength;
                    Fui.Rect(vh, x - 0.8f, by, x + 0.8f, by + h, tick);
                }
            }

            if (notch > 0f)
            {
                float nx = x0 + ((cutCorners & Fui.TL) != 0 ? c : 0f) + 14f;
                float ny = y1 - lineWidth - 5f;
                Fui.Rect(vh, nx, ny, nx + notch, ny + 3f, accent);
                Fui.Rect(vh, nx + notch + 8f, ny, nx + notch + 20f, ny + 3f, accent);
            }
        }
    }

    /// <summary>Segmented bar (slanted segments), e.g. launch power.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class FuiBar : MaskableGraphic
    {
        public int segments = 20;
        public float gap = 4f;
        public float skew = 6f;
        public Color onColor = new Color(0.3f, 0.95f, 1f, 0.95f);
        public Color offColor = new Color(0.3f, 0.95f, 1f, 0.16f);
        [SerializeField] private float value;

        public float Value
        {
            get { return value; }
            set
            {
                float v = Mathf.Clamp01(value);
                if (!Mathf.Approximately(v, this.value))
                {
                    this.value = v;
                    SetVerticesDirty();
                }
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            int n = Mathf.Max(1, segments);
            float w = (r.width - skew - gap * (n - 1)) / n;
            Color32 on = Fui.Tint(onColor, color), off = Fui.Tint(offColor, color);
            for (int i = 0; i < n; i++)
            {
                float x = r.xMin + i * (w + gap);
                bool lit = (i + 0.5f) / n <= value || (value >= 1f);
                Fui.Quad(vh, new Vector2(x, r.yMin), new Vector2(x + skew, r.yMax), new Vector2(x + skew + w, r.yMax), new Vector2(x + w, r.yMin), lit ? on : off);
            }
        }
    }

    /// <summary>Ruler: baseline with minor/major ticks and an optional marker (0..1, negative = none).</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class FuiRuler : MaskableGraphic
    {
        public int divisions = 20;
        public int majorEvery = 5;
        public float minor = 10f;
        public float major = 22f;
        public float baseline = 2f;
        public Color lineColor = new Color(0.3f, 0.95f, 1f, 0.45f);
        public Color markerColor = new Color(0.3f, 0.95f, 1f, 1f);
        [SerializeField] private float marker = -1f;

        public float Marker
        {
            get { return marker; }
            set
            {
                if (!Mathf.Approximately(value, marker))
                {
                    marker = value;
                    SetVerticesDirty();
                }
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            float cy = r.center.y;
            Color32 line = Fui.Tint(lineColor, color);
            Fui.Rect(vh, r.xMin, cy - baseline * 0.5f, r.xMax, cy + baseline * 0.5f, line);
            int n = Mathf.Max(1, divisions);
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(r.xMin, r.xMax, i / (float)n);
                float h = majorEvery > 0 && i % majorEvery == 0 ? major : minor;
                Fui.Rect(vh, x - 0.9f, cy - h * 0.5f, x + 0.9f, cy + h * 0.5f, line);
            }
            if (marker >= 0f)
            {
                Color32 m = Fui.Tint(markerColor, color);
                float x = Mathf.Lerp(r.xMin, r.xMax, Mathf.Clamp01(marker));
                Fui.Rect(vh, r.xMin, cy - baseline, x, cy + baseline, m);
                float s = Mathf.Min(r.height * 0.5f, 12f);
                Fui.Quad(vh, new Vector2(x, cy - s), new Vector2(x - s * 0.7f, cy), new Vector2(x, cy + s), new Vector2(x + s * 0.7f, cy), m);
            }
        }
    }

    public enum FuiGlyphKind { Diamond, ChevronLeft, ChevronRight, Plus, Minus, Menu, Check, Cross, Square, SquareOutline, Dot }

    /// <summary>Small drawn icons inside the rect's centred square.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class FuiGlyph : MaskableGraphic
    {
        [SerializeField] private FuiGlyphKind kind = FuiGlyphKind.Diamond;
        public float stroke = 6f;

        public FuiGlyphKind Kind { get { return kind; } set { if (kind != value) { kind = value; SetVerticesDirty(); } } }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            float s = Mathf.Min(r.width, r.height) * 0.5f;
            Vector2 c = r.center;
            Color32 col = color;
            float w = stroke;
            switch (kind)
            {
                case FuiGlyphKind.Diamond:
                    Fui.Quad(vh, c + new Vector2(0f, -s), c + new Vector2(-s, 0f), c + new Vector2(0f, s), c + new Vector2(s, 0f), col);
                    break;
                case FuiGlyphKind.ChevronLeft:
                    Fui.Line(vh, c + new Vector2(s * 0.35f, s * 0.7f), c + new Vector2(-s * 0.35f, 0f), w, col);
                    Fui.Line(vh, c + new Vector2(-s * 0.35f, 0f), c + new Vector2(s * 0.35f, -s * 0.7f), w, col);
                    break;
                case FuiGlyphKind.ChevronRight:
                    Fui.Line(vh, c + new Vector2(-s * 0.35f, s * 0.7f), c + new Vector2(s * 0.35f, 0f), w, col);
                    Fui.Line(vh, c + new Vector2(s * 0.35f, 0f), c + new Vector2(-s * 0.35f, -s * 0.7f), w, col);
                    break;
                case FuiGlyphKind.Plus:
                    Fui.Rect(vh, c.x - s * 0.7f, c.y - w * 0.5f, c.x + s * 0.7f, c.y + w * 0.5f, col);
                    Fui.Rect(vh, c.x - w * 0.5f, c.y - s * 0.7f, c.x + w * 0.5f, c.y - w * 0.5f, col);
                    Fui.Rect(vh, c.x - w * 0.5f, c.y + w * 0.5f, c.x + w * 0.5f, c.y + s * 0.7f, col);
                    break;
                case FuiGlyphKind.Minus:
                    Fui.Rect(vh, c.x - s * 0.7f, c.y - w * 0.5f, c.x + s * 0.7f, c.y + w * 0.5f, col);
                    break;
                case FuiGlyphKind.Menu:
                    for (int i = -1; i <= 1; i++)
                    {
                        float y = c.y + i * s * 0.55f;
                        Fui.Rect(vh, c.x - s * 0.8f, y - w * 0.5f, c.x + (i == 0 ? s * 0.4f : s * 0.8f), y + w * 0.5f, col);
                    }
                    break;
                case FuiGlyphKind.Check:
                    Fui.Line(vh, c + new Vector2(-s * 0.7f, 0f), c + new Vector2(-s * 0.2f, -s * 0.5f), w, col);
                    Fui.Line(vh, c + new Vector2(-s * 0.2f, -s * 0.5f), c + new Vector2(s * 0.75f, s * 0.6f), w, col);
                    break;
                case FuiGlyphKind.Cross:
                    Fui.Line(vh, c + new Vector2(-s * 0.6f, -s * 0.6f), c + new Vector2(s * 0.6f, s * 0.6f), w, col);
                    Fui.Line(vh, c + new Vector2(-s * 0.6f, s * 0.6f), c + new Vector2(s * 0.6f, -s * 0.6f), w, col);
                    break;
                case FuiGlyphKind.Square:
                    Fui.Rect(vh, c.x - s * 0.6f, c.y - s * 0.6f, c.x + s * 0.6f, c.y + s * 0.6f, col);
                    break;
                case FuiGlyphKind.SquareOutline:
                    float a = s * 0.6f, t = Mathf.Min(w, a);
                    Fui.Rect(vh, c.x - a, c.y - a, c.x + a, c.y - a + t, col);
                    Fui.Rect(vh, c.x - a, c.y + a - t, c.x + a, c.y + a, col);
                    Fui.Rect(vh, c.x - a, c.y - a + t, c.x - a + t, c.y + a - t, col);
                    Fui.Rect(vh, c.x + a - t, c.y - a + t, c.x + a, c.y + a - t, col);
                    break;
                default:
                    Fui.Quad(vh, c + new Vector2(-s * 0.35f, -s * 0.35f), c + new Vector2(-s * 0.35f, s * 0.35f), c + new Vector2(s * 0.35f, s * 0.35f), c + new Vector2(s * 0.35f, -s * 0.35f), col);
                    break;
            }
        }
    }

    /// <summary>A thin line that sweeps down its parent rect, over and over (unscaled time, no allocations).</summary>
    public class FuiScanline : MonoBehaviour
    {
        public float period = 3.6f;
        public float offset;
        private RectTransform rt;
        private RectTransform area;

        private void Awake()
        {
            rt = (RectTransform)transform;
            area = (RectTransform)transform.parent;
        }

        private void Update()
        {
            float t = Mathf.Repeat(Time.unscaledTime + offset, period) / period;
            rt.anchoredPosition = new Vector2(0f, -t * area.rect.height);
        }
    }

    /// <summary>Blinks a graphic on and off.</summary>
    public class FuiBlink : MonoBehaviour
    {
        public float period = 1f;
        private Graphic graphic;
        private bool shown = true;

        private void Awake()
        {
            graphic = GetComponent<Graphic>();
        }

        private void Update()
        {
            bool on = Mathf.Repeat(Time.unscaledTime, period) < period * 0.55f;
            if (on != shown && graphic != null)
            {
                shown = on;
                graphic.canvasRenderer.SetAlpha(on ? 1f : 0f);
            }
        }
    }
}
