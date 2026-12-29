using UnityEngine;

namespace Hamal.Core
{
    /// Bir kolun yaptığı iş. Down: yanda serbest sallanır.
    public enum Gesture { Down, /* el belde */ Hip, /* el boyunda */ Neck, /* el ağızda */ Mouth, /* göğse çekilmiş, gergin */ Chest, /* avuç kalpte */ Heart, /* eller önde kavuşuk */ Clasp, /* kol uzanır, parmak gösterir */ Point, /* açık avuçla buyur eder */ Palm, /* bardak uzatır */ Offer, /* tabak uzatır */ Plate, /* sarılır */ Hug, /* kapıyı tutar */ Door, /* iki elle iter */ Push, /* el dizde, eğilirken */ Knee, /* eşyaya dokunur */ Touch, /* el sallar */ Wave, /* kollar yana açılır: "bu ne?" */ Shrug }

    /// Ev sahibinin beden dili: ne istediğini yazar, BodyPose yumuşak geçişle uygular.
    public sealed class Acting
    {
        public readonly Gesture[] Hand = new Gesture[2]; /// 0 sol, 1 sağ
        public readonly Vector3[] Aim = new Vector3[2]; /// Gösterilen, tutulan ya da sarılınan yer
        public float Hip; /// Ağırlık hangi bacakta: -1 sol, 1 sağ, 0 iki ayak
        public float Bow, Knee, Slouch; /// Belden eğilme (derece), diz kırma (m), iç çekerken omuz düşmesi 0..1
        public float Line; /// Tek çizgi üstünde yürüyüş 0..1
        public float Tilt, Nod, Shake; /// Baş: yana yatma, öne sallama, iki yana sallama (derece)
        public float Share = 1, Rate = 7; /// Bakışın ne kadarını baş yapar (kalanını gözler), ne hızla döner
        public float Swift = 1; /// El hareketinin hızı
        public void Both(Gesture g) { Hand[0] = Hand[1] = g; }
        public void One(int side, Gesture g, Gesture other = Gesture.Down) { Hand[side] = g; Hand[1 - side] = other; }
    }

    public sealed partial class BodyPose
    {
        public Acting Act; /// null: usta ve çırak, eskisi gibi
        float hipSide, bow, knee, slouch, turnRate, lastYaw; readonly Gesture[] doing = new Gesture[2]; readonly float[] since = { 1, 1 }, took = { 1, 1 }, way = new float[2]; readonly Vector3[] shownAt = new Vector3[2], shownPole = new Vector3[2]; readonly Quaternion[] shownRot = new Quaternion[2]; readonly float[] shownCurl = new float[2], shownIndex = new float[2]; float side, belly, bust, nod, shake, cock; bool fitted;

        /// Elin bedene değeceği yerler modelin kendi ölçüsünden bulunur.
        void Fit_()
        {
            fitted = true; side = belly = bust = .1f; var skip = new bool[D.Bones.Length]; for (int i = 0; i < skip.Length; i++) { string b = D.Bones[i]; skip[i] = b.Contains("arm") || b.Contains("wrist") || b.Contains("finger") || b.Contains("shoulder") || b.Contains("clavicle") || b.Contains("metacarpal"); }
            foreach (var p in D.Parts) { if (p.Name != "suit" && p.Name != "limb") continue; for (int i = 0; i < p.V.Length; i++) { if (skip[p.Bone[i * 4]]) continue; var v = p.V[i]; if (Mathf.Abs(v.y - hipY - .13f) < .035f) { side = Mathf.Max(side, Mathf.Abs(v.x)); if (Mathf.Abs(v.x) < .1f) belly = Mathf.Max(belly, v.z); } if (Mathf.Abs(v.y - shoulderY + .12f) < .05f && Mathf.Abs(v.x) < .12f) bust = Mathf.Max(bust, v.z); } }
        }

