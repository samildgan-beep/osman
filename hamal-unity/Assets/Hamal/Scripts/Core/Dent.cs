using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    /// Çarpan eşyanın ağını gerçekten ezer: köşeler darbe yönünde içeri çöker, çevresi kırışır.
    public static class Dent
    {
        /// Uzun kenarları böler; kutunun düz yüzünde ezilecek köşe oluşur.
        public static void Subdivide(List<Vector3> v, List<Vector3> n, List<Color> c, List<int> t, float edge, int limit = 60000)
        {
            for (int pass = 0; pass < 8; pass++)
            {
                var mid = new Dictionary<long, int>(); var o = new List<int>(t.Count * 2); bool cut = false;
                for (int i = 0; i < t.Count; i += 3)
                {   // Üçgenin uzun kenarları ortadan bölünür. Karar yalnızca kenara bağlı olduğundan komşuyla arada çatlak kalmaz.
                    int a = t[i], b = t[i + 1], d = t[i + 2]; int ab = Mid(a, b, v, n, c, mid, edge, limit), bd = Mid(b, d, v, n, c, mid, edge, limit), da = Mid(d, a, v, n, c, mid, edge, limit); int k = (ab >= 0 ? 1 : 0) + (bd >= 0 ? 1 : 0) + (da >= 0 ? 1 : 0);
                    if (k == 0) { Add(o, a, b, d); continue; } cut = true;
                    if (k == 3) { Add(o, a, ab, da); Add(o, ab, b, bd); Add(o, da, bd, d); Add(o, ab, bd, da); continue; }
                    while (k == 1 && ab < 0 || k == 2 && da >= 0) { int x = a; a = b; b = d; d = x; x = ab; ab = bd; bd = da; da = x; }
                    if (k == 1) { Add(o, a, ab, d); Add(o, ab, b, d); } else { Add(o, ab, b, bd); if ((v[a] - v[bd]).sqrMagnitude < (v[ab] - v[d]).sqrMagnitude) { Add(o, a, ab, bd); Add(o, a, bd, d); } else { Add(o, a, ab, d); Add(o, ab, bd, d); } }
                }
                t.Clear(); t.AddRange(o); if (!cut) return;
            }
        }
        static void Add(List<int> o, int a, int b, int c) { o.Add(a); o.Add(b); o.Add(c); }
        static int Mid(int a, int b, List<Vector3> v, List<Vector3> n, List<Color> c, Dictionary<long, int> mid, float edge, int limit)
        {
            if ((v[a] - v[b]).sqrMagnitude <= edge * edge || v.Count >= limit) return -1; long key = a < b ? (long)a << 32 | (uint)b : (long)b << 32 | (uint)a; int m; if (mid.TryGetValue(key, out m)) return m;
            v.Add((v[a] + v[b]) / 2); n.Add((n[a] + n[b]).normalized); c.Add((c[a] + c[b]) * .5f); return mid[key] = v.Count - 1;
        }

        /// at: darbe noktası, push: içeri yön (birim), hepsi eşyanın kendi ekseninde. Kenar ve köşeler daha çok ezilir.
        public static bool Hit(IList<Vector3> v, Vector3 at, Vector3 push, float radius, float depth, int seed)
        {
            bool any = false;
            for (int i = 0; i < v.Count; i++)
            {
                var d = v[i] - at; float r = d.magnitude / radius; if (r >= 1) continue; float k = (1 - r * r) * (1 - r * r), crease = Noise(v[i] * 34, seed) * .5f + Noise(v[i] * 71, seed + 7) * .25f; any = true;
                v[i] += push * depth * k * (1 + crease * .7f) + new Vector3(Noise(v[i] * 23, seed + 1), Noise(v[i] * 23, seed + 2), Noise(v[i] * 23, seed + 3)) * depth * .28f * Mathf.Sin(Mathf.Clamp01(r) * Mathf.PI);
            }
            return any;
        }
        /// Sert düşen koli bütünüyle çöker: yanlar karnından şişer, üst kapak yamulur.
        public static void Slump(IList<Vector3> v, Vector3 half, float amount, int seed)
        {
            for (int i = 0; i < v.Count; i++)
            {
                var p = v[i]; float y = p.y / half.y, up = (y + 1) / 2, belly = 1 - y * y; float lean = Noise(new Vector3(seed, 2, 3), seed) * amount * .35f; float tilt = Noise(new Vector3(p.x / half.x * .9f + 5, 0, p.z / half.z * .9f), seed + 4);
                v[i] = new Vector3(p.x * (1 + belly * amount * .22f) + lean * up * half.x, p.y - up * up * amount * half.y * (.45f + .5f * tilt) , p.z * (1 + belly * amount * .22f) + lean * up * half.z * .6f);
            }
        }

        /// Ezilen ağın yüzey yönleri. Köşe paylaşılan yerde yumuşak, ayrık yerde keskin kalır.
        public static void Normals(IList<Vector3> v, IList<Vector3> n, IList<int> t)
        {
            var s = new Vector3[v.Count]; for (int i = 0; i < t.Count; i += 3) { var c = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]); s[t[i]] += c; s[t[i + 1]] += c; s[t[i + 2]] += c; }
            for (int i = 0; i < s.Length; i++) if (s[i].sqrMagnitude > 1e-14f) { var q = s[i].normalized; n[i] = q; }
        }

        static float Hash(int x, int y, int z, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177 + s * 69069); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xffff) / 32767.5f - 1; } }
        public static float Noise(Vector3 p, int s)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z); float a = p.x - x, b = p.y - y, c = p.z - z; a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b); c = c * c * (3 - 2 * c); float r = 0;
            for (int i = 0; i < 8; i++) r += Hash(x + (i & 1), y + (i >> 1 & 1), z + (i >> 2), s) * ((i & 1) == 0 ? 1 - a : a) * ((i & 2) == 0 ? 1 - b : b) * ((i & 4) == 0 ? 1 - c : c); return r;
        }
    }
}
