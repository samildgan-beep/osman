using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    /// Yerde duran engel: ortası ve yarı boyu (yatay).
    public struct Block { public Vector3 C; public float X, Z; public Block(Vector3 c, float x, float z) { C = c; X = x; Z = z; } }

    /// Dairenin içinde yürünebilen yerler: duvar, dolap ve eşyaya değmeyen en kısa yol.
    public sealed class HostNav
    {
        public const float Cell = .1f, Body = .24f; readonly BuildingPlan p; readonly int w, h; readonly float x0; readonly bool[] wall; readonly float[] cost, g; readonly int[] from, mark, shut; int run, age = 1;

        public HostNav(BuildingPlan plan)
        {
            p = plan; x0 = p.Ax0; w = Mathf.RoundToInt(p.AW / Cell); h = Mathf.RoundToInt(p.D / Cell); int n = w * h; wall = new bool[n]; cost = new float[n]; g = new float[n]; from = new int[n]; mark = new int[n]; shut = new int[n]; var solid = new List<Block>(); float y = p.FloorY;
            foreach (var b in p.Boxes) if (b.Kind == Solid.World && b.Pitch == 0 && b.C.y - b.S.y / 2 < y + 1.75f && b.C.y + b.S.y / 2 > y + .06f && b.C.x + b.S.x / 2 > x0 - .5f) solid.Add(new Block(b.C, b.S.x / 2, b.S.z / 2));
            foreach (var d in p.Decor) if (d.Solid && Mathf.Abs(d.Pos.y - y) < .5f) solid.Add(new Block(d.Pos, .26f, .26f)); foreach (var q in p.Props) if (Mathf.Abs(q.Pos.y - y) < .5f) solid.Add(new Block(q.Pos, .16f, .16f));
            for (int i = 0; i < n; i++) { float near = 9; var c = At(i); foreach (var b in solid) near = Mathf.Min(near, Gap(c, b)); near = Mathf.Min(near, Mathf.Min(c.x - x0, p.Ax1 - c.x)); wall[i] = near < Body; cost[i] = 1 + Mathf.Clamp01((.42f - near) / .18f) * 1.5f; }
        }

        static float Gap(Vector3 v, Block b) { float dx = Mathf.Max(0, Mathf.Abs(v.x - b.C.x) - b.X), dz = Mathf.Max(0, Mathf.Abs(v.z - b.C.z) - b.Z); return Mathf.Sqrt(dx * dx + dz * dz); }
        Vector3 At(int i) { return new Vector3(x0 + (i % w + .5f) * Cell, p.FloorY, (i / w + .5f) * Cell); }
        int Index(Vector3 v) { int x = Mathf.Clamp(Mathf.FloorToInt((v.x - x0) / Cell), 0, w - 1), z = Mathf.Clamp(Mathf.FloorToInt(v.z / Cell), 0, h - 1); return z * w + x; }

        /// Yerdeki eşyalar değişince çağrılır.
        public void Set(List<Block> things)
        {
            age++; foreach (var b in things)
            {
                float rx = b.X + Body, rz = b.Z + Body; int a = Mathf.Max(0, Mathf.FloorToInt((b.C.x - rx - x0) / Cell)), c = Mathf.Min(w - 1, Mathf.FloorToInt((b.C.x + rx - x0) / Cell)), d = Mathf.Max(0, Mathf.FloorToInt((b.C.z - rz) / Cell)), e = Mathf.Min(h - 1, Mathf.FloorToInt((b.C.z + rz) / Cell));
                for (int z = d; z <= e; z++) for (int x = a; x <= c; x++) if (Gap(At(z * w + x), b) < Body) shut[z * w + x] = age;
            }
        }
        bool Shut(int i) { return wall[i] || shut[i] == age; }
        public bool Free(Vector3 v) { return v.x > x0 && v.x < p.Ax1 && v.z > 0 && v.z < p.D && !Shut(Index(v)); }
        /// En yakın boş nokta; yoksa kendisi.
        public Vector3 Near(Vector3 v)
        {
            if (Free(v)) return v; for (float r = Cell; r < 1.6f; r += Cell) { float best = 1e9f; Vector3 q = v; for (int k = 0; k < 24; k++) { float a = k * Mathf.PI / 12; var c = v + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); c.y = p.FloorY; if (Free(c) && cost[Index(c)] < best) { best = cost[Index(c)]; q = c; } } if (best < 1e8f) return q; } return v;
        }
        /// Arada duvar ve eşya yok: düz yürünür.
        public bool Clear(Vector3 a, Vector3 b) { a.y = b.y = p.FloorY; float d = (b - a).magnitude; int n = Mathf.RoundToInt(d / .05f) + 1; for (int i = 0; i <= n; i++) if (!Free(Vector3.Lerp(a, b, i / (float)n))) return false; return true; }
        /// Arada duvar yok: görür (eşya görüşü kapatmaz).
        public bool Sees(Vector3 a, Vector3 b)
        {
            a.y = b.y = p.FloorY + 1.5f; float d = (b - a).magnitude; int n = Mathf.RoundToInt(d / .08f) + 1; for (int i = 0; i <= n; i++) { var v = Vector3.Lerp(a, b, i / (float)n); if (Mathf.Abs(v.x - p.MidX) < .05f && (v.z < p.FrontDepth || v.z > p.BackZ)) return false; if ((v.z > p.FrontDepth && v.z < p.FrontDepth + .1f || v.z < p.BackZ && v.z > p.BackZ - .1f) && !Gate(v.x, 0)) return false; if (v.x < p.Ax0 && v.x > p.Ax0 - .15f && Mathf.Abs(v.z - p.CorrZ) > p.DoorW / 2) return false; } return true;
        }
        bool Gate(float x, float more) { return Mathf.Abs(x - p.Ax0 - p.AW * .25f) < p.RoomDoorW / 2 + more || Mathf.Abs(x - p.Ax0 - p.AW * .75f) < p.RoomDoorW / 2 + more; }
        /// Kapı aralığında ya da hemen önünde: burada durulmaz.
        public bool Doorway(Vector3 v) { bool z = v.z > p.FrontDepth - .75f && v.z < p.BackZ + .75f, corr = v.z > p.FrontDepth && v.z < p.BackZ; return z && !corr && Gate(v.x, .2f); }
        /// 0 salon, 1 yatak odası, 2 mutfak, 3 banyo; koridor -1, daire dışı -2
        public int Area(Vector3 v) { if (v.x < p.Ax0) return -2; if (v.z < p.FrontDepth + .05f) return v.x < p.MidX ? 1 : 0; return v.z > p.BackZ - .05f ? v.x < p.MidX ? 2 : 3 : -1; }
        public static int Area(Room r) { return r == Room.Living ? 0 : r == Room.Bedroom ? 1 : r == Room.Kitchen ? 2 : 3; }
        /// Koridordan odaya girilen yer
        public Vector3 Gate(int area) { return new Vector3(p.Ax0 + p.AW * (area == 0 || area == 3 ? .75f : .25f), p.FloorY, area < 2 ? p.FrontDepth + .05f : p.BackZ - .05f); }

        readonly List<int> heap = new List<int>(); readonly List<float> key = new List<float>();
        void Push(int i, float k) { heap.Add(i); key.Add(k); int c = heap.Count - 1; while (c > 0) { int u = (c - 1) / 2; if (key[u] <= key[c]) break; Swap(u, c); c = u; } }
        int Pop() { int r = heap[0], n = heap.Count - 1; Swap(0, n); heap.RemoveAt(n); key.RemoveAt(n); for (int c = 0; ;) { int l = c * 2 + 1; if (l >= n) break; if (l + 1 < n && key[l + 1] < key[l]) l++; if (key[c] <= key[l]) break; Swap(c, l); c = l; } return r; }
        void Swap(int a, int b) { int i = heap[a]; heap[a] = heap[b]; heap[b] = i; float k = key[a]; key[a] = key[b]; key[b] = k; }

        /// a'dan b'ye yol (a hariç); gidilemiyorsa null. avoid: varsa, bu kişinin dibinden geçmez.
        public List<Vector3> Find(Vector3 a, Vector3 b, Vector3? avoid = null)
        {
            a = Near(a); b = Near(b); int s = Index(a), t = Index(b); if (Shut(s) || Shut(t)) return null; run++; heap.Clear(); key.Clear(); g[s] = 0; mark[s] = run; from[s] = -1; Push(s, 0); int tx = t % w, tz = t / w; var done = false;
            while (heap.Count > 0)
            {
                float k = key[0]; int i = Pop(); if (i == t) { done = true; break; } int x = i % w, z = i / w; if (k > g[i] + H(x - tx, z - tz) + 1e-3f) continue;
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue; int nx = x + dx, nz = z + dz; if (nx < 0 || nz < 0 || nx >= w || nz >= h) continue; int j = nz * w + nx; if (Shut(j) || dx != 0 && dz != 0 && (Shut(z * w + nx) || Shut(nz * w + x))) continue;
                    float c = cost[j]; if (avoid.HasValue) { var q = At(j) - avoid.Value; q.y = 0; float m = q.magnitude; if (m < .8f) c += (.8f - m) * 14; } float n = g[i] + (dx != 0 && dz != 0 ? 1.4142f : 1) * c; if (mark[j] == run && n >= g[j]) continue; mark[j] = run; g[j] = n; from[j] = i; Push(j, n + H(nx - tx, nz - tz));
                }
            }
            if (!done) return null; var raw = new List<Vector3>(); for (int i = t; i != s; i = from[i]) raw.Add(At(i)); raw.Reverse(); if (raw.Count == 0) raw.Add(b); else raw[raw.Count - 1] = b;
            // İpi ger: arada engel yoksa ara noktalar atılır
            var r = new List<Vector3>(); var at = a; for (int i = 0; i < raw.Count;) { int j = Mathf.Min(raw.Count - 1, i + 40); while (j > i && !(Clear(at, raw[j]) && !(avoid.HasValue && Close(at, raw[j], avoid.Value)))) j--; r.Add(raw[j]); at = raw[j]; i = j + 1; } return r;
        }
        static float H(float x, float z) { x = Mathf.Abs(x); z = Mathf.Abs(z); return Mathf.Max(x, z) + .4142f * Mathf.Min(x, z); }
        static bool Close(Vector3 a, Vector3 b, Vector3 q) { return Away(q, a, b) < .5f; }
        /// q'nun ab parçasına yatay uzaklığı
        public static float Away(Vector3 q, Vector3 a, Vector3 b) { a.y = b.y = q.y = 0; var d = b - a; float l = Vector3.Dot(d, d); return (q - a - d * (l < 1e-6f ? 0 : Mathf.Clamp01(Vector3.Dot(q - a, d) / l))).magnitude; }
        public static float Away(Vector3 q, List<Vector3> path) { float m = 1e9f; for (int i = 1; i < path.Count; i++) m = Mathf.Min(m, Away(q, path[i - 1], path[i])); return m; }
        public static float Length(Vector3 a, List<Vector3> path) { float l = 0; foreach (var q in path) { l += (q - a).magnitude; a = q; } return l; }

        /// Bir oda (ya da koridor) içindeki boş duraklar.
        public IEnumerable<Vector3> Places(int area) { for (int z = 1; z < h; z += 2) for (int x = 1; x < w; x += 2) { int i = z * w + x; if (!Shut(i)) { var v = At(i); if (Area(v) == area && !Doorway(v)) yield return v; } } }
    }
}
