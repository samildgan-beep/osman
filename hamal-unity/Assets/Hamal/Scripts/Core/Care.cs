using UnityEngine;

namespace Hamal.Core
{
    /// Bel ağrısı (0..100). Zorlanınca artar, dinlenince geçer. Hiçbir zaman oyunu durdurmaz: yalnızca yavaşlatır.
    public static class BackRules
    {
        public const float Ache = 45, Bad = 75;
        /// strain: Strain.Level (1 güvenli sınır). Beli ağırlık değil, ağırlığın bele nasıl bindiği ağrıtır.
        public static float Rate(float strain, float load, float stamina01, bool carrying, bool resting, bool moving)
        {
            if (resting) return -13; if (!carrying) return -9; /* eli boşken bel ağrımaz, eski ağrı çabuk geçer */ float r = -1.2f;
            if (strain > 1) r += 1.4f + (Mathf.Min(strain, 2.5f) - 1) * 6; if (stamina01 < .3f && load > .3f) r += (.3f - stamina01) / .3f * 7 * (moving ? 1 : .6f); return r;
        }
        /// Eşyayı eğilmeden yere salmanın bele bindirdiği yük.
        public static float Drop(float mass) { return 9 + Mathf.Min(mass, 80) * .28f; }
        public static float Speed(float pain) { return Mathf.Lerp(1, .55f, Mathf.Clamp01((pain - 35) / 65)); }
        /// Gücü biten adam eşyayı düşürmez, daha ağır adımlarla sürdürür.
        public static float Vigor(float stamina) { return Mathf.Lerp(.93f, 1, Mathf.Clamp01(stamina / 8)); }
        public static float Spent(float stamina) { return Mathf.Lerp(.6f, 1, Mathf.Clamp01(stamina / 15)); }
    }

    /// Eğilerek kaldırma ve bırakma: tutuş yüksekliği yavaşça iner ya da çıkar.
    public static class LiftMath
    {
        public const float Top = .75f, Bottom = -1.7f;
        /// Kol boyuna göre rahat taşıma yüksekliği (eşya merkezi, ayaktan): alttan tutan el kalça hizasında kalır.
        public static float Rest(Vector3 ext) { return Mathf.Max(ext.y + .14f, Mathf.Clamp(ext.y + .8f, .95f, 1.2f)); }
        /// below: zemin ayak seviyesinden ne kadar aşağıda aranabilir (merdivende iniş).
        public static float Height(Vector3 ext, float lift, float below) { return Mathf.Max(ext.y + .002f - below, Rest(ext) + lift); }
        /// Metre/saniye: ağır eşya daha yavaş iner ve kalkar.
        public static float Pace(float mass, float fragile, bool down) { return Mathf.Lerp(down ? .5f : .75f, down ? .34f : .38f, Mathf.Clamp01(mass / 80)) * (down ? 1 - .25f * fragile : 1); }
        /// Eşya hedefin üstünde kaldıysa altında bir şey vardır.
        public static bool Supported(float itemY, float targetY, float speed) { return itemY - targetY > .035f && speed < .12f; }
    }

    public enum Side { Left, Right, Front, Back, Top, Bottom }

    /// Temasın taşıyıcıya göre yönü ve oyuncunun anlayacağı çözüm cümlesi.
    public static class ContactAdvice
    {
        /// local: temas noktasının eşya merkezine göre, taşıyıcının baktığı yöndeki yeri. normalY: yüzeyin yukarı bakışı.
        public static Side Where(Vector3 local, Vector3 ext, float normalY)
        {
            if (normalY > .6f) return Side.Bottom; if (normalY < -.6f) return Side.Top; float x = local.x / Mathf.Max(.05f, ext.x), z = local.z / Mathf.Max(.05f, ext.z); return Mathf.Abs(x) > Mathf.Abs(z) ? x < 0 ? Side.Left : Side.Right : z > 0 ? Side.Front : Side.Back;
        }
        public static string What(Side s)
        {
            switch (s) { case Side.Left: return L.T("SOL taraf duvara sürtüyor", "LEFT side is scraping the wall"); case Side.Right: return L.T("SAĞ taraf duvara sürtüyor", "RIGHT side is scraping the wall"); case Side.Front: return L.T("ÖN taraf duvara dayandı", "FRONT is against the wall"); case Side.Back: return L.T("ARKA taraf duvara dayandı", "BACK is against the wall"); case Side.Top: return L.T("ÜST taraf tavana değiyor", "TOP is touching the ceiling"); default: return L.T("ALT taraf yere sürtüyor", "BOTTOM is dragging on the floor"); }
        }
        public static string Fix(Side s, bool touch)
        {
            switch (s) { case Side.Left: return L.T("Biraz SAĞA kay", "Move a little RIGHT"); case Side.Right: return L.T("Biraz SOLA kay", "Move a little LEFT"); case Side.Front: return L.T("GERİ çekil ya da eşyayı çevir", "Step BACK or turn the item"); case Side.Back: return L.T("İLERİ git", "Move FORWARD"); case Side.Top: return touch ? L.T("AŞAĞI düğmesiyle indir", "Lower it with DOWN") : L.T("Eşyayı İNDİR (Ctrl)", "LOWER it (Ctrl)"); default: return touch ? L.T("YUKARI düğmesiyle kaldır", "Raise it with UP") : L.T("Eşyayı KALDIR (Boşluk)", "LIFT it (Space)"); }
        }
        /// Düzeltme okunun ekrandaki yönü (sağ, yukarı).
        public static Vector2 Arrow(Side s) { switch (s) { case Side.Left: return new Vector2(1, 0); case Side.Right: return new Vector2(-1, 0); case Side.Front: return new Vector2(0, -1); case Side.Back: return new Vector2(0, 1); case Side.Top: return new Vector2(0, -1); default: return new Vector2(0, 1); } }
    }
}
