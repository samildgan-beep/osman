using System.Collections.Generic;
using Hamal.Core;
using UnityEngine;

namespace Hamal
{
    /// Ev sahibi: dairede odadan odaya gezer, hamalı karşılar, eşyanın yerini söyler, olan bitene tepki verir.
    public sealed class Host : MonoBehaviour
    {
        Job job; HumanRig rig; Hostess who; Vector3 pos, vel; float yaw, wait = 6, quiet, blocked; int room, line, step; List<Vector3> path; bool greeted;

        public static Host Create(Job j)
        {
            var g = new GameObject(j.C.Lady.Id); g.transform.SetParent(j.transform, false); var h = g.AddComponent<Host>(); h.job = j; h.who = j.C.Lady; h.line = j.C.Seed % 7; h.rig = g.AddComponent<HumanRig>(); h.rig.Build(h.who.Id); h.pos = HostPath.Stand(j.Plan, 0); h.yaw = 225; return h;
        }

        public void Say(Talk t)
        {
            bool must = t == Talk.Bye || t == Talk.Greet; if (!job.Player || !HostPath.InFlat(job.Plan, job.Player.FeetNow) || !must && Time.time < quiet) return; quiet = Time.time + (t == Talk.Hurt || t == Talk.Wall ? 7 : 5); job.Speaker = who.Name; job.Speech = who.Line(t, line++); job.SpeechUntil = Time.time + 5;
        }

        /// Ek görev ister: her zaman söylenir, biraz uzun kalır.
        public void Ask(string s) { quiet = Time.time + 9; job.Speaker = who.Name; job.Speech = s; job.SpeechUntil = Time.time + 9; }

        void Update()
        {
            var p = job.Player; if (!p || Time.timeScale == 0) return; float dt = Time.deltaTime; bool inside = HostPath.InFlat(job.Plan, p.FeetNow); var gap = p.FeetNow - pos; gap.y = 0; vel = Vector3.zero;
            if (inside && !greeted) { greeted = true; Say(Talk.Greet); wait = 8; } else if (inside && p.Item && !job.C.Has(Mod.MoveOut) && Time.time > quiet + 18) Say(Talk.Where); else if (inside && !p.Item && Time.time > quiet + 26) Say(Talk.Idle);
            Vector3 face = inside && gap.magnitude < 6 ? gap : Quaternion.Euler(0, room == 2 ? 45 : room == 1 ? 135 : 225, 0) * Vector3.forward;
            if (path != null)
            {
                var d = path[step] - pos; d.y = 0; bool stop = blocked < 5 && (gap.magnitude < 1.1f && Vector3.Dot(gap, d) > 0 || Item(pos + d.normalized * .45f)); blocked = stop ? blocked + dt : Mathf.Max(0, blocked - dt * .5f);
                if (!stop) { vel = d.normalized * Mathf.Min(.95f, d.magnitude / Mathf.Max(dt, .001f)); pos += vel * dt; face = d; if (d.magnitude < .06f && ++step >= path.Count) { path = null; wait = Random.Range(9f, 18f); } }
            }
            else if ((wait -= dt) < 0 && !(inside && p.Item))
            {   // Taşıma sürerken koridora çıkmaz
                int next = (room + Random.Range(1, 3)) % 3; path = HostPath.Route(job.Plan, room, next); room = next; step = 1; blocked = 0;
            }
            if (face.sqrMagnitude > .01f) yaw = Mathf.LerpAngle(yaw, Quaternion.LookRotation(face).eulerAngles.y, 1 - Mathf.Exp(-(path != null ? 7 : 2.5f) * dt));
        }

        /// İçinden geçilmez: üstüne yürüyen hamal nazikçe yana kayar.
        void FixedUpdate()
        {
            var p = job.Player; if (!p) return; var d = p.FeetNow - pos; if (Mathf.Abs(d.y) > 1) return; d.y = 0; float m = d.magnitude; if (m < .5f) p.Cc.Move((m > .01f ? d / m : Vector3.back) * Mathf.Min(.5f - m, .03f));
        }

        bool Item(Vector3 at) { foreach (var i in job.Items) { var b = i.Col.bounds; b.Expand(.3f); if (b.Contains(at + Vector3.up * .5f)) return true; } return false; }

        void LateUpdate()
        {
            if (Time.deltaTime <= 0) return; var p = job.Player; var look = p && (p.FeetNow - pos).magnitude < 7 ? p.Rig.HeadPos : pos + Quaternion.Euler(0, yaw + Mathf.Sin(Time.time * .3f) * 25, 0) * new Vector3(0, 1.45f, 4);
            rig.Pose(pos, yaw, vel, 0, 0, null, look, Time.deltaTime); if (rig.Strike >= 0) Sfx.Play("slipper", pos, .16f, Random.Range(.95f, 1.1f));
        }
    }
}
