using Hamal.Core;
using UnityEngine;

namespace Hamal
{
    /// Oyuncu ve çırağın ortak bedeni: yürüme, iki elle kuvvet uygulama, yorulma.
    public class Person : MonoBehaviour
    {
        public CharacterController Cc; public HumanRig Rig; public Job Job; public ItemBody Item;
        public float Yaw, Load, Stamina = 100, StaminaMax = 100, Strength = 430; public Vector3 Vel; public float Slippery; public bool Resting, Pushing; int held = -1; ItemBody heldItem;
        protected Vector3 prev, cur; protected float fall, gasp; bool posed; protected readonly Vector3[] grip = new Vector3[2]; protected readonly HandHold[] hold = new HandHold[2], hands = new HandHold[2];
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
            fall = Cc.isGrounded ? -1.5f : Mathf.Max(fall - 9.81f * dt, -20); prev = cur; Cc.Move((flat + Vector3.up * fall) * dt); cur = transform.position; Vel = (cur - prev) / dt; Vel.y = 0;
            if (cur.y < -5) Warp(Job.Plan.PlayerSpawn);
        }

        protected float boost = 1; // sırtta taşırken yükü bacaklar kaldırır
        /// Bu karede iki elin eşyaya uyguladığı kuvvet; harcanan gücün oranını Load'a yazar.
        protected void Pull(Vector3 targetPos, Quaternion targetRot, Vector3 targetVel, float dt)
        {
            var b = Item.Body; float max = Strength * boost / 2 * BackRules.Vigor(Stamina), used = 0;
            for (int i = 0; i < 2; i++)
            {
                Vector3 p = b.position + b.rotation * grip[i], t = targetPos + targetRot * grip[i];
                var f = CarryMath.Hand(t, p, b.GetPointVelocity(p), targetVel, Item.Def.Mass / (2 * Mathf.Max(1, Item.Carriers)), max); b.AddForceAtPosition(f, p); used += f.magnitude;
            }
            Load = Mathf.Lerp(Load, used / (Strength * boost), 1 - Mathf.Exp(-8 * dt));
        }

        protected void Tire(float dt) { if (!Item && !Pushing) Load = Mathf.MoveTowards(Load, 0, dt * 2); Stamina = Mathf.Clamp(Stamina + CarryMath.StaminaRate(Item || Pushing ? Load : 0, Vel.magnitude > .3f) * dt, 0, StaminaMax); }

        protected void Take(ItemBody it) { Item = it; it.Carriers++; it.Body.WakeUp(); Physics.IgnoreCollision(Cc, it.Col, true); }
        public virtual void Release()
        {
            if (!Item) return; var it = Item; Item = null; heldItem = null; it.Carriers = Mathf.Max(0, it.Carriers - 1); StartCoroutine(Reenable(it));
        }
        /// Eşya yerine kayarken bedenlere çarpmaz.
        public void Pass(ItemBody it) { Physics.IgnoreCollision(Cc, it.Col, true); StartCoroutine(Reenable(it)); }
        /// Bırakılan eşya bedenle iç içeyse çarpışma, aralık açılınca geri gelir.
        System.Collections.IEnumerator Reenable(ItemBody it)
        {
            do yield return new WaitForSeconds(.25f); while (it && Item != it && it.Col.bounds.Intersects(Cc.bounds));
            if (it && Item != it) Physics.IgnoreCollision(Cc, it.Col, false);
        }

