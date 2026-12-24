using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Hamal.Core;
using UnityEngine;

// Unity açmadan çalışır:  dotnet run      (önizleme verisi için: dotnet run -- dump klasör)
static class Tests
{
    static int n, bad;
    static void Ok(bool c, string m) { n++; if (!c) { bad++; if (bad < 40) Console.WriteLine("HATA " + m); } }

    static int Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (a.Length > 1 && a[0] == "dump") { Dump(a[1]); return 0; }
        Items(); Buildings(); Economy(); Carry(); Damage(); People();
        Console.WriteLine($"{n - bad}/{n} kontrol geçti"); return bad == 0 ? 0 : 1;
    }

    static void People()
    {   // İskelet: eller tuttuğu yere değer, basan ayak kaymaz ve yere gömülmez, eklemler kopmaz
        string dir = Path.Combine(Path.GetDirectoryName(Here())!, "../../Assets/Hamal/Resources/Humans"); float worst = 0, slip = 0; int steps = 0;
        foreach (var who in new[] { "usta", "cirak" })
        {
            var d = HumanData.Load(File.ReadAllBytes(Path.Combine(dir, who + ".bytes"))); foreach (var p in d.Parts) { Ok(p.T.All(i => i >= 0 && i < p.V.Length) && p.Bone.All(b => b < d.Bones.Length), who + " bozuk ağ " + p.Name); for (int i = 0; i < p.V.Length; i++) Ok(p.Weight[i * 4] + p.Weight[i * 4 + 1] + p.Weight[i * 4 + 2] + p.Weight[i * 4 + 3] == 255, who + " ağırlık"); }
            foreach (var it in ItemCatalog.All) foreach (float up in new[] { 0f, .3f }) foreach (float speed in new[] { 0f, .9f })
            {
                var pose = new BodyPose(d); var ext = it.Size / 2; float y = Mathf.Max(ext.y + .14f, .9f + Mathf.Min(ext.y * .35f, .3f)) + up * .5f, z = 0; float[] prev = new float[2], lowest = { 9, 9 }; int foot0 = d.Index("foot.L"), foot1 = d.Index("foot.R"); Vector3 a0 = default, a1 = default;
                for (int f = 0; f < 150; f++)
                {
                    z += speed * .016f; var at = new Vector3(0, y, z + .36f + ext.z); var hold = new[] { -1, 1 }.Select(s => CarryMath.Hold(ext, s).Turn(Quaternion.identity, at)).ToArray(); pose.Step(new Vector3(0, 0, z), 0, new Vector3(0, 0, speed), .5f, 0, hold, new Vector3(0, 1.4f, z + 4), _ => 0, f * .016f, .016f);
                    for (int i = 0; i < d.Bones.Length; i++) { int q = d.Parent[i]; Ok(!float.IsNaN(pose.P[i].x + pose.R[i].w), "NaN duruş"); if (q > 0) Ok(Mathf.Abs((pose.P[i] - pose.P[q]).magnitude - (d.Joint[i] - d.Joint[q]).magnitude) < .004f, $"{who} {d.Bones[i]} koptu"); }
                    Vector3 b0 = pose.P[foot0], b1 = pose.P[foot1]; if (f > 60) { slip += Mathf.Min((b0 - a0).magnitude, (b1 - a1).magnitude); steps++; Ok(Mathf.Min(b0.y, b1.y) > d.Joint[foot0].y - .02f, who + " ayağı yere gömüldü"); } a0 = b0; a1 = b1;
                }
                for (int s = 0; s < 2; s++) { string e = s == 0 ? ".L" : ".R"; var h = CarryMath.Hold(ext, s * 2 - 1).Turn(Quaternion.identity, new Vector3(0, y, z + .36f + ext.z)); int w = d.Index("wrist" + e), m = d.Index("finger3-1" + e); var palm = Vector3.Lerp(pose.P[w], pose.P[m], .78f); float gap = (palm + h.Palm * .026f - h.Pos).magnitude; if (gap > worst) worst = gap; Ok(gap < .09f, $"{who} eli {it.Id} eşyasına yetişmiyor: {gap:F2} m (kaldırma {up})"); }
            }
        }
        Console.WriteLine($"insanlar: en kötü el açığı {worst * 100:F1} cm, basan ayak kare başına ortalama {slip / steps * 1000:F1} mm kayıyor");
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

    static void Economy()
    {
        // Oyuncu gibi: hep ilk/ikinci işi yap, parayı geliştirmeye harca
        var s = new Save(); int bought = 0; var seen = new HashSet<string>();
        for (int day = 0; day < 60; day++)
        {
            var o = Company.Offers(s); Ok(o.Count == 3, $"gün {day}: {o.Count} teklif"); if (o.Count == 0) break;
            var again = Company.Offers(s); Ok(again[0].Seed == o[0].Seed && again[0].Pay == o[0].Pay, "teklif tekrarlanabilir değil");
            foreach (var x in o) foreach (var i in x.Items) { Ok(Company.CanLift(s, i), "kaldırılamaz eşya " + i.Id); seen.Add(i.Id); }
            var c = o[day % o.Count]; var res = Company.Settle(c, c.Items.Select(_ => .9f).ToList(), c.ParTime * .9f, 10);
            Ok(res.Stars == 3 && res.Total > 0, "sonuç"); Company.Apply(s, res);
            foreach (Up u in Enum.GetValues(typeof(Up))) if (Company.Buy(s, u)) bought++;
            Ok(s.Money >= 0, "eksi para");
        }
        Console.WriteLine($"60 gün: ün {s.Rep}, para {s.Money}, {bought} geliştirme, {seen.Count}/{ItemCatalog.All.Count} eşya görüldü");
        Ok(seen.Count == ItemCatalog.All.Count, "hiç gelmeyen eşya: " + string.Join(",", ItemCatalog.All.Where(d => !seen.Contains(d.Id)).Select(d => d.Id)));
        var k = Company.Offers(new Save())[0]; Ok(Company.Settle(k, new List<float>(), 10, 0).Total == 0, "teslimatsız para");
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
        Directory.CreateDirectory(dir); var items = new[] { "wardrobe", "fridge", "washer", "sofa", "tv", "nightstand" }.Select(ItemCatalog.Get).ToList();
        var p = BuildingPlan.Create(7, 2, .4f, items) ?? throw new Exception("plan yok"); var js = new List<string>(); using var bin = new BinaryWriter(File.Create(Path.Combine(dir, "meshes.bin"))); int at = 0, tris = 0;
        void Put(string name, int mat, MeshKit k)
        {
            js.Add($"{{\"n\":\"{name}\",\"m\":{mat},\"v\":{k.V.Count},\"t\":{k.T.Count},\"o\":{at}}}"); tris += k.T.Count / 3;
            foreach (var v in k.V) { bin.Write(v.x); bin.Write(v.y); bin.Write(v.z); } foreach (var v in k.N) { bin.Write(v.x); bin.Write(v.y); bin.Write(v.z); } foreach (var c in k.Col) { bin.Write(c.r); bin.Write(c.g); bin.Write(c.b); } foreach (int t in k.T) bin.Write(t); at += (k.V.Count * 9 + k.T.Count) * 4;
        }
        foreach (var g in MeshKit.Group(p.Boxes, .006f)) Put("level", (int)g.Key, g.Value); foreach (var g in MeshKit.Group(p.LitWindows, 0)) Put("lit", (int)g.Key, g.Value); int level = tris;
        foreach (var d in ItemCatalog.All) { int t0 = tris; foreach (var g in MeshKit.Group(ItemCatalog.Model(d), .006f)) Put("item:" + d.Id, (int)g.Key, g.Value); if (tris - t0 > 40000) Console.WriteLine($"{d.Id} ağır: {tris - t0}"); }
        // İnsanlar: oyundaki duruş koduyla pozlanır, köşeler burada iskeletle taşınır
        var hum = new List<string>(); var res = Path.Combine(dir, "../../../Assets/Hamal/Resources/Humans"); void Human(string label, string who, Func<BodyPose, BodyPose> pose, float strain = 0)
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
        HandHold[] Hold(string id, Vector3 pos, Quaternion rot) { var ext = CarryMath.Extents(rot, ItemCatalog.Get(id).Size); return new[] { -1, 1 }.Select(s => { var h = CarryMath.Hold(ext, s); h.Pos += pos; return h; }).ToArray(); }
        foreach (var who in new[] { "usta", "cirak" }) { var fwd = new Vector3(0, 1.6f, 5); Human(who, who, h => Run(h, default, null, 0, 40, fwd)); Human(who + "-yuru", who, h => Run(h, new Vector3(0, 0, 1.4f), null, 0, 71, fwd)); }
        string carry = ""; foreach (var (id, who, lift, load) in new[] { ("washer", "usta", 0f, .9f), ("sofa", "cirak", 0f, .7f), ("box", "cirak", 0f, .2f), ("wardrobe", "usta", 0f, .9f), ("nightstand", "usta", -.55f, .3f) }) { var e = ItemCatalog.Get(id).Size / 2; float y = Mathf.Max(e.y + .14f, .9f + Mathf.Min(e.y * .35f, .3f)) + lift, z = .36f + e.z; var pos = new Vector3(0, y, z); Human("tasi-" + id, who, h => Run(h, new Vector3(0, 0, .8f), Hold(id, pos, Quaternion.identity), load, 55, new Vector3(.4f, 1.3f, 4)), load); carry += $"{(carry == "" ? "" : ",")}\"{id}\":[{y},{z}]"; }
        string spots = string.Join(",", p.Spots.Concat(p.TruckSpots).Select(s => $"[\"{s.Item}\",{s.Pos.x},{s.Pos.y},{s.Pos.z},{s.Yaw}]"));
        File.WriteAllText(Path.Combine(dir, "meshes.json"), $"{{\"SW\":{p.SW},\"S0\":{p.S0},\"D\":{p.D},\"Y\":{p.FloorY},\"Ax0\":{p.Ax0},\"Ax1\":{p.Ax1},\"MidX\":{p.MidX},\"CorrZ\":{p.CorrZ},\"BackZ\":{p.BackZ},\"posts\":[{string.Join(",", p.LampPosts.Select(q => $"[{q.x},{q.y},{q.z}]"))}],\"lamps\":[{string.Join(",", p.Lamps.Select(q => $"[{q.Pos.x},{q.Pos.y},{q.Pos.z}]"))}],\"spots\":[{spots}],\"carry\":{{{carry}}},\"humans\":[{string.Join(",", hum)}],\"meshes\":[{string.Join(",", js)}]}}");
        Console.WriteLine($"üçgen: sahne {level:N0}, toplam {tris:N0}");
    }
}
