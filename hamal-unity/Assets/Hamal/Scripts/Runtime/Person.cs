using System.Collections.Generic;
using Hamal.Core;
using UnityEngine;

namespace Hamal
{
    /// Oyuncu ve çırağın ortak bedeni: yürüme, iki elle kuvvet uygulama, yorulma.
    public class Person : MonoBehaviour
    {
        public CharacterController Cc; public HumanRig Rig; public Job Job; public ItemBody Item;
        public float Yaw, Load, Stamina = 100, StaminaMax = 100, Strength = 430; public Vector3 Vel; public float Slippery; public bool Resting, Pushing; int held = -1; ItemBody heldItem; protected HandHold[] pick = new HandHold[2]; protected int pickPose = -1;
        /// Bu beden kim: usta ya da çırak (oyuncu ikisi arasında geçebilir)
        public bool Usta = true; public string Name { get { return Usta ? L.T("Usta", "Boss") : L.T("Çırak", "Partner"); } }
        protected Vector3 prev, cur; protected float fall, gasp; bool posed; protected readonly Vector3[] grip = new Vector3[2]; protected HandHold[] hold = new HandHold[2]; protected readonly HandHold[] hands = new HandHold[2];
        public Vector3 Feet { get { return Vector3.Lerp(prev, cur, Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime)); } }
        public Vector3 FeetNow { get { return cur; } }
        public float Tired { get { return 1 - Stamina / StaminaMax; } }

        protected void Setup(Job job, Vector3 at, float yaw, string who)
        {
            Job = job; gameObject.layer = Layers.Person; transform.position = at; Yaw = yaw;
            Cc = gameObject.AddComponent<CharacterController>(); Cc.radius = .25f; Cc.height = 1.72f; Cc.center = new Vector3(0, .9f, 0); Cc.skinWidth = .025f; Cc.stepOffset = .28f; Cc.slopeLimit = 50; Cc.minMoveDistance = 0;
            var g = new GameObject("Beden"); g.transform.SetParent(job.transform, false); Rig = g.AddComponent<HumanRig>(); Rig.Build(who); prev = cur = at;
        }

        public void Warp(Vector3 p) { Cc.enabled = false; transform.position = p; Cc.enabled = true; prev = cur = p; Vel = Vector3.zero; }

        protected void Walk(Vector3 want, float dt)
        {
            float accel = Mathf.Lerp(want.sqrMagnitude > .01f ? 6.5f : 10f, 2.2f, Slippery); var flat = new Vector3(Vel.x, 0, Vel.z); flat = Vector3.MoveTowards(flat, want, accel * dt);
            fall = Cc.isGrounded ? -1.5f : Mathf.Max(fall - 9.81f * dt, -20); prev = cur; Cc.Move((flat + Vector3.up * fall) * dt); cur = transform.position; Vel = (cur - prev) / dt; float rise = Vel.y; Vel.y = 0; Slope = Mathf.Lerp(Slope, Cc.isGrounded && Vel.magnitude > .15f ? Mathf.Clamp(rise / Vel.magnitude, -1, 1) : 0, 1 - Mathf.Exp(-5 * dt));
            if (cur.y < -5) Warp(Job.Plan.PlayerSpawn);
        }

        protected float boost = 1; // sırtta taşırken yükü bacaklar kaldırır
        /// Bu karede iki elin eşyaya uyguladığı kuvvet; harcanan gücün oranını Load'a yazar.
        protected void Pull(Vector3 targetPos, Quaternion targetRot, Vector3 targetVel, float part, float dt)
        {
            var b = Item.Body; float max = Might / 2, used = 0; Vector3 sum = Vector3.zero;
            for (int i = 0; i < 2; i++)
            {
                Vector3 p = b.position + b.rotation * grip[i], t = targetPos + targetRot * grip[i];
                var f = CarryMath.Hand(t, p, b.GetPointVelocity(p), targetVel, Item.Def.Mass * part / 2, max); b.AddForceAtPosition(f, p); used += f.magnitude; sum += f;
            }
            Load = Mathf.Lerp(Load, used / (Strength * boost), 1 - Mathf.Exp(-8 * dt)); pullUp = Mathf.Max(0, sum.y); pullSide = new Vector3(sum.x, 0, sum.z).magnitude; twist = Mathf.Abs(Item.transform.up.y) > .7f ? Mathf.DeltaAngle(b.rotation.eulerAngles.y, targetRot.eulerAngles.y) : 0;
        }
        /// Şu an iki kolla verilebilen en büyük kuvvet.
        public float Might { get { return Strength * boost * BackRules.Vigor(Stamina); } }

        // --- Bel yükü: ellerin gerçekten uyguladığı kuvvetten hesaplanır; eşya yere değince kendiliğinden azalır
        public StrainAlarm Alarm = new StrainAlarm(); protected float Slope; float pullUp, pullSide, twist;
        /// Uyarı bu adımda yeni çıktıysa true. top: 1 omuzda ya da sırtta. Pull çağrılmayan adımda yük sıfırdır.
        protected bool Measure(float top, float dt)
        {
            var s = new Strain { Up = pullUp, Across = pullSide, Slope = Slope, Twist = twist, Tired = Tired, Top = top }; pullUp = pullSide = twist = 0;
            if (Item && s.Up > 0)
            {   // Tek taşıyan eşyanın bütün momentini, iki kişiden her biri yalnızca kendi ucunu tutar
                var fwd = Quaternion.Euler(0, Yaw, 0) * Vector3.forward; Vector3 a = Item.Body.rotation * hold[0].Pos, b = Item.Body.rotation * hold[1].Pos, mid = Item.Body.position + (a + b) / 2 - cur; s.Hand = mid.y; s.Reach = Vector3.Dot(Item.Carriers > 1 ? mid : Item.Body.position - cur, fwd);
            }
            bool first = Alarm.Step(s, dt); if (first) Sfx.Play("breath", Feet + Vector3.up * 1.5f, .3f, .75f); return first;
        }

        protected void Tire(float dt) { if (!Item && !Pushing) Load = Mathf.MoveTowards(Load, 0, dt * 2); Stamina = Mathf.Clamp(Stamina + CarryMath.StaminaRate(Item || Pushing ? Load : 0, Vel.magnitude > .3f) * dt, 0, StaminaMax); }

        protected void Take(ItemBody it) { Job.Wake(it); Item = it; it.Carriers++; it.Body.WakeUp(); Physics.IgnoreCollision(Cc, it.Col, true); }
        public virtual void Release()
        {
            if (!Item) return; var it = Item; Item = null; heldItem = null; pickPose = -1; it.Carriers = Mathf.Max(0, it.Carriers - 1); StartCoroutine(Reenable(it));
        }
        /// Eşya yerine kayarken bedenlere çarpmaz.
        public void Pass(ItemBody it) { Physics.IgnoreCollision(Cc, it.Col, true); StartCoroutine(Reenable(it)); }
        /// Bırakılan eşya bedenle iç içeyse çarpışma, aralık açılınca geri gelir.
        System.Collections.IEnumerator Reenable(ItemBody it)
        {
            do yield return new WaitForSeconds(.25f); while (it && Item != it && it.Col.bounds.Intersects(Cc.bounds));
            if (it && Item != it) Physics.IgnoreCollision(Cc, it.Col, false);
        }

        /// İki kişinin bedenini, yerini ve gücünü değiştirir; ikisi de aynı eşyayı tutuyor olabilir.
        protected static void Exchange(Person a, Person b)
        {
            Vector3 p = a.cur, q = b.cur; a.Warp(q); b.Warp(p); Flip(ref a.Rig, ref b.Rig); Flip(ref a.Yaw, ref b.Yaw); Flip(ref a.Strength, ref b.Strength); Flip(ref a.Stamina, ref b.Stamina); Flip(ref a.StaminaMax, ref b.StaminaMax); Flip(ref a.Load, ref b.Load); Flip(ref a.Alarm, ref b.Alarm); Flip(ref a.Slope, ref b.Slope); Flip(ref a.Usta, ref b.Usta); Flip(ref a.gasp, ref b.gasp);
            Flip(ref a.hold, ref b.hold); Flip(ref a.held, ref b.held); Flip(ref a.heldItem, ref b.heldItem); Flip(ref a.pick, ref b.pick); Flip(ref a.pickPose, ref b.pickPose); a.Pushing = b.Pushing = false;
            foreach (var w in new[] { a, b }) if (w.Item) Physics.IgnoreCollision(w.Cc, w.Item.Col, true); // yer değişince çarpışma ayarı sıfırlanır
        }
        static void Flip<T>(ref T a, ref T b) { var t = a; a = b; b = t; }

        /// Elin eşyadaki yeri ve elin boşta olup olmadığı; omuza alırken oyuncu değiştirir.
        protected virtual HandHold Local(int i) { return hold[i]; }
        protected virtual bool Loose(int i) { return false; }
        protected virtual HandHold[] ReachHands() { return null; }

