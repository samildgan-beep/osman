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

    /// Under: alt kenar. Handle: kulp, kayış. Wrap: parmakların dolandığı ayak, kol, çıta. Lip: üstünde çıkıntı ya da aşağı bakan eğim. Edge: ince levhanın kenarı.
    public enum GripKind { Under, Handle, Wrap, Lip, Edge }

    /// Eşyada elin gerçekten kavrayabildiği bir yer (eşyanın kendi çerçevesinde).
    public struct GripSpot { public HandHold H; public GripKind Kind; }

    /// Omuzda duruş: At eşya merkezinin ayağa göre yeri (adam +z'ye bakar), H tutan elin eşya çerçevesindeki yeri.
    public struct ShoulderHold { public int Pose, Side; public Vector3 At; public HandHold H; public float Cost; }

    /// Tutma yerlerinin adı ve iki elin birlikte yetişme hesabı.
    public static class GripRules
    {
        public static string Name(GripKind k) { switch (k) { case GripKind.Under: return L.T("Alt kenar", "Bottom edge"); case GripKind.Handle: return L.T("Tutamak", "Handle"); case GripKind.Wrap: return L.T("Kavrama yeri", "Grip"); case GripKind.Lip: return L.T("Çıkıntı altı", "Under the lip"); default: return L.T("Kenar", "Edge"); } }
        /// İki el (taşıyıcı çerçevesinde) aynı anda tutabilir mi? half: omuz yarı genişliği, arm: omuzdan avuca uzunluk, ext/rest: eşyanın yarı boyu ve taşıma yüksekliği.
        public static bool Pair(Vector3 left, Vector3 right, Vector3 ext, float ahead, float half, float arm)
        {
            float w = right.x - left.x; if (w < .16f || Mathf.Abs(left.y - right.y) > .3f || Mathf.Abs(left.z - right.z) > .34f) return false; float mid = Mathf.Clamp((left.x + right.x) / 2, -.2f, .2f);
            return Far(left, -half + mid, ext, ahead) < arm + .16f && Far(right, half + mid, ext, ahead) < arm + .16f;
        }
        /// Saksı gibi tek parçasından tutulan eşyada o parça adamın tam önünde durur; eşya merkezi bu kadar yana kayar (+ sağ).
        public static float Aside(ItemDef d, Quaternion hold) { return d.HasHub ? -(hold * d.Hub).x : 0; }
        /// Yapraklar adamın yüzüne gelmez, saksı baş aşağı çevrilmez; yan yatırıp öne ya da yana uzatmak olur.
        public static bool Allowed(ItemDef d, int pose) { if (!d.HasHub) return true; var up = GripTable.Pose(pose) * Vector3.up; return up.y > -.5f && up.z > -.5f; }
        /// Eşya merkezinin adamdan uzaklığı. Yukarıda gövdeye yaslanır; yere eğilirken (lift < 0) öne açılır.
        public static float Ahead(ItemDef d, int pose, float lift)
        {
            float far = .36f + CarryMath.Extents(GripTable.Pose(pose), d.Size).z; if (GripTable.Loaded == null) return far; float near = GripTable.Loaded.Near(d.Id, pose); return Mathf.Lerp(near, Mathf.Min(far, near + .1f), Mathf.Clamp01(-lift / .45f));
        }

        /// Omuz duruşları ustanın boyuna göre bulundu; başka boydaki adamda aradaki fark eklenir.
        public const float UstaShoulder = 1.4f;
        /// Eşyanın elden omuza yolu (k: 0 elde, 1 omuzda): önce yana açılır, sonra başın yanından yükselip omuza oturur.
        public static void Way(ShoulderHold s, Vector3 from, Quaternion hold, Vector3 size, float k, out Vector3 at, out Quaternion rot)
        {
            float t = Mathf.SmoothStep(0, 1, k), m = s.Side * 2 - 1; rot = Quaternion.Slerp(hold, GripTable.Pose(s.Pose), Mathf.SmoothStep(0, 1, Mathf.Clamp01((k - .15f) / .4f))); var ext = CarryMath.Extents(rot, size); var mid = new Vector3(m * (.62f + ext.x * 1.3f), Mathf.Max(from.y, s.At.y) + .1f, from.z * .75f); var over = s.At + new Vector3(m * .3f, .4f, 0);
            float u = 1 - t; at = from * (u * u * u) + mid * (3 * u * u * t) + over * (3 * u * t * t) + s.At * (t * t * t);
        }
        /// Omuza alınabilen eşya: tek kişinin kaldırdığı kutu gibi ya da sandalye gibi hafif eşyalar.
        public static bool Shoulder(ItemDef d) { return GripTable.Loaded != null && GripTable.Loaded.Shoulders(d.Id).Count > 0; }
        /// Elin tuttuğu yere en yakın omuz duruşu. at: elin eşya çerçevesindeki yeri, hold: eşyanın şimdiki dönüşü.
        public static ShoulderHold Pick(ItemDef d, int side, Vector3 at, Quaternion hold)
        {
            ShoulderHold best = default(ShoulderHold); float b = 1e9f; foreach (var s in GripTable.Loaded.Shoulders(d.Id)) { float c = s.Cost + (s.H.Pos - at).magnitude * 1.4f + Quaternion.Angle(hold, GripTable.Pose(s.Pose)) / 500 + (s.Side == side ? 0 : 50); if (c < b) { b = c; best = s; } } return best;
        }

        /// İlk el side tarafında i. yeri tuttuğunda öbür elin yetişebildiği yerler, eşlemesi en iyiden kötüye.
        public static List<int> Seconds(ItemDef d, int pose, int side, int i)
        {
            float near = Ahead(d, pose, 0); var q = GripTable.Pose(pose); var ext = CarryMath.Extents(q, d.Size); var mine = GripTable.Loaded.Spots(d.Id, pose, side); var other = GripTable.Loaded.Spots(d.Id, pose, 1 - side); var aside = new Vector3(Aside(d, q), 0, 0); var a = q * mine[i].H.Pos + aside; var r = new List<int>(); var cost = new float[other.Length];
            for (int j = 0; j < other.Length; j++) { var b = q * other[j].H.Pos + aside; cost[j] = Mathf.Abs(a.y - b.y) * 2.5f + Mathf.Abs(a.z - b.z) * 2 + Mathf.Abs(a.x + b.x) + (mine[i].Kind == other[j].Kind ? 0 : .4f); if (i == 0 && j == 0 || (side == 0 ? Pair(a, b, ext, near, .18f, .5f) : Pair(b, a, ext, near, .18f, .5f))) r.Add(j); }
            if (r.Count == 0) { int best = 0; for (int j = 1; j < cost.Length; j++) if (cost[j] < cost[best]) best = j; r.Add(best); } r.Sort((x, y) => cost[x].CompareTo(cost[y])); return r;
        }
        static float Far(Vector3 h, float x, Vector3 ext, float ahead) { float y = Mathf.Min(0, h.y + LiftMath.Rest(ext) - 1.4f + .3f); if (h.y + LiftMath.Rest(ext) > 1.4f) y = h.y + LiftMath.Rest(ext) - 1.4f; return new Vector3(h.x - x, y, h.z + ahead - .04f).magnitude; }
    }

    /// Bir eşyanın, taşıyıcıya göre belli bir duruşunda iki elin tutacağı yer. Taşıyıcı çerçevesi: +z ileri, merkez eşyanın ortası.
    public sealed class GripFinder
    {
        /// Hiç yer bulunmazsa kolun yoluna bakmadan aranır.
        public bool Loose; public float Max = .62f;
        struct Cand { public HandHold H; public GripKind Kind; public float Cost; }
        readonly GripMesh m; readonly Vector3 ext; readonly float rest; readonly List<KeyValuePair<float, Vector3>> hits = new List<KeyValuePair<float, Vector3>>(); readonly Vector3[] handles;
        /// Omuzun yeri (eşya merkezine göre) ve kolun rahat boyu
        readonly Vector3[] shoulder = new Vector3[2]; const float Arm = .52f;
        /// Eşya merkezinin adama en yakın durabildiği uzaklık: gövdeye, göbeğe ve adım atan dize değmeden
        public readonly float Ahead;

        public GripFinder(GripMesh mesh, Vector3 ext, Vector3[] handles, float ahead = 0) { m = mesh; this.ext = ext; this.handles = handles; rest = LiftMath.Rest(ext); float near = .2f;
            for (float y = -ext.y + .015f; y < ext.y; y += .03f) { float w = y + rest, front = w < .84f ? .29f : w < 1.16f ? .23f : w < 1.5f ? .19f : w < 1.8f ? .245f : 0; if (front == 0) continue; for (float x = -.225f; x < .23f; x += .03f) { m.Hits(new Vector3(x, y, -ext.z - .1f), Vector3.forward, ext.z * 2 + .2f, hits); if (hits.Count > 0) near = Mathf.Max(near, front + ext.z + .1f - hits[0].Key); } } Ahead = ahead > 0 ? ahead : Mathf.Min(near, ext.z + .36f);
            for (int s = 0; s < 2; s++) shoulder[s] = new Vector3((s * 2 - 1) * .19f, 1.4f - rest, -Ahead + .02f); }

        bool Clear(Vector3 from, Vector3 dir, float len) { m.Hits(from, dir, len, hits); return hits.Count == 0; }
        /// Yüzey en az bir doğrultuda el genişliğinde sürüyor mu (kenar, ayak ya da düz yüz).
        int Patch(Vector3 p, Vector3 into, Vector3 u, Vector3 v)
        {
            int n = 0; foreach (var o in new[] { u, -1 * u, v, -1 * v }) { m.Hits(p + o * .03f - into * .04f, into, .07f, hits); if (hits.Count > 0) n++; } return n;
        }

        float Cost(int s, HandHold h)
        {
            float m0 = s * 2 - 1, y = h.Pos.y + rest; Vector3 wrist = h.Pos - h.Fingers.normalized * .09f - h.Palm * .03f, way = wrist - shoulder[s]; way.y = way.y < 0 ? Mathf.Min(0, way.y + .28f) : way.y; /* aşağıya çömelerek uzanır */ float d = way.magnitude; if (d > Max || h.Pos.x * m0 < .012f) return 99;
            if (h.Pos.x * m0 > .63f || y > 1.5f) return 99; return 16 * Mathf.Max(0, d - Arm) + Mathf.Max(0, Mathf.Abs(y - 1.02f) - .18f) * 1.6f + Mathf.Abs(y - 1.02f) * .15f + (y < .5f ? (.5f - y) * 5 : 0) + (y > 1.35f ? (y - 1.35f) * 5 : 0) + Mathf.Max(0, -h.Pos.z - .12f) * 1.1f /* ağırlık merkezine yakın tutuş */ + Mathf.Max(0, .13f - h.Pos.x * m0) * 2 + Mathf.Max(0, h.Pos.x * m0 - .5f) * 6;
        }

        /// Kolun yolu eşyanın içinden geçmemeli.
        bool Reach(int s, HandHold h) { var start = shoulder[s] + new Vector3(0, 0, -.05f); var line = h.Pos - h.Fingers * .09f - h.Palm * .03f - start; return Clear(start, line.normalized, line.magnitude - .03f); }

        void Add(List<Cand> to, int s, HandHold h, GripKind k, float extra) { h.Palm = h.Palm.normalized; h.Fingers = Vector3.ProjectOnPlane(h.Fingers, h.Palm).normalized; float c = Cost(s, h) + extra; if (true) foreach (var q in handles) if ((q - h.Pos).magnitude < .045f) { k = GripKind.Handle; c -= .9f; break; } if (c < 50) to.Add(new Cand { H = h, Kind = k, Cost = c }); }

        List<Cand> Look(int s)
        {
            var r = new List<Cand>(); float m0 = s * 2 - 1; Vector3 side = new Vector3(m0, 0, 0); var list = new List<KeyValuePair<float, Vector3>>();
            // Yandan: avuç yan yüzü, kenarı ya da ayağı kavrar
            for (float y = -ext.y + .04f; y < ext.y - .02f; y += .035f) for (float z = -ext.z + .02f; z < Mathf.Min(ext.z, -Ahead + .84f); z += .035f)
            {
                var from = new Vector3(m0 * (ext.x + .1f), y, z); m.Hits(from, -1 * side, ext.x + .1f, hits); if (hits.Count == 0) continue; var hit = hits[0]; if (hit.Value.x * m0 < .7f) continue; float thick = hits.Count > 1 ? hits[1].Key - hit.Key : .5f; var p = from - side * hit.Key;
                int patch = Patch(p, -1 * side, Vector3.up, Vector3.forward); if (patch < (Loose ? 1 : 2)) continue; float extra; var kind = Grasp(p, hit.Value, m0, thick, out extra); if (kind < 0) continue;
                Add(r, s, new HandHold { Pos = p, Palm = -1 * hit.Value, Fingers = new Vector3(0, -.15f, 1), Curl = kind == (int)GripKind.Wrap ? .8f : kind == (int)GripKind.Handle ? .85f : kind == (int)GripKind.Edge ? .5f : .3f }, (GripKind)kind, extra + (4 - patch) * .03f);
            }
            // Alttan: avuç yukarı bakar; tablanın, ünitenin ya da kolun alt kenarı
            for (int kind = 0; kind < 2; kind++)
                for (float x = .06f; x <= Mathf.Min(ext.x, .62f); x += .035f) for (float z = -ext.z + .02f; z < Mathf.Min(ext.z, -Ahead + .84f); z += .025f)
                {
                    var from = new Vector3(m0 * x, -ext.y - .2f, z); m.Hits(from, Vector3.up, ext.y * 2 + .2f, list); float last = 0;
                    for (int i = 0; i < list.Count && i < 12; i++)
                    {
                        float gap = list[i].Key - last; last = list[i].Key; if (list[i].Value.y > -.75f || gap < .1f) continue; var p = from + Vector3.up * list[i].Key; Vector3 into = kind == 0 ? Vector3.forward : -1 * side;
                        // Avucun .05-.08 gerisinde kenar olmalı, altı el için boş
                        bool open = true, edge = false; for (float b = .035f; b < .1f; b += .016f) { m.Hits(p - into * b - Vector3.up * .03f, Vector3.up, .05f, hits); if (hits.Count == 0) { edge = true; break; } }
                        if (!edge) continue; open = Clear(p - Vector3.up * .035f - into * .16f, into, .24f); if (!open || Patch(p, Vector3.up, side, Vector3.forward) < 3) continue;
                        Add(r, s, new HandHold { Pos = p, Palm = -1 * list[i].Value, Fingers = kind == 0 ? new Vector3(-m0 * .2f, 0, 1) : new Vector3(-m0, 0, .55f), Curl = .3f }, kind == 0 ? GripKind.Under : GripKind.Under, kind == 0 ? 0 : .05f);
                    }
                }
            foreach (var h in handles) if (h.z < -ext.z + .06f && h.x * m0 > 0) { int n = r.Count; Face(r, s, new Vector3(h.x, h.y, -ext.z), -.5f); if (r.Count > n) { var c = r[r.Count - 1]; c.Kind = GripKind.Handle; c.H.Curl = .85f; r[r.Count - 1] = c; } }
            r.Sort((a, b) => a.Cost.CompareTo(b.Cost)); every[s] = r; var ok = new List<Cand>(); for (int i = 0; i < r.Count && i < 700 && ok.Count < 160; i++) if (Loose || Reach(s, r[i].H)) ok.Add(r[i]); return ok;
        }
        readonly List<Cand>[] every = new List<Cand>[2];

        /// Yan yüzdeki nokta elle kavranabilir mi? Düz, çıkıntısız yüz tutulamaz (-1).
        int Grasp(Vector3 p, Vector3 n, float m0, float thick, out float extra)
        {
            extra = .2f; foreach (var q in handles) if ((q - p).magnitude < .045f) return (int)GripKind.Handle;
            // Üstünde dışarı taşan parça varsa el onun altına dayanır (tabla altı, ayak dibi, saksı ağzı)
            for (float up = .02f; up < .075f; up += .018f) { var from = new Vector3(p.x + m0 * .12f, p.y + up, p.z); m.Hits(from, new Vector3(-m0, 0, 0), .12f - .011f, hits); if (hits.Count > 0 && hits[0].Key > .04f) { extra = .1f; return (int)GripKind.Lip; } }
            if (n.y < -.28f) { extra = .15f; return (int)GripKind.Lip; }
            // İnce parça: parmaklar arkasına dolanabiliyor mu
            if (thick < .075f) { var back = p - new Vector3(m0 * (thick + .025f), 0, 0); foreach (var d in new[] { new Vector3(0, 0, -1), Vector3.up, -1 * Vector3.up }) if (Clear(back, d, d.y == 0 ? 2 : .16f)) { extra = .3f; return (int)GripKind.Wrap; } }
            // Ayna, televizyon gibi ince levha: parmaklar arka kenara geçer
            { var from = new Vector3(p.x - m0 * .035f, p.y, -ext.z - .1f); m.Hits(from, Vector3.forward, ext.z * 2 + .2f, hits); if (hits.Count > 1 && hits[hits.Count - 1].Key - hits[0].Key < .13f) { extra = .5f; return (int)GripKind.Edge; } }
            return -1;
        }

        /// Bu duruşta bir elin tutabileceği, birbirinden ayrı yerler (en iyiden kötüye).
        public List<GripSpot> Spots(int s, int max)
        {
            if (every[s] == null) Look(s); var r = new List<GripSpot>(); foreach (var c in every[s]) { if (r.Count >= max || c.Cost > 9) break; if (r.Exists(q => (q.H.Pos - c.H.Pos).magnitude < .1f) || !Loose && !Reach(s, c.H)) continue; r.Add(new GripSpot { H = c.H, Kind = c.Kind }); } return r;
        }

        void Face(List<Cand> r, int s, Vector3 at, float extra)
        {
            m.Hits(at + new Vector3(0, 0, -1) * .1f, Vector3.forward, .3f, hits); if (hits.Count == 0 || hits[0].Value.z > -.7f) return; Add(r, s, new HandHold { Pos = at + Vector3.forward * (hits[0].Key - .1f), Palm = -1 * hits[0].Value, Fingers = new Vector3(-(s * 2 - 1) * .3f, 1, 0), Curl = .85f }, GripKind.Handle, extra);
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
        readonly Dictionary<string, GripSpot[][]> all = new Dictionary<string, GripSpot[][]>();

        /// 24 dik duruş: ileri ekseni (6) × yukarı ekseni (4)
        public static Quaternion Pose(int i) { Vector3 f = Dir(i / 4), u = Dir((i / 4 / 2 * 2 + 2 + i % 4) % 6); return Quaternion.LookRotation(f, u); }
        static Vector3 Dir(int i) { float s = i % 2 == 0 ? 1 : -1; return i / 2 == 0 ? new Vector3(0, 0, s) : i / 2 == 1 ? new Vector3(0, s, 0) : new Vector3(s, 0, 0); }
        public static int Nearest(Quaternion hold) { int best = 0; float b = -1; for (int i = 0; i < Poses; i++) { var p = Pose(i); float d = Mathf.Abs(p.x * hold.x + p.y * hold.y + p.z * hold.z + p.w * hold.w); if (d > b + 1e-4f) { b = d; best = i; } } return best; }

        public void Set(string id, GripSpot[][] h) { all[id] = h; }
        /// Eşyanın kendi çerçevesinde elin yeri. pose: Nearest(taşıyıcıya göre dönüş). side: 0 sol, 1 sağ.
        public HandHold Get(string id, int pose, int side) { return all[id][pose * 2 + side][0].H; }
        /// Bu duruşta bir elin tutabileceği bütün yerler; ilki, öbür elin ilkiyle birlikte en iyi çifttir.
        public GripSpot[] Spots(string id, int pose, int side) { return all[id][pose * 2 + side]; }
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

        readonly Dictionary<string, float[]> near = new Dictionary<string, float[]>(); readonly Dictionary<string, List<ShoulderHold>> shoulders = new Dictionary<string, List<ShoulderHold>>();
        public float Near(string id, int pose) { return near[id][pose]; }
        public List<ShoulderHold> Shoulders(string id) { return shoulders[id]; }
        public void Set(string id, float[] n, List<ShoulderHold> s) { near[id] = n; shoulders[id] = s; }

        public void Write(BinaryWriter w) { w.Write(new[] { 'G', 'R', 'P', '3' }); w.Write(all.Count); foreach (var e in all) { w.Write(e.Key); foreach (float f in near[e.Key]) w.Write(f); var o = shoulders[e.Key]; w.Write((byte)o.Count); foreach (var k in o) { w.Write((byte)k.Pose); w.Write((byte)k.Side); V(w, k.At); V(w, k.H.Pos); V(w, k.H.Palm); V(w, k.H.Fingers); w.Write(k.H.Curl); w.Write(k.Cost); } foreach (var l in e.Value) { w.Write((byte)l.Length); foreach (var g in l) { var h = g.H; w.Write((byte)g.Kind); V(w, h.Pos); V(w, h.Palm); V(w, h.Fingers); w.Write(h.Curl); } } } }
        static void V(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        static Vector3 V(BinaryReader r) { float x = r.ReadSingle(), y = r.ReadSingle(); return new Vector3(x, y, r.ReadSingle()); }
        public static GripTable Load(byte[] file)
        {
            using (var r = new BinaryReader(new MemoryStream(file)))
            {
                if (new string(r.ReadChars(4)) != "GRP3") throw new InvalidDataException("Tutma dosyası değil"); var t = new GripTable(); int n = r.ReadInt32(); for (int i = 0; i < n; i++) { string id = r.ReadString(); var f = new float[Poses]; for (int k = 0; k < Poses; k++) f[k] = r.ReadSingle(); var o = new List<ShoulderHold>(); for (int k = r.ReadByte(); k > 0; k--) { var b = new ShoulderHold { Pose = r.ReadByte(), Side = r.ReadByte() }; b.At = V(r); b.H.Pos = V(r); b.H.Palm = V(r); b.H.Fingers = V(r); b.H.Curl = r.ReadSingle(); b.Cost = r.ReadSingle(); o.Add(b); } t.Set(id, f, o); var h = new GripSpot[Poses * 2][]; for (int k = 0; k < h.Length; k++) { h[k] = new GripSpot[r.ReadByte()]; for (int j = 0; j < h[k].Length; j++) { var g = new GripSpot { Kind = (GripKind)r.ReadByte() }; g.H.Pos = V(r); g.H.Palm = V(r); g.H.Fingers = V(r); g.H.Curl = r.ReadSingle(); h[k][j] = g; } } t.all[id] = h; } return t;
            }
        }
    }
}
