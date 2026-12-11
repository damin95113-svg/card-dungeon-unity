// Canvas2D: a small immediate-mode emulation of the HTML canvas 2D API,
// so the web prototype's drawing code can be ported almost line for line.
// Shapes go into one vertex-coloured mesh (drawn in call order); text is drawn in OnGUI on top.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CardDungeon
{
    public class Grad
    {
        public readonly List<(float t, Color c)> stops = new();
        public void addColorStop(float t, string c) => stops.Add((t, Canvas2D.ParseColor(c)));
        public Color Avg()
        {
            if (stops.Count == 0) return Color.clear;
            // the middle of the gradient is the best single colour stand-in
            stops.Sort((a, b) => a.t.CompareTo(b.t));
            for (int i = 0; i < stops.Count - 1; i++)
                if (stops[i].t <= .5f && stops[i + 1].t >= .5f)
                {
                    float k = (0.5f - stops[i].t) / Mathf.Max(1e-4f, stops[i + 1].t - stops[i].t);
                    return Color.Lerp(stops[i].c, stops[i + 1].c, k);
                }
            return stops[0].c;
        }
    }

    public class Canvas2D
    {
        // ---- state ----
        struct St { public Matrix3x2 m; public float alpha; public object fill, stroke; public float lw; public float[] dash; public string font, align, baseline; }
        St s;
        readonly Stack<St> stack = new();
        public object fillStyle { get => s.fill; set => s.fill = value; }
        public object strokeStyle { get => s.stroke; set => s.stroke = value; }
        public float lineWidth { get => s.lw; set => s.lw = value; }
        public float globalAlpha { get => s.alpha; set => s.alpha = value; }
        public string font { get => s.font; set => s.font = value; }
        public string textAlign { get => s.align; set => s.align = value; }
        public string textBaseline { get => s.baseline; set => s.baseline = value; }
        public string lineCap = "butt";
        public void setLineDash(params float[] dash) { s.dash = dash; }

        // ---- output ----
        readonly List<Vector3> verts = new();
        readonly List<Color32> cols = new();
        readonly List<int> tris = new(), tris2 = new();
        // standing mode (world layer): geometry drawn between stand() and flat() rises from the anchor's floor line along upL
        // (camera up in this mesh's local space, px) and goes to submesh 1, whose material pushes it toward the camera.
        bool standing; float sy; public Vector3 upL = new(0, 0, -1);
        public void stand(float ax, float ay) { standing = true; sy = ay; } // anchor in canvas coords (the world layer has no base transform)
        public void flat() => standing = false;
        public bool hideStand; // standing geometry is skipped (a pixel sprite replaces the body); flat tells still draw
        Vector3 V(Vector2 p) => standing ? new Vector3(p.x, -sy, 0) + upL * (sy - p.y) : new Vector3(p.x, -p.y);
        List<int> Tris => standing ? tris2 : tris;
        public struct TextCmd { public string text; public Vector2 pos; public float h, size, rot; public Color color; public string align, baseline; public bool bold; public float maxW; }
        public readonly List<TextCmd> texts = new();
        public Mesh mesh;

        public Canvas2D() { mesh = new Mesh(); mesh.MarkDynamic(); mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; Reset(); }
        void Reset() { s = new St { m = Matrix3x2.Identity, alpha = 1, fill = "#000", stroke = "#000", lw = 1, font = "10px sans-serif", align = "start", baseline = "alphabetic" }; stack.Clear(); }

        public void BeginFrame() { standing = false; verts.Clear(); cols.Clear(); tris.Clear(); tris2.Clear(); texts.Clear(); Reset(); path.Clear(); }
        public void EndFrame()
        {
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.subMeshCount = 2; mesh.SetTriangles(tris, 0); mesh.SetTriangles(tris2, 1);
            mesh.bounds = new Bounds(new Vector3(400, -280, 0), new Vector3(100000, 100000, 10));
        }

        // Soft floor light in the existing world mesh. No per-actor lights or materials.
        public void GroundGlow(float x, float y, float radius, Color tint)
        {
            const int steps = 24;
            int center = verts.Count;
            verts.Add(new Vector3(x, -y)); cols.Add(tint);
            for (int ring = 0; ring < 2; ring++)
            {
                float r = radius * (ring == 0 ? .48f : 1);
                tint.a = ring == 0 ? tint.a * .36f : 0;
                for (int i = 0; i < steps; ++i)
                {
                    float a = i * (Mathf.PI * 2 / steps);
                    verts.Add(new Vector3(x + Mathf.Cos(a) * r, -y + Mathf.Sin(a) * r));
                    cols.Add(tint);
                }
            }
            for (int i = 0; i < steps; ++i)
            {
                int a = center + 1 + i, b = center + 1 + (i + 1) % steps;
                tris.Add(center); tris.Add(b); tris.Add(a);
                tris.Add(a); tris.Add(b); tris.Add(b + steps);
                tris.Add(a); tris.Add(b + steps); tris.Add(a + steps);
            }
        }

        // ---- transforms ----
        public void save() => stack.Push(s);
        public void restore() { if (stack.Count > 0) s = stack.Pop(); }
        public void translate(float x, float y) => s.m = Matrix3x2.Translate(x, y) * s.m;
        public void rotate(float a) => s.m = Matrix3x2.Rotate(a) * s.m;
        public void scale(float x, float y) => s.m = Matrix3x2.Scale(x, y) * s.m;
        public void setTransform(float a, float b, float c, float d, float e, float f) => s.m = new Matrix3x2(a, b, c, d, e, f);
        Vector2 T(float x, float y) => s.m.Apply(x, y);
        float ScaleK => Mathf.Sqrt(Mathf.Abs(s.m.a * s.m.d - s.m.b * s.m.c));

        // ---- path ----
        readonly List<List<Vector2>> path = new();
        readonly List<bool> closed = new();
        List<Vector2> cur;
        public void beginPath() { path.Clear(); closed.Clear(); cur = null; }
        public void moveTo(float x, float y) { cur = new List<Vector2> { T(x, y) }; path.Add(cur); closed.Add(false); }
        public void lineTo(float x, float y) { if (cur == null) { moveTo(x, y); return; } cur.Add(T(x, y)); }
        public void closePath() { if (cur != null) { closed[closed.Count - 1] = true; var p0 = cur[0]; cur = new List<Vector2> { p0 }; path.Add(cur); closed.Add(false); } }
        public void rect(float x, float y, float w, float h) { moveTo(x, y); lineTo(x + w, y); lineTo(x + w, y + h); lineTo(x, y + h); closePath(); }
        public void roundRect(float x, float y, float w, float h, float r)
        {
            r = Mathf.Max(0, Mathf.Min(r, Mathf.Abs(w) / 2, Mathf.Abs(h) / 2));
            if (r < .5f) { rect(x, y, w, h); return; }
            moveTo(x + r, y);
            arcPts(x + w - r, y + r, r, r, 0, -Mathf.PI / 2, 0, false);
            arcPts(x + w - r, y + h - r, r, r, 0, 0, Mathf.PI / 2, false);
            arcPts(x + r, y + h - r, r, r, 0, Mathf.PI / 2, Mathf.PI, false);
            arcPts(x + r, y + r, r, r, 0, Mathf.PI, Mathf.PI * 1.5f, false);
            closePath();
        }
        public void arc(float x, float y, float r, float a0, float a1, bool ccw = false) => arcPts(x, y, r, r, 0, a0, a1, ccw);
        public void ellipse(float x, float y, float rx, float ry, float rot, float a0, float a1, bool ccw = false) => arcPts(x, y, rx, ry, rot, a0, a1, ccw);
        void arcPts(float x, float y, float rx, float ry, float rot, float a0, float a1, bool ccw)
        {
            float sweep = a1 - a0;
            if (!ccw) { if (sweep >= Mathf.PI * 2) sweep = Mathf.PI * 2; else if (sweep < 0) { sweep = sweep % (Mathf.PI * 2); if (sweep < 0) sweep += Mathf.PI * 2; } }
            else { if (-sweep >= Mathf.PI * 2) sweep = -Mathf.PI * 2; else if (sweep > 0) { sweep = sweep % (Mathf.PI * 2); if (sweep > 0) sweep -= Mathf.PI * 2; } }
            float rr = Mathf.Max(rx, ry) * ScaleK;
            int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(sweep) * Mathf.Sqrt(Mathf.Max(rr, 1)) * 0.9f), 4, 96);
            float cr = Mathf.Cos(rot), sr = Mathf.Sin(rot);
            for (int i = 0; i <= n; i++)
            {
                float a = a0 + sweep * i / n, px = Mathf.Cos(a) * rx, py = Mathf.Sin(a) * ry;
                float X = x + px * cr - py * sr, Y = y + px * sr + py * cr;
                if (cur == null || (i == 0 && cur.Count == 0)) moveTo(X, Y); else lineTo(X, Y);
            }
        }
        public void bezierCurveTo(float c1x, float c1y, float c2x, float c2y, float x, float y)
        {
            if (cur == null) moveTo(c1x, c1y);
            var p0 = s.m.Inverse().Apply(cur[cur.Count - 1].x, cur[cur.Count - 1].y);
            for (int i = 1; i <= 12; i++)
            {
                float t = i / 12f, u = 1 - t;
                lineTo(u * u * u * p0.x + 3 * u * u * t * c1x + 3 * u * t * t * c2x + t * t * t * x,
                       u * u * u * p0.y + 3 * u * u * t * c1y + 3 * u * t * t * c2y + t * t * t * y);
            }
        }
        public void quadraticCurveTo(float cx, float cy, float x, float y)
        {
            if (cur == null) moveTo(cx, cy);
            var p0 = s.m.Inverse().Apply(cur[cur.Count - 1].x, cur[cur.Count - 1].y);
            for (int i = 1; i <= 10; i++) { float t = i / 10f, u = 1 - t; lineTo(u * u * p0.x + 2 * u * t * cx + t * t * x, u * u * p0.y + 2 * u * t * cy + t * t * y); }
        }
        public void clip() { }

        // ---- drawing ----
        Color Resolve(object st)
        {
            Color c = st is Grad g ? g.Avg() : st is Color cc ? cc : ParseColor(st as string);
            c.a *= Mathf.Clamp01(s.alpha);
            return c;
        }
        public void fill()
        {
            var c = Resolve(s.fill); if (c.a <= 0.002f) return;
            for (int i = 0; i < path.Count; i++) if (path[i].Count >= 3) FillPoly(path[i], c);
        }
        public void stroke()
        {
            var c = Resolve(s.stroke); if (c.a <= 0.002f) return;
            float hw = Mathf.Max(.35f, s.lw * ScaleK / 2);
            for (int i = 0; i < path.Count; i++)
            {
                var p = path[i]; if (p.Count < 2) continue;
                int index = 0; float scale = ScaleK;
                bool dashed = s.dash != null && s.dash.Length > 0 && scale > 0;
                float remaining = dashed ? s.dash[0] * scale : 0;
                int count = closed[i] ? p.Count : p.Count - 1;
                for (int k = 0; k < count; k++)
                {
                    Vector2 a = p[k], b = p[(k + 1) % p.Count];
                    if (!dashed) { Seg(a, b, hw, c); continue; }
                    float length = Vector2.Distance(a, b), offset = 0;
                    while (offset < length)
                    {
                        float step = Mathf.Min(remaining, length - offset);
                        if ((index & 1) == 0) Seg(Vector2.Lerp(a,b,offset/length), Vector2.Lerp(a,b,(offset+step)/length),hw,c);
                        offset += step; remaining -= step;
                        if (remaining <= 0) { index++; remaining = s.dash[index % s.dash.Length] * scale; }
                    }
                }
            }
        }
        public void fillRect(float x, float y, float w, float h) { var c = Resolve(s.fill); if (c.a <= 0.002f) return; Quad(T(x, y), T(x + w, y), T(x + w, y + h), T(x, y + h), c); }
        public void strokeRect(float x, float y, float w, float h) { var sv = path.ToArray(); var sc = closed.ToArray(); var cv = cur; beginPath(); rect(x, y, w, h); stroke(); path.Clear(); path.AddRange(sv); closed.Clear(); closed.AddRange(sc); cur = cv; }
        public void clearRect(float x, float y, float w, float h) { }

        // ---- text ----
        public float FontPx { get { var f = s.font; int i = f.IndexOf("px", StringComparison.Ordinal); if (i < 0) return 10; int j = i - 1; while (j >= 0 && (char.IsDigit(f[j]) || f[j] == '.')) j--; float.TryParse(f.Substring(j + 1, i - j - 1), NumberStyles.Float, CultureInfo.InvariantCulture, out var v); return v > 0 ? v : 10; } }
        bool Bold => s.font.StartsWith("700") || s.font.StartsWith("800") || s.font.StartsWith("900") || s.font.StartsWith("bold") || s.font.StartsWith("400 ") && s.font.Contains("Black Han");
        public void fillText(object str, float x, float y, float maxW = 0)
        {
            var c = Resolve(s.fill); if (c.a <= 0.002f || standing && hideStand) return;
            var p = T(x, y); float th = 0; if (standing) { th = sy - p.y; p.y = sy; }
            texts.Add(new TextCmd { text = Convert.ToString(str, CultureInfo.InvariantCulture), pos = p, h = th, size = FontPx * ScaleK, rot = Mathf.Atan2(s.m.b, s.m.a), color = c, align = s.align, baseline = s.baseline, bold = Bold, maxW = maxW * ScaleK });
        }
        public void strokeText(object str, float x, float y, float maxW = 0) { }
        public static Func<string, float, bool, float> Measure = (t, px, b) => t.Length * px * .55f;
        public (float width, int _) measureText(string t) => (Measure(t, FontPx, Bold), 0);
        public Grad createLinearGradient(float a, float b, float c, float d) => new Grad();
        public Grad createRadialGradient(float a, float b, float c, float d, float e, float f) => new Grad();

        // ---- geometry helpers ----
        void Quad(Vector2 a, Vector2 b, Vector2 c2, Vector2 d, Color c)
        {
            if (standing && hideStand) return;
            int i = verts.Count; Color32 k = c;
            verts.Add(V(a)); verts.Add(V(b)); verts.Add(V(c2)); verts.Add(V(d));
            cols.Add(k); cols.Add(k); cols.Add(k); cols.Add(k);
            var tl = Tris; tl.Add(i); tl.Add(i + 1); tl.Add(i + 2); tl.Add(i); tl.Add(i + 2); tl.Add(i + 3);
        }
        void Seg(Vector2 a, Vector2 b, float hw, Color c)
        {
            var d = b - a; float l = d.magnitude; if (l < 1e-4f) return; d /= l;
            var n = new Vector2(-d.y, d.x) * hw; var e = d * hw * .5f; // small overlap closes joints
            Quad(a - e + n, b + e + n, b + e - n, a - e - n, c);
        }
        void FillPoly(List<Vector2> pts, Color c)
        {
            // drop duplicated closing point
            var p = new List<Vector2>(pts);
            if (p.Count > 3 && (p[0] - p[p.Count - 1]).sqrMagnitude < 1e-6f) p.RemoveAt(p.Count - 1);
            for (int i = p.Count - 1; i > 0; i--) if ((p[i] - p[i - 1]).sqrMagnitude < 1e-8f) p.RemoveAt(i);
            int n = p.Count; if (n < 3 || standing && hideStand) return;
            int b0 = verts.Count; Color32 k = c;
            foreach (var v in p) { verts.Add(V(v)); cols.Add(k); }
            if (IsConvex(p)) { for (int i = 1; i < n - 1; i++) { Tris.Add(b0); Tris.Add(b0 + i); Tris.Add(b0 + i + 1); } return; }
            // ear clipping
            float area = 0; for (int i = 0; i < n; i++) { var a = p[i]; var bb = p[(i + 1) % n]; area += a.x * bb.y - bb.x * a.y; }
            var idx = new List<int>(); for (int i = 0; i < n; i++) idx.Add(i);
            int guard = 0;
            while (idx.Count > 3 && guard++ < 5000)
            {
                bool cut = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int i0 = idx[(i + idx.Count - 1) % idx.Count], i1 = idx[i], i2 = idx[(i + 1) % idx.Count];
                    var A = p[i0]; var B = p[i1]; var C = p[i2];
                    float cr = (B.x - A.x) * (C.y - A.y) - (B.y - A.y) * (C.x - A.x);
                    if (cr * area <= 0) continue;
                    bool inside = false;
                    foreach (var j in idx) { if (j == i0 || j == i1 || j == i2) continue; if (InTri(p[j], A, B, C)) { inside = true; break; } }
                    if (inside) continue;
                    Tris.Add(b0 + i0); Tris.Add(b0 + i1); Tris.Add(b0 + i2); idx.RemoveAt(i); cut = true; break;
                }
                if (!cut) break;
            }
            if (idx.Count == 3) { Tris.Add(b0 + idx[0]); Tris.Add(b0 + idx[1]); Tris.Add(b0 + idx[2]); }
            else for (int i = 1; i < idx.Count - 1; i++) { Tris.Add(b0 + idx[0]); Tris.Add(b0 + idx[i]); Tris.Add(b0 + idx[i + 1]); }
        }
        static bool IsConvex(List<Vector2> p)
        {
            int n = p.Count; float sign = 0;
            for (int i = 0; i < n; i++)
            {
                var a = p[i]; var b = p[(i + 1) % n]; var c = p[(i + 2) % n];
                float cr = (b.x - a.x) * (c.y - b.y) - (b.y - a.y) * (c.x - b.x);
                if (Mathf.Abs(cr) < 1e-6f) continue;
                if (sign == 0) sign = Mathf.Sign(cr); else if (Mathf.Sign(cr) != sign) return false;
            }
            return true;
        }
        static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y), d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y), d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0; return !(neg && pos);
        }

        // ---- colours ----
        static readonly Dictionary<string, Color> cache = new();
        public static Color ParseColor(string str)
        {
            if (string.IsNullOrEmpty(str)) return Color.clear;
            if (cache.TryGetValue(str, out var c)) return c;
            c = Color.black; var t = str.Trim();
            try
            {
                if (t[0] == '#')
                {
                    var h = t.Substring(1);
                    if (h.Length == 3 || h.Length == 4) h = string.Concat(Array.ConvertAll(h.ToCharArray(), ch => new string(ch, 2)));
                    uint v = uint.Parse(h, NumberStyles.HexNumber);
                    if (h.Length == 6) c = new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
                    else c = new Color32((byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v);
                }
                else if (t.StartsWith("rgb"))
                {
                    var a = t.Substring(t.IndexOf('(') + 1).TrimEnd(')').Split(',');
                    float F(int i) => float.Parse(a[i].Trim(), CultureInfo.InvariantCulture);
                    c = new Color(F(0) / 255f, F(1) / 255f, F(2) / 255f, a.Length > 3 ? F(3) : 1);
                }
                else if (t == "white" || t == "#fff") c = Color.white;
                else if (t == "transparent") c = Color.clear;
            }
            catch { c = Color.magenta; }
            cache[str] = c; return c;
        }
    }

    public struct Matrix3x2
    {
        public float a, b, c, d, e, f; // x' = a*x + c*y + e ; y' = b*x + d*y + f
        public Matrix3x2(float a, float b, float c, float d, float e, float f) { this.a = a; this.b = b; this.c = c; this.d = d; this.e = e; this.f = f; }
        public static Matrix3x2 Identity => new(1, 0, 0, 1, 0, 0);
        public static Matrix3x2 Translate(float x, float y) => new(1, 0, 0, 1, x, y);
        public static Matrix3x2 Scale(float x, float y) => new(x, 0, 0, y, 0, 0);
        public static Matrix3x2 Rotate(float r) { float cs = Mathf.Cos(r), sn = Mathf.Sin(r); return new(cs, sn, -sn, cs, 0, 0); }
        // (A * B) applies A first, then B  (local op * current)
        public static Matrix3x2 operator *(Matrix3x2 A, Matrix3x2 B) => new(
            A.a * B.a + A.b * B.c, A.a * B.b + A.b * B.d,
            A.c * B.a + A.d * B.c, A.c * B.b + A.d * B.d,
            A.e * B.a + A.f * B.c + B.e, A.e * B.b + A.f * B.d + B.f);
        public Vector2 Apply(float x, float y) => new(a * x + c * y + e, b * x + d * y + f);
        public Matrix3x2 Inverse()
        {
            float det = a * d - b * c; if (Mathf.Abs(det) < 1e-9f) return Identity;
            float ia = d / det, ib = -b / det, ic = -c / det, id = a / det;
            return new Matrix3x2(ia, ib, ic, id, -(e * ia + f * ic), -(e * ib + f * id));
        }
    }
}
