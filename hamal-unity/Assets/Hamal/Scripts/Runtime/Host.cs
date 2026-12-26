using System.Collections.Generic;
using Hamal.Core;
using UnityEngine;

namespace Hamal
{
    /// Ev sahibi: hamalı daire kapısının içinde bekler, o evdeyken yanından ayrılmaz, daireden hiç çıkmaz; çizilen eşyayı görünce söylenir.
    public sealed class Host : MonoBehaviour
    {
        Job job; HumanRig rig; Hostess who; Vector3 pos, vel; float yaw, quiet, blocked, sure; int room = HostPath.Door, next = HostPath.Door, line, step; List<Vector3> path; bool greeted;
        /// Her eşyanın en son hangi hâline tepki verdi: 0 sağlam, 1 çizik, 2 çok hasarlı
        readonly Dictionary<ItemBody, int> seen = new Dictionary<ItemBody, int>();

        public static Host Create(Job j)
        {
            var g = new GameObject(j.C.Lady.Id); g.transform.SetParent(j.transform, false); var h = g.AddComponent<Host>(); h.job = j; h.who = j.C.Lady; h.line = j.C.Seed % 7; h.rig = g.AddComponent<HumanRig>(); h.rig.Build(h.who.Id); h.pos = HostPath.Stand(j.Plan, HostPath.Door); h.yaw = 270; return h;
        }

        public void Say(Talk t)
        {
            bool must = t == Talk.Bye || t == Talk.Greet || t == Talk.Scratch || t == Talk.Wreck; if (!job.Player || !HostPath.AtHome(job.Plan, job.Player.FeetNow) || !must && Time.time < quiet) return; quiet = Time.time + (t == Talk.Hurt || t == Talk.Wall || t >= Talk.Scratch ? 7 : 5); job.Speaker = who.Name; job.Speech = who.Line(t, line++); job.SpeechUntil = Time.time + (t >= Talk.Scratch ? 6 : 5);
        }

        /// Ek görev ister: her zaman söylenir, biraz uzun kalır.
        public void Ask(string s) { quiet = Time.time + 9; job.Speaker = who.Name; job.Speech = s; job.SpeechUntil = Time.time + 9; }

        /// Eşyanın çizildiğini fark eder; aynı hâline ikinci kez söylenmez.
        bool Notice(ItemBody it)
        {
            int now = DamageRules.Look(it.Condition), old; seen.TryGetValue(it, out old); if (now <= old || !HostPath.AtHome(job.Plan, job.Player.FeetNow)) return false; seen[it] = now; Say(now == 2 ? Talk.Wreck : Talk.Scratch); return true;
        }
        /// Eşya yerine kondu: çizikse çiziğine söylenir, değilse teşekkür eder.
        public void Received(ItemBody it, bool last) { if (!Notice(it)) Say(last ? Talk.Bye : Talk.Done); }

        /// Nerede durmalı: hamal yoksa kapıda; evdeyse onun odasında, eşya getiriyorsa eşyanın konacağı odada.
        int Wanted(Player p)
        {
            var plan = job.Plan; if (!HostPath.AtHome(plan, p.FeetNow)) return HostPath.Door; int r = HostPath.RoomAt(plan, p.FeetNow); if (r >= 0) return r; if (!p.Item || job.C.Has(Mod.MoveOut)) return room;
            Spot best = null; float near = 1e9f; foreach (var s in job.Goals) if (s.Item == p.Item.Def.Id && !job.Items.Exists(i => i.Goal == s)) { float d = (s.Pos - p.FeetNow).sqrMagnitude; if (d < near) { near = d; best = s; } }
            if (best == null) return room; r = HostPath.RoomAt(plan, new Vector3(best.Pos.x, plan.FloorY, best.Pos.z)); return r < 0 ? room : r;
        }

        void Update()
        {
            var p = job.Player; if (!p || Time.timeScale == 0) return; float dt = Time.deltaTime; bool inside = HostPath.AtHome(job.Plan, p.FeetNow); var gap = p.FeetNow - pos; gap.y = 0; vel = Vector3.zero;
            if (inside && !greeted) { greeted = true; Say(Talk.Greet); } else if (inside && p.Item && Time.time > quiet - 4 && gap.magnitude < 5 && Notice(p.Item)) { } else if (inside && p.Item && !job.C.Has(Mod.MoveOut) && Time.time > quiet + 18) Say(Talk.Where); else if (inside && !p.Item && Time.time > quiet + 26) Say(Talk.Idle);
            Vector3 face = inside && gap.magnitude < 6 ? gap : Quaternion.Euler(0, room == HostPath.Door ? 270 : room == 2 ? 45 : room == 1 ? 135 : 225, 0) * Vector3.forward;
            if (path != null)
            {
                var d = path[step] - pos; d.y = 0; bool stop = blocked < 5 && (gap.magnitude < 1.1f && Vector3.Dot(gap, d) > 0 || Item(pos + d.normalized * .45f)); blocked = stop ? blocked + dt : Mathf.Max(0, blocked - dt * .5f);
                if (!stop) { vel = d.normalized * Mathf.Min(inside ? 1.35f : .95f, d.magnitude / Mathf.Max(dt, .001f)); pos += vel * dt; face = d; if (d.magnitude < .06f && ++step >= path.Count) path = null; }
            }
            else
            {   // Kararsız kalmasın: yeni yer bir süre aynı kalınca yürür; eşyayla gelene hemen yol açar
                int w = Wanted(p); if (w != next) { next = w; sure = 0; } sure += dt; if (next != room && sure > (p.Item && room == HostPath.Door ? .15f : 1.2f)) { path = HostPath.Route(job.Plan, room, next); room = next; step = 1; blocked = 0; }
            }
            if (face.sqrMagnitude > .01f) yaw = Mathf.LerpAngle(yaw, Quaternion.LookRotation(face).eulerAngles.y, 1 - Mathf.Exp(-(path != null ? 7 : 2.5f) * dt));
        }

        /// İçinden geçilmez: üstüne yürüyen hamal nazikçe yana kayar.
        void FixedUpdate()
        {
            var p = job.Player; if (!p) return; var d = p.FeetNow - pos; if (Mathf.Abs(d.y) > 1) return; d.y = 0; float m = d.magnitude; if (m < .5f) p.Cc.Move((m > .01f ? d / m : Vector3.back) * Mathf.Min(.5f - m, .03f));
        }

        bool Item(Vector3 at) { foreach (var i in job.Items) { if (!i.Col.enabled) continue; var b = i.Col.bounds; b.Expand(.3f); if (b.Contains(at + Vector3.up * .5f)) return true; } return false; }

        void LateUpdate()
        {
            if (Time.deltaTime <= 0) return; var p = job.Player; var look = p && (p.FeetNow - pos).magnitude < 7 ? p.Rig.HeadPos : pos + Quaternion.Euler(0, yaw + Mathf.Sin(Time.time * .3f) * 25, 0) * new Vector3(0, 1.45f, 4);
            rig.Pose(pos, yaw, vel, 0, 0, null, look, Time.deltaTime); if (rig.Strike >= 0) Sfx.Play("slipper", pos, .16f, Random.Range(.95f, 1.1f));
        }
    }
}
