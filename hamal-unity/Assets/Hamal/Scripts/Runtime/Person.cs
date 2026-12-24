using Hamal.Core;
using UnityEngine;

namespace Hamal
{
    /// Oyuncu ve çırağın ortak bedeni: yürüme, iki elle kuvvet uygulama, yorulma.
    public class Person : MonoBehaviour
    {
        public CharacterController Cc; public HumanRig Rig; public Job Job; public ItemBody Item;
        public float Yaw, Load, Stamina = 100, StaminaMax = 100, Strength = 430; public Vector3 Vel; public float Slippery;
        protected Vector3 prev, cur; protected float fall, step; protected readonly Vector3[] grip = new Vector3[2]; protected readonly HandHold[] hold = new HandHold[2], hands = new HandHold[2];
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
            float accel = Mathf.Lerp(14f, 2.2f, Slippery); var flat = new Vector3(Vel.x, 0, Vel.z); flat = Vector3.MoveTowards(flat, want, accel * dt);
            fall = Cc.isGrounded ? -1.5f : Mathf.Max(fall - 9.81f * dt, -20); prev = cur; Cc.Move((flat + Vector3.up * fall) * dt); cur = transform.position; Vel = (cur - prev) / dt; Vel.y = 0;
            if (cur.y < -5) Warp(Job.Plan.PlayerSpawn);
            step += Vel.magnitude * dt; if (step > (Vel.magnitude > 2.4f ? .85f : .66f)) { step = 0; Sfx.Play("step", cur, .22f + Load * .15f, Random.Range(.85f, 1.15f) - Load * .15f); }
        }

        /// Bu karede iki elin eşyaya uyguladığı kuvvet; harcanan gücün oranını Load'a yazar.
        protected void Pull(Vector3 targetPos, Quaternion targetRot, Vector3 targetVel, float dt)
        {
            var b = Item.Body; float vigor = Stamina > 0 ? 1 : .55f, max = Strength / 2 * vigor, used = 0;
            for (int i = 0; i < 2; i++)
            {
                Vector3 p = b.position + b.rotation * grip[i], t = targetPos + targetRot * grip[i];
                var f = CarryMath.Hand(t, p, b.GetPointVelocity(p), targetVel, Item.Def.Mass / (2 * Mathf.Max(1, Item.Carriers)), max); b.AddForceAtPosition(f, p); used += f.magnitude;
            }
            Load = Mathf.Lerp(Load, used / Strength, 1 - Mathf.Exp(-8 * dt));
        }

        protected void Tire(float dt) { if (!Item) Load = Mathf.MoveTowards(Load, 0, dt * 2); Stamina = Mathf.Clamp(Stamina + CarryMath.StaminaRate(Item ? Load : 0, Vel.magnitude > .3f) * dt, 0, StaminaMax); }

        protected void Take(ItemBody it) { Item = it; it.Carriers++; it.Body.WakeUp(); Physics.IgnoreCollision(Cc, it.Col, true); }
        public virtual void Release()
        {
            if (!Item) return; var it = Item; Item = null; it.Carriers = Mathf.Max(0, it.Carriers - 1); StartCoroutine(Reenable(it));
        }
        /// Bırakılan eşya bedenle iç içeyse çarpışma, aralık açılınca geri gelir.
        System.Collections.IEnumerator Reenable(ItemBody it)
        {
            do yield return new WaitForSeconds(.25f); while (it && Item != it && it.Col.bounds.Intersects(Cc.bounds));
            if (it && Item != it) Physics.IgnoreCollision(Cc, it.Col, false);
        }

