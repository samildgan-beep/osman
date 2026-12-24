using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    public sealed class Look { public Color Shirt, Trousers, Skin, Hair, Accent; public bool Cap, Mustache; }

    /// Kesitlerden örülen insan parçaları. Uzuvlar +z boyunca uzanır; gövde +y, yüz +z.
    public static class HumanModel
    {
        public const float Thigh = .44f, Shin = .44f, Arm = .3f, Fore = .27f;
        static MeshKit.Ring R(float y, float x, float z, float o = 0, float e = 1, Color? c = null) { return new MeshKit.Ring(y, x, z, o, e, c); }
        static readonly Quaternion Id = new Quaternion(0, 0, 0, 1), Fwd = MeshKit.Rot(90, 0, 0);
        static void B(MeshKit k, float x, float y, float z, float sx, float sy, float sz, Color c, float bev = .004f, float pitch = 0, float yaw = 0, float roll = 0) { k.Box(new Vector3(x, y, z), new Vector3(sx, sy, sz), MeshKit.Rot(pitch, yaw, roll), c, bev); }
        static void S(MeshKit k, float x, float y, float z, float rx, float ry, float rz, Color c, int seg = 12) { k.Super(new Vector3(x, y, z), new Vector3(rx, ry, rz), Id, c, 1, seg); }

        public static MeshKit Hips(Look l)
        {
            var k = new MeshKit(); var belt = new Color(.16f, .1f, .07f); k.Loft(Vector3.zero, Id, l.Trousers, 24, new[] { R(-.13f, .02f, .02f), R(-.12f, .1f, .085f), R(-.05f, .172f, .125f, -.012f), R(.03f, .172f, .122f, -.008f), R(.1f, .157f, .108f), R(.13f, .152f, .104f), R(.131f, .01f, .01f) }, 3);
            k.Loft(Vector3.zero, Id, belt, 24, new[] { R(.075f, .15f, .1f), R(.076f, .166f, .115f), R(.112f, .163f, .112f), R(.113f, .15f, .1f) }); B(k, 0, .094f, .116f, .045f, .034f, .008f, new Color(.8f, .66f, .35f), .003f); foreach (int s in new[] { -1, 1 }) { B(k, s * .1f, .094f, .098f, .012f, .05f, .012f, l.Trousers, .002f); S(k, s * .078f, -.035f, -.068f, .075f, .075f, .066f, l.Trousers, 18); }
            return k;
        }

        public static MeshKit Chest(Look l)
        {
            var k = new MeshKit(); k.Loft(Vector3.zero, Id, l.Shirt, 28, new[] { R(.075f, .1f, .08f), R(.085f, .158f, .112f), R(.17f, .152f, .108f, .004f), R(.27f, .17f, .118f, .008f, .92f), R(.36f, .186f, .124f, .008f, .88f), R(.43f, .182f, .108f, .001f, .86f), R(.485f, .135f, .082f, -.004f, .95f), R(.515f, .075f, .064f, -.004f), R(.53f, .062f, .058f, -.002f), R(.531f, .02f, .02f) }, 4);
            var overall = l.Trousers; k.Loft(Vector3.zero, Id, overall, 28, new[] { R(.076f, .15f, .1f), R(.078f, .164f, .118f), R(.15f, .158f, .115f, .005f), R(.152f, .14f, .1f) }, 2); k.Super(new Vector3(0, .235f, .07f), new Vector3(.108f, .115f, .066f), Id, overall, .35f, 20); B(k, 0, .2f, .138f, .11f, .085f, .012f, overall * .85f, .005f); B(k, .035f, .225f, .147f, .008f, .07f, .008f, l.Accent, .003f);
            foreach (int s in new[] { -1, 1 })
            {
                var path = new[] { new Vector3(s * .083f, .325f, .131f), new Vector3(s * .085f, .39f, .122f), new Vector3(s * .087f, .445f, .092f), new Vector3(s * .088f, .478f, .045f), new Vector3(s * .088f, .488f, 0), new Vector3(s * .084f, .468f, -.055f), new Vector3(s * .074f, .41f, -.096f), new Vector3(s * .06f, .31f, -.11f), new Vector3(s * .048f, .13f, -.108f) }; for (int i = 0; i + 1 < path.Length; i++) for (int q = -1; q <= 1; q++) { var o = new Vector3(q * .009f, 0, 0); k.Tube(path[i] + o, path[i + 1] + o, .0085f, .0085f, overall, 8); }
                S(k, s * .083f, .333f, .1395f, .012f, .012f, .005f, new Color(.8f, .65f, .32f), 12); S(k, s * .172f, .428f, 0, .06f, .06f, .066f, l.Shirt, 18);
            }
            k.Loft(new Vector3(0, .5f, -.002f), MeshKit.Rot(8, 0, 0), l.Shirt * 1.06f, 22, new[] { R(-.02f, .07f, .068f), R(-.012f, .078f, .076f), R(.014f, .066f, .068f), R(.03f, .061f, .064f), R(.031f, .055f, .058f), R(0, .054f, .057f) }, 2); return k;
        }

        /// Başlangıç noktası çene altı hizası; boyun aşağı uzanır.
        public static MeshKit Head(Look l)
        {
            var k = new MeshKit(); var sk = l.Skin; Color lip = sk * .5f + new Color(.36f, .15f, .13f), warm = sk * .85f + new Color(.13f, .05f, .04f), h = l.Hair; var f = new Sculpt();
            // Kafatası, yüz kemiği, çene, boyun
            f.Add(0, .152f, -.012f, .0755f, .088f, .094f, sk, .01f).Add(0, .09f, .03f, .0605f, .08f, .0585f, sk, .035f).Add(0, .035f, .04f, .046f, .036f, .044f, sk, .03f).Add(0, .003f, .068f, .019f, .015f, .016f, sk, .02f).Pair(.041f, .035f, .012f, .019f, .032f, .036f, sk, .025f, false, 0, 12).Pair(.045f, .084f, .06f, .019f, .012f, .017f, warm, .022f, false, 0, 28);
            f.Add(0, -.03f, -.008f, .049f, .1f, .051f, sk, .03f).Pair(.024f, -.045f, .022f, .011f, .075f, .012f, sk, .018f, false, 18, 0, -10).Add(0, -.018f, .044f, .01f, .013f, .009f, sk, .014f);
            // Göz çukuru, kaş kemeri, burun, dudak
            f.Pair(.031f, .104f, .097f, .021f, .013f, .016f, sk, .016f, true).Pair(.031f, .124f, .078f, .024f, .0085f, .014f, sk, .014f, false, 0, 16, -4).Add(0, .1f, .084f, .0095f, .03f, .013f, sk, .012f, false, -16).Add(0, .076f, .1005f, .0115f, .0105f, .0125f, warm, .009f).Pair(.0125f, .0725f, .0915f, .0082f, .0078f, .0105f, warm, .006f).Pair(.0068f, .066f, .1005f, .0034f, .0026f, .0052f, sk * .35f, .002f, true);
            f.Add(0, .047f, .078f, .027f, .02f, .0165f, sk, .012f).Add(0, .0435f, .0925f, .021f, .0042f, .0062f, lip, .003f).Add(0, .0355f, .0915f, .0175f, .0052f, .0068f, lip, .003f).Add(0, .0397f, .099f, .0215f, .00075f, .006f, lip * .3f, .0012f, true);
            // Göz kapakları ve kulaklar
            f.Pair(.0315f, .1105f, .0815f, .0168f, .0062f, .0118f, warm, .004f, false, 18, 12, -4).Pair(.0315f, .0965f, .0805f, .0155f, .0048f, .0108f, warm, .005f, false, -14, 12).Pair(.0745f, .098f, -.004f, .0062f, .03f, .0175f, warm, .006f, false, -10, -20, 0).Pair(.0815f, .1f, -.0005f, .0045f, .017f, .008f, warm, .003f, true, -10, -20);
            // Saç; bıyık yüzeyle kaynaşır
            f.Add(0, .166f, -.024f, .0815f, .087f, .0935f, h, .003f).Add(0, .1f, -.052f, .0705f, .058f, .051f, h, .008f).Pair(.071f, .13f, .018f, .0082f, .034f, .012f, h, .004f); if (l.Mustache) f.Pair(.012f, .0525f, .095f, .0155f, .0058f, .0072f, h, .004f, false, 0, 14, -14).Pair(.027f, .0475f, .0855f, .009f, .0048f, .006f, h, .004f, false, 0, 30, -30);
            f.Pair(.024f, .1255f, .0925f, .0105f, .0032f, .0042f, h, .002f, false, 0, 10, 8).Pair(.041f, .125f, .0825f, .0095f, .0028f, .004f, h, .002f, false, 0, 36, -14); f.Mesh(k, new Vector3(-.1f, -.125f, -.13f), new Vector3(.1f, .27f, .125f), .0034f);
            foreach (int s in new[] { -1, 1 }) { S(k, s * .031f, .1035f, .0768f, .0128f, .0126f, .0126f, new Color(.93f, .92f, .9f), 18); S(k, s * .0316f, .1035f, .0868f, .0058f, .006f, .0034f, new Color(.27f, .17f, .09f), 14); S(k, s * .0317f, .1035f, .0891f, .0028f, .003f, .0018f, new Color(.015f, .015f, .015f), 10); S(k, s * .0317f + .0018f, .1055f, .0902f, .0009f, .0009f, .0008f, Color.white, 6); }
            if (l.Cap) { var c = l.Accent; k.Loft(new Vector3(0, .012f, -.004f), Id, c, 32, new[] { R(.138f, .07f, .09f, -.006f), R(.139f, .085f, .104f, -.006f), R(.17f, .0875f, .1055f, -.007f), R(.21f, .081f, .097f, -.009f), R(.243f, .056f, .069f, -.011f), R(.258f, .02f, .025f, -.011f), R(.261f, .002f, .002f, -.011f) }, 3); k.Super(new Vector3(0, .152f, .118f), new Vector3(.067f, .0045f, .062f), MeshKit.Rot(13, 0, 0), c * .85f, .75f, 24); S(k, 0, .273f, -.015f, .007f, .004f, .007f, c * .8f, 10); k.Super(new Vector3(0, .197f, .092f), new Vector3(.024f, .017f, .005f), MeshKit.Rot(-17, 0, 0), Color.white * .95f, .6f, 16); k.Super(new Vector3(0, .197f, .097f), new Vector3(.015f, .0035f, .002f), MeshKit.Rot(-17, 0, 0), l.Shirt, .5f, 10); }
            return k;
        }

        public static MeshKit UpperArm(Look l)
        {
            var k = new MeshKit(); var sh = l.Shirt; k.Loft(Vector3.zero, Fwd, sh, 18, new[] { R(-.05f, .012f, .012f), R(-.035f, .042f, .042f), R(0, .06f, .06f), R(.08f, .057f, .056f), R(.16f, .054f, .052f), R(.18f, .056f, .054f), R(.195f, .055f, .053f), R(.196f, .04f, .04f) }, 3); k.Loft(Vector3.zero, Fwd, l.Skin, 16, new[] { R(.15f, .04f, .04f), R(.2f, .043f, .044f), R(.26f, .039f, .039f), R(Arm, .037f, .037f), R(Arm + .035f, .01f, .01f) }, 3); return k;
        }
        public static MeshKit ForeArm(Look l) { var k = new MeshKit(); k.Loft(Vector3.zero, Fwd, l.Skin, 16, new[] { R(-.036f, .01f, .01f), R(-.01f, .035f, .036f), R(.05f, .043f, .04f), R(.11f, .038f, .035f), R(.19f, .029f, .025f), R(Fore, .026f, .021f) }, 3); return k; }

        /// Avuç -y'ye bakar, parmaklar +z; grip: parmaklar kıvrık.
        public static MeshKit Hand(Look l, int side)
        {
            var k = new MeshKit(); var g = new Color(.8f, .55f, .2f); var cuff = g * .7f; k.Loft(new Vector3(0, 0, -.03f), Fwd, cuff, 16, new[] { R(0, .026f, .022f), R(.001f, .036f, .031f), R(.03f, .034f, .029f), R(.031f, .025f, .02f) }); k.Super(new Vector3(0, 0, .042f), new Vector3(.043f, .017f, .048f), Id, g, .55f, 18);
            for (int i = 0; i < 4; i++) { float x = -.031f + i * .0205f, len = i == 0 || i == 3 ? .03f : .036f; var a = new Vector3(x, .002f, .08f); var b = a + new Vector3(0, -.006f, len); var c = b + new Vector3(0, -.017f, len * .55f); var d = c + new Vector3(0, -.02f, .004f); k.Tube(a, b, .0115f, .0108f, g, 10); k.Tube(b, c, .0108f, .0102f, g, 10); k.Tube(c, d, .0102f, .009f, g, 10); }
            k.Tube(new Vector3(-side * .032f, -.002f, .02f), new Vector3(-side * .055f, -.008f, .055f), .014f, .012f, g, 10); k.Tube(new Vector3(-side * .055f, -.008f, .055f), new Vector3(-side * .054f, -.018f, .083f), .012f, .01f, g, 10); return k;
        }

        public static MeshKit ThighPart(Look l) { var k = new MeshKit(); k.Loft(Vector3.zero, Fwd, l.Trousers, 20, new[] { R(-.07f, .02f, .02f), R(-.04f, .075f, .08f), R(.04f, .09f, .095f), R(.18f, .08f, .085f), R(.34f, .064f, .067f), R(Thigh, .06f, .062f), R(Thigh + .055f, .012f, .012f) }, 3); return k; }
        public static MeshKit ShinPart(Look l) { var k = new MeshKit(); var t = l.Trousers; k.Loft(Vector3.zero, Fwd, t, 20, new[] { R(-.058f, .012f, .012f), R(-.02f, .058f, .06f), R(.08f, .061f, .066f, .008f), R(.2f, .057f, .061f, .008f), R(.33f, .055f, .057f, .002f), R(.37f, .059f, .061f), R(.4f, .058f, .06f), R(.401f, .04f, .04f) }, 3); return k; }
        /// Bilek merkezde, burun +z.
        public static MeshKit Boot(Look l)
        {
            var k = new MeshKit(); Color b = new Color(.42f, .26f, .13f), sole = new Color(.09f, .08f, .07f); k.Loft(new Vector3(0, -.055f, 0), Id, b, 20, new[] { R(.012f, .046f, .125f, .055f, .75f), R(.04f, .046f, .12f, .053f, .8f), R(.065f, .042f, .085f, .025f), R(.09f, .042f, .056f, .003f), R(.15f, .046f, .054f, -.002f), R(.151f, .03f, .03f) }, 3); k.Loft(new Vector3(0, -.055f, 0), Id, sole, 20, new[] { R(0, .02f, .04f, .055f, .7f), R(.001f, .05f, .134f, .055f, .7f), R(.022f, .052f, .137f, .055f, .7f), R(.023f, .04f, .12f, .055f, .7f) }); for (int i = 0; i < 5; i++) k.Tube(new Vector3(-.021f, .012f + i * .012f, .088f - i * .0145f), new Vector3(.021f, .012f + i * .012f, .088f - i * .0145f), .0032f, .0032f, new Color(.85f, .75f, .5f), 6); return k;
        }
    }
}
