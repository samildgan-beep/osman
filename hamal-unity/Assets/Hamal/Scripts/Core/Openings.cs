using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    /// Elle açılıp kapanan bir yer: boşluğun ortası, yarı ölçüsü, nereden ve ne kadar uzaktan yetişilir.
    public sealed class OpenSpot
    {
        public Vector3 C, Half; public float Far;
        /// Pencereye yalnızca kendi odasından yetişilir: ayağın x aralığı ve dışarının yönü (±1 z). Out 0: iki yandan da açılan apartman kapısı.
        public float X0, X1; public int Out;

        public bool Reach(Vector3 feet)
        {
            float up = C.y - feet.y; if (up < .3f || up > 2.2f) return false;
            if (Out != 0 ? (feet.z - C.z) * Out > 0 || feet.x < X0 || feet.x > X1 : feet.z > C.z && (feet.x < X0 || feet.x > X1)) return false;
            float dx = Mathf.Max(0, Mathf.Abs(feet.x - C.x) - Half.x), dz = Mathf.Max(0, Mathf.Abs(feet.z - C.z) - Half.z); return dx * dx + dz * dz < Far * Far;
        }
        /// Bakış çizgisi boşluğa değiyorsa uzaklığı, değmiyorsa -1.
        public float Hit(Vector3 eye, Vector3 dir)
        {
            const float pad = .08f; float near = 0, far = 1e9f;
            for (int i = 0; i < 3; i++)
            {
                float o = At(eye, i) - At(C, i), d = At(dir, i), h = At(Half, i) + pad; if (Mathf.Abs(d) < 1e-6f) { if (Mathf.Abs(o) > h) return -1; continue; }
                float a = (-h - o) / d, b = (h - o) / d; near = Mathf.Max(near, Mathf.Min(a, b)); far = Mathf.Min(far, Mathf.Max(a, b));
            }
            return near <= far ? near : -1;
        }
        static float At(Vector3 v, int i) { return i == 0 ? v.x : i == 1 ? v.y : v.z; }

        /// Yetişilenlerden bakılanı seçer: önce tam üstüne bakılan, yoksa bakışa en yakın olan. direct: tam üstüne bakılıyor, uzaklığı.
        public static int Pick(IList<OpenSpot> all, Vector3 eye, Vector3 dir, Vector3 feet, out float direct)
        {
            int pick = -1; float best = 1e9f; direct = -1;
            for (int i = 0; i < all.Count; i++) if (all[i].Reach(feet)) { float d = all[i].Hit(eye, dir); if (d >= 0 && d < best) { best = d; pick = i; } }
            if (pick >= 0) { direct = best; return pick; }
            best = .9f; for (int i = 0; i < all.Count; i++) if (all[i].Reach(feet)) { float k = Vector3.Dot(dir, (all[i].C - eye).normalized); if (k > best) { best = k; pick = i; } }
            return pick;
        }
    }

    /// Dışa açılan iki kanatlı pencere. Base: boşluğun alt orta noktası.
    public sealed class WindowSpec
    {
        public const float Ring = .035f, OpenAngle = 88;
        public Vector3 Base; public float Width, Height; public OpenSpot Spot;
        int Out { get { return Spot.Out; } }
        float Leaf { get { return Width / 2 - Ring - .003f; } }

        /// side -1: soldaki, +1: sağdaki kanat. Kanat kendi menteşesinden +x'e uzanır.
        public Vector3 Hinge(int side) { return Base + new Vector3(side * (Width / 2 - Ring), 0, 0); }
        public float Yaw(int side) { return side < 0 ? 0 : 180; }
        public float Swing(int side) { return side * Out * OpenAngle; }

        /// Kanadın parçaları, menteşeye göre.
        public List<Box> Sash(int side)
        {
            const float w = .045f, t = .022f; float len = Leaf, y0 = Ring + .003f, y1 = Height - Ring - .003f; var white = new Color(.97f, .97f, .95f); var r = new List<Box>();
            r.Add(Box.MinMax(0, y0, -t, len, y0 + w, t, Mat.Enamel, white, Solid.Visual)); r.Add(Box.MinMax(0, y1 - w, -t, len, y1, t, Mat.Enamel, white, Solid.Visual)); r.Add(Box.MinMax(0, y0 + w, -t, w, y1 - w, t, Mat.Enamel, white, Solid.Visual)); r.Add(Box.MinMax(len - w, y0 + w, -t, len, y1 - w, t, Mat.Enamel, white, Solid.Visual));
            r.Add(Box.MinMax(w, y0 + w, -.006f, len - w, y1 - w, .006f, Mat.Glass, new Color(.7f, .85f, .9f), Solid.Visual));
            float z = side * Out * .034f; r.Add(new Box(new Vector3(len - w / 2, Height * .45f, z), new Vector3(.02f, .12f, .024f), Mat.Metal, new Color(.8f, .7f, .4f), Solid.Visual)); return r; // kol içeride kalır
        }

        /// Kanadın binadaki parçaları (önizleme ve denetim için); open: 0 kapalı, 1 açık.
        public List<Box> Placed(int side, float open)
        {
            float yaw = Yaw(side) + Swing(side) * open, c = Mathf.Cos(yaw * Mathf.Deg2Rad), s = Mathf.Sin(yaw * Mathf.Deg2Rad); var h = Hinge(side); var r = Sash(side);
            for (int i = 0; i < r.Count; i++) { var b = r[i]; b.C = h + new Vector3(b.C.x * c + b.C.z * s, b.C.y, -b.C.x * s + b.C.z * c); b.Yaw = yaw; r[i] = b; } return r;
        }
    }
}