        protected virtual void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0) { if (posed) return; dt = .001f; } posed = true; HandHold[] h = null; Vector3 look = Feet + Quaternion.Euler(0, Yaw, 0) * Vector3.forward * 4 + Vector3.up * 1.5f;
            if (Hauling) { h = HaulHands(); look = Feet + Quaternion.Euler(0, Yaw, 0) * new Vector3(0, 1.3f, 5); }
            else if (Item)
            {   // Altta kalan el, eşya yere inerken dışarı kayar
                for (int i = 0; i < 2; i++) { hands[i] = hold[i].Turn(Item.transform.rotation, Item.transform.position); RaycastHit g; if (hands[i].Palm.y > .3f && Physics.Raycast(hands[i].Pos + Vector3.up * .3f, Vector3.down, out g, .6f, 1 << Layers.World)) hands[i] = GripTable.AboveFloor(hands[i], g.point.y); } h = hands; look = Feet + Quaternion.Euler(0, Yaw, 0) * new Vector3(.5f, 1.35f, 3.5f); }
            if (Pushing) { var b = Brace(); if (b != null) h = b; }
            // Yük öndeyse beden geriye yaslanır: ağır ve uzak eşyada daha çok. İterken öne yaslanır.
            float lean = 0; if (Pushing) lean = -14; else if (Item && !Hauling) { var d = Item.transform.position - Feet; d.y = 0; lean = Balance.Front(Mathf.Min(Item.Def.Mass / Mathf.Max(1, Item.Carriers), Strength / 9.81f), d.magnitude); } Rig.Body.Counter = lean;
            Rig.Stoop = Resting && !Item; if (Resting && !Item) { h = Rig.Knees(Feet, Yaw); look = Feet + Quaternion.Euler(0, Yaw, 0) * new Vector3(0, .5f, 2.2f); }
            Rig.Pose(Feet, Yaw, Vel, Mathf.Clamp01(Load), Tired, h, look, dt); if (Rig.Strike >= 0 && Cc.isGrounded) Step();
            if (Tired > .72f && (gasp -= Time.deltaTime) < 0) { gasp = Random.Range(1.5f, 2.2f); Sfx.Play("breath", Feet + Vector3.up * 1.5f, .1f + .1f * Tired, Random.Range(.8f, .95f)); }
        }
        protected virtual HandHold[] Brace() { return null; }
        protected virtual bool Hauling { get { return false; } }
        protected virtual HandHold[] HaulHands() { return null; }

        /// Ellerin görünen yeri: eşyanın önceden bulunmuş tutma noktaları. rel: eşyanın bu kişiye göre dönüşü. Duruş değişince el yeni yere kayar.
        protected void Seat(Quaternion rel, float dt)
        {
            bool fresh = heldItem != Item; if (fresh || held < 0 || Quaternion.Angle(rel, GripTable.Pose(held)) > 52) held = GripTable.Nearest(rel); heldItem = Item; float k = fresh ? 1 : 1 - Mathf.Exp(-9 * dt);
            for (int i = 0; i < 2; i++) { var g = GripTable.Hold(Item.Def, held, i); hold[i] = new HandHold { Pos = Vector3.Lerp(hold[i].Pos, g.Pos, k), Palm = fresh ? g.Palm : Vector3.Slerp(hold[i].Palm, g.Palm, k), Fingers = fresh ? g.Fingers : Vector3.Slerp(hold[i].Fingers, g.Fingers, k), Curl = Mathf.Lerp(hold[i].Curl, g.Curl, k) }; }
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
        public Quaternion Hold = Quaternion.identity, HoldGoal = Quaternion.identity; public float LiftY, LookYaw, LookPitch = 8; public Vector3 TargetPos; public Quaternion TargetRot; public bool First; public ItemBody Focus; public int FocusSwitch = -1;
        public float Wrist = 85; Vector3 lastTarget; float shortTime; Light headlamp; public Partner Mate;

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
            LookYaw += GameInput.Look.x; LookPitch = Mathf.Clamp(LookPitch - GameInput.Look.y, -70, 75);
            if (GameInput.Camera) { First = !First; Rig.FirstPerson(First); }
            FindFocus();
            if (Shoulder != Haul.No)
            {
                if ((GameInput.Grab || GameInput.Shoulder) && Shoulder == Haul.On) Lay(); if (GameInput.Rest) Job.Say(L.T("Dinlenmek için önce E ile yere bırak.", "Put it down with E before resting."), false); if (GameInput.Partner && Mate) Job.Say(L.T("Çırak: Tek kişilik iş bu usta, sırtında rahat.", "Partner: That one rides on your back, boss."), false);
                Lamp(); return;
            }
            if (GameInput.Shoulder)
            {
                var it = Item ? Item : Focus; if (it && !BackCarry.Can(it.Def)) Job.Say(L.T("Sırtına yalnızca çamaşır makinesini alabilirsin.", "Only the washing machine goes on your back."), false);
                else if (Item) { Resting = false; Set(Grip.Lower); wantBack = true; } else if (it) { if (Resting) Rise(); TakeOnBack(it); return; }
            }
            if (GameInput.Rest) { if (Resting) Rise(); else Sit(); } else if (Resting && Time.time - modeAt > .5f && (GameInput.Move.magnitude > .4f || GameInput.Grab && !Item)) { Rise(); GameInput.Grab = false; }
            if (GameInput.Grab) { if (Item) { Resting = false; if (Mode != Grip.Lower) Set(Grip.Lower); else if (Time.time - modeAt > .45f) Drop(); } else if (Focus) Grab(Focus); else if (FocusSwitch >= 0) Job.PressSwitch(); }
            if (GameInput.Partner) { if (Mate) Mate.Command(Item ? Item : Focus); else Job.Say(L.T("Henüz çırağın yok. Ofisten işe alabilirsin.", "No partner yet. Hire one at the office."), false); }
            if (Item)
            {
                if (GameInput.Spin != Vector2.zero) HoldGoal = Quaternion.Euler(-GameInput.Spin.y, GameInput.Spin.x, 0) * HoldGoal;
                if (GameInput.Step != Vector3.zero) HoldGoal = Snap(Quaternion.Euler(GameInput.Step * 90) * Snap(HoldGoal));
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
            Focus = null; FocusSwitch = -1; if (Item) return; float best = .35f; Vector3 dir = LookRot * Vector3.forward, eye = Eye;
            foreach (var it in Job.Items)
            {
                if (it.Delivered && !Job.C.Has(Mod.MoveOut) || it.Extra && !it.Open) continue; var near = it.Col.ClosestPoint(eye + Vector3.down * .5f); if (new Vector3(near.x - Feet.x, 0, near.z - Feet.z).magnitude > 1.15f || Mathf.Abs(near.y - Feet.y - 1) > 1.3f) continue;
                float score = Vector3.Dot(dir, (it.transform.position - eye).normalized); if (score > best) { best = score; Focus = it; }
            }
            for (int i = 0; i < Job.Plan.Switches.Count; i++) if ((Job.Plan.Switches[i] - eye).magnitude < 1.5f && Vector3.Dot(dir, (Job.Plan.Switches[i] - eye).normalized) > .6f) FocusSwitch = i;
            if (FocusSwitch >= 0 && best < .85f) Focus = null;
        }

        void Grab(ItemBody it)
        {
            if (Stamina < 12) Job.Say(L.T("Çok yorgunsun. G ile dinlenirsen daha hızlı yürürsün.", "You are worn out. Rest with G to move faster."), true);
            it.Delivered = false; if (it.Goal != null) { it.Goal = null; } it.Body.isKinematic = false; Take(it);
            Yaw = LookYaw; Hold = HoldGoal = Quaternion.Inverse(Quaternion.Euler(0, Yaw, 0)) * it.transform.rotation; HoldGoal = Snap(HoldGoal); LiftY = Mathf.Clamp(it.transform.position.y - cur.y - LiftMath.Rest(CarryMath.Extents(Hold, it.Def.Size)), LiftMath.Bottom, LiftMath.Top); Set(Grip.Raise); shortTime = 0; Regrip(); lastTarget = it.transform.position; Sfx.Play("grab", it.transform.position, .5f, 1);
            if (it.Def.Mass * 9.81f > Strength * .97f) Job.Say(BackCarry.Can(it.Def) ? L.T("Kolların yetmiyor: B ile sırtına al.", "Too heavy for your arms: press B to take it on your back.") : Mate ? L.T("Tek başına ağır: çırağı çağır (F).", "Too heavy alone: call your partner (F).") : L.T("Çok ağır, ancak sürükleyebilirsin.", "Too heavy, you can only drag it."), true);
        }

        void Regrip()
        {
            var ext = CarryMath.Extents(Hold, Item.Def.Size); var inv = Quaternion.Inverse(Hold); grip[0] = inv * CarryMath.GripOffset(ext, -1); grip[1] = inv * CarryMath.GripOffset(ext, 1); Seat(Hold, Time.fixedDeltaTime);
        }

        public override void Release() { if (Mate && Mate.Item == Item) Mate.Release(); base.Release(); Mode = Grip.Carry; Resting = false; wantBack = false; Shoulder = Haul.No; boost = 1; Rig.Body.Haul = 0; }

        void Set(Grip m) { if (Mode == m) return; Mode = m; modeAt = Time.time; steady = 0; hollow = false; if (m != Grip.Lower) wantBack = false; }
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
            float was = Back; Hurt(BackRules.Rate(Load, Stamina / StaminaMax, Item, Resting, Vel.magnitude > .3f) * dt); if (Resting || !Item) return;
            if (Back > BackRules.Ache || Stamina < StaminaMax * .15f) Job.Tip(2);
            if (was < BackRules.Ache && Back >= BackRules.Ache) { ache = Time.time + 14; Job.Say(L.T("Belin ağrımaya başladı. G ile dinlen.", "Your back starts to ache. Rest with G."), true); Job.HostSay(Talk.Rest); }
            else if (Back > BackRules.Bad && Time.time > ache) { ache = Time.time + 14; Job.Say(L.T("Belin çok ağrıyor! Dinlenmezsen ancak ağır ağır yürürsün.", "Your back is killing you! Without rest you can only shuffle."), true); Job.HostSay(Talk.Rest); }
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime; Slippery = Job.C.Has(Mod.Rain) && cur.z < 1.5f && Job.Save.Level(Up.Shoes) == 0 ? 1 : 0;
            var look = Quaternion.Euler(0, LookYaw, 0); Vector3 want = look * new Vector3(GameInput.Move.x, 0, GameInput.Move.y);
            if (Shoulder != Haul.No) { Carried(look, want, dt); Tire(dt); Aches(dt); return; }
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
            else { want *= Resting ? 0 : (GameInput.Run && Stamina > 5 && Back < BackRules.Bad ? 3.6f : 1.95f) * BackRules.Speed(Back); if (want.sqrMagnitude > .01f) Yaw = Mathf.MoveTowardsAngle(Yaw, Quaternion.LookRotation(want).eulerAngles.y, 520 * dt); }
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
            var b = lean.Body; var dir = want.normalized; float mass = lean.Def.Mass, v = Vector3.Dot(Compat.Vel(b), dir), f = PushMath.Force(mass, v, PushMath.Speed(mass) * BackRules.Speed(Back) * (GameInput.Slow && !GameInput.Touch ? .6f : 1), Strength); Load = Mathf.Lerp(Load, f / Strength, 1 - Mathf.Exp(-6 * dt));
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
            it.Delivered = false; it.Goal = null; it.Body.isKinematic = false; Take(it); rel = r; spot = at; spotYaw = yaw; haulFloor = floor; haul = squat = haulT = shortTime = 0; Mode = Grip.Raise; Shoulder = Haul.Turn; Hold = HoldGoal = r; TargetPos = lastTarget = it.transform.position; TargetRot = q;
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
            var tv = Vector3.ClampMagnitude((TargetPos - lastTarget) / dt, 2.5f); lastTarget = TargetPos; Pull(TargetPos, TargetRot, tv, dt);
            var e = TargetRot * Quaternion.Inverse(it.Body.rotation); if (e.w < 0) e = new Quaternion(-e.x, -e.y, -e.z, -e.w); float a0; Vector3 ax; e.ToAngleAxis(out a0, out ax); if (a0 > .01f && !float.IsInfinity(ax.x)) it.Body.AddTorque(CarryMath.Wrist(ax * a0 * Mathf.Deg2Rad, it.Body.angularVelocity, CarryMath.SafeInertia(it.Def.Size, mass), 450));
            shortTime = (TargetPos - it.Body.position).magnitude > .6f ? shortTime + dt : 0; if (shortTime > .35f) { Job.Say(L.T("Eşya sırtından kaydı!", "It slid off your back!"), true); Release(); return; }
            if (Shoulder == Haul.Lower && haul <= 0 && (Compat.Vel(it.Body).magnitude < .05f || haulT > BackCarry.Time(mass, true) + 1)) { Release(); Sfx.Play("grab", it.transform.position, .35f, .8f); }
        }

        void Carry(float dt)
        {
            Regrip(); var it = Item; var ext = CarryMath.Extents(Hold, it.Def.Size); var rot = Quaternion.Euler(0, Yaw, 0); bool down = Mode == Grip.Lower || Mode == Grip.Rest; float below = Mode == Grip.Carry ? 0 : .7f, gap = it.Body.position.y - TargetPos.y;
            if (down) { if (gap < .06f || TargetPos.y == 0) LiftY = Mathf.MoveTowards(LiftY, LiftMath.Bottom, LiftMath.Pace(it.Def.Mass, it.Def.Fragile, true) * dt); } else if (Mode == Grip.Raise) { LiftY = Mathf.MoveTowards(LiftY, 0, LiftMath.Pace(it.Def.Mass, it.Def.Fragile, false) * dt); if (LiftY == 0) Mode = Grip.Carry; }
            float h = LiftMath.Height(ext, LiftY, below); TargetPos = cur + rot * new Vector3(0, h, .36f + ext.z); TargetRot = rot * Hold;
            if (Mate && Mate.Item == it && Mate.Side == 0)
            {   // Merdivende iki uç farklı yükseklikte: eşya eğime uyar
                float len = Mathf.Max(.6f, ext.z * 2), dy = Mathf.Clamp(Mate.FeetNow.y - cur.y, -len * .7f, len * .7f), ang = Mathf.Asin(dy / len) * Mathf.Rad2Deg; var tilt = Quaternion.AngleAxis(-ang, rot * Vector3.right);
                TargetRot = tilt * TargetRot; TargetPos.y += dy / 2;
            }
            var tv = (TargetPos - lastTarget) / dt; lastTarget = TargetPos; tv = Vector3.ClampMagnitude(tv, 2.5f);
            Pull(TargetPos, TargetRot, tv, dt);
            var e = TargetRot * Quaternion.Inverse(it.Body.rotation); if (e.w < 0) e = new Quaternion(-e.x, -e.y, -e.z, -e.w); float a; Vector3 ax; e.ToAngleAxis(out a, out ax);
            if (a > .01f && !float.IsInfinity(ax.x)) it.Body.AddTorque(CarryMath.Wrist(ax * a * Mathf.Deg2Rad, it.Body.angularVelocity, CarryMath.SafeInertia(it.Def.Size, it.Def.Mass), Wrist * (Stamina > 0 ? 1 : .75f)));
            shortTime = (TargetPos - it.Body.position).magnitude > .95f ? shortTime + dt : 0;
            if (shortTime > .35f) { Job.Say(L.T("Eşya elinden kaydı!", "It slipped from your hands!"), true); Release(); }
            else if (down)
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
            p.Strength = job.Save.PartnerStrength; p.Stamina = p.StaminaMax = 100 + 25 * job.Save.Level(Up.PartnerPower); p.Boss = boss; boss.Mate = p; return p;
        }

        public void Command(ItemBody it)
        {
            if (Item) { Release(); Job.Say(L.T("Çırak: Bıraktım usta!", "Partner: Letting go!"), false); return; }
            if (!it) { Job.Say(L.T("Çırak: Hangi eşya usta? Birini tut.", "Partner: Which one, boss? Grab it first."), false); return; }
            if (!Boss.Item) { Job.Say(L.T("Çırak: Önce sen tut, ben öbür ucu alırım.", "Partner: You take that end first."), false); return; }
            going = it; stuck = 0; Job.Say(L.T("Çırak: Geliyorum!", "Partner: On my way!"), false);
        }

        public override void Release() { base.Release(); going = null; crumbs.Clear(); }

        /// 0: karşı uç, 1/2: yanlar, 3: oyuncunun yanı. Duvarın içinde kalan yer elenir.
        bool Stand(ItemBody it, int side, out Vector3 at)
        {
            var ext = CarryMath.Extents(Boss.Hold, it.Def.Size); var r = Quaternion.Euler(0, Boss.Yaw, 0); Vector3 o = side == 0 ? new Vector3(0, 0, ext.z + .36f) : side < 3 ? new Vector3((side == 1 ? 1 : -1) * (ext.x + .36f), 0, 0) : new Vector3(.55f, 0, -ext.z - .36f);
            at = Boss.TargetPos + r * o; RaycastHit h; float top = Mathf.Max(Boss.FeetNow.y, cur.y) + 1.1f; if (!Physics.Raycast(new Vector3(at.x, top, at.z), Vector3.down, out h, 3f, Layers.Ground)) { at.y = Boss.FeetNow.y; return false; }
            at.y = h.point.y; return !Physics.CheckCapsule(at + Vector3.up * .6f, at + Vector3.up * 1.5f, .2f, 1 << Layers.World);
        }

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
            if ((going || Item) && !Boss.Item) { Release(); }
            if (Item)
            {
                Vector3 at; bool ok = Stand(Item, Side, out at); var d = at - cur; d.y = 0; want = Vector3.ClampMagnitude(d * 7, 2.6f); Yaw = Mathf.MoveTowardsAngle(Yaw, Boss.Yaw + (Side == 0 ? 180 : Side == 1 ? -90 : Side == 2 ? 90 : 0), 260 * dt);
                Walk(want, dt); Grips(); Pull(Boss.TargetPos, Boss.TargetRot, Boss.Vel, dt);
                check += dt; if (check > 1) { check = 0; Vector3 a0; if (Side != 0 && Stand(Item, 0, out a0)) { Side = 0; } else if (!ok && Side == 0 && d.magnitude > .9f) Pick(Item); }
                stuck = d.magnitude > 1.3f ? stuck + dt : 0; if (stuck > 1.2f) { Job.Say(L.T("Çırak: Sıkıştım, bırakıyorum!", "Partner: I'm stuck, letting go!"), true); Release(); } else if (Stamina <= 0 && Time.time > moan) { moan = Time.time + 12; Job.Say(L.T("Çırak: Kollarım koptu usta, bir dinlensek!", "Partner: My arms! Can we take a break?"), true); }
            }
            else if (going)
            {
                Vector3 at = Pick(going); Physics.IgnoreCollision(Cc, going.Col, true); var d = at - cur; float dist = new Vector2(d.x, d.z).magnitude; stuck += dt;
                Vector3 to = (cur - Boss.FeetNow).magnitude > 3.2f && crumbs.Count > 1 ? Follow() : d; to.y = 0; want = to.normalized * Mathf.Min(3.4f, to.magnitude * 6); Face(want, dt);
                // Dar yerde yolu bulamazsa yanına ışınlanır; oyunu kilitlemez
                if (stuck > 5) { Warp(at + Vector3.up * .05f); dist = 0; }
                if (dist < .3f && Mathf.Abs(d.y) < .6f || stuck > 5) { var it = going; going = null; stuck = check = 0; Take(it); Grips(); Sfx.Play("grab", cur, .5f, .9f); Job.Say(L.T("Çırak: Tuttum, yürü usta!", "Partner: Got it, let's go!"), false); }
                Walk(want, dt);
            }
            else
            {
                float gap = (Boss.FeetNow - cur).magnitude; if (gap > 2.3f) { var f = Follow(); f.y = 0; want = f.normalized * (gap > 4 ? 3.6f : 1.95f); Face(want, dt); stuck = Vel.magnitude < .2f ? stuck + dt : 0; if (stuck > 3 || gap > 14) { Warp(crumbs[Mathf.Max(0, crumbs.Count - 4)] + Vector3.up * .05f); stuck = 0; } } else stuck = 0;
                Walk(want, dt);
            }
            Tire(dt);
        }

        Vector3 Pick(ItemBody it) { Vector3 at = cur; for (Side = 0; Side < 3; Side++) if (Stand(it, Side, out at)) return at; Side = 3; Stand(it, 3, out at); return at; }
        void Face(Vector3 d, float dt) { if (d.sqrMagnitude > .01f) Yaw = Mathf.MoveTowardsAngle(Yaw, Quaternion.LookRotation(d).eulerAngles.y, 480 * dt); }
        /// Oyuncunun ayak izlerini takip eder; merdiven ve kapılarda ayrıca yol bulma gerekmez.
        Vector3 Follow() { int near = 0; float best = 1e9f; for (int i = 0; i < crumbs.Count; i++) { float m = (crumbs[i] - cur).sqrMagnitude; if (m <= best) { best = m; near = i; } } if (near > 0) crumbs.RemoveRange(0, near); return (crumbs.Count > 1 && best < .5f ? crumbs[1] : crumbs[0]) - cur; }
    }
}
