using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    /// Evi dayalı döşeli yapar. Yeşil yerlerin önü, kapı önleri ve ev sahibinin yolu boş kalır; her parçadan sonra hamalın bütün yeşil yerlere eşyayla ulaşabildiği denetlenir.
    public sealed class Furnisher
    {
        /// Walk: elinde eşyayla geçen adamın yarı eni. Full: her odası dolu ev; Enough: döşeli sayılacak en az puan.
        public const float Cell = .1f, Walk = .4f; float walk = Walk; public const int Full = 9, Enough = 6;
        struct Zone { public float X0, Z0, X1, Z1; public Zone(float a, float b, float c, float d) { X0 = Mathf.Min(a, c); Z0 = Mathf.Min(b, d); X1 = Mathf.Max(a, c); Z1 = Mathf.Max(b, d); } }
        readonly BuildingPlan p; readonly Rng rng; readonly HashSet<string> coming = new HashSet<string>(); readonly int w, h; readonly float[] near; readonly bool[] seen; readonly List<Zone> keep = new List<Zone>(); readonly List<Vector3> must = new List<Vector3>(); readonly int[] stack; readonly List<DecorSpec> corner;
        /// Oda başına (salon, yatak odası, mutfak, banyo) yerleşen büyük parça
        public readonly int[] Count = new int[4]; public int Score { get { int s = 0; for (int i = 0; i < 4; i++) s += Mathf.Min(Count[i], i == 3 ? 2 : 3); return s; } }

        public Furnisher(BuildingPlan plan, IList<ItemDef> items, Rng r)
        {
            p = plan; rng = r; foreach (var d in items) coming.Add(d.Id); w = Mathf.RoundToInt(p.AW / Cell); h = Mathf.RoundToInt(p.D / Cell); near = new float[w * h]; seen = new bool[w * h]; stack = new int[w * h]; for (int i = 0; i < near.Length; i++) { var c = At(i); near[i] = Mathf.Min(c.x - p.Ax0, p.Ax1 - c.x); }
            float y = p.FloorY; foreach (var b in p.Boxes) if (b.Kind == Solid.World && b.Pitch == 0 && b.C.y - b.S.y / 2 < y + 1.75f && b.C.y + b.S.y / 2 > y + .06f && b.C.x + b.S.x / 2 > p.Ax0 - .5f) Mark(near, b.C.x, b.C.z, b.S.x / 2, b.S.z / 2);
            // Boş evin köşe süsleri kalkar, büyük eşya yerleştikten sonra yer kalırsa geri konur
            corner = p.Decor.FindAll(d => d.Solid && d.Pos.x > p.Ax0 && Mathf.Abs(d.Pos.y - y) < .5f && d.Pos.z > 0); foreach (var d in corner) p.Decor.Remove(d);
        }
        Vector3 At(int i) { return new Vector3(p.Ax0 + (i % w + .5f) * Cell, p.FloorY, (i / w + .5f) * Cell); }
        int Index(float x, float z) { return Mathf.Clamp(Mathf.FloorToInt(z / Cell), 0, h - 1) * w + Mathf.Clamp(Mathf.FloorToInt((x - p.Ax0) / Cell), 0, w - 1); }
        void Mark(float[] f, float x, float z, float hx, float hz) { for (int i = 0; i < f.Length; i++) { var c = At(i); float dx = Mathf.Max(0, Mathf.Abs(c.x - x) - hx), dz = Mathf.Max(0, Mathf.Abs(c.z - z) - hz); if (dx < 1 && dz < 1) f[i] = Mathf.Min(f[i], Mathf.Sqrt(dx * dx + dz * dz)); } }

        /// Daire kapısından Walk genişliğinde bir adamın yürüyebildiği hücreler.
        void Flood(float[] f, float half)
        {
            System.Array.Clear(seen, 0, seen.Length); int n = 0, s = Index(p.Ax0 + p.AW * .25f, p.CorrZ); seen[s] = true; stack[n++] = s;
            while (n > 0) { int i = stack[--n], x = i % w, z = i / w; for (int k = 0; k < 4; k++) { int a = x + (k == 0 ? 1 : k == 1 ? -1 : 0), b = z + (k == 2 ? 1 : k == 3 ? -1 : 0); if (a < 0 || b < 0 || a >= w || b >= h) continue; int j = b * w + a; if (seen[j] || f[j] < half) continue; seen[j] = true; stack[n++] = j; } }
        }
        bool Seen(float x, float z, float r) { for (float a = -r; a <= r; a += Cell) for (float b = -r; b <= r; b += Cell) if (a * a + b * b <= r * r + .001f && x + a > p.Ax0 && x + a < p.Ax1 && z + b > 0 && z + b < p.D && seen[Index(x + a, z + b)]) return true; return false; }
        /// Duvar dibindeki eşyanın önüne yürünebiliyor mu (ek görevler için)
        public bool Reach(float x, float z, float hx, float hz, float yaw) { float a = yaw * Mathf.Deg2Rad, fx = Mathf.Sin(a), fz = Mathf.Cos(a); return Seen(x + fx * (hx + .5f), z + fz * (hz + .5f), .2f); }

        void Line(Vector3 a, Vector3 b, float r) { int n = Mathf.Max(1, Mathf.FloorToInt((b - a).magnitude / .15f) + 1); for (int i = 0; i <= n; i++) { var v = Vector3.Lerp(a, b, i / (float)n); keep.Add(new Zone(v.x - r, v.z - r, v.x + r, v.z + r)); } }
        static float Gap(Zone q, float x, float z, float hx, float hz) { return Mathf.Max(Mathf.Max(q.X0 - x - hx, x - hx - q.X1), Mathf.Max(q.Z0 - z - hz, z - hz - q.Z1)); }

        /// Bir oda: içi (x0,z0)-(x1,z1), kapının ortası ve hangi duvarda olduğu
        sealed class Area { public int Id; public float X0, Z0, X1, Z1, Door; public bool Front; public float Cx { get { return (X0 + X1) / 2; } } public float Cz { get { return (Z0 + Z1) / 2; } } }
        sealed class Put { public float X, Z, Hx, Hz, Yaw, Cost; public Vector3 Fwd { get { return new Vector3(Mathf.Sin(Yaw * Mathf.Deg2Rad), 0, Mathf.Cos(Yaw * Mathf.Deg2Rad)); } } public Vector3 Side { get { var f = Fwd; return new Vector3(f.z, 0, -f.x); } } public Vector3 C { get { return new Vector3(X, 0, Z); } } }

        public void Run()
        {
            p.Home = this; float lx = p.Ax0 + p.AW * .25f, rx = p.Ax0 + p.AW * .75f, f1 = p.FrontDepth, b0 = p.BackZ, m = p.MidX;
            var living = new Area { Id = 0, X0 = m + .05f, X1 = p.Ax1, Z0 = 0, Z1 = f1, Door = rx, Front = true }; var bed = new Area { Id = 1, X0 = p.Ax0, X1 = m - .05f, Z0 = 0, Z1 = f1, Door = lx, Front = true };
            var kitchen = new Area { Id = 2, X0 = p.Ax0, X1 = m - .67f, Z0 = b0, Z1 = p.D, Door = lx }; var bath = new Area { Id = 3, X0 = m + .05f, X1 = p.Ax1, Z0 = b0, Z1 = p.D, Door = rx };
            foreach (var a in new[] { living, bed, kitchen, bath }) { float s = a.Front ? -1 : 1, e = a.Front ? a.Z1 : a.Z0; keep.Add(new Zone(a.Door - .56f, e, a.Door + .56f, e + s * .95f)); must.Add(new Vector3(a.Door, 0, e + s * .6f)); }
            // Yeşil yerler: önünde eşyayı indirecek kadar boşluk; oda kapısından oraya açık yol
            foreach (var s in p.Spots)
            {
                var d = ItemCatalog.Get(s.Item).Size; float dir = s.Pos.z < p.CorrZ ? 1 : -1, back = s.Pos.z - dir * d.z / 2, reach = d.z + (Mathf.Max(d.x, d.y) > 1.15f ? 1.05f : .8f); keep.Add(new Zone(s.Pos.x - d.x / 2 - .12f, back, s.Pos.x + d.x / 2 + .12f, back + dir * reach));
                float door = s.Room == Room.Living || s.Room == Room.Bath ? rx : lx; var front = new Vector3(s.Pos.x, 0, s.Pos.z + dir * (d.z / 2 + .5f)); Line(new Vector3(door, 0, dir > 0 ? f1 - .6f : b0 + .6f), front, .36f); must.Add(front);
            }
            for (int i = 0; i < 3; i++) { var r = HostPath.Route(p, i, (i + 1) % 3); Line(r[0], r[1], .3f); must.Add(r[0]); }
            keep.Add(new Zone(p.Ax1 - 1.15f, b0 + .45f, p.Ax1, b0 + 1.55f)); // lavabonun önü
            // Dar kapılı binada ölçü, boş evde her yere varılabilen en geniş yoldur
            for (Flood(near, walk); !All() && walk > .24f; Flood(near, walk)) walk -= .03f;
            Living(living); Bedroom(bed); Kitchen(kitchen); Bath(bath); foreach (var d in corner) { var q = new Put { X = d.Pos.x, Z = d.Pos.z, Hx = d.X, Hz = d.Z }; if (Fits(q, 1.2f, false) && Open(q)) { p.Decor.Add(d); Mark(near, q.X, q.Z, q.Hx, q.Hz); } }
            Hall(); Flood(near, walk);
        }

        void Living(Area a)
        {
            var seat = Wall(a, "sofa", (q) => (Side(q) ? 0 : 2) + Mathf.Abs(q.Z - a.Cz) * .3f + (q.Yaw < 0 ? 0 : .5f)); if (seat == null) seat = Wall(a, "lounge", q => Side(q) ? 0 : 1);
            if (seat != null) { var t = seat.C + seat.Fwd * (Depth(seat) + .32f + .3f); var c = Free(a, "coffee", t.x, t.z, seat.Yaw, 0) ?? Free(a, "coffee", t.x, t.z, seat.Yaw, .3f); if (c != null) Top("h_tea", c, 0, 0, 0); }
            // Televizyon koltuğun karşısına, yoksa boş bir duvara
            if (!coming.Contains("tv")) { var tv = Wall(a, "console", q => seat == null ? 0 : -Vector3.Dot(q.Fwd, seat.Fwd) * -2 + Vector3.Cross(q.C - seat.C, seat.Fwd).magnitude); if (tv == null) tv = Wall(a, "h_dresser", q => seat == null ? 0 : Vector3.Dot(q.Fwd, seat.Fwd) * 2 + Vector3.Cross(q.C - seat.C, seat.Fwd).magnitude, 0, true); if (tv != null) { ClearWall(tv, 1.4f); Top("tv", tv, 0, 0, 0); } }
            Wall(a, "armchair", q => (seat == null ? 0 : (q.C - seat.C).magnitude) + Mathf.Abs(q.X - a.Door) * -.2f); Wall(a, "shelf", q => Corner(a, q)); var l = Wall(a, "h_lamp", q => (seat == null ? 0 : (q.C - seat.C).magnitude) + Corner(a, q)); if (l != null) Glow(l, 1.3f);
            Wall(a, "pouf", q => seat == null ? 0 : (q.C - seat.C).magnitude); Hang(a, "h_photos", 1.4f); Hang(a, "h_wallshelf", 1.5f);
        }

        void Bedroom(Area a)
        {
            var b = Wall(a, "h_bed", q => (Side(q) ? 0 : .6f) + Corner(a, q) * .1f); if (b == null) b = Wall(a, "lounge", q => Corner(a, q));
            if (b != null && b.Hx + b.Hz > 1.5f) for (int s = -1; s <= 1; s += 2) { var c = b.C - b.Fwd * (Depth(b) - .225f) + b.Side * (s * (Width(b) + .06f + .275f)); var n = Free(a, "nightstand", c.x, c.z, b.Yaw, 0); if (n != null) { Top("h_nightlamp", n, 0, 0, 0); if (s < 0) Glow(n, 1); } }
            if (Wall(a, "wardrobe", q => Corner(a, q)) == null) Wall(a, "h_closet", q => Corner(a, q)); Wall(a, "h_dresser", q => Corner(a, q) * .3f); Wall(a, "mirror", q => Corner(a, q)); Hang(a, "h_photos", 1.4f); Hang(a, "h_wallshelf", 1.45f);
        }

        void Kitchen(Area a)
        {
            Wall(a, "fridge", q => Corner(a, q) + (q.Z > a.Cz ? 0 : 1)); Put t = null; for (int i = 0; i < 40 && t == null; i++) { float x = Mathf.Lerp(a.X0 + .92f, a.X1 - .95f, i % 8 / 7f), z = Mathf.Lerp(a.Z1 - .92f, a.Z0 + 1.2f, i / 8 / 4f); t = Free(a, "roundtable", x, z, 0, 0); }
            if (t != null) { Top("h_meal", t, 0, 0, 0); int n = 0; for (int k = 0; k < 4 && n < 4; k++) { float yaw = k == 0 ? 0 : k == 1 ? 180 : k == 2 ? 90 : -90, r = yaw * Mathf.Deg2Rad; if (Free(a, "chair", t.X - Mathf.Sin(r) * .56f, t.Z - Mathf.Cos(r) * .56f, yaw, 0, true) != null) n++; } }
            Wall(a, "h_pantry", q => Corner(a, q) + (q.X - a.X0) * .6f); if (t == null) for (int i = 0; i < 2; i++) Wall(a, "stool", q => Corner(a, q));
            Loose("h_mat", p.MidX - 1.05f, 0, p.BackZ + .55f, 90);
            // Tezgâh boyunca: eviye ile ocak arasındaki boşluğa sığan ne varsa
            float kz0 = p.BackZ + .76f, kz1 = p.D - 2.1f, cx = p.MidX - .3f; float z0 = kz0; if (!coming.Contains("microwave") && kz1 - z0 > .5f) { Loose("microwave", cx, .9f, z0 + .27f, -90); z0 += .56f; } if (kz1 - z0 > .66f) { Loose("h_kettle", cx, .9f, z0 + .36f, 0); }
            Hang(a, "h_photos", 1.45f); Hang(a, "h_wallshelf", 1.5f);
        }

        void Bath(Area a)
        {
            Wall(a, "h_toilet", q => Corner(a, q)); Wall(a, "h_tub", q => Corner(a, q)); Wall(a, "washer", q => Corner(a, q)); Wall(a, "h_pantry", q => Corner(a, q)); Wall(a, "h_basket", q => Corner(a, q)); Loose("h_mat", p.Ax1 - .9f, .007f, p.BackZ + 1f, 90); Hang(a, "h_towels", 1.15f);
        }

        void Hall() { p.Decor.Add(new DecorSpec { Model = "h_coats", Home = true, Pos = new Vector3(p.MidX, p.FloorY + 1.05f, p.FrontDepth + .1f + .066f), Yaw = 0 }); }

        static bool Side(Put q) { return Mathf.Abs(q.Fwd.x) > .5f; }
        static float Depth(Put q) { return Side(q) ? q.Hx : q.Hz; }
        static float Width(Put q) { return Side(q) ? q.Hz : q.Hx; }
        static float Corner(Area a, Put q) { return Mathf.Min(q.X - q.Hx - a.X0, a.X1 - q.X - q.Hx) + Mathf.Min(q.Z - q.Hz - a.Z0, a.Z1 - q.Z - q.Hz); }

        /// Sırtı duvara dayalı yerler içinde en uygunu.
        Put Wall(Area a, string id, System.Func<Put, float> cost, float front = 0, bool again = false)
        {
            if (coming.Contains(id)) return null; var s = ItemCatalog.HomeSize(id); var all = new List<Put>(); float tilt = rng.Range(0, .02f);
            for (int k = 0; k < 4; k++)
            {
                float yaw = k == 0 ? 0 : k == 1 ? 90 : k == 2 ? 180 : -90; if (k == 3 && a.Id == 2) continue; bool side = k % 2 == 1; float hx = (side ? s.z : s.x) / 2, hz = (side ? s.x : s.z) / 2; float gap = k == 0 && a.Front ? .17f : .03f, lo = side ? a.Z0 + hz + .04f : a.X0 + hx + .04f, hi = side ? a.Z1 - hz - .04f : a.X1 - hx - .04f;
                for (float t = lo; t <= hi + .001f; t += .1f) { var q = new Put { Yaw = yaw, Hx = hx, Hz = hz, X = k == 1 ? a.X0 + gap + hx : k == 3 ? a.X1 - gap - hx : t, Z = k == 0 ? a.Z0 + gap + hz : k == 2 ? a.Z1 - gap - hz : t }; q.Cost = cost(q) + tilt * k; if (Fits(q, s.y, false)) all.Add(q); }
            }
            all.Sort((x, y) => x.Cost.CompareTo(y.Cost)); foreach (var q in all) if (Open(q)) { Add(a, id, q); return q; } return null;
        }
        /// Verilen noktaya (yaw dönüşüyle) koyar; slack: iki yana denenecek kayma.
        Put Free(Area a, string id, float x, float z, float yaw, float slack, bool tucked = false)
        {
            if (coming.Contains(id)) return null; var s = ItemCatalog.HomeSize(id); bool side = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > .5f; float hx = (side ? s.z : s.x) / 2, hz = (side ? s.x : s.z) / 2;
            foreach (float o in slack == 0 ? new[] { 0f } : new[] { slack, -slack }) { var q = new Put { X = x + (side ? 0 : o), Z = z + (side ? o : 0), Hx = hx, Hz = hz, Yaw = yaw }; if (q.X - hx < a.X0 + .02f || q.X + hx > a.X1 - .02f || q.Z - hz < a.Z0 + .02f || q.Z + hz > a.Z1 - .02f) continue; if (Fits(q, s.y, tucked) && Open(q)) { Add(a, id, q); return q; } } return null;
        }

        bool Fits(Put q, float high, bool tucked)
        {
            foreach (var k in keep) if (Gap(k, q.X, q.Z, q.Hx, q.Hz) < 0) return false; float y = p.FloorY; foreach (var b in p.Boxes) if (b.Kind == Solid.World && b.Pitch == 0 && b.C.y - b.S.y / 2 < y + high && b.C.y + b.S.y / 2 > y + .03f && Mathf.Abs(b.C.x - q.X) < b.S.x / 2 + q.Hx + .01f && Mathf.Abs(b.C.z - q.Z) < b.S.z / 2 + q.Hz + .01f) return false;
            // Pencerenin önü alçak eşya ister
            if (high > .95f) foreach (var v in p.Windows) if (Mathf.Abs(v.Spot.C.x - q.X) < v.Width / 2 + q.Hx && Mathf.Abs(v.Spot.C.z - q.Z) < q.Hz + .35f) return false;
            // Sandalye masanın altına biraz girer
            foreach (var d in p.Decor) if (d.Solid && Mathf.Abs(d.Pos.y - y) < .5f) { float m = tucked && d.Model == "roundtable" ? -.16f : .05f; if (Mathf.Abs(d.Pos.x - q.X) < d.X + q.Hx + m && Mathf.Abs(d.Pos.z - q.Z) < d.Z + q.Hz + m) return false; } return true;
        }
        /// Bu parça konunca hamal yine her yere ulaşıyor mu?
        bool Open(Put q) { var f = (float[])near.Clone(); Mark(f, q.X, q.Z, q.Hx, q.Hz); Flood(f, walk); return All(); }
        bool All() { foreach (var v in must) if (!Seen(v.x, v.z, .25f)) return false; return true; }

        void Add(Area a, string id, Put q) { p.Decor.Add(new DecorSpec { Model = id, Home = true, Solid = true, Pos = new Vector3(q.X, p.FloorY, q.Z), Yaw = q.Yaw, X = q.Hx, Z = q.Hz }); Mark(near, q.X, q.Z, q.Hx, q.Hz); if (id != "h_lamp" && id != "pouf" && id != "h_basket" && id != "nightstand" && id != "chair") Count[a.Id]++; }
        void Top(string id, Put on, float side, float fwd, float yaw) { var v = on.C + on.Side * side + on.Fwd * fwd; float y = 0; foreach (var d in p.Decor) if (d.Home && d.Solid && d.Pos.x == on.X && d.Pos.z == on.Z) y = ItemCatalog.HomeSize(d.Model).y; Loose(id, v.x, y, v.z, on.Yaw + yaw); }
        void Loose(string id, float x, float up, float z, float yaw) { if (!coming.Contains(id)) p.Decor.Add(new DecorSpec { Model = id, Home = true, Pos = new Vector3(x, p.FloorY + up, z), Yaw = yaw }); }
        void Glow(Put q, float up) { p.Lamps.Add(new LampSpec { Pos = new Vector3(q.X, p.FloorY + up + .12f, q.Z) + q.Fwd * .1f, Range = 3.2f }); }

        /// Duvara asılan süs: tablo, kapı ve yüksek eşyayla çakışmayan yer.
        void Hang(Area a, string id, float up)
        {
            var s = ItemCatalog.HomeSize(id); foreach (int k in new[] { 3, 1, 2, 0 })
            {
                if (a.Id == 2 && k == 3) continue; bool side = k % 2 == 1; float yaw = k == 0 ? 0 : k == 1 ? 90 : k == 2 ? 180 : -90, hx = (side ? s.z : s.x) / 2, hz = (side ? s.x : s.z) / 2, lo = side ? a.Z0 + hz + .3f : a.X0 + hx + .3f, hi = side ? a.Z1 - hz - .3f : a.X1 - hx - .3f, mid = (lo + hi) / 2;
                for (float o = 0; o <= (hi - lo) / 2; o += .1f) foreach (int e in new[] { 1, -1 })
                {
                    float t = mid + o * e, x = k == 1 ? a.X0 + .012f + hx : k == 3 ? a.X1 - .012f - hx : t, z = k == 0 ? a.Z0 + .012f + hz : k == 2 ? a.Z1 - .012f - hz : t; bool ok = true;
                    foreach (var d in p.Decor) { var ds = d.Home ? ItemCatalog.HomeSize(d.Model) : new Vector3(1, 1, 1); if (d.Pos.y + ds.y < p.FloorY + up - .03f || d.Pos.y > p.FloorY + up + s.y || d.Pos.y < p.FloorY - .1f) continue; float dx = d.Home && !d.Solid ? ds.x / 2 : d.X + .25f, dz = d.Home && !d.Solid ? ds.x / 2 : d.Z + .25f; if (d.Home && d.Solid) { dx = d.X; dz = d.Z; } else if (d.Home && Mathf.Abs(Mathf.Sin(d.Yaw * Mathf.Deg2Rad)) < .5f) dz = ds.z / 2 + .1f; else if (d.Home) dx = ds.z / 2 + .1f; if (Mathf.Abs(d.Pos.x - x) < dx + hx + .06f && Mathf.Abs(d.Pos.z - z) < dz + hz + .06f) ok = false; }
                    foreach (var q in p.Spots) { var ds = ItemCatalog.Get(q.Item).Size; if (ds.y > up && Mathf.Abs(q.Pos.x - x) < ds.x / 2 + hx + .06f && Mathf.Abs(q.Pos.z - z) < ds.z / 2 + hz + .1f) ok = false; }
                    if (!side) { bool doorWall = a.Front ? k == 2 : k == 0; if (doorWall && Mathf.Abs(x - a.Door) < p.RoomDoorW / 2 + hx + .12f) ok = false; if (!doorWall) foreach (var v in p.Windows) if (Mathf.Abs(v.Spot.C.x - x) < v.Width / 2 + hx + .45f && Mathf.Abs(v.Spot.C.z - z) < .5f) ok = false; }
                    if (a.Id == 3 && k == 3 && z < p.BackZ + 2.1f) ok = false; // ayna ve havluluk
                    if (ok) { Loose(id, x, up, z, yaw); return; }
                }
            }
        }
        /// Televizyonun arkasındaki tabloları kaldırır.
        void ClearWall(Put q, float up) { p.Decor.RemoveAll(d => !d.Home && !d.Solid && Mathf.Abs(d.Pos.y - p.FloorY - 1.2f) < .5f && Mathf.Abs(d.Pos.x - q.X) < q.Hx + .35f && Mathf.Abs(d.Pos.z - q.Z) < q.Hz + .35f); }
    }
}
