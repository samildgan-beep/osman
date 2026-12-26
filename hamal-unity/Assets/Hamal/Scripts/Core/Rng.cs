using System.Collections.Generic;

namespace Hamal.Core
{
    /// Platformdan bağımsız, tohumlu rastgele sayı üreteci: aynı tohum her cihazda aynı binayı verir.
    public sealed class Rng
    {
        uint s;
        public Rng(int seed) { s = (uint)seed * 2654435761u ^ 0x9E3779B9u; if (s == 0) s = 1; Next(); Next(); }
        public uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        public float Value { get { return (Next() & 0xFFFFFF) / 16777216f; } }
        public float Range(float a, float b) { return a + (b - a) * Value; }
        /// a dahil, b hariç.
        public int Int(int a, int b) { return b <= a ? a : a + (int)(Next() % (uint)(b - a)); }
        public bool Chance(float p) { return Value < p; }
        public T Pick<T>(IList<T> l) { return l[Int(0, l.Count)]; }
    }

    /// İki dilli metin: L.T("Türkçe", "English")
    public static class L // oyunun dili İngilizcedir; ayarlardan Türkçe seçilebilir
    {
        public static bool Turkish;
        public static string T(string tr, string en) { return Turkish ? tr : en; }
    }
}
