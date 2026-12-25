using UnityEngine;

namespace Hamal.Core
{
    /// Ağırlık merkezi dengesi: öndeki yük bedeni geriye, sırttaki yük öne yatırır.
    public static class Balance
    {
        public const float Body = 78, Trunk = 17.2f; // kg; gövde kütlesi × kalçaya uzaklığı (kg·m)
        /// Elde taşırken geriye yaslanma açısı. mass: bu kişiye düşen kütle, reach: eşya merkezinin ayaktan uzaklığı.
        public static float Front(float mass, float reach)
        {
            float x = Mathf.Max(0, mass * reach - (mass + Body) * .055f) / Trunk; return 19 * (1 - Mathf.Exp(-x * 1.9f));
        }
        /// Sırtta taşırken öne eğilme açısı: beden ile yükün ortak merkezi ayakların üstünde kalır.
        /// Omuzda yük: beden öbür yana hafif eğilir (BodyPose.Peek oranı)
        public static float Side(float mass) { return Mathf.Clamp(mass / 90, .04f, .28f); }
        public static float Behind(float mass, float up, float depth) { return Mathf.Clamp(Mathf.Atan2(mass * depth, Trunk + mass * up) * Mathf.Rad2Deg, 16, 40); }
    }

    /// Eşyayı sırta alma: arkasını dönüp çömelir, eşyayı sırtına yatırır, altından kavrayıp doğrulur. Bırakma aynı yolun tersidir.
    public static class BackCarry
    {
        public const float Skin = .138f, Boost = 2.4f; // kalça ekleminden sırt yüzeyine; bacaklar kollardan çok kaldırır
        public static bool Can(ItemDef d) { return d.Id == "washer"; }

        public struct Frame { public float Crouch, Lean, Tilt; public Vector3 Item; }

        static float Ease(float a, float b, float x) { return Mathf.SmoothStep(0, 1, Mathf.Clamp01((x - a) / (b - a))); }
        /// Kalça ekleminin ayağa göre yeri (BodyPose ile aynı hesap).
        public static Vector3 Hip(float hipY, float crouch, float lean) { return new Vector3(0, hipY - crouch - .012f, -(crouch * .42f + lean * .0016f)); }

        /// u: 0 eşya yerde ve dik, adam çömelmiş; 1 sırtta. floor: eşyanın durduğu zeminin ayaktan yüksekliği. Sonuç taşıyıcı çerçevesindedir.
        public static Frame At(float u, Vector3 ext, float mass, float hipY, float floor)
        {
            float up = ext.y - .03f, lean1 = Balance.Behind(mass, up, ext.z + Skin), low = Mathf.Clamp01(1 - floor / .6f), t = Ease(0, .42f, u), rise = Ease(.3f, 1, u); var f = new Frame();
            f.Crouch = Mathf.Lerp(.5f * low, .05f, rise); f.Lean = Mathf.Lerp(Mathf.Lerp(6, 12, low), lean1, Ease(.05f, .7f, u)); f.Tilt = f.Lean * .95f * t;
            var hip = Hip(hipY, f.Crouch, f.Lean); float a = f.Tilt * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a), d = ext.z + Skin; var on = hip + new Vector3(0, up * c + d * s, up * s - d * c); var ground = new Vector3(0, floor + ext.y, Stand(ext, hipY, floor));
            f.Item = Vector3.Lerp(ground, on, Ease(0, .42f, u)); f.Item.y = Mathf.Max(f.Item.y, floor + ext.y * c + ext.z * s + .002f); return f;
        }
        /// Sırtını dönen adamın ayağından eşya merkezine uzaklık (eksi: arkada).
        public static float Stand(Vector3 ext, float hipY, float floor) { float low = Mathf.Clamp01(1 - floor / .6f); return Hip(hipY, .5f * low, Mathf.Lerp(6, 12, low)).z - ext.z - Skin - .02f - .13f * (1 - low); } // yüksek kasada bacaklar kenara değmesin

        /// Eller: önce iki yandan çeker, eşya sırta yatınca alt kenara geçer. Eşya merkezine göre, taşıyıcı yönünde (eğim uygulanmamış).
        public static HandHold Hold(float u, Vector3 ext, int side)
        {
            float m = side * 2 - 1, k = Ease(.38f, .8f, u); var a = new Vector3(m * ext.x, -ext.y + .36f, ext.z - .07f); var b = new Vector3(m * Mathf.Min(ext.x - .05f, .26f), -ext.y, ext.z - .05f); var mid = new Vector3(m * (ext.x + .02f), -ext.y - .01f, ext.z - .04f);
            return new HandHold { Pos = Vector3.Lerp(Vector3.Lerp(a, mid, k), Vector3.Lerp(mid, b, k), k), Palm = Vector3.Lerp(new Vector3(-m, 0, 0), Vector3.up, k).normalized, Fingers = Vector3.Lerp(new Vector3(0, -.45f, -.9f), new Vector3(-m * .35f, 0, -1), k).normalized, Curl = Mathf.Lerp(.2f, .45f, k) };
        }
        /// Saniye: sırta alma ve indirme süresi.
        public static float Time(float mass, bool down) { return (down ? 1.7f : 1.5f) + mass * .009f; }
    }
}
