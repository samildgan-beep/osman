using System.Collections.Generic;
using UnityEngine;

namespace Hamal
{
    /// Klavye/fare ve dokunmatiği tek duruma indirger. Tek seferlik komutlar yalnızca o karede doğrudur.
    public static class GameInput
    {
        public static Vector2 Move, Look, Spin, Peek; /// Baş uzatma tuşu basılı
        public static bool Peeking;
        public static float Lift;
        public static bool Slow, Run, Grab, Partner, Camera, Pause, Level, Rest, Free, Hide, No, Shoulder, Swap;
        public static Vector3 Step;            // (yatır, çevir, devir) — 90° adım
        public static bool Touch;
        public static float Sensitivity = 1; public static bool InvertY, LeftHanded;

        public struct Btn { public string Id, Tr, En; public Vector2 Pos; public float R; }
        // Sağ alt köşeye göre (720 birimlik ekran yüksekliği)
        public static readonly Btn[] Buttons =
        {
            B("grab", "AL/BIRAK", "GRAB", 95, 95, 62), B("turn", "ÇEVİR", "TURN", 225, 70, 44), B("tilt", "YATIR", "TILT", 205, 170, 44), B("roll", "DEVİR", "ROLL", 100, 215, 44),
            B("up", "YUKARI", "UP", 100, 315, 38), B("down", "AŞAĞI", "DOWN", 190, 265, 38), B("partner", "ÇIRAK", "PARTNER", 325, 80, 40), B("rest", "DİNLEN", "REST", 325, 170, 40), B("back", "SIRT", "BACK", 325, 260, 40), B("swap", "DEĞİŞ", "SWAP", 325, 350, 40), B("peek", "BAŞ UZAT", "PEEK", 205, 360, 40), B("cam", "KAMERA", "CAMERA", 60, 655, 34), B("pause", "II", "II", 140, 655, 34), B("free", "SERBEST", "FREE", 220, 655, 34),
        };
        static Btn B(string id, string tr, string en, float x, float y, float r) { return new Btn { Id = id, Tr = tr, En = en, Pos = new Vector2(x, y), R = r }; }
        static readonly Dictionary<int, string> owner = new Dictionary<int, string>();
        public static Vector2 StickOrigin, StickNow; public static bool StickOn;

        public static float Scale { get { return Screen.height / 720f; } }
        /// Düğmenin sol-alt kökenli ekran konumu (piksel).
        public static Vector2 ScreenPos(Btn b) { float x = b.Pos.x * Scale; return new Vector2(LeftHanded && b.Pos.y < 600 ? x : Screen.width - x, b.Pos.y * Scale); }
        public static bool Held(string id) { return owner.ContainsValue(id); }
        public static void Clear() { owner.Clear(); StickOn = false; Move = Look = Spin = Peek = Vector2.zero; Lift = 0; Grab = Partner = Camera = Pause = Level = Rest = Free = Hide = No = Shoulder = Swap = Peeking = Run = Slow = false; Step = Vector3.zero; }