        protected virtual void LateUpdate()
        {
            if (Time.deltaTime <= 0) return; HandHold[] h = null; Vector3 look = Feet + Quaternion.Euler(0, Yaw, 0) * Vector3.forward * 4 + Vector3.up * 1.5f;
            if (Item) { for (int i = 0; i < 2; i++) hands[i] = hold[i].Turn(Item.transform.rotation, Item.transform.position); h = hands; look = Feet + Quaternion.Euler(0, Yaw, 0) * new Vector3(.5f, 1.35f, 3.5f); }
            Rig.Pose(Feet, Yaw, Vel, Mathf.Clamp01(Load), Tired, h, look, Time.deltaTime);
        }
    }

    public sealed class Player : Person
    {
        public Quaternion Hold = Quaternion.identity, HoldGoal = Quaternion.identity; public float LiftY, LookYaw, LookPitch = 8; public Vector3 TargetPos; public Quaternion TargetRot; public bool First; public ItemBody Focus; public int FocusSwitch = -1;
        public float Wrist = 85; Vector3 lastTarget; float shortTime; Light headlamp; public Partner Mate;

        public static Player Create(Job job)
        {
            var g = new GameObject("Oyuncu"); g.transform.SetParent(job.transform, false); var p = g.AddComponent<Player>(); var s = job.Save;
            p.Setup(job, job.Plan.PlayerSpawn, 0, "usta"); p.Strength = s.Strength; p.Stamina = p.StaminaMax = s.StaminaMax; p.Wrist = s.Wrist;
            if (s.Level(Up.Headlamp) > 0) { p.headlamp = new GameObject("Kafa lambası").AddComponent<Light>(); p.headlamp.transform.SetParent(job.transform, false); p.headlamp.type = LightType.Spot; p.headlamp.spotAngle = 75; p.headlamp.range = 14; p.headlamp.intensity = 2.2f; p.headlamp.color = new Color(1, .95f, .82f); }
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
            if (GameInput.Grab) { if (Item) Release(); else if (Focus) Grab(Focus); else if (FocusSwitch >= 0) Job.PressSwitch(); }
            if (GameInput.Partner) { if (Mate) Mate.Command(Item ? Item : Focus); else Job.Say(L.T("Henüz çırağın yok. Ofisten işe alabilirsin.", "No partner yet. Hire one at the office."), false); }
            if (Item)
            {
                if (GameInput.Spin != Vector2.zero) HoldGoal = Quaternion.Euler(-GameInput.Spin.y, GameInput.Spin.x, 0) * HoldGoal;
                if (GameInput.Step != Vector3.zero) HoldGoal = Snap(Quaternion.Euler(GameInput.Step * 90) * Snap(HoldGoal));
                if (GameInput.Level) HoldGoal = Quaternion.identity;
                Hold = Quaternion.RotateTowards(Hold, HoldGoal, 130 * Mathf.Clamp(40 / Item.Def.Mass, .35f, 1) * Time.deltaTime); LiftY = Mathf.Clamp(LiftY + GameInput.Lift * .55f * Time.deltaTime, -.8f, .75f);
            }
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
                if (it.Delivered && !Job.C.Has(Mod.MoveOut)) continue; var near = it.Col.ClosestPoint(eye + Vector3.down * .5f); if (new Vector3(near.x - Feet.x, 0, near.z - Feet.z).magnitude > 1.15f || Mathf.Abs(near.y - Feet.y - 1) > 1.3f) continue;
                float score = Vector3.Dot(dir, (it.transform.position - eye).normalized); if (score > best) { best = score; Focus = it; }
            }
            for (int i = 0; i < Job.Plan.Switches.Count; i++) if ((Job.Plan.Switches[i] - eye).magnitude < 1.5f && Vector3.Dot(dir, (Job.Plan.Switches[i] - eye).normalized) > .6f) FocusSwitch = i;
            if (FocusSwitch >= 0 && best < .85f) Focus = null;
        }

        void Grab(ItemBody it)
        {
            if (Stamina < 12) { Job.Say(L.T("Önce biraz dinlen.", "Catch your breath first."), true); return; }
            it.Delivered = false; if (it.Goal != null) { it.Goal = null; } it.Body.isKinematic = false; Take(it);
            Yaw = LookYaw; Hold = HoldGoal = Quaternion.Inverse(Quaternion.Euler(0, Yaw, 0)) * it.transform.rotation; HoldGoal = Snap(HoldGoal); LiftY = 0; shortTime = 0; Regrip(); lastTarget = it.transform.position; Sfx.Play("grab", it.transform.position, .5f, 1);
            if (it.Def.Mass * 9.81f > Strength * .97f) Job.Say(Mate ? L.T("Tek başına ağır: çırağı çağır (F).", "Too heavy alone: call your partner (F).") : L.T("Çok ağır, ancak sürükleyebilirsin.", "Too heavy, you can only drag it."), true);
        }

        void Regrip()
        {
            var ext = CarryMath.Extents(Hold, Item.Def.Size); var inv = Quaternion.Inverse(Hold); grip[0] = inv * CarryMath.GripOffset(ext, -1); grip[1] = inv * CarryMath.GripOffset(ext, 1); for (int i = 0; i < 2; i++) hold[i] = CarryMath.Hold(ext, i * 2 - 1).Turn(inv, Vector3.zero);
        }

        public override void Release() { if (Mate && Mate.Item == Item) Mate.Release(); base.Release(); }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime; Slippery = Job.C.Has(Mod.Rain) && cur.z < 1.5f && Job.Save.Level(Up.Shoes) == 0 ? 1 : 0;
            var look = Quaternion.Euler(0, LookYaw, 0); Vector3 want = look * new Vector3(GameInput.Move.x, 0, GameInput.Move.y);
            if (Item)
            {
                Vector3 lag = TargetPos - Item.Body.position; lag.y = 0; float l = lag.magnitude;
                want *= 1.75f * CarryMath.SpeedFactor(Load) * (GameInput.Slow ? .5f : 1);
                if (l > .12f) { var d = lag / l; float a = Vector3.Dot(want, d); if (a > 0) want -= d * a * Mathf.Clamp01((l - .12f) / .22f); }
                float turn = Mathf.DeltaAngle(Yaw, LookYaw), behind = Mathf.DeltaAngle(Item.Body.rotation.eulerAngles.y, TargetRot.eulerAngles.y);
                float size = CarryMath.Extents(Hold, Item.Def.Size).magnitude, rate = Mathf.Lerp(150, 60, Mathf.Clamp01(size - .5f)); if (Mathf.Sign(turn) == Mathf.Sign(behind) && Mathf.Abs(Item.transform.up.y) > .7f) rate *= 1 - Mathf.Clamp01((Mathf.Abs(behind) - 12) / 20);
                Yaw += Mathf.Clamp(turn, -rate * dt, rate * dt);
            }
            else { want *= GameInput.Run && Stamina > 5 ? 3.6f : 2.1f; if (want.sqrMagnitude > .01f) Yaw = Mathf.MoveTowardsAngle(Yaw, Quaternion.LookRotation(want).eulerAngles.y, 520 * dt); }
            Walk(want, dt); if (Item) Carry(dt); Tire(dt);
        }

        void Carry(float dt)
        {
            Regrip(); var it = Item; var ext = CarryMath.Extents(Hold, it.Def.Size); var rot = Quaternion.Euler(0, Yaw, 0); float drop = Mathf.Min(ext.y * .35f, .3f);
            float h = Mathf.Max(ext.y + .002f, Mathf.Max(ext.y + .14f, .9f + drop) + LiftY); TargetPos = cur + rot * new Vector3(0, h, .36f + ext.z); TargetRot = rot * Hold;
            if (Mate && Mate.Item == it && Mate.Side == 0)
            {   // Merdivende iki uç farklı yükseklikte: eşya eğime uyar
                float len = Mathf.Max(.6f, ext.z * 2), dy = Mathf.Clamp(Mate.FeetNow.y - cur.y, -len * .7f, len * .7f), ang = Mathf.Asin(dy / len) * Mathf.Rad2Deg; var tilt = Quaternion.AngleAxis(-ang, rot * Vector3.right);
                TargetRot = tilt * TargetRot; TargetPos.y += dy / 2;
            }
            var tv = (TargetPos - lastTarget) / dt; lastTarget = TargetPos; tv = Vector3.ClampMagnitude(tv, 2.5f);
            Pull(TargetPos, TargetRot, tv, dt);
            var e = TargetRot * Quaternion.Inverse(it.Body.rotation); if (e.w < 0) e = new Quaternion(-e.x, -e.y, -e.z, -e.w); float a; Vector3 ax; e.ToAngleAxis(out a, out ax);
            if (a > .01f && !float.IsInfinity(ax.x)) it.Body.AddTorque(CarryMath.Wrist(ax * a * Mathf.Deg2Rad, it.Body.angularVelocity, CarryMath.SafeInertia(it.Def.Size, it.Def.Mass), Wrist * (Stamina > 0 ? 1 : .4f)));
            shortTime = (TargetPos - it.Body.position).magnitude > .95f ? shortTime + dt : 0;
            if (shortTime > .35f) { Job.Say(L.T("Eşya elinden kaydı!", "It slipped from your hands!"), true); Release(); }
            else if (Stamina <= 0 && Load > .6f) { Job.Say(L.T("Gücün tükendi!", "You ran out of strength!"), true); Release(); }
        }
    }

    /// Çırak: oyuncuyu izler, çağrılınca eşyanın boş ucuna geçip kendi kuvvetiyle taşır.
    public sealed class Partner : Person
    {
        public Player Boss; public int Side; ItemBody going; float stuck, check; readonly System.Collections.Generic.List<Vector3> crumbs = new System.Collections.Generic.List<Vector3>();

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
            for (int i = 0; i < 2; i++) { var q = inv * Quaternion.Euler(0, Side == 0 ? 180 : Side == 1 ? -90 : Side == 2 ? 90 : 0, 0); grip[i] = q * CarryMath.GripOffset(e, i * 2 - 1); hold[i] = CarryMath.Hold(e, i * 2 - 1).Turn(q, Vector3.zero); }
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
                stuck = d.magnitude > 1.3f ? stuck + dt : 0; if (stuck > 1.2f) { Job.Say(L.T("Çırak: Sıkıştım, bırakıyorum!", "Partner: I'm stuck, letting go!"), true); Release(); } else if (Stamina <= 0) { Job.Say(L.T("Çırak: Kollarım koptu, mola!", "Partner: My arms! I need a break!"), true); Release(); }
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
                float gap = (Boss.FeetNow - cur).magnitude; if (gap > 2.3f) { var f = Follow(); f.y = 0; want = f.normalized * (gap > 4 ? 3.6f : 2.1f); Face(want, dt); stuck = Vel.magnitude < .2f ? stuck + dt : 0; if (stuck > 3 || gap > 14) { Warp(crumbs[Mathf.Max(0, crumbs.Count - 4)] + Vector3.up * .05f); stuck = 0; } } else stuck = 0;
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
