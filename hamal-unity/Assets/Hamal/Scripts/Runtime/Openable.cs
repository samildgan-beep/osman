using System.Collections.Generic;
using Hamal.Core;
using UnityEngine;

namespace Hamal
{
    /// Oyuncunun eliyle açıp kapattığı apartman kapısı ya da pencere. Kendiliğinden açılmaz, kapanmaz.
    public sealed class Openable : MonoBehaviour
    {
        struct Leaf { public Transform T; public Rigidbody Body; public float Yaw, Swing; public Vector3 Size; }
        Job job; readonly List<Leaf> leaves = new List<Leaf>(); float open, jam; bool told; static readonly Collider[] near = new Collider[16];
        public OpenSpot Spot; public bool Door, Open;
        /// Kapı geçilecek kadar açık değil
        public bool Shut { get { return open < .7f; } }

        public static void Build(Job j, GameObject world)
        {
            var door = Create(j, "Apartman kapısı", j.Plan.Gate, true); foreach (var d in j.Plan.Doors) door.Panel(d);
            foreach (var w in j.Plan.Windows)
            {
                // Boşlukta görünmez engel kalır: pencere açıkken eşya aşağı düşmez, kamera dışarı çıkmaz
                var k = world.AddComponent<BoxCollider>(); k.center = w.Spot.C; k.size = new Vector3(w.Width, w.Height, .02f); var o = Create(j, "Pencere", w.Spot, false);
                foreach (int s in new[] { -1, 1 }) { var g = new GameObject("Kanat"); g.transform.SetParent(o.transform, false); g.transform.SetPositionAndRotation(w.Hinge(s), Quaternion.Euler(0, w.Yaw(s), 0)); MeshKitUnity.Combine(w.Sash(s), g.transform, true, .004f); o.leaves.Add(new Leaf { T = g.transform, Yaw = w.Yaw(s), Swing = w.Swing(s) }); }
            }
        }
        static Openable Create(Job j, string name, OpenSpot s, bool door)
        {
            var g = new GameObject(name); g.transform.SetParent(j.transform, false); var o = g.AddComponent<Openable>(); o.job = j; o.Spot = s; o.Door = door; j.Openables.Add(o); j.OpenSpots.Add(s); return o;
        }

        void Panel(DoorSpec d)
        {
            var g = new GameObject("Kanat") { layer = Layers.World }; g.transform.SetParent(transform, false); g.transform.SetPositionAndRotation(d.Hinge, Quaternion.Euler(0, d.Yaw, 0)); float w = d.Width, h = d.Height; var c = new Color(.18f, .3f, .27f); var k = new List<Box>();
            k.Add(new Box(new Vector3(w / 2, .2f, 0), new Vector3(w, .38f, .045f), Mat.Metal, c, Solid.Visual)); k.Add(new Box(new Vector3(w / 2, h - .06f, 0), new Vector3(w, .1f, .045f), Mat.Metal, c, Solid.Visual)); foreach (float x in new[] { .035f, w - .035f }) k.Add(new Box(new Vector3(x, h / 2, 0), new Vector3(.07f, h - .02f, .05f), Mat.Metal, c, Solid.Visual));
            k.Add(new Box(new Vector3(w / 2, h / 2 + .13f, 0), new Vector3(w - .12f, h - .5f, .012f), Mat.Glass, new Color(.75f, .9f, .88f), Solid.Visual)); for (int i = 1; i < 4; i++) k.Add(new Box(new Vector3(w * i / 4, h / 2 + .13f, .015f), new Vector3(.015f, h - .5f, .015f), Mat.Metal, c, Solid.Visual)); foreach (float z in new[] { -.05f, .05f }) k.Add(new Box(new Vector3(w - .1f, 1.05f, z), new Vector3(.03f, .3f, .05f), Mat.Metal, new Color(.8f, .7f, .4f), Solid.Visual)); MeshKitUnity.Combine(k, g.transform, true, .006f);
            var b = g.AddComponent<BoxCollider>(); b.center = new Vector3(w / 2, h / 2, 0); b.size = new Vector3(w, h - .03f, .05f); var r = g.AddComponent<Rigidbody>(); r.isKinematic = true; leaves.Add(new Leaf { T = g.transform, Body = r, Yaw = d.Yaw, Swing = d.OpenYaw, Size = new Vector3(w, h, .05f) });
        }

        public string Name { get { return Door ? L.T("Kapı", "Door") : L.T("Pencere", "Window"); } }
        public string Verb { get { return Open ? L.T("kapat", "close") : L.T("aç", "open"); } }

        public void Toggle()
        {
            if (Door)
            {   // Kanatların döndüğü yerde eşya varsa kapı oynamaz
                float w = leaves[0].Size.x; if (Physics.CheckBox(new Vector3(Spot.C.x, 1.1f, Spot.C.z - w / 2), new Vector3(Spot.Half.x + .1f, 1, w / 2 + .05f), Quaternion.identity, 1 << Layers.Item)) { job.Say(L.T("Kapının önünde eşya var, önce onu çek.", "An item is in the way of the door. Move it first."), true); return; }
            }
            Open = !Open; jam = 0; told = false; Sfx.Play(Open ? "latch" : "creak", Spot.C, Door ? .6f : .4f, Door ? .8f : 1.25f); if (Open) Sfx.Play("creak", Spot.C, Door ? .5f : .25f, Door ? .85f : 1.4f);
        }

        void FixedUpdate()
        {
            float goal = Open ? 1 : 0; if (open == goal) return; float dt = Time.fixedDeltaTime, next = Mathf.MoveTowards(open, goal, dt * (Door ? 1.1f : 1.7f));
            if (Door && Blocked(next, dt))
            {   // Aradaki kişi kenara çekilir; yine de yer açılmazsa kapı geri döner
                if ((jam += dt) > 1.5f) { jam = 0; Open = !Open; if (!told) { told = true; job.Say(L.T("Kapı bir yere takıldı.", "The door is blocked."), true); } } return;
            }
            jam = 0; open = next; float k = Mathf.SmoothStep(0, 1, open); foreach (var l in leaves) { var q = Quaternion.Euler(0, l.Yaw + l.Swing * k, 0); if (l.Body) l.Body.MoveRotation(q); else l.T.rotation = q; }
            if (open == 0) Sfx.Play("latch", Spot.C, Door ? .8f : .45f, Door ? .65f : 1.1f);
        }

        /// Kanadın bir sonraki yerinde biri ya da bir eşya var mı; kişiyi kapıdan uzağa yürütür.
        bool Blocked(float at, float dt)
        {
            bool hit = false; Person moved = null; float k = Mathf.SmoothStep(0, 1, at);
            foreach (var l in leaves)
            {
                var q = Quaternion.Euler(0, l.Yaw + l.Swing * k, 0); int n = Physics.OverlapBoxNonAlloc(l.T.position + q * new Vector3(l.Size.x / 2, l.Size.y / 2, 0), new Vector3(l.Size.x / 2, l.Size.y / 2 - .05f, .04f), near, q, 1 << Layers.Person | 1 << Layers.Item);
                for (int i = 0; i < n; i++) { hit = true; var p = near[i].GetComponent<Person>(); if (p && p != moved) { moved = p; p.Cc.Move(new Vector3(0, 0, (p.FeetNow.z > Spot.C.z ? 1 : -1) * 1.6f * dt)); } }
            }
            return hit;
        }
    }
}
