using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    /// Eşya yeşil yere ne kadar yakınsa teslim sayılır: tam üstüne koymak gerekmez, yakınına bırakılınca kendisi yerleşir.
    public static class Delivery
    {
        public static float Range(Vector3 size) { return .95f + Mathf.Max(size.x, size.z) * .2f; }
        public static bool Near(Vector3 item, Vector3 size, Spot s) { float x = item.x - s.Pos.x, z = item.z - s.Pos.z, r = Range(size); return Mathf.Abs(item.y - s.Pos.y) < 1.1f && x * x + z * z < r * r; }
    }

    /// Yere konmuş eşyaya yaslanıp itme.
    public static class PushMath
    {
        public static float Speed(float mass) { return Mathf.Lerp(1.15f, .4f, Mathf.Clamp01(mass / 110)); }
        /// Sürtünmeyi yenip eşyayı hız hedefine getiren, adamın gücüyle sınırlı kuvvet.
        public static float Force(float mass, float v, float goal, float strength) { return Mathf.Clamp(mass * 6 * (goal - v) + mass * 9.81f * .2f, 0, strength * .95f); }
    }

    /// Ev sahibinin ek ricası: evdeki küçük bir eşyayı başka odaya taşımak.
    public sealed class Errand
    {
        public ItemDef Item; public Spot From, To; public int Pay; public string Ask;

        static readonly string[,] Things = { { "pouf", "pufu" }, { "stool", "tabureyi" }, { "vase", "vazoyu" }, { "plant", "çiçeği" }, { "nightstand", "komodini" }, { "chair", "sandalyeyi" } };
        static readonly string[] Start = { "Hazır gelmişken, ", "Bir ricam daha var: ", "Zahmet olmazsa ", "Aklıma gelmişken, " }, StartEn = { "While you are here, ", "One more favour: ", "If it is no trouble, ", "Oh, before I forget, " };
        static string To_(Room r) { return r == Room.Living ? "salona" : r == Room.Bedroom ? "yatak odasına" : "mutfağa"; }
        static string ToEn(Room r) { return r == Room.Living ? "living room" : r == Room.Bedroom ? "bedroom" : "kitchen"; }
        public static string Place(Room r) { return L.T(r == Room.Living ? "Salon" : r == Room.Bedroom ? "Yatak odası" : "Mutfak", r == Room.Living ? "Living room" : r == Room.Bedroom ? "Bedroom" : "Kitchen"); }

        /// Kaç rica: ilk gün yok, sonra bir, beşinci günden sonra iki.
        public static int Count(int day) { return day < 2 ? 0 : day < 5 ? 1 : 2; }

        public static List<Errand> For(Contract c, BuildingPlan p)
        {
            var r = new List<Errand>(); if (c.Has(Mod.MoveOut)) return r; var rng = new Rng(c.Seed ^ 0x5A17); int want = Count(c.Day), first = rng.Int(0, 6), line = rng.Int(0, 4); var taken = new List<Spot>(p.Spots); Room[] rooms = { Room.Living, Room.Bedroom, Room.Kitchen };
            for (int i = 0; i < 6 && r.Count < want; i++)
            {
                int k = (first + i) % 6; var d = ItemCatalog.Get(Things[k, 0]); if (c.Items.Contains(d)) continue; int a = rng.Int(0, 3);
                for (int j = 0; j < 6; j++)
                {
                    Room from = rooms[(a + j / 2) % 3], to = rooms[(a + j / 2 + 1 + j % 2) % 3]; var s = Free(p, d, from, taken, rng); if (s == null) continue; taken.Add(s); var g = Free(p, d, to, taken, rng); if (g == null) { taken.Remove(s); continue; } taken.Add(g);
                    r.Add(new Errand { Item = d, From = s, To = g, Pay = 40 + d.Pay / 2 / 5 * 5, Ask = L.T(Start[line % 4] + "şu " + Things[k, 1] + " da " + To_(to) + " taşır mısın?", StartEn[line % 4] + "could you also move that " + d.En.ToLowerInvariant() + " to the " + ToEn(to) + "?") }); line++; break;
                }
            }
            return r;
        }

        /// Odanın duvar diplerinde boş yer: eşyalara, kapı önüne ve ev sahibinin yoluna değmez.
        static Spot Free(BuildingPlan p, ItemDef d, Room room, List<Spot> taken, Rng rng)
        {
            bool front = room != Room.Kitchen, left = room != Room.Living; float x0 = left ? p.Ax0 : p.MidX + .05f, x1 = left ? p.MidX - .05f : p.Ax1, z0 = front ? 0 : p.BackZ, z1 = front ? p.FrontDepth : p.D; const float gap = .07f; var ok = new List<Spot>();
            for (int wall = 0; wall < 4; wall++)
            {
                float yaw = wall == 0 ? 0 : wall == 1 ? 90 : wall == 2 ? 180 : -90, w = (wall % 2 == 0 ? d.Size.x : d.Size.z) / 2, l = (wall % 2 == 0 ? d.Size.z : d.Size.x) / 2;
                for (float t = 0; t <= 1; t += .04f)
                {
                    float x = wall == 1 ? x0 + gap + w : wall == 3 ? x1 - gap - w : Mathf.Lerp(x0 + gap + w, x1 - gap - w, t), z = wall == 0 ? z0 + gap + l : wall == 2 ? z1 - gap - l : Mathf.Lerp(z0 + gap + l, z1 - gap - l, t);
                    if (Clear(p, room, x, z, w, l, d.Size.y, taken) && (p.Home == null || p.Home.Reach(x, z, w, l, yaw))) ok.Add(new Spot { Item = d.Id, Room = room, Yaw = yaw, Pos = new Vector3(x, p.FloorY + d.Size.y / 2 + .01f, z) });
                }
            }
            return ok.Count == 0 ? null : ok[rng.Int(0, ok.Count)];
        }

        static bool Hit(float x, float z, float w, float l, float cx, float cz, float cw, float cl) { return Mathf.Abs(x - cx) < w + cw && Mathf.Abs(z - cz) < l + cl; }
        static bool Clear(BuildingPlan p, Room room, float x, float z, float w, float l, float h, List<Spot> taken)
        {
            float y = p.FloorY; foreach (var b in p.Boxes) if (b.Kind == Solid.World && b.C.y - b.S.y / 2 < y + h && b.C.y + b.S.y / 2 > y + .03f && Hit(x, z, w + .02f, l + .02f, b.C.x, b.C.z, b.S.x / 2, b.S.z / 2)) return false;
            foreach (var s in taken) { var q = ItemCatalog.Get(s.Item).Size; bool side = Mathf.Abs(Mathf.Sin(s.Yaw * Mathf.Deg2Rad)) > .5f; if (Hit(x, z, w + .14f, l + .14f, s.Pos.x, s.Pos.z, (side ? q.z : q.x) / 2, (side ? q.x : q.z) / 2)) return false; }
            foreach (var q in p.Decor) if (q.Solid && Hit(x, z, w + .08f, l + .08f, q.Pos.x, q.Pos.z, q.X + .04f, q.Z + .04f)) return false; foreach (var q in p.Props) if (Mathf.Abs(q.Pos.y - y) < 1 && Hit(x, z, w + .1f, l + .1f, q.Pos.x, q.Pos.z, .2f, .2f)) return false;
            // Kapıdan odaya giriş ve ev sahibinin yürüdüğü yol boş kalır
            int i = room == Room.Living ? 0 : room == Room.Bedroom ? 1 : 2; var path = HostPath.Route(p, i, (i + 1) % 3); for (float t = 0; t <= 1; t += .1f) { var a = Vector3.Lerp(path[0], path[1], t); if (Hit(x, z, w + .34f, l + .34f, a.x, a.z, 0, 0)) return false; }
            return !Hit(x, z, w + .55f, l + .75f, path[1].x, path[1].z, 0, 0);
        }
    }
}