        public static void Poll(bool playing)
        {
            Move = Look = Spin = Peek = Vector2.zero; Lift = 0; Step = Vector3.zero; Grab = Partner = Camera = Pause = Level = Rest = Free = Hide = No = Shoulder = Swap = Peeking = Run = Slow = false;
            if (Input.touchCount > 0) Touch = true; else if (Input.anyKeyDown && !Input.GetMouseButtonDown(0)) Touch = false;
            if (Input.GetKeyDown(KeyCode.Escape)) Pause = true;
            if (!playing) { owner.Clear(); StickOn = false; return; }
            if (Touch) { Touches(); return; }
            Move = Vector2.ClampMagnitude(new Vector2(Key(KeyCode.D, KeyCode.RightArrow) - Key(KeyCode.A, KeyCode.LeftArrow), Key(KeyCode.W, KeyCode.UpArrow) - Key(KeyCode.S, KeyCode.DownArrow)), 1);
            var m = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 2.2f * Sensitivity;
            Peeking = Input.GetKey(KeyCode.LeftAlt); if (Peeking) Peek = new Vector2(m.x, InvertY ? -m.y : m.y);
            if (Input.GetMouseButton(1)) Spin = m * 1.6f; else Look = new Vector2(m.x, InvertY ? -m.y : m.y);
            Run = Slow = Input.GetKey(KeyCode.LeftShift);
            Lift = Key(KeyCode.Space, KeyCode.PageUp) - Key(KeyCode.LeftControl, KeyCode.PageDown) + Mathf.Clamp(Input.mouseScrollDelta.y * 4, -4, 4);
            Grab = Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0); Partner = Input.GetKeyDown(KeyCode.F); Camera = Input.GetKeyDown(KeyCode.V); Level = Input.GetKeyDown(KeyCode.T); Rest = Input.GetKeyDown(KeyCode.G); Free = Input.GetKeyDown(KeyCode.K); Hide = Input.GetKeyDown(KeyCode.H); No = Input.GetKeyDown(KeyCode.N); Shoulder = Input.GetKeyDown(KeyCode.B); Swap = Input.GetKeyDown(KeyCode.Tab);
            if (Input.GetKeyDown(KeyCode.Q)) Step.y = -1; if (Input.GetKeyDown(KeyCode.R)) Step.y = 1;
            if (Input.GetKeyDown(KeyCode.Z)) Step.x = -1; if (Input.GetKeyDown(KeyCode.X)) Step.x = 1; if (Input.GetKeyDown(KeyCode.C)) Step.z = 1;
        }
        /// Serbest kamerada adam yerinde kalır: komutlar yalnızca kameraya gider.
        public static void Mute() { Move = Look = Spin = Peek = Vector2.zero; Lift = 0; Step = Vector3.zero; Grab = Partner = Camera = Level = Rest = No = Shoulder = Swap = Peeking = Run = Slow = false; }
        static float Key(KeyCode a, KeyCode b) { return Input.GetKey(a) || Input.GetKey(b) ? 1 : 0; }

        static void Touches()
        {
            var alive = new HashSet<int>();
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i); if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue; alive.Add(t.fingerId);
                if (t.phase == TouchPhase.Began)
                {
                    string id = null; foreach (var b in Buttons) if ((t.position - ScreenPos(b)).magnitude < b.R * Scale * 1.1f) { id = b.Id; Press(id); break; }
                    if (id == null) { bool stickSide = t.position.x < Screen.width * .42f != LeftHanded; id = stickSide && !owner.ContainsValue("stick") ? "stick" : "look"; if (id == "stick") StickOrigin = t.position; }
                    owner[t.fingerId] = id;
                }
                string who; if (!owner.TryGetValue(t.fingerId, out who)) continue;
                if (who == "stick") { StickNow = t.position; Move = Vector2.ClampMagnitude((t.position - StickOrigin) / (75 * Scale), 1); }
                else if (who == "look") { var d = t.deltaPosition / Scale * .22f * Sensitivity; Look += new Vector2(d.x, InvertY ? -d.y : d.y); }
                else if (who == "peek") { var d = t.deltaPosition / Scale * .4f * Sensitivity; Peeking = true; Peek += new Vector2(d.x, InvertY ? -d.y : d.y); }
                else if (who == "up") Lift = 1; else if (who == "down") Lift = -1;
            }
            var gone = new List<int>(); foreach (var k in owner.Keys) if (!alive.Contains(k)) gone.Add(k); foreach (int k in gone) owner.Remove(k);
            StickOn = owner.ContainsValue("stick"); Run = Move.magnitude > .97f;
        }
        static void Press(string id)
        {
            switch (id) { case "grab": Grab = true; break; case "turn": Step.y = 1; break; case "tilt": Step.x = 1; break; case "roll": Step.z = 1; break; case "partner": Partner = true; break; case "rest": Rest = true; break; case "cam": Camera = true; break; case "free": Free = true; break; case "swap": Swap = true; break; case "back": Shoulder = true; break; case "pause": Pause = true; break; }
        }
    }
}
