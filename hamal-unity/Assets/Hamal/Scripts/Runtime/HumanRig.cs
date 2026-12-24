using Hamal.Core;
using UnityEngine;

namespace Hamal
{
    /// Kodla üretilen eklemli insan. Eller eşyadaki gerçek tutuş noktalarına, ayaklar basamaklara ters kinematikle uzanır.
    public sealed class HumanRig : MonoBehaviour
    {
        Transform hips, chest, head; readonly Transform[] up = new Transform[4], low = new Transform[4], tip = new Transform[4];
        readonly Vector3[] foot = new Vector3[2]; float phase, lean, crouch; Renderer[] rends;
        const float Thigh = .44f, Shin = .44f, Arm = .3f, Fore = .29f;
        public Vector3 HeadPos { get { return head.position; } }

        public void Build(Color shirt, Color trousers, Color skin, Color hair, bool cap)
        {
            Color boot = new Color(.16f, .12f, .09f), glove = new Color(.85f, .6f, .2f);
            var k = new MeshKit(); k.Tube(new Vector3(-.09f, 0, 0), new Vector3(.09f, 0, 0), .125f, .125f, trousers); k.Box(new Vector3(0, .1f, 0), new Vector3(.36f, .05f, .25f), Quaternion.identity, boot, .015f); hips = k.Object("Kalça", transform, Mats.Get(Mat.Fabric, true)).transform;
            k = new MeshKit(); k.Tube(new Vector3(0, .12f, 0), new Vector3(0, .36f, .01f), .15f, .185f, shirt, 16); k.Tube(new Vector3(-.15f, .42f, 0), new Vector3(.15f, .42f, 0), .095f, .095f, shirt); k.Tube(new Vector3(0, .45f, 0), new Vector3(0, .58f, .01f), .06f, .055f, skin);
            foreach (int s in new[] { -1, 1 }) k.Box(new Vector3(s * .1f, .3f, 0), new Vector3(.045f, .42f, .385f), Quaternion.identity, trousers, .015f); chest = k.Object("Gövde", transform, Mats.Get(Mat.Fabric, true)).transform;
            k = new MeshKit(); k.Sphere(new Vector3(0, .1f, 0), new Vector3(.095f, .125f, .11f), skin, 20); k.Sphere(new Vector3(0, .03f, .035f), new Vector3(.07f, .06f, .075f), skin, 14); k.Sphere(new Vector3(0, .085f, .115f), new Vector3(.018f, .028f, .025f), skin, 8); k.Sphere(new Vector3(0, .15f, -.018f), new Vector3(.104f, .1f, .108f), hair, 18);
            foreach (int s in new[] { -1, 1 }) { k.Sphere(new Vector3(s * .095f, .09f, 0), new Vector3(.015f, .032f, .022f), skin, 8); k.Sphere(new Vector3(s * .036f, .115f, .092f), Vector3.one * .017f, Color.white, 8); k.Sphere(new Vector3(s * .036f, .115f, .104f), Vector3.one * .008f, Color.black, 8); k.Box(new Vector3(s * .037f, .143f, .102f), new Vector3(.04f, .009f, .012f), Quaternion.identity, hair, .002f); }
            k.Box(new Vector3(0, .052f, .113f), new Vector3(.06f, .014f, .014f), Quaternion.identity, hair, .004f);
            if (cap) { k.Sphere(new Vector3(0, .165f, 0), new Vector3(.112f, .085f, .12f), glove, 18); k.Box(new Vector3(0, .165f, .13f), new Vector3(.15f, .014f, .11f), Quaternion.Euler(8, 0, 0), glove, .005f); }
            head = k.Object("Baş", transform, Mats.Get(Mat.Rubber, true)).transform;
            for (int i = 0; i < 4; i++)
            {
                bool leg = i > 1; k = new MeshKit(); k.Tube(Vector3.zero, Vector3.forward * (leg ? Thigh : Arm), leg ? .085f : .058f, leg ? .062f : .047f, leg ? trousers : shirt); up[i] = k.Object("Üst " + i, transform, Mats.Get(Mat.Fabric, true)).transform;
                k = new MeshKit(); k.Tube(Vector3.zero, Vector3.forward * (leg ? Shin : Fore), leg ? .06f : .044f, leg ? .048f : .034f, leg ? trousers : skin); low[i] = k.Object("Alt " + i, transform, Mats.Get(Mat.Fabric, true)).transform;
                k = new MeshKit(); if (leg) k.Box(new Vector3(0, -.005f, .05f), new Vector3(.1f, .1f, .28f), Quaternion.identity, boot, .03f); else { k.Box(new Vector3(0, 0, .05f), new Vector3(.085f, .045f, .11f), Quaternion.identity, glove, .018f); k.Tube(new Vector3(0, .02f, .02f), new Vector3(0, .05f, .06f), .016f, .013f, glove, 8); }
                tip[i] = k.Object("Uç " + i, transform, Mats.Get(Mat.Rubber, true)).transform;
            }
            rends = GetComponentsInChildren<Renderer>();
        }

