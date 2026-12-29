using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    /// Yapının ayrıntıları: söveler, süpürgelikler, balkonlar, dolaplar, sokak. Rota üzerinde çarpışan bir şey yoktur.
    public sealed partial class BuildingPlan
    {
        void P(float x0, float y0, float z0, float x1, float y1, float z1, Mat m, Color c, Form f = Form.Box, float bev = 0) { Boxes.Add(Box.MinMax(x0, y0, z0, x1, y1, z1, m, c, Solid.Visual).As(f, bev)); }
        void Pc(float x, float y, float z, float sx, float sy, float sz, Mat m, Color c, Form f = Form.Box, float bev = 0, float pitch = 0, float yaw = 0, float roll = 0) { Boxes.Add(new Box(new Vector3(x, y, z), new Vector3(sx, sy, sz), m, c, Solid.Visual, pitch).As(f, bev).Turn(yaw, roll)); }
        static readonly Color Trim = C(.94f,.93f,.89f), Iron = C(.13f,.15f,.16f), BrassC = C(.82f,.62f,.28f);

        void Dress(Color fac, Color low, Color flat, Rng rng)
        {
            float x1 = Ax0 + AW * .25f, x2 = Ax0 + AW * .75f, roof = (Floor + 1) * H;
            for (int f = 0; f <= Floor; f++)
            {
                float y = f * H; foreach (var w in new[] { new Vector3(x1, .7f, 0), new Vector3(x2, .7f, 0), new Vector3(SW / 2, .55f, f == 0 ? -1 : 0) })
                {
                    if (w.z < 0) continue; bool stair = w.x < SW; float a = w.x - w.y, b = w.x + w.y, y0 = y + (stair ? .95f : .9f), y1 = y + (stair ? 2.1f : 2.15f); P(a - .14f, y0 - .07f, -.3f, b + .14f, y0, -.1f, Mat.Marble, C(.88f,.87f,.83f), Form.Box, .012f); foreach (float x in new[] { a - .1f, b }) P(x, y0, -.23f, x + .1f, y1, -.19f, Mat.Plaster, Trim, Form.Box, .008f); P(a - .1f, y1, -.24f, b + .1f, y1 + .12f, -.19f, Mat.Plaster, Trim, Form.Box, .008f);
                    if (!stair && f > 0) { Balcony(w.x, y, fac, rng); }
                    if (!stair) { P(a - .12f, y + .62f + .2f, .008f, b + .12f, y0, .16f, Mat.Marble, C(.92f,.91f,.88f), Form.Box, .01f); if (f == Floor || rng.Chance(.6f)) Curtain(a, b, y, rng); }
                }
                P(-.24f, y + H - .09f, -.25f, Ax1 + .24f, y + H + .03f, -.19f, Mat.Plaster, Trim * .96f, Form.Box, .012f);
                Skirt(0, SW - .008f, y, low * .6f, S0); // merdiven sahanlığı
                float ly = y + H - Slab; Pc(SW / 2, ly - .03f, S0 - 1.2f, .3f, .06f, .3f, Mat.Metal, C(.75f,.7f,.6f), Form.CylY, .01f); Pc(SW / 2, ly - .075f, S0 - 1.2f, .25f, .12f, .25f, Mat.Glow, C(1,.88f,.66f), Form.Ball);
                P(SW - .02f, y + 1.1f, CorrZ - CorrW / 2 - .39f, SW - .008f, y + 1.2f, CorrZ - CorrW / 2 - .31f, Mat.Enamel, Trim, Form.Box, .004f); P(SW - .026f, y + 1.125f, CorrZ - CorrW / 2 - .37f, SW - .018f, y + 1.175f, CorrZ - CorrW / 2 - .33f, Mat.Glow, C(1,.35f,.12f), Form.Box, .003f);
                P(0, ly - .006f, 0, SW, ly, S0, Mat.Plaster, C(.96f,.95f,.92f), Form.Box, -1); if (f < Floor) P(0, y + H / 2 - Slab - .006f, S1, SW, y + H / 2 - Slab, D, Mat.Plaster, C(.96f,.95f,.92f), Form.Box, -1);
                Casing(SW - .03f, SW - .006f, y, CorrZ, DoorW, C(.36f,.2f,.12f));
                if (f < Floor) { float dz = CorrZ, w = DoorW; foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { 0, 1 }) { float zc = dz + s * w * .235f, y0 = y + (t == 0 ? .16f : 1.12f), y1 = y + (t == 0 ? .92f : 1.96f); P(SW - .062f, y0, zc - w * .18f, SW - .048f, y1, zc + w * .18f, Mat.Wood, C(.42f,.24f,.14f), Form.Box, .007f); } Pc(SW - .066f, y + 1.52f, dz, .03f, .035f, .035f, Mat.Metal, BrassC, Form.CylX, .004f); P(SW - .064f, y + 1.62f, dz - .05f, SW - .05f, y + 1.68f, dz + .05f, Mat.Metal, BrassC, Form.Box, .003f); }
                P(.008f, y + 1.25f, 0, .02f, y + 1.29f, D, Mat.OilPaint, low * .55f, Form.Box, .004f); P(SW - .02f, y + 1.25f, 0, SW - .008f, y + 1.29f, CorrZ - DoorW / 2 - .1f, Mat.OilPaint, low * .55f, Form.Box, .004f); P(SW - .02f, y + 1.25f, CorrZ + DoorW / 2 + .1f, SW - .008f, y + 1.29f, D, Mat.OilPaint, low * .55f, Form.Box, .004f);
            }
            // Giriş: söve, saçak, zil panosu, posta kutuları, sayaç dolabı
            float ea = SW / 2 - EntryW / 2, eb = SW / 2 + EntryW / 2; foreach (float x in new[] { ea - .16f, eb }) P(x, 0, -.26f, x + .16f, 2.4f, -.19f, Mat.Marble, C(.5f,.36f,.32f), Form.Box, .01f); P(ea - .16f, 2.25f, -.26f, eb + .16f, 2.42f, -.19f, Mat.Marble, C(.5f,.36f,.32f), Form.Box, .01f);
            P(ea - .35f, 2.5f, -1.05f, eb + .35f, 2.62f, -.19f, Mat.Concrete, C(.8f,.78f,.74f), Form.Box, .02f); Pc(SW / 2, 2.47f, -.6f, .26f, .08f, .26f, Mat.Glow, C(1,.86f,.6f), Form.Ball); Pc(ea - .27f, 2.68f, -.3f, .16f, .12f, .03f, Mat.Enamel, C(.12f,.25f,.6f), Form.Box, .01f);
            P(eb + .22f, 1.15f, -.225f, eb + .42f, 1.6f, -.2f, Mat.Metal, C(.75f,.76f,.77f), Form.Box, .008f); for (int i = 0; i < 8; i++) Pc(eb + .275f + i % 2 * .09f, 1.24f + i / 2 * .07f, -.228f, .03f, .03f, .014f, Mat.Enamel, Trim, Form.CylZ, .003f); P(eb + .25f, 1.5f, -.23f, eb + .39f, 1.57f, -.222f, Mat.Rubber, Iron, Form.Box, .003f);
            for (int r = 0; r < 2; r++) for (int c = 0; c < 4; c++) { float z = .35f + c * .27f, y = 1.3f + r * .3f; P(.008f, y, z, .13f, y + .28f, z + .25f, Mat.Metal, C(.45f,.5f,.5f), Form.Box, .008f); P(.128f, y + .2f, z + .04f, .134f, y + .215f, z + .21f, Mat.Rubber, Iron, Form.Box, -1); Pc(.135f, y + .1f, z + .125f, .012f, .025f, .025f, Mat.Metal, BrassC, Form.CylX, .003f); }
            // Çatı: kiremit saçak, su deposu, antenler, oluk
            P(-.55f, roof + .48f, -.6f, Ax1 + .55f, roof + .56f, -.15f, Mat.Concrete, Trim * .9f, Form.Box, .02f); Pc(-.32f, roof / 2, -.29f, .1f, roof, .1f, Mat.Metal, C(.6f,.62f,.62f), Form.CylY); Pc(Ax1 + .3f, roof / 2, -.29f, .1f, roof, .1f, Mat.Metal, C(.6f,.62f,.62f), Form.CylY); for (int i = 0; i < 2; i++) Pc(SW + 2 + i * 1.6f, roof + .75f, 4, 1.2f, 1.5f, 1.2f, Mat.Metal, C(.75f,.77f,.78f), Form.CylY, .06f);
            Pc(Ax1 - 1.5f, roof + .95f, 1, .03f, 1.9f, .03f, Mat.Metal, Iron, Form.CylY); for (int i = 0; i < 6; i++) Pc(Ax1 - 1.5f, roof + 1.8f, .6f + i * .16f, .7f - i * .07f, .012f, .012f, Mat.Metal, Iron, Form.CylX); Pc(Ax1 - 1.5f, roof + 1.8f, 1, .015f, .015f, 1, Mat.Metal, Iron, Form.CylZ);
            foreach (float x in new[] { x1 + 1.5f, x2 + 1.5f }) { float y = Floor * H + 2.02f; P(x, y - .55f, -.52f, x + .78f, y, -.21f, Mat.Enamel, Trim, Form.Box, .02f); Pc(x + .3f, y - .275f, -.525f, .44f, .44f, .02f, Mat.Rubber, Iron, Form.CylZ, .004f); for (int i = 0; i < 4; i++) Pc(x + .3f, y - .275f, -.538f, .12f + i * .1f, .12f + i * .1f, .008f, Mat.Metal, C(.5f,.5f,.5f), Form.Ring); }
            Rooms(FloorY, flat, rng);
        }

        /// Dairenin iç kapısı: menteşesi mutfak tarafında, içeri açılır. Parçalar menteşeye göredir, kanat +x'e uzanır.
        public Vector3 FlatHinge { get { return new Vector3(Ax0 + .025f, FloorY + .012f, CorrZ + DoorW / 2); } }
        public List<Box> FlatDoor()
        {
            float w = DoorW - .02f, h = DoorH - .02f; var wood = C(.45f,.26f,.15f); var r = new List<Box> { Box.MinMax(.01f, 0, 0, w, h, .042f, Mat.Wood, wood, Solid.Visual) };
            foreach (float z in new[] { -.006f, .036f }) for (int k = 0; k < 2; k++) r.Add(Box.MinMax(.13f, k == 0 ? .16f : 1.18f, z, w - .13f, k == 0 ? .92f : 1.96f, z + .012f, Mat.Wood, wood * 1.14f, Solid.Visual));
            foreach (float z in new[] { -.03f, .072f }) { r.Add(new Box(new Vector3(w - .1f, 1.05f, z), new Vector3(.12f, .022f, .022f), Mat.Metal, BrassC, Solid.Visual)); r.Add(new Box(new Vector3(w - .055f, 1.05f, z < 0 ? -.012f : .054f), new Vector3(.03f, .14f, .024f), Mat.Metal, BrassC, Solid.Visual)); } return r;
        }

        void Casing(float a, float b, float y, float z, float w, Color c) { const float t = .09f; P(a, y, z - w / 2 - t, b, y + DoorH + t, z - w / 2, Mat.Wood, c, Form.Box, .008f); P(a, y, z + w / 2, b, y + DoorH + t, z + w / 2 + t, Mat.Wood, c, Form.Box, .008f); P(a, y + DoorH, z - w / 2, b, y + DoorH + t, z + w / 2, Mat.Wood, c, Form.Box, .008f); }
        void Skirt(float x0, float x1, float y, Color c, float z1) { P(x0 + .008f, y, 0, x0 + .024f, y + .1f, z1, Mat.Marble, c + Trim * .25f, Form.Box, .005f); P(x1 - .016f, y, 0, x1, y + .1f, CorrZ - DoorW / 2 - .1f, Mat.Marble, c + Trim * .25f, Form.Box, .005f); }

        void Balcony(float x, float y, Color fac, Rng rng)
        {
            float a = x - 1.15f, b = x + 1.15f; P(a, y - .16f, -1.15f, b, y, -.2f, Mat.Concrete, Trim * .92f, Form.Box, .015f); P(a, y + .92f, -1.15f, b, y + .97f, -1.09f, Mat.Metal, Iron, Form.Box, .012f); foreach (float s in new[] { a, b - .05f }) P(s, y + .92f, -1.12f, s + .05f, y + .97f, -.2f, Mat.Metal, Iron, Form.Box, .012f); P(a, y + .07f, -1.135f, b, y + .1f, -1.105f, Mat.Metal, Iron);
            for (float q = a + .02f; q < b; q += .115f) Pc(q, y + .5f, -1.12f, .016f, .86f, .016f, Mat.Metal, Iron, Form.CylY); for (float q = -1.02f; q < -.25f; q += .115f) foreach (float s in new[] { a + .025f, b - .025f }) Pc(s, y + .5f, q, .016f, .86f, .016f, Mat.Metal, Iron, Form.CylY);
            int n = rng.Int(1, 4); for (int i = 0; i < n; i++) { float q = a + .3f + i * .62f; P(q, y + .7f, -1.3f, q + .48f, y + .88f, -1.13f, Mat.Concrete, C(.72f,.38f,.25f), Form.Box, .02f); for (int k = 0; k < 7; k++) { Pc(q + .06f + k * .06f, y + .92f + rng.Range(0, .06f), -1.215f, .13f, .13f, .15f, Mat.Leaf, C(.2f,.43f,.16f) * rng.Range(.8f, 1.2f), Form.Shrub); Pc(q + .05f + k * .062f, y + .99f + rng.Range(0, .05f), -1.24f + rng.Range(-.04f, .04f), .045f, .04f, .045f, Mat.Fabric, rng.Chance(.6f) ? C(.85f,.12f,.16f) : C(.95f,.5f,.6f), Form.Ball); } }
            if (rng.Chance(.5f)) { Pc(x, y + 1.75f, -1.1f, 2.2f, .008f, .008f, Mat.Rubber, Trim, Form.CylX); for (int i = 0; i < 4; i++) { float q = a + .3f + i * .5f, h = rng.Range(.45f, .75f); P(q, y + 1.76f - h, -1.115f, q + .4f, y + 1.76f, -1.09f, Mat.Fabric, rng.Pick(new[] { C(.9f,.9f,.86f), C(.3f,.45f,.68f), C(.8f,.35f,.3f), C(.88f,.75f,.4f) }), Form.Box, .006f); } }
        }

        void Curtain(float a, float b, float y, Rng rng)
        {
            var c = rng.Pick(new[] { C(.72f,.66f,.54f), C(.42f,.5f,.48f), C(.68f,.45f,.38f) }); Pc((a + b) / 2, y + 2.34f, .1f, b - a + .7f, .028f, .028f, Mat.Metal, BrassC, Form.CylX); foreach (int s in new[] { -1, 1 }) { Pc(s < 0 ? a - .36f : b + .36f, y + 2.34f, .1f, .06f, .06f, .06f, Mat.Metal, BrassC, Form.Ball); for (int i = 0; i < 6; i++) Pc((s < 0 ? a - .28f : b + .28f) - s * i * .062f, y + 1.56f, .1f + (i % 2) * .018f, .075f, 1.52f, .06f, Mat.Fabric, c * (i % 2 == 0 ? 1f : .92f), Form.CylY, .005f); }
        }

        void Rooms(float y, Color c, Rng rng)
        {
            float top = y + H - Slab, f1 = FrontDepth, b0 = BackZ, x1 = Ax0 + AW * .25f, x2 = Ax0 + AW * .75f; var wood = C(.93f,.92f,.88f);
            // Tavan: beyaz sıva, kartonpiyer; duvar dipleri: süpürgelik
            foreach (var r in new[] { new[] { Ax0, 0, MidX - .05f, f1 }, new[] { MidX + .05f, 0, Ax1, f1 }, new[] { Ax0, b0, MidX - .05f, D }, new[] { MidX + .05f, b0, Ax1, D }, new[] { Ax0, f1 + .1f, Ax1, b0 - .1f } })
            {
                float a = r[0], z0 = r[1], b = r[2], z1 = r[3]; bool corr = z0 > f1 - .1f && z0 < b0 - .05f; P(a, top - .006f, z0, b, top, z1, Mat.Plaster, C(.97f,.96f,.94f), Form.Box, -1);
                foreach (float z in new[] { z0, z1 }) { float s = z == z0 ? 1 : -1; P(a, top - .08f, Mathf.Min(z, z + s * .07f), b, top - .005f, Mathf.Max(z, z + s * .07f), Mat.Plaster, Trim, Form.Box, .025f); bool doors = corr || (z == z1 && z0 == 0) || (z == z0 && z0 == b0); float m0 = a; foreach (float dx in new[] { x1, x2, 99f }) { if (doors && dx < 99 && (dx < a || dx > b)) continue; float e = doors && dx < 99 ? dx - RoomDoorW / 2 - .09f : b; if (!doors && dx < 99) continue; P(m0, y, Mathf.Min(z, z + s * .018f) , e, y + .09f, Mathf.Max(z, z + s * .018f), Mat.Enamel, wood, Form.Box, .005f); m0 = dx + RoomDoorW / 2 + .09f; } }
                if (!corr) foreach (float x in new[] { a, b }) { float s = x == a ? 1 : -1; P(Mathf.Min(x, x + s * .018f), y, z0, Mathf.Max(x, x + s * .018f), y + .09f, z1, Mat.Enamel, wood, Form.Box, .005f); P(Mathf.Min(x, x + s * .07f), top - .08f, z0, Mathf.Max(x, x + s * .07f), top - .005f, z1, Mat.Plaster, Trim, Form.Box, .025f); }
            }
            // Oda kapısı söveleri
            foreach (float dx in new[] { x1, x2 }) foreach (float z in new[] { f1 - .012f, f1 + .1f, b0 - .112f, b0 }) { float w = RoomDoorW / 2; P(dx - w - .09f, y, z, dx - w, y + DoorH + .09f, z + .012f, Mat.Wood, wood, Form.Box, .004f); P(dx + w, y, z, dx + w + .09f, y + DoorH + .09f, z + .012f, Mat.Wood, wood, Form.Box, .004f); P(dx - w, y + DoorH, z, dx + w, y + DoorH + .09f, z + .012f, Mat.Wood, wood, Form.Box, .004f); }
            Casing(Ax0, Ax0 + .02f, y, CorrZ, DoorW, C(.36f,.2f,.12f));
            // Avizeler
            foreach (var l in Lamps) { if (l.Stair) continue; Vector3 p = l.Pos; bool corr = Mathf.Abs(p.z - CorrZ) < .3f; Pc(p.x, top - .02f, p.z, .14f, .04f, .14f, Mat.Metal, BrassC, Form.CylY, .01f); if (corr || p.z > b0) Pc(p.x, top - .07f, p.z, .34f, .11f, .34f, Mat.Glow, C(1,.9f,.72f), Form.Ball); else { Pc(p.x, top - .14f, p.z, .016f, .24f, .016f, Mat.Metal, BrassC, Form.CylY); for (int i = 0; i < 5; i++) { float a = i * 72 * Mathf.Deg2Rad, ax = Mathf.Cos(a) * .19f, az = Mathf.Sin(a) * .19f; Pc(p.x + ax / 2, top - .25f, p.z + az / 2, .2f, .014f, .014f, Mat.Metal, BrassC, Form.CylX, 0, 0, -i * 72); Pc(p.x + ax, top - .21f, p.z + az, .1f, .11f, .1f, Mat.Glow, C(1,.86f,.62f), Form.Cone, .015f); } Pc(p.x, top - .27f, p.z, .07f, .09f, .07f, Mat.Metal, BrassC, Form.Ball); } }
            // Duvar saati
            Pc(Ax1 - .02f, y + 1.95f, CorrZ, .04f, .32f, .32f, Mat.Enamel, Trim, Form.CylX, .012f); Pc(Ax1 - .043f, y + 2.0f, CorrZ, .006f, .1f, .012f, Mat.Rubber, Iron); Pc(Ax1 - .043f, y + 1.95f, CorrZ + .035f, .006f, .012f, .08f, Mat.Rubber, Iron);
            // Mutfak: kapaklar, eviye, ocak, davlumbaz, üst dolap, fayans
            float kx0 = MidX - .67f, kx1 = MidX - .07f, kz0 = b0 + .1f, kz1 = D - 1.3f; int n = Mathf.Max(2, Mathf.RoundToInt((kz1 - kz0) / .5f)); float kw = (kz1 - kz0) / n; var kc = C(.3f,.43f,.4f);
            P(MidX - .07f, y + .9f, kz0, MidX - .052f, y + 1.5f, kz1, Mat.Tile, C(.93f,.92f,.88f), Form.Box, -1);
            for (int i = 0; i < n; i++) { float z = kz0 + i * kw; P(kx0 - .02f, y + .12f, z + .004f, kx0, y + .84f, z + kw - .004f, Mat.Enamel, kc * 1.06f, Form.Box, .006f); Pc(kx0 - .035f, y + .76f, z + kw / 2, .012f, .012f, .16f, Mat.Metal, BrassC, Form.CylZ); P(kx1 - .34f, y + 1.5f, z + .003f, kx1 - .0f, y + 2.2f, z + kw - .003f, Mat.Enamel, kc, Form.Box, .004f); P(kx1 - .358f, y + 1.51f, z + .006f, kx1 - .34f, y + 2.19f, z + kw - .006f, Mat.Enamel, kc * 1.06f, Form.Box, .006f); Pc(kx1 - .372f, y + 1.6f, z + kw / 2, .012f, .012f, .14f, Mat.Metal, BrassC, Form.CylZ); }
            P(kx0 + .1f, y + .895f, kz0 + .16f, kx0 + .48f, y + .908f, kz0 + .66f, Mat.Metal, C(.75f,.77f,.78f), Form.Box, .01f); P(kx0 + .13f, y + .9f, kz0 + .19f, kx0 + .45f, y + .9095f, kz0 + .63f, Mat.Rubber, C(.3f,.31f,.32f), Form.Box, .003f); Pc(kx1 - .09f, y + 1.02f, kz0 + .41f, .026f, .26f, .026f, Mat.Metal, C(.8f,.82f,.84f), Form.CylY); Pc(kx1 - .18f, y + 1.15f, kz0 + .41f, .2f, .022f, .022f, Mat.Metal, C(.8f,.82f,.84f), Form.CylX, .004f);
            float oz = kz1 - .4f; P(kx0 + .06f, y + .9f, oz - .28f, kx0 + .54f, y + .91f, oz + .28f, Mat.Screen, Iron, Form.Box, .004f); foreach (int a in new[] { 0, 1 }) foreach (int b in new[] { -1, 1 }) Pc(kx0 + .18f + a * .24f, y + .912f, oz + b * .14f, .17f, .008f, .17f, Mat.Metal, C(.25f,.25f,.26f), Form.CylY, .002f); Pc(kx0 + .42f, y + .985f, oz + .14f, .19f, .14f, .19f, Mat.Metal, C(.75f,.2f,.16f), Form.CylY, .02f); Pc(kx0 + .42f, y + 1.065f, oz + .14f, .04f, .03f, .04f, Mat.Rubber, Iron, Form.Ball);
            // Banyo: lavabo, ayna, havlu
            float bx = Ax1 - .55f, bz = b0 + .5f; P(bx - .02f, y + .8f, bz - .02f, Ax1 - .01f, y + .85f, bz + 1.02f, Mat.Marble, C(.93f,.92f,.9f), Form.Box, .01f); Pc(bx + .27f, y + .87f, bz + .5f, .4f, .12f, .52f, Mat.Enamel, C(.97f,.97f,.96f), Form.Ball); Pc(bx + .27f, y + .925f, bz + .5f, .33f, .02f, .44f, Mat.Enamel, C(.7f,.74f,.75f), Form.Ball); Pc(Ax1 - .09f, y + .97f, bz + .5f, .025f, .22f, .025f, Mat.Metal, C(.8f,.82f,.84f), Form.CylY); Pc(Ax1 - .15f, y + 1.07f, bz + .5f, .14f, .02f, .02f, Mat.Metal, C(.8f,.82f,.84f), Form.CylX);
            foreach (int i in new[] { 0, 1 }) { P(bx - .016f, y + .06f, bz + i * .5f + .004f, bx, y + .77f, bz + i * .5f + .496f, Mat.Enamel, C(.86f,.87f,.85f), Form.Box, .006f); Pc(bx - .025f, y + .62f, bz + .5f + (i * 2 - 1) * .05f, .02f, .02f, .02f, Mat.Metal, BrassC, Form.Ball); } P(Ax1 - .03f, y + 1.15f, bz + .12f, Ax1 - .008f, y + 1.95f, bz + .88f, Mat.Metal, C(.92f,.94f,.95f), Form.Box, .008f); P(Ax1 - .02f, y, b0 + .01f, Ax1 - .0081f, y + 1.2f, bz - .03f, Mat.Tile, C(.7f,.8f,.82f), Form.Box, -1); Pc(Ax1 - .05f, y + 1.3f, bz + 1.4f, .02f, .02f, .5f, Mat.Metal, C(.8f,.82f,.84f), Form.CylZ); P(Ax1 - .065f, y + .75f, bz + 1.22f, Ax1 - .035f, y + 1.31f, bz + 1.58f, Mat.Fabric, C(.8f,.5f,.42f), Form.Box, .012f);
        }

        /// Kilim: iç içe bordürler, baklava göbek, saçak.
        void Rug(float x0, float y, float z0, float x1, float z1, Color c)
        {
            Color cream = C(.84f,.76f,.6f), gold = C(.68f,.45f,.17f), dark = c * .45f; Color[] ring = { c, cream, dark, gold, c }; float[] at = { 0, .1f, .125f, .24f, .262f }; for (int i = 0; i < 5; i++) P(x0 + at[i], y, z0 + at[i], x1 - at[i], y + .008f + i * .0012f, z1 - at[i], Mat.Fabric, ring[i], Form.Box, -1);
            float mx = (x0 + x1) / 2, mz = (z0 + z1) / 2, h = y + .0136f; int n = Mathf.Max(1, (int)((z1 - z0 - .6f) / .62f)); for (int i = 0; i < n; i++) { float z = mz + (i - (n - 1) / 2f) * .62f; float[] s = { .4f, .33f, .22f, .1f }; Color[] k = { gold, dark, cream, c }; for (int j = 0; j < 4; j++) { Pc(mx, h + j * .001f, z, s[j], .001f, s[j], Mat.Fabric, k[j], Form.Box, -1, 0, 45); foreach (int e in new[] { -1, 1 }) if (j > 0) Pc(mx + e * .56f, h + j * .001f, z, s[j] * .6f, .001f, s[j] * .6f, Mat.Fabric, k[j], Form.Box, -1, 0, 45); } }
            for (float z = z0 + .11f; z < z1 - .12f; z += .115f) foreach (float x in new[] { x0 + .182f, x1 - .182f }) Pc(x, y + .0114f, z + .03f, .05f, .001f, .05f, Mat.Fabric, gold, Form.Box, -1, 0, 45);
            for (float x = x0 + .02f; x < x1; x += .04f) foreach (int e in new[] { -1, 1 }) Pc(x, y + .003f, e < 0 ? z0 - .035f : z1 + .035f, .012f, .005f, .08f, Mat.Fabric, cream, Form.Box, -1);
        }


        /// Hazır modeller: konum zemine oturan orta nokta, tabloda duvardaki alt orta nokta. Köşelerde durur, taşıma yolunu kapatmaz.
        void Furnish(Rng rng)
        {
            float y = FloorY, f1 = FrontDepth; System.Action<string, float, float, float, float, float, bool> put = (m, x, h, z, yaw, k, solid) => Decor.Add(new DecorSpec { Model = m, Pos = new Vector3(x, h, z), Yaw = yaw, Scale = k, Solid = solid });
            put("d_art1", MidX - .07f, y + 1.35f, f1 * .5f, -90, 1.15f, false); put("d_art2", MidX + .06f, y + 1.2f, f1 * .5f, 90, 1, false); put("d_art3", MidX + .062f, y + 1.35f, f1 * .5f + .72f, 90, 1, false); put("d_art3", Ax0 + .012f, y + 1.4f, f1 * .5f, 90, 1, false);
            put("d_plant2", MidX - .42f, y, f1 - .42f, rng.Range(0, 360), .95f, true); put("d_brass", MidX + .3f, y, f1 - .3f, 0, 1, true);
            put("d_bench", SW / 2 + EntryW / 2 + 2.3f, 0, -.55f, 180, 1, true); put("d_planter", SW / 2 - EntryW / 2 - 1.5f, 0, -.5f, 0, 1, true); put("d_cafe", Ax1 - .4f, 0, -1.2f, 90, 1, true);
        }

        void StreetDress(Rng rng)
        {
            // Bordür, mazgal, sokak lambaları, park etmiş arabalar, çöp kovaları, elektrik telleri
            for (float x = -40; x < 50; x += 1) { P(x + .005f, -.02f, -3.52f, x + .995f, .015f, -3.36f, Mat.Concrete, C(.74f,.73f,.7f), Form.Box, .02f); P(x + .005f, -.02f, -15.06f, x + .995f, .015f, -14.9f, Mat.Concrete, C(.74f,.73f,.7f), Form.Box, .02f); }
            foreach (float x in new[] { TruckX - 21, SW / 2 - 3.1f, TruckX + 9, TruckX + 24 }) { Pc(x, 2.6f, -3.05f, .12f, 5.2f, .12f, Mat.Metal, Iron, Form.Taper); Pc(x, .2f, -3.05f, .26f, .4f, .26f, Mat.Metal, Iron, Form.CylY, .03f); Pc(x, 5.2f, -3.6f, .06f, .06f, 1.2f, Mat.Metal, Iron, Form.CylZ); Pc(x, 5.16f, -4.2f, .24f, .1f, .5f, Mat.Metal, Iron, Form.Soft); Pc(x, 5.1f, -4.2f, .18f, .04f, .4f, Mat.Glow, C(1,.8f,.5f), Form.Soft); LampPosts.Add(new Vector3(x, 4.95f, -4.2f)); }
            Color[] paints = { C(.55f,.08f,.08f), C(.12f,.2f,.36f), C(.82f,.82f,.8f), C(.22f,.24f,.25f), C(.35f,.45f,.38f), C(.85f,.7f,.3f) }; for (int i = 0; i < 6; i++) { float x = TruckX - 19 + i * 7.6f; if (Mathf.Abs(x - TruckX) < 5.5f) continue; Car(x, -4.6f, rng.Pick(paints)); } for (int i = 0; i < 5; i++) Car(-26 + i * 11.5f, -13.8f, rng.Pick(paints));
            foreach (float x in new[] { -4.2f, -3.4f }) { Pc(x, .55f, -.9f, .62f, 1.0f, .62f, Mat.Enamel, C(.12f,.36f,.22f), Form.Taper, .04f); P(x - .36f, 1.03f, -1.24f, x + .36f, 1.12f, -.56f, Mat.Enamel, C(.1f,.3f,.18f), Form.Box, .03f); }
            for (int k = 0; k < 3; k++) for (int i = 0; i < 40; i++) { float t = i / 40f, x0 = -35 + t * 80, sag = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 4)) * .55f; Pc(x0 + 1, 8.6f + k * .22f - sag, -15.4f, 2.04f, .018f, .018f, Mat.Rubber, Iron, Form.CylX, 0, 0, 0, -Mathf.Atan2(Mathf.Abs(Mathf.Sin((t + 1 / 40f) * Mathf.PI * 4)) * .55f - sag, 2) * Mathf.Rad2Deg); }
            // Kapı önü saksıları
            foreach (float x in new[] { SW / 2 - EntryW / 2 - .55f, SW / 2 + EntryW / 2 + .75f }) { Pc(x, .22f, -.55f, .46f, .44f, .46f, Mat.Concrete, C(.75f,.42f,.28f), Form.Cone, .02f); for (int i = 0; i < 9; i++) { float a = i * 40 * Mathf.Deg2Rad; Pc(x + Mathf.Cos(a) * .13f, .62f + (i % 3) * .12f, -.55f + Mathf.Sin(a) * .13f, .28f, .26f, .28f, Mat.Leaf, C(.2f,.4f,.17f) * rng.Range(.85f, 1.25f), Form.Shrub); } }
        }

        /// Gece ışığı yanan komşu pencereleri
        public readonly List<Box> LitWindows = new List<Box>();
        public readonly List<Vector3> LampPosts = new List<Vector3>();

        void Car(float x, float z, Color p)
        {
            foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) { Pc(x + e * 1.25f, .31f, z + s * .7f, .62f, .62f, .2f, Mat.Rubber, C(.05f,.05f,.055f), Form.CylZ, .035f); Pc(x + e * 1.25f, .31f, z + s * .795f, .4f, .4f, .03f, Mat.Metal, C(.7f,.72f,.74f), Form.CylZ, .01f); Pc(x + e * 1.25f, .31f, z + s * .812f, .1f, .1f, .012f, Mat.Rubber, Iron, Form.CylZ, .003f); }
            B(x - 2, .22f, z - .8f, x + 2, .4f, z + .8f, Mat.Rubber, Iron); Boxes[Boxes.Count - 1] = Boxes[Boxes.Count - 1].As(Form.Box, .05f); Boxes.Add(new Box(new Vector3(x, .62f, z), new Vector3(4.1f, .6f, 1.66f), Mat.Screen, p).As(Form.Soft)); Pc(x - .1f, 1.06f, z, 2.35f, .74f, 1.42f, Mat.Screen, C(.04f,.05f,.06f), Form.Soft); Pc(x - .1f, 1.36f, z, 1.75f, .16f, 1.3f, Mat.Screen, p, Form.Soft); foreach (int s in new[] { -1, 1 }) { Pc(x - .1f, 1.08f, z + s * .69f, .07f, .56f, .05f, Mat.Screen, p, Form.Box, .02f); Pc(x + .85f, .92f, z + s * .86f, .13f, .11f, .18f, Mat.Screen, p, Form.Soft); Pc(x + 1.98f, .66f, z + s * .58f, .12f, .15f, .32f, Mat.Glow, C(.75f,.78f,.75f) * .45f, Form.Soft); Pc(x - 1.99f, .7f, z + s * .6f, .1f, .14f, .28f, Mat.Enamel, C(.6f,.05f,.04f), Form.Soft); Pc(x + .35f, .74f, z + s * .826f, .16f, .025f, .03f, Mat.Metal, C(.75f,.76f,.77f), Form.Box, .008f); }
            Pc(x + 2.04f, .46f, z, .05f, .11f, .5f, Mat.Enamel, C(.95f,.95f,.93f), Form.Box, .008f); Pc(x + 2.02f, .6f, z, .06f, .1f, .75f, Mat.Rubber, Iron, Form.Box, .02f);
        }

        void TruckDress(float a, float b, float z0, float z1, float f, Color paint)
        {
            var chrome = C(.75f,.77f,.78f); foreach (float x in new[] { a - .072f, b + .06f }) { for (int i = 0; i < 12; i++) P(x, f + .08f, z0 + .2f + i * .46f, x + .012f, f + 2.1f, z0 + .24f + i * .46f, Mat.Enamel, paint * .92f, Form.Box, .003f); P(x - .001f, f + .75f, z0 + .3f, x + .013f, f + 1.35f, z1 - .5f, Mat.Enamel, C(.1f,.22f,.3f), Form.Box, .004f); Letters("HAMAL", x + .006f, f + .85f, (z0 + z1) / 2, .4f, x < TruckX ? -1 : 1); }
            foreach (float z in new[] { z0 - 1.2f, z0 + 1.2f, z1 - 1.2f }) foreach (int s in new[] { -1, 1 }) { float x = s < 0 ? a + .06f : b - .06f; Pc(x, .4f, z, .28f, .8f, .8f, Mat.Rubber, C(.05f,.05f,.055f), Form.CylX, .05f); Pc(x + s * .135f, .4f, z, .03f, .48f, .48f, Mat.Metal, chrome, Form.CylX, .01f); Pc(x + s * .155f, .4f, z, .04f, .16f, .16f, Mat.Metal, Iron, Form.CylX, .015f); for (int i = 0; i < 6; i++) Pc(x + s * .152f, .4f + Mathf.Sin(i * 1.047f) * .17f, z + Mathf.Cos(i * 1.047f) * .17f, .02f, .035f, .035f, Mat.Metal, Iron, Form.Ball); }
            float zf = z0 - 1.75f; P(a + .2f, .72f, zf - .03f, b - .2f, 1.08f, zf, Mat.Rubber, Iron, Form.Box, .015f); for (int i = 0; i < 5; i++) P(a + .24f, .76f + i * .06f, zf - .045f, b - .24f, .785f + i * .06f, zf - .02f, Mat.Metal, chrome, Form.Box, .008f); P(a - .06f, .3f, zf - .14f, b + .06f, .52f, zf + .05f, Mat.Metal, chrome, Form.Box, .05f); foreach (int s in new[] { -1, 1 }) { float x = TruckX + s * .82f; Pc(x, .9f, zf - .02f, .27f, .27f, .08f, Mat.Metal, chrome, Form.Ring); Pc(x, .9f, zf - .015f, .23f, .23f, .08f, Mat.Glow, C(1,.95f,.82f) * .8f, Form.Ball); Pc(TruckX + s * 1.3f, 1.6f, zf + .55f, .1f, .42f, .22f, Mat.Rubber, Iron, Form.Soft); Pc(TruckX + s * 1.18f, 1.6f, zf + .56f, .2f, .02f, .02f, Mat.Metal, Iron, Form.CylX); P(s < 0 ? a - .008f : b - .002f, 1.18f, z0 - .7f, s < 0 ? a + .002f : b + .008f, 1.215f, z0 - .5f, Mat.Metal, chrome, Form.Box, .005f); P(s < 0 ? a - .05f : b + .01f, .55f, z1 - .06f, s < 0 ? a + .01f : b + .05f, .75f, z1 + .01f, Mat.Glow, C(.8f,.06f,.03f), Form.Box, .01f); }
            Pc(TruckX - .3f, 1.35f, z0 - 1.37f, .5f, .012f, .02f, Mat.Rubber, Iron, Form.Box, 0, 0, 0, 24); Pc(TruckX + .4f, 1.35f, z0 - 1.37f, .5f, .012f, .02f, Mat.Rubber, Iron, Form.Box, 0, 0, 0, 24); for (float z = z1 + .25f; z < z1 + 2; z += .22f) Pc(TruckX, (z1 + 2.1f - z) / 2.1f * f + .008f, z, 1.86f, .014f, .035f, Mat.Rubber, Iron, Form.Box, .003f, 16); foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 2; k++) P(s < 0 ? a : b - .025f, f + .7f + k * .7f, z0 + .1f, s < 0 ? a + .025f : b, f + .8f + k * .7f, z1 - .1f, Mat.Wood, C(.55f,.4f,.25f), Form.Box, .005f);
        }

        /// Kasanın yanına çubuklardan harf dizer. dir: yazının z üzerindeki okunma yönü.
        void Letters(string word, float x, float y, float z, float h, int dir)
        {
            float w = h * .72f, step = h * 1.12f, t = h * .17f, start = -(word.Length - 1) * step / 2;
            for (int i = 0; i < word.Length; i++)
            {
                System.Action<float, float, float, float> bar = (u0, v0, u1, v1) => { float du = (u1 - u0) * w, dv = (v1 - v0) * h, len = Mathf.Sqrt(du * du + dv * dv) + t * .55f; Pc(x, y + (v0 + v1) / 2 * h, z + dir * (start + i * step + ((u0 + u1) / 2 - .5f) * w), .018f, t, len, Mat.Enamel, Trim, Form.Box, .003f, -dir * Mathf.Atan2(dv, du) * Mathf.Rad2Deg); };
                switch (word[i]) { case 'H': bar(0, 0, 0, 1); bar(1, 0, 1, 1); bar(0, .5f, 1, .5f); break; case 'A': bar(0, 0, .5f, 1); bar(.5f, 1, 1, 0); bar(.2f, .34f, .8f, .34f); break; case 'M': bar(0, 0, 0, 1); bar(0, 1, .5f, .3f); bar(.5f, .3f, 1, 1); bar(1, 0, 1, 1); break; case 'L': bar(0, 0, 0, 1); bar(0, 0, .85f, 0); break; }
            }
        }

        void Tree(Vector3 p, Rng rng)
        {
            float s = rng.Range(.85f, 1.3f); var bark = C(.32f,.24f,.18f); B(p.x - .1f, 0, p.z - .1f, p.x + .1f, 2, p.z + .1f, Mat.Wood, bark); Boxes.RemoveAt(Boxes.Count - 1); Boxes.Add(new Box(new Vector3(p.x, 1.15f * s, p.z), new Vector3(.26f, 2.3f * s, .26f), Mat.Wood, bark).As(Form.CylY)); P(p.x - .5f, -.002f, p.z - .5f, p.x + .5f, .02f, p.z + .5f, Mat.Asphalt, C(.3f,.22f,.15f), Form.Box, .01f);
            for (int i = 0; i < 4; i++) { float a = i * 90 + rng.Range(-20, 20); Pc(p.x + Mathf.Sin(a * Mathf.Deg2Rad) * .3f, 2.45f * s, p.z + Mathf.Cos(a * Mathf.Deg2Rad) * .3f, .1f, 1.1f, .1f, Mat.Wood, bark, Form.CylY, 0, 34, a); }
            for (int i = 0; i < 46; i++) { float a = i * 2.4f, h = (i + .5f) / 46, r = Mathf.Sin(h * Mathf.PI * .85f + .35f) * 1.35f * s * rng.Range(.75f, 1.05f), q = rng.Range(.42f, .7f) * s; Pc(p.x + Mathf.Cos(a) * r, (2.2f + h * 2.3f) * s, p.z + Mathf.Sin(a) * r, q, q * .72f, q, Mat.Leaf, C(.24f,.41f,.15f) * (.72f + .5f * h + rng.Range(-.08f, .08f)), Form.Shrub, 0, rng.Range(-25, 25), rng.Range(0, 90)); }
        }
    }
}
