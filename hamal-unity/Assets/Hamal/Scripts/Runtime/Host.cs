using System.Collections;
using System.Collections.Generic;
using Hamal.Core;
using UnityEngine;

namespace Hamal
{
    /// Ev sahibi: kararları HostBrain verir; burada sahneden bilgi toplanır, sonuç insan modeline, kapıya, sese ve yazıya aktarılır.
    public sealed class Host : MonoBehaviour
    {
        Job job; HumanRig rig; HostBrain brain; Transform leaf; float open, tight; readonly GameObject[] treats = new GameObject[3]; readonly Dictionary<ItemBody, HostThing> known = new Dictionary<ItemBody, HostThing>(); readonly Dictionary<HostThing, ItemBody> bodies = new Dictionary<HostThing, ItemBody>();

        public HostMind Mind { get { return brain.Mind; } }
        /// Son eşyaya bakıyor, sarılıyor ya da ikram ediyor: iş hemen kapanmasın.
        public bool Busy { get { return brain.Busy; } }

        public static Host Create(Job j)
        {
            var g = new GameObject(j.C.Lady.Id); g.transform.SetParent(j.transform, false); var h = g.AddComponent<Host>(); h.job = j; h.rig = g.AddComponent<HumanRig>(); h.rig.Build(j.C.Lady.Id); var b = h.brain = new HostBrain(j.Plan, j.C.Lady, j.C.Seed + j.C.Day, j.C.Has(Mod.MoveOut)); h.rig.Body.Act = b.Act;
            b.Speak = (s, t) => { j.Speaker = j.C.Lady.Name; j.Speech = s; j.SpeechUntil = Time.time + Mathf.Max(2.8f, 1.6f + s.Length * .055f); };
            b.Sound = s => { if (s == "sigh") Sfx.Play("breath", h.rig.HeadPos, .13f, 1.2f); else Sfx.Play(s, b.Handle(0), .45f, 1); }; b.Fed = h.Feed; b.Nudge = t => { ItemBody it; if (h.bodies.TryGetValue(t, out it) && !t.Moving) h.StartCoroutine(h.Slide(it, t)); };
            foreach (var it in j.Items) h.Know(it); h.Leaf(); h.Sync(); return h;
        }

        HostThing Know(ItemBody it) { HostThing t; if (!known.TryGetValue(it, out t)) { known[it] = t = new HostThing { Def = it.Def }; bodies[t] = it; brain.Things.Add(t); } return t; }

        // --- Olaylar
        public void Bumped() { brain.Bumped(); }
        public void Smashed() { brain.Smashed(); }
        public void Ached() { brain.Ached(); }
        public void Dropped(ItemBody it) { brain.Dropped(Know(it)); }
        /// Ek görev ister: her zaman söylenir, biraz uzun kalır.
        public void Ask(string s) { brain.Asked(9); job.Speaker = job.C.Lady.Name; job.Speech = s; job.SpeechUntil = Time.time + 9; }

        /// Yerine konan eşyayı beğenmeyebilir: ne kadar yana kaçık dursun (m, onun sağına artı)? Yanda boşluk yoksa 0.
        public float Shift(ItemBody it, Spot s)
        {
            if (!HostPath.InFlat(job.Plan, job.Player.FeetNow) || Mathf.Abs(Mathf.Sin(s.Yaw * Mathf.Deg2Rad)) > .5f || Random.value > job.C.Lady.Fuss) return 0; float first = Random.value < .5f ? .14f : -.14f;
            foreach (float off in new[] { first, -first })
            {
                bool free = true; foreach (var c in Physics.OverlapBox(s.Pos + Across(s) * off, it.Def.Size * .48f, Quaternion.Euler(0, s.Yaw, 0), 1 << Layers.World | 1 << Layers.Item | 1 << Layers.Prop)) if (c != it.Col) free = false; if (free) return off;
            }
            return 0;
        }
        /// Eşyaya bakan kadının sağ yönü
        public Vector3 Across(Spot s) { return Vector3.Cross(Vector3.up, new Vector3(0, 0, s.Pos.z < job.Plan.CorrZ ? -1 : 1)); }
        public void Received(ItemBody it, bool last, float off) { if (job.C.Has(Mod.MoveOut)) return; var t = Know(it); t.Off = off; Sync(); t.Goal = it.Goal; brain.Placed(t, last); }

        IEnumerator Slide(ItemBody it, HostThing t)
        {
            t.Moving = true; var a = it.transform.position; var goal = it.Goal; Sfx.Play("scrape", a, .22f, .8f); for (float k = 0; k < 1 && goal != null && it.Goal == goal; k += Time.deltaTime / .9f) { it.transform.position = Vector3.Lerp(a, goal.Pos, Mathf.SmoothStep(0, 1, k)); yield return null; }
            if (goal != null && it.Goal == goal) it.transform.position = goal.Pos; t.Off = 0; t.Moving = false;
        }

        /// Su ya da tatlı: usta soluklanır, beli biraz rahatlar.
        void Feed(Treat t)
        {
            var p = job.Player; p.Stamina = Mathf.Min(p.StaminaMax, p.Stamina + p.StaminaMax * .45f); p.Hurt(-20); Sfx.Play(t == Treat.Water ? "grab" : "click", p.Eye, .35f, 1.3f); job.Say(t == Treat.Water ? L.T("Su içtin: gücün yerine geldi.", "You drank some water: you feel fresher.") : L.T("Tatlı yedin: gücün yerine geldi.", "You had some baklava: you feel stronger."), false);
        }

