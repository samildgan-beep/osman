using System.IO;
using UnityEngine;

namespace Hamal.Core
{
    /// Hazır insan modelinin (MakeHuman, CC0) iskeleti ve ağları. Dosyaları Tools~/Humans/build.py üretir.
    public sealed class HumanData
    {
        public sealed class Part { public string Name; public Vector3[] V, N; public Vector2[] Uv; public byte[] Bone, Weight; public int[] T; public Vector3[][] Morph; }
        public string[] Bones; public int[] Parent; public Vector3[] Joint; public Part[] Parts;

        public int Index(string bone) { int i = System.Array.IndexOf(Bones, bone); if (i < 0) throw new System.ArgumentException("Kemik yok: " + bone); return i; }

        public static HumanData Load(byte[] file)
        {
            using (var r = new BinaryReader(new MemoryStream(file)))
            {
                if (new string(r.ReadChars(4)) != "HUM1") throw new InvalidDataException("İnsan dosyası değil"); var h = new HumanData(); int n = r.ReadInt32(); h.Bones = new string[n]; h.Parent = new int[n]; h.Joint = new Vector3[n];
                for (int i = 0; i < n; i++) { h.Bones[i] = new string(r.ReadChars(r.ReadByte())); h.Parent[i] = r.ReadInt32(); h.Joint[i] = V3(r); }
                h.Parts = new Part[r.ReadInt32()];
                for (int i = 0; i < h.Parts.Length; i++)
                {
                    var p = h.Parts[i] = new Part { Name = new string(r.ReadChars(r.ReadByte())) }; int v = r.ReadInt32(), t = r.ReadInt32(); p.V = V3(r, v); p.N = V3(r, v); p.Uv = new Vector2[v]; for (int k = 0; k < v; k++) p.Uv[k] = new Vector2(r.ReadSingle(), r.ReadSingle());
                    p.Bone = r.ReadBytes(v * 4); p.Weight = r.ReadBytes(v * 4); p.T = new int[t]; for (int k = 0; k < t; k++) p.T[k] = r.ReadInt32(); p.Morph = new Vector3[r.ReadInt32()][]; for (int k = 0; k < p.Morph.Length; k++) p.Morph[k] = V3(r, v);
                }
                return h;
            }
        }
        static Vector3 V3(BinaryReader r) { float x = r.ReadSingle(), y = r.ReadSingle(); return new Vector3(x, y, r.ReadSingle()); }
        static Vector3[] V3(BinaryReader r, int n) { var a = new Vector3[n]; for (int i = 0; i < n; i++) a[i] = V3(r); return a; }
    }

    /// Bir elin eşyadaki yeri: avuç ortası, avucun baktığı yön ve parmak yönü.
    public struct HandHold
    {
        public Vector3 Pos, Palm, Fingers; public float Curl; /// İşaret parmağı düz, ötekiler kapalı (gösterirken) 0..1
        public float Index;
        public HandHold Turn(Quaternion q, Vector3 move) { return new HandHold { Pos = q * Pos + move, Palm = q * Palm, Fingers = q * Fingers, Curl = Curl, Index = Index }; }
    }

