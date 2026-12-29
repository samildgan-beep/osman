using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    public sealed class Spot { public string Item; public Vector3 Pos; public float Yaw; public Room Room; }
    public sealed class DoorSpec { public Vector3 Hinge; public float Width, Height, Yaw, OpenYaw; public bool Metal; }
    public sealed class PropSpec { public string Kind; public Vector3 Pos; public int Cost; }
    /// Hazır modelden dekor: Solid ise çarpışır.
    public sealed class DecorSpec
    {
        public string Model; public Vector3 Pos; public float Yaw, Scale = 1; public bool Solid;
        /// Döşeli evin eşyası mı (ölçüsü ItemCatalog.HomeSize'dan gelir)
        public bool Home;
        /// Yerde kapladığı alanın yarı boyu (dönmüş hâliyle)
        public float X = .26f, Z = .26f;
    }
    public struct LampSpec { public Vector3 Pos; public float Range; public bool Stair; }

    /// Tohumdan apartman üretir. Eşyaların hepsi geçene kadar merdiven ve kapıları genişletir.
    /// Eksenler: sokak z<0, giriş z=0, merdiven +z'ye çıkar, daire merdivenin sağında (+x).
    public sealed partial class BuildingPlan
    {
        public const float H = 2.8f, Slab = .2f, Rise = .175f, Tread = .28f, DoorH = 2.12f;
        public const int Steps = 8;
        public int Floor;
        public float W, Gap, Hall, Land, SW, S0, S1, D, AW, DoorW, RoomDoorW, CorrW, CorrZ, EntryW;
        public float Ax0, Ax1, TruckX, TruckBack, TruckFront;
        public const float TruckFloor = .6f, TruckHalfW = 1.1f;
        public readonly List<Box> Boxes = new List<Box>();
        public readonly List<Spot> Spots = new List<Spot>();
        public readonly List<Spot> TruckSpots = new List<Spot>();
        public readonly List<DoorSpec> Doors = new List<DoorSpec>();
        public readonly List<WindowSpec> Windows = new List<WindowSpec>(); /// Apartman kapısının iki kanadı birlikte açılır
        public OpenSpot Gate;
        public readonly List<PropSpec> Props = new List<PropSpec>();
        public readonly List<DecorSpec> Decor = new List<DecorSpec>();
        /// Döşeli evde eşyaların yerleşimi; boş evde null
        public Furnisher Home;
        public readonly List<LampSpec> Lamps = new List<LampSpec>();
        public readonly List<Vector3> Switches = new List<Vector3>();
        public Vector3 PlayerSpawn, PartnerSpawn, CatA, CatB;
        public float FloorY { get { return Floor * H; } }

        static readonly Color[] WallTints = { C(.93f,.88f,.76f), C(.78f,.87f,.83f), C(.9f,.8f,.76f), C(.82f,.84f,.92f), C(.92f,.9f,.86f) };
        static readonly Color[] LowerTints = { C(.35f,.5f,.45f), C(.5f,.36f,.3f), C(.3f,.42f,.55f), C(.55f,.5f,.32f) };
        static readonly Color[] FacadeTints = { C(.92f,.76f,.6f), C(.74f,.83f,.78f), C(.9f,.85f,.72f), C(.83f,.7f,.68f) };

        /// Null dönerse eşyalar bu daireye yerleşmiyor demektir.
        public static BuildingPlan Create(int seed, int floor, float tight, IList<ItemDef> items, bool furnished = false, Dish dish = Dish.None)
        {
            var rng = new Rng(seed);
            var p = new BuildingPlan { Floor = floor };
            p.W = Mathf.Lerp(1.55f, 1.1f, tight) + rng.Range(-.04f, .04f);
            p.Land = Mathf.Lerp(1.95f, 1.45f, tight);
            p.Gap = rng.Range(.22f, .34f);
            p.Hall = rng.Range(2.7f, 3.3f);
            p.DoorW = Mathf.Lerp(1.12f, .92f, tight);
            p.RoomDoorW = Mathf.Lerp(1.02f, .84f, tight);
            p.CorrW = Mathf.Lerp(1.6f, 1.25f, tight);
            p.AW = rng.Range(8.4f, 9.4f);
            for (int i = 0; i < 40 && !p.AllFit(items); i++) { p.W += .03f; p.Land += .04f; p.DoorW += .015f; p.RoomDoorW += .015f; p.CorrW += .03f; }
            if (!p.AllFit(items)) return null;
            p.Measure();
            p.Build(rng);
            if (!p.PlaceSpots(items) || !p.PlaceTruck(items)) return null;
            if (dish != Dish.None) p.Cook(dish);
            if (furnished) new Furnisher(p, items, new Rng(seed ^ 0x3E71)).Run(); // kendi üreteci var: bina, döşeli olsun olmasın aynıdır
            return p;
        }

        public bool AllFit(IList<ItemDef> items)
        {
            foreach (var d in items)
                if (!Fit.Door(d, DoorW, DoorH) || !Fit.Door(d, RoomDoorW, DoorH) || !Fit.Corner(d, CorrW, RoomDoorW, DoorH)
                    || (Floor > 0 && !Fit.Landing(d, W, Land, Gap, H - Slab))) return false;
            return true;
        }

        void Measure()
        {
            SW = 2 * W + Gap; S0 = Hall + Land; S1 = S0 + Steps * Tread; D = S1 + Land;
            EntryW = Mathf.Min(SW - .5f, 1.7f);
            CorrZ = S0 - .1f - CorrW / 2; Ax0 = SW + .15f; Ax1 = Ax0 + AW;
            TruckX = SW / 2; TruckBack = -5.2f; TruckFront = -11f;
            PlayerSpawn = new Vector3(TruckX + 1.7f, 0, -3.2f); PartnerSpawn = new Vector3(TruckX - 1.7f, 0, -3.2f);
        }

        void Build(Rng rng)
        {
            Color wall = rng.Pick(WallTints), low = rng.Pick(LowerTints), fac = rng.Pick(FacadeTints), flat = rng.Pick(WallTints);
            float top = (Floor + 1) * H;
            // Zemin ve çatı
            B(-.2f, -.3f, -.2f, SW + .15f, 0, D + .2f, Mat.Mosaic, C(.8f,.78f,.72f));
            B(Ax0, -.3f, -.2f, Ax1 + .2f, 0, D + .2f, Mat.Parquet, C(.78f,.56f,.36f));
            B(-.45f, top - Slab, -.45f, Ax1 + .45f, top, D + .45f, Mat.Concrete, C(.75f,.73f,.7f));
            B(-.45f, top, -.45f, Ax1 + .45f, top + .5f, -.25f, Mat.Facade, fac * .9f);

            for (int f = 0; f <= Floor; f++)
            {
                float y = f * H; bool dest = f == Floor;
                if (f > 0)
                {
                    B(0, y - Slab, 0, SW, y, S0, Mat.Mosaic, C(.8f,.78f,.72f));
                    B(Ax0, y - Slab, 0, Ax1, y, D, Mat.Parquet, C(.78f,.56f,.36f));
                }
                if (f < Floor) Flights(y, low);
                // Dış duvarlar
                var front = new List<Opening>();
                if (f == 0) front.Add(new Opening(SW / 2, EntryW, 0, 2.25f)); else front.Add(Casement(y, SW / 2, 1.1f, .95f, 2.1f, -1, 0, SW));
                float wl = Ax0 + AW * .25f, wr = Ax0 + AW * .75f; // komşu dairelere girilmez, pencereleri sabittir
                front.Add(dest ? Casement(y, wl, 1.4f, .9f, 2.15f, -1, Ax0, MidX) : new Opening(wl, 1.4f, .9f, 2.15f, true)); front.Add(dest ? Casement(y, wr, 1.4f, .9f, 2.15f, -1, MidX, Ax1) : new Opening(wr, 1.4f, .9f, 2.15f, true));
                Walls.Build(Boxes, true, -.2f, Ax1 + .2f, -.2f, 0, y, y + H, Mat.Facade, fac, front);
                Walls.Build(Boxes, true, -.2f, Ax1 + .2f, D, D + .2f, y, y + H, Mat.Facade, fac, new List<Opening> { dest ? Casement(y, wl, 1.1f, 1f, 2.1f, 1, Ax0, MidX) : new Opening(wl, 1.1f, 1f, 2.1f, true), dest ? Casement(y, wr, .9f, 1.3f, 2.1f, 1, MidX, Ax1) : new Opening(wr, .9f, 1.3f, 2.1f, true) });
                Walls.Build(Boxes, false, 0, D, -.2f, 0, y, y + H, Mat.Facade, fac);
                Walls.Build(Boxes, false, 0, D, Ax1, Ax1 + .2f, y, y + H, Mat.Facade, fac);
                // Merdiven boşluğu ile daire arasındaki duvar
                var dh = dest ? new List<Opening> { new Opening(CorrZ, DoorW, 0, DoorH) } : null;
                Walls.Build(Boxes, false, 0, D, SW, Ax0, y, y + H, Mat.Plaster, wall, dh);
                if (!dest) NeighbourDoor(y, rng);
                Panelling(y, wall, low, dest);
                // Kat ışığı ve düğmesi
                float ly = y + H - Slab - .1f;
                Lamps.Add(new LampSpec { Pos = new Vector3(SW / 2, ly, S0 - 1.2f), Range = 7, Stair = true });
                Switches.Add(new Vector3(SW - .02f, y + 1.15f, CorrZ - CorrW / 2 - .35f));
                if (dest) Apartment(y, flat, rng);
            }
            // En üst katta sol tarafın merdiven boşluğuna korkuluk
            if (Floor > 0)
            {
                B(0, FloorY + .86f, S0, W + Gap, FloorY + .92f, S0 + .05f, Mat.Wood, C(.4f,.22f,.13f));
                for (float x = .08f; x < W + Gap; x += .13f) B(x, FloorY, S0 + .015f, x + .018f, FloorY + .86f, S0 + .035f, Mat.Metal, low * .8f);
            }
            Doors.Add(new DoorSpec { Hinge = new Vector3(SW / 2 - EntryW / 2, 0, -.1f), Width = EntryW / 2 - .02f, Height = 2.22f, Yaw = 0, OpenYaw = 100, Metal = true });
            Doors.Add(new DoorSpec { Hinge = new Vector3(SW / 2 + EntryW / 2, 0, -.1f), Width = EntryW / 2 - .02f, Height = 2.22f, Yaw = 180, OpenYaw = -100, Metal = true });
            Gate = new OpenSpot { C = new Vector3(SW / 2, 1.11f, -.1f), Half = new Vector3(EntryW / 2, 1.11f, .05f), Far = 2.1f, X0 = 0, X1 = SW };
            Street(rng, fac); Dress(fac, low, flat, rng); StreetDress(rng); Furnish(rng);
            // Kırılabilir dekor
            for (int f = 0; f < Floor; f++)
                if (rng.Chance(.65f)) Props.Add(new PropSpec { Kind = rng.Chance(.5f) ? "pot" : "shoes", Pos = new Vector3(.28f, f * H, rng.Range(.5f, 1.5f)), Cost = 40 });
            Props.Add(new PropSpec { Kind = "vase", Pos = new Vector3(Ax1 - .25f, FloorY, CorrZ), Cost = 120 });
            CatA = new Vector3(.45f, FloorY, .5f); CatB = new Vector3(SW - .45f, FloorY, 1.3f);
        }

        /// Açılabilen pencere: duvarda boşluğu ve kasası, ayrıca iki kanadı. outward: dışarının z yönü; x0-x1: odanın genişliği.
        Opening Casement(float y, float x, float w, float y0, float y1, int outward, float x0, float x1)
        {
            float z = outward < 0 ? -.1f : D + .1f, h = y1 - y0; Windows.Add(new WindowSpec { Base = new Vector3(x, y + y0, z), Width = w, Height = h, Spot = new OpenSpot { C = new Vector3(x, y + y0 + h / 2, z), Half = new Vector3(w / 2, h / 2, .1f), Far = 1.9f, X0 = x0, X1 = x1, Out = outward } });
            return new Opening(x, w, y0, y1) { Sash = true };
        }

        /// Dört dış duvarın içinde mi
        public bool Indoors(Vector3 v) { return v.x > -.1f && v.x < Ax1 + .1f && v.z > -.1f && v.z < D + .1f; }

        void Flights(float y, Color low)
        {
            float mid = y + Steps * Rise, xb = W + Gap; Color stone = C(.86f,.84f,.79f);
            for (int i = 0; i < Steps; i++)
            {
                float za = S0 + i * Tread, zb = S1 - i * Tread, ya = y + (i + 1) * Rise, yb = mid + (i + 1) * Rise;
                B(0, ya - .3f, za, W, ya, za + Tread, Mat.Marble, stone);
                B(xb, yb - .3f, zb - Tread, SW, yb, zb, Mat.Marble, stone);
                V(0, ya - .02f, za - .015f, W, ya + .004f, za + .03f, Mat.Rubber, C(.25f,.24f,.23f));
                V(xb, yb - .02f, zb - .03f, SW, yb + .004f, zb + .015f, Mat.Rubber, C(.25f,.24f,.23f));
                foreach (float o in new[] { .07f, .21f })
                {
                    float slope = o / Tread * Rise;
                    B(W + .03f, ya, za + o, W + .05f, ya + .84f + slope - Rise * .5f, za + o + .02f, Mat.Metal, low * .8f);
                    B(xb - .05f, yb, zb - o - .02f, xb - .03f, yb + .84f + slope - Rise * .5f, zb - o, Mat.Metal, low * .8f);
                }
                B(W, ya - .3f, za, W + .07f, ya, za + Tread, Mat.Marble, stone); B(xb - .07f, yb - .3f, zb - Tread, xb, yb, zb, Mat.Marble, stone);
            }
            B(0, mid - Slab, S1, SW, mid, D, Mat.Mosaic, C(.8f,.78f,.72f));
            // Karakter rampası basamak burunlarının üstünden geçer; tırabzan aynı eğimde
            float ang = Mathf.Atan2(Rise, Tread) * Mathf.Rad2Deg, len = Mathf.Sqrt(Rise * Rise + Tread * Tread) * Steps;
            float zc = S0 + (Steps / 2f - 1) * Tread, zd = S1 - (Steps / 2f - 1) * Tread, h = Steps * Rise / 2;
            float cos = Mathf.Cos(ang * Mathf.Deg2Rad), sin = Mathf.Sin(ang * Mathf.Deg2Rad);
            Boxes.Add(new Box(new Vector3(W / 2, y + h - .05f * cos, zc + .05f * sin), new Vector3(W, .1f, len), Mat.Concrete, Color.white, Solid.PlayerOnly, -ang));
            Boxes.Add(new Box(new Vector3(xb + W / 2, mid + h - .05f * cos, zd - .05f * sin), new Vector3(W, .1f, len), Mat.Concrete, Color.white, Solid.PlayerOnly, ang));
            Boxes.Add(new Box(new Vector3(W + .04f, y + h + .9f, zc + Tread / 2), new Vector3(.06f, .05f, len), Mat.Wood, C(.4f,.22f,.13f), Solid.World, -ang));
            Boxes.Add(new Box(new Vector3(xb - .04f, mid + h + .9f, zd - Tread / 2), new Vector3(.06f, .05f, len), Mat.Wood, C(.4f,.22f,.13f), Solid.World, ang));
        }

        /// Merdiven boşluğunda alt yarısı yağlı boya, üstü badana (ince kaplama).
        void Panelling(float y, Color wall, Color low, bool dest)
        {
            const float t = .008f;
            for (int k = 0; k < 2; k++)
            {
                float y0 = k == 0 ? y : y + 1.25f, y1 = k == 0 ? y + 1.25f : y + H; Mat m = k == 0 ? Mat.OilPaint : Mat.Plaster; Color c = k == 0 ? low : wall;
                V(0, y0, 0, t, y1, D, m, c);
                float a = CorrZ - DoorW / 2, b = CorrZ + DoorW / 2;
                V(SW - t, y0, 0, SW, y1, a, m, c); V(SW - t, y0, b, SW, y1, D, m, c);
                V(0, y0, D - t, SW, y1, D, m, c);
            }
        }

        void NeighbourDoor(float y, Rng rng)
        {
            Color c = rng.Pick(new[] { C(.4f,.22f,.13f), C(.5f,.3f,.16f), C(.25f,.3f,.28f) });
            V(SW - .05f, y, CorrZ - DoorW / 2, SW, y + DoorH, CorrZ + DoorW / 2, Mat.Wood, c);
            V(SW - .08f, y + 1f, CorrZ + DoorW / 2 - .16f, SW - .05f, y + 1.05f, CorrZ + DoorW / 2 - .06f, Mat.Metal, C(.8f,.65f,.3f));
            V(SW - .95f, y, CorrZ - .3f, SW - .3f, y + .015f, CorrZ + .3f, Mat.Fabric, C(.45f,.2f,.16f));
        }

        public float FrontDepth { get { return CorrZ - CorrW / 2 - .1f; } }
        public float BackZ { get { return CorrZ + CorrW / 2 + .1f; } }
        public float MidX { get { return Ax0 + AW * .5f; } }

        void Apartment(float y, Color c, Rng rng)
        {
            float top = y + H - Slab, f1 = FrontDepth, b0 = BackZ, x1 = Ax0 + AW * .25f, x2 = Ax0 + AW * .75f;
            Walls.Build(Boxes, true, Ax0, Ax1, f1, f1 + .1f, y, top, Mat.Plaster, c, new List<Opening> { new Opening(x1, RoomDoorW, 0, DoorH), new Opening(x2, RoomDoorW, 0, DoorH) });
            Walls.Build(Boxes, true, Ax0, Ax1, b0 - .1f, b0, y, top, Mat.Plaster, c, new List<Opening> { new Opening(x1, RoomDoorW, 0, DoorH), new Opening(x2, RoomDoorW, 0, DoorH) });
            Walls.Build(Boxes, false, 0, f1, MidX - .05f, MidX + .05f, y, top, Mat.Plaster, c);
            Walls.Build(Boxes, false, b0, D, MidX - .05f, MidX + .05f, y, top, Mat.Plaster, c);
            // Oda içi kaplamalar: dış duvarların iç yüzü (pencere boşlukları açık kalır)
            var win = new List<Opening> { new Opening(x1, 1.4f, .9f, 2.15f), new Opening(x2, 1.4f, .9f, 2.15f) };
            Skin(true, Ax0, Ax1, 0, .008f, y, top, c, win);
            Skin(true, Ax0, Ax1, D - .008f, D, y, top, c, new List<Opening> { new Opening(x1, 1.1f, 1f, 2.1f), new Opening(x2, .9f, 1.3f, 2.1f) });
            Skin(false, 0, D, Ax1 - .008f, Ax1, y, top, c, null);
            // Islak zeminler ve halılar
            V(Ax0, y, b0, Ax1, y + .006f, D, Mat.Tile, C(.86f,.88f,.88f));
            Rug(x1 - 1.1f, y, .9f, x1 + 1.1f, f1 - .5f, C(.42f,.1f,.09f)); Rug(x2 - 1.2f, y, .9f, x2 + 1.2f, f1 - .5f, C(.12f,.18f,.3f));
            // Mutfak tezgâhı, lavabo dolabı: kapıların yanındaki duvarda
            B(MidX - .67f, y, b0 + .1f, MidX - .07f, y + .86f, D - 1.3f, Mat.Enamel, C(.35f,.45f,.42f)); B(MidX - .7f, y + .86f, b0 + .1f, MidX - .07f, y + .9f, D - 1.3f, Mat.Marble, C(.9f,.9f,.88f));
            B(Ax1 - .55f, y, b0 + .5f, Ax1 - .02f, y + .8f, b0 + 1.5f, Mat.Enamel, C(.92f,.92f,.9f));
            foreach (var pos in new[] { new Vector3(Ax0 + 2, top - .12f, CorrZ), new Vector3(x1, top - .12f, f1 / 2), new Vector3(x2, top - .12f, f1 / 2), new Vector3(x1, top - .12f, (b0 + D) / 2), new Vector3(x2, top - .12f, (b0 + D) / 2) })
            {
                Lamps.Add(new LampSpec { Pos = pos, Range = 6 });
            }
            V(SW - 1f, y, CorrZ - .3f, SW - .35f, y + .015f, CorrZ + .3f, Mat.Fabric, C(.6f,.45f,.2f));
        }

        void Skin(bool alongX, float a0, float a1, float t0, float t1, float y0, float y1, Color c, List<Opening> holes)
        {
            int n = Boxes.Count; Walls.Build(Boxes, alongX, a0, a1, t0, t1, y0, y1, Mat.Plaster, c, holes);
            for (int i = n; i < Boxes.Count; i++) { var b = Boxes[i]; b.Kind = Solid.Visual; Boxes[i] = b; }
        }

        bool PlaceSpots(IList<ItemDef> items)
        {
            // Her odada dış duvar boyunca soldan sağa yerleştir
            var cursor = new Dictionary<Room, float>();
            foreach (var d in items)
            {
                bool front = d.Room == Room.Living || d.Room == Room.Bedroom, left = d.Room == Room.Bedroom || d.Room == Room.Kitchen;
                float x0 = left ? Ax0 + .15f : MidX + .2f, x1 = left ? MidX - (front ? .2f : .85f) : Ax1 - .2f, cur;
                if (!cursor.TryGetValue(d.Room, out cur)) cur = x0;
                if (cur + d.Size.x > x1) return false;
                float z = front ? d.Size.z / 2 + .06f : D - d.Size.z / 2 - .06f;
                Spots.Add(new Spot { Item = d.Id, Room = d.Room, Yaw = front ? 0 : 180, Pos = new Vector3(cur + d.Size.x / 2, FloorY + d.Size.y / 2 + .01f, z) });
                cursor[d.Room] = cur + d.Size.x + .22f;
            }
            return true;
        }

        bool PlaceTruck(IList<ItemDef> items)
        {
            // Kasada önden arkaya dizilir, en önde çırağa yer kalır: geniş eşya enine, dar olanlar yan yana
            float z = TruckFront + .7f, x = -TruckHalfW + .08f, row = 0;
            foreach (var d in items)
            {
                float sx = d.Size.x, sz = d.Size.z;
                if (x + sx > TruckHalfW - .05f) { z += row + .12f; x = -TruckHalfW + .08f; row = 0; }
                if (z + sz > TruckBack - .1f) return false;
                TruckSpots.Add(new Spot { Item = d.Id, Pos = new Vector3(TruckX + x + sx / 2, TruckFloor + d.Size.y / 2 + .02f, z + sz / 2), Yaw = 0 });
                x += sx + .1f; row = Mathf.Max(row, sz);
            }
            return true;
        }

        public bool InTruck(Vector3 p) { return Mathf.Abs(p.x - TruckX) < TruckHalfW && p.z > TruckFront && p.z < TruckBack && p.y > TruckFloor && p.y < 3; }

        void Street(Rng rng, Color fac)
        {
            B(-40, -.4f, -3.4f, 50, -.0f, -.2f, Mat.Paving, C(.68f,.66f,.62f)); B(-40, -.5f, D + .2f, 50, -.02f, D + 14, Mat.Leaf, C(.36f,.5f,.27f));
            B(-40, -.4f, -.2f, -.2f, 0, D + .2f, Mat.Paving, C(.62f,.6f,.57f)); B(Ax1 + .2f, -.4f, -.2f, 50, 0, D + .2f, Mat.Paving, C(.62f,.6f,.57f));
            B(-40, -.4f, -15, 50, -.02f, -3.4f, Mat.Asphalt, C(.43f,.425f,.42f)); B(-40, -.4f, -19, 50, 0, -15, Mat.Paving, C(.68f,.66f,.62f));
            for (float x = -38; x < 48; x += 4) V(x, -.02f, -9.3f, x + 2, -.012f, -9.15f, Mat.Enamel, C(.9f,.9f,.85f));
            // Kamyonet
            float a = TruckX - TruckHalfW, b = TruckX + TruckHalfW, z0 = TruckFront, z1 = TruckBack, f = TruckFloor; Color paint = C(.95f,.62f,.12f), dark = C(.08f,.08f,.09f);
            B(a - .06f, f - .14f, z0 - .06f, b + .06f, f, z1, Mat.Wood, C(.5f,.38f,.25f));
            B(a - .06f, f, z0, a, f + 2.15f, z1, Mat.Enamel, paint); B(b, f, z0, b + .06f, f + 2.15f, z1, Mat.Enamel, paint);
            B(a - .06f, f, z0 - .06f, b + .06f, f + 2.15f, z0, Mat.Enamel, paint); B(a - .06f, f + 2.15f, z0 - .06f, b + .06f, f + 2.21f, z1, Mat.Enamel, paint);
            B(a, .35f, z0 - 1.75f, b, 1.25f, z0 - .1f, Mat.Enamel, paint); B(a + .05f, 1.25f, z0 - 1.35f, b - .05f, 2.05f, z0 - .1f, Mat.Screen, dark); B(a + .02f, 2.05f, z0 - 1.4f, b - .02f, 2.15f, z0 - .1f, Mat.Enamel, paint);
            TruckDress(a, b, z0, z1, f, paint);
            const float run = 2.1f; float ang = Mathf.Atan2(f, run) * Mathf.Rad2Deg, len = Mathf.Sqrt(f * f + run * run), c = Mathf.Cos(ang * Mathf.Deg2Rad), s = Mathf.Sin(ang * Mathf.Deg2Rad);
            Boxes.Add(new Box(new Vector3(TruckX, f / 2 - .03f * c, z1 + run / 2 - .03f * s), new Vector3(1.9f, .06f, len), Mat.Metal, C(.6f,.62f,.64f), Solid.World, ang));
            // Karşı sıra ve yan binalar
            for (int i = 0; i < 9; i++) Block(-36 + i * 9.4f, -29, 8.6f, 10, rng.Int(3, 6), rng.Pick(FacadeTints) * rng.Range(.85f, 1.05f), true);
            for (int i = 0; i < 3; i++) { Block(-11.5f - i * 9.6f, 0, 9, D, rng.Int(3, 6), rng.Pick(FacadeTints), false); Block(Ax1 + 2.3f + i * 9.6f, 0, 9, D, rng.Int(3, 6), rng.Pick(FacadeTints), false); }
            for (int i = 0; i < 8; i++) { float x = -30 + i * 9; if (Mathf.Abs(x - TruckX) < 5) continue; Tree(new Vector3(x, 0, -2.4f), rng); Tree(new Vector3(x + 3, 0, -16.5f), rng); }
        }

        void Block(float x, float z, float w, float d, int floors, Color c, bool facePlusZ)
        {
            float h = floors * 2.9f; B(x, 0, z, x + w, h, z + d, Mat.Facade, c); V(x - .15f, h, z - .15f, x + w + .15f, h + .35f, z + d + .15f, Mat.Concrete, c * .8f);
            float wz = facePlusZ ? z + d : z - .03f;
            for (int f = 0; f < floors; f++) for (int k = 0; k < 3; k++)
            {
                float cx = x + w * (k + .5f) / 3; V(cx - .65f, f * 2.9f + .85f, wz, cx + .65f, f * 2.9f + 2.25f, wz + .03f, Mat.Enamel, Color.white);
                V(cx - .57f, f * 2.9f + .93f, wz + (facePlusZ ? .03f : -.02f), cx + .57f, f * 2.9f + 2.17f, wz + (facePlusZ ? .05f : 0), Mat.Screen, C(.2f,.28f,.34f)); if ((int)(cx * 7 + z * 3 + f * 13 + k * 5 + 1000) % 5 < 2) LitWindows.Add(Box.MinMax(cx - .56f, f * 2.9f + .94f, facePlusZ ? wz + .051f : wz - .024f, cx + .56f, f * 2.9f + 2.16f, facePlusZ ? wz + .054f : wz - .021f, Mat.Glow, ((int)(cx * 11 + f * 7 + 1000) % 3 == 0 ? C(.75f,.62f,.42f) : C(.8f,.52f,.26f)) * .55f, Solid.Visual));
                P(cx - .78f, f * 2.9f + .76f, facePlusZ ? wz : wz - .1f, cx + .78f, f * 2.9f + .85f, facePlusZ ? wz + .13f : wz + .03f, Mat.Concrete, C(.85f,.84f,.8f), Form.Box, .012f); P(cx - .74f, f * 2.9f + 2.25f, facePlusZ ? wz : wz - .04f, cx + .74f, f * 2.9f + 2.37f, facePlusZ ? wz + .07f : wz + .03f, Mat.Plaster, C(.93f,.92f,.87f), Form.Box, .012f); P(cx - .025f, f * 2.9f + .9f, facePlusZ ? wz + .04f : wz - .035f, cx + .025f, f * 2.9f + 2.2f, facePlusZ ? wz + .065f : wz, Mat.Enamel, Color.white);
                if (k == 1 && f > 0) { float o = facePlusZ ? 1 : -1, zf = facePlusZ ? wz : wz + .03f, q0 = Mathf.Min(zf, zf + o * .85f), q1 = Mathf.Max(zf, zf + o * .85f); P(cx - 1, f * 2.9f - .15f, q0, cx + 1, f * 2.9f, q1, Mat.Concrete, C(.8f,.78f,.74f), Form.Box, .015f); float r = zf + o * .82f; P(cx - 1, f * 2.9f + .88f, r - .025f, cx + 1, f * 2.9f + .93f, r + .025f, Mat.Metal, Iron); for (int b = 0; b <= 14; b++) P(cx - .985f + b * .14f, f * 2.9f, r - .008f, cx - .969f + b * .14f, f * 2.9f + .9f, r + .008f, Mat.Metal, Iron, Form.Box, -1); }
            }
        }

        void B(float x0, float y0, float z0, float x1, float y1, float z1, Mat m, Color c) { Boxes.Add(Box.MinMax(x0, y0, z0, x1, y1, z1, m, c)); }
        void V(float x0, float y0, float z0, float x1, float y1, float z1, Mat m, Color c) { Boxes.Add(Box.MinMax(x0, y0, z0, x1, y1, z1, m, c, Solid.Visual)); }
        static Color C(float r, float g, float b) { return new Color(r, g, b, 1); }
    }
}
