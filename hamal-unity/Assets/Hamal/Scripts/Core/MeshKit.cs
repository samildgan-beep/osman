using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    /// Köşe renkli ağ üretici. Üçgen yönü, dışa bakan referansla kendiliğinden düzeltilir.
    public sealed class MeshKit
    {
        public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Color> Col = new List<Color>(); public readonly List<int> T = new List<int>();

        static float Dot(Vector3 a, Vector3 b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
        static Vector3 Norm(Vector3 a) { float m = a.magnitude; return m < 1e-6f ? new Vector3(0, 1, 0) : a / m; }
        static Vector3 Mul(Vector3 a, Vector3 b) { return new Vector3(a.x * b.x, a.y * b.y, a.z * b.z); }
        public static Quaternion Rot(float pitch, float yaw, float roll)
        {   // Unity sırası: z, x, y
            float p = pitch * Mathf.Deg2Rad / 2, y = yaw * Mathf.Deg2Rad / 2, r = roll * Mathf.Deg2Rad / 2;
            return new Quaternion(0, Mathf.Sin(y), 0, Mathf.Cos(y)) * new Quaternion(Mathf.Sin(p), 0, 0, Mathf.Cos(p)) * new Quaternion(0, 0, Mathf.Sin(r), Mathf.Cos(r));
        }
        /// y eksenini d yönüne çeviren dönüş.
        static Quaternion UpTo(Vector3 d)
        {
            d = Norm(d); if (d.y < -.9999f) return new Quaternion(1, 0, 0, 0); float w = 1 + d.y, m = Mathf.Sqrt(d.z * d.z + d.x * d.x + w * w); return new Quaternion(d.z / m, 0, -d.x / m, w / m);
        }

        void Tri(int a, int b, int d, Vector3 outward)
        {
            var c = Vector3.Cross(V[b] - V[a], V[d] - V[a]); if (c.magnitude < 1e-10f) return; if (Dot(c, outward) < 0) { int k = b; b = d; d = k; }
            T.Add(a); T.Add(b); T.Add(d);
        }
        /// Köşe normallerine göre yönlenen üçgen
        public void Oriented(int a, int b, int c) { Tri(a, b, c, N[a] + N[b] + N[c]); }
        void Quad(int a, int b, int d, int e, Vector3 o) { Tri(a, b, d, o); Tri(a, d, e, o); }
        int Vert(Vector3 p, Vector3 n, Color c) { V.Add(p); N.Add(n); Col.Add(c); return V.Count - 1; }

        public static SortedDictionary<Mat, MeshKit> Group(IEnumerable<Box> parts, float bevel)
        {
            var by = new SortedDictionary<Mat, MeshKit>();
            foreach (var b in parts) { if (b.Kind == Solid.PlayerOnly) continue; MeshKit k; if (!by.TryGetValue(b.M, out k)) by[b.M] = k = new MeshKit(); k.Add(b, bevel); }
            return by;
        }

        public void Add(Box b, float bevel)
        {
            var q = Rot(b.Pitch, b.Yaw, b.Roll); float bv = b.Bev < 0 ? 0 : b.Bev > 0 ? b.Bev : bevel, big = Mathf.Max(b.S.x, Mathf.Max(b.S.y, b.S.z)); int seg = big < .06f ? 8 : big < .25f ? 14 : big < 1 ? 22 : 28;
            switch (b.F)
            {
                case Form.Box: Box(b.C, b.S, q, b.Tint, bv); break;
                case Form.Soft: Super(b.C, b.S / 2, q, b.Tint, .32f, 18); break;
                case Form.Ball: Super(b.C, b.S / 2, q, b.Tint, 1, seg); break;
                case Form.CylY: Lathe(b.C, b.S, q, b.Tint, seg, 1, 1, bv); break;
                case Form.CylX: Lathe(b.C, new Vector3(b.S.y, b.S.x, b.S.z), q * Rot(0, 0, 90), b.Tint, seg, 1, 1, bv); break;
                case Form.CylZ: Lathe(b.C, new Vector3(b.S.x, b.S.z, b.S.y), q * Rot(90, 0, 0), b.Tint, seg, 1, 1, bv); break;
                case Form.Cone: Lathe(b.C, b.S, q, b.Tint, seg, .72f, 1, bv); break;
                case Form.Taper: Lathe(b.C, b.S, q, b.Tint, 12, .55f, 1, bv); break;
                case Form.Shrub: Shrub(b.C, b.S / 2, q, b.Tint); break;
                case Form.Ring: Torus(b.C, b.S, q, b.Tint, 32); break;
            }
        }

        /// Kenarları pahlı kutu: 6 yüz + 12 kenar + 8 köşe üçgeni.
        public void Box(Vector3 center, Vector3 size, Quaternion q, Color col, float bevel)
        {
            Vector3 h = size / 2; bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .45f); int s = V.Count; float[] hh = { h.x, h.y, h.z };
            for (int k = 0; k < 8; k++) for (int a = 0; a < 3; a++)
            {
                float[] p = new float[3], nn = new float[3]; for (int i = 0; i < 3; i++) { int sg = (k >> i & 1) != 0 ? 1 : -1; p[i] = sg * (hh[i] - (i == a ? 0 : bevel)); nn[i] = i == a ? sg : 0; }
                Vert(center + q * new Vector3(p[0], p[1], p[2]), q * new Vector3(nn[0], nn[1], nn[2]), col);
            }
            for (int a = 0; a < 3; a++)
            {
                int b = (a + 1) % 3, d = (a + 2) % 3;
                for (int sa = 0; sa < 2; sa++)
                {
                    int o = sa << a; Vector3 fn = N[s + o * 3 + a];
                    Quad(s + o * 3 + a, s + (o | 1 << b) * 3 + a, s + (o | 1 << b | 1 << d) * 3 + a, s + (o | 1 << d) * 3 + a, fn);
                    if (bevel > 0) for (int sb = 0; sb < 2; sb++) { int e = o | sb << b, f = e | 1 << d; Quad(s + e * 3 + a, s + f * 3 + a, s + f * 3 + b, s + e * 3 + b, fn + N[s + e * 3 + b]); }
                }
            }
            if (bevel > 0) for (int k = 0; k < 8; k++) Tri(s + k * 3, s + k * 3 + 1, s + k * 3 + 2, N[s + k * 3] + N[s + k * 3 + 1] + N[s + k * 3 + 2]);
        }

        static float Pw(float v, float e) { return Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), e); }
        /// Süper elipsoit: e=1 küre, küçüldükçe yastık.
        public void Super(Vector3 c, Vector3 r, Quaternion q, Color col, float e, int seg)
        {
            int s = V.Count, rings = Mathf.Max(6, seg * 2 / 3);
            for (int i = 0; i <= rings; i++) for (int j = 0; j <= seg; j++)
            {
                float a = Mathf.PI * i / rings, b = 2 * Mathf.PI * j / seg, sa = Mathf.Sin(a), ca = Mathf.Cos(a), sb = Mathf.Sin(b), cb = Mathf.Cos(b), re = e < 1 ? e : 1;
                var d = new Vector3(Pw(sa, re) * Pw(cb, re), Pw(ca, re), Pw(sa, re) * Pw(sb, re)); var n = new Vector3(Pw(sa, 2 - re) * Pw(cb, 2 - re) / r.x, Pw(ca, 2 - re) / r.y, Pw(sa, 2 - re) * Pw(sb, 2 - re) / r.z);
                Vert(c + q * Mul(d, r), q * Norm(n), col);
            }
            Grid(s, rings, seg);
        }
        /// Pürüzlü öbek ve yüzeyinden taşan çift yönlü yapraklar.
        void Shrub(Vector3 c, Vector3 r, Quaternion q, Color col)
        {
            var g = new Rng((int)(c.x * 971 + c.y * 389 + c.z * 617)); Super(c, r * .78f, q, col * .62f, 1, 9); int n = r.x > .15f ? 74 : 26; float l = Mathf.Max(.028f, r.x * (r.x > .15f ? .34f : .5f));
            for (int i = 0; i < n; i++)
            {
                float h = 1 - 2 * (i + .5f) / n, a = i * 2.39996f, w = Mathf.Sqrt(1 - h * h); var d = new Vector3(Mathf.Cos(a) * w, h, Mathf.Sin(a) * w); var p = c + q * Mul(d, r) * g.Range(.72f, 1.02f); var t = Norm(Vector3.Cross(d, new Vector3(g.Range(-1, 1), g.Range(-1, 1), g.Range(-1, 1)))); var up = Norm(d * g.Range(.3f, 1.1f) + Vector3.Cross(t, d) * g.Range(-1, 1) + new Vector3(0, .25f, 0)); var side = Norm(Vector3.Cross(up, d)); var tint = col * g.Range(.78f, 1.25f); float s = l * g.Range(.7f, 1.15f); var nn = Norm(q * d + new Vector3(0, .35f, 0)); int v = V.Count;
                Vert(p - up * s * .5f, nn, tint * .8f); Vert(p + side * s * .3f, nn, tint); Vert(p + up * s * .6f, nn, tint * 1.1f); Vert(p - side * s * .3f, nn, tint); T.Add(v); T.Add(v + 1); T.Add(v + 2); T.Add(v); T.Add(v + 2); T.Add(v + 3); T.Add(v); T.Add(v + 2); T.Add(v + 1); T.Add(v); T.Add(v + 3); T.Add(v + 2);
            }
        }
        void Grid(int s, int rings, int seg) { for (int i = 0; i < rings; i++) for (int j = 0; j < seg; j++) { int a = s + i * (seg + 1) + j; Quad(a, a + 1, a + seg + 2, a + seg + 1, N[a] + N[a + seg + 2]); } }

        /// y ekseni etrafında, alt/üst yarıçap oranlı ve kenarı pahlı silindir.
        void Lathe(Vector3 c, Vector3 size, Quaternion q, Color col, int seg, float bottom, float top, float bevel)
        {
            Vector3 h = size / 2; float b = Mathf.Min(bevel, Mathf.Min(h.y * .4f, Mathf.Min(h.x, h.z) * .3f)); float bx = b / h.x, slope = (bottom - top) * h.x / (2 * h.y);
            float[] y = { -h.y, -h.y, -h.y + b, h.y - b, h.y, h.y }, r = { 0, bottom - bx, bottom, top, top - bx, 0 }; int s = V.Count;
            for (int k = 0; k < 6; k++) for (int j = 0; j <= seg; j++)
            {
                float w = 2 * Mathf.PI * j / seg, cw = Mathf.Cos(w), sw = Mathf.Sin(w); bool cap = k < 2 || k > 3; var n = cap ? new Vector3(0, k < 2 ? -1 : 1, 0) : Norm(new Vector3(cw / h.x, slope / h.x, sw / h.z)); Vert(c + q * new Vector3(cw * r[k] * h.x, y[k], sw * r[k] * h.z), q * n, col);
            }
            Grid(s, 5, seg);
        }

        void Torus(Vector3 c, Vector3 size, Quaternion q, Color col, int seg)
        {
            float t = size.z / 2; Vector3 R = new Vector3(size.x / 2 - t, size.y / 2 - t, 0); int s = V.Count; const int ring = 10;
            for (int i = 0; i <= seg; i++) for (int j = 0; j <= ring; j++) { float a = 2 * Mathf.PI * i / seg, b = 2 * Mathf.PI * j / ring; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); var n = d * Mathf.Cos(b) + new Vector3(0, 0, Mathf.Sin(b)); Vert(c + q * (Mul(d, R) + n * t), q * n, col); }
            Grid(s, seg, ring);
        }

        public void Sphere(Vector3 center, Vector3 r, Color col, int seg = 12) { Super(center, r, new Quaternion(0, 0, 0, 1), col, 1, seg); }

        /// a'dan b'ye konik boru; uçları yuvarlak.
        public void Tube(Vector3 a, Vector3 b, float ra, float rb, Color col, int seg = 12)
        {
            var d = b - a; float len = d.magnitude; Loft(a, UpTo(d), col, seg, new[] { new Ring(-ra, .01f, .01f), new Ring(-ra * .7f, ra * .71f, ra * .71f), new Ring(0, ra, ra), new Ring(len, rb, rb), new Ring(len + rb * .7f, rb * .71f, rb * .71f), new Ring(len + rb, .01f, .01f) });
        }

        /// Elips kesit: y yüksekliği, yan ve ön-arka yarıçap, z kayması, köşelilik (1 elips, küçüldükçe köşeli).
        public struct Ring { public float Y, X, Z, Off, E; public Color? C; public Ring(float y, float x, float z, float off = 0, float e = 1, Color? c = null) { Y = y; X = x; Z = z; Off = off; E = e; C = c; } }

        /// Kesitleri yumuşak eğriyle birleştirir: gövde, baş, kol, bacak, araba gövdesi.
        public void Loft(Vector3 origin, Quaternion q, Color col, int seg, Ring[] rings, int sub = 1)
        {
            int s = V.Count, rows = (rings.Length - 1) * sub; var pts = new Vector3[(rows + 1) * (seg + 1)];
            for (int i = 0; i <= rows; i++)
            {
                int k = Mathf.Min(i / sub, rings.Length - 2); float t = i / (float)sub - k; Ring a = rings[Mathf.Max(0, k - 1)], b = rings[k], c = rings[k + 1], d = rings[Mathf.Min(rings.Length - 1, k + 2)];
                float y = Cr(a.Y, b.Y, c.Y, d.Y, t), x = Mathf.Max(.0005f, Cr(a.X, b.X, c.X, d.X, t)), z = Mathf.Max(.0005f, Cr(a.Z, b.Z, c.Z, d.Z, t)), o = Cr(a.Off, b.Off, c.Off, d.Off, t), e = b.E + (c.E - b.E) * t; Color cc = (t < .5f ? b.C : c.C) ?? col;
                for (int j = 0; j <= seg; j++) { float w = 2 * Mathf.PI * j / seg; var p = new Vector3(Pw(Mathf.Cos(w), e) * x, y, Pw(Mathf.Sin(w), e) * z + o); pts[i * (seg + 1) + j] = p; Vert(origin + q * p, new Vector3(0, 1, 0), cc); }
            }
            for (int i = 0; i <= rows; i++) for (int j = 0; j <= seg; j++)
            {
                int w = seg + 1, l = j == 0 ? seg - 1 : j - 1, r = j == seg ? 1 : j + 1; var du = pts[i * w + r] - pts[i * w + l]; var dv = pts[Mathf.Min(rows, i + 1) * w + j] - pts[Mathf.Max(0, i - 1) * w + j]; var n = Vector3.Cross(dv, du);
                var p = pts[i * w + j]; float mid = 0; for (int m = 0; m < seg; m++) mid += pts[i * w + m].z / seg; var o = new Vector3(p.x, 0, p.z - mid); if (n.magnitude < 1e-9f || o.magnitude < .002f) n = new Vector3(0, i < rows / 2 ? -1 : 1, 0); else if (Dot(n, o) < 0) n = -n; N[s + i * w + j] = q * Norm(n);
            }
            Grid(s, rows, seg);
        }
        static float Cr(float a, float b, float c, float d, float t) { float v = .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t); return Mathf.Clamp(v, Mathf.Min(b, c) - Mathf.Abs(c - b) * .15f, Mathf.Max(b, c) + Mathf.Abs(c - b) * .15f); }
    }
}
