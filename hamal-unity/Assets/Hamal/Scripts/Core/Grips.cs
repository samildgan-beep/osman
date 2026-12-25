using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Hamal.Core
{
    /// Işın atılabilen eşya ağı: tutma yerleri eşyanın gerçek yüzeyinde aranır.
    public sealed class GripMesh
    {
        readonly List<Vector3> a = new List<Vector3>(), e1 = new List<Vector3>(), e2 = new List<Vector3>();
        public int Count { get { return a.Count; } }
        public void Add(IList<Vector3> v, IList<int> t, Quaternion q) { for (int i = 0; i < t.Count; i += 3) { Vector3 p = q * v[t[i]], b = q * v[t[i + 1]], c = q * v[t[i + 2]]; if (Vector3.Cross(b - p, c - p).sqrMagnitude < 1e-14f) continue; a.Add(p); e1.Add(b - p); e2.Add(c - p); } }

        // Eksene paralel ışınlar için izdüşüm ızgarası: ışın yalnızca kendi gözündeki üçgenlere bakar
        readonly Dictionary<int, List<int>>[] grid = new Dictionary<int, List<int>>[3]; const float Size = .04f;
        static int U(int ax, Vector3 p) { return Mathf.FloorToInt((ax == 0 ? p.y : p.x) / Size); }
        static int W(int ax, Vector3 p) { return Mathf.FloorToInt((ax == 2 ? p.y : p.z) / Size); }
        static int Key(int ax, Vector3 p, int u, int w) { return (U(ax, p) + u + 500) * 1000 + W(ax, p) + w + 500; }
        Dictionary<int, List<int>> Cells(int ax)
        {
            if (grid[ax] != null) return grid[ax]; var g = new Dictionary<int, List<int>>();
            for (int i = 0; i < a.Count; i++)
            {
                Vector3 p = a[i], q = p + e1[i], r = p + e2[i], lo = new Vector3(Mathf.Min(p.x, Mathf.Min(q.x, r.x)), Mathf.Min(p.y, Mathf.Min(q.y, r.y)), Mathf.Min(p.z, Mathf.Min(q.z, r.z))), hi = new Vector3(Mathf.Max(p.x, Mathf.Max(q.x, r.x)), Mathf.Max(p.y, Mathf.Max(q.y, r.y)), Mathf.Max(p.z, Mathf.Max(q.z, r.z)));
                for (int u = U(ax, hi) - U(ax, lo); u >= 0; u--) for (int w = W(ax, hi) - W(ax, lo); w >= 0; w--) { int k = Key(ax, lo, u, w); List<int> l; if (!g.TryGetValue(k, out l)) g[k] = l = new List<int>(); l.Add(i); }
            }
            return grid[ax] = g;
        }

        /// from noktasından dir yönündeki bütün kesişimler (uzaklık, ışına dönük yüzey yönü), yakından uzağa.
        public void Hits(Vector3 from, Vector3 dir, float max, List<KeyValuePair<float, Vector3>> to)
        {
            to.Clear(); int ax = dir.x * dir.x > .9999f ? 0 : dir.y * dir.y > .9999f ? 1 : dir.z * dir.z > .9999f ? 2 : -1; List<int> cell = null; if (ax >= 0 && (Cells(ax).TryGetValue(Key(ax, from, 0, 0), out cell) == false)) return;
            for (int j = 0, n0 = cell == null ? a.Count : cell.Count; j < n0; j++)
            {
                int i = cell == null ? j : cell[j];
                Vector3 u = e1[i], w = e2[i], h = Vector3.Cross(dir, w); float d = Vector3.Dot(u, h); if (d > -1e-9f && d < 1e-9f) continue; float f = 1 / d; var s = from - a[i]; float b = f * Vector3.Dot(s, h); if (b < 0 || b > 1) continue;
                var q = Vector3.Cross(s, u); float c = f * Vector3.Dot(dir, q); if (c < 0 || b + c > 1) continue; float t = f * Vector3.Dot(w, q); if (t < 0 || t > max) continue; var n = Vector3.Cross(u, w).normalized; to.Add(new KeyValuePair<float, Vector3>(t, Vector3.Dot(n, dir) > 0 ? -n : n));
            }
            to.Sort((x, y) => x.Key.CompareTo(y.Key));
        }
    }

    public enum GripKind { Side, Under, UnderSide, Handle, Face }

    /// Bir eşyanın, taşıyıcıya göre belli bir duruşunda iki elin tutacağı yer. Taşıyıcı çerçevesi: +z ileri, merkez eşyanın ortası.
    public sealed class GripFinder
    {
        /// Hiç yer bulunmazsa kolun yoluna bakmadan aranır.
        public bool Loose; public float Max = .62f;
        struct Cand { public HandHold H; public GripKind Kind; public float Cost; }
        readonly GripMesh m; readonly Vector3 ext; readonly float rest; readonly List<KeyValuePair<float, Vector3>> hits = new List<KeyValuePair<float, Vector3>>(); readonly Vector3[] handles;
        /// Omuzun yeri (eşya merkezine göre) ve kolun rahat boyu
        readonly Vector3[] shoulder = new Vector3[2]; const float Arm = .52f;

        public GripFinder(GripMesh mesh, Vector3 ext, Vector3[] handles) { m = mesh; this.ext = ext; this.handles = handles; rest = LiftMath.Rest(ext); for (int s = 0; s < 2; s++) shoulder[s] = new Vector3((s * 2 - 1) * .19f, 1.4f - rest, -ext.z - .34f); }

        bool Clear(Vector3 from, Vector3 dir, float len) { m.Hits(from, dir, len, hits); return hits.Count == 0; }
        /// Yüzey en az bir doğrultuda el genişliğinde sürüyor mu (kenar, ayak ya da düz yüz).
        int Patch(Vector3 p, Vector3 into, Vector3 u, Vector3 v)
        {
            int n = 0; foreach (var o in new[] { u, -1 * u, v, -1 * v }) { m.Hits(p + o * .03f - into * .04f, into, .07f, hits); if (hits.Count > 0) n++; } return n;
        }

        float Cost(int s, HandHold h)
        {
            float m0 = s * 2 - 1, y = h.Pos.y + rest; Vector3 wrist = h.Pos - h.Fingers.normalized * .09f - h.Palm * .03f, way = wrist - shoulder[s]; way.y = way.y < 0 ? Mathf.Min(0, way.y + .28f) : way.y; /* aşağıya çömelerek uzanır */ float d = way.magnitude; if (d > Max || h.Pos.x * m0 < .012f) return 99;
            if (h.Pos.x * m0 > .63f || y > 1.5f) return 99; return 16 * Mathf.Max(0, d - Arm) + Mathf.Max(0, Mathf.Abs(y - 1.02f) - .18f) * 1.6f + Mathf.Abs(y - 1.02f) * .15f + (y < .5f ? (.5f - y) * 5 : 0) + (y > 1.35f ? (y - 1.35f) * 5 : 0) + Mathf.Max(0, .13f - h.Pos.x * m0) * 2 + Mathf.Max(0, h.Pos.x * m0 - .5f) * 6;
        }

        /// Kolun yolu eşyanın içinden geçmemeli.
        bool Reach(int s, HandHold h) { var start = shoulder[s] + new Vector3(0, 0, -.05f); var line = h.Pos - h.Fingers * .09f - h.Palm * .03f - start; return Clear(start, line.normalized, line.magnitude - .03f); }

        void Add(List<Cand> to, int s, HandHold h, GripKind k, float extra) { h.Palm = h.Palm.normalized; h.Fingers = Vector3.ProjectOnPlane(h.Fingers, h.Palm).normalized; float c = Cost(s, h) + extra; if (k != GripKind.Face) foreach (var q in handles) if ((q - h.Pos).magnitude < .045f) { k = GripKind.Handle; c -= .9f; break; } if (c < 50) to.Add(new Cand { H = h, Kind = k, Cost = c }); }

        List<Cand> Look(int s)
        {
            var r = new List<Cand>(); float m0 = s * 2 - 1; Vector3 side = new Vector3(m0, 0, 0); var list = new List<KeyValuePair<float, Vector3>>();
            // Yandan: avuç yan yüzü, kenarı ya da ayağı kavrar
            for (float y = -ext.y + .04f; y < ext.y - .02f; y += .035f) for (float z = -ext.z + .02f; z < Mathf.Min(ext.z, -ext.z + .46f); z += .035f)
            {
                var from = new Vector3(m0 * (ext.x + .1f), y, z); m.Hits(from, -1 * side, ext.x + .1f, hits); if (hits.Count == 0) continue; var hit = hits[0]; if (hit.Value.x * m0 < .7f) continue; float thick = hits.Count > 1 ? hits[1].Key - hit.Key : .5f; var p = from - side * hit.Key;
                int patch = Patch(p, -1 * side, Vector3.up, Vector3.forward); if (patch < (Loose ? 1 : 2)) continue; Add(r, s, new HandHold { Pos = p, Palm = -1 * hit.Value, Fingers = new Vector3(0, -.15f, 1), Curl = patch < 4 && thick < .09f ? .8f : .16f }, GripKind.Side, .3f + (4 - patch) * .04f);
            }
            // Alttan: avuç yukarı bakar; tablanın, ünitenin ya da kolun alt kenarı
            for (int kind = 0; kind < 2; kind++)
                for (float x = .06f; x <= Mathf.Min(ext.x, .62f); x += .035f) for (float z = -ext.z + .02f; z < Mathf.Min(ext.z, -ext.z + .46f); z += .025f)
                {
                    var from = new Vector3(m0 * x, -ext.y - .2f, z); m.Hits(from, Vector3.up, ext.y * 2 + .2f, list); float last = 0;
                    for (int i = 0; i < list.Count && i < 12; i++)
                    {
                        float gap = list[i].Key - last; last = list[i].Key; if (list[i].Value.y > -.75f || gap < .1f) continue; var p = from + Vector3.up * list[i].Key; Vector3 into = kind == 0 ? Vector3.forward : -1 * side;
                        // Avucun .05-.08 gerisinde kenar olmalı, altı el için boş
                        bool open = true, edge = false; for (float b = .035f; b < .1f; b += .016f) { m.Hits(p - into * b - Vector3.up * .03f, Vector3.up, .05f, hits); if (hits.Count == 0) { edge = true; break; } }
                        if (!edge) continue; open = Clear(p - Vector3.up * .035f - into * .16f, into, .24f); if (!open || Patch(p, Vector3.up, side, Vector3.forward) < 3) continue;
                        Add(r, s, new HandHold { Pos = p, Palm = -1 * list[i].Value, Fingers = kind == 0 ? new Vector3(-m0 * .2f, 0, 1) : new Vector3(-m0, 0, .55f), Curl = .3f }, kind == 0 ? GripKind.Under : GripKind.UnderSide, kind == 0 ? 0 : .05f);
                    }
                }
            // Ön yüz: yalnızca kayış gibi bir tutamak varsa ya da başka yer yoksa
            for (float x = .14f; x <= Mathf.Min(ext.x - .03f, .5f); x += .04f) for (float y = -ext.y + .05f; y < ext.y - .03f; y += .04f) { Face(r, s, new Vector3(m0 * x, y, -ext.z), 5); }
            foreach (var h in handles) if (h.z < -ext.z + .06f && h.x * m0 > 0) { int n = r.Count; Face(r, s, new Vector3(h.x, h.y, -ext.z), -.5f); if (r.Count > n) { var c = r[r.Count - 1]; c.Kind = GripKind.Handle; c.H.Curl = .85f; r[r.Count - 1] = c; } }
            r.Sort((a, b) => a.Cost.CompareTo(b.Cost)); var ok = new List<Cand>(); for (int i = 0; i < r.Count && i < 700 && ok.Count < 160; i++) if (Loose || Reach(s, r[i].H)) ok.Add(r[i]); return ok;
        }
        void Face(List<Cand> r, int s, Vector3 at, float extra)
        {
            m.Hits(at + new Vector3(0, 0, -1) * .1f, Vector3.forward, .3f, hits); if (hits.Count == 0 || hits[0].Value.z > -.7f) return; Add(r, s, new HandHold { Pos = at + Vector3.forward * (hits[0].Key - .1f), Palm = -1 * hits[0].Value, Fingers = new Vector3(-(s * 2 - 1) * .3f, 1, 0), Curl = .12f }, GripKind.Face, extra);
        }

        /// En iyi çift: iki el benzer yükseklikte ve karşılıklı durur.
        public bool Find(HandHold[] to, GripKind[] kind, out float cost)
        {
            var l = Look(0); var r = Look(1); cost = 99; const int top = 500; for (int i = 0; i < l.Count && i < top; i++) { if (l[i].Cost >= cost) break; for (int k = 0; k < r.Count && k < top; k++)
            {
                float c = l[i].Cost + r[k].Cost; if (c >= cost) break; var d = l[i].H.Pos - r[k].H.Pos; float w = -d.x; c += Mathf.Abs(d.y) * 2.5f + Mathf.Abs(d.z) * 2 + Mathf.Abs(l[i].H.Pos.x + r[k].H.Pos.x) * 1.2f + (l[i].Kind == r[k].Kind ? 0 : 1.6f) + Mathf.Max(0, .2f - w) * 2; if (c < cost) { cost = c; to[0] = l[i].H; to[1] = r[k].H; kind[0] = l[i].Kind; kind[1] = r[k].Kind; }
            } }
            return cost < 99;
        }
    }

    /// Önceden aranmış tutma yerleri: her eşya × 24 duruş × iki el (Tools~/CoreTests: dotnet run -- grips).
    public sealed class GripTable
    {
        public const int Poses = 24; public static GripTable Loaded;
        readonly Dictionary<string, HandHold[]> all = new Dictionary<string, HandHold[]>();

        /// 24 dik duruş: ileri ekseni (6) × yukarı ekseni (4)
        public static Quaternion Pose(int i) { Vector3 f = Dir(i / 4), u = Dir((i / 4 / 2 * 2 + 2 + i % 4) % 6); return Quaternion.LookRotation(f, u); }
        static Vector3 Dir(int i) { float s = i % 2 == 0 ? 1 : -1; return i / 2 == 0 ? new Vector3(0, 0, s) : i / 2 == 1 ? new Vector3(0, s, 0) : new Vector3(s, 0, 0); }
        public static int Nearest(Quaternion hold) { int best = 0; float b = -1; for (int i = 0; i < Poses; i++) { var p = Pose(i); float d = Mathf.Abs(p.x * hold.x + p.y * hold.y + p.z * hold.z + p.w * hold.w); if (d > b + 1e-4f) { b = d; best = i; } } return best; }

        public void Set(string id, HandHold[] h) { all[id] = h; }
        /// Eşyanın kendi çerçevesinde elin yeri. pose: Nearest(taşıyıcıya göre dönüş). side: 0 sol, 1 sağ.
        public HandHold Get(string id, int pose, int side) { return all[id][pose * 2 + side]; }
        /// Loaded varsa ondan, yoksa kaba kutu tutuşundan.
        public static HandHold Hold(ItemDef d, int pose, int side)
        {
             if (Loaded != null && Loaded.all.ContainsKey(d.Id)) return Loaded.Get(d.Id, pose, side); var q = Pose(pose); return CarryMath.Hold(CarryMath.Extents(q, d.Size), side * 2 - 1).Turn(Quaternion.Inverse(q), Vector3.zero);
        }

        /// Eşya yere yaklaşınca altta kalan el dışarı kayar; parmaklar eşya ile yer arasında ezilmez.
        public static HandHold AboveFloor(HandHold h, float floor)
        {
            float t = Mathf.Clamp01((floor + .11f - h.Pos.y) / .1f); if (t <= 0 || h.Palm.y < .3f) return h; var f = h.Fingers; f.y = 0; f = f.normalized; h.Pos += f * (-.055f * t) + Vector3.up * (.06f * t); h.Palm = Vector3.Lerp(h.Palm, (f + Vector3.up * .45f).normalized, t).normalized; h.Fingers = Vector3.Lerp(h.Fingers, (f * .5f - Vector3.up * .75f).normalized, t).normalized; return h;
        }

        public void Write(BinaryWriter w) { w.Write(new[] { 'G', 'R', 'P', '1' }); w.Write(all.Count); foreach (var e in all) { w.Write(e.Key); foreach (var h in e.Value) { V(w, h.Pos); V(w, h.Palm); V(w, h.Fingers); w.Write(h.Curl); } } }
        static void V(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        static Vector3 V(BinaryReader r) { float x = r.ReadSingle(), y = r.ReadSingle(); return new Vector3(x, y, r.ReadSingle()); }
        public static GripTable Load(byte[] file)
        {
            using (var r = new BinaryReader(new MemoryStream(file)))
            {
                if (new string(r.ReadChars(4)) != "GRP1") throw new InvalidDataException("Tutma dosyası değil"); var t = new GripTable(); int n = r.ReadInt32(); for (int i = 0; i < n; i++) { string id = r.ReadString(); var h = new HandHold[Poses * 2]; for (int k = 0; k < h.Length; k++) { h[k].Pos = V(r); h[k].Palm = V(r); h[k].Fingers = V(r); h[k].Curl = r.ReadSingle(); } t.all[id] = h; } return t;
            }
        }
    }
}
