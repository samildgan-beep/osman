using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    [Flags] public enum Mod { None = 0, Night = 1, Rain = 2, Rush = 4, Cat = 8, Blackout = 16, MoveOut = 32 }

    public sealed class Contract
    {
        public int Seed, Floor, Pay, Day;
        public float Tight, ParTime;
        public Mod Mods;
        public string Address; public int Host;
        /// Ev dayalı döşeli mi; mutfakta ne pişiyor
        public bool Furnished; public Dish Dish;
        public Hostess Lady { get { return Hostess.All[Host]; } } public string Customer { get { return Lady.Name; } }
        public List<ItemDef> Items = new List<ItemDef>();
        public bool Has(Mod m) { return (Mods & m) != 0; }
        /// Aynı iş, güneşli gündüz: menü arkasındaki sahne için.
        public Contract Sunny() { var c = (Contract)MemberwiseClone(); c.Mods &= ~(Mod.Night | Mod.Rain | Mod.Blackout); return c; }
        public bool NeedsTeam { get { return Items.Exists(i => i.Team); } }
        public BuildingPlan Plan() { return BuildingPlan.Create(Seed, Floor, Tight, Items, Furnished, Dish); }
    }

    public enum Up { Strength, Stamina, Strap, Blanket, Shoes, Headlamp, Partner, PartnerPower }

    public sealed class UpgradeDef
    {
        public Up Id; public int Max, Cost; public string Tr, En, TrInfo, EnInfo;
        public string Name { get { return L.T(Tr, En); } }
        public string Info { get { return L.T(TrInfo, EnInfo); } }
        public int Price(int level) { return Cost * (level + 1) * (level + 2) / 2; }
    }

    /// Kaydedilen şirket durumu (JsonUtility ile yazılır).
    [Serializable] public sealed class Save
    {
        public int Version = 2, Money = 250, Xp, Day = 1, Seed = 20261, Jobs, Tips;
        public int[] Levels = new int[8];
        public bool TutorialDone, InvertY, LeftHanded;
        public int Language = -1;
        public float Volume = .8f, Sensitivity = 1f;

        /// Deneme bölümünün numarası (0: gerçek oyun). Kaydedilmez.
        [NonSerialized] public int Trial;

        public int Rep { get { return (int)Mathf.Sqrt(Xp / 60f); } }
        public int Level(Up u) { return Levels[(int)u]; }
        /// Taşıyıcının iki elle uygulayabildiği toplam kuvvet (N).
        public float Strength { get { return 430f + 65f * Level(Up.Strength); } }
        public float Wrist { get { return 85f + 35f * Level(Up.Strap) + 8f * Level(Up.Strength); } }
        public float StaminaMax { get { return 100f + 30f * Level(Up.Stamina); } }
        public float Softness { get { return 1f - .14f * Level(Up.Blanket); } }
        /// Bir kez gösterilen eğitim kutuları
        public bool Tip(int i) { if ((Tips & 1 << i) != 0) return false; Tips |= 1 << i; return true; }
        public bool HasPartner { get { return Level(Up.Partner) > 0; } }
        public float PartnerStrength { get { return 520f + 110f * Level(Up.PartnerPower); } }

        /// Bozuk veya eski kayıtları güvenli hâle getirir.
        public void Repair()
        {
            if (Version < 2) { Version = 2; Language = -1; } // oyun İngilizceye geçti; isteyen ayarlardan Türkçe seçer
            var l = new int[8];
            for (int i = 0; i < 8; i++) l[i] = Levels != null && i < Levels.Length ? Mathf.Clamp(Levels[i], 0, Company.Upgrades[i].Max) : 0;
            Levels = l; Money = Mathf.Max(0, Money); Xp = Mathf.Max(0, Xp); Day = Mathf.Max(1, Day);
            Volume = Mathf.Clamp01(Volume); Sensitivity = Mathf.Clamp(Sensitivity, .2f, 3f);
        }
    }

    public sealed class JobResult
    {
        public int Extra, Base, TimeBonus, CareBonus, DamageCost, Haggled, Total, Xp, Stars;
        public float Seconds, Condition; public int Delivered, Count;
    }

    public static class Company
    {
        public static readonly UpgradeDef[] Upgrades =
        {
            U(Up.Strength, 6, 180, "Güç antrenmanı", "Strength training", "Daha ağır eşyayı kaldır", "Lift heavier items"),
            U(Up.Stamina, 5, 140, "Kondisyon", "Conditioning", "Daha geç yorul", "Tire more slowly"),
            U(Up.Strap, 3, 260, "Taşıma kemeri", "Carrying strap", "Uzun eşya elinde sarkmasın", "Keep long items level"),
            U(Up.Blanket, 4, 200, "Koruma battaniyesi", "Moving blankets", "Çarpmalar daha az hasar versin", "Bumps do less damage"),
            U(Up.Shoes, 1, 320, "Kaymaz ayakkabı", "Non-slip shoes", "Yağmurda kayma", "No slipping in the rain"),
            U(Up.Headlamp, 1, 150, "Kafa lambası", "Headlamp", "Karanlık merdivende gör", "See in dark stairwells"),
            U(Up.Partner, 1, 300, "Çırak işe al", "Hire a partner", "Ağır eşyanın öbür ucunu tutar", "Holds the other end"),
            U(Up.PartnerPower, 4, 280, "Çırağı eğit", "Train partner", "Çırak daha güçlü olsun", "Stronger partner"),
        };

        static UpgradeDef U(Up id, int max, int cost, string tr, string en, string ti, string ei) { return new UpgradeDef { Id = id, Max = max, Cost = cost, Tr = tr, En = en, TrInfo = ti, EnInfo = ei }; }

        public static bool Buy(Save s, Up u)
        {
            var d = Upgrades[(int)u]; int l = s.Level(u);
            if (l >= d.Max || s.Money < d.Price(l) || (u == Up.PartnerPower && !s.HasPartner)) return false;
            s.Money -= d.Price(l); s.Levels[(int)u]++; return true;
        }

        /// Şirketin mevcut gücü eşyayı kaldırmaya yetiyor mu?
        public static bool CanLift(Save s, ItemDef d)
        {
            return d.Mass * 9.81f <= (s.Strength + (s.HasPartner ? s.PartnerStrength : 0)) * .93f;
        }

        static readonly string[] Apts = { "Hicret Apt.", "Huzur Apt.", "Çınar Apt.", "Yıldız Apt.", "Güven Apt.", "Lale Apt.", "Bahar Apt.", "Umut Apt." };

        public const int Chapters = 12;
        /// Deneme bölümü: ün, para ve gün şartı olmadan istenen bölümün işlerini açar. Kendi kaydı değişmez.
        public static Save Trial(Save s, int chapter, bool gear)
        {
            int rep = Mathf.Min(chapter - 1, 11); var t = new Save { Trial = chapter, Day = chapter, Xp = rep * rep * 60 + 1, Seed = 20261, Money = s.Money, Tips = s.Tips, Language = s.Language, Volume = s.Volume, Sensitivity = s.Sensitivity, InvertY = s.InvertY, LeftHanded = s.LeftHanded };
            for (int i = 0; i < t.Levels.Length; i++) t.Levels[i] = gear ? Upgrades[i].Max : s.Levels[i]; return t;
        }

        /// Günün üç işi: kolay, orta, zor. Aynı kayıt her açılışta aynı teklifleri görür.
        public static List<Contract> Offers(Save s)
        {
            var o = new List<Contract>();
            for (int slot = 0; slot < 3; slot++)
                for (int attempt = 0; attempt < 60; attempt++)
                {
                    var c = Roll(s, slot, new Rng(s.Seed + s.Day * 1009 + slot * 97 + attempt * 7919));
                    if (c != null) { o.Add(c); break; }
                }
            Homes(s.Day, o); return o;
        }

        /// Günün işlerinden biri döşeli evdedir, birinde yemek pişer; ikisi de sırayla başka işe denk gelir. Taşınılan evde kalan eşya olmaz.
        static void Homes(int day, List<Contract> o)
        {
            if (o.Count == 0) return; Contract best = null; int most = -1;
            for (int i = 0; i < o.Count && most < Furnisher.Full; i++) { var c = o[(day + i) % o.Count]; if (c.Has(Mod.MoveOut)) continue; c.Furnished = true; int n = c.Plan().Home.Score; c.Furnished = false; if (n > most) { most = n; best = c; } }
            if (best != null && most >= Furnisher.Enough) best.Furnished = true; var k = o[(day + 1) % o.Count]; k.Dish = Cooking.Pick(k.Seed);
        }

        static Contract Roll(Save s, int slot, Rng r)
        {
            int rep = s.Rep;
            var c = new Contract { Seed = (int)(r.Next() & 0x3FFFFFFF), Day = s.Day, Host = (s.Day - 1 + slot * 2) % Hostess.All.Length, Address = r.Pick(Apts) + " No:" + r.Int(1, 60) };
            c.Floor = Mathf.Clamp(slot + r.Int(0, 2) + rep / 4 - (rep == 0 ? 1 : 0), 0, 5);
            c.Tight = Mathf.Clamp01(.1f + rep * .07f + slot * .15f);
            var pool = ItemCatalog.All.FindAll(d => d.MinRep <= rep + slot && CanLift(s, d));
            int n = Mathf.Clamp(1 + slot + r.Int(0, 2) + rep / 5, 1, 6);
            for (int i = 0; i < n; i++) c.Items.Add(r.Pick(pool));
            if (s.Trial > 0)
            {   // Deneme bölümlerinde her eşya en az bir işte çıkar; buzdolabı daha ilk bölümdedir
                int k = (s.Trial - 1) * 3 + slot; var must = k == 1 ? ItemCatalog.Get("fridge") : ItemCatalog.All[Mathf.Min(k * ItemCatalog.All.Count / (Chapters * 3), ItemCatalog.All.Count - 1)]; if (CanLift(s, must) && !c.Items.Contains(must)) c.Items[0] = must;
            }
            c.Items.Sort((a, b) => b.Mass.CompareTo(a.Mass)); // ağırlar kasanın önüne
            if (rep >= 1 || slot == 2)
            {
                if (r.Chance(.22f)) c.Mods |= Mod.Night;
                if (r.Chance(.22f)) c.Mods |= Mod.Rain;
                if (r.Chance(.2f)) c.Mods |= Mod.Rush;
                if (r.Chance(.3f)) c.Mods |= Mod.Cat;
                if (r.Chance(.25f)) c.Mods |= Mod.MoveOut;
                if (c.Floor > 0 && r.Chance(.15f)) c.Mods |= Mod.Blackout;
            }
            float pay = 40, t = 45;
            foreach (var d in c.Items) { pay += d.Pay * (1 + .16f * c.Floor); t += 55 + c.Floor * 26 + d.Mass * .5f; }
            foreach (Mod m in new[] { Mod.Night, Mod.Rain, Mod.Rush, Mod.Cat, Mod.Blackout }) if (c.Has(m)) pay *= 1.15f;
            c.Pay = Mathf.RoundToInt(pay / 5) * 5; c.ParTime = c.Has(Mod.Rush) ? t * .7f : t;
            return c.Plan() != null ? c : null;
        }

        /// conditions: teslim edilen her eşyanın sağlamlığı (0..1).
        public static JobResult Settle(Contract c, IList<float> conditions, float seconds, int extra = 0)
        {
            var r = new JobResult { Extra = extra, Delivered = conditions.Count, Count = c.Items.Count, Seconds = seconds };
            float sum = 0; foreach (float q in conditions) sum += Mathf.Clamp01(q);
            r.Condition = conditions.Count == 0 ? 0 : sum / conditions.Count;
            r.Base = Mathf.RoundToInt(c.Pay * (float)r.Delivered / r.Count);
            r.DamageCost = Mathf.RoundToInt(r.Base * (1 - r.Condition) * .9f);
            bool all = r.Delivered == r.Count;
            if (all && seconds < c.ParTime) r.TimeBonus = Mathf.RoundToInt(c.Pay * .25f * (1 - .5f * seconds / c.ParTime));
            if (all && r.Condition > .95f) r.CareBonus = Mathf.RoundToInt(c.Pay * .2f);
            r.Total = Mathf.Max(0, r.Extra + r.Base + r.TimeBonus + r.CareBonus - r.DamageCost);
            r.Stars = !all ? 0 : 1 + (r.Condition > .85f ? 1 : 0) + (seconds < c.ParTime ? 1 : 0);
            r.Xp = r.Delivered * 18 + r.Stars * 22 + c.Floor * r.Delivered * 5;
            return r;
        }

        /// Pazarlıkta anlaşılan ücret kazanca yazılır.
        public static void Agree(JobResult r, int offer) { r.Haggled = offer - r.Total; r.Total = offer; }
        public static void Apply(Save s, JobResult r) { s.Money += r.Total; s.Xp += r.Xp; s.Day++; s.Jobs++; }
    }
}
