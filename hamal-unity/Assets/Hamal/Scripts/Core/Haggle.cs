using UnityEngine;

namespace Hamal.Core
{
    /// İş sonu pazarlığı gün boyu yaşananlara dayanır: temiz günde tam ücret, çizik, düşürme ve öfke çoğaldıkça daha çok indirim. Oyuncu kabul eder, orta yol ister ya da diretir.
    public sealed class Haggle
    {
        public const int Rounds = 3; public readonly int Full; public int Offer, Round; public bool Done, Last; public string Line; readonly float nerve; readonly Rng rng; readonly int least; readonly bool walls;

        public Haggle(int full, float condition, HostMind mind, int seed)
        {
            Full = full; rng = new Rng(seed ^ 0x3C91); walls = mind.Walls > 0; float worn = Mathf.Clamp01(Mathf.Max(mind.Grievance, (1 - condition) * 1.6f)); least = Tidy(full * .6f); nerve = Mathf.Lerp(.7f, .2f, Mathf.Clamp01(worn + mind.Who.Greed));
            // Kusursuz günde pazarlık olmaz; yalnızca pazarlıkçı olan yine de şansını dener
            bool fair = mind.Spotless && worn < .04f; if (fair && !(mind.Who.Nature == Nature.Haggler && rng.Chance(.5f))) { Offer = full; Done = true; Line = mind.Pick(Talk.Fair); return; }
            Offer = Mathf.Min(Tidy(full * (1 - Mathf.Clamp(.03f + mind.Who.Greed + worn * .34f, .05f, .38f))), Tidy(full - 5)); Line = HostMind.Fill(mind.Pick(Talk.Haggle), "", "", "", "", mind.Tally());
        }
        int Tidy(float v) { return Mathf.Clamp(Mathf.RoundToInt(v / 5) * 5, 0, Full); }

        public void Accept() { if (Done) return; Done = true; Line = L.T("Anlaştık! Elinize sağlık.", "Deal! Thank you for your work."); }
        /// Orta yol: her seferinde aradaki farkın yarısını verir, üçüncüden sonra vermez.
        public void Halfway()
        {
            if (Done || Last) return; Round++; Offer = Tidy((Offer + Full) / 2f); Last = Round >= Rounds || Offer >= Full; if (Offer >= Full) { Win(); return; }
            Line = Last ? L.T("Son sözüm bu, bir kuruş fazla vermem!", "That's my final offer. Not one lira more!") : Round == 1 ? walls ? L.T("Of… Peki, biraz çıkayım ama o duvarların hâline bak!", "Ugh... fine, a little more. But look at those walls!") : L.T("Of… Peki, biraz çıkayım.", "Ugh... fine. A little more, because I like you.") : L.T("Çok sıkı pazarlıkçısın! Hadi şu olsun.", "You drive a hard bargain! All right, how about this.");
        }
        /// Tam ücrette diretmek: ya ikna olur ya da kızıp biraz daha kırar.
        public void Insist()
        {
            if (Done || Last) return; Round++; if (rng.Value < nerve) { Win(); return; } Last = Round >= Rounds; Offer = Mathf.Max(least, Tidy(Offer - Full * .04f));
            Line = Last ? L.T("Yok artık! Ya bunu alırsın ya da apartman yöneticisini çağırırım!", "Unbelievable! Take this or I'm calling the building manager!") : L.T("Tam ücret mi? Bugün olanlardan sonra mı? Şimdi daha az veriyorum!", "Full price? After today? Now I'm offering less!");
        }
        void Win() { Offer = Full; Done = true; Line = L.T("Tamam tamam, hakkınızı yemeyeyim. Buyurun, tamamı.", "Okay, okay, you earned it. Here, the full amount."); }
    }
}
