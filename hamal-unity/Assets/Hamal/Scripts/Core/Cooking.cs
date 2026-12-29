using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    public enum Dish { None, Beans, Soup, Meatballs, Eggs }

    /// Bir buhar ya da duman bulutçuğu: yeri, boyu, saydamlığı.
    public struct Puff { public Vector3 At; public float Size, Alpha, Spin; }
    /// Tüten yer. Smoke 0: tencereden çıkan beyaz buhar, 1: tavadan çıkan gri duman.
    public struct SteamSpec { public Vector3 Pos; public float Smoke, Power; }

    public static class Cooking
    {
        public static Dish Pick(int seed) { return (Dish)(1 + new Rng(seed ^ 0x77A1).Int(0, 4)); }
        public static string Name(Dish d) { return d == Dish.Beans ? L.T("kuru fasulye", "bean stew") : d == Dish.Soup ? L.T("mercimek çorbası", "lentil soup") : d == Dish.Meatballs ? L.T("köfte", "meatballs") : L.T("menemen", "menemen"); }
        public static string Smell(Dish d) { return L.T("Mutfakta " + Name(d) + " pişiyor, mis gibi kokuyor!", "Something smells great: " + Name(d) + " on the stove!"); }

        public const int Plume = 22, Haze = 12; public const float Life = 3.4f, HazeLife = 14;
        static float Hash(int n) { float s = Mathf.Sin(n * 12.9898f + 4.1f) * 43758.547f; return s - Mathf.FloorToInt(s); }
        /// Bir kaynaktan yükselen i. bulutçuk. window: pencerenin yönü (kaynaktan), draught 0..1: ne kadar açık.
        public static Puff Rise(SteamSpec s, int i, float time, Vector3 window, float draught)
        {
            float life = Life * (.8f + .4f * Hash(i + 3)), at = time / life + i / (float)Plume; int turn = Mathf.FloorToInt(at); float u = at - turn; int k = i * 31 + turn * 7; float up = 1.32f * (1 - (1 - u) * (1 - u) * (.55f + .45f * (1 - u))), sway = u * (.1f + .12f * Hash(k));
            var v = new Vector3((Hash(k + 1) - .5f) * .1f + Mathf.Sin(time * .7f + k) * sway - u * u * .28f, up, (Hash(k + 2) - .5f) * .1f + Mathf.Cos(time * .55f + k * 1.7f) * sway); window.y = -.15f; v += window * (draught * u * u * .75f);
            float fade = Mathf.Clamp01(u / .1f) * (1 - u) * Mathf.Sqrt(1 - u); return new Puff { At = s.Pos + v, Size = Mathf.Lerp(.09f, .52f, u) * (.85f + .3f * Hash(k + 4)), Alpha = fade * s.Power * Mathf.Lerp(.42f, .3f, s.Smoke), Spin = k * 1.3f + u * (Hash(k + 5) - .5f) * 2 };
        }
        /// Mutfağın tavanında biriken ince pus; pencere açılınca dağılır.
        public static Puff Drift(BuildingPlan p, int i, float time, float draught)
        {
            float at = time / HazeLife + i / (float)Haze; int turn = Mathf.FloorToInt(at); float u = at - turn; int k = i * 17 + turn * 5; float x0 = p.Ax0 + .6f, x1 = p.MidX - .7f, z0 = p.BackZ + .6f, z1 = p.D - .6f; var v = new Vector3(Mathf.Lerp(x1, Mathf.Lerp(x0, x1, Hash(k)), Mathf.Sqrt(u)), p.FloorY + 2.02f + .22f * Hash(k + 1), Mathf.Lerp(z0, z1, Mathf.Lerp(.7f, Hash(k + 2), u)));
            return new Puff { At = v, Size = 1.1f + .5f * u, Alpha = .1f * Mathf.Sin(u * Mathf.PI) * (1 - .85f * draught), Spin = k + u * .5f };
        }
    }

    public sealed partial class BuildingPlan
    {
        public Dish Dish; public readonly List<SteamSpec> Steams = new List<SteamSpec>(); /// Ocağın ortası (ses buradan gelir)
        public Vector3 Stove;
        public Vector3 KitchenWindow { get { return new Vector3(Ax0 + AW * .25f, FloorY + 1.55f, D); } }

        /// Ocağın ön gözlerinde pişen yemek: yanan ateş, tencere, tava, doğranmış sebze.
        void Cook(Dish dish)
        {
            Dish = dish; float y = FloorY + .912f, x = MidX - .67f + .18f, oz = D - 1.7f, z0 = oz + .14f, z1 = oz - .14f; Stove = new Vector3(x, y, oz); var steel = C(.76f,.78f,.8f); var white = C(.95f,.94f,.9f);
            foreach (float z in new[] { z0, z1 }) { for (int i = 0; i < 12; i++) { float a = i * 30 * Mathf.Deg2Rad; Pc(x + Mathf.Cos(a) * .06f, y + .012f, z + Mathf.Sin(a) * .06f, .014f, .026f, .014f, Mat.Glow, i % 3 == 0 ? C(.75f,.5f,.25f) : C(.2f,.42f,.95f), Form.Ball); } for (int i = 0; i < 4; i++) { float a = (45 + i * 90) * Mathf.Deg2Rad; Pc(x + Mathf.Cos(a) * .075f, y + .02f, z + Mathf.Sin(a) * .075f, .09f, .008f, .01f, Mat.Rubber, Iron, Form.Box, 0, 0, -(45 + i * 90)); } }
            bool pan = dish == Dish.Meatballs || dish == Dish.Eggs; float t = y + .025f;
            // Tencere her yemekte var; tava yemeklerinde içinde pilav pişer, kapağı aralıktır
            var broth = dish == Dish.Beans ? C(.72f,.27f,.1f) : dish == Dish.Soup ? C(.86f,.52f,.15f) : white * .95f; Pc(x, t + .07f, z0, .24f, .14f, .24f, Mat.Metal, steel, Form.CylY, .012f); Pc(x, t + .1405f, z0, .222f, .003f, .222f, Mat.Rubber, C(.2f,.2f,.2f), Form.CylY, -1); Pc(x, t + .143f, z0, .212f, .004f, .212f, Mat.Enamel, broth, Form.CylY, -1); foreach (int s in new[] { -1, 1 }) Pc(x + s * .13f, t + .1f, z0, .04f, .014f, .07f, Mat.Rubber, Iron, Form.Box, .005f); var r = new Rng((int)dish * 91);
            for (int i = 0; i < (dish == Dish.Soup ? 5 : 26); i++) { float a = r.Range(0, 6.28f), q = Mathf.Sqrt(r.Value) * .092f; Pc(x + Mathf.Cos(a) * q, t + .146f, z0 + Mathf.Sin(a) * q, .02f, .01f, .013f, Mat.Enamel, dish == Dish.Beans ? C(.93f,.84f,.66f) : dish == Dish.Soup ? C(.75f,.2f,.08f) : white, Form.Ball, 0, 0, r.Range(0, 180)); }
            if (!pan) Pc(x + .02f, t + .22f, z0 + .02f, .012f, .26f, .012f, Mat.Wood, C(.7f,.5f,.3f), Form.CylY, 0, 16, 0, -14); Steams.Add(new SteamSpec { Pos = new Vector3(x, t + .15f, z0), Power = pan ? .75f : 1 });
            if (pan)
            {
                Pc(x, t + .02f, z1, .25f, .04f, .25f, Mat.Rubber, C(.09f,.09f,.095f), Form.CylY, .008f); Pc(x, t + .0405f, z1, .225f, .003f, .225f, Mat.Screen, C(.12f,.1f,.08f), Form.CylY, -1); Pc(x - .1f, t + .034f, z1 - .17f, .022f, .018f, .2f, Mat.Rubber, Iron, Form.Box, .006f, 0, 28);
                if (dish == Dish.Meatballs) for (int i = 0; i < 7; i++) { float a = i * 60 * Mathf.Deg2Rad, q = i == 6 ? 0 : .072f; Pc(x + Mathf.Cos(a) * q, t + .052f, z1 + Mathf.Sin(a) * q, .058f, .026f, .048f, Mat.Asphalt, C(.45f,.24f,.12f), Form.Ball, 0, 0, i * 40); }
                else { Pc(x, t + .044f, z1, .21f, .008f, .21f, Mat.Enamel, C(.86f,.34f,.12f), Form.CylY, .003f); for (int i = 0; i < 16; i++) { float a = r.Range(0, 6.28f), q = Mathf.Sqrt(r.Value) * .085f; Pc(x + Mathf.Cos(a) * q, t + .049f, z1 + Mathf.Sin(a) * q, .034f, .012f, .026f, Mat.Enamel, i % 4 == 0 ? C(.3f,.55f,.18f) : C(.97f,.8f,.32f), Form.Ball, 0, 0, i * 50); } }
                Steams.Add(new SteamSpec { Pos = new Vector3(x, t + .05f, z1), Smoke = 1, Power = .9f });
            }
            else { Pc(x, t + .055f, z1, .2f, .11f, .2f, Mat.Enamel, C(.25f,.42f,.6f), Form.CylY, .014f); Pc(x, t + .115f, z1, .205f, .02f, .205f, Mat.Enamel, C(.28f,.46f,.65f), Form.Ball); Pc(x, t + .135f, z1, .03f, .025f, .03f, Mat.Rubber, Iron, Form.Ball); Steams.Add(new SteamSpec { Pos = new Vector3(x - .08f, t + .12f, z1), Power = .35f }); }
            // Ocağın yanında kesme tahtası (tezgâhın eviye yönünde)
            float bz = oz - .52f; P(x - .08f, y - .012f, bz - .17f, x + .16f, y + .008f, bz + .15f, Mat.Wood, C(.72f,.54f,.34f), Form.Box, .006f); for (int i = 0; i < 4; i++) Pc(x - .02f + i * .03f, y + .022f, bz + .07f, .008f, .05f, .05f, Mat.Enamel, C(.82f,.16f,.1f), Form.CylX, .002f); Pc(x + .07f, y + .032f, bz - .08f, .06f, .055f, .06f, Mat.Enamel, C(.82f,.16f,.1f), Form.Ball); Pc(x, y + .034f, bz - .09f, .062f, .06f, .062f, Mat.Enamel, C(.86f,.7f,.45f), Form.Ball); P(x - .05f, y + .009f, bz - .02f, x + .07f, y + .012f, bz + .015f, Mat.Metal, steel, Form.Box, -1); P(x + .07f, y + .006f, bz - .012f, x + .15f, y + .022f, bz + .01f, Mat.Rubber, Iron, Form.Box, .004f);
        }
    }
}
