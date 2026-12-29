using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Hamal.Core;
using UnityEngine;

// Unity açmadan çalışır:  dotnet run      (önizleme verisi için: dotnet run -- dump klasör)
static class Tests
{
    static int n, bad;
    static void Ok(bool c, string m) { Interlocked.Increment(ref n); if (!c) { int k = Interlocked.Increment(ref bad); if (k < 40) Console.WriteLine("HATA " + m); } }

    static int Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (a.Length > 0 && a[0] == "grips") { Bake(a.Skip(1).ToArray()); return 0; } GripTable.Loaded = GripTable.Load(File.ReadAllBytes(GripFile));
        if (a.Length > 0 && a[0] == "host") { Parallel.Invoke(Voices, Moods, Bargains, () => Gestures(0), () => Gestures(1), () => Gestures(2), () => Gestures(3), () => Gestures(4), () => Days(0), () => Days(1), () => Days(2), () => Days(3)); Console.WriteLine($"{n - bad}/{n} kontrol geçti"); return bad == 0 ? 0 : 1; }
        if (a.Length > 0 && a[0] == "home") { Parallel.Invoke(() => Homes(1), () => Homes(61), Steam, HomeOffers, () => Days(0, true), () => Days(1, true)); Console.WriteLine($"{n - bad}/{n} kontrol geçti"); return bad == 0 ? 0 : 1; }
        if (a.Length > 1 && a[0] == "dump") { Dump(a[1]); return 0; }
        if (a.Length > 0 && a[0] == "back") { Strains(); Loads(); Shift(); Carry(); PutDown(); Console.WriteLine($"{n - bad}/{n} kontrol geçti"); return bad == 0 ? 0 : 1; }
        Parallel.Invoke(Items, () => Homes(1), () => Homes(61), Steam, HomeOffers, Buildings, Openings, Economy, Carry, Damage, Dents, PutDown, Shift, Strains, Loads, Advice, () => Hosts(1), () => Hosts(76), () => People("usta"), () => People("cirak"), Zones, Chapters, Backs, Guides, Peeks, Shoulders, Ways, Bargains, Voices, Moods, () => Gestures(0), () => Gestures(1), () => Gestures(2), () => Gestures(3), () => Gestures(4), () => Days(0), () => Days(1), () => Days(2), () => Days(3), () => Days(0, true), () => Days(1, true), Sides, Pot, () => Pairs(0), () => Pairs(1), () => Pairs(2), () => Pairs(3), () => Grips(0), () => Grips(1), () => Grips(2), () => Grips(3), () => Grips(0, "cirak"), () => Grips(1, "cirak"), () => Grips(2, "cirak"), () => Grips(3, "cirak"));
        Console.WriteLine($"{n - bad}/{n} kontrol geçti"); return bad == 0 ? 0 : 1;
    }

    static void People(string who)
    {   // İskelet: eller tuttuğu yere değer, basan ayak kaymaz ve yere gömülmez, eklemler kopmaz
        string dir = Path.Combine(Path.GetDirectoryName(Here())!, "../../Assets/Hamal/Resources/Humans"); float worst = 0, slip = 0; int steps = 0;
        foreach (var w0 in Hostess.All.Where(h => (h.Id.Length > 5) == (who == "usta"))) { var d = HumanData.Load(File.ReadAllBytes(Path.Combine(dir, w0.Id + ".bytes"))); foreach (var p in d.Parts) { Ok(p.T.All(i => i >= 0 && i < p.V.Length) && p.Bone.All(b => b < d.Bones.Length), w0.Id + " bozuk ağ " + p.Name); for (int i = 0; i < p.V.Length; i++) Ok(p.Weight[i * 4] + p.Weight[i * 4 + 1] + p.Weight[i * 4 + 2] + p.Weight[i * 4 + 3] == 255, w0.Id + " ağırlık"); } }
        {
            var d = HumanData.Load(File.ReadAllBytes(Path.Combine(dir, who + ".bytes"))); foreach (var p in d.Parts) { Ok(p.T.All(i => i >= 0 && i < p.V.Length) && p.Bone.All(b => b < d.Bones.Length), who + " bozuk ağ " + p.Name); for (int i = 0; i < p.V.Length; i++) Ok(p.Weight[i * 4] + p.Weight[i * 4 + 1] + p.Weight[i * 4 + 2] + p.Weight[i * 4 + 3] == 255, who + " ağırlık"); }
            foreach (var it in ItemCatalog.All) foreach (float up in new[] { 0f, .3f }) foreach (float speed in new[] { 0f, .9f })
            {
                var ext = it.Size / 2; var pose = new BodyPose(d) { Counter = Balance.Front(it.Mass / (it.Team ? 2 : 1), Ahead(it)) }; float y = LiftMath.Rest(ext) + up * .5f, z = 0; float[] prev = new float[2], lowest = { 9, 9 }; int foot0 = d.Index("foot.L"), foot1 = d.Index("foot.R"); Vector3 a0 = default, a1 = default;
                for (int f = 0; f < 150; f++)
                {
                    z += speed * .016f; var at = new Vector3(0, y, z + Ahead(it)); var hold = Hold2(it, 0, at); pose.Step(new Vector3(0, 0, z), 0, new Vector3(0, 0, speed), .5f, 0, hold, new Vector3(0, 1.4f, z + 4), _ => 0, f * .016f, .016f);
                    for (int i = 0; i < d.Bones.Length; i++) { int q = d.Parent[i]; Ok(!float.IsNaN(pose.P[i].x + pose.R[i].w), "NaN duruş"); if (q > 0) Ok(Mathf.Abs((pose.P[i] - pose.P[q]).magnitude - (d.Joint[i] - d.Joint[q]).magnitude) < .004f, $"{who} {d.Bones[i]} koptu"); }
                    Vector3 b0 = pose.P[foot0], b1 = pose.P[foot1]; if (f > 60) { slip += Mathf.Min((b0 - a0).magnitude, (b1 - a1).magnitude); steps++; Ok(Mathf.Min(b0.y, b1.y) > d.Joint[foot0].y - .02f, who + " ayağı yere gömüldü"); } a0 = b0; a1 = b1;
                }
                for (int s = 0; s < 2; s++) { string e = s == 0 ? ".L" : ".R"; var h = Hold2(it, 0, new Vector3(0, y, z + Ahead(it)))[s]; int w = d.Index("wrist" + e), m = d.Index("finger3-1" + e); var palm = Vector3.Lerp(pose.P[w], pose.P[m], .78f); float gap = (palm + h.Palm * .026f - h.Pos).magnitude; if (gap > worst) worst = gap; Ok(gap < .09f, $"{who} eli {it.Id} eşyasına yetişmiyor: {gap:F2} m (kaldırma {up})"); }
            }
        }
        Console.WriteLine($"{who}: en kötü el açığı {worst * 100:F1} cm, basan ayak kare başına ortalama {slip / steps * 1000:F1} mm kayıyor");
    }
    static string GripFile => Path.Combine(Path.GetDirectoryName(Here())!, "../../Assets/Hamal/Resources/Grips.bytes");
    static GripMesh Mesh(ItemDef d, Quaternion q, bool leaves = false, bool hub = false)
    {   // hub: yalnızca tutulabilen parça (saksı); ağ, o parça adamın önüne gelecek biçimde yana kaydırılır
        var m = new GripMesh(); if (d.HasHub)
        {
            var move = Quaternion.Inverse(q) * new Vector3(GripRules.Aside(d, q), 0, 0); bool In(Vector3 v) { v -= d.Hub; return Mathf.Abs(v.x) <= d.HubExt.x && Mathf.Abs(v.y) <= d.HubExt.y && Mathf.Abs(v.z) <= d.HubExt.z; }
            foreach (var p in ModelOf(d).Parts) if (leaves && !hub || !p.Cut) { var t = new List<int>(); for (int i = 0; i < p.T.Length; i += 3) if (!hub || In(p.V[p.T[i]]) && In(p.V[p.T[i + 1]]) && In(p.V[p.T[i + 2]])) t.AddRange(new[] { p.T[i], p.T[i + 1], p.T[i + 2] }); m.Add(p.V.Select(v => v + move).ToArray(), t, q); }
        }
        else if (d.Art) { var a = ModelData.Load(File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(Here())!, "../../Assets/Hamal/Resources/Models", d.Id + ".bytes"))).Fit(d.Size); foreach (var p in a.Parts) if (leaves || !p.Cut) m.Add(p.V, p.T, q); } else foreach (var k in MeshKit.Group(ItemCatalog.Model(d), .012f).Values) m.Add(k.V, k.T, q); return m;
    }
    static ModelData ModelOf(ItemDef d) => ModelData.Load(File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(Here())!, "../../Assets/Hamal/Resources/Models", d.Id + ".bytes"))).Fit(d.Size);
    /// Her eşyanın 24 duruşundaki tutma yerlerini gerçek ağında arar ve oyunun okuduğu dosyaya yazar. only: yalnızca bu eşyalar yenilenir, ötekiler dosyadaki gibi kalır.
    static void Bake(string[] only)
    {
        var old = only.Length > 0 ? GripTable.Load(File.ReadAllBytes(GripFile)) : null; bool Skip(ItemDef d) => old != null && !only.Contains(d.Id);
        var man = Man("usta"); var table = new GripTable(); var near = ItemCatalog.All.Select(_ => new float[GripTable.Poses]).ToArray(); var log = new string[ItemCatalog.All.Count * GripTable.Poses]; var got = new GripSpot[ItemCatalog.All.Count][][]; for (int i = 0; i < got.Length; i++) got[i] = new GripSpot[GripTable.Poses * 2][];
        Parallel.For(0, log.Length, i =>
        {
            var d = ItemCatalog.All[i / GripTable.Poses]; int pose = i % GripTable.Poses; if (Skip(d)) { near[i / GripTable.Poses][pose] = old!.Near(d.Id, pose); for (int s = 0; s < 2; s++) got[i / GripTable.Poses][pose * 2 + s] = old.Spots(d.Id, pose, s); return; } var q = GripTable.Pose(pose); var ext = CarryMath.Extents(q, d.Size); var h = new HandHold[2]; var k = new GripKind[2]; var hard = Mesh(d, q); var held = d.HasHub ? Mesh(d, q, false, true) : hard; var aside = new Vector3(GripRules.Aside(d, q), 0, 0); var grips = ItemCatalog.Handles(d).Select(v => q * v).ToArray(); GripFinder f = null!; float cost = 99;
            void Seek(float ahead) { f = new GripFinder(held, ext, grips, ahead); if (!f.Find(h, k, out cost)) f = new GripFinder(d.HasHub ? held : Mesh(d, q, true), ext, grips, ahead) { Max = .72f }; if (cost > 98 && !f.Find(h, k, out cost)) { f.Loose = true; f.Max = .95f; } if (cost > 98 && !f.Find(h, k, out cost)) for (int s = 0; s < 2; s++) h[s] = CarryMath.Hold(ext, s * 2 - 1); }
            // Eşya, onu tutan adamın gerçek gövdesine değene kadar yaklaştırılır
            Seek(0); float next = f.Ahead, bestA = next, bestS = 1e9f; for (int t = 0; t < 4 && cost < 98; t++)
            {
                float a = f.Ahead, g = BodyGap(man, hard, ext, h, a, d), score = cost + 15 * Mathf.Max(0, g) + 25 * Mathf.Max(0, -g - .01f); if (score < bestS) { bestS = score; bestA = a; } if (g > -.006f && g < .012f || t == 3) break; Seek(Mathf.Clamp(a - (g - .004f) * (t == 0 ? 1 : .5f), .16f, ext.z + .42f));
            }
            if (f.Ahead != bestA) Seek(bestA);
            log[i] = cost > 98 ? $"{d.Id} {pose} YOK" : $"{d.Id} {pose} {k[0]}/{k[1]} {cost:F2} sol({h[0].Pos.x:F2},{h[0].Pos.y + LiftMath.Rest(ext):F2},{h[0].Pos.z + ext.z:F2}) sağ({h[1].Pos.x:F2},{h[1].Pos.y + LiftMath.Rest(ext):F2},{h[1].Pos.z + ext.z:F2}) uzaklık {f.Ahead - ext.z:F2} boşluk {BodyGap(man, hard, ext, h, f.Ahead, d) * 100:F1} cm";
            near[i / GripTable.Poses][pose] = f.Ahead;
            var inv = Quaternion.Inverse(q); for (int s = 0; s < 2; s++) { var l = new List<GripSpot> { new GripSpot { H = h[s], Kind = k[s] } }; if (cost < 98) l.AddRange(f.Spots(s, 16).Where(g => (g.H.Pos - h[s].Pos).magnitude > .09f)); got[i / GripTable.Poses][pose * 2 + s] = l.Select(g => new GripSpot { H = g.H.Turn(inv, inv * -aside), Kind = g.Kind }).ToArray(); } log[i] += $" yer {got[i / GripTable.Poses][pose * 2].Length}+{got[i / GripTable.Poses][pose * 2 + 1].Length}";
        });
        var sh = new List<ShoulderHold>[got.Length]; Parallel.For(0, got.Length, i => sh[i] = Skip(ItemCatalog.All[i]) ? old!.Shoulders(ItemCatalog.All[i].Id) : Shoulders(ItemCatalog.All[i], got[i])); for (int i = 0; i < got.Length; i++) { table.Set(ItemCatalog.All[i].Id, got[i]); table.Set(ItemCatalog.All[i].Id, near[i], sh[i]); } using (var w = new BinaryWriter(File.Create(GripFile))) table.Write(w); foreach (var l in log) if (l != null) Console.WriteLine(l);
    }
    /// Eşyayı tutan adamın gövdesi (kollar hariç) ile eşya arasındaki en küçük aralık. Adım atan bacağa ve başa pay bırakılır.
    static float BodyGap(HumanData man, GripMesh m, Vector3 ext, HandHold[] h, float ahead, ItemDef d)
    {
        var c = new Vector3(0, LiftMath.Rest(ext), ahead); var hh = h.Select(x => x.Turn(Quaternion.identity, c)).ToArray(); var p = new BodyPose(man) { Counter = Balance.Front(d.Mass / (d.Team ? 2 : 1), ahead) }; for (int i = 0; i < 50; i++) p.Step(Vector3.zero, 0, Vector3.zero, .4f, 0, hh, new Vector3(0, 1.4f, 4), _ => 0, i * .03f, .03f);
        var arm = man.Bones.Select(b => b.StartsWith("upperarm") || b.StartsWith("lowerarm") || b.StartsWith("wrist") || b.StartsWith("finger") || b.StartsWith("shoulder") || b.StartsWith("metacarpal") || b.StartsWith("clavicle")).ToArray(); var front = new Dictionary<(int, int), float>(); var hits = new List<KeyValuePair<float, Vector3>>(); const float G = .025f; float gap = 9;
        foreach (var q in man.Parts) for (int i = 0; i < q.V.Length; i += 2)
        {
            if (arm[q.Bone[i * 4]]) continue; var v = Vector3.zero; for (int j = 0; j < 4; j++) { float w = q.Weight[i * 4 + j] / 255f; if (w > 0) { int b = q.Bone[i * 4 + j]; v += (p.P[b] + p.R[b] * (q.V[i] - man.Joint[b])) * w; } }
            if (v.y < c.y - ext.y - .03f || v.y > c.y + ext.y + .02f || Mathf.Abs(v.x) > ext.x + Mathf.Abs(d.Hub.y)) continue; var key = ((int)Math.Round(v.x / G), (int)Math.Round((v.y - c.y) / G)); if (!front.TryGetValue(key, out float z)) { m.Hits(new Vector3(key.Item1 * G + .0007f, key.Item2 * G + .0007f, -ext.z - .1f), Vector3.forward, ext.z * 2 + .2f, hits); front[key] = z = hits.Count > 0 ? hits[0].Key - ext.z - .1f : 99; }
            if (z < 90) gap = Mathf.Min(gap, z + ahead - v.z - (v.y < .8f ? .035f : v.y > 1.5f ? .03f : 0));
        }
        return gap > 8 ? 0 : gap;
    }
    static readonly string[] OnShoulder = { "box", "books", "microwave", "chair", "stool", "nightstand" };
    /// Omuz duruşları: eşya, bedenin gerçek yükseklik haritasına oturtulur; ağırlığı omuzun üstüne en yakın gelen ve elin yetiştiği duruşlar seçilir.
    static List<ShoulderHold> Shoulders(ItemDef d, GripSpot[][] spots)
    {
        var res = new List<ShoulderHold>(); if (!OnShoulder.Contains(d.Id)) return res; const float G = .03f; var man = Man("usta"); var top = new Dictionary<(int, int), float>();
        foreach (var p in man.Parts) foreach (var v in p.V) if (Mathf.Abs(v.x) < .21f && v.y > 1.1f) for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { if ((a != 0 || b != 0) && v.y < 1.52f) continue; var key = ((int)Math.Round(v.x / G) + a, (int)Math.Round(v.z / G) + b); if (!top.TryGetValue(key, out float h) || h < v.y) top[key] = v.y; }
        bool upright = d.Id is "box" or "books" or "microwave" or "nightstand"; var hands = new List<HandHold>(); foreach (var l in spots) foreach (var g in l) if (!hands.Any(o => (o.Pos - g.H.Pos).magnitude < .06f && Vector3.Dot(o.Palm, g.H.Palm) > .7f)) hands.Add(g.H);
        for (int pose = 0; pose < GripTable.Poses; pose++)
        {
            var q = GripTable.Pose(pose); if (upright && (q * Vector3.up).y < .9f) continue; var ext = CarryMath.Extents(q, d.Size); var m = Mesh(d, q); var low = new Dictionary<(int, int), float>(); var hits = new List<KeyValuePair<float, Vector3>>(); int nx = (int)(ext.x / G) + 1, nz = (int)(ext.z / G) + 1; for (int x = -nx; x <= nx; x++) for (int z = -nz; z <= nz; z++) { m.Hits(new Vector3(x * G + .001f, -ext.y - .1f, z * G + .001f), Vector3.up, ext.y * 2 + .2f, hits); if (hits.Count > 0) low[(x, z)] = hits[0].Key - ext.y - .1f; }
            for (int s = 0; s < 2; s++)
            {
                float m0 = s * 2 - 1; var S = new Vector3(m0 * .2f, 1.41f, 0); var places = new List<(float c, Vector3 at)>();
                for (int cx = 0; cx <= 20; cx++) for (int cz = -10; cz <= 12; cz++)
                {
                    int ix = cx * (s == 0 ? -1 : 1); float y = -9; bool onto = false; foreach (var t in top) if (low.TryGetValue((t.Key.Item1 - ix, t.Key.Item2 - cz), out float b) && t.Value - b > y) { y = t.Value - b; onto = t.Value < 1.52f && t.Key.Item1 * m0 * G > .06f && Mathf.Abs(t.Key.Item2 * G) < .12f; }
                    if (!onto || y < 1.1f) continue; var at = new Vector3(ix * G, y + .012f, cz * G); places.Add((Mathf.Abs(at.x * m0 - .17f) * 1.6f + Mathf.Abs(at.z - .02f) * 1.3f + (y - 1.4f) * .8f + Mathf.Max(0, y + ext.y - 2.02f) * 5 + (upright ? 0 : (1 - (q * Vector3.up).y) * .04f), at));
                }
                foreach (var (c0, at) in places.OrderBy(p => p.c).Take(12)) foreach (var h in hands)
                {
                    var g = h.Turn(q, at); if (g.Pos.x * m0 < .06f || g.Pos.y > 1.5f && g.Pos.x * m0 < .17f || g.Pos.z < -.05f) continue; var way = g.Pos - S; var elbow = S + way * .5f + new Vector3(m0 * .1f, -.18f, .08f); var fin = Vector3.ProjectOnPlane(g.Pos - elbow, g.Palm); if (fin.magnitude < .06f) continue; g.Fingers = fin.normalized; var wrist = g.Pos - g.Fingers * .09f - g.Palm * .03f; float len = (wrist - S).magnitude; if (len < .24f || len > .5f || Vector3.Dot(g.Palm, (g.Pos - elbow).normalized) < -.35f) continue;
                    var line = wrist - elbow; m.Hits(elbow - at, line.normalized, line.magnitude - .02f, hits); if (hits.Count > 0) continue; var up = elbow - S; m.Hits(S + up.normalized * .06f - at, up.normalized, up.magnitude - .06f, hits); if (hits.Count > 0) continue;
                    float c = c0 + Mathf.Abs(len - .4f) * .5f + Mathf.Max(0, .1f - g.Pos.z) + Mathf.Max(0, wrist.y - 1.65f); var item = g.Turn(Quaternion.Inverse(q), Quaternion.Inverse(q) * (at * -1)); item.Curl = Mathf.Max(h.Curl, .4f); res.Add(new ShoulderHold { Pose = pose, Side = s, At = at, H = item, Cost = c });
                }
            }
        }
        var keep = new List<ShoulderHold>(); for (int s = 0; s < 2; s++) { int n0 = keep.Count; foreach (var r in res.Where(r => r.Side == s).OrderBy(r => r.Cost)) { if (keep.Count - n0 >= 8 || keep.Count > n0 && r.Cost > keep[n0].Cost + .45f) break; if (!keep.Skip(n0).Any(k => (k.H.Pos - r.H.Pos).magnitude < .15f)) keep.Add(r); } }
        Console.WriteLine($"omuz {d.Id}: " + string.Join(" ", keep.Select(k => $"{(k.Side == 0 ? "sol" : "sağ")} duruş {k.Pose} ({k.At.x:F2},{k.At.y:F2},{k.At.z:F2}) {k.Cost:F2};"))); return keep;
    }
    /// Eşyanın tutma yerleri, eşya at noktasında ve verilen duruşta (taşıyıcı 0'da, +z'ye bakar).
    static float Ahead(ItemDef d, int pose = -1, float lift = 0) => GripRules.Ahead(d, pose < 0 ? GripTable.Nearest(Quaternion.identity) : pose, lift);
    static HandHold[] Hold2(ItemDef d, int pose, Vector3 at) { int p = GripTable.Nearest(GripTable.Pose(pose)); if (pose == 0) p = GripTable.Nearest(Quaternion.identity); var q = pose == 0 ? Quaternion.identity : GripTable.Pose(pose); return new[] { 0, 1 }.Select(s => GripTable.Hold(d, p, s).Turn(q, at + new Vector3(GripRules.Aside(d, q), 0, 0))).ToArray(); }

    /// Her eşya × her duruş: el yüzeye yetişiyor mu, tutulan nokta gerçekten eşyada mı; başparmak doğru yöne bakıyor mu.
    /// Omuza alma: eşya yolda başın içinden geçmez, omuzda el yetişir, tavana değmez
    static void Shoulders()
    {
        foreach (var id in OnShoulder)
        {
            var it = ItemCatalog.Get(id); var l = GripTable.Loaded.Shoulders(id); Ok(l.Any(s => s.Side == 0) && l.Any(s => s.Side == 1), id + " omuz duruşu yok"); Ok(it.Mass * 9.81f < new Save().Strength, id + " omuza ağır"); var pts = new List<Vector3>(); if (it.Art) foreach (var p in ModelData.Load(File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(Here())!, "../../Assets/Hamal/Resources/Models", id + ".bytes"))).Fit(it.Size).Parts) pts.AddRange(p.V); else foreach (var k in MeshKit.Group(ItemCatalog.Model(it), .012f).Values) pts.AddRange(k.V);
            float deep = 0, top = 0, gap = 0; string at = ""; foreach (var s in l) foreach (float yaw in new[] { 0f, 90, 180, 270 })
            {
                var hold = Quaternion.Euler(0, yaw, 0); int hp = GripTable.Nearest(hold); var from = new Vector3(0, LiftMath.Rest(CarryMath.Extents(hold, it.Size)), Ahead(it, hp)); for (int i = 0; i <= 20; i++) { GripRules.Way(s, from, hold, it.Size, i / 20f, out var c, out var q); foreach (var v in pts) { var w = c + q * v; float y = w.y - Mathf.Clamp(w.y, 1.5f, 1.66f); float d = .085f - new Vector3(w.x, y, w.z - .03f).magnitude; if (d > deep) { deep = d; at = $"{i} duruş {s.Pose} yön {yaw}"; } if (i == 20) top = Mathf.Max(top, w.y); } }
                if (yaw > 0) continue; var man = new BodyPose(Man("usta")) { Peek = new Vector2((s.Side == 1 ? -1 : 1) * Balance.Side(it.Mass), 0) }; man.Free[1 - s.Side] = true; var hh = new HandHold[2]; hh[s.Side] = s.H.Turn(GripTable.Pose(s.Pose), s.At); for (int i = 0; i < 90; i++) man.Step(Vector3.zero, 0, Vector3.zero, .3f, 0, hh, new Vector3(0, 1.5f, 5), _ => 0, i * .016f, .016f); string e = s.Side == 0 ? ".L" : ".R"; gap = Mathf.Max(gap, (Vector3.Lerp(man.Joint("wrist" + e), man.Joint("finger3-1" + e), .78f) + hh[s.Side].Palm * .026f - hh[s.Side].Pos).magnitude);
            }
            Console.WriteLine($"omuz {id}: {l.Count} duruş, başa gömülme {deep * 100:F1} cm ({at}), el açığı {gap * 100:F1} cm, tepe {top:F2} m"); Ok(deep < .02f, id + " baştan geçiyor"); Ok(gap < .08f, id + " omuzda el yetişmiyor"); Ok(top < 2.12f, id + " omuzda çok yüksek");
        }
    }

    /// Yol tarifi: kapı boşluğuna göre doğru yönü söyler
    static void Guides()
    {
        // Kapı x'te [a,b], yükseklik h; eşya yarı eni w, çevrilince t
        Advise At(float a, float b, float w, float t, float h = 9, bool side = false) => Guide.Look((s, turn) => { float x = side ? s.z : s.x, e = turn ? t : w; return x - e < a || x + e > b || s.y + 1 > h || s.y < -.2f; }, side, out _);
        Ok(At(-.5f, .5f, .4f, .4f) == Advise.None, "tarif: boş yolda susmalı"); Ok(At(-.2f, .8f, .4f, .4f) == Advise.Right, "tarif sağ"); Ok(At(-.8f, .2f, .4f, .4f) == Advise.Left, "tarif sol"); Ok(At(-.2f, .8f, .4f, .4f, 9, true) == Advise.Forward, "tarif ileri"); Ok(At(-.5f, .5f, .7f, .3f) == Advise.Turn, "tarif çevir"); Ok(At(-.5f, .5f, .7f, .7f) == Advise.Back, "tarif geri"); Ok(At(-.5f, .5f, .4f, .4f, .9f) == Advise.Down, "tarif indir");
        foreach (Advise a in Enum.GetValues(typeof(Advise))) if (a != Advise.None) for (int i = 0; i < 4; i++) Ok(Guide.Say(a, i < 2 ? .1f : .4f, i % 2 == 0, i).Length > 3, "tarif sözü boş " + a);
    }

    /// Baş uzatma: göz yana belirgin, aşağı yukarı çok az gider; eller eşyadan kopmaz
    static void Peeks()
    {
        foreach (string who in new[] { "usta", "cirak" }) foreach (var id in new[] { "washer", "sofa", "box", "wardrobe", "vase" })
        {
            var it = ItemCatalog.Get(id); var ext = it.Size / 2; var hh = Hold2(it, 0, new Vector3(0, LiftMath.Rest(ext), Ahead(it))); Vector3 Eye(Vector2 k) { var p = new BodyPose(Man(who)) { Peek = k, Counter = Balance.Front(it.Mass, Ahead(it)) }; for (int i = 0; i < 90; i++) p.Step(Vector3.zero, 0, Vector3.zero, .4f, 0, hh, new Vector3(0, 1.4f, 4), _ => 0, i * .016f, .016f); for (int s = 0; s < 2; s++) { string e = s == 0 ? ".L" : ".R"; float gap = (Vector3.Lerp(p.Joint("wrist" + e), p.Joint("finger3-1" + e), .78f) + hh[s].Palm * .026f - hh[s].Pos).magnitude; Ok(gap < .09f, $"baş uzatırken el koptu {who} {id} {gap:F2}"); } return p.Joint("eye.L"); }
            var c = Eye(default); float r = Eye(new Vector2(1, 0)).x - c.x, l = Eye(new Vector2(-1, 0)).x - c.x, u = Eye(new Vector2(0, 1)).y - c.y, d = Eye(new Vector2(0, -1)).y - c.y; Ok(Mathf.Abs(new BodyPose(Man("usta")).ShoulderY - GripRules.UstaShoulder) < .01f, "usta omuz hizası " + new BodyPose(Man("usta")).ShoulderY); Ok(r > .17f && r < .45f && l < -.17f && l > -.45f, $"baş yana {who} {id} {r:F2} {l:F2}"); Ok(u >= -.02f && u < .1f && d < .005f && d > -.13f, $"baş yukarı aşağı {who} {id} {u:F2} {d:F2}"); if (id == "washer") Console.WriteLine($"baş uzatma {who}: sağ {r * 100:F0}, sol {l * 100:F0}, yukarı {u * 100:F0}, aşağı {d * 100:F0} cm");
        }
    }

    /// İlk el neresini tutarsa tutsun önerilen her ikinci yere öbür el yetişir; her ilk yer için en az bir ikinci yer vardır
    static void Pairs(int part)
    {
        var man = Man("cirak"); float worst = 0; int cnt = 0, alone = 0, firsts = 0; string at = ""; for (int k = 0; k < ItemCatalog.All.Count; k++) if (k % 4 == part) foreach (int p in new[] { 0, 1, 2, 3, 4, 5, 6, 7 }.Select(i => GripTable.Nearest(i < 4 ? Quaternion.Euler(0, i * 90, 0) : Quaternion.Euler(90, (i - 4) * 90, 0))).Distinct())
        {
            var it = ItemCatalog.All[k]; var q = GripTable.Pose(p); var ext = CarryMath.Extents(q, it.Size); var c = new Vector3(GripRules.Aside(it, q), LiftMath.Rest(ext), Ahead(it, p)); if (!GripRules.Allowed(it, p)) continue;
            for (int s = 0; s < 2; s++) { var mine = GripTable.Loaded.Spots(it.Id, p, s); for (int i = 0; i < mine.Length; i++) { firsts++; var l = GripRules.Seconds(it, p, s, i); if (l.Count == 0) alone++; Ok(l.All(j => j >= 0 && j < GripTable.Loaded.Spots(it.Id, p, 1 - s).Length), "ikinci yer sırası"); if (s == 0) foreach (int j in l) {
                var hh = new[] { mine[i].H.Turn(q, c), GripTable.Loaded.Spots(it.Id, p, 1)[j].H.Turn(q, c) }; var pose = new BodyPose(man); for (int f = 0; f < 45; f++) pose.Step(Vector3.zero, 0, Vector3.zero, .4f, 0, hh, new Vector3(0, 1.4f, 4), _ => 0, f * .03f, .03f);
                for (int h = 0; h < 2; h++) { string e = h == 0 ? ".L" : ".R"; float gap = (Vector3.Lerp(pose.Joint("wrist" + e), pose.Joint("finger3-1" + e), .78f) + hh[h].Palm * .026f - hh[h].Pos).magnitude; cnt++; if (gap > worst) { worst = gap; at = $"{it.Id} {p} {i}-{j}"; } Ok(gap < .09f, $"çift yetişmiyor {it.Id} duruş {p} {i}-{j}: {gap:F2}"); } } } }
        }
        Console.WriteLine($"çiftler {part}: {cnt / 2} çift, en kötü açıklık {worst * 100:F1} cm ({at}), eşsiz ilk yer {alone}/{firsts}"); Ok(alone == 0, "eşi olmayan tutma yeri " + alone);
    }

    static void Grips(int part, string who = "usta")
    {
        var man = Man(who); float worst = 0, sum = 0; int cnt = 0, far = 0; string at = "";
        if (part == 0) { var idle = new BodyPose(man); for (int i = 0; i < 60; i++) idle.Step(Vector3.zero, 0, Vector3.zero, 0, 0, null, new Vector3(0, 1.6f, 5), _ => 0, i * .016f, .016f); foreach (string e in new[] { ".L", ".R" }) { var w = idle.Joint("wrist" + e); var thumb = idle.Joint("finger1-2" + e) - w; float m = e == ".L" ? 1 : -1; Ok(thumb.z > .02f, $"boş dururken başparmak öne bakmıyor {e} {thumb.z:F3}"); var curl = idle.Joint("finger3-3" + e) - w; Ok(curl.x * m > .01f || curl.z > 0, "parmaklar ters kıvrılıyor " + e); Ok(Vector3.Dot(idle.Joint("finger1-2" + e) - w, new Vector3(m, 0, 0)) > -.01f, "başparmak dışa bakıyor " + e); } }
        for (int k = 0; k < ItemCatalog.All.Count; k++) if (k % 4 == part) for (int p = 0; p < GripTable.Poses; p++)
        {
            var it = ItemCatalog.All[k]; Ok(GripTable.Nearest(GripTable.Pose(p)) == p, "duruş sırası bozuk"); var q = GripTable.Pose(p); var ext = CarryMath.Extents(q, it.Size); var c = new Vector3(0, LiftMath.Rest(ext), Ahead(it, p)); var hh = Hold2(it, p, c); var pose = new BodyPose(man) { Counter = Balance.Front(it.Mass / (it.Team ? 2 : 1), Ahead(it, p)) }; for (int i = 0; i < 90; i++) pose.Step(Vector3.zero, 0, Vector3.zero, .4f, 0, hh, new Vector3(0, 1.4f, 4), _ => 0, i * .016f, .016f);
            for (int s = 0; s < 2; s++) { string e = s == 0 ? ".L" : ".R"; var palm = Vector3.Lerp(pose.Joint("wrist" + e), pose.Joint("finger3-1" + e), .78f) + hh[s].Palm * .026f; float gap = (palm - hh[s].Pos).magnitude; sum += gap; cnt++; if (gap > .09f) far++; if (gap > worst) { worst = gap; at = $"{it.Id} duruş {p}"; } Ok(gap < .12f, $"el yetişmiyor {who} {it.Id} duruş {p}{e}: {gap:F2}"); }
        }
        Console.WriteLine($"tutma {who} {part}: ortalama açıklık {sum / cnt * 100:F1} cm, en kötü {worst * 100:F1} cm ({at}), 9 cm üstü {far}/{cnt}");
    }
    /// Eşyaya göre duruş dengesi ve çamaşır makinesini sırta alma: eller yetişiyor, beden eşyaya gömülmüyor, eşya yere girmiyor.
    static void Backs()
    {
        float L(string id, int n = 1) { var d = ItemCatalog.Get(id); return Balance.Front(d.Mass / n, Ahead(d)); } Ok(L("vase") < 3 && L("vase") < L("box") && L("box") < L("books") && L("books") < L("washer") && L("washer") < 20 && L("washer", 2) < L("washer"), "geriye yaslanma ağırlıkla artmıyor");
        Console.WriteLine($"geriye yaslanma: vazo {L("vase"):F0}°, koli {L("box"):F0}°, kitap {L("books"):F0}°, berjer {L("armchair"):F0}°, makine {L("washer"):F0}°, iki kişi makine {L("washer", 2):F0}°");
        var man = Man("usta"); var it = ItemCatalog.Get("washer"); foreach (float yaw in new[] { 0f, 90f }) foreach (float floor in new[] { 0f, .6f })
        {
            var ext = CarryMath.Extents(Quaternion.Euler(0, yaw, 0), it.Size); float gapW = 0, deep = 0, away = 0, jump = 0; string gapAt = "", deepAt = ""; var pose = new BodyPose(man) { Haul = 1 }; Vector3 last = default; var feet = man.Index("foot.L");
            for (int i = -60; i <= 160; i++)
            {
                float u = Mathf.Clamp01(i / 100f); var f = BackCarry.At(u, ext, it.Mass, pose.HipY, floor); var q = Quaternion.Euler(f.Tilt, 0, 0); var hh = new[] { 0, 1 }.Select(s => BackCarry.Hold(u, ext, s).Turn(q, f.Item)).ToArray(); pose.HaulCrouch = f.Crouch; pose.HaulLean = f.Lean; pose.Step(Vector3.zero, 0, Vector3.zero, .7f, 0, hh, new Vector3(0, 1.3f, 5), _ => 0, i * .02f, .02f);
                float bottom = f.Item.y - ext.y * Mathf.Cos(f.Tilt * Mathf.Deg2Rad) - ext.z * Mathf.Sin(f.Tilt * Mathf.Deg2Rad); Ok(bottom > floor - .001f, "sırttaki eşya yere giriyor"); if (i > -60) jump = Mathf.Max(jump, (f.Item - last).magnitude / .02f); last = f.Item; if (i < -20 || i % 5 != 0) continue;
                for (int s = 0; s < 2; s++) { string e = s == 0 ? ".L" : ".R"; var palm = Vector3.Lerp(pose.Joint("wrist" + e), pose.Joint("finger3-1" + e), .78f) + hh[s].Palm * .026f; float gap = (palm - hh[s].Pos).magnitude; if (gap > gapW) { gapW = gap; gapAt = $"u={u:F2}"; } }
                float near = 9; foreach (var p in man.Parts) { if (p.Name == "glove" || p.Name == "limb") continue; for (int v = 0; v < p.V.Length; v += 3) { var w = Vector3.zero; for (int c = 0; c < 4; c++) { float k = p.Weight[v * 4 + c] / 255f; if (k > 0) { int b = p.Bone[v * 4 + c]; w += (pose.P[b] + pose.R[b] * (p.V[v] - man.Joint[b])) * k; } } var l = Quaternion.Inverse(q) * (w - f.Item); if (Mathf.Abs(l.x) > ext.x || Mathf.Abs(l.y) > ext.y) continue; float inside = ext.z - l.z; near = Mathf.Min(near, -inside); if (inside > deep) { deep = inside; deepAt = $"u={u:F2} {p.Name} y={l.y:F2}"; } } }
                if (u == 1) away = Mathf.Max(away, near);
            }
            Console.WriteLine($"sırta alma (yön {yaw}, zemin {floor}): el açığı {gapW * 100:F1} cm {gapAt}, gömülme {deep * 100:F1} cm {deepAt}, sırt boşluğu {away * 100:F1} cm, eşya hızı {jump:F2}, eğim {BackCarry.At(1, ext, it.Mass, pose.HipY, floor).Lean:F0}°"); Ok(gapW < .08f, "sırtta el yetişmiyor"); Ok(deep < .045f, "beden eşyaya gömülüyor"); Ok(away < .03f, "eşya sırta değmiyor");
        }
    }
    static void Zones()
    {   // Teslim alanı, itme ve ek görevler
        foreach (var d in ItemCatalog.All)
        {
            var s = new Spot { Item = d.Id, Pos = new Vector3(5, d.Size.y / 2, 2) }; Ok(Delivery.Near(new Vector3(5.6f, d.Size.x / 2, 2.6f), d.Size, s), d.Id + " yakına bırakılınca sayılmıyor"); Ok(!Delivery.Near(new Vector3(7.5f, d.Size.y / 2, 2), d.Size, s) && !Delivery.Near(new Vector3(5, d.Size.y / 2 + 2.8f, 2), d.Size, s), d.Id + " uzaktan sayılıyor");
            float v = 0, x = 0, goal = PushMath.Speed(d.Mass), muN = .38f * .6f * 9.81f * d.Mass; for (int i = 0; i < 200; i++) { float f = PushMath.Force(d.Mass, v, goal, 430); if (v < .001f && f < muN * 1f) f = 0; else f -= Mathf.Min(f + v * d.Mass / .01f, .32f * .6f * 9.81f * d.Mass); v = Mathf.Max(0, v + f / d.Mass * .01f); x += v * .01f; } Ok(x > .5f && v < 1.3f, $"{d.Id} itilmiyor: {x:F2} m, {v:F2} m/s");
        }
        int one = 0, none = 0; for (int seed = 1; seed <= 90; seed++)
        {
            var rng = new Rng(seed * 31); var c = new Contract { Seed = seed * 77, Floor = seed % 4, Tight = seed % 5 * .15f, Day = 1 + seed % 8 }; for (int i = 0; i < 1 + seed % 4; i++) c.Items.Add(rng.Pick(ItemCatalog.All)); var p = c.Plan(); if (p == null) continue; var e = Errand.For(c, p); Ok(e.Count <= Errand.Count(c.Day), "fazla rica"); if (e.Count < Errand.Count(c.Day)) none++; else one++;
            foreach (var q in e) { Ok(q.From.Room != q.To.Room && !c.Items.Contains(q.Item) && q.Ask.Length > 20, "rica bozuk"); Ok(p.AllFit(new[] { q.Item }), "rica eşyası kapıdan geçmiyor " + q.Item.Id); foreach (var s in new[] { q.From, q.To }) foreach (var o in p.Spots) Ok(Mathf.Abs(s.Pos.x - o.Pos.x) > .2f || Mathf.Abs(s.Pos.z - o.Pos.z) > .2f, "rica yeri dolu"); }
        }
        Ok(none <= (one + none) / 10, $"ricaya yer bulunamadı: {none}/{one + none}"); Console.WriteLine($"ek görev: {one} dairede yer bulundu, {none} dairede bulunamadı");
    }
    static void Chapters()
    {   // Deneme bölümleri: 12 bölümün hepsinde üç iş çıkıyor, bütün eşyalar ve zorluklar görülüyor, asıl kayıt değişmiyor
        var save = new Save(); var seen = new HashSet<string>(); Mod mods = 0; int favours = 0; for (int k = 1; k <= Company.Chapters; k++) foreach (bool gear in new[] { true, false }) { var o = Company.Offers(Company.Trial(save, k, gear)); Ok(o.Count == 3, $"bölüm {k}: {o.Count} iş"); if (gear) foreach (var c in o) { foreach (var d in c.Items) seen.Add(d.Id); mods |= c.Mods; favours += Errand.For(c, c.Plan()).Count; } }
        Ok(save.Day == 1 && save.Xp == 0 && save.Levels.All(l => l == 0), "deneme asıl kaydı değiştirdi"); Ok(seen.Count == ItemCatalog.All.Count, "bölümlerde az eşya: " + seen.Count); Ok(Company.Offers(Company.Trial(save, 1, true))[1].Items.Exists(d => d.Id == "fridge"), "ilk bölümde buzdolabı yok"); Ok(mods == (Mod)63, "bölümlerde eksik zorluk: " + mods); Console.WriteLine($"bölümler: {seen.Count}/26 eşya, zorluklar {mods}, {favours} ek görev");
    }
    static HumanData Man(string who) => HumanData.Load(File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(Here())!, "../../Assets/Hamal/Resources/Humans", who + ".bytes")));

    static void Dents()
    {   // Koli gerçekten eziliyor mu, ağ çatlamıyor mu; hazır modeller sağlam mı
        var g = MeshKit.Group(ItemCatalog.Model(ItemCatalog.Get("box")), .012f)[Mat.Cardboard]; int v0 = g.V.Count; Dent.Subdivide(g.V, g.N, g.Col, g.T, .035f); Ok(g.V.Count > 1500 && g.V.Count < 30000, "koli bölünmesi " + g.V.Count); Ok(g.T.All(i => i >= 0 && i < g.V.Count) && g.N.Count == g.V.Count && g.Col.Count == g.V.Count, "bölünen ağ bozuk");
        var before = g.V.ToArray(); var half = ItemCatalog.Get("box").Size / 2; Dent.Slump(g.V, half, .3f, 3); Dent.Hit(g.V, new Vector3(half.x, -half.y, half.z), new Vector3(-.6f, .5f, -.6f).normalized, .3f, .09f, 5); float most = 0; for (int i = 0; i < before.Length; i++) most = Mathf.Max(most, (g.V[i] - before[i]).magnitude); Ok(most > .05f && most < .25f, "ezilme miktarı " + most); Ok(g.V.All(p => !float.IsNaN(p.x) && Mathf.Abs(p.x) < half.x * 1.5f && Mathf.Abs(p.z) < half.z * 1.6f), "ezilen koli dağıldı");
        foreach (var f in Directory.GetFiles(Path.Combine(Path.GetDirectoryName(Here())!, "../../Assets/Hamal/Resources/Models"), "*.bytes")) { var m = ModelData.Load(File.ReadAllBytes(f)); foreach (var q in m.Parts) Ok(q.T.All(i => i >= 0 && i < q.V.Length) && q.V.All(p => Mathf.Abs(p.x) <= m.Size.x / 2 + .001f && Mathf.Abs(p.y) <= m.Size.y / 2 + .001f), f + " bozuk"); var d = ItemCatalog.Get(Path.GetFileNameWithoutExtension(f)); if (d != null) { var k = new Vector3(d.Size.x / m.Size.x, d.Size.y / m.Size.y, d.Size.z / m.Size.z); Ok(d.Art && Mathf.Max(k.x, Mathf.Max(k.y, k.z)) / Mathf.Min(k.x, Mathf.Min(k.y, k.z)) < 1.03f, $"{d.Id} oranı bozuluyor {k}"); } }
        foreach (var d in ItemCatalog.All) if (d.Art) Ok(File.Exists(Path.Combine(Path.GetDirectoryName(Here())!, "../../Assets/Hamal/Resources/Models", d.Id + ".bytes")), d.Id + " model dosyası yok");
    }

    /// Kaldır, taşı, eğilerek bırak: oyundaki kuvvet koduyla dikey benzetim. Yumuşak bırakma hasarsız, bırakıverme hasarlı olmalı.
    static void PutDown()
    {
        var d0 = Man("usta"); float slow = 0, worst = 0; string at = "";
        foreach (var it in ItemCatalog.All)
        {
            if (it.Team) continue; var ext = it.Size / 2; float strength = new Save().Strength, y = ext.y, v = 0, lift = y - LiftMath.Rest(ext), top = 0, land = -1, tDown = 0; bool down = false; int hold = 0; var pose = new BodyPose(d0) { Counter = Balance.Front(it.Mass, Ahead(it)) }; const float dt = .01f; float last = 0;
            for (int i = 0; i < 1200; i++)
            {
                if (i == 400) down = true; lift = down ? Mathf.MoveTowards(lift, LiftMath.Bottom, LiftMath.Pace(it.Mass, it.Fragile, true) * dt) : Mathf.MoveTowards(lift, 0, LiftMath.Pace(it.Mass, it.Fragile, false) * dt); float goal = LiftMath.Height(ext, lift, down ? .7f : 0), gv = (goal - last) / dt; last = goal; if (i == 0) gv = 0;
                float F = -9.81f * it.Mass; for (int h = 0; h < 2; h++) F += CarryMath.Hand(new Vector3(0, goal, 0), new Vector3(0, y, 0), new Vector3(0, v, 0), new Vector3(0, Mathf.Clamp(gv, -2.5f, 2.5f), 0), it.Mass / 2, strength / 2).y; v += F / it.Mass * dt; y += v * dt; if (y < ext.y) { if (down && land < 0) land = -v; y = ext.y; v = Mathf.Max(v, 0); }
                if (!down) top = Mathf.Max(top, y); else { tDown += dt; hold = LiftMath.Supported(y, goal, Mathf.Abs(v)) ? hold + 1 : 0; }
                if (i % 2 == 0) { var c = new Vector3(0, y, Ahead(it, -1, y - LiftMath.Rest(ext))); var hh = Hold2(it, 0, c).Select(h0 => GripTable.AboveFloor(h0, 0)).ToArray(); pose.Step(Vector3.zero, 0, Vector3.zero, .4f, 0, hh, new Vector3(0, 1, 3), _ => 0, i * dt, .02f); if (i > 60) for (int s = 0; s < 2; s++) { string e = s == 0 ? ".L" : ".R"; var palm = Vector3.Lerp(pose.P[d0.Index("wrist" + e)], pose.P[d0.Index("finger3-1" + e)], .78f) + hh[s].Palm * .026f; float gap = (palm - hh[s].Pos).magnitude; if (gap > worst) { worst = gap; at = $"{it.Id} y={y:F2} el={hh[s].Pos.y:F2}"; } } }
                if (hold > 8) break;
            }
            Ok(top > LiftMath.Rest(ext) - .12f, $"{it.Id} kalkmadı {top:F2}"); Ok(hold > 8, it.Id + " yere inmedi"); Ok(land >= 0 && DamageRules.Hit(it, land, 1, 1) == 0, $"{it.Id} yavaş bırakınca hasar aldı ({land:F2} m/s)"); Ok(tDown > .35f && tDown < 5, $"{it.Id} bırakma süresi {tDown:F1}"); slow = Mathf.Max(slow, land);
            float fall = Mathf.Sqrt(2 * 9.81f * (LiftMath.Rest(ext) - ext.y)); if (it.Fragile >= .15f && it.Size.y < 1.2f) Ok(DamageRules.Hit(it, fall, 0, 1) > .12f, $"{it.Id} düşünce hasar almadı ({fall:F1} m/s)");
        }
        Ok(worst < .14f, "bırakırken el eşyadan uzak: " + at); Console.WriteLine($"bırakma: yere değme hızı en çok {slow:F2} m/s, eğilirken en kötü el açığı {worst * 100:F1} cm ({at})");
    }

    /// Uzun bir merdiven taşımasını oynar: yorulur, beli ağrır; dinlenen toparlar, dinlenmeyen yavaşlar ama durmaz.
    static void Shift()
    {
        foreach (bool rests in new[] { true, false })
        {
            float st = 100, back = 0, x = 0, slowest = 9, maxBack = 0; int breaks = 0; bool rest = false; const float dt = .02f; var it = ItemCatalog.Get("shelf"); float load = it.Mass * 9.81f / new Save().Strength, t = 0;
            for (; t < 240 && x < 60; t += dt)
            {
                if (rests && !rest && (back > BackRules.Ache || st < 15)) { rest = true; breaks++; } if (rest && st > 95 && back < 8) rest = false;
                float v = rest ? 0 : 1.75f * CarryMath.SpeedFactor(load) * BackRules.Speed(back) * BackRules.Spent(st); x += v * dt; if (!rest) slowest = Mathf.Min(slowest, v);
                st = Mathf.Clamp(st + CarryMath.StaminaRate(rest ? 0 : load, v > .3f) * dt, 0, 100); back = Mathf.Clamp(back + BackRules.Rate(rest ? 0 : Pose(it, it.Mass, false, 0, 1 - st / 100).Level, rest ? 0 : load, st / 100, true, rest, v > .3f) * dt, 0, 100); maxBack = Mathf.Max(maxBack, back);
            }
            Ok(x >= 60, $"60 metre bitmedi (dinlenme={rests}) {x:F0}"); Ok(slowest > .15f, "tamamen durdu " + slowest); if (rests) Ok(maxBack < BackRules.Bad && breaks > 0 && breaks < 9, $"dinlenen adam {maxBack:F0} ağrı, {breaks} mola"); else Ok(maxBack > BackRules.Bad, "dinlenmeyenin beli ağrımadı " + maxBack); Console.WriteLine($"60 m, {it.Mass} kg, {(rests ? "dinlenerek" : "dinlenmeden")}: {t:F0} sn, en çok bel ağrısı {maxBack:F0}, {breaks} mola, en yavaş {slowest:F2} m/s");
        }
        Ok(BackRules.Drop(60) > BackRules.Drop(6) && BackRules.Rate(.6f, .2f, 1, true, false, true) < 0, "hafif yük bel ağrıtmaz"); Ok(BackRules.Rate(2, 1, 0, false, false, true) < -5, "eli boşken bel ağrımamalı");
    }

    /// Oyundaki ölçümün aynısı: eşya kucakta ya da yerden kaldırılırken, tek başına ya da iki kişi.
    static Strain Pose(ItemDef d, float mass, bool low, float slope, float tired, bool two = false, int pose = -1)
    {
        if (pose < 0) pose = GripTable.Nearest(Quaternion.identity); var q = GripTable.Pose(pose); var ext = CarryMath.Extents(q, d.Size); float lift = low ? ext.y - LiftMath.Rest(ext) : 0, ahead = Ahead(d, pose, lift); var c = new Vector3(0, LiftMath.Rest(ext) + lift, ahead);
        var h = new[] { 0, 1 }.Select(s => c + q * GripTable.Hold(d, pose, s).Pos).ToArray(); var mid = (h[0] + h[1]) / 2; return new Strain { Up = mass * 9.81f, Reach = two ? mid.z : c.z, Hand = mid.y, Slope = slope, Tired = tired };
    }
    static void Strains()
    {   // Bel yükü: hafif eşya hiçbir anda uyarmaz, ağır eşya yerden kalkarken uyarır; ikinci kişi, omuz ve sırt gerçekten rahatlatır
        Console.WriteLine("bel yükü (1 = güvenli sınır)   düz  yerden  merdiven  iki kişi düz/yerden");
        foreach (var d in ItemCatalog.All.OrderBy(d => d.Mass))
        {
            float m = Mathf.Min(d.Mass, 43); var flat = Pose(d, m, false, 0, 0); var low = Pose(d, m, true, 0, 0); var up = Pose(d, m, false, .6f, 0); var f2 = Pose(d, d.Mass / 2, false, 0, 0, true); var l2 = Pose(d, d.Mass / 2, true, 0, 0, true);
            Console.WriteLine($"  {d.Id,-11} {d.Mass,4} kg  {flat.Level:F2} {low.Level:F2} {up.Level:F2}   {f2.Level:F2} {l2.Level:F2}  {flat.Why()} {low.Why()} {up.Why()} el {flat.Hand:F2}/{low.Hand:F2} uzak {flat.Reach:F2}");
            Ok(up.Level > flat.Level && low.Level > flat.Level, d.Id + " merdiven ve eğilme daha çok zorlamalı"); Ok(f2.Level < flat.Level, d.Id + " iki kişiyle rahatlamalı"); if (d.Mass <= 17) Ok(Mathf.Max(low.Level, up.Level) < Strain.Warn, d.Id + " hafif eşyada uyarı"); if (d.Mass >= 35) Ok(up.Level > Strain.Warn && up.Why() != Cause.None, d.Id + " merdivende uyarı yok");
        }
        var desk = ItemCatalog.Get("desk"); var b = Pose(desk, 35, false, 0, 0); var s = b; s.Hand = .1f; Ok(Pose(ItemCatalog.Get("books"), 24, true, 0, 0).Why() == Cause.Bend, "neden: eğilme"); s = b; s.Reach = .36f; s.Slope = .6f; Ok(s.Why() == Cause.Stairs, "neden: merdiven"); s = b; s.Reach = .36f; s.Twist = 45; Ok(s.Why() == Cause.Twist, "neden: bükülme " + s.Why()); s = b; s.Reach = .36f; s.Across = 380; Ok(s.Why() == Cause.Jam, "neden: sıkışma " + s.Why()); s = b; s.Reach = .36f; s.Hand = 1.8f; Ok(s.Why() == Cause.High, "neden: yüksek"); s = b; s.Reach = .36f; s.Tired = 1; Ok(s.Why() == Cause.Tired, "neden: yorgun " + s.Why());
        s = new Strain { Up = 68 * 9.81f, Reach = .7f, Hand = .3f, Top = 1 }; Ok(s.Level < 1, "makine sırtta güvenli olmalı " + s.Level); Ok(new Strain { Hand = 0, Slope = 1, Tired = 1, Twist = 90 }.Level == 0, "eli boşken bel yükü olmamalı");
        foreach (Cause c in Enum.GetValues(typeof(Cause))) for (int i = 0; i < 16; i++) Ok(Strain.What(c).Length > 5 && Strain.Fix(c, (i & 1) > 0, (i & 2) > 0, (i & 4) > 0, (i & 8) > 0).Length > 5, "bel uyarısı metni");
        // Uyarı: anlık sıçramada çıkmaz, sürerse yarım saniye dolayında çıkar, bırakınca söner
        var heavy = Pose(desk, 35, true, 0, 0); var al = new StrainAlarm(); for (int i = 0; i < 15; i++) al.Step(heavy, .01f); for (int i = 0; i < 200; i++) { al.Step(default, .01f); Ok(!al.On, "kısa sıçramada uyarı"); } int at = 0, starts = 0; for (int i = 1; i <= 300; i++) if (al.Step(heavy, .01f)) { at = i; starts++; } Ok(starts == 1 && at > 30 && at < 90, $"uyarı zamanı {at} {starts}"); for (int i = 0; i < 400; i++) al.Step(default, .01f); Ok(!al.On, "uyarı sönmüyor");
    }

    static void Advice()
    {
        var e = new Vector3(.9f, .4f, .4f); Ok(ContactAdvice.Where(new Vector3(.9f, 0, .1f), e, 0) == Side.Right && ContactAdvice.Where(new Vector3(-.9f, 0, -.2f), e, 0) == Side.Left && ContactAdvice.Where(new Vector3(.2f, 0, .4f), e, 0) == Side.Front && ContactAdvice.Where(new Vector3(.2f, .4f, .4f), e, -1) == Side.Top && ContactAdvice.Where(Vector3.zero, e, 1) == Side.Bottom, "temas yönü");
        foreach (Side s in Enum.GetValues(typeof(Side))) Ok(ContactAdvice.What(s).Length > 5 && ContactAdvice.Fix(s, false).Length > 5 && ContactAdvice.Arrow(s).magnitude == 1, "öneri metni"); foreach (var h in Hostess.All) foreach (Talk t in Enum.GetValues(typeof(Talk))) Ok(h.Line(t, 7).Length > 3 && h.Line(t, -1).Length > 3, h.Id + " cümlesi");
        for (int day = 1; day < 12; day++) { var o = Company.Offers(new Save { Day = day }); Ok(o.Select(c => c.Host).Distinct().Count() == 3, "aynı gün aynı ev sahibi"); if (day == 1) Ok(o[0].Lady.Newlywed, "ilk iş yeni evli kadının evi"); }
    }

    /// Çırağın yolu: kasadan her odaya duvara, dolaba değmeden iner, çıkar, girer; dönüş yolu aynıdır.
    static void Ways()
    {
        int plans = 0; for (int seed = 1; seed < 90; seed++)
        {
            var r = new Rng(seed); var items = Enumerable.Range(0, r.Int(1, 5)).Select(_ => r.Pick(ItemCatalog.All)).ToList(); var p = BuildingPlan.Create(seed, seed % 6, r.Value, items); if (p == null) continue; plans++; var w = new Walkway(p); var from = new Vector3(p.TruckX, BuildingPlan.TruckFloor, p.TruckBack - .3f);
            Ok(w.Steep(new Vector3(p.TruckX, .3f, p.TruckBack + 1.2f)) && !w.Steep(from) && !w.Steep(HostPath.Stand(p, 0)), "eğim"); if (p.Floor > 0) Ok(w.Steep(new Vector3(p.W / 2, .7f, (p.S0 + p.S1) / 2)), "merdiven eğimi");
            var solid = p.Boxes.Where(x => x.Kind == Solid.World && x.Pitch == 0).ToList();
            foreach (var g in p.Spots)
            {
                bool front = g.Pos.z < p.CorrZ; float deep = ItemCatalog.Get(g.Item).Size.z / 2 + .45f; var to = new Vector3(g.Pos.x, p.FloorY, g.Pos.z + (front ? deep : -deep));
                foreach (var path in new[] { w.Path(from, to), w.Path(to, from), w.Path(new Vector3(p.SW / 2, 0, -1), to) })
                {
                    Ok(path.Count > 3 && path.Count < 12 + p.Floor * 4, $"tohum {seed} yol {path.Count}"); for (int i = 1; i < path.Count; i++)
                    {
                        Vector3 a = path[i - 1], b = path[i]; float flat = new Vector2(a.x - b.x, a.z - b.z).magnitude; Ok(Mathf.Abs(a.y - b.y) < flat * .75f + .01f, $"tohum {seed} dik yol {a} {b}"); bool level = Mathf.Abs(a.y - b.y) < .01f;
                        for (float t = 0; t <= 1; t += .05f) { var c = Vector3.Lerp(a, b, t); foreach (var x in solid) if (Overlap(c + Vector3.up * 1.3f, new Vector3(.4f, .7f, .4f), x)) Ok(false, $"tohum {seed} çırak yolu {a}>{b} {x.M} {x.C} {x.S}"); if (level) foreach (var q in p.Decor) if (q.Solid && Mathf.Abs(q.Pos.y - c.y) < .5f) Ok(new Vector2(q.Pos.x - c.x, q.Pos.z - c.z).magnitude > .3f, "çırak yolu dekorda " + q.Model); }
                    }
                }
            }
            Ok(w.Path(from + new Vector3(0, 0, -1), from + new Vector3(0, 0, -.9f)).Count == 1, "yakın yol"); Ok(Mathf.Abs(HostPath.Stand(p, HostPath.Door).z - (p.CorrZ - Walkway.Aside)) > HostPath.Radius + .25f, "kapıda çırak ev sahibine değiyor");
        }
        Console.WriteLine($"çırak {plans} binada yürüdü"); Ok(Helper.Small(ItemCatalog.Get("box")) && !Helper.Small(ItemCatalog.Get("fridge")), "küçük eşya"); for (int i = 0; i < 9; i++) Ok(Helper.Squeezed(i, false).Length > 9 && Helper.Squeezed(i, true).Length > 9, "sıkışma sözü");
    }

    static void Bargains()
    {
        int won = 0, lost = 0; for (int seed = 0; seed < 400; seed++) foreach (float q in new[] { 1f, .8f, .3f }) foreach (int bumps in new[] { 1, 12 }) for (int way = 0; way < 8; way++)
        {
            int full = 40 + seed * 5; var mind = new HostMind(Hostess.All[seed % 5], seed); for (int b = 0; b < bumps; b++) mind.Hit(); var h = new Haggle(full, q, mind, seed); int first = h.Offer; Ok(first < full && first >= full * .6f - 5, $"ilk teklif {first}/{full}"); Ok(h.Line.Length > 20, "pazarlık sözü");
            for (int k = 0; k < 6; k++) { int was = h.Offer; bool open = !h.Done && !h.Last; if ((way >> k % 3 & 1) == 0) { h.Halfway(); Ok(h.Offer >= was, "orta yol düştü"); } else h.Insist(); if (!open) Ok(h.Offer == was, "bitmiş pazarlık değişti"); Ok(h.Offer >= full * .55f - 5 && h.Offer <= full, "teklif sınırı"); if (h.Offer == full) Ok(h.Done, "tam ücrette biter"); }
            Ok(h.Done || h.Last, "pazarlık bitmiyor"); if (h.Offer == full) won++; else lost++; h.Accept(); Ok(h.Done, "kabul"); var res = new JobResult { Total = full }; Company.Agree(res, h.Offer); Ok(res.Total == h.Offer && res.Haggled == h.Offer - full, "pazarlık kasaya");
        }
        Ok(won > 0 && lost > 0, "pazarlık tek sonuçlu"); Console.WriteLine($"pazarlık: {won} tam ücret, {lost} indirim");
        Ok(DamageRules.Look(1) == 0 && DamageRules.Look(.8f) == 1 && DamageRules.Look(.2f) == 2 && !DamageRules.WallHit(1, 50) && DamageRules.WallHit(2, 50), "çizik"); var old = new Save { Version = 1, Language = 0 }; old.Repair(); Ok(old.Language == -1 && old.Version == 2, "dil geçişi"); old.Language = 0; old.Repair(); Ok(old.Language == 0, "Türkçe seçimi kalır");
    }

    /// Her kadının her olay için en az altı ayrı İngilizce sözü var, kadınlar birbirini yinelemiyor, aynı söz arka arkaya gelmiyor.
    static void Voices()
    {
        Ok(Enum.GetValues(typeof(Talk)).Length == HostLines.Kinds, "durum sayısı"); Ok(Hostess.All.Select(h => h.Nature).Distinct().Count() == Hostess.All.Length, "kişilikler ayrı değil"); var seen = new HashSet<string>(); int lines = 0;
        foreach (var h in Hostess.All) foreach (Talk t in Enum.GetValues(typeof(Talk)))
        {
            var en = h.LinesEn[(int)t]; var tr = h.Lines[(int)t]; lines += en.Length; Ok(en.Distinct().Count() >= HostLines.Least, $"{h.Id} {t}: {en.Length} söz"); Ok(tr != null && tr.All(x => x.Length > 3), h.Id + " Türkçe " + t);
            foreach (var x in en) { Ok(x.Length > 3 && x.Length < 105 && x.All(c => c < 128), $"{h.Id} {t}: {x}"); string f = HostMind.Fill(x, "sofa", "living room", "left", "a glass of cold water", "two scratches, one bad fall and nine marks on the walls"); Ok(!f.Contains('{') && !f.Contains("  ") && !char.IsLower(f[0]) && f.Length < 150, "doldurma: " + f); if (!seen.Add(x)) Ok(false, "iki kadın aynı sözü söylüyor: " + x); }
            var m = new HostMind(h, 5); string was = ""; var bag = new HashSet<string>(); for (int i = 0; i < 60; i++) { string x = m.Pick(t); Ok(x != was, "arka arkaya: " + x); was = x; if (i < en.Length) Ok(bag.Add(x), "torba bitmeden yinelendi: " + x); }
        }
        Console.WriteLine($"ev sahipleri: {lines} İngilizce söz");
    }

    /// Hafıza: ilk çizikte uyarır, ikincide hatırlatır, üçüncüde patlar; öfke yavaş geçer; pazarlık o günü yansıtır.
    static void Moods()
    {
        foreach (var h in Hostess.All)
        {
            var sofa = ItemCatalog.Get("sofa"); var box = ItemCatalog.Get("box"); var m = new HostMind(h, 3); Ok(m.Scratched(box, 1) == Talk.Scratch, "ilk çizik"); float a = m.Anger; Ok(m.Scratched(box, 1) == Talk.Again && m.Anger > a, "ikinci çizik"); Ok(m.Scratched(box, 1) == Talk.FedUp && m.Cross, "üçüncüde sabır"); Ok(new HostMind(h, 3).Scratched(sofa, 1) == Talk.Dear && new HostMind(h, 3).Scratched(sofa, 2) == Talk.Wreck, "değerli eşya");
            a = m.Anger; m.Tick(5); Ok(m.Anger > a * .85f, "öfke bir anda geçti"); for (int i = 0; i < 6000; i++) m.Tick(.1f); Ok(m.Anger < .15f && m.Scratches == 3, "öfke geçmedi ya da unuttu"); var v = new HostMind(h, 3); v.Scratched(box, 1); var w = new HostMind(h, 3); w.Scratched(sofa, 1); Ok(w.Anger > v.Anger, "değer fark etmiyor");
            int clean = 0, some = 0, bad = 0; for (int seed = 0; seed < 40; seed++) { clean += new Haggle(1000, 1, new HostMind(h, seed), seed).Offer; var x = new HostMind(h, seed); x.Scratched(box, 1); var g = new Haggle(1000, .9f, x, seed); some += g.Offer; Ok(g.Line.Contains("scratch"), "pazarlık günü anlatmıyor: " + g.Line); var y = new HostMind(h, seed); for (int i = 0; i < 4; i++) y.Scratched(sofa, 1 + i % 2); y.Fell(); y.Hit(); bad += new Haggle(1000, .5f, y, seed).Offer; } Ok(clean > some && some > bad + 2000, $"{h.Id} pazarlık {clean} {some} {bad}"); if (h.Nature != Nature.Haggler) Ok(clean == 40000, "temiz günde tam ücret");
        }
        Ok(Hostess.All.Select(h => { var m = new HostMind(h, 1); m.Scratched(ItemCatalog.Get("tv"), 1); return Mathf.RoundToInt(m.Anger * 1000); }).Distinct().Count() >= 4, "hepsi aynı kızıyor");
    }

    /// Jestler: el hedefe varır, eklem kopmaz, hiçbir karede sıçramaz; yürürken ayaklar tek çizgiye basar.
    static void Gestures(int who)
    {
        var d = HumanData.Load(File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(Here())!, "../../Assets/Hamal/Resources/Humans", Hostess.All[who].Id + ".bytes"))); var act = new Acting { Line = 1 }; var b = new BodyPose(d) { Act = act }; float time = 0, jump = 0; string worst = ""; var prev = new Vector3[2]; int[] w = { d.Index("wrist.L"), d.Index("wrist.R") }; var look = new Vector3(.4f, 1.5f, 3); bool first = true;
        void Run(float sec, string name, Vector3 vel = default, float z = 0) { for (float t = 0; t < sec; t += .016f) { time += .016f; b.Step(new Vector3(0, 0, z + vel.z * t), 0, vel, 0, 0, null, look, _ => 0, time, .016f); for (int s = 0; s < 2; s++) { var q = b.P[w[s]] - new Vector3(0, 0, z + vel.z * t); float m = (q - prev[s]).magnitude / .016f; if (!first && m > jump) { jump = m; worst = name; } prev[s] = q; } first = false; for (int i = 1; i < d.Bones.Length; i++) { int u = d.Parent[i]; Ok(!float.IsNaN(b.P[i].x + b.R[i].w), "NaN " + name); if (u > 0) Ok(Mathf.Abs((b.P[i] - b.P[u]).magnitude - (d.Joint[i] - d.Joint[u]).magnitude) < .004f, $"{name} {d.Bones[i]} koptu"); } } }
        Run(1, "başlangıç"); foreach (Gesture g in Enum.GetValues(typeof(Gesture))) for (int s = 0; s < 3; s++) { if (g == Gesture.Down) continue; var aim = g == Gesture.Hug ? new Vector3(0, 1.3f, .37f) : g == Gesture.Door ? new Vector3(.35f, 1.06f, .3f) : g == Gesture.Push ? new Vector3(0, 1, .5f) : new Vector3(.8f, 1, 1.4f); act.Aim[0] = act.Aim[1] = aim; if (s < 2) act.One(s, g); else act.Both(g); Run(.2f, g + " yarım"); act.Both(Gesture.Down); Run(.15f, g + " vazgeç"); if (s < 2) act.One(s, g); else act.Both(g); act.Hip = s - 1; Run(1.4f, g.ToString()); foreach (int k in new[] { 0, 1 }) if (act.Hand[k] == g) Ok(b.P[w[k]].y > .3f && b.P[w[k]].y < 2, $"{g} eli {b.P[w[k]]}"); }
        act.Both(Gesture.Hip); act.Hip = 1; Run(1.5f, "bel"); foreach (int s in new[] { 0, 1 }) { var e = b.Joint(s == 0 ? "lowerarm01.L" : "lowerarm01.R"); Ok(Mathf.Abs(e.x) > Mathf.Abs(b.P[w[s]].x) + .08f, $"{Hostess.All[who].Id} dirsek açık değil {e} {b.P[w[s]]}"); } var hip = b.Joint("root"); Ok(hip.x > .02f, "ağırlık tek bacağa geçmedi " + hip.x);
        act.Both(Gesture.Down); act.Hip = 0; Run(1, "düz"); float wide = 0; int steps = 0; int[] foot = { d.Index("foot.L"), d.Index("foot.R") }; for (float t = 0; t < 5; t += .016f) { time += .016f; b.Step(new Vector3(0, 0, t * 1.1f), 0, new Vector3(0, 0, 1.1f), 0, 0, null, look, _ => 0, time, .016f); if (t > 1 && b.Strike >= 0) { wide += Mathf.Abs(b.P[foot[0]].x - b.P[foot[1]].x); steps++; } } Ok(steps > 5 && wide / steps < .07f, $"tek çizgi: ayaklar arası {wide / steps * 100:F1} cm");
        Ok(jump < 7, $"{Hostess.All[who].Id} el sıçradı: {jump:F1} m/s {worst}"); Console.WriteLine($"{Hostess.All[who].Id}: en hızlı el {jump:F1} m/s ({worst}), adım çizgisi {wide / steps * 100:F1} cm");
    }

    /// Bütün bir iş günü Unity'siz oynanır: hamal eşya taşır, düşürür, çizer; ev sahibi karşılar, önden gider, tepki verir, yolu kapatmaz.
    static void Days(int part, bool furnished = false)
    {
        int days = 0, leads = 0, first = 0, hugs = 0, fed = 0, clean = 0, adjusted = 0, falls = 0; float blocked = 0, walked = 0, idle = 0, near = 0, inside = 0, talk = 0, total = 0, worst = 0; var poses = new Dictionary<Gesture, float>(); var said = new Dictionary<Talk, int>(); string worstAt = "";
        for (int seed = part * 40; seed < part * 40 + 12; seed++)
        {
            var r = new Rng(seed + 900); var items = Enumerable.Range(0, r.Int(2, 5)).Select(_ => r.Pick(ItemCatalog.All)).ToList(); var p = BuildingPlan.Create(seed, seed % 5, r.Value, items, furnished, furnished ? Dish.Beans : Dish.None); if (p == null) continue; days++; var who = Hostess.All[seed % 5]; var b = new HostBrain(p, who, seed, false); b.Goals.AddRange(p.Spots); string prev = "", tag = $"tohum {seed} {who.Id}"; const float dt = 1 / 30f; float time = 0; var log = new List<(float t, Talk k, string s)>(); bool greeted = false;
            b.Speak = (x, k) => { Ok(x != prev, tag + " aynı söz arka arkaya: " + x); prev = x; Ok(!x.Contains('{'), "eksik söz " + x); log.Add((time, k, x)); said[k] = said.GetValueOrDefault(k) + 1; talk += 1.1f + x.Length * .045f; greeted |= k == Talk.Greet; Ok(greeted, tag + " selamsız konuştu: " + x); }; b.Fed = _ => fed++; HostThing push = null; b.Nudge = t => { push = t; adjusted++; };
            var pl = new Vector3(p.SW - 1.6f, p.FloorY, p.CorrZ - 3); var was = b.Pos; bool hugged = false; float stuck = 0; var nav = new HostNav(p);
            void Tick(Vector3 player)
            {
                time += dt; pl = player; b.Player = pl; b.PlayerHead = pl + Vector3.up * 1.6f; if (b.Carry != null) b.Carry.Pos = pl + Vector3.up; b.Tick(dt); if (push != null) { push.Off = Mathf.MoveTowards(push.Off, 0, dt * .2f); if (push.Off == 0) push = null; }
                Ok(!float.IsNaN(b.Pos.x + b.Yaw + b.Look.x) && HostPath.InFlat(p, b.Pos), $"{tag} daireden çıktı {b.Pos} {b.Doing}"); float v = (b.Pos - was).magnitude / dt; Ok(v < 2.6f || !nav.Free(was), $"{tag} ışınlandı {v:F1} m/s {b.Doing}"); if (!b.Hugging) Ok(nav.Free(nav.Near(b.Pos)) && (nav.Near(b.Pos) - b.Pos).magnitude < .36f, $"{tag} duvarda {b.Pos} {b.Doing}"); was = b.Pos; if (b.Hugging && !hugged) hugs++; hugged = b.Hugging; total += dt;
                if (b.Home) { inside += dt; float g = (b.Pos - pl).magnitude; near += g < 3.6f ? dt : 0; } foreach (int s in new[] { 0, 1 }) poses[b.Act.Hand[s]] = poses.GetValueOrDefault(b.Act.Hand[s]) + dt;
            }
            // Hamal yolda ev sahibine toslarsa bekler; beklediği süre ölçülür
            void Go(List<Vector3> path, float speed) { foreach (var q in path) for (int guard = 0; (q - pl).magnitude > .06f && guard < 1500; guard++) { var d = (q - pl).normalized; var to = b.Pos - pl; to.y = 0; bool stop = to.magnitude < .52f && Vector3.Dot(to.normalized, d) > .6f && !b.Hugging; if (stop) { stuck += dt; blocked += dt; if (stuck > worst) { worst = stuck; worstAt = $"{tag} {b.Doing} {b.Pos}"; } } else stuck = 0; Tick(stop ? pl : pl + d * Mathf.Min(speed * dt, (q - pl).magnitude)); } }
            void Stay(float sec) { for (float t = 0; t < sec; t += dt) { Tick(pl); if (b.Home) { idle += dt; if (b.Walking) walked += dt; } } }
            var door = new Vector3(p.Ax0 + .35f, p.FloorY, p.CorrZ); int scratches = 0; for (int i = 0; i < items.Count; i++)
            {
                var t = new HostThing { Def = items[i], Ext = items[i].Size / 2 }; b.Things.Add(t); b.Carry = t; t.Held = true; if (r.Chance(.35f)) { t.Condition = .8f; scratches++; } bool sound = t.Condition == 1;
                Go(new List<Vector3> { new Vector3(p.SW - 1.2f, p.FloorY, p.CorrZ), door }, .9f); if (i == 0) Stay(1.5f); var goal = p.Spots.First(s => s.Item == t.Def.Id && !b.Things.Any(o => o.Goal == s)); float side = goal.Pos.z < p.CorrZ ? 1 : -1; var front = goal.Pos + new Vector3(0, 0, side * (t.Def.Size.z / 2 + .55f)); front.y = p.FloorY; front = nav.Near(front); var path = nav.Find(pl, front); if (path == null) { b.Carry = null; b.Things.Remove(t); continue; }
                int room = HostNav.Area(goal.Room); leads++; bool there = false; for (int k = 0; k < path.Count; k++) { Go(new List<Vector3> { path[k] }, .9f); if (!there && nav.Area(pl) == room) { there = true; if (nav.Area(b.Pos) == room) first++; } }
                t.Held = false; b.Carry = null; if (r.Chance(.25f)) { int n0 = log.Count; t.Pos = pl + new Vector3(0, t.Ext.y, -side * .8f); b.Dropped(t); falls++; Stay(9); var after = log.Skip(n0).Select(x => x.k).ToList(); Ok(after.Count > 0 && after[0] == Talk.Fall, $"{tag} düşünce önce hamalı sormadı: {string.Join(",", after)}"); sound &= b.Mind.Scratches == 0 || t.Condition == 1; }
                t.Goal = goal; t.Pos = goal.Pos; t.Placed = true; if (r.Chance(.4f)) t.Off = .14f; if (sound) clean++; b.Placed(t, i == items.Count - 1); Stay(15); Ok(DamageRules.Look(t.Condition) == t.Seen, $"{tag} çiziği görmedi {t.Def.Id} {b.Doing}"); Stay(r.Range(0, 25)); var back = nav.Find(pl, door); if (back != null) Go(back, 1.8f); Go(new List<Vector3> { new Vector3(p.SW - 1.2f, p.FloorY, p.CorrZ), new Vector3(p.SW - 1.6f, p.FloorY, p.CorrZ - 3) }, 1.8f); for (float w = 0; w < 14; w += dt) Tick(new Vector3(p.SW / 2, 0, -4 - p.Floor));
            }
            Ok(b.Mind.Scratches == scratches, $"{tag} çizik sayısı {b.Mind.Scratches}/{scratches}"); if (scratches >= 3) Ok(log.Any(x => x.k == Talk.FedUp), tag + " sabrı taşmadı"); Ok(!b.Busy, tag + " bitmiyor " + b.Doing); Ok(b.Door > .9f, "kapı"); if (part == 0 && !furnished && seed == 1 || Environment.GetEnvironmentVariable("GUN") == seed.ToString()) File.WriteAllLines("/tmp/gun" + seed + ".txt", log.Select(x => $"{x.t:F1} {x.k}: {x.s}"));
        }
        Ok(first > leads * .8f, $"önden gitmiyor {first}/{leads}"); Ok(hugs > clean * .5f && fed > clean * .5f, $"sarılma {hugs}, ikram {fed}, temiz {clean}"); Ok(near > inside * .85f, $"hamaldan uzak {near / inside:F2}"); Ok(walked < idle * .4f, $"durmadan yürüyor {walked / idle:F2}"); Ok(worst < 2.5f, $"yolu kapattı {worst:F1} sn {worstAt}"); foreach (var g in new[] { Gesture.Hip, Gesture.Neck, Gesture.Point, Gesture.Palm, Gesture.Door, Gesture.Touch }) Ok(poses.GetValueOrDefault(g) > 1, "hiç yapmadı: " + g);
        Console.WriteLine($"ev sahibi günü {part}{(furnished ? " (döşeli)" : "")}: {days} gün, önden {first}/{leads}, sarılma {hugs}, ikram {fed}, temiz {clean}, düzeltme {adjusted}, düşme {falls}; yolda bekletme toplam {blocked:F1} sn, en uzun {worst:F1} sn ({worstAt}); hamal dururken yürüme %{walked / idle * 100:F0}, yakında %{near / inside * 100:F0}, konuşma %{talk / total * 100:F0}; {string.Join(" ", said.OrderByDescending(x => x.Value).Select(x => x.Key + ":" + x.Value))}");
    }

    /// Yan kamera: açık yerde yandan bakar, duvar varsa boş yöne geçer, asla duvarın içine girmez.
    static void Sides()
    {
        for (int yaw = 0; yaw < 360; yaw += 15) for (int s = 0; s < 2; s++)
        {
            var at = new Vector3(1, .8f, 2); var q = Quaternion.Euler(0, yaw, 0); var d = Quaternion.Inverse(q) * (SideView.Eye(at, yaw, s, false, (a, b, c) => c) - at); Ok(d.x * (s * 2 - 1) > .8f && Mathf.Abs(d.z) < .6f && d.y > 0, "yan görüş " + d);
            for (float wall = .2f; wall < 1.4f; wall += .3f) { var n = q * new Vector3(s * 2 - 1, 0, 0); var e = SideView.Eye(at, yaw, s, false, (a, b, c) => { float k = Vector3.Dot(b, n); return k < .01f ? c : Mathf.Min(c, (wall - Vector3.Dot(a - at, n)) / k); }) - at; Ok(Vector3.Dot(e, n) < Mathf.Max(wall, .3f), "kamera duvarda"); }
        }
    }

    /// Saksının izinli duruşlarında bütün tutma yerleri saksının kendisindedir, yapraklarda değil.
    static void Pot()
    {
        var d = ItemCatalog.Get("plant"); Ok(d.HasHub, "saksı tanımı"); int spots = 0, poses = 0; for (int pose = 0; pose < 24; pose++) { if (!GripRules.Allowed(d, pose)) continue; poses++; for (int s = 0; s < 2; s++) { var l = GripTable.Loaded.Spots(d.Id, pose, s); Ok(l.Length > 0, "saksıda tutma yeri yok " + pose); foreach (var g in l) { spots++; var o = g.H.Pos - d.Hub; Ok(Mathf.Abs(o.x) < d.HubExt.x + .03f && Mathf.Abs(o.y) < d.HubExt.y + .03f && Mathf.Abs(o.z) < d.HubExt.z + .03f, $"yapraktan tutuyor {pose} {o}"); } } }
        Ok(poses >= 8, "saksı duruşu az"); Console.WriteLine($"saksı: {poses} duruş, {spots} tutma yeri");
    }

    /// Ev sahibinin köşeleri ve oda arası yolu duvardan, dolaptan, eşya yerlerinden geçmez.
    static void Hosts(int from)
    {
        int plans = 0; for (int seed = from; seed < from + 75; seed++)
        {
            var r = new Rng(seed); var items = Enumerable.Range(0, r.Int(1, 5)).Select(_ => r.Pick(ItemCatalog.All)).ToList(); var p = BuildingPlan.Create(seed, seed % 6, r.Value, items); if (p == null) continue; plans++; var s = new Vector3(HostPath.Radius * 2, 1.4f, HostPath.Radius * 2);
            void At(Vector3 f, string w) { var c = f + Vector3.up * .9f; foreach (var b in p.Boxes) if (b.Kind == Solid.World && b.Pitch == 0) Ok(!Overlap(c, s, b), $"tohum {seed} ev sahibi {w}: {b.M} {b.C} {b.S}"); foreach (var q in p.Spots) Ok(!Overlap(new Vector3(c.x, q.Pos.y, c.z), new Vector3(s.x, 9, s.z), new Box(q.Pos, ItemCatalog.Get(q.Item).Size, 0, Color.white)), $"tohum {seed} ev sahibi {q.Item} yerinde"); foreach (var q in p.Decor) if (q.Solid && Mathf.Abs(q.Pos.y - f.y) < .5f) Ok(new Vector2(q.Pos.x - f.x, q.Pos.z - f.z).magnitude > .5f, "ev sahibi dekorda " + q.Model); }
            for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) { var path = HostPath.Route(p, a, b); for (int i = 1; i < path.Count; i++) for (float t = 0; t <= 1; t += .1f) { var v = Vector3.Lerp(path[i - 1], path[i], t); Ok(v.x > p.Ax0 + .2f && HostPath.InFlat(p, v), "ev sahibi daireden çıktı"); At(v, $"{a}>{b}"); } }
            for (int a = 0; a < 3; a++) Ok(HostPath.RoomAt(p, HostPath.Stand(p, a)) == a, "ev sahibinin odası " + a); Ok(HostPath.RoomAt(p, HostPath.Stand(p, HostPath.Door)) == -1 && HostPath.AtHome(p, new Vector3(p.SW - .5f, p.FloorY, p.CorrZ)) && !HostPath.AtHome(p, new Vector3(p.SW / 2, 0, -3)), "kapıda bekleme");
            foreach (var q in p.Decor) if (q.Solid) foreach (var o in p.Spots) Ok(!Overlap(q.Pos + Vector3.up * .4f, new Vector3(q.X * 2 + .18f, .8f, q.Z * 2 + .18f), new Box(o.Pos, ItemCatalog.Get(o.Item).Size, 0, Color.white)) , $"tohum {seed} dekor {q.Model} {o.Item} yerinde");
        }
        Console.WriteLine($"ev sahibi {plans} dairede gezdi");
    }

    static string Here([System.Runtime.CompilerServices.CallerFilePath] string p = "") => p;

    static void Items()
    {
        foreach (var d in ItemCatalog.All)
        {
            var m = ItemCatalog.Model(d); Ok(m.Count > 0, d.Id + " model yok");
            Vector3 lo = Vector3.one * 9, hi = -lo;
            foreach (var b in m) { Ok(b.S.x > 0 && b.S.y > 0 && b.S.z > 0, d.Id + " ters parça"); lo = Vector3.Min(lo, b.C - b.S / 2); hi = Vector3.Max(hi, b.C + b.S / 2); }
            Ok((lo + d.Size / 2).magnitude < .03f && (hi - d.Size / 2).magnitude < .03f, $"{d.Id} model kutusu farklı {lo} {hi}");
        }
    }

    static bool Overlap(Vector3 c, Vector3 s, Box b, float eps = .003f)
    { return Mathf.Abs(c.x - b.C.x) < (s.x + b.S.x) / 2 - eps && Mathf.Abs(c.y - b.C.y) < (s.y + b.S.y) / 2 - eps && Mathf.Abs(c.z - b.C.z) < (s.z + b.S.z) / 2 - eps; }

    static void Clear(BuildingPlan p, Vector3 feet, string what)
    {   // karakter kapsülü (yarıçap .27, boy 1.75) sığıyor ve altında zemin var mı
        var c = feet + Vector3.up * 1f; var s = new Vector3(.54f, 1.6f, .54f);
        foreach (var b in p.Boxes) if (b.Kind == Solid.World && b.Pitch == 0) Ok(!Overlap(c, s, b), $"{what} engelli: {b.M} {b.C} {b.S}");
        Ok(p.Boxes.Any(b => b.Kind == Solid.World && Overlap(feet, new Vector3(.1f, .2f, .1f), b)), what + " altında zemin yok " + feet);
    }

    /// Döşeli evler: hiçbir şey üst üste binmez, kapılar ve yeşil yerlerin önü açık kalır, hamal ve ev sahibi her yere yürür, ek görev yerleri bulunur.
    static void Homes(int from)
    {
        int plans = 0, full = 0, asked = 0, found = 0, light = 0, lightFull = 0; var has = new Dictionary<string, int>(); var rooms = new int[4];
        for (int seed = from; seed < from + 60; seed++)
        {
            var r = new Rng(seed * 7 + 3); int count = r.Int(1, 5); var items = Enumerable.Range(0, count).Select(_ => r.Pick(ItemCatalog.All)).ToList(); float tight = r.Value; var bare = BuildingPlan.Create(seed, seed % 6, tight, items); var p = BuildingPlan.Create(seed, seed % 6, tight, items, true, (Dish)(1 + seed % 4)); Ok((bare == null) == (p == null), "döşemek binayı değiştirdi"); if (p == null) continue; plans++; string t = $"döşeli {seed}";
            Ok(bare!.Spots.Select(s => s.Pos).SequenceEqual(p.Spots.Select(s => s.Pos)) && bare.AW == p.AW, t + " eşya yerleri değişti"); var solid = p.Decor.Where(d => d.Home && d.Solid).ToList(); foreach (var m in p.Decor.Where(d => d.Home).Select(d => d.Model).Distinct()) has[m] = has.GetValueOrDefault(m) + 1; for (int i = 0; i < 4; i++) rooms[i] += p.Home.Count[i]; if (p.Home.Score >= Furnisher.Enough) full++; if (count <= 2) { light++; if (p.Home.Score >= Furnisher.Full) lightFull++; }
            Vector3 C(DecorSpec d) => d.Pos + Vector3.up * ItemCatalog.HomeSize(d.Model).y / 2; Vector3 S(DecorSpec d) { var s = ItemCatalog.HomeSize(d.Model); return new Vector3(d.X * 2, s.y, d.Z * 2); }
            foreach (var d in solid)
            {
                Ok(!items.Any(q => q.Id == d.Model), $"{t} taşınan {d.Model} evde zaten var"); Ok(d.Pos.x - d.X > p.Ax0 && d.Pos.x + d.X < p.Ax1 && d.Pos.z - d.Z > 0 && d.Pos.z + d.Z < p.D, $"{t} {d.Model} evin dışında"); foreach (var b in p.Boxes) if (b.Kind == Solid.World && b.Pitch == 0) Ok(!Overlap(C(d) + Vector3.up * .01f, S(d) - Vector3.up * .02f, b), $"{t} {d.Model} {b.M} içinde {b.C}");
                foreach (var q in p.Spots) Ok(!Overlap(C(d), S(d), new Box(q.Pos, ItemCatalog.Get(q.Item).Size + new Vector3(.1f, 0, .1f), 0, Color.white)), $"{t} {d.Model} {q.Item} yerinde"); foreach (var o in solid) if (o != d && !(d.Model == "chair" && o.Model == "roundtable" || o.Model == "chair" && d.Model == "roundtable")) Ok(!Overlap(C(d), S(d), new Box(C(o), S(o), 0, Color.white)), $"{t} {d.Model} ile {o.Model} iç içe");
                if (ItemCatalog.HomeSize(d.Model).y > .95f) foreach (var w in p.Windows) Ok(!(Mathf.Abs(w.Spot.C.x - d.Pos.x) < w.Width / 2 + d.X && Mathf.Abs(w.Spot.C.z - d.Pos.z) < d.Z + .3f), $"{t} {d.Model} pencereyi kapatıyor");
            }
            float lx = p.Ax0 + p.AW * .25f, rx = p.Ax0 + p.AW * .75f; void Room_(Vector3 v, string what) { foreach (var d in solid) Ok(!Overlap(v + Vector3.up, new Vector3(.54f, 2, .54f), new Box(C(d), S(d), 0, Color.white)), $"{t} {what} önünde {d.Model}"); } foreach (float x in new[] { lx, rx }) { Room_(new Vector3(x, p.FloorY, p.FrontDepth - .4f), "kapı"); Room_(new Vector3(x, p.FloorY, p.BackZ + .4f), "kapı"); }
            var nav = new HostNav(p); var door = new Vector3(p.Ax0 + .5f, p.FloorY, p.CorrZ); foreach (var s in p.Spots) { float e = s.Pos.z < p.CorrZ ? 1 : -1; var front = new Vector3(s.Pos.x, p.FloorY, s.Pos.z + e * (ItemCatalog.Get(s.Item).Size.z / 2 + .45f)); Ok(nav.Free(front) && nav.Find(door, front) != null, $"{t} {s.Item} yerine yol yok"); }
            for (int a = 0; a < 3; a++) Ok(nav.Find(HostPath.Stand(p, a), HostPath.Stand(p, (a + 1) % 3)) != null, t + " ev sahibi odaya gidemiyor");
            // Oturma eşyasının ya da yatağın içine kimse adım atmaz: bütün odalarda durulacak yer vardır
            for (int a = 0; a < 4; a++) Ok(nav.Places(a).Count() >= 4, $"{t} oda {a} tıkalı: {nav.Places(a).Count()}");
            var c = new Contract { Seed = seed * 77, Floor = seed % 6, Tight = tight, Day = 6, Items = items }; var es = Errand.For(c, p); asked += 2; found += es.Count; foreach (var e in es) foreach (var s in new[] { e.From, e.To }) { var z = e.Item.Size; bool side = Mathf.Abs(Mathf.Sin(s.Yaw * Mathf.Deg2Rad)) > .5f; if (side) z = new Vector3(z.z, z.y, z.x); foreach (var d in solid) Ok(!Overlap(s.Pos, z, new Box(C(d), S(d), 0, Color.white)), $"{t} rica {e.Item.Id} {d.Model} içinde"); }
        }
        Console.WriteLine($"döşeli {from}: {plans} ev, {full} tanesi yeterince dolu; az eşyalı {light} evin {lightFull} tanesi tam dolu; oda başına büyük parça {string.Join("/", rooms.Select(x => (x / (float)plans).ToString("F1")))}; ek görev {found}/{asked}; {string.Join(" ", has.OrderByDescending(x => x.Value).Select(x => x.Key + ":" + x.Value))}"); Ok(lightFull > light * .7f, "az eşyalı evler boş kaldı"); Ok(found > asked * .7f, "döşeli evde ek görev yeri az");
        foreach (var id in has.Keys) { var m = ItemCatalog.Home(id); var s = ItemCatalog.HomeSize(id); Ok(m.Count > 0 && m.All(b => b.S.x > 0 && b.S.y > 0 && b.S.z > 0), id + " ters parça"); foreach (var b in m) Ok(Mathf.Abs(b.C.x) < s.x / 2 + .06f && Mathf.Abs(b.C.z) < s.z / 2 + .06f && b.C.y - b.S.y / 2 > -s.y / 2 - .02f, id + " ölçüsünden taşıyor " + b.C); }
    }

    /// Buhar: ocaktan çıkar, yükselirken büyür ve söner, tavana girmez, kare atlamaz; açık pencereye doğru akar.
    static void Steam()
    {
        foreach (Dish dish in Enum.GetValues(typeof(Dish)))
        {
            var p = BuildingPlan.Create(11, 1, .3f, new List<ItemDef> { ItemCatalog.Get("box") }, false, dish)!; if (dish == Dish.None) { Ok(p.Steams.Count == 0, "pişmeyen yemek tütüyor"); continue; } Ok(p.Steams.Count == 2 && Cooking.Name(dish).Length > 3, "ocak " + dish); var win = p.KitchenWindow - p.Stove; float top = p.FloorY + BuildingPlan.H - BuildingPlan.Slab, seen = 0, shut = 0, open = 0; int cnt = 0;
            foreach (var s in p.Steams) foreach (float d in new[] { 0f, 1f }) for (int i = 0; i < Cooking.Plume; i++) for (float t = 0; t < 12; t += .05f)
            {
                var a = Cooking.Rise(s, i, t, win, d); var b = Cooking.Rise(s, i, t + .016f, win, d); Ok(a.At.y >= s.Pos.y - .01f && a.At.y < top - .1f && a.Alpha >= 0 && a.Alpha < .86f && a.Size > .05f && a.Size < .75f, $"bulut {dish} {a.At} {a.Alpha}"); if (b.Size >= a.Size) Ok((b.At - a.At).magnitude < .06f, "buhar sıçradı"); else Ok(a.Alpha < .1f && b.Alpha < .12f, $"buhar birden kayboldu {a.Alpha}"); Ok(a.At.x < p.MidX - .3f && a.At.x > p.Ax0 && a.At.z < p.D, "buhar duvarda"); seen = Mathf.Max(seen, a.Alpha); float z = a.At.z; if (d == 0) shut += z; else open += z; cnt++;
            }
            Ok(seen > .1f, "buhar görünmüyor"); Ok(open > shut + cnt * .1f, "açık pencereye akmıyor"); for (int i = 0; i < Cooking.Haze; i++) for (float t = 0; t < 40; t += .2f) { var a = Cooking.Drift(p, i, t, 0); Ok(a.At.x > p.Ax0 + .3f && a.At.x < p.MidX - .3f && a.At.z > p.BackZ + .3f && a.At.z < p.D - .3f && a.Alpha <= .131f, "pus mutfaktan taştı"); }
        }
    }

    /// Bazı işler döşeli, bazılarında yemek pişiyor: hepsi değil, hiçbiri de değil.
    static void HomeOffers()
    {
        int jobs = 0, furn = 0, cook = 0, days = 0; var dishes = new HashSet<Dish>(); var save = new Save(); foreach (var o in Enumerable.Range(1, 24).Select(d => Company.Offers(new Save { Day = d, Xp = d * d * 12 })).Concat(Enumerable.Range(1, Company.Chapters).Select(k => Company.Offers(Company.Trial(save, k, true))))) { days++; jobs += o.Count; furn += o.Count(c => c.Furnished); cook += o.Count(c => c.Dish != Dish.None); foreach (var c in o) { if (c.Dish != Dish.None) dishes.Add(c.Dish); Ok(!(c.Furnished && c.Has(Mod.MoveOut)), "taşınan ev döşeli"); if (c.Furnished) Ok(c.Plan().Home.Score >= Furnisher.Enough, "yarım döşeli ev"); } Ok(o.Count(c => c.Furnished) <= 1 && o.Count(c => c.Dish != Dish.None) == 1, "günün evleri"); }
        Ok(furn > days * .8f, $"döşeli ev az {furn}/{days}"); Ok(dishes.Count == 4, "yemek çeşidi " + dishes.Count); Console.WriteLine($"{jobs} işin {furn} tanesi döşeli evde, {cook} tanesinde yemek pişiyor");
    }

    static void Buildings()
    {
        int made = 0;
        for (int seed = 1; seed <= 150; seed++)
        {
            var r = new Rng(seed); var items = Enumerable.Range(0, r.Int(1, 5)).Select(_ => r.Pick(ItemCatalog.All)).ToList();
            var p = BuildingPlan.Create(seed, seed % 6, r.Value, items); if (p == null) continue; made++;
            Ok(p.AllFit(items), "eşya geçmiyor"); string t = "tohum " + seed;
            foreach (var b in p.Boxes) Ok(b.S.x > 0 && b.S.y > 0 && b.S.z > 0, t + " ters kutu " + b.M + b.S);
            // Rota: sokak → giriş → katlar → daire → her oda
            float xa = p.W / 2, xb = p.W + p.Gap + p.W / 2;
            Clear(p, p.PlayerSpawn, t + " başlangıç"); Clear(p, p.PartnerSpawn, t + " çırak"); Clear(p, new Vector3(p.SW / 2, 0, -.1f), t + " giriş kapısı");
            for (int f = 0; f <= p.Floor; f++)
            {
                float y = f * BuildingPlan.H; Clear(p, new Vector3(xa, y, p.S0 - .4f), t + " kat"); Clear(p, new Vector3(xb, y, p.S0 - .4f), t + " kat sağ");
                if (f < p.Floor)
                { Clear(p, new Vector3(xa, y + 1.4f, p.S1 + .4f), t + " ara sol"); Clear(p, new Vector3(xb, y + 1.4f, p.S1 + .4f), t + " ara sağ");
                  for (int i = 0; i < 8; i++) { Head(p, xa, y + (i + 1) * .175f, p.S0 + (i + .5f) * .28f, t); Head(p, xb, y + 1.4f + (i + 1) * .175f, p.S1 - (i + .5f) * .28f, t); } }
            }
            float Y = p.FloorY; Clear(p, new Vector3(p.SW + .07f, Y, p.CorrZ), t + " daire kapısı");
            for (float x = p.Ax0 + .4f; x < p.Ax1 - .4f; x += .4f) Clear(p, new Vector3(x, Y, p.CorrZ), t + " koridor");
            foreach (float x in new[] { p.Ax0 + p.AW * .25f, p.Ax0 + p.AW * .75f })
            { Clear(p, new Vector3(x, Y, p.FrontDepth + .05f), t + " ön oda kapısı"); Clear(p, new Vector3(x, Y, p.BackZ - .05f), t + " arka oda kapısı"); Clear(p, new Vector3(x, Y, p.BackZ + .7f), t + " arka oda"); }
            foreach (var list in new[] { p.Spots, p.TruckSpots })
            {
                Ok(list.Count == items.Count, "hedef sayısı");
                for (int i = 0; i < list.Count; i++)
                {
                    var s = ItemCatalog.Get(list[i].Item).Size;
                    foreach (var b in p.Boxes) if (b.Kind == Solid.World && b.Pitch == 0) Ok(!Overlap(list[i].Pos, s, b), $"{t} {list[i].Item} {b.M} içinde {b.C}");
                    for (int j = 0; j < i; j++) Ok(!Overlap(list[i].Pos, s, new Box(list[j].Pos, ItemCatalog.Get(list[j].Item).Size, 0, Color.white)), t + " eşyalar üst üste");
                }
            }
            foreach (var s in p.TruckSpots) Ok(p.InTruck(s.Pos), "kasada değil");
        }
        Ok(made > 90, "çok az bina üretildi: " + made); Console.WriteLine(made + "/150 bina üretildi ve gezildi");
    }

    static void Head(BuildingPlan p, float x, float y, float z, string t)
    { foreach (var b in p.Boxes) if (b.Kind == Solid.World && b.Pitch == 0) Ok(!Overlap(new Vector3(x, y + 1.2f, z), new Vector3(.54f, 1.3f, .2f), b), $"{t} merdivende baş payı {b.M} {b.C} {b.S}"); }

    /// Açılan pencereler ve apartman kapısı: yetişilir, bakılan seçilir, kanatlar bir şeye girmez
    static void Openings()
    {
        int windows = 0; float far = 0;
        for (int seed = 1; seed <= 150; seed++)
        {
            var r = new Rng(seed); var items = Enumerable.Range(0, r.Int(1, 5)).Select(_ => r.Pick(ItemCatalog.All)).ToList(); var p = BuildingPlan.Create(seed, seed % 6, r.Value, items); if (p == null) continue; string t = "tohum " + seed;
            Ok(p.Windows.Count == 4 + p.Floor, t + " pencere sayısı " + p.Windows.Count); var all = new List<OpenSpot> { p.Gate }; all.AddRange(p.Windows.Select(w => w.Spot)); windows += p.Windows.Count; var solid = p.Boxes.Where(b => b.Kind == Solid.World && b.Pitch == 0).ToList();
            bool Free(Vector3 f) => !solid.Any(b => Overlap(f + new Vector3(0, .9f, 0), new Vector3(.5f, 1.6f, .5f), b)) && !p.Spots.Any(s => Overlap(f + new Vector3(0, .9f, 0), new Vector3(.5f, 1.6f, .5f), new Box(s.Pos, ItemCatalog.Get(s.Item).Size, 0, Color.white)));
            for (int i = 1; i < all.Count; i++)
            {   // Eşyalar yerindeyken bile önünde durulup yetişilen ve bakınca seçilen bir yer olmalı
                var o = all[i]; var w = p.Windows[i - 1]; float floor = (int)((w.Base.y - .5f) / BuildingPlan.H) * BuildingPlan.H, best = 1e9f;
                for (float x = o.X0 + .3f; x < o.X1 - .25f; x += .1f) for (float z = .3f; z < 2.4f; z += .1f)
                {
                    var f = new Vector3(x, floor, o.Out < 0 ? z : p.D - z); if (!o.Reach(f) || !Free(f)) continue; best = Mathf.Min(best, z); var eye = f + new Vector3(0, 1.62f, 0);
                    Ok(OpenSpot.Pick(all, eye, (o.C - eye).normalized, f, out float d) == i && d >= 0, $"{t} pencere {i} bakınca seçilmiyor {f}"); Ok(!o.Reach(f + new Vector3(0, BuildingPlan.H, 0)) && !o.Reach(f - new Vector3(0, BuildingPlan.H, 0)), t + " başka kattan yetişiyor");
                }
                Ok(best < 9, $"{t} pencere {i} yanına varılamıyor"); if (best < 9) far = Mathf.Max(far, best); Ok(!o.Reach(new Vector3(o.C.x, floor, o.C.z + o.Out * .6f)), t + " dışarıdan yetişiyor"); Ok(!solid.Any(b => Overlap(o.C, o.Half * 2 - new Vector3(.02f, .02f, 0), b)), t + " pencere boşluğu dolu");
                foreach (int s in new[] { -1, 1 }) foreach (var q in w.Placed(s, 1)) { float n = Mathf.Abs(q.C.z - w.Base.z), side = (q.C.x - w.Base.x) * s; Ok((q.C.z - w.Base.z) * o.Out > -.05f && n < w.Width / 2 && side > 0 && side < w.Width / 2, t + " kanat yanlış yöne açılıyor " + q.C); foreach (var b in solid) Ok(!Overlap(q.C, new Vector3(.01f, q.S.y, .01f), b), t + " kanat duvarda " + b.C); }
                foreach (int s in new[] { -1, 1 }) foreach (var q in w.Placed(s, 0)) Ok((q.C.x - w.Base.x) * s > 0 && Mathf.Abs(q.C.z - w.Base.z) < .05f, t + " kapalı kanat yerinde değil");
            }
            // Kapı: iki yandan yetişilir, yan daireden yetişilmez; kanatların döndüğü yer boştur, önünde geri çekilecek yer vardır
            var g = p.Gate; foreach (float z in new[] { -1.4f, .9f }) { var f = new Vector3(p.SW / 2, 0, z); var eye = f + new Vector3(0, 1.62f, 0); Ok(OpenSpot.Pick(all, eye, new Vector3(0, -.1f, z < 0 ? 1 : -1).normalized, f, out _) == 0, t + " kapı seçilmiyor " + z); Clear(p, f, t + " kapı önü " + z); }
            Ok(!g.Reach(new Vector3(p.Ax0 + .3f, 0, .5f)), t + " kapıya duvardan yetişiyor"); Ok(!solid.Any(b => Overlap(new Vector3(g.C.x, 1.15f, g.C.z - g.Half.x / 2), new Vector3(g.Half.x * 2 - .02f, 2, g.Half.x), b)), t + " kapı bir yere çarpıyor");
            Ok(p.Indoors(new Vector3(p.SW / 2, 0, .3f)) && !p.Indoors(new Vector3(p.SW / 2, 0, -.7f)) && !p.Indoors(p.PlayerSpawn) && !p.Indoors(new Vector3(p.SW / 2, 0, p.D + 1)), t + " içerisi-dışarısı");
        }
        Console.WriteLine($"{windows} pencere açılabiliyor, en uzak duruş {far:F1} m");
    }

    static void Economy()
    {
        // Oyuncu gibi: hep ilk/ikinci işi yap, parayı geliştirmeye harca
        var s = new Save(); int bought = 0; var seen = new HashSet<string>();
        for (int day = 0; day < 60; day++)
        {
            var o = Company.Offers(s); Ok(o.Count == 3, $"gün {day}: {o.Count} teklif"); if (o.Count == 0) break;
            var again = Company.Offers(s); Ok(again[0].Seed == o[0].Seed && again[0].Pay == o[0].Pay, "teklif tekrarlanabilir değil");
            foreach (var x in o) foreach (var i in x.Items) { Ok(Company.CanLift(s, i), "kaldırılamaz eşya " + i.Id); seen.Add(i.Id); }
            var c = o[day % o.Count]; var res = Company.Settle(c, c.Items.Select(_ => .9f).ToList(), c.ParTime * .9f);
            Ok(res.Stars == 3 && res.Total > 0, "sonuç"); Company.Apply(s, res);
            foreach (Up u in Enum.GetValues(typeof(Up))) if (Company.Buy(s, u)) bought++;
            Ok(s.Money >= 0, "eksi para");
        }
        Console.WriteLine($"60 gün: ün {s.Rep}, para {s.Money}, {bought} geliştirme, {seen.Count}/{ItemCatalog.All.Count} eşya görüldü");
        Ok(seen.Count == ItemCatalog.All.Count, "hiç gelmeyen eşya: " + string.Join(",", ItemCatalog.All.Where(d => !seen.Contains(d.Id)).Select(d => d.Id)));
        var k = Company.Offers(new Save())[0]; Ok(Company.Settle(k, new List<float>(), 10).Total == 0, "teslimatsız para");
        var broken = new Save { Levels = null, Money = -5 }; broken.Repair(); Ok(broken.Levels.Length == 8 && broken.Money == 0, "kayıt onarımı");
    }

    // Unity'nin fizik döngüsüne denk küçük katı cisim benzetimi (serbest cisim, 100 Hz)
    static void Carry()
    {
        foreach (var d in ItemCatalog.All) foreach (bool team in new[] { false, true })
        {
            var s = new Save(); float strength = team ? 1100 : s.Strength;
            Vector3 ext = d.Size / 2, x = Vector3.zero, v = Vector3.zero, w = Vector3.zero; var q = new Quaternion(0, 0, 0, 1);
            Vector3 I = d.Mass / 12f * new Vector3(d.Size.y * d.Size.y + d.Size.z * d.Size.z, d.Size.x * d.Size.x + d.Size.z * d.Size.z, d.Size.x * d.Size.x + d.Size.y * d.Size.y);
            const float dt = .01f; float maxV = 0;
            for (int i = 0; i < 600; i++)
            {
                Vector3 F = new Vector3(0, -9.81f * d.Mass, 0), T = Vector3.zero, goal = new Vector3(0, Mathf.Min(i * .003f, .3f), 0); int hands = team ? 4 : 2;
                for (int h = 0; h < hands; h++)
                {
                    var g = CarryMath.GripOffset(ext, h % 2 == 0 ? -1 : 1); if (h > 1) g.z = -g.z;
                    var r = q * g; var f = CarryMath.Hand(goal + g, x + r, v + Vector3.Cross(w, r), Vector3.zero, d.Mass / hands, strength / 2); F += f; T += Vector3.Cross(r, f);
                }
                var aa = new Vector3(-q.x, -q.y, -q.z) * 2 * Mathf.Sign(q.w);
                T += CarryMath.Wrist(aa, w, CarryMath.SafeInertia(d.Size, d.Mass), s.Wrist);
                v += F / d.Mass * dt; var inv = new Quaternion(-q.x, -q.y, -q.z, q.w); var tl = inv * T; w += q * new Vector3(tl.x / I.x, tl.y / I.y, tl.z / I.z) * dt;
                x += v * dt; var dq = new Quaternion(w.x * dt / 2, w.y * dt / 2, w.z * dt / 2, 1) * q; float m = Mathf.Sqrt(dq.x * dq.x + dq.y * dq.y + dq.z * dq.z + dq.w * dq.w); q = new Quaternion(dq.x / m, dq.y / m, dq.z / m, dq.w / m);
                if (i > 450) maxV = Mathf.Max(maxV, v.magnitude + w.magnitude);
            }
            float tilt = Mathf.Acos(Mathf.Clamp((q * Vector3.up).y, -1, 1)) * Mathf.Rad2Deg;
            if (team || !d.Team) { Ok(maxV < .05f, $"{d.Id} titriyor ({maxV:F2}) ekip={team}"); Ok(Mathf.Abs(x.y - .3f) < .12f && tilt < 20, $"{d.Id} sarkıyor y={x.y:F2} eğim={tilt:F0} ekip={team}"); }
            else Ok(x.y < .1f, d.Id + " tek kişiyle kalkmamalı");
        }
        Ok(CarryMath.StaminaRate(1, true) < CarryMath.StaminaRate(.5f, true) && CarryMath.StaminaRate(0, false) > 0, "dayanıklılık");
    }

    static void Loads()
    {   // Sıkışan eşya: el hedefi duvarın içinde kalsa da eşya aşağı sarkmaz
        foreach (var d in ItemCatalog.All) { if (d.Team) continue; foreach (float push in new[] { .12f, .2f, .35f }) { float y = 0, v = 0; for (int i = 0; i < 300; i++) { float F = -9.81f * d.Mass; for (int h = 0; h < 2; h++) F += CarryMath.Hand(new Vector3(0, 0, push), new Vector3(0, y, 0), new Vector3(0, v, 0), Vector3.zero, d.Mass / 2, 215).y; v += F / d.Mass * .01f; y += v * .01f; } Ok(y > -.02f, $"{d.Id} duvara dayanınca {-y * 100:F0} cm sarkıyor"); } }
        // Tek kişiye ağır eşya kalkmaz ama sürünür (yerde sürtünme .19)
        foreach (var id in new[] { "washer", "fridge", "wardrobe", "sofa" }) { var d = ItemCatalog.Get(id); float v = 0; for (int i = 0; i < 200; i++) { var f = CarryMath.Hand(new Vector3(0, .3f, .3f), Vector3.zero, new Vector3(0, 0, v), Vector3.zero, d.Mass / 2, 215) * 2; float n0 = d.Mass * 9.81f - f.y; Ok(n0 > 0, id + " tek kişiyle kalkıyor"); v = Mathf.Max(0, v + (f.z - .19f * n0) / d.Mass * .01f); } Ok(v > .1f, id + " sürünmüyor"); }
        // Pay: toplam hep 1; merdivende alttaki çok taşır; güçsüz kişi gücünü aşmaz
        Ok(Mathf.Abs(LoadMath.Share(700, 600, 600, 0, 1.4f, .3f) - .5f) < .001f, "düz yerde eşit pay"); Ok(LoadMath.Share(700, 600, 600, .7f, 1.4f, .3f) > .55f && LoadMath.Share(700, 600, 600, -.7f, 1.4f, .3f) < .45f, "merdivende alttaki çok taşımalı"); int tight = 0;
        foreach (var d in ItemCatalog.All) for (int a = 0; a <= 6; a++) for (int b = 0; b <= 4; b++)
        {
            var s = new Save(); s.Levels[(int)Up.Strength] = a; s.Levels[(int)Up.Partner] = 1; s.Levels[(int)Up.PartnerPower] = b; if (!Company.CanLift(s, d)) continue; float w = d.Mass * 9.81f, k = LoadMath.Share(w, s.Strength, s.PartnerStrength, 0, 1.2f, .3f); Ok(k * w <= s.Strength * 1.001f && (1 - k) * w <= s.PartnerStrength * 1.001f, $"{d.Id} payı gücü aşıyor {k:F2}"); if (k < .499f) { tight++; Hang(d, s, k); }
        }
        Ok(tight > 0, "eşit bölünemeyen iş denenmedi");
        // Çarpma: merkezi duran, dönen kanepenin ucu duvara gerçek hızıyla çarpar; uzaklaşan uç çarpmaz
        var tip = new Vector3(.97f, 0, 0); Ok(Mathf.Abs(LoadMath.Approach(Vector3.zero, new Vector3(0, 2, 0), tip, Vector3.forward) - 1.94f) < .01f, "dönen ucun hızı"); Ok(LoadMath.Approach(Vector3.zero, new Vector3(0, 2, 0), tip, Vector3.back) == 0, "uzaklaşan uç"); Ok(LoadMath.Approach(new Vector3(0, -3, 0), Vector3.zero, tip, Vector3.up) == 3, "düşme hızı");
        Console.WriteLine($"taşıma: eşit bölünemeyen {tight} ekipte eşya kalkıyor");
    }
    /// İki kişi, paylar eşit değil: uçlardan tutulan katı cisim kalkmalı ve düz durmalı.
    static void Hang(ItemDef d, Save s, float part)
    {
        Vector3 ext = d.Size / 2; float y = 0, v = 0, a = 0, w = 0, len = Mathf.Max(.1f, ext.z - Mathf.Min(ext.z, .34f)), I = d.Mass / 12 * (d.Size.y * d.Size.y + d.Size.z * d.Size.z);
        for (int i = 0; i < 800; i++)
        {
            float goal = Mathf.Min(i * .003f, .3f), F = -9.81f * d.Mass, T = 0; for (int h = 0; h < 2; h++) { float m = h == 0 ? 1 : -1, f = CarryMath.Hand(new Vector3(0, goal, 0), new Vector3(0, y + m * len * Mathf.Sin(a), 0), new Vector3(0, v + m * len * w, 0), Vector3.zero, d.Mass * (h == 0 ? part : 1 - part) / 2, (h == 0 ? s.Strength : s.PartnerStrength) / 2).y * 2; F += f; T += m * len * f; }
            T += Mathf.Clamp(CarryMath.SafeInertia(d.Size, d.Mass) * (-100 * Mathf.Clamp(a, -.8f, .8f) - 20 * w), -s.Wrist, s.Wrist); v += F / d.Mass * .01f; y += v * .01f; w += T / I * .01f; a += w * .01f;
        }
        Ok(y > .2f && Mathf.Abs(a) < .2f, $"{d.Id} iki kişiyle kalkmıyor: {y:F2} m, eğim {a * 57:F0}° (güç {s.Strength}+{s.PartnerStrength}, pay {part:F2})");
    }

    static void Damage()
    {
        var tv = ItemCatalog.Get("tv"); var sofa = ItemCatalog.Get("sofa");
        Ok(DamageRules.Hit(tv, .4f, 1, 1) == 0, "hafif temas zararsız"); Ok(DamageRules.Hit(tv, 2, 1, 1) > DamageRules.Hit(tv, 2, 0, 1), "ekran kırılgan");
        Ok(DamageRules.Hit(tv, 2, 0, 1) > DamageRules.Hit(sofa, 2, 0, 1) * 5, "tv koltuktan kırılgan"); Ok(DamageRules.Hit(tv, 2, 0, .5f) < DamageRules.Hit(tv, 2, 0, 1), "battaniye");
        Ok(DamageRules.Tilt(ItemCatalog.Get("fridge"), 0, 1) > 0 && DamageRules.Tilt(sofa, 0, 1) == 0, "yatırma");
    }

    // Oyunun gerçek ağlarını önizleme aracına yazar: meshes.bin (float32) + meshes.json
    static void Dump(string dir)
    {
        Directory.CreateDirectory(dir); var items = (Environment.GetEnvironmentVariable("EV") ?? "wardrobe,fridge,washer,sofa,armchair,nightstand,roundtable,stool").Split(',').Select(ItemCatalog.Get).ToList();
        var p = BuildingPlan.Create(7, 2, .4f, items, Environment.GetEnvironmentVariable("EV") != null, (Dish)int.Parse(Environment.GetEnvironmentVariable("YEMEK") ?? "0")) ?? throw new Exception("plan yok"); var js = new List<string>(); using var bin = new BinaryWriter(File.Create(Path.Combine(dir, "meshes.bin"))); int at = 0, tris = 0;
        void Put(string name, int mat, MeshKit k)
        {
            js.Add($"{{\"n\":\"{name}\",\"m\":{mat},\"v\":{k.V.Count},\"t\":{k.T.Count},\"o\":{at}}}"); tris += k.T.Count / 3;
            foreach (var v in k.V) { bin.Write(v.x); bin.Write(v.y); bin.Write(v.z); } foreach (var v in k.N) { bin.Write(v.x); bin.Write(v.y); bin.Write(v.z); } foreach (var c in k.Col) { bin.Write(c.r); bin.Write(c.g); bin.Write(c.b); } foreach (int t in k.T) bin.Write(t); at += (k.V.Count * 9 + k.T.Count) * 4;
        }
        float.TryParse(Environment.GetEnvironmentVariable("ACIK"), out float ajar); // ACIK=1: pencereler açık çizilir
        foreach (var w in p.Windows) foreach (int s in new[] { -1, 1 }) p.Boxes.AddRange(w.Placed(s, ajar));
        foreach (var g in MeshKit.Group(p.Boxes, .006f)) Put("level", (int)g.Key, g.Value); foreach (var g in MeshKit.Group(p.LitWindows, 0)) Put("lit", (int)g.Key, g.Value); int level = tris;
        foreach (var d in ItemCatalog.All) { if (d.Art) continue; int t0 = tris; foreach (var g in MeshKit.Group(ItemCatalog.Model(d), .006f)) Put("item:" + d.Id, (int)g.Key, g.Value); if (tris - t0 > 40000) Console.WriteLine($"{d.Id} ağır: {tris - t0}"); }
        foreach (var (name, slump, hits) in new[] { ("ezik1", .06f, 1), ("ezik2", .22f, 2), ("ezik3", .5f, 3) })
        {
            var half = ItemCatalog.Get("box").Size / 2; var parts = MeshKit.Group(ItemCatalog.Model(ItemCatalog.Get("box")), .012f); foreach (var g in parts) { var k = g.Value; Dent.Subdivide(k.V, k.N, k.Col, k.T, .035f); Dent.Slump(k.V, half, slump, 3); for (int i = 0; i < hits; i++) Dent.Hit(k.V, new Vector3((i % 2 * 2 - 1) * half.x, (i == 1 ? 1 : -1) * half.y, half.z), new Vector3(-(i % 2 * 2 - 1), i == 1 ? -1 : 1, -1).normalized, .24f + .05f * i, .06f + .02f * i, i + 4); Dent.Normals(k.V, k.N, k.T); Put("item:" + name, (int)g.Key, k); }
        }
        foreach (var id in p.Decor.Where(d => d.Home).Select(d => d.Model).Distinct()) if (!(ItemCatalog.Get(id)?.Art ?? false)) foreach (var g in MeshKit.Group(ItemCatalog.Home(id), .006f)) Put("item:ev-" + id, (int)g.Key, g.Value);
        var mod = new List<string>(); foreach (var f in Directory.GetFiles(Path.Combine(dir, "../../../Assets/Hamal/Resources/Models"), "*.bytes"))
        {
            string id = Path.GetFileNameWithoutExtension(f); var m = ModelData.Load(File.ReadAllBytes(f)); var it = ItemCatalog.Get(id); if (it != null) m.Fit(it.Size); int pi = 0;
            foreach (var q in m.Parts) { mod.Add($"{{\"n\":\"{id}\",\"i\":{pi++},\"cut\":{(q.Cut ? 1 : 0)},\"nm\":{(q.Bumps ? 1 : 0)},\"orm\":{(q.Orm ? 1 : 0)},\"h\":{m.Size.y},\"v\":{q.V.Length},\"t\":{q.T.Length},\"o\":{at}}}"); foreach (var v in q.V) { bin.Write(v.x); bin.Write(v.y); bin.Write(v.z); } foreach (var v in q.N) { bin.Write(v.x); bin.Write(v.y); bin.Write(v.z); } foreach (var v in q.Uv) { bin.Write(v.x); bin.Write(v.y); } foreach (int t in q.T) bin.Write(t); at += (q.V.Length * 8 + q.T.Length) * 4; }
        }
        string decor = string.Join(",", p.Decor.Select(q => $"[\"{(q.Home && !(ItemCatalog.Get(q.Model)?.Art ?? false) ? "ev-" : "")}{q.Model}\",{q.Pos.x},{q.Pos.y},{q.Pos.z},{q.Yaw},{q.Scale},{(q.Home ? ItemCatalog.HomeSize(q.Model).y : 0)}]"));
        // İnsanlar: oyundaki duruş koduyla pozlanır, köşeler burada iskeletle taşınır
        var hum = new List<string>(); var res = Environment.GetEnvironmentVariable("HUMANS") ?? Path.Combine(dir, "../../../Assets/Hamal/Resources/Humans"); var women = Directory.GetFiles(res, "*.bytes").Select(f => Path.GetFileNameWithoutExtension(f)!).Where(n => n != "usta" && n != "cirak").OrderBy(n => n).ToArray(); void Human(string label, string who, Func<BodyPose, BodyPose> pose, float strain = 0)
        {
            var d = HumanData.Load(File.ReadAllBytes(Path.Combine(res, who + ".bytes"))); var h = pose(new BodyPose(d));
            foreach (var q in d.Parts)
            {
                hum.Add($"{{\"n\":\"{label}\",\"w\":\"{who}\",\"p\":\"{q.Name}\",\"v\":{q.V.Length},\"t\":{q.T.Length},\"o\":{at}}}"); var V = new Vector3[q.V.Length]; var N = new Vector3[V.Length];
                for (int i = 0; i < V.Length; i++) { var v0 = q.V[i]; if (q.Morph.Length > 1) v0 += q.Morph[1][i] * strain; for (int c = 0; c < 4; c++) { float w = q.Weight[i * 4 + c] / 255f; if (w == 0) continue; int b = q.Bone[i * 4 + c]; V[i] += (h.P[b] + h.R[b] * (v0 - d.Joint[b])) * w; N[i] += h.R[b] * q.N[i] * w; } }
                foreach (var v in V) { bin.Write(v.x); bin.Write(v.y); bin.Write(v.z); } foreach (var v in N) { bin.Write(v.x); bin.Write(v.y); bin.Write(v.z); } foreach (var v in q.Uv) { bin.Write(v.x); bin.Write(v.y); } foreach (int t in q.T) bin.Write(t); at += (V.Length * 8 + q.T.Length) * 4;
            }
        }
        BodyPose Run(BodyPose h, Vector3 vel, HandHold[] hands, float load, int steps, Vector3 look, float yaw = 0) { for (int i = 0; i < steps; i++) h.Step(vel * (i * .016f - steps * .016f), yaw, vel, load, 0, hands, look, _ => 0, i * .016f, .016f); return h; }
        HandHold[] Hold(string id, Vector3 pos, Quaternion rot) { int k = GripTable.Nearest(rot); return new[] { 0, 1 }.Select(s => GripTable.Hold(ItemCatalog.Get(id), k, s).Turn(rot, pos)).ToArray(); }
        foreach (int k in Enumerable.Range(0, 8)) { Human("adim" + k, "usta", h => Run(h, new Vector3(0, 0, 1.6f), null, 0, 120 + k * 7, new Vector3(0, 1.6f, 9))); Human("yuk" + k, "usta", h => Run(h, new Vector3(0, 0, .8f), Hold("box", new Vector3(0, 1.0f, Ahead(ItemCatalog.Get("box"))), Quaternion.identity), .4f, 120 + k * 8, new Vector3(0, 1.6f, 9))); }
        Human("dinlen", "usta", h => { h.Stoop = true; for (int i = 0; i < 60; i++) h.Step(Vector3.zero, 0, Vector3.zero, 0, .9f, h.Knees(Vector3.zero, 0), new Vector3(0, .6f, 3), _ => 0, i * .016f, .016f); return h; });
        foreach (var who in new[] { "usta", "cirak" }) { var fwd = new Vector3(0, 1.6f, 5); Human(who, who, h => Run(h, default, null, 0, 40, fwd)); Human(who + "-yuru", who, h => Run(h, new Vector3(0, 0, 1.4f), null, 0, 71, fwd)); }
        foreach (var who in women) Human(who, who, h => Run(h, default, null, 0, 40, new Vector3(0, 1.5f, 5)));
        string carry = ""; foreach (var (id, who, lift, load) in new[] { ("washer", "usta", 0f, .9f), ("sofa", "cirak", 0f, .7f), ("box", "cirak", 0f, .2f), ("wardrobe", "usta", 0f, .9f), ("nightstand", "usta", -.55f, .3f), ("books", "usta", -.86f, .3f) }) { var e = ItemCatalog.Get(id).Size / 2; float y = LiftMath.Rest(e) + lift, z = Ahead(ItemCatalog.Get(id), -1, lift); var pos = new Vector3(0, y, z); Human("tasi-" + id, who, h => Run(h, new Vector3(0, 0, .8f), Hold(id, pos, Quaternion.identity), load, 55, new Vector3(.4f, 1.3f, 4)), load); carry += $"{(carry == "" ? "" : ",")}\"{id}\":[{y},{z}]"; }
        void Held(string label, ItemDef it, int k, float lift) { var q = k < 0 ? Quaternion.identity : GripTable.Pose(k); var e = CarryMath.Extents(q, it.Size); float y = LiftMath.Rest(e) + lift; var pos = new Vector3(GripRules.Aside(it, q), y, Ahead(it, k, lift)); Human("tasi-" + label, "usta", h => Run(h, default, Hold(it.Id, pos, q), .4f, 60, new Vector3(0, 1.4f, 4)), .3f); carry += $",\"{label}\":[{y},{pos.z},{q.x},{q.y},{q.z},{q.w},\"{it.Id}\",{pos.x}]"; }
        for (int k = 0; k < GripTable.Poses; k++) if (GripRules.Allowed(ItemCatalog.Get("plant"), k)) Held("saksi" + k, ItemCatalog.Get("plant"), k, 0);
        for (int k = 0; k <= 5; k++)
        {
            var it = ItemCatalog.Get("washer"); float u = Mathf.Max(0, k - 1) / 4f; var e = it.Size / 2; var lie = new BodyPose(HumanData.Load(File.ReadAllBytes(Path.Combine(res, "usta.bytes")))); var f = BackCarry.At(u, e, it.Mass, lie.HipY, 0); var q = Quaternion.Euler(f.Tilt, 0, 0); if (k == 0) { f.Crouch = f.Lean = 0; }
            Human("tasi-sirt" + k, "usta", h => { h.Haul = 1; h.HaulCrouch = f.Crouch; h.HaulLean = f.Lean; return Run(h, k == 5 ? new Vector3(0, 0, .8f) : default, k == 0 ? null : new[] { 0, 1 }.Select(s => BackCarry.Hold(u, e, s).Turn(q, f.Item)).ToArray(), .6f, 75, new Vector3(0, 1.4f, 5)); }, k > 1 ? .7f : 0); carry += $",\"sirt{k}\":[{f.Item.y},{f.Item.z},{q.x},{q.y},{q.z},{q.w},\"washer\"]";
        }
        foreach (var id in new[] { "vase", "box", "books", "armchair", "washer" }) { var it = ItemCatalog.Get(id); var e = it.Size / 2; var pos = new Vector3(0, LiftMath.Rest(e), Ahead(it)); Human("tasi-denge-" + id, "usta", h => { h.Counter = Balance.Front(it.Mass, pos.z); return Run(h, default, Hold(id, pos, Quaternion.identity), Mathf.Clamp01(it.Mass / 44), 60, new Vector3(0, 1.4f, 5)); }, Mathf.Clamp01(it.Mass / 60)); carry += $",\"denge-{id}\":[{pos.y},{pos.z},0,0,0,1,\"{id}\"]"; }
        foreach (var id in OnShoulder) for (int n = 0; n < 4; n++)
        {
            var it = ItemCatalog.Get(id); var l = GripTable.Loaded.Shoulders(id).Where(k => k.Side == (n < 3 ? 1 : 0)).ToList(); if (l.Count == 0) continue; var o = l[Math.Min(l.Count - 1, n < 3 ? n : 0)]; var q = GripTable.Pose(o.Pose); var hh = new HandHold[2]; hh[o.Side] = o.H.Turn(q, o.At);
            Human($"tasi-omuz{n}-{id}", "usta", h => { h.Free[1 - o.Side] = true; h.Peek = new Vector2((o.Side == 1 ? -1 : 1) * Balance.Side(it.Mass), 0); return Run(h, n == 1 ? new Vector3(0, 0, 1.1f) : default, hh, .3f, 70, new Vector3(0, 1.5f, 6)); }); carry += $",\"omuz{n}-{id}\":[{o.At.y},{o.At.z},{q.x},{q.y},{q.z},{q.w},\"{id}\",{o.At.x}]";
        }
        // Ev sahibinin duruşları (jest-*) ve tek çizgi yürüyüşü (cizgi*)
        BodyPose Play(BodyPose h, Action<Acting> set, Vector3 vel = default, int steps = 90, Vector3? look = null, Vector3 at = default, float yaw = 0) { h.Act = new Acting { Line = 1 }; set(h.Act); for (int i = 0; i < steps; i++) h.Step(at + vel * ((i - steps) * .016f), yaw, vel, 0, 0, null, look ?? new Vector3(.3f, 1.5f, 4), _ => 0, i * .016f, .016f); return h; }
        void Pose(string label, string who, Action<Acting> set) => Human("jest-" + label, who, h => Play(h, set)); var aim = new Vector3(.75f, .9f, 1.6f); void Aim(Acting q, Vector3 v) { q.Aim[0] = q.Aim[1] = v; }
        Pose("bel2", "elif", q => q.Both(Gesture.Hip)); Pose("bel1", "elif", q => { q.One(0, Gesture.Hip); q.Hip = -1; }); Pose("duz", "elif", q => { }); Pose("agirlik", "elif", q => { q.Hip = 1; q.Tilt = 5; }); Pose("boyun", "elif", q => { q.One(1, Gesture.Neck); q.Hip = -1; }); Pose("onde", "elif", q => q.Both(Gesture.Clasp));
        Pose("goster", "nermin", q => { q.One(1, Gesture.Point, Gesture.Hip); Aim(q, aim); }); Pose("buyur", "nermin", q => { q.One(1, Gesture.Palm); Aim(q, aim); }); Pose("agiz", "nermin", q => q.One(1, Gesture.Mouth)); Pose("gergin", "nermin", q => q.Both(Gesture.Chest)); Pose("kalp", "nermin", q => q.One(1, Gesture.Heart)); Pose("nebu", "nermin", q => q.Both(Gesture.Shrug));
        Pose("egil", "ayla", q => { q.One(1, Gesture.Touch, Gesture.Knee); q.Bow = 40; q.Knee = .16f; Aim(q, new Vector3(.15f, .5f, .75f)); }); Pose("bardak", "ayla", q => { q.One(1, Gesture.Offer); Aim(q, new Vector3(0, 1.1f, 1)); }); Pose("tabak", "ayla", q => { q.One(1, Gesture.Plate); Aim(q, new Vector3(0, 1.1f, 1)); }); Pose("salla", "ayla", q => q.One(1, Gesture.Wave)); Pose("it", "ayla", q => { q.Both(Gesture.Push); Aim(q, new Vector3(0, 1, .6f)); }); Pose("ic", "ayla", q => { q.Slouch = 1; q.Nod = 9; });
        foreach (var w in new[] { "elif", "pelin", "ayla", "nermin", "muzeyyen" }) { Human("sar-" + w, w, h => Play(h, q => { q.Both(Gesture.Hug); Aim(q, new Vector3(0, 1.3f, .37f)); q.Tilt = 14; }, look: new Vector3(0, 1.5f, .4f))); Human("sar-" + w, "usta", h => { for (int i = 0; i < 40; i++) h.Step(new Vector3(0, 0, .37f), 180, default, 0, 0, null, new Vector3(0, 1.5f, -3), _ => 0, i * .016f, .016f); return h; }); Pose("bel-" + w, w, q => { q.Both(Gesture.Hip); q.Hip = 1; }); Pose("boyun-" + w, w, q => { q.One(1, Gesture.Neck, Gesture.Hip); q.Hip = -1; }); }
        foreach (int k in Enumerable.Range(0, 6)) Human("cizgi" + k, "elif", h => Play(h, q => { }, new Vector3(0, 0, 1.15f), 120 + k * 9));
        string tut = Environment.GetEnvironmentVariable("TUT") ?? ""; if (tut != "") foreach (var it in ItemCatalog.All) { int k = int.Parse(tut); Held($"t{k}-{it.Id}", it, k == 0 ? -1 : k, 0); }
        var puffs = new List<Puff>(); var grey = new List<float>(); foreach (var q in p.Steams) for (int i = 0; i < Cooking.Plume; i++) { puffs.Add(Cooking.Rise(q, i, 20, p.KitchenWindow - p.Stove, ajar)); grey.Add(q.Smoke); } if (p.Dish != Dish.None) for (int i = 0; i < Cooking.Haze; i++) puffs.Add(Cooking.Drift(p, i, 20, ajar));
        string spots = string.Join(",", p.Spots.Concat(p.TruckSpots).Select(s => $"[\"{s.Item}\",{s.Pos.x},{s.Pos.y},{s.Pos.z},{s.Yaw}]"));
        File.WriteAllText(Path.Combine(dir, "meshes.json"), $"{{\"SW\":{p.SW},\"S0\":{p.S0},\"D\":{p.D},\"Y\":{p.FloorY},\"Ax0\":{p.Ax0},\"Ax1\":{p.Ax1},\"MidX\":{p.MidX},\"CorrZ\":{p.CorrZ},\"BackZ\":{p.BackZ},\"posts\":[{string.Join(",", p.LampPosts.Select(q => $"[{q.x},{q.y},{q.z}]"))}],\"lamps\":[{string.Join(",", p.Lamps.Select(q => $"[{q.Pos.x},{q.Pos.y},{q.Pos.z}]"))}],\"spots\":[{spots}],\"women\":[{string.Join(",", women.Select(n => $"\"{n}\""))}],\"carry\":{{{carry}}},\"models\":[{string.Join(",", mod)}],\"decor\":[{decor}],\"puffs\":[{string.Join(",", puffs.Select((q, i) => $"[{q.At.x},{q.At.y},{q.At.z},{q.Size},{q.Alpha},{q.Spin},{(i < grey.Count ? grey[i] : .4f)}]"))}],\"humans\":[{string.Join(",", hum)}],\"meshes\":[{string.Join(",", js)}]}}");
        Console.WriteLine($"üçgen: sahne {level:N0}, toplam {tris:N0}");
    }
}
