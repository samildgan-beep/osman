using UnityEngine;

namespace Hamal.Core
{
    /// Beli en çok neyin zorladığı; uyarıda nedeni ve çözümü bu belirler.
    public enum Cause { None, Weight, Bend, Reach, High, Stairs, Twist, Jam, Tired }

    /// Bir anda bele gelen yük. Up: ellerin yukarı taşıdığı kuvvet (N), Across: yana ya da duvara uygulanan kuvvet, Reach: eşya merkezinin belden uzaklığı (m),
    /// Hand: ellerin ayaktan yüksekliği, Slope: + çıkış, - iniş (dikey/yatay hız), Twist: eşyanın gövdeden geri kaldığı açı, Tired: 0..1, Top: 0 önde, 1 omuzda ya da sırtta.
    public struct Strain
    {
        public float Up, Across, Reach, Hand, Slope, Twist, Tired, Top;
        /// Omurlar arası basınçta kabul edilen güvenli sınır (NIOSH, 3400 N) ; sınırın %20 üstünde uyarı çıkar, %70 üstünde ciddidir.
        public const float Limit = 3400, Warn = 1.2f, Severe = 1.7f; const float Trunk = 440, Muscle = .055f; // belden yukarısının ağırlığı (N); sırt kasının omurdan uzaklığı (m)

        /// Bel omurundaki basınç (N): öndeki yük ve öne eğilen gövde kaldıraç gibi çalışır, sırt kası onu kısa koldan dengeler.
        public float Newtons
        {
            get
            {
                float bend = Mathf.Lerp(Mathf.Clamp01((.72f - Hand) / .6f), 0, Top) * 60 * Mathf.Deg2Rad, high = 1 + .5f * Mathf.Clamp01((Hand - 1.25f) / .5f) * (1 - Top), arm = Mathf.Lerp(Mathf.Max(.1f, Reach) * high, .11f, Top);
                float moment = Up * arm + Across * .3f * (1 - Top) + Trunk * .25f * Mathf.Sin(bend), n = moment / Muscle + (Up + Trunk) * Mathf.Cos(bend);
                n *= 1 + (Slope > 0 ? .3f : .18f) * Mathf.Clamp01(Mathf.Abs(Slope) / .6f); n *= 1 + .3f * Mathf.Clamp01((Mathf.Abs(Twist) - 10) / 35) * (1 - Top); return n * (1 + .2f * Mathf.Clamp01((Tired - .6f) / .4f));
            }
        }
        /// 1: güvenli sınır. Eli boş adamda her zaman 0.
        public float Level { get { return Up < 20 && Across < 20 ? 0 : Newtons / Limit; } }

        /// Hangi etken kalkınca bel en çok rahatlar? Hiçbiri belirgin değilse neden ağırlığın kendisidir.
        public Cause Why()
        {
            float n = Newtons, best = n * .13f; var c = Cause.Weight; Strain s;
            s = this; s.Hand = Mathf.Max(Hand, .72f); Try(s, n, Cause.Bend, ref best, ref c); s = this; s.Reach = Mathf.Min(Reach, .36f); Try(s, n, Cause.Reach, ref best, ref c); s = this; s.Hand = Mathf.Min(Hand, 1.25f); Try(s, n, Cause.High, ref best, ref c);
            s = this; s.Slope = 0; Try(s, n, Cause.Stairs, ref best, ref c); s = this; s.Twist = 0; Try(s, n, Cause.Twist, ref best, ref c); s = this; s.Across = Mathf.Min(Across, 40); Try(s, n, Cause.Jam, ref best, ref c); s = this; s.Tired = 0; Try(s, n, Cause.Tired, ref best, ref c); return c;
        }
        static void Try(Strain s, float n, Cause k, ref float best, ref Cause c) { float d = n - s.Newtons; if (d > best) { best = d; c = k; } }

