using UnityEngine;

namespace Hamal.Core
{
    /// Eşya kinematik değildir: her taşıyıcı iki el noktasından sınırlı kuvvet uygular.
    /// Güç yetmezse eşya sarkar, sürtünür, elden kayar; ikinci kişi öbür ucu alınca düzelir.
    public static class CarryMath
    {
        public const float Omega = 10f, Zeta = 1f, G = 9.81f;

        /// Bir ele düşen kuvvet. share: bu elin üstlendiği kütle.
        public static Vector3 Hand(Vector3 target, Vector3 pos, Vector3 vel, Vector3 targetVel, float share, float maxForce)
        {
            Vector3 f = share * (Omega * Omega * Vector3.ClampMagnitude(target - pos, .35f) + 2 * Zeta * Omega * (targetVel - vel));
            // Önce ağırlık taşınır, yana çekişe kalan güç gider: duvara dayanan ya da hızla çekilen eşya elden aşağı sarkmaz.
            // Bütün güç ağırlığa gitse de eşyayı sürüyecek kadarı (dörtte biri) bacaklardan gelir.
            f.y = Mathf.Clamp(f.y + share * G, -maxForce, maxForce); var side = Vector3.ClampMagnitude(new Vector3(f.x, 0, f.z), Mathf.Max(maxForce * .25f, Mathf.Sqrt(Mathf.Max(0, maxForce * maxForce - f.y * f.y))));
            return new Vector3(side.x, f.y, side.z);
        }

        /// Bileklerin düzeltici torku. axisAngle: hedefe kalan dönüş (radyan), dünya ekseninde.
        public static Vector3 Wrist(Vector3 axisAngle, Vector3 angVel, float inertia, float max)
        {
            return Vector3.ClampMagnitude(inertia * (Omega * Omega * Vector3.ClampMagnitude(axisAngle, .8f) - 2 * Zeta * Omega * angVel), max);
        }

        /// En küçük eksenin eylemsizliği: torkun her eksende kararlı kalmasını sağlar.
        public static float SafeInertia(Vector3 size, float mass)
        {
            float xx = size.x * size.x, yy = size.y * size.y, zz = size.z * size.z;
            return mass / 12f * Mathf.Max(.01f, Mathf.Min(yy + zz, Mathf.Min(xx + zz, xx + yy)));
        }

        /// Yönü döndürülmüş kutunun eksen yarı uzunlukları.
        public static Vector3 Extents(Quaternion q, Vector3 size)
        {
            Vector3 x = q * new Vector3(size.x / 2, 0, 0), y = q * new Vector3(0, size.y / 2, 0), z = q * new Vector3(0, 0, size.z / 2);
            return new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x), Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y), Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
        }

        /// Taşıyıcı çerçevesinde el noktaları (eşya merkezine göre). side: -1 sol, +1 sağ.
        public static Vector3 GripOffset(Vector3 ext, float side)
        {
            return new Vector3(side * Mathf.Min(ext.x, .42f), -Mathf.Min(ext.y * .35f, .3f), -ext.z + Mathf.Min(ext.z, .34f));
        }

        /// Elin görünen yeri (taşıyıcı çerçevesi): dar eşyada iki yandan, uzun eşyada alt kenardan, yüksek ve genişte ön yüzden.
        public static HandHold Hold(Vector3 ext, float side)
        {
            var g = GripOffset(ext, side); var h = new HandHold { Curl = .12f };
            if (ext.x <= .6f) { h.Pos = new Vector3(side * ext.x, g.y, -ext.z + Mathf.Min(ext.z, Mathf.Lerp(.34f, .09f, (ext.x - .28f) / .3f))); h.Palm = new Vector3(-side, 0, 0); h.Fingers = new Vector3(0, -.25f, 1); }
            else if (ext.y < .55f) { h.Pos = new Vector3(side * .42f, -ext.y + .1f, -ext.z + Mathf.Min(.05f, ext.z)); h.Palm = Vector3.up; h.Fingers = new Vector3(-side * .2f, 0, 1); h.Curl = .3f; }
            else { h.Pos = new Vector3(side * .42f, g.y, -ext.z); h.Palm = Vector3.forward; h.Fingers = new Vector3(-side * .3f, 1, 0); }
            return h;
        }

        /// Saniyedeki dayanıklılık değişimi. load: harcanan kuvvet / güç.
        public static float StaminaRate(float load, bool moving)
        {
            if (load <= .02f) return 16f;
            return load < .25f ? 1.5f : -(1.2f + 5.5f * load * load) * (moving ? 1.25f : 1f);
        }

        public static float SpeedFactor(float load) { return Mathf.Lerp(1f, .42f, Mathf.Clamp01(load)); }
    }

    public static class DamageRules
    {
        /// Çarpma hızına (m/s) göre sağlamlık kaybı (0..1).
        public static float Hit(ItemDef d, float speed, float frontDot, float softness)
        {
            float threshold = Mathf.Lerp(1.6f, .55f, d.Fragile);
            if (speed <= threshold) return 0;
            float k = Mathf.Lerp(.02f, .22f, d.Fragile) * (d.FrontFragile && frontDot > .6f ? 2f : 1f);
            return Mathf.Clamp01((speed - threshold) * (speed - threshold) * k + (speed - threshold) * k * .5f) * softness;
        }
        /// Dik durması gereken eşyanın yatırıldığında saniyelik kaybı.
        public static float Tilt(ItemDef d, float upDot, float dt) { return d.KeepUpright && upDot < .55f ? (.55f - upDot) * .06f * dt : 0; }
        public static bool Shatters(ItemDef d, float loss, float condition) { return d.Fragile >= .8f && (condition < .25f || loss > .45f); }
        /// Eşya göze nasıl görünür: 0 sağlam, 1 çizik, 2 çok hasarlı
        public static int Look(float condition) { return condition > .95f ? 0 : condition > .55f ? 1 : 2; }
        /// Duvarda iz bırakan sert çarpma (para kesilmez; ev sahibi pazarlıkta hatırlar)
        public static bool WallHit(float speed, float mass) { return speed >= 1.3f && mass >= 8; }
    }
}