        void Act_(float yaw, float speed, float dt, bool snap)
        {
            if (!fitted) Fit_(); float k = snap ? 1 : 1 - Mathf.Exp(-3.2f * dt), q = snap ? 1 : 1 - Mathf.Exp(-4.5f * dt), still = 1 - Mathf.Clamp01(speed / .35f); hipSide = Mathf.Lerp(hipSide, Act.Hip * still, k); bow = Mathf.Lerp(bow, Act.Bow, q); knee = Mathf.Lerp(knee, Act.Knee, q); slouch = Mathf.Lerp(slouch, Act.Slouch, q);
            float t = snap || dt <= 0 ? 0 : Mathf.Abs(Mathf.Repeat(yaw - lastYaw + 180, 360) - 180) / dt; lastYaw = yaw; turnRate = Mathf.Lerp(turnRate, Mathf.Clamp01((t - 20) / 70) * still, snap ? 1 : 1 - Mathf.Exp(-10 * dt));
        }

        /// Avuç ortası ve avucun baktığı yön (eline bir şey koymak için).
        public Vector3 PalmAt(int s, out Vector3 normal) { normal = R[wrist[s]] * restPalm[s]; return Vector3.Lerp(P[wrist[s]], P[fin[s, 6]], .78f) + normal * .026f; }

        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (t * 6 - 15) + 10); }
        static Quaternion Frame(HandHold h) { return Quaternion.LookRotation(Vector3.ProjectOnPlane(h.Fingers, h.Palm).normalized, h.Palm); }

        /// Kolun bu karedeki yeri: jest değişince el eskisinden yenisine yay çizerek gider.
        HandHold Perform(int s, HandHold free, Vector3 shoulder, Vector3 hip, Quaternion hipRot, Quaternion chest, Quaternion rot, Quaternion tilt, float time, float dt, out Vector3 pole)
        {
            float m = s * 2 - 1; Vector3 r = rot * Vector3.right, f = rot * Vector3.forward; var rest = Vector3.down * .75f - f * .55f + r * m * .35f; var from = P[spine0 + 4]; var inv = Quaternion.Inverse(chest);
            if (doing[s] != Act.Hand[s]) { doing[s] = Act.Hand[s]; since[s] = 0; /* yarım kalan jestten sonra el zıplamasın: o anki yerinden başlar */ shownAt[s] = nowAt[s]; shownRot[s] = nowRot[s]; shownCurl[s] = nowCurl[s]; shownIndex[s] = nowIndex[s]; shownPole[s] = nowPole[s]; way[s] = Mathf.Lerp(.75f, 1.1f, .5f + .5f * Mathf.Sin(time * 5.3f + s)); took[s] = (doing[s] == Gesture.Mouth || doing[s] == Gesture.Chest ? .3f : doing[s] == Gesture.Down ? .8f : .62f) * way[s] / Mathf.Max(.2f, Act.Swift); }
            since[s] += dt; pole = rest; var h = doing[s] == Gesture.Down ? free : Goal(s, doing[s], Act.Aim[s], shoulder, hip, hipRot, chest, rot, tilt, time, ref pole); float k = Ease(since[s] / took[s]); var to = Frame(h);
            if (k < 1 && shownAt[s].sqrMagnitude > 0)
            {   // Bedenin içinden geçmesin diye yana ve öne açılarak gider
                var a = from + chest * shownAt[s]; float go = (h.Pos - a).magnitude, arc = 4 * k * (1 - k); var q = Quaternion.Slerp(chest * shownRot[s], to, k); h.Pos = Vector3.Lerp(a, h.Pos, k) + (r * m * .16f + f * .2f) * arc * Mathf.Min(go, .5f); h.Palm = q * Vector3.up; h.Fingers = q * Vector3.forward; h.Curl = Mathf.Lerp(shownCurl[s], h.Curl, k); h.Index = Mathf.Lerp(shownIndex[s], h.Index, k); pole = Vector3.Lerp(chest * shownPole[s], pole, k);
            }
            nowAt[s] = inv * (h.Pos - from); nowRot[s] = inv * Frame(h); nowCurl[s] = h.Curl; nowIndex[s] = h.Index; nowPole[s] = inv * pole; return h;
        }
        readonly Vector3[] nowAt = new Vector3[2], nowPole = new Vector3[2]; readonly Quaternion[] nowRot = new Quaternion[2]; readonly float[] nowCurl = new float[2], nowIndex = new float[2];

        HandHold Goal(int s, Gesture g, Vector3 aim, Vector3 shoulder, Vector3 hip, Quaternion hipRot, Quaternion chest, Quaternion rot, Quaternion tilt, float time, ref Vector3 pole)
        {
            float m = s * 2 - 1, arm = armL + foreL, live = Mathf.Sin(time * 1.3f + s * 2) * .004f; Vector3 r = rot * Vector3.right, f = rot * Vector3.forward, u = Vector3.up, d = aim - shoulder; d = d.sqrMagnitude < .01f ? f : d; float far = d.magnitude; d = d / far; var h = new HandHold { Curl = .3f }; var J = D.Joint;
            // Kol bedenin içinden geçip arkayı göstermez
            var dl = Quaternion.Inverse(rot) * d; if (dl.x * m < -.55f) dl.x = -.55f * m; if (dl.z < -.2f) dl.z = -.2f; var dir = (rot * dl).normalized; Vector3 c = P[spine0 + 4]; float chestY = shoulderY - J[spine0 + 4].y;
            switch (g)
            {
                case Gesture.Hip: h.Pos = hip + hipRot * new Vector3(m * (side + .006f), .125f + live, .025f); h.Palm = hipRot * new Vector3(-m, -.12f, -.1f).normalized; h.Fingers = hipRot * new Vector3(-m * .12f, -.42f, .9f).normalized; h.Curl = .22f; pole = r * m - f * .42f - u * .05f; break;
                case Gesture.Neck: h.Pos = P[neck0] + chest * new Vector3(m * .062f, .045f + live * 2, -.028f); h.Palm = chest * new Vector3(-m * .85f, -.1f, .45f).normalized; h.Fingers = chest * new Vector3(-m * .35f, .4f, -.85f).normalized; h.Curl = .34f; pole = r * m * .8f + f * .45f - u * 1.1f; break;
                case Gesture.Mouth: h.Pos = P[head] + tilt * ((J[eye[0]] + J[eye[1]]) / 2 - J[head] + new Vector3(m * .012f, -.068f, .045f)); h.Palm = tilt * new Vector3(0, -.1f, -1).normalized; h.Fingers = tilt * new Vector3(-m * .75f, .65f, 0).normalized; h.Curl = .16f; pole = -u * .9f + r * m * .35f + f * .1f; break;
                case Gesture.Chest: h.Pos = c + chest * new Vector3(m * .075f, chestY - .1f + live, bust + .06f); h.Palm = chest * new Vector3(-m * .55f, -.1f, -.8f).normalized; h.Fingers = chest * new Vector3(-m * .45f, .85f, .1f).normalized; h.Curl = .75f; pole = -u * .8f + r * m * .5f; break;
                case Gesture.Heart: h.Pos = c + chest * new Vector3(-m * .035f, chestY - .1f + live, bust + .028f); h.Palm = -(chest * Vector3.forward); h.Fingers = chest * new Vector3(-m, .32f, 0).normalized; h.Curl = .1f; pole = -u * .75f + r * m * .65f; break;
                case Gesture.Clasp: h.Pos = hip + hipRot * new Vector3(m * .022f, .12f + (s == 0 ? .012f : -.012f), belly + .05f + (s == 0 ? .032f : 0)); h.Palm = hipRot * new Vector3(-m * .12f, .1f, -1).normalized; h.Fingers = hipRot * new Vector3(-m, -.3f, 0).normalized; h.Curl = .38f; pole = -u * .7f + r * m * .6f - f * .3f; break;
                case Gesture.Point: h.Pos = shoulder + dir * (arm * .93f + .08f); h.Fingers = dir; h.Palm = Vector3.ProjectOnPlane(-u - r * m * .35f, dir).normalized; h.Curl = .95f; h.Index = 1; pole = -u * .8f + r * m * .4f; break;
                case Gesture.Palm: h.Pos = shoulder + Vector3.Lerp(dir, -u, .16f).normalized * (arm * .82f + .08f); h.Fingers = (dir + r * m * .12f).normalized; h.Palm = Vector3.ProjectOnPlane(u - r * m * .45f, h.Fingers).normalized; h.Curl = .14f; pole = -u * .85f - f * .3f + r * m * .2f; break;
                case Gesture.Offer: h.Pos = shoulder + Vector3.ProjectOnPlane(dir, u).normalized * Mathf.Min(.44f, Mathf.Max(.25f, far - .3f)) - u * .2f; h.Fingers = Vector3.ProjectOnPlane(dir - r * m * .5f, u).normalized; h.Palm = Vector3.ProjectOnPlane(-r * m + f * .3f, h.Fingers).normalized; h.Curl = .5f; pole = -u * .8f + r * m * .35f; break;
                case Gesture.Plate: h.Pos = shoulder + Vector3.ProjectOnPlane(dir - r * m * .2f, u).normalized * Mathf.Min(.42f, Mathf.Max(.25f, far - .32f)) - u * .26f; h.Fingers = Vector3.ProjectOnPlane(dir, u).normalized; h.Palm = u; h.Curl = .12f; pole = -u * .8f + r * m * .35f; break;
                case Gesture.Hug: { var to = Vector3.ProjectOnPlane(aim - hip, u); to = to.sqrMagnitude < .001f ? f : to.normalized; var rr = Vector3.Cross(u, to); h.Pos = new Vector3(aim.x, 0, aim.z) + to * .13f + rr * (m * .055f) + u * (aim.y + (s == 1 ? .06f : -.12f) + live * 2); h.Palm = -to; h.Fingers = (-rr * m + u * (s == 1 ? .25f : .1f)).normalized; h.Curl = .16f; pole = rr * m - u * .45f; break; }
                case Gesture.Door: h.Pos = aim; h.Palm = (r * m * .25f + Vector3.ProjectOnPlane(dir, u).normalized).normalized; h.Fingers = Vector3.ProjectOnPlane(u + r * -m * .3f, h.Palm).normalized; h.Curl = .3f; pole = -u * .7f + r * m * .6f; break;
                case Gesture.Push: { var to = Vector3.ProjectOnPlane(aim - hip, u).normalized; h.Pos = shoulder + to * Mathf.Min(arm * .82f, Mathf.Max(.25f, Vector3.Dot(aim - shoulder, to))); h.Pos.y = Mathf.Min(shoulder.y - .08f, aim.y); h.Palm = to; h.Fingers = (u - r * m * .2f).normalized; h.Curl = .1f; pole = -u * .6f + r * m * .7f; break; }
                case Gesture.Knee: { var a = P[thigh[s]]; var b = P[shin[s]]; h.Pos = Vector3.Lerp(a, b, .8f) + f * .075f + u * .045f; h.Palm = (-u * .6f - f * .8f).normalized; h.Fingers = (-u * .75f + f * .5f - r * m * .15f).normalized; h.Curl = .32f; pole = r * m * .9f - f * .3f; break; }
                case Gesture.Touch: h.Pos = shoulder + d * Mathf.Min(far, arm * .92f); h.Fingers = d; h.Palm = Vector3.ProjectOnPlane(-u, d).normalized; h.Curl = .22f; pole = -u * .6f + r * m * .6f; break;
                case Gesture.Wave: h.Pos = shoulder + r * (m * (.17f + Mathf.Sin(time * 9) * .05f)) + u * .16f + f * .24f; h.Palm = f; h.Fingers = (u + r * m * Mathf.Sin(time * 9) * .28f).normalized; h.Curl = .1f; pole = -u * .9f + r * m * .45f; break;
                case Gesture.Shrug: h.Pos = shoulder + r * (m * .2f) + f * .33f - u * .27f; h.Fingers = (f * .7f + r * m * .7f).normalized; h.Palm = Vector3.ProjectOnPlane(u - r * m * .2f, h.Fingers).normalized; h.Curl = .14f; pole = -u * .8f - f * .3f + r * m * .2f; break;
            }
            return h;
        }
    }
}
