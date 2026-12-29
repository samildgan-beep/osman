using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    /// Ev sahibinin aklı: gün boyu ne olduğunu hatırlar, kızar, yavaş yavaş yatışır; sözünü ona göre seçer.
    public sealed class HostMind
    {
        public const int Patience = 3; /// Üçüncü çizikte sabrı taşar
        public readonly Hostess Who; public float Anger, Worry, Joy; public int Scratches, Wrecks, Falls, Walls, Broken, Clean; public string Worst;
        readonly Rng rng; readonly Dictionary<Talk, List<int>> bag = new Dictionary<Talk, List<int>>(); readonly Dictionary<Talk, int> last = new Dictionary<Talk, int>(); float worst;

        public HostMind(Hostess who, int seed) { Who = who; rng = new Rng(seed ^ 0x71C3); }

        public bool Cross { get { return Anger > .45f; } }
        public bool Spotless { get { return Scratches + Wrecks + Falls + Walls + Broken == 0; } }

        /// Öfke kendi huyuna göre, yarılanarak geçer; endişe birkaç saniyede, sevinç bir iki dakikada.
        public void Tick(float dt) { Anger *= Mathf.Pow(.5f, dt / Who.Cool); Worry = Mathf.MoveTowards(Worry, 0, dt / 7); Joy *= Mathf.Pow(.5f, dt / 60); }

        /// Eşyanın gözündeki değeri: pahalı ve kırılgan olan kıymetlidir.
        public static float Value(ItemDef d) { return Mathf.Clamp01(d.Pay / 320f * .75f + d.Fragile * .3f); }
        public static bool Precious(ItemDef d) { return Value(d) >= .38f; }

        /// Çizik gördü (look 2: çok hasarlı). Ne diyeceğini döndürür: önce uyarır, ikincide hatırlatır, üçüncüde patlar.
        public Talk Scratched(ItemDef d, int look)
        {
            float v = Value(d); Scratches++; if (look > 1) Wrecks++; if (v * look >= worst) { worst = v * look; Worst = d.Name; }
            Anger = Mathf.Clamp01(Anger + (.14f + .22f * v) * Who.Temper * (look > 1 ? 1.8f : 1)); Joy *= .4f;
            if (Scratches >= Patience) { Anger = Mathf.Max(Anger, .9f); return Talk.FedUp; }
            return look > 1 ? Talk.Wreck : Scratches == 2 ? Talk.Again : Precious(d) ? Talk.Dear : Talk.Scratch;
        }
        public void Fell() { Falls++; Worry = 1; Anger = Mathf.Clamp01(Anger + .07f * Who.Temper); }
        public void Hit() { Walls++; Worry = Mathf.Max(Worry, .8f); Anger = Mathf.Clamp01(Anger + .05f * Who.Temper); }
        public void Smashed() { Broken++; Worry = 1; Anger = Mathf.Clamp01(Anger + .18f * Who.Temper); }
        /// Eşya sağlam yerine kondu: içi rahatlar.
        public void Pleased() { Clean++; Joy = Mathf.Clamp01(Joy + .5f); Anger *= .75f; Worry = 0; }

        /// Pazarlıkta ne kadar haklı: 0 kusursuz gün, 1 felaket.
        public float Grievance { get { return Spotless ? 0 : Mathf.Clamp01(Scratches * .15f + Wrecks * .22f + Falls * .1f + Walls * .045f + Broken * .14f + Anger * .15f - Clean * .03f); } }

        /// Gün boyu olanların sayımı: "two scratches, a fall and three marks on the wall"
        public string Tally()
        {
            var l = new List<string>(); int s = Scratches - Wrecks; if (Wrecks > 0) l.Add(L.T("paramparça " + Worst, "a wrecked " + Worst).ToLowerInvariant());
            if (s > 0) l.Add(L.T(s + " çizik", Count(s, "a scratch", "scratches"))); if (Falls > 0) l.Add(L.T(Falls + " düşen eşya", Count(Falls, "one bad fall", "bad falls"))); if (Broken > 0) l.Add(L.T("kırılan saksı, vazo", Broken == 1 ? "a broken pot" : "broken pots")); if (Walls > 0) l.Add(L.T("duvarda " + Walls + " iz", Count(Walls, "a mark on the wall", "marks on the walls")));
            if (l.Count == 0) return L.T("çok da kusursuz sayılmaz", "a few little things"); string r = l[0]; for (int i = 1; i < l.Count; i++) r += (i == l.Count - 1 ? L.T(" ve ", " and ") : ", ") + l[i]; return r;
        }
        static readonly string[] Words = { "no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine" };
        static string Count(int n, string one, string many) { return n == 1 ? one : (n < 10 ? Words[n] : n.ToString()) + " " + many; }

        /// Torbadan çeker: bütün sözler bitmeden hiçbiri yinelenmez, torba yenilenince de son söylenen başa gelmez.
        public string Pick(Talk t)
        {
            var a = Who.Words(t); List<int> b; if (!bag.TryGetValue(t, out b)) bag[t] = b = new List<int>(); if (b.Count == 0) for (int i = 0; i < a.Length; i++) b.Add(i);
            int was; if (!last.TryGetValue(t, out was)) was = -1; int k = rng.Int(0, b.Count); if (b[k] % a.Length == was && b.Count > 1) k = (k + 1) % b.Count; int n = b[k] % a.Length; b.RemoveAt(k); last[t] = n; return a[n];
        }
        /// Sözdeki yer tutucuları doldurur; cümle başındaysa büyük harfle başlar.
        public static string Fill(string s, string item, string room, string side, string treat, string list)
        {
            s = Put(s, "{item}", item); s = Put(s, "{room}", room); s = Put(s, "{side}", side); s = Put(s, "{treat}", treat); return Put(s, "{list}", list);
        }
        static string Put(string s, string key, string v)
        {
            for (int i; (i = s.IndexOf(key, System.StringComparison.Ordinal)) >= 0;) { string w = v ?? ""; int k = i - 1; while (k >= 0 && s[k] == ' ') k--; if (w.Length > 0 && (k < 0 || s[k] == '.' || s[k] == '!' || s[k] == '?')) w = char.ToUpperInvariant(w[0]) + w.Substring(1); s = s.Substring(0, i) + w + s.Substring(i + key.Length); } return s;
        }
    }
}
