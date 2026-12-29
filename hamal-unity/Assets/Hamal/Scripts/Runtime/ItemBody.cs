using Hamal.Core;
using UnityEngine;

namespace Hamal
{
    /// Gerçek katı cisim olan eşya: çarpma, sürtünme, devrilme fizik motorundan gelir.
    public sealed class ItemBody : MonoBehaviour
    {
        public ItemDef Def; public Rigidbody Body; public Collider Col; public float Condition = 1; public int Carriers; public bool Delivered, Broken; /// Ek görev eşyası; Open olana dek tutulamaz
        public bool Extra, Open; public Spot Goal; public float LastHit = -9;
        Job job; float born, scrape, slump; bool cut; Vector3 vel, spin, safe; bool rested;

        public static ItemBody Create(Job job, ItemDef d, Vector3 pos, float yaw)
        {
            var g = new GameObject(d.Id) { layer = Layers.Item }; g.transform.SetParent(job.transform, false); g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            ArtKit.Item(d, g.transform, .012f);
            var i = g.AddComponent<ItemBody>(); i.job = job; i.Def = d; i.born = Time.time;
            var c = g.AddComponent<BoxCollider>(); c.size = d.Size; c.contactOffset = .008f; Compat.Slick(c); i.Col = c;
            var b = g.AddComponent<Rigidbody>(); b.mass = d.Mass; b.interpolation = RigidbodyInterpolation.Interpolate; b.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; b.maxAngularVelocity = 7; b.solverIterations = 14; b.solverVelocityIterations = 4; Compat.Damping(b, .05f, .4f); i.Body = b;
            return i;
        }

        void FixedUpdate()
        {
            vel = Compat.Vel(Body); spin = Body.angularVelocity; // çarpmadan önceki hız: çarpışma olayı geldiğinde hız çoktan değişmiştir
            if (Carriers == 0 && !Body.isKinematic) { if (vel.sqrMagnitude < .001f && transform.position.y > -.5f) { safe = transform.position; rested = true; } else if (transform.position.y < -4 && rested) { Compat.Halt(Body); Body.position = safe + Vector3.up * .1f; Body.rotation = Quaternion.identity; } } // dünyanın dışına düşen eşya son durduğu yere döner
            if (!Delivered) Hurt(DamageRules.Tilt(Def, transform.up.y, Time.fixedDeltaTime), transform.position, false);
        }

        void OnCollisionEnter(Collision c)
        {
            if (Time.time - born < 1.5f || Delivered || c.collider.gameObject.layer == Layers.Person) return;
            var p = c.GetContact(0); float speed = c.rigidbody ? Mathf.Abs(Vector3.Dot(c.relativeVelocity, p.normal)) : 0; var mid = Body.worldCenterOfMass;
            for (int i = 0; i < c.contactCount; i++) { var k = c.GetContact(i); float s = LoadMath.Approach(vel, spin, k.point - mid, k.normal); if (s > speed) { speed = s; p = k; } } // dönerken duvara vuran uç da sayılır
            if (speed < .25f) return;
            var prop = c.collider.GetComponentInParent<Prop>(); if (prop) { prop.Hit(speed); if (prop.Soft) return; }
            Sfx.Play(Def.Room == Room.Kitchen || Def.Room == Room.Bath ? "clang" : "thud", p.point, Mathf.Clamp01(speed / 3), Mathf.Lerp(1.25f, .7f, Def.Mass / 100));
            if (Carriers == 0 && speed > 1.3f && p.normal.y > .5f) job.Dropped(this);
            float loss = Mathf.Min(Condition, DamageRules.Hit(Def, speed, Mathf.Abs(Vector3.Dot(transform.forward, p.normal)), job.Save.Softness)); bool wall = false;
            Hurt(loss, p.point, true); if (loss > .004f) Crush(p.point, p.normal, loss);
            if (c.collider.gameObject.layer == Layers.World && Mathf.Abs(p.normal.y) < .5f) { wall = DamageRules.WallHit(speed, Def.Mass); if (wall) { job.Bumps++; if (!c.collider.GetComponent<Furniture>()) Fx.Scuff(p.point, p.normal, job.transform); } }
            if (c.collider.gameObject.layer == Layers.World) job.Touched(this, p.point, p.normal, loss, wall);
        }

