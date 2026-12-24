using UnityEngine;

namespace Hamal.Core
{
    /// "Bu eşya buradan geçer mi?" hesabı. Üretilen her iş kabul edilmeden önce bununla denetlenir.
    public static class Fit
    {
        public const float Clear = .07f;

        public static void Sorted(Vector3 s, out float a, out float b, out float c)
        {
            a = Mathf.Min(s.x, Mathf.Min(s.y, s.z)); c = Mathf.Max(s.x, Mathf.Max(s.y, s.z)); b = s.x + s.y + s.z - a - c;
        }

        /// Genişlikleri p ve q olan L dönüşten geçebilen, t kalınlığındaki en uzun çubuk.
        public static float MaxAroundCorner(float p, float q, float t)
        {
            float best = float.MaxValue;
            for (int i = 1; i < 90; i++)
            {
                float r = i * Mathf.Deg2Rad, sin = Mathf.Sin(r), cos = Mathf.Cos(r);
                best = Mathf.Min(best, p / sin + q / cos - t / (sin * cos));
            }
            return best;
        }

        public static bool Door(ItemDef d, float w, float h)
        {
            float a, b, c; Sorted(d.Size, out a, out b, out c);
            if (d.KeepUpright) return Mathf.Min(d.Size.x, d.Size.z) <= w - Clear && d.Size.y <= h - Clear;
            return a <= w - Clear && b <= h - Clear;
        }

        /// Dönüş: dik taşıyarak ya da yatay geçirerek.
        public static bool Corner(ItemDef d, float p, float q, float h)
        {
            float flat = Mathf.Min(d.Size.x, d.Size.z), wide = Mathf.Max(d.Size.x, d.Size.z);
            if (d.Size.y <= h - Clear && wide <= MaxAroundCorner(p, q, flat + Clear)) return true;
            if (d.KeepUpright) return false;
            float a, b, c; Sorted(d.Size, out a, out b, out c);
            if (c <= h - Clear && b <= MaxAroundCorner(p, q, a + Clear)) return true;
            return b <= h - Clear && c <= MaxAroundCorner(p, q, a + Clear);
        }

        /// U merdivenin sahanlığında dönüş: taşıyıcıya da yer kalmalı.
        public static bool Landing(ItemDef d, float stairW, float landing, float gap, float ceiling)
        {
            float a, b, c; Sorted(d.Size, out a, out b, out c);
            float diag = Mathf.Sqrt((2 * stairW + gap) * (2 * stairW + gap) + landing * landing);
            float flat = Mathf.Min(d.Size.x, d.Size.z), wide = Mathf.Max(d.Size.x, d.Size.z);
            bool upright = d.Size.y <= ceiling - .35f && flat <= stairW - .1f && Mathf.Sqrt(flat * flat + wide * wide) <= diag - .5f;
            if (upright || d.KeepUpright) return upright;
            return a <= stairW - .1f && b <= ceiling - .6f && c <= diag - a * .6f;
        }
    }
}