    /// İskeletin duruşu: yürüyüş, eğilme, iki kemikli ters kinematik, kavrama. Unity nesnesi bilmez; sonuç P ve R dizileridir.
    public sealed partial class BodyPose
    {
        public readonly HumanData D; public readonly Vector3[] P; public readonly Quaternion[] R; public float Blink, Strain; /// Bu karede yere basan ayak (0 sol, 1 sağ), yoksa -1
        public int Strike = -1; /// Eller dizde soluklanma: çömelmek yerine belden eğilir
        public bool Stoop; /// Yükü dengelemek için geriye yaslanma (derece; eksi: öne)
        public float Counter; /// Sırtta taşıma: ağırlığı 0..1; açıkken çömelme ve eğilme buradan gelir
        public float Haul, HaulCrouch, HaulLean; float haul;
        /// Boş kalan el (0 sol, 1 sağ): eşyaya uzanmaz, yanda sallanır
        public readonly bool[] Free = new bool[2]; readonly float[] held = { 1, 1 };
        /// Omuz hizası (omuzda taşımada boy farkı için)
        public float ShoulderY { get { return shoulderY; } }
        /// Eşyanın yanından bakmak için başı uzatma: x sağ(+)/sol(-), y yukarı(+)/aşağı(-), -1..1
        public Vector2 Peek;
        public float HipY { get { return hipY; } }
        readonly int root, head, spine0, neck0; readonly int[] eye = new int[2], clav = new int[2], sho = new int[2], arm = new int[2], arm2 = new int[2], fore = new int[2], fore2 = new int[2], wrist = new int[2], thigh = new int[2], shin = new int[2], foot = new int[2], toe = new int[2]; readonly int[,] fin = new int[2, 15]; readonly int[] thigh2 = new int[2], shin2 = new int[2];
        readonly float thighL, shinL, armL, foreL, ankle, hipY, shoulderY; readonly Vector3[] restPalm = new Vector3[2], restFingers = new Vector3[2], restElbow = new Vector3[2]; readonly Vector3[] ankleAt = new Vector3[2]; readonly float[] heel = new float[2];
        float phase, pace, crouch, lean, blinkT = 2, grab, stand; Quaternion look = Quaternion.identity; bool started; Vector3 hipSway, inset; readonly HandHold[] last = new HandHold[2];

        public BodyPose(HumanData d)
        {
            D = d; int n = d.Bones.Length; P = (Vector3[])d.Joint.Clone(); R = new Quaternion[n]; for (int i = 0; i < n; i++) R[i] = Quaternion.identity;
            root = d.Index("root"); head = d.Index("head"); spine0 = d.Index("spine05"); neck0 = d.Index("neck01");
            for (int s = 0; s < 2; s++)   // 0 sol, 1 sağ
            {
                string e = s == 0 ? ".L" : ".R"; eye[s] = d.Index("eye" + e); clav[s] = d.Index("clavicle" + e); sho[s] = d.Index("shoulder01" + e); arm[s] = d.Index("upperarm01" + e); arm2[s] = d.Index("upperarm02" + e); fore[s] = d.Index("lowerarm01" + e); fore2[s] = d.Index("lowerarm02" + e); wrist[s] = d.Index("wrist" + e);
                thigh[s] = d.Index("upperleg01" + e); thigh2[s] = d.Index("upperleg02" + e); shin[s] = d.Index("lowerleg01" + e); shin2[s] = d.Index("lowerleg02" + e); foot[s] = d.Index("foot" + e); toe[s] = d.Index("toe2-1" + e); for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) fin[s, f * 3 + j] = d.Index("finger" + (f + 1) + "-" + (j + 1) + e);
                var J = d.Joint; restFingers[s] = (J[fin[s, 6]] - J[wrist[s]]).normalized; var across = J[fin[s, 3]] - J[fin[s, 12]]; var palm = Vector3.Cross(restFingers[s], across).normalized; if (s == 0) palm = -palm; restPalm[s] = palm; restElbow[s] = Vector3.ProjectOnPlane(J[fore[s]] - (J[arm[s]] + J[wrist[s]]) / 2, J[wrist[s]] - J[arm[s]]).normalized;
                if (restElbow[s].sqrMagnitude < .5f) restElbow[s] = -Vector3.forward;
            }
            var q = d.Joint; thighL = (q[shin[0]] - q[thigh[0]]).magnitude; shinL = (q[foot[0]] - q[shin[0]]).magnitude; armL = (q[fore[0]] - q[arm[0]]).magnitude; foreL = (q[wrist[0]] - q[fore[0]]).magnitude; ankle = q[foot[0]].y; hipY = q[thigh[0]].y; shoulderY = q[arm[0]].y;
        }

        public Vector3 Joint(string bone) { return P[D.Index(bone)]; }