        /// Birinci şahısta yalnızca kollar görünür; gövdenin gölgesi kalır.
        public void FirstPerson(bool on)
        {
            foreach (var r in rends) { bool arm = r.transform == low[0] || r.transform == low[1] || r.transform == tip[0] || r.transform == tip[1]; r.shadowCastingMode = on && !arm ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On; }
        }

        /// feet: ayak zemini, speed: ileri hız, load: 0..1 zorlanma, hands: null ise kollar sallanır.
        public void Pose(Vector3 feet, float yaw, Vector3 vel, float load, float tired, Vector3[] hands, Vector3 lookAt, float dt)
        {
            var rot = Quaternion.Euler(0, yaw, 0); Vector3 f = rot * Vector3.forward, r = rot * Vector3.right; float speed = new Vector2(vel.x, vel.z).magnitude;
            phase += speed * dt * (speed > 2.4f ? 3.9f : 4.6f); float walk = Mathf.Clamp01(speed / .6f), want = 0;
            if (hands != null) want = Mathf.Clamp((1.02f - ((hands[0].y + hands[1].y) / 2 - feet.y)) * .42f, 0, .34f) + load * .05f;
            crouch = Mathf.Lerp(crouch, want, 1 - Mathf.Exp(-9 * dt)); lean = Mathf.Lerp(lean, hands != null ? -5 + load * 17 + crouch * 60 : speed * 3, 1 - Mathf.Exp(-7 * dt));
            float bob = Mathf.Abs(Mathf.Sin(phase)) * .025f * walk, shake = tired > .7f ? Mathf.Sin(Time.time * 38) * .004f * (tired - .7f) / .3f : 0, breathe = Mathf.Sin(Time.time * (1.6f + tired * 3)) * .005f;
            var hip = feet + Vector3.up * (.9f - crouch + bob) - f * crouch * .3f + r * (Mathf.Sin(phase) * .018f * walk + shake);
            hips.SetPositionAndRotation(hip, rot * Quaternion.Euler(lean * .3f, Mathf.Sin(phase) * 6 * walk, 0));
            var body = rot * Quaternion.Euler(lean, -Mathf.Sin(phase) * 5 * walk, 0); chest.SetPositionAndRotation(hip + Vector3.up * breathe, body); chest.localScale = Vector3.one * (1 + breathe);
            var neck = hip + body * new Vector3(0, .58f, .015f); var dir = lookAt - neck; var look = dir.sqrMagnitude > .04f ? Quaternion.RotateTowards(rot, Quaternion.LookRotation(dir), 55) : rot; head.position = neck; head.rotation = Quaternion.Slerp(head.rotation, look, 1 - Mathf.Exp(-8 * dt));
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1, p = phase + i * Mathf.PI; var travel = speed > .05f ? new Vector3(vel.x, 0, vel.z) / speed : f;
                var ft = feet + r * s * .1f + travel * Mathf.Cos(p) * .27f * walk * Mathf.Clamp(speed / 1.6f, .45f, 1.3f); RaycastHit h;
                ft.y = Physics.Raycast(new Vector3(ft.x, feet.y + .55f, ft.z), Vector3.down, out h, 1.1f, 1 << Layers.World) ? h.point.y : feet.y; ft.y += .055f + Mathf.Max(0, -Mathf.Sin(p)) * .13f * walk;
                foot[i] = Vector3.Lerp(foot[i], ft, (foot[i] - ft).sqrMagnitude > 1 ? 1 : 1 - Mathf.Exp(-22 * dt));
                Limb(2 + i, hip + r * s * .1f, foot[i], Thigh, Shin, f, rot);
                var sh = hip + body * new Vector3(s * .22f, .42f, 0); Vector3 hd = hands != null ? hands[i] : sh + Vector3.down * .52f + f * (.06f + Mathf.Sin(p) * .2f * walk) + r * s * .05f;
                Limb(i, sh, hd, Arm, Fore, -f - Vector3.up * .5f + r * s * .7f, hands != null ? Quaternion.LookRotation(f, -r * s) : Quaternion.LookRotation(Vector3.down + f * .2f, r * s));
            }
        }

        void Limb(int i, Vector3 a, Vector3 b, float l1, float l2, Vector3 pole, Quaternion end)
        {
            var d = b - a; float len = Mathf.Clamp(d.magnitude, .08f, l1 + l2 - .002f); d = d.sqrMagnitude < 1e-5f ? Vector3.down : d.normalized; b = a + d * len;
            float x = (l1 * l1 - l2 * l2 + len * len) / (2 * len), h = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x)); var side = Vector3.ProjectOnPlane(pole, d).normalized; var mid = a + d * x + side * h;
            up[i].SetPositionAndRotation(a, Quaternion.LookRotation(mid - a, side)); low[i].SetPositionAndRotation(mid, Quaternion.LookRotation(b - mid, side)); tip[i].SetPositionAndRotation(b, end);
        }
    }
}