        protected virtual void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0) { if (posed) return; dt = .001f; } posed = true; HandHold[] h = null; Vector3 look = Feet + Quaternion.Euler(0, Yaw, 0) * Vector3.forward * 4 + Vector3.up * 1.5f;
            if (Hauling) { h = HaulHands(); look = Feet + Quaternion.Euler(0, Yaw, 0) * new Vector3(0, 1.3f, 5); }
            else if (Item)
            {   // Altta kalan el, eşya yere inerken dışarı kayar
                for (int i = 0; i < 2; i++) hands[i] = OffFloor(Local(i).Turn(Item.transform.rotation, Item.transform.position)); h = hands; look = Feet + Quaternion.Euler(0, Yaw, 0) * new Vector3(.5f, 1.35f, 3.5f); }
            else h = ReachHands(); for (int i = 0; i < 2; i++) Rig.Body.Free[i] = !Hauling && Loose(i);
            if (Pushing) { var b = Brace(); if (b != null) h = b; }
            // Yük öndeyse beden geriye yaslanır: ağır ve uzak eşyada daha çok. İterken öne yaslanır.
            float lean = 0; if (Pushing) lean = -14; else if (Item && !Hauling) { var d = Item.transform.position - Feet; d.y = 0; float far = Item.Def.HasHub ? Mathf.Max(0, Vector3.Dot(d, Quaternion.Euler(0, Yaw, 0) * Vector3.forward)) : d.magnitude; lean = Balance.Front(Mathf.Min(Item.Def.Mass / Mathf.Max(1, Item.Carriers), Strength / 9.81f), far); } Rig.Body.Counter = lean;
            Rig.Stoop = Resting && !Item; if (Resting && !Item) { h = Rig.Knees(Feet, Yaw); look = Feet + Quaternion.Euler(0, Yaw, 0) * new Vector3(0, .5f, 2.2f); }
            Rig.Pose(Feet, Yaw, Vel, Mathf.Clamp01(Load), Tired, h, look, dt); if (Rig.Strike >= 0 && Cc.isGrounded) Step();
            if (Tired > .72f && (gasp -= Time.deltaTime) < 0) { gasp = Random.Range(1.5f, 2.2f); Sfx.Play("breath", Feet + Vector3.up * 1.5f, .1f + .1f * Tired, Random.Range(.8f, .95f)); }
        }
        protected static HandHold OffFloor(HandHold h) { RaycastHit g; return h.Palm.y > .3f && Physics.Raycast(h.Pos + Vector3.up * .3f, Vector3.down, out g, .6f, 1 << Layers.World) ? GripTable.AboveFloor(h, g.point.y) : h; }
        protected virtual HandHold[] Brace() { return null; }
        protected virtual bool Hauling { get { return false; } }
        protected virtual HandHold[] HaulHands() { return null; }

        /// Ellerin görünen yeri: eşyanın önceden bulunmuş tutma noktaları. rel: eşyanın bu kişiye göre dönüşü. Duruş değişince el yeni yere kayar.
        protected void Seat(Quaternion rel, float dt)
        {
            bool fresh = heldItem != Item; if (fresh || held < 0 || Quaternion.Angle(rel, GripTable.Pose(held)) > 52) held = GripTable.Nearest(rel); heldItem = Item; float k = fresh ? 1 : 1 - Mathf.Exp(-9 * dt);
            for (int i = 0; i < 2; i++) { var g = held == pickPose ? pick[i] : GripTable.Hold(Item.Def, held, i); hold[i] = new HandHold { Pos = Vector3.Lerp(hold[i].Pos, g.Pos, k), Palm = fresh ? g.Palm : Vector3.Slerp(hold[i].Palm, g.Palm, k), Fingers = fresh ? g.Fingers : Vector3.Slerp(hold[i].Fingers, g.Fingers, k), Curl = Mathf.Lerp(hold[i].Curl, g.Curl, k) }; }
        }

        /// Ses, ayağın gerçekten yere bastığı anda çıkar: evde parke, dışarıda taş.
        void Step() { bool wood = HostPath.InFlat(Job.Plan, cur) && cur.z < Job.Plan.BackZ; Sfx.Play(wood ? "stepwood" : "step", Feet, Mathf.Lerp(.05f, .1f, Mathf.Clamp01(Vel.magnitude / 3.2f)) + Load * .025f, Random.Range(.92f, 1.07f) - Load * .08f); }
    }

    /// Eşyanın eldeki hâli: Raise eğilip kaldırıyor, Lower eğilip yavaşça bırakıyor, Rest yere dayayıp soluklanıyor.
    public enum Grip { Carry, Raise, Lower, Rest }

    /// Sırta alma: arkasını döner, çömelir, doğrulur, taşır, çömelip bırakır.
    public enum Haul { No, Turn, Squat, Rise, On, Lower }

    public sealed class Player : Person
    {
        public Grip Mode; public float Back; float modeAt, ache; int steady; bool hollow;
        public Quaternion Hold = Quaternion.identity, HoldGoal = Quaternion.identity; public float LiftY, LookYaw, LookPitch = 8; public Vector3 TargetPos; public Quaternion TargetRot; public bool First; public ItemBody Focus; public int FocusSwitch = -1; public Openable FocusOpen; float shutSaid;
        public float Wrist = 85; /// Taşınan ağırlığın oyuncuya düşen payı ve hedefin hızı: öbür uçtaki de aynı hedefe göre çeker
        public float Part = 1; public Vector3 TargetVel; Vector3 lastTarget; bool fresh; float shortTime; Light headlamp; public Partner Mate;

        public static Player Create(Job job)
        {
            var g = new GameObject("Oyuncu"); g.transform.SetParent(job.transform, false); var p = g.AddComponent<Player>(); var s = job.Save;
            p.Setup(job, job.Plan.PlayerSpawn, 0, "usta"); p.Strength = s.Strength; p.Stamina = p.StaminaMax = s.StaminaMax; p.Wrist = s.Wrist;
            if (s.Level(Up.Headlamp) > 0) { p.headlamp = new GameObject("Kafa lambası").AddComponent<Light>(); p.headlamp.transform.SetParent(job.transform, false); p.headlamp.type = LightType.Spot; p.headlamp.spotAngle = 75; p.headlamp.range = 14; p.headlamp.intensity = 4; p.headlamp.color = new Color(1, .95f, .82f); }
            return p;
        }

        public Vector3 Eye { get { return Feet + Vector3.up * 1.62f; } }
        public Quaternion LookRot { get { return Quaternion.Euler(LookPitch, LookYaw, 0); } }

        void Update()
        {
            if (Time.timeScale == 0) return;
            if (GameInput.Swap) Swap(); Peeks(Time.deltaTime); if (GameInput.Peeking && First) GameInput.Look = Vector2.zero;
            LookYaw += GameInput.Look.x; LookPitch = Mathf.Clamp(LookPitch - GameInput.Look.y, -70, 75);
            if (GameInput.Camera) { First = !First; Rig.FirstPerson(First); }
            FindFocus(); Mark(); Barred();
            if (Shoulder != Haul.No)
            {
                if ((GameInput.Grab || GameInput.Shoulder) && Shoulder == Haul.On) Lay(); if (GameInput.Rest) Job.Say(L.T("Dinlenmek için önce E ile yere bırak.", "Put it down with E before resting."), false); if (GameInput.Partner && Mate) Mate.Voice("Tek kişilik iş bu usta, sırtında rahat.", "That one rides on your back, boss.");
                Lamp(); return;
            }
            if (GameInput.Shoulder)
            {
                var it = Item ? Item : Reach ? Reach : Focus; if (it && GripRules.Shoulder(it.Def)) { ToShoulder(it); return; }
                if (it && !BackCarry.Can(it.Def)) Job.Say(L.T("Bunu omzuna ya da sırtına alamazsın.", "This one goes on neither shoulder nor back."), false);
                else if (it && it.Def.Mass * 9.81f * 1.2f > Strength * BackCarry.Boost) Job.Say(L.T("Bu ağırlığı sırtında taşıyamazsın.", "Too heavy for your back."), true);
                else if (Reach) { Leave(); TakeOnBack(it); return; }
                else if (Item) { Resting = false; Set(Grip.Lower); wantBack = true; } else if (it) { if (Resting) Rise(); TakeOnBack(it); return; }
            }
            if (Reach && (GameInput.Rest || GameInput.Partner)) Leave();
            if (GameInput.Rest) { if (Resting) Rise(); else Sit(); } else if (Resting && Time.time - modeAt > .5f && (GameInput.Move.magnitude > .4f || GameInput.Grab && !Item)) { Rise(); GameInput.Grab = false; }
            if (GameInput.Grab) { if (Item) { Resting = false; if (Mode != Grip.Lower) Set(Grip.Lower); else if (Time.time - modeAt > .45f) Drop(); } else if (Reach) { second = Aim >= 0 ? Marks[Aim].I : seconds[0]; both = true; } else if (FocusOpen) FocusOpen.Toggle(); else if (Focus) StartReach(Focus); else if (FocusSwitch >= 0) Job.PressSwitch(); }
            if (GameInput.Partner) { if (Mate && Item && (up || sho > 0)) Mate.Voice("Omzunda tek başına taşırsın usta.", "You can manage that on your shoulder, boss."); else if (Mate) Mate.Command(Item ? Item : Focus); else Job.Say(L.T("Henüz çırağın yok. Ofisten işe alabilirsin.", "No partner yet. Hire one at the office."), false); }
            if (Item && !up && sho <= 0)
            {
                if (GameInput.Spin != Vector2.zero) { var turned = Quaternion.Euler(-GameInput.Spin.y, GameInput.Spin.x, 0) * HoldGoal; if (GripRules.Allowed(Item.Def, GripTable.Nearest(turned))) HoldGoal = turned; }
                if (GameInput.Step != Vector3.zero) for (int i = 0; i < 4; i++) { HoldGoal = Snap(Quaternion.Euler(GameInput.Step * 90) * Snap(HoldGoal)); if (GripRules.Allowed(Item.Def, GripTable.Nearest(HoldGoal))) break; } // tutulamayan duruş atlanır
                if (GameInput.Level) HoldGoal = Quaternion.identity;
                Hold = Quaternion.RotateTowards(Hold, HoldGoal, 130 * Mathf.Clamp(40 / Item.Def.Mass, .35f, 1) * Time.deltaTime); if (GameInput.Lift != 0 && !Resting) { if (Mode == Grip.Lower) Set(GameInput.Lift > 0 ? Grip.Raise : Grip.Lower); else { Mode = Grip.Carry; LiftY = Mathf.Clamp(LiftY + GameInput.Lift * .55f * Time.deltaTime, -.8f, LiftMath.Top); } }
            }
            Lamp();
        }
        void Lamp()
        {
            if (headlamp) { headlamp.transform.SetPositionAndRotation(Rig.HeadPos + LookRot * new Vector3(0, .15f, .15f), LookRot); headlamp.enabled = Job.Dark; }
        }

        /// En yakın tam 90°'lik duruş.
        static Quaternion Snap(Quaternion q)
        {
            Vector3 f = Axis(q * Vector3.forward), u = q * Vector3.up; u = Axis(Vector3.ProjectOnPlane(u, f)); return Quaternion.LookRotation(f, u);
        }
        static Vector3 Axis(Vector3 v) { float x = Mathf.Abs(v.x), y = Mathf.Abs(v.y), z = Mathf.Abs(v.z); return x > y && x > z ? new Vector3(Mathf.Sign(v.x), 0, 0) : y > z ? new Vector3(0, Mathf.Sign(v.y), 0) : new Vector3(0, 0, Mathf.Sign(v.z)); }

        void FindFocus()
        {
            Focus = null; FocusSwitch = -1; FocusOpen = null; if (Item) return; if (Reach) { Focus = Reach; return; } float best = .35f; Vector3 dir = LookRot * Vector3.forward, eye = Eye;
            foreach (var it in Job.Items)
            {
                if (it.Delivered && !Job.C.Has(Mod.MoveOut) || it.Extra && !it.Open || !it.Col.enabled) continue; var near = it.Col.ClosestPoint(eye + Vector3.down * .5f); if (new Vector3(near.x - Feet.x, 0, near.z - Feet.z).magnitude > 1.15f || Mathf.Abs(near.y - Feet.y - 1) > 1.3f) continue;
                float score = Vector3.Dot(dir, (it.transform.position - eye).normalized); if (score > best) { best = score; Focus = it; }
            }
            for (int i = 0; i < Job.Plan.Switches.Count; i++) if ((Job.Plan.Switches[i] - eye).magnitude < 1.5f && Vector3.Dot(dir, (Job.Plan.Switches[i] - eye).normalized) > .6f) FocusSwitch = i;
            if (FocusSwitch >= 0 && best < .85f) Focus = null;
            // Kapı ve pencere: ekranın ortasındaki seçilir. Önünde tutulacak eşya duruyorsa ya da zaten açıksa eşya önceliklidir.
            var cam = Camera.main; if (!cam) return; float direct; int o = OpenSpot.Pick(Job.OpenSpots, cam.transform.position, cam.transform.forward, cur, out direct); if (o < 0) return; var op = Job.Openables[o]; if (direct < 0 && (Focus || FocusSwitch >= 0)) return;
            RaycastHit h; if (Focus && (op.Open || Focus.Col.Raycast(cam.ScreenPointToRay(new Vector3(cam.pixelWidth / 2f, cam.pixelHeight / 2f)), out h, direct))) return; FocusOpen = op; Focus = null; FocusSwitch = -1;
        }

        /// Elleri doluyken kapalı kapıya geldi: kapı kendiliğinden açılmaz, ne yapacağını söyler.
        void Barred()
        {
            if (!Item || !Job.Gate.Shut || Job.Gate.Open || GameInput.Move.magnitude < .3f || Time.time < shutSaid || !Job.Plan.Gate.Reach(cur)) return; var d = Job.Plan.Gate.C - cur; d.y = 0; var go = Quaternion.Euler(0, LookYaw, 0) * new Vector3(GameInput.Move.x, 0, GameInput.Move.y);
            if (Vector3.Dot(go.normalized, d.normalized) < .6f) return; shutSaid = Time.time + 8; Job.Say(L.T("Kapı kapalı: eşyayı bırak, kapıyı elinle aç.", "The door is shut: put the item down and open it by hand."), false);
        }

        void Grab(ItemBody it)
        {
            if (Stamina < 12) Job.Say(L.T("Çok yorgunsun. G ile dinlenirsen daha hızlı yürürsün.", "You are worn out. Rest with G to move faster."), true);
            it.Delivered = false; if (it.Goal != null) { it.Goal = null; } it.Body.isKinematic = false; Take(it);
            var one = GripTable.Loaded.Spots(it.Def.Id, reachPose, lead); var two = GripTable.Loaded.Spots(it.Def.Id, reachPose, 1 - lead); pick[lead] = one[Mathf.Min(first, one.Length - 1)].H; pick[1 - lead] = two[Mathf.Min(second, two.Length - 1)].H; pickPose = reachPose; Reach = null; both = false;
            Hold = Quaternion.Inverse(Quaternion.Euler(0, Yaw, 0)) * it.transform.rotation; HoldGoal = reachRel; gap = 9; LiftY = Mathf.Clamp(it.transform.position.y - cur.y - LiftMath.Rest(CarryMath.Extents(Hold, it.Def.Size)), LiftMath.Bottom, LiftMath.Top); Set(Grip.Raise); shortTime = 0; Regrip(); fresh = true; Sfx.Play("grab", it.transform.position, .5f, 1);
            if (it.Def.Mass * 9.81f > Strength * .97f) Job.Say(BackCarry.Can(it.Def) ? L.T("Kolların yetmiyor: B ile sırtına al.", "Too heavy for your arms: press B to take it on your back.") : Mate ? L.T("Tek başına ağır: çırağı çağır (F).", "Too heavy alone: call your partner (F).") : L.T("Çok ağır, ancak sürükleyebilirsin.", "Too heavy, you can only drag it."), true);
        }

        void Regrip()
        {
            var ext = CarryMath.Extents(Hold, Item.Def.Size); var inv = Quaternion.Inverse(Hold); grip[0] = inv * CarryMath.GripOffset(ext, -1); grip[1] = inv * CarryMath.GripOffset(ext, 1); Seat(Hold, Time.fixedDeltaTime);
        }

        public override void Release() { if (Mate && Mate.Item == Item) Mate.Release(); base.Release(); Mode = Grip.Carry; Resting = false; wantBack = false; Shoulder = Haul.No; boost = 1; Rig.Body.Haul = 0; up = wantUp = false; sho = 0; }

        void Set(Grip m) { if (Mode == m) return; Mode = m; modeAt = Time.time; steady = 0; hollow = false; if (m != Grip.Lower) wantBack = false; if (m == Grip.Lower || m == Grip.Rest) wantUp = up = false; }
        void Sit() { Resting = true; modeAt = Time.time; if (Item) { Set(Grip.Rest); } }
        void Rise() { Resting = false; if (Item) Set(Grip.Raise); }

        /// Eğilmeden salıvermek: eşya düşer, bel zorlanır.
        void Drop()
        {
            var it = Item; RaycastHit h; float high = Physics.Raycast(it.transform.position, Vector3.down, out h, 4, 1 << Layers.World) ? h.distance - CarryMath.Extents(it.transform.rotation, it.Def.Size).y : 0; Release(); if (high < .12f) return;
            Hurt(BackRules.Drop(it.Def.Mass)); Job.Say(L.T("Eğilmeden bıraktın: belin zorlandı, eşya düştü!", "You let go without bending: your back hurts and the item fell!"), true);
        }
        public void Hurt(float pain) { Back = Mathf.Clamp(Back + pain, 0, 100); }

        void Aches(float dt)
        {
            Measure(Shoulder != Haul.No ? 1 : sho, dt); bool two = Mate && Item && Mate.Item == Item;
            otherBack = Mathf.Clamp(otherBack + (two ? BackRules.Rate(Mate.Alarm.Level, Mate.Load, 1 - Mate.Tired, true, Resting, Mate.Vel.magnitude > .3f) : -3) * dt, 0, 100); float was = Back; Hurt(BackRules.Rate(Alarm.Level, Load, Stamina / StaminaMax, Item, Resting, Vel.magnitude > .3f) * dt); if (Resting || !Item) return;
            if (Back > BackRules.Ache || Stamina < StaminaMax * .15f) Job.Tip(2);
            if (was < BackRules.Ache && Back >= BackRules.Ache) { ache = Time.time + 14; Job.Say(L.T("Belin ağrımaya başladı. G ile dinlen.", "Your back starts to ache. Rest with G."), true); if (Job.Lady) Job.Lady.Ached(); }
            else if (Back > BackRules.Bad && Time.time > ache) { ache = Time.time + 14; Job.Say(L.T("Belin çok ağrıyor! Dinlenmezsen ancak ağır ağır yürürsün.", "Your back is killing you! Without rest you can only shuffle."), true); if (Job.Lady) Job.Lady.Ached(); }
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime; Slippery = Job.C.Has(Mod.Rain) && cur.z < 1.5f && Job.Save.Level(Up.Shoes) == 0 ? 1 : 0;
            var look = Quaternion.Euler(0, LookYaw, 0); Vector3 want = look * new Vector3(GameInput.Move.x, 0, GameInput.Move.y);
            if (Shoulder != Haul.No) { Carried(look, want, dt); Tire(dt); Aches(dt); return; }
            if (Reach) { Reaching(want, dt); if (!Item) { Tire(dt); Aches(dt); return; } }
            if (Item)
            {
                Vector3 lag = TargetPos - Item.Body.position; lag.y = 0; float l = lag.magnitude;
                want *= 1.75f * CarryMath.SpeedFactor(Load) * BackRules.Speed(Back) * BackRules.Spent(Stamina) * (GameInput.Slow ? .5f : 1) * (Mode == Grip.Rest ? 0 : Mode == Grip.Lower ? .2f : Mode == Grip.Raise ? .55f : 1);
                if (l > .12f) { var d = lag / l; float a = Vector3.Dot(want, d); if (a > 0) want -= d * a * Mathf.Clamp01((l - .12f) / .22f); }
                float turn = Mathf.DeltaAngle(Yaw, LookYaw), behind = Mathf.DeltaAngle(Item.Body.rotation.eulerAngles.y, TargetRot.eulerAngles.y);
                float size = CarryMath.Extents(Hold, Item.Def.Size).magnitude, rate = Mathf.Lerp(150, 60, Mathf.Clamp01(size - .5f)); if (Mathf.Sign(turn) == Mathf.Sign(behind) && Mathf.Abs(Item.transform.up.y) > .7f) rate *= 1 - Mathf.Clamp01((Mathf.Abs(behind) - 12) / 20);
                // Fare yalnızca kamerayı çevirir; adam ancak ileri giderken baktığı yöne döner
                if (GameInput.Move.y > .1f && Mode != Grip.Rest) Yaw += Mathf.Clamp(turn, -rate * dt, rate * dt);
            }
            else { want *= Resting ? 0 : GameInput.Run && Stamina > 5 ? 3.6f : 1.95f; if (want.sqrMagnitude > .01f) Yaw = Mathf.MoveTowardsAngle(Yaw, Quaternion.LookRotation(want).eulerAngles.y, 520 * dt); }
            if (Pushing) want = Vector3.ClampMagnitude(want, PushMath.Speed(lean.Def.Mass) + .1f);
            touched = null; Walk(want, dt); Push(want, dt); if (Item) Carry(dt); Tire(dt); Aches(dt);
        }

        // --- Yaslanıp itme: yerdeki eşyaya doğru yürümeyi sürdürünce eller üstüne konur ve eşya kayar.
        ItemBody touched, lean; Vector3 leanAt; float leanTime, leanGap, rub; readonly HandHold[] brace = new HandHold[2];
        void OnControllerColliderHit(ControllerColliderHit h) { if (Item || h.normal.y > .5f) return; var it = h.collider.GetComponent<ItemBody>(); if (it && it.Carriers == 0 && !it.Body.isKinematic) { touched = it; leanAt = h.point; } }
        void Push(Vector3 want, float dt)
        {
            bool go = !Item && !Resting && want.magnitude > .4f; if (go && touched) { if (lean != touched) { lean = touched; leanTime = 0; } leanTime += dt; leanGap = 0; } else leanGap += dt;
            if (!go || !lean || leanGap > .3f || lean.Body.isKinematic) { lean = null; Pushing = false; return; } Pushing = leanTime > .3f; if (!Pushing) return;
            var b = lean.Body; var dir = want.normalized; float mass = lean.Def.Mass, v = Vector3.Dot(Compat.Vel(b), dir), f = PushMath.Force(mass, v, PushMath.Speed(mass) * (GameInput.Slow && !GameInput.Touch ? .6f : 1), Strength); Load = Mathf.Lerp(Load, f / Strength, 1 - Mathf.Exp(-6 * dt));
            // Alçaktan itilir ki devrilmesin; kenardan itilirse döner
            var c = b.worldCenterOfMass; var side = leanAt - c; side.y = 0; var at = c + Vector3.ProjectOnPlane(side, dir) * .35f; at.y = Mathf.Lerp(lean.Col.bounds.min.y, c.y, .55f); b.AddForceAtPosition(dir * f, at);
            if (v > .12f && Time.time > rub) { rub = Time.time + .32f; Sfx.Play("scrape", leanAt, .09f, Random.Range(.6f, .75f)); }
        }
        protected override HandHold[] Brace()
        {
            if (!lean) return null; var q = Quaternion.Euler(0, Yaw, 0); float y = Mathf.Clamp(lean.Col.bounds.max.y - Feet.y - .1f, .3f, 1.18f);
            foreach (float w in new[] { .19f, .06f })
            {
                bool ok = true; for (int s = 0; s < 2 && ok; s++) { RaycastHit h; ok = lean.Col.Raycast(new Ray(Feet + q * new Vector3((s * 2 - 1) * w, y, 0), q * Vector3.forward), out h, 1); if (ok) brace[s] = new HandHold { Pos = h.point, Palm = -h.normal, Fingers = q * new Vector3((1 - s * 2) * .15f, 1, .1f), Curl = .1f }; }
                if (ok) return brace;
            }
            return null;
        }

        // --- Tutma yeri seçimi: E ilk eli koyar, ikinci E öbür eli koyup kaldırır.
        public struct GripMark { public Vector3 At; public GripKind Kind; public int Side, I; public bool Taken; }
        public readonly System.Collections.Generic.List<GripMark> Marks = new System.Collections.Generic.List<GripMark>(); public int Aim = -1; public ItemBody Reach;
        int lead = 1, first, second, reachPose; bool both; Quaternion reachRel; float reachYaw, reachT, away, gap; Vector3 reachFrom; Vector2 reachLook; System.Collections.Generic.List<int> seconds;

        /// Bakılan eşyada elin tutabileceği yerler; ilk el konunca yalnızca öbür elin yetişebildikleri kalır.
        void Mark()
        {
            Marks.Clear(); Aim = -1; if (Item || !Focus || Shoulder != Haul.No) return; var it = Focus; var t = it.transform; int pose = reachPose;
            if (!Reach) { reachRel = Snap(Quaternion.Inverse(Quaternion.Euler(0, LookYaw, 0)) * t.rotation); pose = GripTable.Nearest(reachRel); if (!GripRules.Allowed(it.Def, pose)) return; }
            for (int s = 0; s < 2; s++)
            {
                var l = GripTable.Loaded.Spots(it.Def.Id, pose, s); if (Reach && s == lead) { Marks.Add(new GripMark { At = t.position + t.rotation * l[first].H.Pos, Kind = l[first].Kind, Side = s, I = first, Taken = true }); continue; }
                for (int i = 0; i < l.Length; i++) if (!Reach || seconds.Contains(i)) Marks.Add(new GripMark { At = t.position + t.rotation * l[i].H.Pos, Kind = l[i].Kind, Side = s, I = i });
            }
            // Ekranın ortasına en yakın yer seçilir; ikinci el için başka yere bakılmadıysa en uygun eş önerilir
            bool still = Reach && (new Vector2(LookYaw, LookPitch) - reachLook).magnitude < 2.5f; var cam = Camera.main; float best = 1e9f; int before = lastAim;
            for (int i = 0; i < Marks.Count; i++) { if (Marks[i].Taken) continue; float d; if (still) d = seconds.IndexOf(Marks[i].I); else if (cam) { var v = cam.WorldToViewportPoint(Marks[i].At); d = v.z < 0 ? 1e8f : new Vector2((v.x - .5f) * cam.aspect, v.y - .5f).magnitude; } else d = i; if (Reach && !still && Marks[i].I == before) d -= .025f; /* iki yer arasında titremesin */ if (d < best) { best = d; Aim = i; } } lastAim = Aim < 0 ? -1 : Marks[Aim].I;
        }

        void StartReach(ItemBody it)
        {
            if (Aim < 0) Mark(); if (Aim < 0) { if (it.Def.HasHub) Job.Say(L.T("Yaprak tarafındasın: saksının olduğu yana geç.", "You are on the leafy side. Walk around to the pot."), false); return; } if (Resting) Rise(); var m = Marks[Aim]; lead = m.Side; first = m.I; reachPose = GripTable.Nearest(reachRel); seconds = GripRules.Seconds(it.Def, reachPose, lead, first); second = seconds[0];
            var f = it.transform.rotation * Quaternion.Inverse(reachRel) * Vector3.forward; f.y = 0; reachYaw = f.sqrMagnitude > .01f ? Quaternion.LookRotation(f).eulerAngles.y : LookYaw; Reach = it; reachT = away = 0; both = shown = false; reachFrom = it.transform.position; reachLook = new Vector2(LookYaw, LookPitch); Sfx.Play("grab", m.At, .3f, 1.15f);
        }
        public void Leave() { Reach = null; both = false; wantUp = false; }

        /// Eşyanın önüne geçer, ilk elini koyup ikinciyi bekler. Geri yürüyünce vazgeçer.
        void Reaching(Vector3 want, float dt)
        {
            var it = Reach; reachT += dt; var fwd = Quaternion.Euler(0, reachYaw, 0) * Vector3.forward; away = want.magnitude > .4f && Vector3.Dot(want.normalized, fwd) < -.5f ? away + dt : 0;
            if (!it || it.Carriers > 0 || away > .2f || (it.transform.position - reachFrom).magnitude > .4f || reachT > 25) { Leave(); return; }
            var ext = CarryMath.Extents(GripTable.Pose(reachPose), it.Def.Size); var d = it.transform.position - Quaternion.Euler(0, reachYaw, 0) * new Vector3(GripRules.Aside(it.Def, reachRel), 0, GripRules.Ahead(it.Def, reachPose, it.transform.position.y - cur.y - LiftMath.Rest(ext))) - cur; d.y = 0;
            Yaw = Mathf.MoveTowardsAngle(Yaw, reachYaw, 320 * dt); Walk(Vector3.ClampMagnitude(d * 7, 1.7f), dt); bool there = (d.magnitude < .07f || reachT > .45f && Vel.magnitude < .08f) && Mathf.Abs(Mathf.DeltaAngle(Yaw, reachYaw)) < 4; if (both && reachT > .3f && (there || reachT > 1.3f)) Grab(it);
        }
        protected override HandHold[] ReachHands()
        {
            if (!Reach || (Reach.transform.position - Feet).magnitude > 2.2f || Mathf.Abs(Mathf.DeltaAngle(Yaw, reachYaw)) > 30) return null; var l = GripTable.Loaded.Spots(Reach.Def.Id, reachPose, lead); hands[lead] = l[first].H.Turn(Reach.transform.rotation, Reach.transform.position);
            var way = hands[lead].Pos - Feet; way.y = 0; if (way.magnitude > .85f) return null; hands[lead] = OffFloor(hands[lead]); hands[1 - lead] = hands[lead]; int w = Second; if (w < 0) { shown = false; return hands; }
            // İkinci el, seçilmeden önce de bakılan yere uzanır: nasıl tutacağı görülür
            var t = GripTable.Loaded.Spots(Reach.Def.Id, reachPose, 1 - lead)[w].H; float k = shown ? 1 - Mathf.Exp(-11 * Time.deltaTime) : 1; shown = true; show = new HandHold { Pos = Vector3.Lerp(show.Pos, t.Pos, k), Palm = Vector3.Slerp(show.Palm, t.Palm, k), Fingers = Vector3.Slerp(show.Fingers, t.Fingers, k), Curl = Mathf.Lerp(show.Curl, t.Curl, k) }; hands[1 - lead] = OffFloor(show.Turn(Reach.transform.rotation, Reach.transform.position)); return hands;
        }

        HandHold show; bool shown; int lastAim = -1;
        /// Öbür elin seçilen ya da şu an bakılan yeri (yoksa -1)
        int Second { get { return both ? second : Aim >= 0 && Aim < Marks.Count && Marks[Aim].Side != lead ? Marks[Aim].I : -1; } }
        /// İkinci el seçilirken yandan gösterilecek yer.
        public bool Choosing(out Vector3 at, out float yaw, out int side, out GripKind kind)
        {
            at = Vector3.zero; yaw = reachYaw; side = 1 - lead; kind = GripKind.Under; int w = Second; if (!Reach || Item || w < 0 || reachT < .12f) return false;
            var g = GripTable.Loaded.Spots(Reach.Def.Id, reachPose, side)[w]; at = Reach.transform.position + Reach.transform.rotation * g.H.Pos; kind = g.Kind; return true;
        }

        // --- Omuzda taşıma
        bool up, wantUp; float sho; ShoulderHold rest; public bool OnTop { get { return up || sho > 0; } } public int TopSide { get { return rest.Side; } }
        void ToShoulder(ItemBody it)
        {
            if (!Item) { if (!Reach) StartReach(it); if (!Reach) return; both = true; wantUp = true; return; }
            if (Mate && Mate.Item == Item) { Mate.Voice("İkimiz tutuyoruz usta, omuza tek başına alırsın.", "We are both holding it, boss. The shoulder is a one-man job."); return; }
            if (up) up = false; else if (Mode == Grip.Carry || Mode == Grip.Raise) wantUp = true; else { Resting = false; Set(Grip.Raise); wantUp = true; }
        }
        static float Ease(float a, float b, float t) { return Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - a) / (b - a))); }
        /// Eşya önden yana açılıp başın yanından omuza oturur; inerken aynı yoldan geri gelir.
        void OnShoulder(Quaternion rot, Vector3 from, float dt)
        {
            if (wantUp && Mode == Grip.Carry && !up) { wantUp = false; up = true; HoldGoal = Snap(Hold); rest = GripRules.Pick(Item.Def, lead, hold[lead].Pos, Hold); Sfx.Play("grab", Item.transform.position, .35f, .9f); }
            sho = Mathf.MoveTowards(sho, up ? 1 : 0, dt / (.85f + Item.Def.Mass * .018f)); boost = 1 + .7f * sho; if (sho <= 0) return;
            Vector3 p; Quaternion q; GripRules.Way(rest, from, Hold, Item.Def.Size, sho, out p, out q); p.y += (Rig.Body.ShoulderY - GripRules.UstaShoulder) * sho; TargetPos = cur + rot * p; TargetRot = rot * q;
        }
        protected override HandHold Local(int i)
        {
            if (sho <= 0 || i != rest.Side) return hold[i]; float t = Ease(.25f, .9f, sho); var a = hold[i]; var b = rest.H; return new HandHold { Pos = Vector3.Lerp(a.Pos, b.Pos, t), Palm = Vector3.Slerp(a.Palm, b.Palm, t).normalized, Fingers = Vector3.Slerp(a.Fingers, b.Fingers, t).normalized, Curl = Mathf.Lerp(a.Curl, b.Curl, t) };
        }
        protected override bool Loose(int i) { return Reach && !Item && i != lead && !shown || Item && sho > .5f && i != rest.Side; }

        // --- Birinci şahısta eşyanın yanından bakma: gövde ve baş gerçekten uzanır
        public Vector2 Peek;
        void Peeks(float dt)
        {
            if (First && GameInput.Peeking) { Peek.x = Mathf.Clamp(Peek.x + GameInput.Peek.x / 16, -1, 1); Peek.y = Mathf.Clamp(Peek.y + GameInput.Peek.y / 16, -1, 1); } else Peek = Vector2.MoveTowards(Peek, Vector2.zero, dt * 3.5f);
            if (Peek.x != 0) { RaycastHit h; float s = Mathf.Sign(Peek.x); if (Physics.SphereCast(Feet + Vector3.up * 1.6f, .1f, Quaternion.Euler(0, Yaw, 0) * Vector3.right * s, out h, .34f, 1 << Layers.World)) Peek.x = s * Mathf.Min(Mathf.Abs(Peek.x), h.distance / .34f); }
            var b = Peek; if (Item && sho > 0) b.x = Mathf.Clamp(b.x + (rest.Side == 1 ? -1 : 1) * Balance.Side(Item.Def.Mass) * sho, -1, 1); Rig.Body.Peek = b;
        }

        // --- Usta ile çırak arasında geçiş
        float otherBack; public float HeadBob { get { return Peek.y * .05f; } }
        void Swap()
        {
            if (!Mate) { Job.Say(L.T("Henüz çırağın yok. Ofisten işe alabilirsin.", "No partner yet. Hire one at the office."), false); return; }
            if (Shoulder != Haul.No || OnTop || Resting || Mode == Grip.Lower) { Job.Say(L.T("Önce eşyayı bırak ya da ayağa kalk, sonra geç.", "Put the item down or stand up first, then switch."), false); return; }
            if (Item && Mate.Item != Item) { Job.Say(L.T("Tek başına tutuyorsun: önce F ile öbürünü çağır.", "You hold it alone: call the other one with F first, or put it down."), false); return; }
            if (Item && Mate.Side == 3) { Job.Say(L.T("Burası dar, biraz ilerleyince geçebilirsin.", "Too tight here. Move on a little, then switch."), false); return; }
            if (Mate.Solo) { Job.Say(L.T("Öbürünün eli dolu. Önce F ile çağır.", "The other one has his hands full. Call him with F first."), false); return; }
            Leave(); Quaternion body = Quaternion.Euler(0, Yaw, 0), held = body * Hold, goal = body * HoldGoal; Peek = Vector2.zero; Rig.Body.Peek = Vector2.zero; Exchange(this, Mate); Mate.Swapped(); float b = Back; Back = otherBack; otherBack = b;
            var inv = Quaternion.Inverse(Quaternion.Euler(0, Yaw, 0)); Hold = inv * held; HoldGoal = inv * goal; gap = 9; LookYaw = Yaw; LookPitch = 8; lean = touched = null; fresh = true; Mate.Rig.FirstPerson(false); Rig.FirstPerson(First && !Game.I.Free); Sfx.Ui("click");
            Job.Say(Usta ? L.T("Şimdi ustasın.", "You are the boss now.") : L.T("Şimdi çıraksın. Usta sana yol gösterir.", "You are the partner now. The boss guides you."), false);
        }

        // --- Sırtta taşıma
        public Haul Shoulder; bool wantBack; float haul, squat, haulT, haulFloor, spotYaw; Vector3 spot; Quaternion rel = Quaternion.identity;
        protected override bool Hauling { get { return Shoulder != Haul.No; } }
        protected override HandHold[] HaulHands()
        {
            if (Shoulder == Haul.Turn || !Item || squat < .55f) return null; var ext = CarryMath.Extents(rel, Item.Def.Size); var q = Item.transform.rotation * Quaternion.Inverse(rel); for (int i = 0; i < 2; i++) hands[i] = BackCarry.Hold(haul, ext, i).Turn(q, Item.transform.position); return hands;
        }

        /// Eşyanın oyuncuya bakan yüzüne sırtını dayayacağı yeri bulur; yer yoksa nedenini söyler.
        void TakeOnBack(ItemBody it)
        {
            var q = it.transform.rotation; var to = cur - it.transform.position; to.y = 0; to = to.normalized; Vector3 dir = Vector3.zero; float best = -9, level = 0;
            foreach (var a in new[] { Vector3.right, Vector3.up, Vector3.forward }) { var w = q * a; level = Mathf.Max(level, Mathf.Abs(w.y)); foreach (float s in new[] { -1f, 1f }) if (Mathf.Abs(w.y) < .3f) { var d = new Vector3(w.x * s, 0, w.z * s).normalized; float k = Vector3.Dot(d, to); if (k > best) { best = k; dir = d; } } }
            if (level < .97f || Compat.Vel(it.Body).magnitude > .4f) { Job.Say(L.T("Önce düz bir yere koy.", "Put it on level ground first."), false); return; }
            float yaw = Quaternion.LookRotation(dir).eulerAngles.y; var r = Snap(Quaternion.Inverse(Quaternion.Euler(0, yaw, 0)) * q); var ext = CarryMath.Extents(r, it.Def.Size); float floor = it.transform.position.y - ext.y - cur.y; var at = it.transform.position - dir * BackCarry.Stand(ext, Rig.Body.HipY, floor); at.y = cur.y; RaycastHit h;
            if (floor < -.12f || floor > .8f || !Physics.Raycast(at + Vector3.up, Vector3.down, out h, 1.6f, Layers.Ground) || Mathf.Abs(h.point.y - cur.y) > .15f || (at - cur).magnitude > 2 || System.Array.Exists(Physics.OverlapCapsule(at + Vector3.up * .5f, at + Vector3.up * 1.5f, floor > .15f ? .13f : .19f, 1 << Layers.World | 1 << Layers.Item), c => c != it.Col)) { Job.Say(L.T("Sırtını dönecek yer yok. Başka yanından dene ya da E ile biraz öne çek.", "No room to turn your back. Try another side or move it out with E."), true); return; }
            it.Delivered = false; it.Goal = null; it.Body.isKinematic = false; Take(it); rel = r; spot = at; spotYaw = yaw; haulFloor = floor; haul = squat = haulT = shortTime = 0; Mode = Grip.Raise; Shoulder = Haul.Turn; Hold = HoldGoal = r; TargetPos = it.transform.position; TargetRot = q; fresh = true;
        }

        /// Arkasında düz ve boş yer varsa çömelip bırakır (kamyonet kasası gibi yüksek yere de).
        void Lay()
        {
            var ext = CarryMath.Extents(rel, Item.Def.Size); var rot = Quaternion.Euler(0, Yaw, 0); float floor = 0; bool ok = true; Vector3 at = cur;
            for (int i = 0; i < 2 && ok; i++) { at = cur + rot * new Vector3(0, 0, BackCarry.Stand(ext, Rig.Body.HipY, floor)); RaycastHit h; ok = Physics.Raycast(new Vector3(at.x, cur.y + 1, at.z), Vector3.down, out h, 1.3f, 1 << Layers.World); if (ok) floor = h.point.y - cur.y; }
            ok = ok && floor > -.12f && floor < .8f; if (ok) foreach (var c in Physics.OverlapBox(new Vector3(at.x, cur.y + floor + ext.y + .03f, at.z), ext * .97f, rot, 1 << Layers.World | 1 << Layers.Item)) if (c != Item.Col) ok = false;
            if (!ok) { Job.Say(L.T("Arkanda düz ve boş yer yok. Biraz ilerle ya da dön.", "No flat, free spot behind you. Move or turn a little."), true); return; }
            haulFloor = floor; haulT = 0; Shoulder = Haul.Lower; Mode = Grip.Lower;
        }

        void Carried(Quaternion look, Vector3 want, float dt)
        {
            var it = Item; if (!it) { Shoulder = Haul.No; return; } haulT += dt; var ext = CarryMath.Extents(rel, it.Def.Size); float mass = it.Def.Mass;
            if (Shoulder == Haul.Turn)
            {
                var d = spot - cur; d.y = 0; float off = Mathf.DeltaAngle(Yaw, spotYaw); Yaw = Mathf.MoveTowardsAngle(Yaw, spotYaw, 230 * dt); LookYaw = Mathf.MoveTowardsAngle(LookYaw, LookYaw + Mathf.DeltaAngle(LookYaw, spotYaw), 200 * dt); Walk(Vector3.ClampMagnitude(d * 7, 1.5f), dt);
                if ((d.magnitude < .04f || haulT > 1.3f && d.magnitude < .2f) && Mathf.Abs(off) < 2) { Shoulder = Haul.Squat; Sfx.Play("grab", cur, .3f, .8f); } else if (haulT > 3) { Release(); Job.Say(L.T("Sırtını dayayamadın, tekrar dene.", "Could not get into position. Try again."), true); } return;
            }
            if (Shoulder == Haul.On)
            {
                Vector3 lag = TargetPos - it.Body.position; lag.y = 0; float l = lag.magnitude; want *= 1.75f * CarryMath.SpeedFactor(Load) * BackRules.Speed(Back) * BackRules.Spent(Stamina) * (GameInput.Slow ? .5f : 1); if (l > .1f) { var d = lag / l; float a = Vector3.Dot(want, d); if (a > 0) want -= d * a * Mathf.Clamp01((l - .1f) / .15f); }
                float turn = Mathf.DeltaAngle(Yaw, LookYaw), behind = Mathf.DeltaAngle(it.Body.rotation.eulerAngles.y, TargetRot.eulerAngles.y), rate = 105; if (Mathf.Sign(turn) == Mathf.Sign(behind)) rate *= 1 - Mathf.Clamp01((Mathf.Abs(behind) - 12) / 20); if (GameInput.Move.y > .1f) Yaw += Mathf.Clamp(turn, -rate * dt, rate * dt);
            }
            else want = Vector3.zero;
            Walk(want, dt);
            if (Shoulder == Haul.Squat && (squat += dt / .7f) >= 1) { squat = 1; Shoulder = Haul.Rise; Sfx.Play("grab", it.transform.position, .5f, 1); }
            if (Shoulder == Haul.Rise && (haul += dt / BackCarry.Time(mass, false)) >= 1) { haul = 1; Shoulder = Haul.On; Mode = Grip.Carry; }
            if (Shoulder == Haul.Lower) haul = Mathf.Max(0, haul - dt / BackCarry.Time(mass, true));
            var f = BackCarry.At(haul, ext, mass, Rig.Body.HipY, haulFloor); float s = Mathf.SmoothStep(0, 1, squat); Rig.Body.Haul = 1; Rig.Body.HaulCrouch = f.Crouch * s; Rig.Body.HaulLean = f.Lean * s; if (Shoulder == Haul.Squat) return;
            // Yük sırtın bütün yüzeyine dayanır: iki kuvvet ağırlık merkezinden, eğimi sırt tutar
            var rot = Quaternion.Euler(0, Yaw, 0); Hold = HoldGoal = Quaternion.Euler(f.Tilt, 0, 0) * rel; TargetRot = rot * Hold; TargetPos = cur + rot * f.Item; boost = BackCarry.Boost; for (int i = 0; i < 2; i++) grip[i] = Quaternion.Inverse(rel) * new Vector3((i * 2 - 1) * .22f, 0, 0);
            Pull(TargetPos, TargetRot, Aimed(dt), 1, dt);
            var e = TargetRot * Quaternion.Inverse(it.Body.rotation); if (e.w < 0) e = new Quaternion(-e.x, -e.y, -e.z, -e.w); float a0; Vector3 ax; e.ToAngleAxis(out a0, out ax); if (a0 > .01f && !float.IsInfinity(ax.x)) it.Body.AddTorque(CarryMath.Wrist(ax * a0 * Mathf.Deg2Rad, it.Body.angularVelocity, CarryMath.SafeInertia(it.Def.Size, mass), 450));
            shortTime = (TargetPos - it.Body.position).magnitude > .6f ? shortTime + dt : 0; if (shortTime > .35f) { Job.Say(L.T("Eşya sırtından kaydı!", "It slid off your back!"), true); Release(); return; }
            if (Shoulder == Haul.Lower && haul <= 0 && (Compat.Vel(it.Body).magnitude < .05f || haulT > BackCarry.Time(mass, true) + 1)) { Release(); Sfx.Play("grab", it.transform.position, .35f, .8f); }
        }

        /// Hedefin bu adımdaki hızı. Eşyayı yeni kavrayınca eski hedefle arasındaki fark hız sayılmaz, yoksa eşya sıçrar.
        Vector3 Aimed(float dt) { TargetVel = fresh ? Vector3.zero : Vector3.ClampMagnitude((TargetPos - lastTarget) / dt, 2.5f); fresh = false; lastTarget = TargetPos; return TargetVel; }

        void Carry(float dt)
        {
            Regrip(); var it = Item; var ext = CarryMath.Extents(Hold, it.Def.Size); var rot = Quaternion.Euler(0, Yaw, 0); bool down = Mode == Grip.Lower || Mode == Grip.Rest; float below = Mode == Grip.Carry ? 0 : .7f, fallen = it.Body.position.y - TargetPos.y;
            if (down && sho > 0) { } else if (down) { if (fallen < .06f || TargetPos.y == 0) LiftY = Mathf.MoveTowards(LiftY, LiftMath.Bottom, LiftMath.Pace(it.Def.Mass, it.Def.Fragile, true) * dt); } else if (Mode == Grip.Raise) { LiftY = Mathf.MoveTowards(LiftY, 0, LiftMath.Pace(it.Def.Mass, it.Def.Fragile, false) * dt); if (LiftY == 0) Mode = Grip.Carry; }
            float h = LiftMath.Height(ext, LiftY, below); int pose = GripTable.Nearest(Hold); float want = GripRules.Ahead(it.Def, pose, LiftY) - CarryMath.Extents(GripTable.Pose(pose), it.Def.Size).z; gap = gap > 8 ? want : Mathf.MoveTowards(gap, want, .5f * dt); // eşya gövdeye yaslanır
            var at = new Vector3(GripRules.Aside(it.Def, Hold), h, gap + ext.z); TargetPos = cur + rot * at; TargetRot = rot * Hold; OnShoulder(rot, at, dt);
            Part = 1; if (Mate && Mate.Item == it) { bool ends = Mate.Side == 0; Part = LoadMath.Share(it.Def.Mass * CarryMath.G, Might, Mate.Might, ends ? Mate.FeetNow.y - cur.y : 0, Mathf.Max(.6f, ext.z * 2), Mathf.Min(ext.y * .35f, .3f)); }
            if (Mate && Mate.Item == it && Mate.Side == 0)
            {   // Merdivende iki uç farklı yükseklikte: eşya eğime uyar
                float len = Mathf.Max(.6f, ext.z * 2), dy = Mathf.Clamp(Mate.FeetNow.y - cur.y, -len * .7f, len * .7f), ang = Mathf.Asin(dy / len) * Mathf.Rad2Deg; var tilt = Quaternion.AngleAxis(-ang, rot * Vector3.right);
                TargetRot = tilt * TargetRot; TargetPos.y += dy / 2;
            }
            Pull(TargetPos, TargetRot, Aimed(dt), Part, dt);
            var e = TargetRot * Quaternion.Inverse(it.Body.rotation); if (e.w < 0) e = new Quaternion(-e.x, -e.y, -e.z, -e.w); float a; Vector3 ax; e.ToAngleAxis(out a, out ax);
            if (a > .01f && !float.IsInfinity(ax.x)) it.Body.AddTorque(CarryMath.Wrist(ax * a * Mathf.Deg2Rad, it.Body.angularVelocity, CarryMath.SafeInertia(it.Def.Size, it.Def.Mass), Wrist * (Stamina > 0 ? 1 : .75f)));
            shortTime = (TargetPos - it.Body.position).magnitude > .95f ? shortTime + dt : 0;
            if (shortTime > .35f) { Job.Say(L.T("Eşya elinden kaydı!", "It slipped from your hands!"), true); Release(); }
            else if (down && sho <= 0)
            {   // Altına bir şey değip durunca eller gevşer
                float v = Compat.Vel(it.Body).magnitude; steady = LiftMath.Supported(it.Body.position.y, TargetPos.y, v) ? steady + 1 : 0; if (steady > 12 && Mode == Grip.Lower) { bool more = wantBack; Release(); Sfx.Play("grab", it.transform.position, .35f, .8f); if (more) TakeOnBack(it); return; }
                if (steady == 0 && h <= ext.y + .003f - below && v < .1f && !hollow) { hollow = true; Resting = false; Set(Grip.Raise); Job.Say(L.T("Altı boş, eşya burada durmaz. Düz bir yere geç.", "Nothing underneath. Move to a flat spot."), true); }
            }
        }
    }

    /// Çırak: oyuncuyu izler, çağrılınca eşyanın boş ucuna geçip kendi kuvvetiyle taşır.
    public sealed class Partner : Person
    {
        public Player Boss; public int Side; ItemBody going; float stuck, check, moan; readonly System.Collections.Generic.List<Vector3> crumbs = new System.Collections.Generic.List<Vector3>();

        public static Partner Create(Job job, Player boss)
        {
            var g = new GameObject("Çırak"); g.transform.SetParent(job.transform, false); var p = g.AddComponent<Partner>(); p.Setup(job, job.Plan.PartnerSpawn, 0, "cirak");
            p.Strength = job.Save.PartnerStrength; p.Stamina = p.StaminaMax = 100 + 25 * job.Save.Level(Up.PartnerPower); p.Boss = boss; boss.Mate = p; p.Usta = false; return p;
        }

        /// Sözü şu an bu bedende kim varsa o söyler: çırak "usta" der, usta "oğlum".
        string Words(string tr, string en) { return Name + ": " + (Usta ? L.T(tr.Replace("usta", "oğlum"), en.Replace("boss", "kid")) : L.T(tr, en)); }
        public void Voice(string tr, string en, bool bad = false) { Job.Say(Words(tr, en), bad); }
        /// Oyuncu öbür bedene geçti: kalan kişi eşyayı bulunduğu uçtan tutmayı sürdürür.
        public void Swapped() { Side = Side == 1 ? 2 : Side == 2 ? 1 : Side; going = null; crumbs.Clear(); stuck = check = 0; Idle(); away = true; }

        /// Kapalı apartman kapısı ustayla arasında mı? Kapıyı çırak açmaz: önünde bekler ve seslenir.
        float knock; bool Behind(Vector3 to) { return Job.Gate.Shut && Job.Plan.Indoors(cur) != Job.Plan.Indoors(to); }
        bool AtGate(Vector3 to)
        {
            var g = Job.Plan.Gate.C; if (!Behind(to) || cur.y > 1 || new Vector2(cur.x - g.x, cur.z - g.z).magnitude > 1.6f) return false;
            if (!Job.Gate.Open && Time.time > knock) { knock = Time.time + 15; Voice("Kapı kapalı usta, sen açıver.", "The door's shut, boss. Open it for me, will you?"); } return true;
        }

        // --- Yol tarifi: "az sağa", "az geri"
        float scan, said; Advise last; int lines; bool warned, zone;
        void Direct(float dt)
        {
            var it = Boss.Item; if (!it || Solo || (cur - Boss.FeetNow).magnitude > 8 || Boss.Mode == Grip.Lower || Boss.Mode == Grip.Rest) { warned = false; if (!it) zone = false; return; } said += dt; if ((scan -= dt) > 0) return; scan = .2f;
            if (Job.InZone && !zone) { zone = true; Tell(Words("Tamam usta, burası. Yavaş bırak.", "That's the spot, boss. Put it down gently."), Vector2.zero); return; } if (!Job.InZone) zone = false;
            if (!Job.Gate.Open && Job.Plan.Gate.Reach(Boss.FeetNow)) return; /* kapalı kapı için yön tarif edilmez */ var mv = GameInput.Move; if (mv.magnitude < .3f) return; var view = Quaternion.Euler(0, Boss.LookYaw, 0); bool sideways = Mathf.Abs(mv.x) > Mathf.Abs(mv.y) * 1.2f; var dir = view * new Vector3(mv.x, 0, mv.y).normalized; RaycastHit h;
            float slope = Physics.Raycast(Boss.FeetNow + dir * .8f + Vector3.up * .9f, Vector3.down, out h, 2, Layers.Ground) ? h.point.y - Boss.FeetNow.y : 0; dir = (dir * .8f + Vector3.up * slope).normalized; Vector3 half = it.Def.Size * .48f, pos = it.Body.position; var rot = it.Body.rotation;
            float amount; var a = Guide.Look((s, turn) => { var q = turn ? Quaternion.AngleAxis(90, Vector3.up) * rot : rot; var c = pos + view * s; if ((turn || s != Vector3.zero) && Physics.CheckBox(c, half, q, 1 << Layers.World)) return true; RaycastHit k; return Physics.BoxCast(c, half, dir, out k, q, .65f, 1 << Layers.World) && k.normal.y < .6f; }, sideways, out amount);
            if (a == Advise.None) { if (warned && said > .7f) { warned = false; last = a; said = 0; Tell(Name + ": " + Guide.Say(Advise.Clear, 0, Usta, lines++), Vector2.zero); } return; }
            if (said < (a == last ? 2.2f : .9f)) return; last = a; warned = true; said = 0; Tell(Name + ": " + Guide.Say(a, amount, Usta, lines++), Guide.Arrow(a));
        }
        void Tell(string s, Vector2 arrow) { Job.Guidance = s; Job.GuideArrow = arrow; Job.GuideUntil = Time.time + 2.2f; }

        public void Command(ItemBody it)
        {
            if (Solo) { Called(); return; }
            if (Item) { Release(); Voice("Bıraktım usta!", "Letting go!"); return; }
            bool far = away || job; Idle(); away |= far; stay = Time.time + 25; if (!Boss.Item && far) { Voice("Geliyorum usta!", "Coming, boss!"); return; }
            if (!it) { Voice("Hangi eşya usta? Birini tut.", "Which one, boss? Grab it first."); return; }
            if (!Boss.Item) { Voice("Önce sen tut, ben öbür ucu alırım.", "You take that end first."); return; }
            going = it; stuck = 0; Voice("Geliyorum!", "On my way!");
        }

        public override void Release() { if (Solo) Loosen(); base.Release(); going = null; crumbs.Clear(); }

        // --- Kendi başına iş: usta ağır eşyayla uğraşırken küçükleri yerine taşır
        enum Chore { No, Fetch, Lift, Haul, Lower }
        Chore chore; ItemBody job; Spot goal; Vector3 set; List<Vector3> way; int step, calls, fails; bool away, started, dropping; float stay, look, chock, lift, stand; Quaternion carry = Quaternion.identity; readonly Dictionary<ItemBody, float> skip = new Dictionary<ItemBody, float>();
        /// Elinde tek başına taşıdığı eşya var
        public bool Solo { get { return chore >= Chore.Lift; } }

        void Idle() { if (chore == Chore.Fetch) chore = Chore.No; if (chore == Chore.No) { job = null; goal = null; way = null; calls = 0; dropping = false; } chock = 0; }

        /// Eli doluyken çağrıldı: ilkinde "yerine koyup geliyorum" der, ısrarda olduğu yere bırakıp gelir.
        void Called()
        {
            string tr = Item.Def.Tr.ToLowerInvariant(), en = Item.Def.En.ToLowerInvariant(); calls++; stay = Time.time + 40;
            if (calls == 1) Voice("Elimde " + tr + " var usta. Bırakıp hemen geliyorum!", "I've got the " + en + " in my hands, boss. Let me put it down first, then I'll come!");
            else if (!dropping) { dropping = true; Voice("Tamam usta, buraya bırakıyorum, geldim!", "Okay, okay! Leaving it right here, I'm coming!"); }
        }

        /// Yapacak küçük iş arar: boş yeri olan, yanına varılabilen en yakın küçük eşya.
        void Seek()
        {
            if (Boss.Item && Boss.Mode != Grip.Lower) started = true; if (!started || Time.time < stay || Time.time < look) return; look = Time.time + .8f; bool outM = Job.C.Has(Mod.MoveOut); float best = 1e9f; ItemBody pick = null; Vector3 at = cur, to; Spot s; float until;
            foreach (var it in Job.Items)
            {
                if (it.Extra || it.Delivered || it.Broken || it.Carriers > 0 || Boss.Reach == it || Boss.Focus == it && !Boss.Item || !Helper.Small(it.Def) || skip.TryGetValue(it, out until) && Time.time < until || Compat.Vel(it.Body).sqrMagnitude > .02f) continue;
                float d = (it.transform.position - cur).sqrMagnitude; if (d > best || !Place(it, outM, out s, out to) || !Beside(it, out at)) continue; best = d; pick = it; goal = s; set = to;
            }
            if (!pick || !Beside(pick, out at)) return; job = pick; chore = Chore.Fetch; fails = calls = 0; dropping = false; Plan(at); if (Random.value < .6f) Voice("Ben de küçükleri taşıyayım usta.", "I'll take the small stuff, boss.");
        }

        /// Eşyanın gideceği yer: boş yeşil yer; evden taşımada kasanın en dibindeki boşluk.
        bool Place(ItemBody it, bool outM, out Spot s, out Vector3 to)
        {
            s = null; to = Vector3.zero; if (outM) return Room(it, out to); float best = 1e9f;
            foreach (var g in Job.Goals) if (g.Item == it.Def.Id && Free(it, g)) { float d = (g.Pos - Boss.FeetNow).sqrMagnitude * (Boss.Item && Boss.Item.Def == it.Def ? -1 : 1); if (d < best) { best = d; s = g; } } if (s == null) return false; to = s.Pos; return true;
        }
        bool Free(ItemBody it, Spot g) { return !Job.Items.Exists(o => o != it && o.Goal == g) && !System.Array.Exists(Physics.OverlapBox(g.Pos, it.Def.Size * .44f, Quaternion.Euler(0, g.Yaw, 0), 1 << Layers.Item), c => c != it.Col); }
        bool Room(ItemBody it, out Vector3 to)
        {
            var p = Job.Plan; var h = it.Def.Size / 2; float w = BuildingPlan.TruckHalfW - h.x - .06f; to = Vector3.zero;
            for (float z = p.TruckFront + h.z + .1f; z < p.TruckBack - h.z - .15f; z += .12f) for (int i = 0; i < 3; i++)
            {
                to = new Vector3(p.TruckX + (i - 1) * w, BuildingPlan.TruckFloor + h.y + .02f, z); if (Physics.CheckBox(to + Vector3.up * .02f, h + new Vector3(.04f, 0, .04f), Quaternion.identity, 1 << Layers.Item)) continue;
                if (Clear(new Vector3(to.x, BuildingPlan.TruckFloor, to.z + h.z + .55f), new Vector3(p.TruckX, BuildingPlan.TruckFloor, p.TruckBack))) return true;
            }
            return false;
        }
        static bool Clear(Vector3 a, Vector3 b) { var d = b - a; d.y = 0; return !Physics.CheckCapsule(a + Vector3.up * .32f, a + Vector3.up * 1.5f, .24f, 1 << Layers.Item) && !Physics.CapsuleCast(a + Vector3.up * .32f, a + Vector3.up * 1.5f, .24f, d.normalized, d.magnitude, 1 << Layers.Item); }

        /// Eşyayı almak için durulacak yer: dört yanından boş ve en yakın olanı.
        bool Beside(ItemBody it, out Vector3 at)
        {
            var c = it.transform.position; var b = it.Col.bounds.extents; at = c; float best = 1e9f; bool found = false; var p = Job.Plan;
            for (int i = 0; i < 4; i++)
            {
                var dir = Quaternion.Euler(0, i * 90, 0) * Vector3.forward; var a = c + dir * ((i % 2 == 0 ? b.z : b.x) + .34f); RaycastHit h; if (!Physics.Raycast(new Vector3(a.x, c.y + .5f, a.z), Vector3.down, out h, 2.4f, Layers.Ground)) continue; a.y = h.point.y;
                if (Mathf.Abs(a.y - (c.y - b.y)) > .9f || Physics.CheckCapsule(a + Vector3.up * .6f, a + Vector3.up * 1.5f, .22f, 1 << Layers.World) || Physics.CheckCapsule(a + Vector3.up * .32f, a + Vector3.up * 1.5f, .2f, 1 << Layers.Item) || Physics.Linecast(c, a + Vector3.up * Mathf.Max(.3f, c.y - a.y), 1 << Layers.World)) continue;
                if (p.InTruck(c) && a.z < p.TruckBack && !Clear(a, new Vector3(p.TruckX, a.y, p.TruckBack + .1f))) continue; float d = (a - cur).sqrMagnitude; if (d < best) { best = d; at = a; found = true; }
            }
            return found;
        }

        void Plan(Vector3 to) { way = Job.Ways.Path(cur, to); step = 0; chock = 0; }
        /// Yolu izler; sona varınca true. Uzun süre takılırsa bir sonraki noktaya geçer, oyunu kilitlemez.
        bool Go(float speed, float dt)
        {
            if (way == null || step >= way.Count) { Walk(Vector3.zero, dt); return true; } if (AtGate(way[step]) || step + 1 < way.Count && AtGate(way[step + 1])) { chock = 0; Walk(Vector3.zero, dt); return false; } var d = way[step] - cur; float high = Mathf.Abs(d.y); d.y = 0; float m = d.magnitude; bool end = step == way.Count - 1;
            if (m < (end ? .06f : .22f) && high < 1) { step++; chock = 0; Walk(end ? Vector3.zero : d.normalized * speed, dt); return end; }
            var want = d.normalized * Mathf.Min(speed, end ? m * 6 + .1f : speed); Face(want, dt); Walk(want, dt); chock = Vel.magnitude < .12f || high > 1.6f && m < .3f ? chock + dt : Mathf.Max(0, chock - dt);
            if (chock > 2.2f) { fails++; chock = 0; Warp(way[step] + Vector3.up * .05f); } return false;
        }

        void Quit(ItemBody it, float wait) { if (it) skip[it] = Time.time + wait; chore = Chore.No; Idle(); away = true; }

        void Work(float dt)
        {
            if (chore == Chore.Fetch)
            {
                if (!job || job.Carriers > 0 || job.Delivered || Boss.Reach == job || fails > 3) { Quit(job, fails > 3 ? 40 : 4); Walk(Vector3.zero, dt); return; }
                if (!Go(2.4f, dt)) return; var d = job.transform.position - cur; d.y = 0; Yaw = Mathf.MoveTowardsAngle(Yaw, Quaternion.LookRotation(d).eulerAngles.y, 360 * dt); if (d.magnitude > 1.4f) { Quit(job, 6); return; } if (Mathf.Abs(Mathf.DeltaAngle(Yaw, Quaternion.LookRotation(d).eulerAngles.y)) < 5) Grasp(); return;
            }
            var it = Item; if (!it) { chore = Chore.No; Idle(); return; } Load = Mathf.MoveTowards(Load, .24f, dt); float pace = LiftMath.Pace(it.Def.Mass, it.Def.Fragile, chore == Chore.Lower);
            if (chore == Chore.Lift) { Walk(Vector3.zero, dt); lift = Mathf.MoveTowards(lift, 0, pace * dt); stand = Mathf.MoveTowards(stand, 1, dt * 1.6f); if (lift == 0 && stand == 1) { chore = Chore.Haul; Route(); } }
            else if (chore == Chore.Haul)
            {
                if (dropping && !Job.Ways.Steep(cur) && Flat(it)) { goal = null; chore = Chore.Lower; Walk(Vector3.zero, dt); }
                else if (Go(1.5f, dt))
                {
                    var f = set - cur; f.y = 0; float y = Quaternion.LookRotation(f).eulerAngles.y; Yaw = Mathf.MoveTowardsAngle(Yaw, y, 240 * dt); if (Mathf.Abs(Mathf.DeltaAngle(Yaw, y)) < 3)
                    {   // Yer bu arada dolduysa başka yer arar, yoksa buraya bırakır
                        Spot s; Vector3 to; bool outM = Job.C.Has(Mod.MoveOut); if ((outM || goal != null && !Free(it, goal)) && fails < 3 && Place(it, outM, out s, out to) && (to - set).magnitude > .5f) { goal = s; set = to; fails++; Route(); } else chore = Chore.Lower;
                    }
                }
            }
            else
            {
                Walk(Vector3.zero, dt); lift = Mathf.MoveTowards(lift, LiftMath.Bottom, pace * dt); float bottom = it.Body.position.y - CarryMath.Extents(it.Body.rotation, it.Def.Size).y; RaycastHit h; float floor = Physics.Raycast(it.Body.position, Vector3.down, out h, 3, 1 << Layers.World) ? h.point.y : cur.y;
                if (bottom < floor + .012f || lift <= LiftMath.Bottom) { bool come = calls > 0, left = dropping; Sfx.Play("grab", it.transform.position, .35f, .8f); base.Release(); Loosen(); Quit(it, left ? 20 : 6); if (come) { stay = Time.time + 25; if (Boss.Item && Boss.Shoulder == Haul.No && !Boss.OnTop) going = Boss.Item; stuck = 0; if (!left) Voice("Bıraktım, geliyorum usta!", "Done! On my way, boss!"); } return; }
            }
            Hold(it, dt);
        }

        /// Eşyayı kavrar. Tek başına taşırken eşya ellerine bağlıdır; duvara, kapıya takılmaz.
        void Grasp()
        {
            var it = job; it.Goal = null; carry = Quaternion.identity; float best = 1e9f; var rel = Quaternion.Inverse(Quaternion.Euler(0, Yaw, 0)) * it.transform.rotation;
            for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, i * 90, 0); if (!GripRules.Allowed(it.Def, GripTable.Nearest(q))) continue; float a = Quaternion.Angle(q, rel); if (a < best) { best = a; carry = q; } }
            Take(it); Compat.Halt(it.Body); it.Body.isKinematic = true; it.Col.enabled = false; from = it.transform.position; turn = it.transform.rotation; stand = 0; lift = Mathf.Clamp(from.y - cur.y - LiftMath.Rest(CarryMath.Extents(carry, it.Def.Size)), LiftMath.Bottom, 0); chore = Chore.Lift; Sfx.Play("grab", from, .5f, .95f);
        }
        Vector3 from; Quaternion turn;
        void Hold(ItemBody it, float dt)
        {
            var ext = CarryMath.Extents(carry, it.Def.Size); int pose = GripTable.Nearest(carry); var rot = Quaternion.Euler(0, Yaw, 0); float ahead = GripRules.Ahead(it.Def, pose, lift); var to = cur + rot * new Vector3(GripRules.Aside(it.Def, carry), LiftMath.Height(ext, lift, .1f), ahead); var q = rot * carry;
            if (stand < 1) { float k = Mathf.SmoothStep(0, 1, stand); to = new Vector3(Mathf.Lerp(from.x, to.x, k), to.y, Mathf.Lerp(from.z, to.z, k)); q = Quaternion.Slerp(turn, q, k); }
            it.Body.MovePosition(to); it.Body.MoveRotation(q); Seat(carry, dt);
        }
        void Loosen() { var it = job; chore = Chore.No; if (!it) return; it.Col.enabled = true; Physics.IgnoreCollision(Cc, it.Col, true); it.Body.isKinematic = false; Compat.Halt(it.Body); it.Body.WakeUp(); }

        /// Bırakma yerinin önü: yeşil yere odanın içinden, kasaya arkadan yaklaşır.
        void Route()
        {
            var p = Job.Plan; float far = GripRules.Ahead(Item.Def, GripTable.Nearest(carry), 0); Vector3 back = goal == null || set.z < p.CorrZ ? Vector3.forward : Vector3.back; var at = set + back * far; at.y = goal == null ? BuildingPlan.TruckFloor : p.FloorY; Plan(at);
        }
        /// Önündeki zemin düz ve boş mu: ısrar edilince eşya buraya bırakılır.
        bool Flat(ItemBody it)
        {
            var c = it.Body.position; var ext = CarryMath.Extents(it.Body.rotation, it.Def.Size); RaycastHit h; for (int i = 0; i < 4; i++) { var o = Quaternion.Euler(0, Yaw, 0) * new Vector3((i % 2 * 2 - 1) * ext.x * .8f, 0, (i / 2 * 2 - 1) * ext.z * .8f); if (!Physics.Raycast(new Vector3(c.x + o.x, cur.y + .5f, c.z + o.z), Vector3.down, out h, 1, 1 << Layers.World) || Mathf.Abs(h.point.y - cur.y) > .06f) return false; }
            return !Physics.CheckBox(new Vector3(c.x, cur.y + ext.y + .04f, c.z), ext * .96f, Quaternion.Euler(0, Yaw, 0), 1 << Layers.World | 1 << Layers.Item);
        }

        /// Uzaktan ustanın yanına döner.
        float replan; void Return(float dt) { if (way == null || (replan -= dt) < 0) { float keep = chock; Plan(Boss.FeetNow); chock = keep; replan = 1; } Go(3.2f, dt); if (step >= way.Count - 1 && chock > 1.5f || (Boss.FeetNow - cur).magnitude < 2.4f && Mathf.Abs(Boss.FeetNow.y - cur.y) < 1) { away = false; way = null; crumbs.Clear(); stuck = chock = 0; } }
        /// Kendi işinde ustanın taşıdığı eşyaya takılmaz, onu itmez.
        ItemBody ghost; void Yield() { if (ghost && ghost != Boss.Item) { if (ghost != Item) Pass(ghost); ghost = null; } if (!ghost && Boss.Item && (away || chore != Chore.No)) { ghost = Boss.Item; Physics.IgnoreCollision(Cc, ghost.Col, true); } }

        // --- Duvara sıkışma
        float pinned, grumble; int angry;
        void Pinned(Vector3 d, float dt)
        {
            RaycastHit h; bool wall = d.magnitude > .28f && Vel.magnitude < .16f && Physics.SphereCast(cur + Vector3.up * 1.1f, .16f, d.normalized, out h, .32f, 1 << Layers.World) && h.normal.y < .5f; pinned = wall ? pinned + dt : 0;
            if (pinned > .35f && Time.time > grumble) { grumble = Time.time + 5; Job.Say(Name + ": " + Helper.Squeezed(angry++, Usta), true); Sfx.Play("breath", Feet + Vector3.up * 1.5f, .3f, 1.15f); }
        }

        /// 0: karşı uç, 1/2: yanlar, 3: oyuncunun yanı. Duvarın içinde kalan yer elenir.
        bool Stand(ItemBody it, int side, out Vector3 at)
        {
            var ext = CarryMath.Extents(Boss.Hold, it.Def.Size); var r = Quaternion.Euler(0, Boss.Yaw, 0); int pose = GripTable.Nearest(Quaternion.Inverse(Facing(side)) * Boss.Hold); var pe = CarryMath.Extents(GripTable.Pose(pose), it.Def.Size); float far = GripRules.Ahead(it.Def, pose, Boss.LiftY) - pe.z + (side == 1 || side == 2 ? ext.x : ext.z); Vector3 o = side == 0 ? new Vector3(0, 0, far) : side < 3 ? new Vector3((side == 1 ? 1 : -1) * far, 0, 0) : new Vector3(.55f, 0, -far);
            if (it.Def.HasHub) o -= Facing(side) * new Vector3(GripRules.Aside(it.Def, Quaternion.Inverse(Facing(side)) * Boss.Hold), 0, 0); at = Boss.TargetPos + r * o; RaycastHit h; float top = Mathf.Max(Boss.FeetNow.y, cur.y) + 1.1f; if (!Physics.Raycast(new Vector3(at.x, top, at.z), Vector3.down, out h, 3f, Layers.Ground)) { at.y = Boss.FeetNow.y; return false; }
            at.y = h.point.y; return GripRules.Allowed(it.Def, pose) && !Physics.CheckCapsule(at + Vector3.up * .6f, at + Vector3.up * 1.5f, .2f, 1 << Layers.World);
        }

        static Quaternion Facing(int side) { return Quaternion.Euler(0, side == 0 ? 180 : side == 1 ? -90 : side == 2 ? 90 : 0, 0); }
        void Grips()
        {
            var ext = CarryMath.Extents(Boss.Hold, Item.Def.Size); var inv = Quaternion.Inverse(Boss.Hold); var e = Side == 1 || Side == 2 ? new Vector3(ext.z, ext.y, ext.x) : ext;
            for (int i = 0; i < 2; i++) { var q = inv * Quaternion.Euler(0, Side == 0 ? 180 : Side == 1 ? -90 : Side == 2 ? 90 : 0, 0); grip[i] = q * CarryMath.GripOffset(e, i * 2 - 1); }
            Seat(Quaternion.Inverse(Quaternion.Euler(0, Side == 0 ? 180 : Side == 1 ? -90 : Side == 2 ? 90 : 0, 0)) * Boss.Hold, Time.fixedDeltaTime);
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime; Vector3 want = Vector3.zero;
            if (crumbs.Count == 0 || (crumbs[crumbs.Count - 1] - Boss.FeetNow).magnitude > .45f) { crumbs.Add(Boss.FeetNow); if (crumbs.Count > 200) crumbs.RemoveAt(0); }
            if ((going || Item && !Solo) && !Boss.Item) { Release(); }
            Yield(); Direct(dt); if (chore == Chore.No && !going && !Item) Seek();
            if (chore != Chore.No) Work(dt);
            else if (Item)
            {
                Vector3 at; bool ok = Stand(Item, Side, out at); var d = at - cur; d.y = 0; want = Vector3.ClampMagnitude(d * 7, 2.6f); Yaw = Mathf.MoveTowardsAngle(Yaw, Boss.Yaw + (Side == 0 ? 180 : Side == 1 ? -90 : Side == 2 ? 90 : 0), 260 * dt);
                Walk(want, dt); Grips(); Pull(Boss.TargetPos, Boss.TargetRot, Boss.TargetVel, 1 - Boss.Part, dt); Pinned(d, dt);
                check += dt; if (check > 1) { check = 0; Vector3 a0; if (Side != 0 && Stand(Item, 0, out a0)) { Side = 0; } else if (!ok && (Side == 0 && d.magnitude > .9f || Item.Def.HasHub)) Pick(Item); }
                stuck = d.magnitude > 1.3f ? stuck + dt : 0; if (stuck > 1.2f) { Voice("Sıkıştım, bırakıyorum!", "I'm stuck, letting go!", true); Release(); } else if (Stamina <= 0 && Time.time > moan) { moan = Time.time + 12; Voice("Kollarım koptu usta, bir dinlensek!", "My arms! Can we take a break?", true); }
            }
            else if (away) Return(dt);
            else if (going)
            {
                Vector3 at = Pick(going); Physics.IgnoreCollision(Cc, going.Col, true); var d = at - cur; float dist = new Vector2(d.x, d.z).magnitude; stuck += dt;
                Vector3 to = (cur - Boss.FeetNow).magnitude > 3.2f && crumbs.Count > 1 ? Follow() : d; to.y = 0; want = to.normalized * Mathf.Min(3.4f, to.magnitude * 6); Face(want, dt); if (Behind(Boss.FeetNow)) { stuck = 0; if (AtGate(Boss.FeetNow)) want = Vector3.zero; }
                // Dar yerde yolu bulamazsa yanına ışınlanır; oyunu kilitlemez
                if (stuck > 5) { Warp(at + Vector3.up * .05f); dist = 0; }
                if (dist < .3f && Mathf.Abs(d.y) < .6f || stuck > 5) { var it = going; going = null; stuck = check = 0; Take(it); Grips(); Sfx.Play("grab", cur, .5f, .9f); Voice("Tuttum, yürü usta!", "Got it, let's go!"); }
                Walk(want, dt);
            }
            else
            {
                float gap = (Boss.FeetNow - cur).magnitude; if (gap > 2.3f) { var f = Follow(); f.y = 0; want = f.normalized * (gap > 4 ? 3.6f : 1.95f); Face(want, dt); bool shut = Behind(Boss.FeetNow); if (shut && AtGate(Boss.FeetNow)) want = Vector3.zero; stuck = !shut && Vel.magnitude < .2f ? stuck + dt : 0; if (!shut && (stuck > 3 || gap > 14)) { Warp(crumbs[Mathf.Max(0, crumbs.Count - 4)] + Vector3.up * .05f); stuck = 0; } } else stuck = 0;
                Walk(want, dt);
            }
            Tire(dt); if (Measure(0, dt) && Time.time > sore) { sore = Time.time + 14; Voice("Ah belim! Bu bana ağır geliyor usta.", "Ow, my back! This is a lot for me, boss.", true); }
        }
        float sore;

        Vector3 Pick(ItemBody it) { Vector3 at = cur; for (Side = 0; Side < 3; Side++) if (Stand(it, Side, out at)) return at; Side = 3; Stand(it, 3, out at); return at; }
        void Face(Vector3 d, float dt) { if (d.sqrMagnitude > .01f) Yaw = Mathf.MoveTowardsAngle(Yaw, Quaternion.LookRotation(d).eulerAngles.y, 480 * dt); }
        /// Oyuncunun ayak izlerini takip eder; merdiven ve kapılarda ayrıca yol bulma gerekmez.
        Vector3 Follow() { int near = 0; float best = 1e9f; for (int i = 0; i < crumbs.Count; i++) { float m = (crumbs[i] - cur).sqrMagnitude; if (m <= best) { best = m; near = i; } } if (near > 0) crumbs.RemoveRange(0, near); return (crumbs.Count > 1 && best < .5f ? crumbs[1] : crumbs[0]) - cur; }
    }
}