        /// Sahnenin durumunu akla yazar.
        void Sync()
        {
            var p = job.Player; var b = brain; b.Player = p.FeetNow; b.PlayerHead = p.Rig.HeadPos; b.PlayerYaw = p.Yaw; b.Mate = job.Partner ? job.Partner.FeetNow : (Vector3?)null; if (b.Goals.Count != job.Goals.Count) { b.Goals.Clear(); b.Goals.AddRange(job.Goals); }
            foreach (var it in job.Items) { var t = Know(it); t.Pos = it.transform.position; t.Ext = CarryMath.Extents(it.transform.rotation, it.Def.Size); t.Condition = it.Condition; t.Held = it.Carriers > 0; t.Placed = it.Delivered; t.Goal = it.Goal; t.Gone = !it.gameObject.activeInHierarchy; }
            b.Carry = p.Item ? Know(p.Item) : null; if ((tight -= Time.deltaTime) <= 0) { tight = .1f; b.Tight = p.Item && b.Home && p.Vel.magnitude > .15f && Close(p.Item); }
        }
        static bool Close(ItemBody it) { var h = it.Def.Size / 2; return Physics.CheckBox(it.transform.position + Vector3.up * .06f, new Vector3(h.x + .06f, Mathf.Max(.03f, h.y - .06f), h.z + .06f), it.transform.rotation, 1 << Layers.World); }

        void Update()
        {
            var p = job.Player; if (!p || Time.timeScale == 0 || Time.deltaTime <= 0) return; Sync(); brain.Tick(Time.deltaTime);
            if (brain.Hugging && p.Vel.magnitude < .5f && !p.Item) { var d = brain.Pos - p.FeetNow; d.y = 0; if (d.sqrMagnitude > .01f) p.Yaw = Mathf.MoveTowardsAngle(p.Yaw, Quaternion.LookRotation(d).eulerAngles.y, 240 * Time.deltaTime); }
            open = Mathf.MoveTowards(open, brain.Door, Time.deltaTime * 1.6f); leaf.rotation = Quaternion.Euler(0, 90 * (1 - open), 0);
        }

        /// İçinden geçilmez: üstüne yürüyen hamal nazikçe yana kayar.
        void FixedUpdate()
        {
            var p = job.Player; if (!p || brain.Hugging) return; var d = p.FeetNow - brain.Pos; if (Mathf.Abs(d.y) > 1) return; d.y = 0; float m = d.magnitude; if (m < .48f) p.Cc.Move((m > .01f ? d / m : Vector3.back) * Mathf.Min(.48f - m, .02f));
        }

        void LateUpdate()
        {
            if (Time.deltaTime <= 0) return; rig.Pose(brain.Pos, brain.Yaw, brain.Vel, 0, 0, null, brain.Look, Time.deltaTime); if (rig.Strike >= 0) Sfx.Play("slipper", brain.Pos, .16f, Random.Range(.95f, 1.1f));
            // Elindeki bardak ya da tabak, el uzandıkça ortaya çıkar
            for (int i = 1; i < 3; i++)
            {
                bool on = (int)brain.Holding == i; var g = treats[i]; if (!g) { if (!on) continue; g = treats[i] = i == 1 ? Glass() : Plate(); g.transform.localScale = Vector3.one * .01f; } float s = Mathf.MoveTowards(g.transform.localScale.x, on ? 1 : 0, Time.deltaTime * 4); g.SetActive(s > .02f); g.transform.localScale = Vector3.one * Mathf.Max(.01f, s); if (s <= .02f) continue;
                Vector3 n; var at = rig.Body.PalmAt(1, out n); g.transform.SetPositionAndRotation(i == 1 ? at + n * .034f - Vector3.up * .05f : at + Vector3.up * .014f, Quaternion.Euler(0, brain.Yaw, 0));
            }
        }

        GameObject Prop(string name, params Box[] parts) { var g = new GameObject(name); g.transform.SetParent(transform, false); MeshKitUnity.Combine(new List<Box>(parts), g.transform, true, .003f); return g; }
        static Box Bit(float x, float y, float z, float sx, float sy, float sz, Mat m, Color c, Form f) { return new Box(new Vector3(x, y, z), new Vector3(sx, sy, sz), m, c, Solid.Visual).As(f, .002f); }
        GameObject Glass() { return Prop("Su bardağı", Bit(0, .055f, 0, .062f, .11f, .062f, Mat.Glass, new Color(.85f, .95f, 1), Form.CylY), Bit(0, .042f, 0, .054f, .078f, .054f, Mat.Enamel, new Color(.62f, .82f, .95f), Form.CylY)); }
        GameObject Plate()
        {
            var l = new List<Box> { Bit(0, .006f, .02f, .17f, .012f, .17f, Mat.Enamel, new Color(.96f, .95f, .92f), Form.CylY) }; for (int i = 0; i < 4; i++) { float x = (i % 2 * 2 - 1) * .026f, z = .02f + (i / 2 * 2 - 1) * .026f; l.Add(Bit(x, .024f, z, .044f, .026f, .044f, Mat.Cardboard, new Color(.86f, .58f, .22f), Form.Box)); l.Add(Bit(x, .039f, z, .016f, .006f, .016f, Mat.Leaf, new Color(.45f, .62f, .25f), Form.Box)); } return Prop("Tatlı tabağı", l.ToArray());
        }

        /// Dairenin iç kapısı: onu yalnızca ev sahibi açar ve tutar. Çarpışması yoktur, eşya takılmaz.
        void Leaf() { var g = new GameObject("Daire kapısı"); g.transform.SetParent(job.transform, false); var p = job.Plan; leaf = g.transform; leaf.SetPositionAndRotation(p.FlatHinge, Quaternion.Euler(0, 90, 0)); MeshKitUnity.Combine(p.FlatDoor(), leaf, true, .005f); }
    }
}
