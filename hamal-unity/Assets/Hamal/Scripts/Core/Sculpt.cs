using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    /// Elipsoitleri yumuşak birleştirip tek yüzey çıkaran küçük heykel aracı (işaretli uzaklık + yüzey ağı).
    /// Yüz gibi, parçaların ek yeri görünmemesi gereken modeller için.
    public sealed class Sculpt
    {
        struct Prim { public Vector3 C, R; public Quaternion Inv; public Color Col; public float K; public bool Cut; }
        readonly List<Prim> prims = new List<Prim>();

        /// k: komşu yüzeyle kaynaşma payı (metre). cut: oyar.
        public Sculpt Add(float x, float y, float z, float rx, float ry, float rz, Color c, float k, bool cut = false, float pitch = 0, float yaw = 0, float roll = 0)
        {
            var q = MeshKit.Rot(pitch, yaw, roll); prims.Add(new Prim { C = new Vector3(x, y, z), R = new Vector3(rx, ry, rz), Inv = new Quaternion(-q.x, -q.y, -q.z, q.w), Col = c, K = k, Cut = cut }); return this;
        }
        public Sculpt Pair(float x, float y, float z, float rx, float ry, float rz, Color c, float k, bool cut = false, float pitch = 0, float yaw = 0, float roll = 0) { Add(x, y, z, rx, ry, rz, c, k, cut, pitch, yaw, roll); return Add(-x, y, z, rx, ry, rz, c, k, cut, pitch, -yaw, -roll); }

        float Dist(Vector3 p, out Color col)
        {
            float d = 1; col = Color.white; bool first = true;
            foreach (var s in prims)
            {
                var q = s.Inv * (p - s.C); var a = new Vector3(q.x / s.R.x, q.y / s.R.y, q.z / s.R.z); var b = new Vector3(a.x / s.R.x, a.y / s.R.y, a.z / s.R.z); float k0 = a.magnitude, k1 = b.magnitude, e = k1 < 1e-6f ? -Mathf.Min(s.R.x, Mathf.Min(s.R.y, s.R.z)) : k0 * (k0 - 1) / k1;
                if (first) { d = e; col = s.Col; first = false; continue; }
                if (s.Cut) { float h = Mathf.Clamp01(.5f - .5f * (d + e) / s.K); d = Mathf.Lerp(d, -e, h) + s.K * h * (1 - h); }
                else { float h = Mathf.Clamp01(.5f + .5f * (d - e) / s.K); d = Mathf.Lerp(d, e, h) - s.K * h * (1 - h); float t = Mathf.Clamp01((h - .35f) / .3f); col = col * (1 - t) + s.Col * t; }
            }
            return d;
        }

        public void Mesh(MeshKit k, Vector3 lo, Vector3 hi, float step)
        {
            int nx = (int)((hi.x - lo.x) / step) + 2, ny = (int)((hi.y - lo.y) / step) + 2, nz = (int)((hi.z - lo.z) / step) + 2; var f = new float[nx * ny * nz]; var id = new int[nx * ny * nz]; Color c;
            for (int z = 0; z < nz; z++) for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) f[x + nx * (y + ny * z)] = Dist(lo + new Vector3(x, y, z) * step, out c);
            int[] dx = { 0, 1, 0, 1, 0, 1, 0, 1 }, dy = { 0, 0, 1, 1, 0, 0, 1, 1 }, dz = { 0, 0, 0, 0, 1, 1, 1, 1 }; int[] ea = { 0, 2, 4, 6, 0, 1, 4, 5, 0, 1, 2, 3 }, eb = { 1, 3, 5, 7, 2, 3, 6, 7, 4, 5, 6, 7 };
            for (int z = 0; z < nz - 1; z++) for (int y = 0; y < ny - 1; y++) for (int x = 0; x < nx - 1; x++)
            {
                int i = x + nx * (y + ny * z), n = 0; var sum = Vector3.zero;
                for (int e = 0; e < 12; e++) { int a = ea[e], b = eb[e]; float u = f[i + dx[a] + nx * (dy[a] + ny * dz[a])], v = f[i + dx[b] + nx * (dy[b] + ny * dz[b])]; if (u < 0 == v < 0) continue; float t = u / (u - v); sum += new Vector3(dx[a] + (dx[b] - dx[a]) * t, dy[a] + (dy[b] - dy[a]) * t, dz[a] + (dz[b] - dz[a]) * t); n++; }
                id[i] = -1; if (n == 0) continue; var p = lo + (new Vector3(x, y, z) + sum / n) * step; const float h = .0008f; Color o; float d0 = Dist(p, out c); var g = new Vector3(Dist(p + new Vector3(h, 0, 0), out o) - d0, Dist(p + new Vector3(0, h, 0), out o) - d0, Dist(p + new Vector3(0, 0, h), out o) - d0); float m = Mathf.Max(1e-9f, g.magnitude); id[i] = k.V.Count; k.V.Add(p); k.N.Add(g / m); k.Col.Add(c);
            }
            for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
            {
                int i = x + nx * (y + ny * z); bool s = f[i] < 0; if (s != f[i + 1] < 0) Face(k, id[i], id[i - nx], id[i - nx - nx * ny], id[i - nx * ny]); if (s != f[i + nx] < 0) Face(k, id[i], id[i - 1], id[i - 1 - nx * ny], id[i - nx * ny]); if (s != f[i + nx * ny] < 0) Face(k, id[i], id[i - 1], id[i - 1 - nx], id[i - nx]);
            }
        }
        static void Face(MeshKit k, int a, int b, int c, int d) { if (a < 0 || b < 0 || c < 0 || d < 0) return; k.Oriented(a, b, c); k.Oriented(a, c, d); }
    }
}