        /// feet: beden zemini. ground: (nokta, üst sınır) → zemin yüksekliği. hands null ise kollar serbest sallanır.
        public void Step(Vector3 feet, float yaw, Vector3 vel, float load, float tired, HandHold[] hands, Vector3 lookAt, System.Func<Vector3, float> ground, float time, float dt)
        {
            var rot = Quaternion.Euler(0, yaw, 0); Vector3 f = rot * Vector3.forward, r = rot * Vector3.right; float speed = Mathf.Sqrt(vel.x * vel.x + vel.z * vel.z), walk = Mathf.Clamp01(speed / .5f); var J = D.Joint; bool snap = !started; started = true; feet += inset; float strut = 0; if (Act != null) { Act_(yaw, speed, dt, snap); strut = Act.Line; }
            // Yürüyüş: topuk basar, ayak düz yerde kalır, topuk kalkar, parmaktan itilir. Evre alınan yola bağlıdır; basan ayak kaymaz.
            pace = snap ? speed : Mathf.Lerp(pace, speed, 1 - Mathf.Exp(-6 * dt)); float run = Mathf.Clamp01((pace - 2.3f) / .9f), duty = Mathf.Lerp(.62f, .44f, run), reach = Mathf.Clamp(.2f + .4f * pace, .24f, .92f) * (1 - .35f * crouch / .5f) * (1 + .035f * Mathf.Sin(time * .83f)), before = phase;
            phase = Mathf.Repeat(phase + speed * dt * duty / reach + turnRate * dt * 1.5f, 1); stand = snap ? 0 : Mathf.Lerp(stand, walk, 1 - Mathf.Exp(-8 * dt)); Strike = stand < .3f || speed < .1f ? -1 : phase < before ? 0 : before < .5f && phase >= .5f ? 1 : -1; var travel = speed > .05f ? new Vector3(vel.x / speed, 0, vel.z / speed) : f; float ahead = Vector3.Dot(travel, f), brisk = Mathf.Clamp01(pace / 1.2f), roll = stand * Mathf.Lerp(.2f, 1, (ahead + 1) / 2) * Mathf.Lerp(.45f, 1, brisk) * (1 - .4f * grab);
            // Elin yüksekliğine göre dizler ve bel paylaşarak eğilir.
            for (int s = 0; s < 2; s++) held[s] = Mathf.MoveTowards(held[s], Free[s] ? 0 : 1, snap ? 1 : dt * 3.5f); bool both = !Free[0] && !Free[1];
            float need = 0; if (hands != null) need = Mathf.Max(0, feet.y + shoulderY - .56f - (both ? Mathf.Min(hands[0].Pos.y, hands[1].Pos.y) : Free[0] ? hands[1].Pos.y : hands[0].Pos.y)); if (need > .3f && both) need += Mathf.Max(0, (hands[1].Pos - hands[0].Pos).magnitude / 2 - .42f) * .9f; float k = snap ? 1 : 1 - Mathf.Exp(-9 * dt); crouch = Mathf.Lerp(crouch, Mathf.Clamp(need * .52f + need * need * .28f, 0, .56f) + (hands != null ? .02f + load * .03f : 0), k); if (Stoop) crouch = Mathf.Min(crouch, .14f); if (Act != null) crouch = Mathf.Max(crouch, knee); lean = Mathf.Lerp(lean, hands != null ? -Counter * Mathf.Clamp01(1 - need * 6) + Mathf.Clamp(need * 74 + need * need * 10, 0, 64) + (Stoop ? 34 : 0) : Mathf.Clamp(speed * 1.6f, 0, 9) + tired * 5, k); haul = Mathf.MoveTowards(haul, Haul, snap ? 1 : dt * 4); if (haul > 0) { crouch = Mathf.Lerp(crouch, HaulCrouch, haul); lean = Mathf.Lerp(lean, HaulLean, haul); } float dip = Mathf.Max(-crouch, Peek.y > 0 ? -.05f * Peek.y : 0); grab = Mathf.Lerp(grab, hands != null ? 1 : 0, snap ? 1 : 1 - Mathf.Exp(-14 * dt));
            var foots = new Vector3[2]; float low = 1e9f;
            for (int s = 0; s < 2; s++)
            {
                float p = Mathf.Repeat(phase + s * .5f, 1), x, up = 0, h; const float ball = .13f, back = .05f;
                if (p < duty) { float u = p / duty; x = .45f - u; h = u < .16f ? -17 * (1 - Mathf.SmoothStep(0, 1, u / .16f)) : u > .56f ? 46 * Mathf.Pow((u - .56f) / .44f, 1.6f) : 0; }
                else { float u = (p - duty) / (1 - duty), m0 = -(1 - duty) / duty, u2 = u * u, u3 = u2 * u; x = -.55f + (3 * u2 - 2 * u3) + m0 * (u3 - 2 * u2 + u) + m0 * (u3 - u2); up = Mathf.Sin(Mathf.PI * Mathf.Pow(u, .8f)); h = Mathf.Lerp(46, -17, Mathf.SmoothStep(0, 1, u / .85f)); }
                float w = stand, m1 = s * 2 - 1, side = m1 * (.085f + .035f * grab) * Mathf.Lerp(1, .1f, strut * w), idle = m1 * -.05f * (1 - w) - .02f;
                if (strut > 0) { if (p >= duty) side += m1 * Mathf.Sin(Mathf.PI * (p - duty) / (1 - duty)) * .06f * strut * w; /* havadaki ayak, basanın çevresinden dolanıp aynı çizgiye iner */ float loose = Mathf.Clamp01(-hipSide * m1); side += m1 * loose * .035f; idle += loose * .1f; up += Mathf.Max(0, Mathf.Sin(p * 6.28319f)) * turnRate; } h *= roll; heel[s] = h; var at = feet + r * side + travel * x * reach * w + f * idle; at.y = Mathf.Clamp(ground(at), feet.y - .5f, feet.y + .5f);
                // Ayak, topuk ya da parmak kökü üzerinde döner
                float a = h * Mathf.Deg2Rad, pv = h > 0 ? ball : -back; at += f * (pv - pv * Mathf.Cos(a) + ankle * Mathf.Sin(a)); at.y += pv * Mathf.Sin(a) + ankle * Mathf.Cos(a) + up * Mathf.Max(w, turnRate) * (.035f + .03f * brisk + .06f * run);
                ankleAt[s] = snap || (ankleAt[s] - at).sqrMagnitude > 1 ? at : Vector3.Lerp(ankleAt[s], at, 1 - Mathf.Exp(-30 * dt)); foots[s] = ankleAt[s]; low = Mathf.Min(low, foots[s].y - ankle);
            }
            float breathe = Mathf.Sin(time * (1.5f + tired * 3)) * (.6f + tired), tremble = load > .75f ? Mathf.Sin(time * 41) * (load - .75f) * .8f : 0, sway = Mathf.Cos((phase - .31f) * 6.28319f) * stand, twist = Mathf.Cos(phase * 6.28319f) * stand * Mathf.Lerp(.4f, 1, brisk), bob = Mathf.Cos((phase - .31f) * 12.56637f) * stand * brisk * .011f, shiftW = Mathf.Sin(time * .52f) * .018f * (1 - stand) * (1 - grab); float hy = hipY - crouch - dip - .012f - .014f * stand + bob, L = (thighL + shinL) * .997f;
            if (Act != null) shiftW = shiftW * .35f + hipSide * .046f; hipSway = Vector3.Lerp(hipSway, r * (shiftW - sway * (.02f - strut * .006f)) - f * (crouch * .42f + lean * (lean < 0 ? .0042f : .0016f) + bow * .0034f), snap ? 1 : 1 - Mathf.Exp(-14 * dt)); Vector3 hip = feet + hipSway + r * Peek.x * .1f; float top = feet.y + hy;
            Quaternion hipRot = rot * Quaternion.Euler(lean * Mathf.Lerp(.35f, .8f, haul) + bow * .55f, twist * (6 + strut * 3), sway * (2.6f + strut * 2) + shiftW * (90 + strut * 30) - Peek.x * 7), chest = rot * Quaternion.Euler(lean + bow + slouch * 7 + breathe * .5f + tremble + bob * 70, -twist * Mathf.Lerp(7, 2, grab), -sway * (1.6f + strut * .8f) - shiftW * 60 - Peek.x * 34); float[] bend = { .15f, .35f, .6f, .85f, 1 }; Vector3 flat = hip, shift = Vector3.zero;
            // Kol yetmiyorsa gövde eşyaya doğru kayar; ayaklar yerinde kalır.
            for (int pass = 0; pass < 7; pass++)
            {
                hip = flat + new Vector3(shift.x, 0, shift.z) * grab; float y = top + shift.y * grab; for (int s = 0; s < 2; s++) { var side = r * ((s * 2 - 1) * Mathf.Abs(J[thigh[s]].x)); var d = foots[s] - hip - side; y = Mathf.Min(y, foots[s].y + Mathf.Sqrt(Mathf.Max(.02f, L * L - d.x * d.x - d.z * d.z))); }
                hip.y = y + Mathf.Min(0, Peek.y) * .08f; R[root] = hipRot; P[root] = hip + hipRot * (J[root] - new Vector3(0, hipY, 0)); for (int i = 0; i < 5; i++) Set(spine0 + i, Quaternion.Slerp(hipRot, chest, bend[i])); if (hands == null || pass == 6) break;
                var add = Vector3.zero; for (int s = 0; s < 2; s++) { if (Free[s]) continue; var way = Wrist(s, hands[s]) - (P[spine0 + 4] + chest * (J[arm[s]] - J[spine0 + 4])); float over = way.magnitude - (armL + foreL) * .98f; if (over > 0) add += way.normalized * over * .75f; }
                shift = Vector3.ClampMagnitude(shift + new Vector3(add.x, Mathf.Min(add.y * .7f, 0), add.z), .2f * (1 - haul));
            }
            // Kayma sürerse ayaklar da eşyaya sokulur; böylece diz çökmeden taşır.
            inset = hands == null || haul > 0 ? inset * Mathf.Exp(-8 * dt) : Vector3.ClampMagnitude(inset + new Vector3(shift.x, 0, shift.z) * (1 - Mathf.Exp(-10 * dt)), .12f);
            // Baş bakışa döner; gözler farkı tamamlar.
            Set(neck0, chest); var dir = lookAt - (P[neck0] + Vector3.up * .2f); var want = dir.sqrMagnitude > .05f ? Quaternion.RotateTowards(rot, Quaternion.LookRotation(dir, Vector3.up), 62) : rot; if (Act != null) want = Quaternion.Slerp(rot, want, Act.Share); look = snap ? want : Quaternion.Slerp(look, want, 1 - Mathf.Exp(-(Act != null ? Act.Rate : 7) * dt)); if (Act != null) { nod = snap ? 0 : Mathf.Lerp(nod, Act.Nod, 1 - Mathf.Exp(-12 * dt)); shake = snap ? 0 : Mathf.Lerp(shake, Act.Shake, 1 - Mathf.Exp(-12 * dt)); cock = snap ? Act.Tilt : Mathf.Lerp(cock, Act.Tilt, 1 - Mathf.Exp(-3 * dt)); } var tilt = Quaternion.AngleAxis(breathe * .4f + load * 4, look * Vector3.right) * look * Quaternion.Euler(nod, shake, cock - Peek.x * 24);
            Set(neck0, Quaternion.Slerp(chest, tilt, .3f)); Set(neck0 + 1, Quaternion.Slerp(chest, tilt, .55f)); Set(neck0 + 2, Quaternion.Slerp(chest, tilt, .8f)); Set(head, tilt); for (int s = 0; s < 2; s++) { var g = dir.sqrMagnitude > .05f ? Quaternion.LookRotation(lookAt - (P[head] + tilt * (J[eye[s]] - J[head])), Vector3.up) : tilt; Set(eye[s], Quaternion.RotateTowards(tilt, g, 20)); }
            for (int s = 0; s < 2; s++)
            {
                float m = s * 2 - 1; Leg(s, foots[s], f + r * m * .16f, rot * Quaternion.Euler(heel[s], m * 7, 0)); var free = new HandHold(); float swing = -Mathf.Cos((phase + s * .5f - .045f) * 6.28319f) * stand * brisk * (s == 0 ? 1 : .86f) * (1 + .1f * Mathf.Sin(time * .41f + s * 2));
                // Serbest kol: omuzdan gevşek sarkar, karşı bacakla sallanır; öne giderken dirsek bükülür.
                var shoulder = P[spine0 + 4] + chest * (J[arm[s]] - J[spine0 + 4]); float flex = 14 + brisk * stand * 6 + Mathf.Max(0, swing) * 20 + run * 48, ang = 3 + swing * (swing > 0 ? 19 : 15) * (1 + run * .4f) + flex * .5f, dist = Mathf.Sqrt(armL * armL + foreL * foreL + 2 * armL * foreL * Mathf.Cos(flex * Mathf.Deg2Rad)); var down = rot * Quaternion.Euler(-ang, 0, m * (6 - Mathf.Max(0, swing) * 5)) * Vector3.down; free.Pos = shoulder + down * (dist + .085f); free.Fingers = (down + f * .28f).normalized; free.Palm = (-r * m + f * -.25f).normalized; free.Curl = .32f;
                if (hands != null && !Free[s]) last[s] = hands[s]; var hh = free; float gr = grab * held[s] * held[s] * (3 - 2 * held[s]); if (gr > .01f) { var g = last[s]; hh.Pos = Vector3.Lerp(free.Pos, g.Pos, gr); hh.Palm = Vector3.Lerp(free.Palm, g.Palm, gr); hh.Fingers = Vector3.Lerp(free.Fingers, g.Fingers, gr); hh.Curl = Mathf.Lerp(free.Curl, g.Curl, gr); }
                var pole = Vector3.zero; if (Act != null && hands == null) hh = Perform(s, free, shoulder, hip, hipRot, chest, rot, tilt, time, snap ? 9 : dt, out pole); Arm(s, chest, rot, hh, hands != null ? load : 0, pole);
            }
            blinkT -= dt; if (blinkT < -.16f) blinkT = 1.8f + Mathf.Repeat(time * 7.31f, 3.2f); Blink = blinkT < 0 ? Mathf.Sin(-blinkT / .16f * Mathf.PI) : 0; Strain = Mathf.Lerp(Strain, hands != null ? Mathf.Clamp01((load - .35f) * 1.8f) : tired * .25f, 1 - Mathf.Exp(-5 * dt));
        }