        void OnCollisionStay(Collision c)
        {
            if (Carriers == 0 || Time.time < scrape || c.relativeVelocity.magnitude < .3f) return; var p = c.GetContact(0);
            scrape = Time.time + .34f; Sfx.Play("scrape", p.point, .18f, Random.Range(.8f, 1.1f)); if (c.collider.gameObject.layer == Layers.World) job.Touched(this, p.point, p.normal, 0, false);
        }

        /// Darbe yerinde ağı ezer. Karton çok, ahşap ve metal az çöker; kumaş eski hâline döner.
        void Crush(Vector3 at, Vector3 normal, float loss)
        {
            bool card = Def.Id == "box" || Def.Id == "books", soft = Def.Id == "mattress" || Def.Id == "sofa" || Def.Id == "armchair" || Def.Id == "pouf" || Def.Id == "lounge"; if (soft) return;
            Vector3 local = transform.InverseTransformPoint(at), push = transform.InverseTransformDirection(normal), centre = -local.normalized; push = (push + centre * .6f).normalized; float radius = card ? .2f + loss * .3f : .1f + loss * .14f, depth = card ? .03f + loss * .2f : .006f + loss * .06f, add = card ? Mathf.Min(loss * .8f, .5f - slump) : 0; slump += add; int seed = Random.Range(1, 9999);
            foreach (var f in GetComponentsInChildren<MeshFilter>())
            {
                var r = f.GetComponent<MeshRenderer>(); if (r.sharedMaterial == Mats.Get(Mat.Glass, true) || r.sharedMaterial == Mats.Get(Mat.Glow, true)) continue; var m = f.sharedMesh; var v = new System.Collections.Generic.List<Vector3>(); m.GetVertices(v); var n = new System.Collections.Generic.List<Vector3>(); m.GetNormals(n); var t = new System.Collections.Generic.List<int>(m.triangles); var c = new System.Collections.Generic.List<Color>(); m.GetColors(c);
                if (!cut && !Def.Art) Dent.Subdivide(v, n, c, t, card ? .035f : .07f); var was = v.ToArray(); if (add > .002f) Dent.Slump(v, Def.Size / 2, add, seed); Dent.Hit(v, local, push, radius, depth, seed); var fresh = n.ToArray(); Dent.Normals(v, fresh, t);
                for (int i = 0; i < v.Count; i++) { float moved = (v[i] - was[i]).magnitude; if (moved < .0015f) continue; n[i] = fresh[i]; if (c.Count > 0) c[i] *= 1 - Mathf.Clamp01(moved / .12f) * .22f; }
                if (!f.GetComponent<MeshOwner>()) f.gameObject.AddComponent<MeshOwner>().Copy(f); m = f.sharedMesh; m.SetVertices(v); m.SetNormals(n); if (c.Count > 0) m.SetColors(c); m.SetTriangles(t, 0); if (Def.Art) m.RecalculateTangents(); else MeshKitUnity.Tangents(m, n); m.RecalculateBounds();
            }
            cut = true;
        }

        public void Hurt(float loss, Vector3 at, bool hit)
        {
            if (loss <= 0) return; Condition = Mathf.Max(0, Condition - loss); if (!hit) return;
            LastHit = Time.time; Fx.Chips(at, Def.Mass); if (Condition < .75f) Sfx.Play("crack", at, .5f, 1);
            if (!Broken && DamageRules.Shatters(Def, loss, Condition)) { Broken = true; Condition = 0; Fx.Glass(at); Sfx.Play("glass", at, 1, 1); job.Say(L.T(Def.Name + " kırıldı!", Def.Name + " shattered!"), true); }
        }
    }

    /// Kırılabilir dekor ve kedi için ortak tepki.
    public sealed class Prop : MonoBehaviour
    {
        public bool Soft; public System.Action<float> OnHit; public void Hit(float speed) { if (OnHit != null) OnHit(speed); }
    }
}
