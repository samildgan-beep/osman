using UnityEngine;

namespace Hamal.Core
{
    public enum Advise { None, Right, Left, Forward, Back, Up, Down, Turn, Clear }

    /// Öbür taşıyıcının yol tarifi: eşya bu gidişle bir yere takılacaksa en az hangi yana kayınca geçeceğini söyler.
    public static class Guide
    {
        /// blocked(kayma, çevir): eşya görüş çerçevesinde (x sağ, y yukarı, z ileri) bu kadar kayıp gidiş yönünde ilerlese takılır mı? sideways: oyuncu yan yan gidiyor.
        public static Advise Look(System.Func<Vector3, bool, bool> blocked, bool sideways, out float amount)
        {
            amount = 0; if (!blocked(Vector3.zero, false)) return Advise.None; Vector3 a = sideways ? Vector3.forward : Vector3.right;
            for (float d = .1f; d < .56f; d += .09f) { amount = d; if (!blocked(a * d, false)) return sideways ? Advise.Forward : Advise.Right; if (!blocked(a * -d, false)) return sideways ? Advise.Back : Advise.Left; }
            foreach (float d in new[] { .15f, .3f }) { amount = d; if (!blocked(Vector3.up * d, false)) return Advise.Up; if (!blocked(Vector3.up * -d, false)) return Advise.Down; }
            amount = 0; return !blocked(Vector3.zero, true) ? Advise.Turn : Advise.Back;
        }

        /// Sözler sırayla değişir. usta: konuşan usta mı (çırağa seslenir).
        public static string Say(Advise a, float amount, bool usta, int n)
        {
            string you = usta ? L.T("oğlum", "kid") : L.T("usta", "boss"), little = amount < .3f ? L.T("Az ", "A bit ") : ""; bool odd = n % 2 == 1;
            switch (a)
            {
                case Advise.Right: return little == "" ? L.T("Sağa, sağa " + you + "!", "Right, go right, " + you + "!") : odd ? L.T("Az daha sağa " + you, "A bit more right, " + you) : L.T("Az sağa " + you, "A bit right, " + you);
                case Advise.Left: return little == "" ? L.T("Sola, sola " + you + "!", "Left, go left, " + you + "!") : odd ? L.T("Az daha sola " + you, "A bit more left, " + you) : L.T("Az sola " + you, "A bit left, " + you);
                case Advise.Forward: return L.T("Az ileri " + you, "A bit forward, " + you);
                case Advise.Back: return odd ? L.T("Dur dur, az geri gel " + you, "Stop, step back a bit, " + you) : L.T("Az geri " + you, "Back a bit, " + you);
                case Advise.Up: return L.T("Az kaldır " + you + ", altı takılıyor", "Lift it a bit, " + you + ", the bottom catches");
                case Advise.Down: return L.T("Az indir " + you + ", üstü değecek", "Lower it a bit, " + you + ", the top will hit");
                case Advise.Turn: return L.T("Böyle geçmez " + you + ", çevir", "It won't fit like this, " + you + ", turn it");
                case Advise.Clear: return odd ? L.T("Tamam, gel gel!", "Good, keep coming!") : L.T("Oldu, geç " + you, "That's it, go on, " + you);
                default: return "";
            }
        }
        public static Vector2 Arrow(Advise a) { switch (a) { case Advise.Right: return new Vector2(1, 0); case Advise.Left: return new Vector2(-1, 0); case Advise.Back: case Advise.Down: return new Vector2(0, -1); case Advise.Up: case Advise.Forward: return new Vector2(0, 1); default: return new Vector2(0, 0); } }
    }
}
