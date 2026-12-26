using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    /// Çırağın kendi başına yürüdüğü yol: kasa → rampa → giriş → merdivenler → daire kapısı → koridor → odalar. Bir ağaçtır; iki nokta arasında tek yol vardır.
    public sealed class Walkway
    {
        readonly BuildingPlan p; readonly List<Vector3> at = new List<Vector3>(); readonly List<int> up = new List<int>(); readonly List<bool> steep = new List<bool>(); readonly int[] room = new int[4];

        /// Kapıdan, içeride bekleyen ev sahibine değmeden, biraz yandan geçilir
        public const float Aside = .13f;

        public Walkway(BuildingPlan plan)
        {
            p = plan; float xa = p.W / 2, xb = p.W + p.Gap + p.W / 2, Y = p.FloorY, x1 = p.Ax0 + p.AW * .25f, x2 = p.Ax0 + p.AW * .75f;
            int n = Add(-1, p.TruckX, BuildingPlan.TruckFloor, p.TruckFront + .5f); n = Add(n, p.TruckX, BuildingPlan.TruckFloor, p.TruckBack - .25f); n = Add(n, p.TruckX, 0, p.TruckBack + 2.45f, true); n = Add(n, p.SW / 2, 0, -.7f); n = Add(n, p.SW / 2, 0, .7f);
            for (int f = 0; f < p.Floor; f++) { float y = f * BuildingPlan.H, mid = y + BuildingPlan.H / 2, top = y + BuildingPlan.H; n = Add(n, xa, y, p.S0 - .35f); n = Add(n, xa, mid, p.S1 + .45f, true); n = Add(n, xb, mid, p.S1 + .45f); n = Add(n, xb, top, p.S0 - .35f, true); }
            n = Add(n, p.SW - .45f, Y, p.CorrZ - Aside); n = Add(n, p.Ax0 + .55f, Y, p.CorrZ - Aside); int left = Add(n, x1, Y, p.CorrZ), right = Add(left, x2, Y, p.CorrZ);
            room[(int)Room.Living] = Add(right, x2, Y, p.FrontDepth - .6f); room[(int)Room.Bath] = Add(right, x2, Y, p.BackZ + .6f); room[(int)Room.Bedroom] = Add(left, x1, Y, p.FrontDepth - .6f); room[(int)Room.Kitchen] = Add(left, x1, Y, p.BackZ + .6f);
        }
        int Add(int parent, float x, float y, float z, bool slope = false) { at.Add(new Vector3(x, y, z)); up.Add(parent); steep.Add(slope); return at.Count - 1; }

        /// Noktanın bağlandığı yol parçası (alt ucu child) ve o parça üstündeki yeri.
        void Anchor(Vector3 v, out int child, out Vector3 on)
        {
            Room r; if (InRoom(p, v, out r)) { child = room[(int)r]; on = at[child]; return; } child = 1; on = at[1]; float best = 1e9f;
            for (int i = 1; i < at.Count; i++)
            {
                if (System.Array.IndexOf(room, i) >= 0) continue; Vector3 a = at[up[i]], d = at[i] - a; float t = Mathf.Clamp01(Vector3.Dot(v - a, d) / Mathf.Max(1e-4f, d.sqrMagnitude)); var q = a + d * t; var o = v - q; o.y *= 4; if (o.sqrMagnitude < best) { best = o.sqrMagnitude; child = i; on = q; }
            }
        }
        public static bool InRoom(BuildingPlan p, Vector3 v, out Room r)
        {
            bool front = v.z < p.FrontDepth + .05f, left = v.x < p.MidX; r = front ? left ? Room.Bedroom : Room.Living : left ? Room.Kitchen : Room.Bath; return HostPath.InFlat(p, v) && (front || v.z > p.BackZ - .05f);
        }

        /// Bu nokta merdivende ya da rampada mı? (eşya buraya bırakılmaz)
        public bool Steep(Vector3 v) { int c; Vector3 q; Anchor(v, out c, out q); return steep[c] && (q - at[c]).magnitude > .1f && (q - at[up[c]]).magnitude > .1f; }

        /// from'dan to'ya geçilecek noktalar; sonuncusu to'dur.
        public List<Vector3> Path(Vector3 from, Vector3 to)
        {
            var r = new List<Vector3>(); int a, b; Vector3 pa, pb; Anchor(from, out a, out pa); Anchor(to, out b, out pb); if (a == b) { r.Add(to); return r; }
            var ua = Climb(a); var ub = Climb(b); if ((from - pa).magnitude > .5f) r.Add(pa); int k = ua.IndexOf(b);
            if (k >= 0) for (int i = 0; i <= k; i++) r.Add(at[ua[i]]);
            else
            {
                int j = ub.IndexOf(a); if (j < 0) for (int i = 0; ; i++) { j = ub.IndexOf(ua[i]); r.Add(at[ua[i]]); if (j >= 0) { j--; break; } } for (; j >= 0; j--) r.Add(at[ub[j]]);
            }
            if ((pb - to).magnitude > .3f) r.Add(pb); r.Add(to); return r;
        }
        List<int> Climb(int i) { var r = new List<int>(); for (i = up[i]; i >= 0; i = up[i]) r.Add(i); return r; }
    }

    /// Çırağın tek başına işleri ve sözleri.
    public static class Helper
    {
        /// Tek kişinin rahatça götürdüğü küçük eşya
        public static bool Small(ItemDef d) { return d.Mass <= 26 && Mathf.Max(d.Size.x, Mathf.Max(d.Size.y, d.Size.z)) <= 1.05f; }

        /// Duvara sıkıştırılınca: her seferinde biraz daha kızar. usta: konuşan usta mı.
        public static string Squeezed(int n, bool usta)
        {
            string[] tr = { "Usta dur, duvara sıkıştırdın beni!", "Yavaş usta, nefes alamıyorum burada!", "Usta gözünü seveyim, arkam duvar, duvar!", "Yeter be usta! Eşya mı taşıyoruz, beni mi eziyorsun?", "Bir daha sıkıştırırsan bırakır giderim, haberin olsun!" };
            string[] en = { "Whoa, boss! You're pinning me to the wall!", "Easy, boss! I can't breathe back here!", "Boss, there's a WALL behind me! Back up!", "Enough, boss! Are we moving furniture or flattening me?", "Squash me one more time and I quit, I swear!" };
            n = Mathf.Min(n, tr.Length - 1); return usta ? L.T(tr[n].Replace("Usta", "Oğlum").Replace("usta", "oğlum"), en[n].Replace("boss", "kid").Replace("Boss", "Kid")) : L.T(tr[n], en[n]);
        }
    }
}
