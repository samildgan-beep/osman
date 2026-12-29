using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Hamal.Core
{
    public enum Treat { None, Water, Sweet }

    /// Ev sahibinin gözündeki eşya. Seen: en son hangi hâlini fark etti (0 sağlam, 1 çizik, 2 çok hasarlı).
    public sealed class HostThing { public ItemDef Def; public Vector3 Pos, Ext; public float Condition = 1; public bool Held, Placed, Gone; public Spot Goal; public int Seen; /// Yerinden kaçıklığı (m, kadının sağına artı): "biraz sola" dediğinde düzeltilir
        public float Off; public bool Moving; internal bool Sore; }

    /// Ev sahibinin kararları ve yürüyüşü. Unity nesnesi bilmez: Runtime/Host çevreyi yazar, sonucu ekrana koyar; testler aynı kodu Unity'siz oynatır.
    public sealed class HostBrain
    {
        // --- Çevre: her karede Runtime yazar
        public Vector3 Player, PlayerHead; public Vector3? Mate; public HostThing Carry; public readonly List<HostThing> Things = new List<HostThing>(); public Vector3 Ahead; /// Taşınan eşya duvara çok yakın
        public bool Tight; public float PlayerYaw;
        // --- Sonuç
        public Vector3 Pos, Vel, Look; public float Yaw, Door; public readonly Acting Act = new Acting { Line = 1 }; public Treat Holding; public bool Hugging; public readonly HostMind Mind; public readonly HostNav Nav; public string Doing = "idle";
        /// Son eşyanın sevinci bitmeden iş kapanmaz
        public bool Busy { get { return pri == Joy || placed.Count > 0; } }
        public System.Action<string, Talk> Speak; public System.Action<string> Sound; public System.Action<Treat> Fed; public System.Action<HostThing> Nudge;

        const int Idle = 0, Meet = 2, Show = 3, Joy = 4, Hurt = 5, Fall = 6; readonly BuildingPlan p; readonly Hostess who; readonly Rng rng; readonly bool moveOut; readonly Stack<IEnumerator> run = new Stack<IEnumerator>(); int pri; float dt, time; Vector3 playerWas, playerVel; bool started;
        readonly Queue<HostThing> placed = new Queue<HostThing>(); HostThing shown, held; bool greeted, met, last; int treats;

        public HostBrain(BuildingPlan plan, Hostess h, int seed, bool moveOut)
        {
            p = plan; who = h; this.moveOut = moveOut; rng = new Rng(seed ^ 0x2B7F); Mind = new HostMind(h, seed); Nav = new HostNav(p); Pos = Nav.Near(Porch); Yaw = 270; Look = Pos + new Vector3(-3, 1.5f, 0); roam = rng.Range(8, 16); approach = rng.Range(9, 18); idleTalk = rng.Range(20, 40);
        }

        // --- Dışarıdan gelen olaylar
        public void Placed(HostThing t, bool final) { last = final; placed.Enqueue(t); }
        public void Bumped() { Mind.Hit(); if (!Home || !Sees(Player)) return; Flinch(.9f); lookAt = Carry; lookFor = 1.6f; if (!Say(Talk.Wall, false) && rng.Chance(.5f)) Sigh(); }
        public void Smashed() { Mind.Smashed(); Flinch(1.4f); Say(Talk.Wall, true); }
        public void Dropped(HostThing t) { if (time < fallCool) return; fallCool = time + 5; Mind.Fell(); if (Home && (t.Pos - Pos).magnitude < 9) Start(Fall, "fall", Fallen(t)); }
        public void Ached() { if (pri < Joy) { lookAt = null; lookFor = 0; if (Say(Talk.Rest, false)) Flash(rng.Int(0, 2), Gesture.Heart, 2); } }
        /// Ek görev gibi dışarıdan söylenen söz: bir süre susar.
        public void Asked(float seconds) { quiet = time + seconds; if (run.Count == 0) Flash(1, Gesture.Palm, 3, Player + Vector3.up); }

        // --- Kısa sorular
        public Vector3 Porch { get { return HostPath.Stand(p, HostPath.Door); } }
        public bool Home { get { return HostPath.AtHome(p, Player); } }
        bool Inside { get { return HostPath.InFlat(p, Player); } }
        float Gap { get { return Flat(Player - Pos).magnitude; } }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        Vector3 Ground(Vector3 v) { v.y = p.FloorY; return v; }
        bool Sees(Vector3 v) { return Nav.Sees(Pos, v); }
        public static bool Big(ItemDef d) { return d.Team || Mathf.Max(d.Size.x, Mathf.Max(d.Size.y, d.Size.z)) > 1.15f; }
        /// Açık kapının tutulan ucu (open 0..1).
        public Vector3 Handle(float open) { float a = open * 90 * Mathf.Deg2Rad, l = p.DoorW - .07f; return new Vector3(p.Ax0 + .05f + Mathf.Sin(a) * l, p.FloorY + 1.06f, p.CorrZ + p.DoorW / 2 - Mathf.Cos(a) * l); }

        /// Aynı türden boş hedefler içinde eşyaya en yakını.
        Spot Target(HostThing t)
        {
            if (moveOut || t == null) return null; Spot best = null; float near = 1e9f; foreach (var s in Goals) { if (s.Item != t.Def.Id || Things.Exists(o => o != t && o.Goal == s)) continue; float d = (s.Pos - t.Pos).sqrMagnitude; if (d < near) { near = d; best = s; } } return best;
        }
        public readonly List<Spot> Goals = new List<Spot>();

        // --- Konuşma: susmayı bilir. must: önemli söz, sırası gelince mutlaka söylenir.
        float quiet, talking; Talk lastTalk; string sideWord = "", treatWord = ""; HostThing about; int silent;
        bool Say(Talk t, bool must, HostThing it = null)
        {
            if (!Home || Speak == null) return false; if (!must && (time < quiet || !rng.Chance(who.Chatty) && silent < 2)) { if (time >= quiet) silent++; return false; }
            silent = 0; it = it ?? about ?? Carry; var goal = it == null ? null : it.Goal ?? Target(it); string s = HostMind.Fill(Mind.Pick(t), it == null ? L.T("eşya", "thing") : it.Def.Name.ToLowerInvariant(), goal == null ? L.T("oda", "room") : L.T(RoomName(goal.Room), RoomName(goal.Room).ToLowerInvariant()), sideWord, treatWord, Mind.Tally());
            talking = time + 1.1f + s.Length * .045f; quiet = talking + rng.Range(4, 9) / Mathf.Max(.4f, who.Chatty); lastTalk = t; Speak(s, t); return true;
        }
        static string RoomName(Room r) { return r == Room.Bath ? L.T("Banyo", "Bathroom") : Errand.Place(r); }
        public bool Talking { get { return time < talking; } }
        void Sigh() { sigh = 1.6f; if (Sound != null) Sound("sigh"); }
        float sigh, fallCool;

        // --- Jestler. Flash: işini bırakmadan bir an araya giren hareket.
        readonly Gesture[] want = new Gesture[2]; readonly Vector3[] aim = new Vector3[2]; readonly Gesture[] flash = new Gesture[2]; readonly float[] flashFor = new float[2]; readonly Vector3[] flashAim = new Vector3[2]; float hip, bow, knee, nodT, nodAmp, shakeT;
        void Hands(Gesture l, Gesture r) { want[0] = l; want[1] = r; }
        void Rest_() { Hands(Gesture.Down, Gesture.Down); bow = knee = 0; hands = false; } bool hands;
        void One(int s, Gesture g, Vector3 at, Gesture other = Gesture.Down) { hands = true; want[s] = g; want[1 - s] = other; aim[0] = aim[1] = at; }
        void Both(Gesture g, Vector3 at) { hands = true; want[0] = want[1] = g; aim[0] = aim[1] = at; }
        void Flash(int s, Gesture g, float sec, Vector3 at = default(Vector3)) { flash[s] = g; flashFor[s] = sec; flashAim[s] = at; }
        void Flinch(float sec) { if (pri == Joy && (Hugging || Holding != Treat.None)) return; bool mouth = rng.Chance(.5f); int s = rng.Int(0, 2); Flash(s, mouth ? Gesture.Mouth : Gesture.Chest, sec); Flash(1 - s, mouth ? Gesture.Down : Gesture.Chest, sec * .9f); Act.Swift = 1.4f; }
        void Nod(int times) { nodT = times * .42f; nodAmp = rng.Range(7, 12); }
        void Refuse(float sec) { shakeT = sec; }
        int SideOf(Vector3 v) { return Vector3.Dot(v - Pos, Quaternion.Euler(0, Yaw, 0) * Vector3.right) < 0 ? 0 : 1; }

        // --- Senaryolar: sırayla akan küçük işler
        void Start(int pr, string name, IEnumerator s) { Drop(); run.Push(s); pri = pr; Doing = name; }
        void Drop() { run.Clear(); pri = Idle; Doing = "idle"; path = null; Rest_(); Holding = Treat.None; Hugging = false; glue = null; face = null; about = null; }
        void Advance()
        {
            while (run.Count > 0) { var s = run.Peek(); if (!s.MoveNext()) { if (run.Count > 0 && run.Peek() == s) { run.Pop(); if (run.Count == 0) { Drop(); settle = rng.Range(1.5f, 4); } } continue; } var c = s.Current as IEnumerator; if (c != null) { run.Push(c); continue; } return; }
        }
        IEnumerator Wait(float s) { for (float t = 0; t < s; t += dt) yield return null; }
        /// Yürür ve varınca biter; yol kapanırsa ya da çok uzarsa vazgeçer.
        IEnumerator Go(Vector3 to, float within = .08f, float limit = 12) { Walk(to); for (float t = 0; path != null && t < limit; t += dt) { if (Flat(to - Pos).magnitude < within) break; yield return null; } path = null; }

        /// Daire kapısını içeriden açar, hamalı karşılar.
        IEnumerator Greet()
        {
            greeted = true; if (Door < .5f) { yield return Open(); } face = () => Player; lookAt = null; bool wave = who.Nature == Nature.Hasty || who.Nature == Nature.Warm; for (float t = 0; t < 4 && Gap > 3.2f; t += dt) yield return null;
            if (wave) One(1, Gesture.Wave, Player); else if (who.Nature == Nature.Fussy) Both(Gesture.Clasp, Pos); else One(1, Gesture.Heart, Pos); Say(Talk.Greet, true); met = true; if (!wave) Nod(1); yield return Wait(1.5f); Rest_(); if (Carry == null) { One(1, Gesture.Palm, Pos + new Vector3(2, .9f, p.CorrZ - Pos.z)); yield return Wait(1.3f); } Rest_(); yield return Wait(.5f);
        }
        IEnumerator Open()
        {   // Kolu tutar, kanat döndükçe geri geri çekilir
            Vector3 hinge = new Vector3(p.Ax0, p.FloorY, p.CorrZ + p.DoorW / 2), end = Porch - hinge; float a1 = Mathf.Atan2(end.x, -end.z), r1 = Flat(end).magnitude, a0 = 42 * Mathf.Deg2Rad, r0 = Mathf.Max(1.08f, p.DoorW + .12f); System.Func<float, Vector3> at = u => { float a = Mathf.Lerp(a0, a1, u), r = Mathf.Lerp(r0, r1, u); return hinge + new Vector3(Mathf.Sin(a) * r, 0, -Mathf.Cos(a) * r); };
            face = () => Handle(Door); yield return Go(at(0), .06f, 3); lookAt = null; for (float t = 0; t < .4f; t += dt) { One(0, Gesture.Door, Handle(Door)); yield return null; } if (Sound != null) Sound("latch");
            for (float u = 0; u < 1; u += dt / 1.35f) { float k = Mathf.SmoothStep(0, 1, u); Door = Mathf.Max(Door, k * .93f); glue = at(k); One(0, Gesture.Door, Handle(Door)); yield return null; } Door = Mathf.Max(Door, .93f); glue = null; Rest_();
        }

        /// Önden gider: büyük eşyaya önce kapıyı tutar, sonra odaya götürür, yerini parmağıyla gösterir.
        IEnumerator Lead(HostThing t)
        {
            shown = t; about = t; var goal = Target(t); if (goal == null) yield break; int room = HostNav.Area(goal.Room); bool big = Big(t.Def);
            if (big && !Inside && Flat(Porch - Pos).magnitude < 3.5f)
            {
                if (Flat(Porch - Pos).magnitude > .15f) yield return Go(Porch); face = () => Player; bool told = false;
                for (float s = 0; s < 30 && Carry == t && !(Inside && Player.x > p.Ax0 + .1f) && Home; s += dt) { Door = Mathf.MoveTowards(Door, 1, dt); One(0, Gesture.Door, Handle(Door)); if (s > .5f && !told && Gap < 4.2f) { told = true; Say(Talk.Door, true, t); } lookAt = Mathf.Repeat(s, 3.4f) < 2.1f ? t : null; lookFor = .3f; yield return null; }
                Rest_(); if (Carry != t) yield break;
            }
            var stand = Stand(room, Ground(goal.Pos), 1.75f, true); var mine = Nav.Find(Pos, stand); var his = Nav.Find(Player, stand); bool ahead = mine != null && (his == null || HostNav.Length(Pos, mine) < HostNav.Length(Player, his) + .35f);
            var gate = Nav.Gate(room); int side = SideOf(gate); face = () => gate; One(side, Gesture.Palm, gate + Vector3.up * 1.15f); lookAt = null; Say(Talk.Lead, true, t); yield return Wait(ahead ? .55f : 1.4f); Rest_(); face = null;
            if (!ahead) { for (float s = 0; s < 12 && Carry == t && Nav.Area(Player) != room; s += dt) yield return null; if (Carry != t) yield break; stand = Stand(room, Ground(goal.Pos), 1.75f, true); }
            Walk(stand); float lag = 0;
            for (float s = 0; s < 40 && path != null && Carry == t; s += dt)
            {   // Arada geride kalan hamalı bekler, dönüp eliyle çağırır
                if (Gap > 3.3f && lag <= 0) lag = .001f; if (lag > 0) { lag += dt; hold = .2f; face = () => Player; if (lag > .4f) One(SideOf(gate), Gesture.Palm, (Nav.Area(Pos) == room ? Ground(goal.Pos) : gate) + Vector3.up); if (Gap < 2.2f || lag > 9) { lag = -3; Rest_(); face = null; } } else if (lag < 0) lag = Mathf.Min(0, lag + dt); yield return null;
            }
            Rest_(); if (Carry != t) yield break; face = () => Player; for (float s = 0; s < 14 && Carry == t && Nav.Area(Player) != room; s += dt) yield return null; if (Carry != t) yield break;
            var spot = goal.Pos; face = () => (Player + spot) / 2; One(SideOf(spot), Gesture.Point, spot + Vector3.up * .1f, rng.Chance(.4f) ? Gesture.Hip : Gesture.Down); point = spot; pointFor = 1.1f; yield return Wait(.35f); Say(Talk.Where, rng.Chance(who.Chatty), t); yield return Wait(rng.Range(1.7f, 2.6f)); Rest_(); face = null;
        }

        /// Yanına gidilecek yer: eşyanın çevresinde, hamalın dibinde olmayan boş nokta.
        Vector3 Beside(HostThing t)
        {
            var c = Ground(t.Pos); Vector3 best = Pos; float low = 1e9f; for (int k = 0; k < 32; k++) for (int ring = 0; ring < 3; ring++)
            {
                float a = k * Mathf.PI / 16, x = Mathf.Cos(a), z = Mathf.Sin(a), edge = Mathf.Min(t.Ext.x / Mathf.Max(.01f, Mathf.Abs(x)), t.Ext.z / Mathf.Max(.01f, Mathf.Abs(z))), r = edge + .42f + ring * .22f; var v = c + new Vector3(x * r, 0, z * r); if (!Nav.Free(v) || Nav.Doorway(v) || !Nav.Sees(v, c) || Nav.Area(v) != Nav.Area(c)) continue;
                float m = Flat(v - Player).magnitude, cost = Flat(v - Pos).magnitude * .5f + ring * .35f + Mathf.Max(0, .95f - m) * 4; if (cost < low) { low = cost; best = v; }
            }
            return best;
        }
        /// Eşyanın üstüne eğilip bakar: alçaksa dizini de kırar.
        void Stoop(HostThing t) { float top = t.Pos.y + t.Ext.y - p.FloorY, low = Mathf.Clamp01((1.35f - top) / 1.0f); bow = 14 + 26 * low; knee = .16f * low; int s = SideOf(t.Pos); One(s, Gesture.Touch, t.Pos + Vector3.up * (t.Ext.y * .8f), low > .35f ? Gesture.Knee : Gesture.Hip); face = () => t.Pos; lookAt = t; lookFor = .5f; }

        /// Çizik: yanına gider, eğilip bakar, değerine ve sayısına göre konuşur.
        IEnumerator Scratch(HostThing t)
        {
            about = t; int look = DamageRules.Look(t.Condition); t.Seen = look; t.Sore = true; lookAt = t; lookFor = 2; Flinch(.8f); yield return Wait(.45f);
            if (!t.Held) { yield return Go(Beside(t)); for (float s = 0; s < 1.5f; s += dt) { Stoop(t); yield return null; } } else { face = () => t.Pos; bow = 10; for (float s = 0; s < .7f && Gap > .85f; s += dt) { lookAt = t; lookFor = .5f; yield return null; } }
            bow = knee = 0; yield return React(t, Mind.Scratched(t.Def, look));
        }
        IEnumerator React(HostThing t, Talk talk)
        {
            face = () => Player; lookAt = null; lookFor = 0; bool dear = HostMind.Precious(t.Def), angry = talk == Talk.FedUp || Mind.Cross; if (talk == Talk.FedUp) { Both(Gesture.Shrug, Player); Refuse(1.6f); } else if (angry) { Both(Gesture.Hip, Player); Refuse(1.1f); } else if (dear) One(1, Gesture.Heart, Pos); else One(rng.Int(0, 2), Gesture.Neck, Pos);
            yield return Wait(.3f); Say(talk, true, t); if (t.Held) { for (float s = 0; s < 1.8f && Gap > .85f; s += dt) yield return null; Rest_(); yield break; } yield return Wait(2.1f); if (talk == Talk.FedUp) { Both(Gesture.Hip, Player); yield return Wait(1.6f); } else if (!angry) { Sigh(); yield return Wait(.8f); } Rest_();
        }

        /// Eşya düştü: irkilir, önce hamala sorar, sonra eşyaya bakar.
        IEnumerator Fallen(HostThing t)
        {
            about = t; lookAt = t; lookFor = .6f; var back = Flat(Pos - t.Pos).normalized * .3f; Flinch(1.1f); if (Nav.Free(Pos + back)) glue = Pos + back; yield return Wait(.45f); glue = null; face = () => Player; lookAt = null; lookFor = 0; Say(Talk.Fall, true, t);
            if (Gap > 1.7f && Sees(Player)) { Walk(Nav.Near(Player + Flat(Pos - Player).normalized * 1.25f)); } One(1, Gesture.Palm, Player + Vector3.up); for (float s = 0; s < 1.9f; s += dt) yield return null; path = null; Rest_(); if (t.Held || t.Gone || !Reach(t.Pos)) { yield break; }
            face = null; yield return Go(Beside(t)); for (float s = 0; s < 1.4f; s += dt) { Stoop(t); yield return null; } bow = knee = 0; int look = DamageRules.Look(t.Condition);
            if (look > t.Seen) { t.Seen = look; t.Sore = true; yield return React(t, Mind.Scratched(t.Def, look)); } else { face = () => Player; lookAt = null; One(1, Gesture.Heart, Pos); Say(Talk.Item, true, t); yield return Wait(1.8f); Rest_(); }
        }
        bool Reach(Vector3 v) { return v.x > p.Ax0 && Mathf.Abs(v.y - p.FloorY) < 2 && v.z > 0 && v.z < p.D; }

        /// Eşya yerine kondu: gidip bakar; beğenmezse "biraz sola" der, beğenirse sarılır ve ikram eder.
        IEnumerator Admire(HostThing t, bool final)
        {
            about = t; if (!Reach(t.Pos)) yield break; lookAt = t; lookFor = 1; yield return Wait(.5f); var at = Beside(t); if (Flat(at - Pos).magnitude > .7f || !Sees(t.Pos)) yield return Go(at, .1f, 9); face = () => t.Pos;
            int look = DamageRules.Look(t.Condition); for (float s = 0; s < .8f; s += dt) { lookAt = t; lookFor = .4f; Act.Tilt = 8; yield return null; }
            if (look > t.Seen) { yield return Scratch(t); Mind.Joy *= .5f; if (final) { yield return Wait(.6f); Say(Talk.Bye, true, t); } yield break; }
            if (t.Sore) { for (float s = 0; s < 1.6f; s += dt) { Stoop(t); yield return null; } bow = knee = 0; Rest_(); Sigh(); yield return Wait(1); if (final) Say(Talk.Bye, true, t); yield break; }
            if (Mathf.Abs(t.Off) > .01f && Home) yield return Adjust(t); t.Off = 0; Mind.Pleased(); face = () => Player; lookAt = null; lookFor = 0;
            if (Mind.Cross) { Nod(1); One(rng.Int(0, 2), Gesture.Hip, Pos); yield return Wait(1.2f); if (final) Say(Talk.Bye, true, t); Rest_(); yield break; }
            Both(rng.Chance(.5f) ? Gesture.Clasp : Gesture.Chest, Pos); Nod(2); Say(final ? Talk.Bye : Mind.Spotless && Mind.Clean > 1 && rng.Chance(.4f) ? Talk.Praise : Talk.Done, true, t); yield return Wait(1.1f); Rest_();
            yield return Hug(); if (Gap < 3.5f && Home) yield return Serve();
        }
        IEnumerator Adjust(HostThing t)
        {
            bool right = t.Off < 0; sideWord = right ? L.T("sağa", "right") : L.T("sola", "left"); var c = t.Pos - Ground(Pos); var across = Vector3.Cross(Vector3.up, ViewOf(t)); var to = t.Pos + across * (right ? .9f : -.9f); int s = SideOf(to); Say(Talk.Adjust, true, t); bool asked = false;
            for (float w = 0; w < 14 && Mathf.Abs(t.Off) > .01f; w += dt)
            {   // Hamal yanına gelince iter; gelmezse kendi iter
                One(s, Gesture.Palm, to + across * ((right ? 1 : -1) * .25f * Mathf.Sin(w * 5)) + Vector3.up * .25f, Gesture.Hip); lookAt = Mathf.Repeat(w, 2.6f) < 1.6f ? t : null; lookFor = .3f; bool near = Carry == null && Flat(Player - t.Pos).magnitude < Mathf.Max(t.Ext.x, t.Ext.z) + .95f && Sees(Player);
                if (!asked && w > 1.5f && (near || w > 8)) { asked = true; if (!near) { Walk(Beside(t)); for (float g = 0; g < 4 && path != null; g += dt) yield return null; Both(Gesture.Push, t.Pos); yield return Wait(.4f); } if (Nudge != null) Nudge(t); if (!near) { for (float g = 0; g < 1.3f; g += dt) { Both(Gesture.Push, t.Pos); yield return null; } } } yield return null;
            }
            Rest_(); Nod(1); yield return Wait(.4f);
        }
        /// Eşya duvara dayalıdır; kadının ona bakış yönü (sağ-sol buna göredir).
        Vector3 ViewOf(HostThing t) { return new Vector3(0, 0, t.Pos.z < p.CorrZ ? -1 : 1); }

        IEnumerator Hug()
        {
            face = () => Player; float still = 0; for (float s = 0; s < 6; s += dt)
            {
                if (!Home || Carry != null || Gap > 4.5f || !Sees(Player)) { path = null; yield break; } still = playerVel.magnitude < .5f ? still + dt : 0; if (Gap < .95f && still > .25f) break; if (Gap > .85f && (path == null || Flat(goTo - Player).magnitude > .9f)) Walk(Player + Flat(Pos - Player).normalized * .62f, true); yield return null;
            }
            path = null; if (Gap > 1.1f || Carry != null) yield break; Hugging = true; for (float s = 0; s < 1.9f; s += dt)
            {
                if (playerVel.magnitude > .9f && s > .3f || Gap > 1 || Carry != null) break; var d = Flat(Pos - Player); d = d.sqrMagnitude < .001f ? Vector3.back : d.normalized; glue = Player + d * .37f; Both(Gesture.Hug, Player + Vector3.up * 1.3f); aim[0] = aim[1] = new Vector3(Player.x, p.FloorY + 1.3f, Player.z); Act.Tilt = 14; yield return null;
            }
            Hugging = false; Rest_(); glue = null; var away = Pos + Flat(Pos - Player).normalized * .45f; if (Nav.Free(away)) for (float s = 0; s < .7f; s += dt) { glue = away; yield return null; } glue = null;
        }
        IEnumerator Serve()
        {
            var treat = treats++ % 2 == (who.Nature == Nature.Warm ? 1 : 0) ? Treat.Water : Treat.Sweet; treatWord = treat == Treat.Water ? L.T("soğuk su", "a glass of cold water") : L.T("tatlı", "some baklava"); int s = 1; face = () => Player; Holding = treat; bool told = false; float near = 0;
            for (float w = 0; w < 7 && Home && Carry == null; w += dt)
            {
                One(s, treat == Treat.Water ? Gesture.Offer : Gesture.Plate, Player + Vector3.up * 1.1f); if (!told && w > .5f) { told = true; Say(Talk.Serve, true); } if (Gap > 1.15f && w > .8f && path == null && Gap < 4 && Sees(Player)) Walk(Player + Flat(Pos - Player).normalized * .9f, true); near = Gap < 1.4f && w > .9f ? near + dt : 0;
                if (near > .9f) { Holding = Treat.None; if (Fed != null) Fed(treat); Nod(1); break; } yield return null;
            }
            Holding = Treat.None; path = null; Rest_(); yield return Wait(.6f);
        }

        // --- Boş zaman: durur, kıpırdanır, arada yaklaşıp bakar; sebepsiz dolaşmaz.
        float roam, approach, idleTalk, settle, still_, wayCheck, lonely, poseFor, tightFor, nearNext, mism; int pose = 2; List<Vector3> route; float routeAt; bool close;
        void Idle_()
        {
            if (path != null) return; bool home = Home; if ((wayCheck -= dt) <= 0)
            {
                wayCheck = .2f; crowd = home && Gap < .85f && Carry != null || home && Gap < .62f ? crowd + .2f : 0; if (home && (crowd > .35f || InWay(Pos))) { crowd = 0; StepAside(); return; }
            }
            if (!home) { mism = 0; if ((lonely += dt) > 3 && Flat(Pos - Porch).magnitude > .4f && settle <= 0) { Walk(Porch); lonely = -rng.Range(10, 20); } else if (lonely > 30 && rng.Chance(dt * .03f)) { Walk(Stand(rng.Int(0, 3), Pos, 2.5f, false)); lonely = 0; } settle -= dt; return; }
            lonely = 0; settle -= dt; int mine = Nav.Area(Pos), his = Nav.Area(Player); bool far = Gap > 3.4f || his >= 0 && mine != his; mism = far ? mism + dt : 0; roam -= dt; approach -= dt; still_ += dt;
            if (mism > 1.1f + settle * .3f && his >= 0 && playerVel.magnitude < 2.5f) { Walk(Stand(his, Ground(Player), who.Close, false)); mism = 0; close = false; roam = rng.Range(14, 28); return; }
            if (far || his < 0) return;
            if (approach < 0) { approach = rng.Range(13, 26); if (!close && Gap > 1.5f && !Mind.Cross) { close = true; Walk(Stand(his, Ground(Player), 1.15f, false)); roam = rng.Range(5, 8); peek = 2.4f; return; } }
            if (roam < 0) { roam = rng.Range(16, 32); close = false; var v = Stand(his, Ground(Player), who.Close + rng.Range(-.3f, .5f), false); if (Flat(v - Pos).magnitude > .7f) Walk(v); }
        }
        float peek, crowd;
        void StepAside() { int a = Nav.Area(Pos); if (a < 0) { a = Nav.Area(Player); var g = Carry == null ? null : Target(Carry); if (a < 0) a = g != null ? HostNav.Area(g.Room) : Pos.x < p.MidX ? 1 : 0; } var v = Stand(a, Ground(Player), 1.9f, true); if (Flat(v - Pos).magnitude > .2f) { Walk(v); hurry = true; } }

        /// Hamalın yolu: şu an gittiği yön ve eşya taşıyorsa hedefe kadar olan güzergâh.
        List<Vector3> Route()
        {
            if (Carry == null) return null; if (time < routeAt && route != null) return route; routeAt = time + .6f; var g = Target(Carry); var to = g != null ? Ground(g.Pos) : moveOut ? new Vector3(p.Ax0 + .3f, p.FloorY, p.CorrZ) : Ground(Player); if (g != null) to = to - ViewZ(to) * (ItemCatalog.Get(g.Item).Size.z + .6f);
            route = Nav.Find(new Vector3(Mathf.Max(Player.x, p.Ax0 + .3f), p.FloorY, Player.x < p.Ax0 ? p.CorrZ : Player.z), to) ?? new List<Vector3>(); route.Insert(0, Ground(Player)); return route;
        }
        Vector3 ViewZ(Vector3 v) { return new Vector3(0, 0, v.z < p.CorrZ ? -1 : 1); }
        float Room_ { get { return Carry == null ? .6f : .5f + Mathf.Min(.45f, Mathf.Max(Carry.Ext.x, Carry.Ext.z) * .55f); } }
        bool InWay(Vector3 v)
        {
            if (!Home) return false; if (Nav.Doorway(v) && Gap < 4) return true; float wide = Room_; var r = Route(); if (r != null && (Flat(v - Porch).magnitude > .3f || run.Count == 0) && HostNav.Away(v, r) < wide) return true; if (playerVel.magnitude < .3f) return false; return HostNav.Away(v, Player, Player + Flat(playerVel).normalized * 1.9f) < (r == null ? .5f : wide);
        }

        /// Durulacak yer: odada, hamala yakın ama yolunun dışında, kapı aralığından uzakta. Her seferinde aynı yer çıkmaz.
        Vector3 Stand(int area, Vector3 near, float want_, bool clear)
        {
            if (area < 0) area = Pos.x < p.MidX ? 1 : 0; var r = Route(); float wide = Room_ + .1f, low = 1e9f; var best = Pos; bool any = false; foreach (var v in Nav.Places(area))
            {
                float d = Flat(v - near).magnitude, c = Mathf.Abs(d - want_) * (d < want_ ? 1.8f : 1) + Flat(v - Pos).magnitude * .12f + rng.Value * .55f; if (d < .7f) c += 5; if (Flat(v - Player).magnitude < .9f) c += 4; if (r != null) c += Mathf.Max(0, wide - HostNav.Away(v, r)) * 9; if (playerVel.magnitude > .3f) c += Mathf.Max(0, .8f - HostNav.Away(v, Player, Player + Flat(playerVel).normalized * 1.9f)) * 5; if (c < low && Nav.Sees(v, near)) { low = c; best = v; any = true; }
            }
            if (!any) foreach (var v in Nav.Places(area)) { float c = Flat(v - near).magnitude; if (c < low) { low = c; best = v; } } return best;
        }

        // --- Boş duruşlar: iki el belde, biri iner, öbürü iner, ağırlık tek bacağa geçer, el boyna gider... sıra her seferinde değişir.
        void Pose_()
        {
            if ((poseFor -= dt) > 0 || path != null) return; float r = rng.Value; int side = rng.Int(0, 2); bool cross = Mind.Cross; int next;
            switch (pose)
            {
                case 0: next = r < .72f ? 1 : r < .9f ? 5 : 2; break; // iki el belde
                case 1: next = r < .6f ? 2 : r < .8f ? 0 : 4; break; // tek el belde
                case 2: next = r < .5f ? 3 : r < .72f ? 0 : r < .88f ? 5 : 1; break; // düz
                case 3: next = r < .35f ? 4 : r < .6f ? 1 : r < .8f ? 0 : 2; break; // ağırlık tek bacakta
                case 4: next = r < .45f ? 2 : r < .8f ? 3 : 1; break; // el boyunda
                default: next = r < .5f ? 3 : r < .8f ? 2 : 0; break; // eller önde
            }
            if (cross && r < .6f) next = pose == 0 ? 1 : 0; if (cross && next == 5) next = 1; if (next == pose) next = 2;
            if (next == 1 && pose == 0) { want[side] = Gesture.Down; want[1 - side] = Gesture.Hip; } else if (next == 1) Hands(side == 0 ? Gesture.Hip : Gesture.Down, side == 1 ? Gesture.Hip : Gesture.Down); else if (next == 0) Hands(Gesture.Hip, Gesture.Hip); else if (next == 4) { want[side] = Gesture.Neck; want[1 - side] = want[1 - side] == Gesture.Hip ? Gesture.Hip : Gesture.Down; } else if (next == 5) Hands(Gesture.Clasp, Gesture.Clasp); else Hands(Gesture.Down, Gesture.Down);
            hip = next == 2 ? 0 : next == 1 ? (want[0] == Gesture.Hip ? -1 : 1) : next == 3 || next == 4 ? (rng.Chance(.7f) ? (hip > 0 ? -1 : 1) : hip) : rng.Chance(.5f) ? rng.Range(-1, 1) : hip; pose = next; poseFor = next == 4 ? rng.Range(1.8f, 3.6f) : next == 2 ? rng.Range(1.6f, 4.5f) : rng.Range(2.8f, 7.5f); Act.Swift = rng.Range(.75f, 1.15f);
        }

        // --- Yürüyüş
        List<Vector3> path; Vector3 goTo; float speed, hold, stuck, replan; bool hurry; Vector3? glue; System.Func<Vector3> face;
        public bool Walking { get { return speed > .15f; } }
        void Walk(Vector3 to, bool person = false) { goTo = to; hurry = false; stuck = 0; path = Nav.Find(Pos, to, person ? (Vector3?)null : Ground(Player)); if (path != null && path.Count > 0 && Flat(path[path.Count - 1] - Pos).magnitude < .06f) path = null; }
        bool Ahead_(Vector3 who_, Vector3 dir, float reach) { var d = Flat(who_ - Pos); return Mathf.Abs(who_.y - Pos.y) < 1 && d.magnitude < reach && Vector3.Dot(d.normalized, dir) > .35f; }
        void Move()
        {
            var was = Pos; hold -= dt; float top = who.Pace * (Mind.Cross ? 1.1f : 1) * (hurry ? 1.25f : 1); if (glue.HasValue) { var d = Flat(glue.Value - Pos); float m = d.magnitude; if (m > 1e-4f) Pos += d / m * Mathf.Min(m, Mathf.Min(1.6f, m * 6 + .05f) * dt); speed = 0; }
            else if (path != null && path.Count > 0)
            {
                if ((replan -= dt) <= 0) { replan = .4f; if (!Nav.Clear(Pos, path[0])) { bool h = hurry; Walk(goTo); hurry = h; if (path == null || path.Count == 0) { Vel = Vector3.zero; path = null; return; } } } // eşya kondu ya da kenara itildi: yolu yeniler
                var to = Flat(path[0] - Pos); float left = to.magnitude; for (int i = 1; i < path.Count; i++) left += (path[i] - path[i - 1]).magnitude; var dir = to.sqrMagnitude > 1e-6f ? to.normalized : Vector3.forward;
                bool block = squeeze > 0 ? false : Ahead_(Player, dir, face != null && Flat(goTo - Player).magnitude < 1 ? .5f : .85f) || Mate.HasValue && Ahead_(Mate.Value, dir, .8f); float turn = Mathf.Abs(Mathf.DeltaAngle(Yaw, Bearing(dir)));
                float want_ = block || hold > 0 ? 0 : Mathf.Min(top, Mathf.Sqrt(2 * 1.5f * left) + .12f) * Mathf.Clamp01(1.25f - turn / 80); speed = Mathf.MoveTowards(speed, want_, dt * (want_ < speed ? 3.2f : 1.9f)); float step = speed * dt;
                while (step > 0 && path.Count > 0) { var d = Flat(path[0] - Pos); float m = d.magnitude; if (m <= step + .004f) { Pos = new Vector3(path[0].x, Pos.y, path[0].z); step -= m; path.RemoveAt(0); } else { Pos += d / m * step; step = 0; } }
                if (path.Count == 0) { path = null; }
                stuck = block ? stuck + dt : Mathf.Max(0, stuck - dt); if (stuck > 1.2f) { stuck = 0; if (++retries > 4) { retries = 0; path = null; } else { var keep = goTo; bool h = hurry; Walk(keep); hurry = h; } } if (path == null) retries = 0;
            }
            else { speed = Mathf.MoveTowards(speed, 0, dt * 4); }
            // Dibine giren hamala yer açar
            if (!Hugging && !glue.HasValue) { var d = Flat(Pos - Player); float m = d.magnitude; if (m < .55f && Mathf.Abs(Pos.y - Player.y) < 1) { var q = Pos + (m > .01f ? d / m : Vector3.forward) * Mathf.Min((.55f - m) * 4, 1.4f) * dt; if (Nav.Free(q)) Pos = q;
                else if (squeeze <= 0) foreach (float a in new[] { 50f, -50, 90, -90 }) { var e = Pos + Quaternion.Euler(0, a, 0) * (q - Pos); if (Nav.Free(e)) { Pos = e; break; } } } }
            // Eşyalı dar odada karşı karşıya kalınırsa yan dönüp hamalın yanından geçer
            squeeze -= dt; pinned = !Hugging && !glue.HasValue && Home && Gap < .7f && playerVel.magnitude < .3f && Carry != null ? pinned + dt : Mathf.Max(0, pinned - dt * 2); if (pinned > .9f && squeeze <= 0) { pinned = 0; int a = Nav.Area(Player); goTo = Stand(a < 0 ? Nav.Area(Pos) : a, Ground(Player), 1.9f, true); path = Nav.Find(Pos, goTo); if (path != null) { squeeze = 2.5f; hurry = true; } }
            Pos.y = p.FloorY; Vel = dt > 0 ? (Pos - was) / dt : Vector3.zero;
        }
        int retries; float pinned, squeeze;
        static float Bearing(Vector3 d) { return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

        // --- Beden ve bakış yönü: baş her bakışta başka hız ve açıyla döner, gövde ancak gerekince.
        HostThing lookAt; float lookFor, glance, pointFor; Vector3 point, jitter; int gazeOn; float bodyOff, bodyT, turnGoal; bool turning;
        void Gaze()
        {
            lookFor -= dt; pointFor -= dt; bool home = Home || Flat(Player - Pos).magnitude < 7 && Mathf.Abs(Player.y - Pos.y) < 1.5f && Sees(Player);
            if ((glance -= dt) <= 0)
            {
                float r = rng.Value; var some = lookAt ?? Carry; jitter = new Vector3(rng.Range(-.07f, .07f), rng.Range(-.06f, .05f), rng.Range(-.07f, .07f)); Act.Share = rng.Range(.5f, 1); Act.Rate = rng.Range(2.6f, 8.5f); tilt = rng.Chance(.45f) ? 0 : rng.Range(-8, 8);
                if (Talking) gazeOn = r < .78f ? 0 : some != null ? 1 : 2; else if (Carry != null && home) gazeOn = r < .5f ? 1 : r < .85f ? 0 : 2; else if (home) gazeOn = r < .55f ? 0 : r < .72f && about != null ? 1 : 2; else gazeOn = r < .4f ? 3 : 2;
                if (gazeOn == 2) { var q = Quaternion.Euler(0, Yaw + rng.Range(-70, 70), 0) * Vector3.forward; ambient = Pos + q * rng.Range(1.5f, 4) + Vector3.up * rng.Range(.2f, 1.8f); } glance = gazeOn == 2 ? rng.Range(.6f, 2) : rng.Range(.9f, 3.8f);
            }
            var it = lookAt ?? Carry ?? about; Vector3 to = pointFor > 0 ? point : lookFor > 0 && lookAt != null ? lookAt.Pos + Vector3.up * lookAt.Ext.y * .4f : gazeOn == 1 && it != null && !it.Gone && (it.Pos - Pos).magnitude < 6 ? it.Pos + Vector3.up * it.Ext.y * .3f : gazeOn == 0 && home ? PlayerHead : gazeOn == 3 ? new Vector3(p.Ax0 - 1, p.FloorY + 1.4f, p.CorrZ) : gazeOn == 0 ? new Vector3(p.Ax0 - 1, p.FloorY + 1.4f, p.CorrZ) : ambient; if (lookFor <= 0) lookAt = null;
            if (path != null && speed > .3f && lookFor <= 0 && gazeOn != 0) to = Pos + (path.Count > 0 ? Flat(path[path.Count > 1 ? 1 : 0] - Pos).normalized : Vector3.forward) * 2.5f + Vector3.up * 1.35f; Look = to + jitter;
            // Gövde
            float goal; bool walking = speed > .12f && path != null && path.Count > 0; if (walking || path != null && path.Count > 0 && hold <= 0 && stuck < .1f) { goal = Bearing(Flat(path[0] - Pos)); turning = true; turnGoal = goal; }
            else
            {
                if ((bodyT -= dt) <= 0) { bodyT = rng.Range(3, 9); bodyOff = rng.Range(-26, 26); } var v = face != null ? face() : home ? Player : new Vector3(p.Ax0 - 2, p.FloorY, p.CorrZ); var d = Flat(v - Pos); goal = d.magnitude < .15f ? Yaw : Bearing(d) + (face != null ? 0 : bodyOff); float off = Mathf.Abs(Mathf.DeltaAngle(Yaw, goal)); if (off > (face != null ? 12 : 42)) turning = true; if (off < 3) turning = false; if (!turning) goal = Yaw;
            }
            float err = Mathf.DeltaAngle(Yaw, goal), rate = walking ? 300 : Hugging ? 260 : 170; Yaw += Mathf.Clamp(err * Mathf.Min(1, 7 * dt), -rate * dt, rate * dt);
        }
        Vector3 ambient; float tilt;

        /// Duvara yaklaşan eşya: gerilir, bazen uyarır, bazen yalnızca nefesini tutar.
        void Tension()
        {
            bool now = Tight && Carry != null && Home && (Carry.Pos - Pos).magnitude < 5.5f; tightFor = now ? tightFor + dt : Mathf.Max(0, tightFor - dt * 2); if (tightFor < .22f || time < nearNext || Hugging) return; nearNext = time + rng.Range(7, 15) * (who.Nature == Nature.Fussy ? .65f : 1); tightFor = 0; Mind.Worry = 1; lookAt = Carry; lookFor = 1.8f;
            float r = rng.Value; if (r < .55f) Flinch(1.5f); else if (r < .8f) Flash(rng.Int(0, 2), Gesture.Neck, 1.8f); else Flash(1, Gesture.Palm, 1.4f, Carry.Pos); Say(Talk.Near, Mind.Walls + Mind.Scratches == 0 && rng.Chance(.5f));
        }

        readonly List<Block> floor = new List<Block>(); float floorAt;
        void Sense()
        {
            if (!started) { started = true; playerWas = Player; } playerVel = Vector3.Lerp(playerVel, Flat(Player - playerWas) / Mathf.Max(dt, 1e-4f), 1 - Mathf.Exp(-10 * dt)); if (Flat(Player - playerWas).magnitude > 2) playerVel = Vector3.zero; playerWas = Player;
            if ((floorAt -= dt) <= 0) { floorAt = .25f; floor.Clear(); foreach (var t in Things) if (!t.Held && !t.Gone && Mathf.Abs(t.Pos.y - t.Ext.y - p.FloorY) < 1.2f && t.Pos.x > p.Ax0 - .5f) floor.Add(new Block(t.Pos, t.Ext.x, t.Ext.z)); foreach (var g in Goals) { var d = ItemCatalog.Get(g.Item); bool s = Mathf.Abs(Mathf.Sin(g.Yaw * Mathf.Deg2Rad)) > .5f; floor.Add(new Block(g.Pos, (s ? d.Size.z : d.Size.x) / 2, (s ? d.Size.x : d.Size.z) / 2)); } Nav.Set(floor); if (!Nav.Free(Pos) && !glue.HasValue && !Hugging) { var q = Nav.Near(Pos); if (Flat(q - Pos).magnitude > .02f) { Pos = Vector3.Lerp(Pos, q, .5f); } } }
            if (Carry != held) { held = Carry; if (held == null) shown = null; route = null; }
        }

        void Think()
        {
            // Kapıya gelen olunca açar
            var near = Flat(Player - Porch); bool come = Mathf.Abs(Player.y - p.FloorY) < 1.2f && near.magnitude < 5.5f; bool mate = Mate.HasValue && Mathf.Abs(Mate.Value.y - p.FloorY) < 1.2f && Flat(Mate.Value - Porch).magnitude < 4.5f;
            if (pri < Meet && Door < .5f && !come && mate) { Start(Meet, "open", Open()); return; }
            if (!met && (come || Home) && (pri < Meet || !greeted) && pri < Fall) { Start(Meet, "greet", Greet()); return; }
            if (pri < Hurt && met && Home && !Hugging) foreach (var t in Things) if (!t.Gone && !(t.Placed && placed.Contains(t)) && DamageRules.Look(t.Condition) > t.Seen && (t.Pos - Pos).magnitude < 3.8f && Sees(t.Pos) && !(t.Held && time < talking)) { if (pri == Joy) break; Start(Hurt, "scratch", Scratch(t)); return; }
            if (pri < Joy && placed.Count > 0) { var t = placed.Dequeue(); Start(Joy, "admire", Admire(t, last && placed.Count == 0)); return; }
            if (pri < Meet && Carry != null && Home && shown != Carry && Target(Carry) != null) { Start(Show, "lead", Lead(Carry)); return; }
            if (pri == Idle && Home && Carry == null && (idleTalk -= dt) < 0) { idleTalk = rng.Range(28, 60); if (!Say(Talk.Idle, false) && rng.Chance(.5f)) Sigh(); }
        }

        public void Tick(float delta)
        {
            dt = delta; time += dt; Act.Tilt = tilt; Mind.Tick(dt); Sense(); Think(); if (run.Count > 0) Advance(); if (run.Count == 0) Idle_(); Tension(); Move(); Gaze();
            // Eller: önce anlık jest, sonra işin jesti, sonra boş duruş; yürürken kollar serbest
            bool moving = speed > .25f; if (!hands) { if (moving) { Hands(Gesture.Down, Gesture.Down); if (pose != 2) { pose = 2; poseFor = rng.Range(.6f, 1.6f); } hip = 0; } else Pose_(); }
            if ((peek -= dt) > 0 && path == null && run.Count == 0) Act.Bow = 9; else Act.Bow = bow; Act.Knee = knee; Act.Hip = hands && run.Count > 0 ? hip * .6f : hip;
            for (int s = 0; s < 2; s++) { bool f = (flashFor[s] -= dt) > 0 && !Hugging && Holding == Treat.None; Act.Hand[s] = f ? flash[s] : want[s]; Act.Aim[s] = f ? flashAim[s].sqrMagnitude > 0 ? flashAim[s] : Pos + Vector3.up : aim[s]; }
            sigh -= dt; Act.Slouch = sigh > 0 ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(1 - sigh / 1.6f)) : 0; nodT -= dt; Act.Nod = nodT > 0 ? nodAmp * Mathf.Abs(Mathf.Sin(nodT / .42f * Mathf.PI)) : Act.Slouch * 9; shakeT -= dt; Act.Shake = shakeT > 0 ? Mathf.Sin(shakeT * 9) * 13 : 0;
            if (Talking && nodT <= 0) Act.Nod += Mathf.Sin(time * 5.1f) * 1.6f + Mathf.Sin(time * 8.3f) * 1.1f; Act.Line = 1;
        }
    }
}
