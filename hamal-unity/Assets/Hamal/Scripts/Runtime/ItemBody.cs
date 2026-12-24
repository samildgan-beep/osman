using Hamal.Core;
using UnityEngine;

namespace Hamal
{
    /// Gerçek katı cisim olan eşya: çarpma, sürtünme, devrilme fizik motorundan gelir.
    public sealed class ItemBody : MonoBehaviour
    {
        public ItemDef Def; public Rigidbody Body; public Collider Col; public float Condition = 1; public int Carriers; public bool Delivered, Broken; public Spot Goal; public float LastHit = -9;
        Job job; float born, scrape;

        public static ItemBody Create(Job job, ItemDef d, Vector3 pos, float yaw)
        {
            var g = new GameObject(d.Id) { layer = Layers.Item }; g.transform.SetParent(job.transform, false); g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            MeshKitUnity.Combine(ItemCatalog.Model(d), g.transform, true, .012f);
            var i = g.AddComponent<ItemBody>(); i.job = job; i.Def = d; i.born = Time.time;
            var c = g.AddComponent<BoxCollider>(); c.size = d.Size; c.contactOffset = .008f; Compat.Slick(c); i.Col = c;
            var b = g.AddComponent<Rigidbody>(); b.mass = d.Mass; b.interpolation = RigidbodyInterpolation.Interpolate; b.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; b.maxAngularVelocity = 7; b.solverIterations = 14; b.solverVelocityIterations = 4; Compat.Damping(b, .05f, .4f); i.Body = b;
            return i;
        }

        void FixedUpdate()
        {
            if (!Delivered) Hurt(DamageRules.Tilt(Def, transform.up.y, Time.fixedDeltaTime), transform.position, false);
        }

        void OnCollisionEnter(Collision c)
        {
            if (Time.time - born < 1.5f || Delivered || c.collider.gameObject.layer == Layers.Person) return;
            var p = c.GetContact(0); float speed = Mathf.Abs(Vector3.Dot(c.relativeVelocity, p.normal)); if (speed < .25f) return;
            var prop = c.collider.GetComponentInParent<Prop>(); if (prop) { prop.Hit(speed); if (prop.Soft) return; }
            Sfx.Play(Def.Room == Room.Kitchen || Def.Room == Room.Bath ? "clang" : "thud", p.point, Mathf.Clamp01(speed / 3), Mathf.Lerp(1.25f, .7f, Def.Mass / 100));
            Hurt(DamageRules.Hit(Def, speed, Mathf.Abs(Vector3.Dot(transform.forward, p.normal)), job.Save.Softness), p.point, true);
            if (c.collider.gameObject.layer == Layers.World && Mathf.Abs(p.normal.y) < .5f) { int cost = DamageRules.WallCost(speed, Def.Mass); if (cost > 0) { job.BuildingDamage(cost, p.point); Fx.Scuff(p.point, p.normal, job.transform); } }
        }

        void OnCollisionStay(Collision c)
        {
            if (Carriers == 0 || Time.time < scrape || c.relativeVelocity.magnitude < .35f) return;
            scrape = Time.time + .34f; Sfx.Play("scrape", c.GetContact(0).point, .25f, Random.Range(.8f, 1.1f));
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