        /// Soluklanma: öne eğilip elleri dizlerin üstüne koyar.
        readonly HandHold[] knees = new HandHold[2];
        public HandHold[] Knees(Vector3 feet, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0); for (int s = 0; s < 2; s++) { float m = s * 2 - 1; knees[s] = new HandHold { Pos = feet + q * new Vector3(m * .13f, .55f, .2f), Palm = q * new Vector3(0, -.75f, -.65f).normalized, Fingers = q * new Vector3(-m * .25f, -.6f, .75f).normalized, Curl = .3f }; } return knees;
        }

        void Set(int i, Quaternion q) { int p = D.Parent[i]; R[i] = q; P[i] = P[p] + R[p] * (D.Joint[i] - D.Joint[p]); }

        /// Bir kemik zincirini dinlenme yönünden istenen yöne çeviren dönüş.
        static Quaternion Turn(Vector3 d0, Vector3 u0, Vector3 d1, Vector3 u1) { return Quaternion.LookRotation(d1, u1) * Quaternion.Inverse(Quaternion.LookRotation(d0, u0)); }
        static Vector3 Bend(Vector3 a, ref Vector3 b, float l1, float l2, Vector3 pole)
        {
            var d = b - a; float len = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + .06f, (l1 + l2) * .998f); d = d.sqrMagnitude < 1e-6f ? Vector3.down : d.normalized; b = a + d * len; float x = (l1 * l1 - l2 * l2 + len * len) / (2 * len), h = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x)); return a + d * x + Vector3.ProjectOnPlane(pole, d).normalized * h;
        }

        Quaternion HandTurn(int s, HandHold h) { return Turn(restFingers[s], restPalm[s], Vector3.ProjectOnPlane(h.Fingers, h.Palm).normalized, h.Palm); }
        /// Avuç ortası, bilekten parmak köküne giden yolun dörtte üçünde ve avuç yüzeyindedir.
        Vector3 Wrist(int s, HandHold h) { var J = D.Joint; return h.Pos - HandTurn(s, h) * (Vector3.Lerp(J[wrist[s]], J[fin[s, 6]], .78f) - J[wrist[s]] + restPalm[s] * .026f); }

        void Leg(int s, Vector3 at, Vector3 pole, Quaternion sole)
        {
            var J = D.Joint; Set(thigh[s] , R[root]); var a = P[thigh[s]]; var knee = Bend(a, ref at, thighL, shinL, pole); var z = Vector3.forward;
            var q = Turn(J[shin[s]] - J[thigh[s]], z, knee - a, pole); Set(thigh[s], q); Set(thigh2[s], q); q = Turn(J[foot[s]] - J[shin[s]], z, at - knee, pole); Set(shin[s], q); Set(shin2[s], q); Set(foot[s], sole); Set(toe[s], sole * Quaternion.Euler(-Mathf.Max(0, heel[s]) * .8f, 0, 0));
        }

        void Arm(int s, Quaternion chest, Quaternion rot, HandHold h, float load, Vector3 elbowTo)
        {
            var J = D.Joint; float m = s * 2 - 1; Vector3 r = rot * Vector3.right, f = rot * Vector3.forward; var fingers = Vector3.ProjectOnPlane(h.Fingers, h.Palm).normalized; var hand = HandTurn(s, h);
            var w = Wrist(s, h);
            var reach = w - (P[clav[s]] = P[spine0 + 4] + chest * (J[clav[s]] - J[spine0 + 4])); float up = Mathf.Clamp(Vector3.Dot(reach, Vector3.up) * 26, -7, 24) , fw = Mathf.Clamp(Vector3.Dot(reach, f) * 26, -8, 18); var c = chest * Quaternion.Euler(0, -m * fw, m * (up + load * -3)); Set(clav[s], c); Set(sho[s], c); Set(arm[s], c);
            var a = P[arm[s]]; var pole = Vector3.down * .75f - f * .55f + r * m * Mathf.Lerp(.35f, .75f, grab); if (elbowTo.sqrMagnitude > .01f) pole = elbowTo; var at = w; var elbow = Bend(a, ref at, armL, foreL, pole); var q = Turn(J[fore[s]] - J[arm[s]], restElbow[s], elbow - a, pole); Set(arm[s], q); Set(arm2[s], q);
            q = Turn(J[wrist[s]] - J[fore[s]], restElbow[s], at - elbow, pole); Set(fore[s], q); var axis = (at - elbow).normalized; var rel = hand * Quaternion.Inverse(q); float tw = 2 * Mathf.Atan2(rel.x * axis.x + rel.y * axis.y + rel.z * axis.z, rel.w) * Mathf.Rad2Deg; tw = Mathf.Repeat(tw + 180, 360) - 180; Set(fore[s], Quaternion.AngleAxis(tw * .3f, axis) * q); Set(fore2[s], Quaternion.AngleAxis(tw * .7f, axis) * q); Set(wrist[s], hand);
            var hinge = Vector3.Cross(fingers, h.Palm).normalized; for (int i = 0; i < 5; i++) for (int j = 0; j < 3; j++) { float bend = i == 0 ? h.Curl * (j == 0 ? 12 : 26) : (i == 1 ? h.Curl * (1 - h.Index) : h.Curl) * (j == 0 ? 50 : 68) * (1 + (i - 2) * .07f); int b = fin[s, i * 3 + j]; var pr = j == 0 ? hand : R[fin[s, i * 3 + j - 1]]; Set(b, Quaternion.AngleAxis(bend, i == 0 ? Vector3.Lerp(hinge, fingers * -m, .5f) : hinge) * pr); }
        }
    }
}
