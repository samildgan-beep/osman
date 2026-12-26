using UnityEngine;

namespace Hamal.Core
{
    /// İş bitince ev sahibi "binayı da mahvettin" deyip ücreti kırmaya çalışır. Oyuncu kabul eder, orta yol ister ya da diretir.
    public sealed class Haggle
    {
        public const int Rounds = 3; public readonly int Full; public int Offer, Round; public bool Done, Last; public string Line; readonly float nerve; readonly Rng rng; readonly int least;

        /// bumps: duvara kaç kez sert çarpıldı. Hasar ve çarpma çoksa daha çok kırar, daha zor ikna olur.
        public Haggle(int full, float condition, int bumps, Hostess who, int seed)
        {
            Full = full; rng = new Rng(seed ^ 0x3C91); float worn = Mathf.Clamp01((1 - condition) * 2 + Mathf.Min(bumps, 8) * .06f); Offer = Tidy(full * (1 - Mathf.Lerp(.18f, .35f, worn))); least = Tidy(full * .6f); nerve = Mathf.Lerp(.65f, .2f, worn); Line = who.Line(Talk.Haggle, seed);
        }
        int Tidy(float v) { return Mathf.Clamp(Mathf.RoundToInt(v / 5) * 5, 0, Full); }

        public void Accept() { if (Done) return; Done = true; Line = L.T("Anlaştık! Elinize sağlık.", "Deal! Thank you for your work."); }
        /// Orta yol: her seferinde aradaki farkın yarısını verir, üçüncüden sonra vermez.
        public void Halfway()
        {
            if (Done || Last) return; Round++; Offer = Tidy((Offer + Full) / 2f); Last = Round >= Rounds || Offer >= Full; if (Offer >= Full) { Win(); return; }
            Line = Last ? L.T("Son sözüm bu, bir kuruş fazla vermem!", "That's my final offer. Not one lira more!") : Round == 1 ? L.T("Of… Peki, biraz çıkayım ama o duvarların hâline bak!", "Ugh… fine, a little more. But look at those walls!") : L.T("Çok sıkı pazarlıkçısın! Hadi şu olsun.", "You drive a hard bargain! All right, how about this.");
        }
        /// Tam ücrette diretmek: ya ikna olur ya da kızıp biraz daha kırar.
        public void Insist()
        {
            if (Done || Last) return; Round++; if (rng.Value < nerve) { Win(); return; } Last = Round >= Rounds; Offer = Mathf.Max(least, Tidy(Offer - Full * .04f));
            Line = Last ? L.T("Yok artık! Ya bunu alırsın ya da apartman yöneticisini çağırırım!", "Unbelievable! Take this or I'm calling the building manager!") : L.T("Tam ücret mi? Merdiven boşluğunu gördün mü sen? Şimdi daha az veriyorum!", "Full price? Have you SEEN the stairwell? Now I'm offering less!");
        }
        void Win() { Offer = Full; Done = true; Line = L.T("Tamam tamam, hakkınızı yemeyeyim. Buyurun, tamamı.", "Okay, okay, you earned it. Here, the full amount."); }
    }
}