        public static string What(Cause c)
        {
            switch (c) { case Cause.Bend: return L.T("Eğilerek ağır kaldırıyorsun", "Heavy load while bent over"); case Cause.Reach: return L.T("Eşya gövdenden uzakta", "The load is far from your body"); case Cause.High: return L.T("Eşyayı çok yukarıda tutuyorsun", "You hold it too high"); case Cause.Stairs: return L.T("Merdivende yük beline biniyor", "The stairs put the load on your back"); case Cause.Twist: return L.T("Yükle belini büküyorsun", "You are twisting under load"); case Cause.Jam: return L.T("Takılan eşyayı zorluyorsun", "You are forcing a stuck item"); case Cause.Tired: return L.T("Yorgun kaslar belini tutamıyor", "Tired muscles no longer hold your back"); default: return L.T("Bu yük tek bele fazla", "Too much weight for one back"); }
        }
        /// narrow: çevrilince gövdeye yaklaşır; lift: omuza ya da sırta alınabilir; mate: çağrılabilecek bir yardımcı var.
        public static string Fix(Cause c, bool touch, bool narrow, bool lift, bool mate)
        {
            switch (c)
            {
                case Cause.High: return touch ? L.T("AŞAĞI düğmesiyle indir", "Lower it with DOWN") : L.T("Biraz indir (Ctrl)", "Lower it a little (Ctrl)"); case Cause.Twist: return L.T("Daha yavaş dön", "Turn more slowly"); case Cause.Jam: return L.T("Zorlama, geri çekil", "Do not force it, step back"); case Cause.Tired: return touch ? L.T("DİNLEN'e bas", "Press REST") : L.T("G ile dinlen", "Rest with G");
                case Cause.Reach: if (narrow) return touch ? L.T("Eşyayı çevir, dar yanı sana gelsin", "Turn it so the narrow side faces you") : L.T("Q / R ile çevir, dar yanı sana gelsin", "Turn it with Q / R, narrow side to you"); break;
            }
            if (lift && c != Cause.Bend) return touch ? L.T("Omzuna ya da sırtına al", "Take it on your shoulder or back") : L.T("B ile omzuna ya da sırtına al", "Press B: shoulder or back"); if (mate) return touch ? L.T("Çırağı çağır", "Call your partner") : L.T("F ile yardım çağır", "Call for help with F"); if (c == Cause.Bend) return L.T("Bu hareketi kısa tut, sonra dinlen", "Keep it short, then rest"); return touch ? L.T("Sık sık DİNLEN'e bas", "Press REST often") : L.T("Sık sık G ile dinlen", "Rest often with G");
        }
    }

    /// Anlık zorlanmayı yumuşatır; kısa sıçramada uyarı yanıp sönmez, çıkan uyarı okunacak kadar kalır.
    public sealed class StrainAlarm
    {
        public float Level; public bool On; public Cause Why; float over, keep, change;
        public bool Severe { get { return On && Level >= Strain.Severe; } }
        /// Uyarı bu adımda yeni çıktıysa true.
        public bool Step(Strain s, float dt)
        {
            Level = Mathf.Lerp(Level, s.Level, 1 - Mathf.Exp(-5 * dt)); keep -= dt; change -= dt; over = Level > Strain.Warn ? over + dt : 0; bool first = false;
            if (over > .3f) { if (!On) { first = true; change = 0; } On = true; keep = 1.6f; if (change <= 0) { Why = s.Why(); change = 1.2f; } } else if (keep <= 0) On = false; return first;
        }
        public void Clear() { Level = over = keep = 0; On = false; }
    }

    /// İki taşıyıcı arasında ağırlık paylaşımı ve çarpma hızı.
    public static class LoadMath
    {
        /// Oyuncunun payı (0..1). Merdivende alttaki, eğilen eşyanın ağırlık merkezine yakın kaldığı için daha çok taşır; gücü yetmeyenin artanını öbürü alır. rise: öbürü ne kadar yukarıda, len: iki uç arası, high: ağırlık merkezinin ellerden yüksekliği.
        public static float Share(float weight, float mine, float other, float rise, float len, float high)
        {
            float run = Mathf.Sqrt(Mathf.Max(.04f, len * len - rise * rise)), s = .5f + Mathf.Clamp(high * rise / run / len, -.2f, .2f), w = Mathf.Max(1, weight), a = mine / w, b = other / w;
            if (a + b <= 1) return a / (a + b); return Mathf.Clamp(s, 1 - b, a);
        }
        /// Değen noktanın yüzeye yaklaşma hızı: eşya dönerken ucu, merkezi dursa bile hızlıdır. arm: ağırlık merkezinden temas noktasına.
        public static float Approach(Vector3 vel, Vector3 spin, Vector3 arm, Vector3 normal) { return Mathf.Max(0, -Vector3.Dot(vel + Vector3.Cross(spin, arm), normal)); }
    }
}
