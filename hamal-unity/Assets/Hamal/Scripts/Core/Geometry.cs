using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    public enum Mat
    {
        Plaster, OilPaint, Mosaic, Marble, Parquet, Tile, Concrete, Asphalt, Paving, Facade,
        Metal, Wood, Glass, Enamel, Fabric, Rubber, Leaf, Glow, Cardboard, Screen
    }

    /// World: herkese çarpar. PlayerOnly: yalnızca karakter (merdiven rampası). Visual: çarpışma yok.
    public enum Solid { World, PlayerOnly, Visual }

    /// Parçanın biçimi; ölçüsü her zaman çevreleyen kutudur.
    /// Soft: minder gibi şişkin, Cyl*: eksenli silindir, Ring: xy düzleminde halka (kalınlık = z), Cone: üstü dar saksı, Taper: altı dar mobilya ayağı, Shrub: yapraklı öbek.
    public enum Form { Box, Soft, Ball, CylX, CylY, CylZ, Ring, Cone, Taper, Shrub }

    public struct Box
    {
        public Vector3 C, S;
        public float Pitch;      // x ekseni etrafında derece
        public Mat M;
        public Color Tint;
        public Solid Kind;
        public Form F;
        public float Bev;        // 0: varsayılan pah, <0: keskin
        public float Yaw, Roll;
        public Box(Vector3 c, Vector3 s, Mat m, Color tint, Solid kind = Solid.World, float pitch = 0)
        { C = c; S = s; M = m; Tint = tint; Kind = kind; Pitch = pitch; F = Form.Box; Bev = 0; Yaw = 0; Roll = 0; }
        public Box As(Form f, float bevel = 0) { var b = this; b.F = f; b.Bev = bevel; return b; }
        public Box Turn(float yaw, float roll = 0) { var b = this; b.Yaw = yaw; b.Roll = roll; return b; }

        public static Box MinMax(float x0, float y0, float z0, float x1, float y1, float z1, Mat m, Color t, Solid k = Solid.World)
        {
            return new Box(new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), m, t, k);
        }
    }

    public struct Opening
    {
        public float At, Width, Y0, Y1;
        public bool Glass, Sash; /// Sash: yalnızca kasa çizilir, kanatlar ayrıdır (açılan pencere)
        public Opening(float at, float width, float y0, float y1, bool glass = false) { At = at; Width = width; Y0 = y0; Y1 = y1; Glass = glass; Sash = false; }
    }

    public static class Walls
    {
        /// Boşlukları (kapı/pencere) olan duvar. alongX: duvar x boyunca uzanır, kalınlığı [t0,t1] z'dedir.
        public static void Build(List<Box> o, bool alongX, float a0, float a1, float t0, float t1, float y0, float y1,
            Mat m, Color tint, List<Opening> holes = null)
        {
            float cur = a0;
            if (holes != null)
            {
                holes.Sort((p, q) => p.At.CompareTo(q.At));
                foreach (var h in holes)
                {
                    float l = Mathf.Max(cur, h.At - h.Width / 2), r = Mathf.Min(a1, h.At + h.Width / 2);
                    if (r <= l) continue;
                    Add(o, alongX, cur, l, t0, t1, y0, y1, m, tint, Solid.World);
                    Add(o, alongX, l, r, t0, t1, y0, y0 + h.Y0, m, tint, Solid.World);
                    Add(o, alongX, l, r, t0, t1, y0 + h.Y1, y1, m, tint, Solid.World);
                    if (h.Glass)
                    {
                        float tm = (t0 + t1) / 2;
                        Add(o, alongX, l, r, tm - .01f, tm + .01f, y0 + h.Y0, y0 + h.Y1, Mat.Glass, new Color(.7f, .85f, .9f), Solid.World);
                        var f = Color.white; const float w = .05f;
                        Add(o, alongX, l, r, tm - .04f, tm + .04f, y0 + h.Y0, y0 + h.Y0 + w, Mat.Enamel, f, Solid.Visual);
                        Add(o, alongX, l, r, tm - .04f, tm + .04f, y0 + h.Y1 - w, y0 + h.Y1, Mat.Enamel, f, Solid.Visual);
                        Add(o, alongX, l, l + w, tm - .04f, tm + .04f, y0 + h.Y0 + w, y0 + h.Y1 - w, Mat.Enamel, f, Solid.Visual);
                        Add(o, alongX, r - w, r, tm - .04f, tm + .04f, y0 + h.Y0 + w, y0 + h.Y1 - w, Mat.Enamel, f, Solid.Visual);
                        Add(o, alongX, (l + r - w) / 2, (l + r + w) / 2, tm - .035f, tm + .035f, y0 + h.Y0 + w, y0 + h.Y1 - w, Mat.Enamel, f, Solid.Visual);
                    }
                    if (h.Sash)
                    {
                        float tm = (t0 + t1) / 2, w = WindowSpec.Ring; var f = Color.white;
                        Add(o, alongX, l, r, tm - .04f, tm + .04f, y0 + h.Y0, y0 + h.Y0 + w, Mat.Enamel, f, Solid.Visual); Add(o, alongX, l, r, tm - .04f, tm + .04f, y0 + h.Y1 - w, y0 + h.Y1, Mat.Enamel, f, Solid.Visual);
                        Add(o, alongX, l, l + w, tm - .04f, tm + .04f, y0 + h.Y0 + w, y0 + h.Y1 - w, Mat.Enamel, f, Solid.Visual); Add(o, alongX, r - w, r, tm - .04f, tm + .04f, y0 + h.Y0 + w, y0 + h.Y1 - w, Mat.Enamel, f, Solid.Visual);
                    }
                    cur = r;
                }
            }
            Add(o, alongX, cur, a1, t0, t1, y0, y1, m, tint, Solid.World);
        }

        static void Add(List<Box> o, bool alongX, float a0, float a1, float t0, float t1, float y0, float y1, Mat m, Color c, Solid k)
        {
            if (a1 - a0 < .002f || y1 - y0 < .002f) return;
            o.Add((alongX ? Box.MinMax(a0, y0, t0, a1, y1, t1, m, c, k) : Box.MinMax(t0, y0, a0, t1, y1, a1, m, c, k)).As(Form.Box, m == Mat.Plaster || m == Mat.Facade ? -1 : 0));
        }
    }
}
