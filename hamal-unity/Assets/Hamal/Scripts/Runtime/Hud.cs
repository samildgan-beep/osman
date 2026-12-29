using Hamal.Core;
using UnityEngine;

namespace Hamal
{
    /// Bütün arayüz: ofis, dükkân, ayarlar, oyun içi göstergeler ve dokunmatik düğmeler.
    public sealed class Hud : MonoBehaviour
    {
        Game g; GUIStyle text, title, button, card, pill; Texture2D round, disc; float W; const float H = 720; bool abandon;
        static readonly Color Ink = new Color(.07f, .09f, .11f), Paper = new Color(.96f, .93f, .86f), Amber = new Color(1, .69f, .17f), Green = new Color(.35f, .85f, .5f), Red = new Color(.95f, .33f, .25f), Dim = new Color(.68f, .69f, .68f);

        void Awake() { g = GetComponent<Game>(); round = Shape(48, 13); disc = Shape(96, 48); }
        void OnDestroy() { Destroy(round); Destroy(disc); }
        static Texture2D Shape(int n, float r)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave }; var c = new Color[n * n]; float h = n / 2f; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float dx = Mathf.Max(0, Mathf.Abs(x + .5f - h) - (h - r)), dy = Mathf.Max(0, Mathf.Abs(y + .5f - h) - (h - r)); c[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + .5f)); } t.SetPixels(c); t.Apply(); return t;
        }
        void Styles()
        {
            if (text != null) return; text = new GUIStyle(GUI.skin.label) { fontSize = 19, wordWrap = true, richText = true, padding = new RectOffset() }; text.normal.textColor = Color.white; title = new GUIStyle(text) { fontStyle = FontStyle.Bold, wordWrap = false };
            card = new GUIStyle { border = new RectOffset(14, 14, 14, 14) }; card.normal.background = round; pill = new GUIStyle(card); button = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 20, border = new RectOffset(14, 14, 14, 14), padding = new RectOffset(8, 8, 4, 4) }; button.normal.background = button.hover.background = button.active.background = round;
        }

        void Box(Rect r, Color c) { var o = GUI.color; GUI.color = c; if (Event.current.type == EventType.Repaint) card.Draw(r, false, false, false, false); GUI.color = o; }
        void Text(Rect r, string s, int size, Color c, TextAnchor a = TextAnchor.UpperLeft, bool bold = false) { var st = bold ? title : text; st.fontSize = size; st.alignment = a; st.normal.textColor = c; GUI.Label(r, s, st); }
        bool Button(Rect r, string s, Color bg, Color fg, bool on = true, int size = 20)
        {
            bool hot = on && r.Contains(Event.current.mousePosition); var o = GUI.backgroundColor; GUI.backgroundColor = on ? (hot ? Color.Lerp(bg, Color.white, .2f) : bg) : new Color(.3f, .32f, .33f, .8f); var tc = on ? fg : Dim; button.normal.textColor = button.hover.textColor = button.active.textColor = tc; button.fontSize = size; bool e = GUI.enabled; GUI.enabled = e && on; bool hit = GUI.Button(r, s, button); GUI.enabled = e; GUI.backgroundColor = o; if (hit) Sfx.Ui("click"); return hit;
        }
        void Bar(Rect r, float v, Color c) { Box(r, new Color(0, 0, 0, .55f)); if (v > .02f) Box(new Rect(r.x + 3, r.y + 3, Mathf.Max(8, (r.width - 6) * Mathf.Clamp01(v)), r.height - 6), c); }
        static string Tl(int v) { return v.ToString("N0") + " ₺"; }
        static string Clock(float s) { int i = Mathf.Max(0, (int)s); return i / 60 + ":" + (i % 60).ToString("00"); }

        void OnGUI()
        {
            Styles(); float k = Screen.height / H; W = Screen.width / k; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
            switch (g.State) { case Screen_.Title: Title(); break; case Screen_.Office: Office(); break; case Screen_.Shop: Shop(); break; case Screen_.Settings: Settings(); break; case Screen_.Playing: Play(); break; case Screen_.Card: Play(); Lesson(); break; case Screen_.Paused: Play(); Pause(); break; case Screen_.Result: Result(); break; case Screen_.Chapters: Chapters(); break; case Screen_.Haggle: Bargain(); break; }
        }

        void Title()
        {
            Box(new Rect(-20, -20, 470, H + 40), new Color(Ink.r, Ink.g, Ink.b, .86f)); Text(new Rect(50, 90, 390, 110), "HAMAL", 92, Amber, TextAnchor.UpperLeft, true); Text(new Rect(54, 205, 350, 80), L.T("Dar merdiven, ağır eşya, sabırsız müşteri.", "Narrow stairs, heavy furniture, impatient customers."), 21, Paper);
            if (Button(new Rect(50, 414, 320, 54), L.T("Bölüm seç (deneme)", "Pick a chapter (test)"), Paper, Ink)) g.Go(Screen_.Chapters);
            if (Button(new Rect(50, 330, 320, 68), g.Save.Jobs == 0 ? L.T("İşe başla", "Start working") : L.T("Devam et", "Continue"), Amber, Ink, true, 26)) g.Go(Screen_.Office); if (Button(new Rect(50, 482, 320, 54), L.T("Ayarlar", "Settings"), new Color(.2f, .24f, .27f), Color.white)) g.Go(Screen_.Settings); if (!Application.isMobilePlatform && Button(new Rect(50, 550, 320, 54), L.T("Çık", "Quit"), new Color(.2f, .24f, .27f), Color.white)) Application.Quit();
        }

        void Header(string t)
        {
            Box(new Rect(-20, -20, W + 40, 104), new Color(Ink.r, Ink.g, Ink.b, .94f)); Text(new Rect(36, 22, 500, 50), t, 34, Color.white, TextAnchor.UpperLeft, true); var s = g.Save; float lo = s.Rep * s.Rep * 60, hi = (s.Rep + 1) * (s.Rep + 1) * 60; Text(new Rect(W - 640, 18, 170, 24), L.T("Ün ", "Reputation ") + s.Rep, 18, Paper); Bar(new Rect(W - 640, 46, 170, 14), (s.Xp - lo) / (hi - lo), Green); Text(new Rect(W - 440, 24, 110, 34), L.T("Gün ", "Day ") + s.Day, 22, Paper); Text(new Rect(W - 330, 18, 290, 44), Tl(s.Money), 32, Amber, TextAnchor.UpperRight, true);
        }

        void Office()
        {
            Header(L.T("Bugünün işleri", "Today's jobs")); float cw = Mathf.Min(380, (W - 120) / 3), x0 = (W - cw * 3 - 40) / 2;
            for (int i = 0; i < g.Offers.Count; i++)
            {
                if (Offer(g.Offers[i], new Rect(x0 + i * (cw + 20), 112, cw, 478))) { g.Begin(g.Offers[i]); return; }
            }
            if (Button(new Rect(x0, 612, 300, 60), L.T("Ekipman ve ekip", "Gear and crew"), Paper, Ink)) g.Go(Screen_.Shop); if (Button(new Rect(x0 + 320, 612, 190, 60), L.T("Ayarlar", "Settings"), new Color(.2f, .24f, .27f), Color.white)) g.Go(Screen_.Settings); if (Button(new Rect(x0 + 530, 612, 190, 60), L.T("Ana menü", "Main menu"), new Color(.2f, .24f, .27f), Color.white)) g.Go(Screen_.Title);
        }

        bool Offer(Contract c, Rect r)
        {
            { float cw = r.width; Box(r, new Color(Ink.r, Ink.g, Ink.b, .92f)); float x = r.x + 24, w = cw - 48; Text(new Rect(x, r.y + 20, w, 32), c.Customer, 25, Color.white, TextAnchor.UpperLeft, true); Text(new Rect(x, r.y + 54, w, 26), c.Address + " · " + (c.Floor == 0 ? L.T("zemin kat", "ground floor") : L.T(c.Floor + ". kat", "floor " + c.Floor)), 17, Dim); Text(new Rect(x, r.y + 82, w, 26), c.Has(Mod.MoveOut) ? L.T("Daireden kamyonete", "From flat to truck") : L.T("Kamyonetten daireye", "From truck to flat"), 17, Paper);
                float y = r.y + 122; foreach (var d in c.Items) { Text(new Rect(x, y, w, 26), d.Name, 19, Color.white); Text(new Rect(x, y, w, 26), d.Mass + " kg" + (d.Team ? "  ×2" : ""), 17, d.Team ? Amber : Dim, TextAnchor.UpperRight); y += 28; }
                Text(new Rect(x, r.y + 304, w, 52), Mods(c), 16, Amber); Text(new Rect(x, r.y + 358, w, 40), Tl(c.Pay), 31, Green, TextAnchor.UpperLeft, true); Text(new Rect(x, r.y + 366, w, 30), "◷ " + Clock(c.ParTime), 19, Paper, TextAnchor.UpperRight); if (Button(new Rect(x, r.y + 406, w, 52), L.T("İşi al", "Take job"), Amber, Ink)) return true;
            }
            return false;
        }

        /// Geliştirme sürecinde her bölüm baştan açıktır; burada oynanan iş kaydı değiştirmez.
        int chapter = 1; bool gear = true; System.Collections.Generic.List<Contract> picks; Save trial;
        void Chapters()
        {
            Box(new Rect(-20, -20, W + 40, 104), new Color(Ink.r, Ink.g, Ink.b, .94f)); Text(new Rect(36, 22, 700, 50), L.T("Bölüm seç", "Pick a chapter"), 34, Color.white, TextAnchor.UpperLeft, true); Text(new Rect(260, 34, W - 300, 30), L.T("Hepsi açık. Burada oynamak paranı ve ününü değiştirmez.", "All open. Playing here does not change your money or reputation."), 17, Paper);
            for (int i = 0; i < Company.Chapters; i++) if (Button(new Rect(30 + i % 2 * 74, 104 + i / 2 * 66, 66, 58), (i + 1).ToString(), i + 1 == chapter ? Amber : new Color(.2f, .24f, .27f), i + 1 == chapter ? Ink : Color.white, true, 24)) { chapter = i + 1; picks = null; }
            if (picks == null || trial == null) { trial = Company.Trial(g.Save, chapter, gear); picks = Company.Offers(trial); } float x0 = 196, cw = Mathf.Min(380, (W - x0 - 60) / 3);
            for (int i = 0; i < picks.Count; i++) if (Offer(picks[i], new Rect(x0 + i * (cw + 15), 104, cw, 478))) { trial = Company.Trial(g.Save, chapter, gear); g.Trial = trial; g.Begin(picks[i]); return; }
            if (Button(new Rect(30, 612, 200, 60), L.T("Ana menü", "Main menu"), Paper, Ink)) g.Go(Screen_.Title); if (Button(new Rect(250, 612, 430, 60), gear ? L.T("Ekipman ve çırak: hepsi açık", "Gear and partner: all unlocked") : L.T("Ekipman: kendi kaydımdaki", "Gear: from my save"), gear ? Green : Dim, Ink)) { gear = !gear; picks = null; }
        }

        static string Mods(Contract c)
        {
            var s = new System.Collections.Generic.List<string>(); if (c.Has(Mod.Night)) s.Add(L.T("Gece", "Night")); if (c.Has(Mod.Rain)) s.Add(L.T("Yağmur", "Rain")); if (c.Has(Mod.Rush)) s.Add(L.T("Acele", "Rush")); if (c.Has(Mod.Cat)) s.Add(L.T("Kedi var", "Cat")); if (c.Has(Mod.Blackout)) s.Add(L.T("Elektrik kesik", "Blackout")); if (c.Furnished) s.Add(L.T("Döşeli ev", "Furnished")); if (c.Dish != Dish.None) s.Add(L.T("Yemek pişiyor", "Cooking")); return string.Join("  ·  ", s.ToArray());
        }

        void Shop()
        {
            Header(L.T("Ekipman ve ekip", "Gear and crew")); float cw = Mathf.Min(570, (W - 100) / 2), x0 = (W - cw * 2 - 20) / 2;
            for (int i = 0; i < Company.Upgrades.Length; i++)
            {
                var u = Company.Upgrades[i]; int l = g.Save.Level(u.Id); var r = new Rect(x0 + i % 2 * (cw + 20), 106 + i / 2 * 122, cw, 110); Box(r, new Color(Ink.r, Ink.g, Ink.b, .92f)); Text(new Rect(r.x + 22, r.y + 14, cw - 220, 30), u.Name, 22, Color.white, TextAnchor.UpperLeft, true); Text(new Rect(r.x + 22, r.y + 45, cw - 220, 26), u.Info, 16, Dim); for (int k = 0; k < u.Max; k++) Box(new Rect(r.x + 22 + k * 30, r.y + 80, 25, 12), k < l ? Green : new Color(.3f, .33f, .35f));
                bool locked = u.Id == Up.PartnerPower && !g.Save.HasPartner, can = l < u.Max && !locked && g.Save.Money >= u.Price(l); if (Button(new Rect(r.xMax - 182, r.y + 30, 160, 50), l >= u.Max ? L.T("Tamam", "Maxed") : locked ? L.T("Önce çırak", "Hire first") : Tl(u.Price(l)), Amber, Ink, can)) { Company.Buy(g.Save, u.Id); Sfx.Ui("cash"); g.Offers = Company.Offers(g.Save); g.Store(); }
            }
            if (Button(new Rect(x0, 612, 300, 60), L.T("İşlere dön", "Back to jobs"), Paper, Ink)) g.Go(Screen_.Office);
        }

        void Settings()
        {
            var s = g.Save; var r = new Rect(W / 2 - 310, 90, 620, 540); Box(r, new Color(Ink.r, Ink.g, Ink.b, .97f)); float x = r.x + 40, w = 540; Text(new Rect(x, r.y + 26, w, 44), L.T("Ayarlar", "Settings"), 32, Color.white, TextAnchor.UpperLeft, true);
            Text(new Rect(x, r.y + 96, 260, 30), L.T("Ses", "Volume"), 20, Paper); s.Volume = GUI.HorizontalSlider(new Rect(x + 270, r.y + 102, 270, 26), s.Volume, 0, 1); Text(new Rect(x, r.y + 148, 260, 30), L.T("Bakış hassasiyeti", "Look sensitivity"), 20, Paper); s.Sensitivity = GUI.HorizontalSlider(new Rect(x + 270, r.y + 154, 270, 26), s.Sensitivity, .2f, 3); AudioListener.volume = s.Volume;
            Row(new Rect(x, r.y + 198, w, 50), L.T("Dikey bakışı ters çevir", "Invert vertical look"), ref s.InvertY); Row(new Rect(x, r.y + 258, w, 50), L.T("Solak dokunmatik düzen", "Left-handed touch layout"), ref s.LeftHanded); Text(new Rect(x, r.y + 330, 260, 30), L.T("Dil", "Language"), 20, Paper); if (Button(new Rect(x + 270, r.y + 320, 130, 46), "Türkçe", L.Turkish ? Amber : Dim, Ink)) { s.Language = 0; g.ApplySettings(); } if (Button(new Rect(x + 410, r.y + 320, 130, 46), "English", L.Turkish ? Dim : Amber, Ink)) { s.Language = 1; g.ApplySettings(); }
            if (Button(new Rect(x, r.y + 450, w, 58), L.T("Kaydet ve dön", "Save and return"), Amber, Ink)) g.CloseSettings();
        }
        void Row(Rect r, string t, ref bool v) { Text(new Rect(r.x, r.y + 10, 360, 30), t, 20, Paper); if (Button(new Rect(r.xMax - 130, r.y, 130, 46), v ? L.T("Açık", "On") : L.T("Kapalı", "Off"), v ? Green : Dim, Ink)) v = !v; }

        void Play()
        {
            var j = g.Job; var p = j.Player; if (!p) return; if (g.Free) { if (!g.HideUi) { FreeHint(); Keys(); } if (GameInput.Touch) Touches(); return; } float left = j.C.ParTime - j.Seconds;
            Box(new Rect(20, 18, 300, 92), new Color(Ink.r, Ink.g, Ink.b, .8f)); Text(new Rect(38, 26, 160, 40), Clock(Mathf.Abs(left)), 34, left < 0 ? Red : Color.white, TextAnchor.UpperLeft, true); Text(new Rect(150, 36, 152, 26), j.Delivered + "/" + j.Count + L.T(" teslim", " done"), 20, Paper, TextAnchor.UpperRight); Text(new Rect(38, 74, 264, 26), left < 0 ? L.T("Süre aşıldı, bonus yok", "Overtime, no bonus") : L.T("Süre bonusu için kalan", "Left for the time bonus"), 17, left < 0 ? Amber : Dim);
            // Dayanıklılık ve yük
            float cx = W / 2; Text(new Rect(cx - 170, H - 78, 340, 22), p.Item ? L.T("Yük %", "Load ") + Mathf.RoundToInt(p.Load * 100) + L.T("", "%") : (j.Partner ? p.Name + " · " : "") + L.T("Dayanıklılık", "Stamina"), 16, p.Load > .85f ? Red : Paper, TextAnchor.MiddleCenter); Bar(new Rect(cx - 170, H - 52, 340, 22), p.Stamina / p.StaminaMax, p.Stamina < p.StaminaMax * .25f ? (Time.unscaledTime % .5f < .25f ? Red : Amber) : Green); if (j.Partner && j.Partner.Item) { Text(new Rect(cx - 170, H - 122, 340, 20), j.Partner.Name, 14, Dim, TextAnchor.MiddleCenter); Bar(new Rect(cx - 110, H - 102, 220, 13), j.Partner.Stamina / j.Partner.StaminaMax, Amber); }
            var it = p.Item ? p.Item : p.Focus; if (it) { var r = new Rect(W - 320, 18, 300, 92); if (GameInput.Touch) r.x = W / 2 - 150; Box(r, new Color(Ink.r, Ink.g, Ink.b, .8f)); Text(new Rect(r.x + 18, r.y + 10, 200, 30), it.Def.Name, 22, Color.white, TextAnchor.UpperLeft, true); Text(new Rect(r.x + 18, r.y + 13, 264, 26), it.Def.Mass + " kg", 18, it.Def.Team ? Amber : Dim, TextAnchor.UpperRight); Bar(new Rect(r.x + 18, r.y + 46, 264, 14), it.Condition, it.Condition > .8f ? Green : it.Condition > .4f ? Amber : Red); Text(new Rect(r.x + 18, r.y + 64, 270, 22), (it.Def.KeepUpright ? L.T("Dik taşı  ", "Keep upright  ") : "") + (it.Def.Fragile > .7f ? L.T("Kırılgan", "Fragile") : ""), 15, Amber); }
            Favour(j); Ache(j, p); Strained(j, p); Arrow(j, p); Hint(p); Touching(j, p); Speech(j); Marks(p); Opening(p); HandPicture(); Directions(j); Keys();
            if (Time.time < j.MessageUntil) { var r = new Rect(cx - 305, 118, 610, 50); Box(r, j.MessageBad ? new Color(.5f, .1f, .07f, .88f) : new Color(Ink.r, Ink.g, Ink.b, .84f)); Text(r, j.Message, 20, Color.white, TextAnchor.MiddleCenter); }
            if (GameInput.Touch) Touches(); else if (!p.Item && (p.First || p.Marks.Count > 0)) Box(new Rect(cx - 3, H / 2 - 3, 6, 6), new Color(1, 1, 1, .7f));
        }

        /// Bel ağrısı çubuğu ve dinlenme uyarısı
        void Ache(Job j, Player p)
        {
            if (!p.Resting && (p.Back < 4 && !p.Alarm.On || !p.Item)) return; float y = GameInput.Touch ? 122 : 118; bool bad = p.Back >= BackRules.Ache; Color c = p.Back >= BackRules.Bad ? Red : bad ? Amber : Green;
            var r = new Rect(20, y, 300, bad || p.Resting ? 88 : 54); Box(r, bad && !p.Resting && Time.unscaledTime % 1.2f < .6f ? new Color(.42f, .1f, .07f, .9f) : new Color(Ink.r, Ink.g, Ink.b, .8f)); Text(new Rect(38, y + 8, 160, 22), L.T("Bel ağrısı", "Back pain"), 17, Paper); Text(new Rect(140, y + 8, 162, 22), "%" + Mathf.RoundToInt(p.Back), 17, c, TextAnchor.UpperRight, true); Bar(new Rect(38, y + 32, 264, 13), p.Back / 100, c);
            string key = GameInput.Touch ? L.T("DİNLEN'e bas", "press REST") : L.T("G ile dinlen", "rest with G"); if (p.Resting) Text(new Rect(38, y + 54, 264, 26), L.T("Dinleniyorsun… Yürüyünce devam edersin", "Resting… Move to carry on"), 14, Green, TextAnchor.MiddleLeft); else if (bad) Text(new Rect(38, y + 54, 264, 26), L.T("Belin ağrıyor, ", "Your back hurts, ") + key, 18, Color.white, TextAnchor.MiddleLeft, true);
        }

        /// Bele fazla yük bindiği an: nedeni, çözümü ve belin üstünde yanıp sönen işaret. Yardım eden kişide yalnızca işaret çıkar.
        void Strained(Job j, Player p)
        {
            if (j.Partner && j.Partner.Item && j.Partner.Alarm.On) Sore(j.Partner); if (!p.Alarm.On || !p.Item || p.Resting) return; if (!p.First) Sore(p);
            var it = p.Item; var e = CarryMath.Extents(p.Hold, it.Def.Size); bool alone = it.Carriers < 2, lift = alone && !p.OnTop && p.Shoulder == Haul.No && (GripRules.Shoulder(it.Def) || BackCarry.Can(it.Def) && it.Def.Mass * 9.81f * 1.2f <= p.Strength * BackCarry.Boost);
            float beat = .5f + .5f * Mathf.Sin(Time.unscaledTime * (p.Alarm.Severe ? 11 : 6)); var r = new Rect(20, GameInput.Touch ? 216 : 212, 420, 94); Box(r, p.Alarm.Severe ? new Color(.55f + .2f * beat, .08f, .06f, .95f) : new Color(.62f + .1f * beat, .3f, .02f, .94f));
            Text(new Rect(r.x + 10, r.y, 40, 94), "!", 50, Color.white, TextAnchor.MiddleCenter, true); Text(new Rect(r.x + 58, r.y + 7, 354, 28), p.Alarm.Severe ? L.T("BELİN İNCİNİYOR!", "HURTING YOUR BACK!") : L.T("Belin zorlanıyor", "Your back is straining"), 22, Color.white, TextAnchor.MiddleLeft, true);
            Text(new Rect(r.x + 58, r.y + 36, 354, 22), Strain.What(p.Alarm.Why), 16, Paper, TextAnchor.MiddleLeft); Text(new Rect(r.x + 58, r.y + 60, 354, 26), Strain.Fix(p.Alarm.Why, GameInput.Touch, e.x + .08f < e.z, lift, p.Mate && alone && !p.OnTop && p.Shoulder == Haul.No), 18, Color.white, TextAnchor.MiddleLeft, true);
        }
        void Sore(Person who)
        {
            var c = Camera.main; if (!c) return; var v = c.WorldToViewportPoint(who.Rig.Waist); if (v.z <= 0) return; bool bad = who.Alarm.Severe; float t = Time.unscaledTime * (bad ? 2.2f : 1.3f) % 1, x = v.x * W, y = (1 - v.y) * H, k = Mathf.Clamp(3 / v.z, .5f, 1.4f); var red = bad ? Red : Amber;
            GUI.color = new Color(red.r, red.g, red.b, .6f * (1 - t)); float s = (30 + 60 * t) * k; GUI.DrawTexture(new Rect(x - s / 2, y - s / 2, s, s), disc); GUI.color = new Color(red.r, red.g, red.b, .85f); s = 24 * k; GUI.DrawTexture(new Rect(x - s / 2, y - s / 2, s, s), disc); GUI.color = Color.white; Text(new Rect(x - 20, y - 20, 40, 40), "!", Mathf.RoundToInt(20 * k), Color.white, TextAnchor.MiddleCenter, true);
        }

        /// Eşya bir yere değiyor: hangi taraf, ne yapmalı, ne kadar zarar. Değen yer ekranda işaretlenir.
        void Touching(Job j, Player p)
        {
            if (!p.Item || Time.time > j.TouchUntil) return; bool hard = j.TouchLoss > .004f || j.TouchWall; Color c = hard ? new Color(.62f, .12f, .08f, .94f) : new Color(.62f, .4f, .02f, .92f); var r = new Rect(W / 2 - 270, 178, 540, 84); Box(r, c);
            string dmg = ""; if (j.TouchLoss > .004f) dmg = p.Item.Def.Name + L.T(" hasar aldı, sağlamlık %", " damaged, condition %") + Mathf.RoundToInt(p.Item.Condition * 100); if (j.TouchWall) dmg += (dmg == "" ? "" : "  ·  ") + L.T("Duvar çizildi", "Wall scuffed");
            Vector2 a = ContactAdvice.Arrow(j.TouchSide); var hub = new Vector2(r.x + 46, r.y + 42); GUI.color = new Color(1, 1, 1, .95f); GUI.DrawTexture(new Rect(hub.x - 30, hub.y - 30, 60, 60), disc); GUI.color = Color.white; Text(new Rect(hub.x - 30, hub.y - 32, 60, 60), a.x > .5f ? "►" : a.x < -.5f ? "◄" : a.y > .5f ? "▲" : "▼", 32, c, TextAnchor.MiddleCenter, true);
            Text(new Rect(r.x + 92, r.y + 9, 436, 26), hard ? dmg : ContactAdvice.What(j.TouchSide), 18, Paper); Text(new Rect(r.x + 92, r.y + 38, 436, 36), ContactAdvice.Fix(j.TouchSide, GameInput.Touch), 25, Color.white, TextAnchor.UpperLeft, true);
            var cam = Camera.main; if (!cam) return; var v = cam.WorldToViewportPoint(j.TouchAt); if (v.z <= 0) return; float size = 46 + 10 * Mathf.Sin(Time.time * 10); var q = new Rect(v.x * W - size / 2, (1 - v.y) * H - size / 2, size, size); GUI.color = new Color(c.r + .3f, c.g, c.b, .55f); GUI.DrawTexture(q, disc); GUI.color = Color.white; Text(q, "!", 30, Color.white, TextAnchor.MiddleCenter, true);
        }

        /// Tutulabilecek yerler: sağ el sarı, sol el mavi; bakılan yer büyür, tutulan yer yeşildir.
        void Marks(Player p)
        {
            var c = Camera.main; if (!c || p.Marks.Count == 0) return; Color right = Amber, left = new Color(.35f, .72f, 1f);
            for (int pass = 0; pass < 2; pass++) for (int i = 0; i < p.Marks.Count; i++)
            {
                var m = p.Marks[i]; bool aim = i == p.Aim; if (aim != (pass == 1)) continue; var v = c.WorldToViewportPoint(m.At); if (v.z <= 0) continue; float x = v.x * W, y = (1 - v.y) * H, s = m.Taken ? 26 : aim ? 28 + 3 * Mathf.Sin(Time.time * 7) : 13; var k = m.Taken ? Green : m.Side == 1 ? right : left;
                GUI.color = new Color(0, 0, 0, aim || m.Taken ? .75f : .45f); GUI.DrawTexture(new Rect(x - s / 2 - 3, y - s / 2 - 3, s + 6, s + 6), disc); k.a = aim || m.Taken ? 1 : .8f; GUI.color = k; GUI.DrawTexture(new Rect(x - s / 2, y - s / 2, s, s), disc); GUI.color = Color.white;
                if (!aim) continue; string t = (m.Side == 1 ? L.T("Sağ el", "Right hand") : L.T("Sol el", "Left hand")) + " · " + GripRules.Name(m.Kind); var r = new Rect(x + 24, y - 15, 200, 30); if (r.xMax > W - 10) r.x = x - 224; Box(r, new Color(Ink.r, Ink.g, Ink.b, .85f)); Text(r, t, 16, k, TextAnchor.MiddleCenter, true);
            }
        }

        /// Bakılan kapı ya da pencere: hangisinin açılacağı üstünde yazar.
        void Opening(Player p)
        {
            var o = p.FocusOpen; var c = Camera.main; if (!o || !c || p.Reach) return; var v = c.WorldToViewportPoint(o.Spot.C); if (v.z <= 0) return; float x = Mathf.Clamp(v.x * W, 130, W - 130), y = Mathf.Clamp((1 - v.y) * H, 190, H - 220);
            var r = new Rect(x - 100, y - 17, 200, 34); Box(r, new Color(Ink.r, Ink.g, Ink.b, .85f)); Text(r, o.Name + " · " + (GameInput.Touch ? L.T("AL: ", "GRAB: ") : "<b>E</b> ") + o.Verb, 18, Amber, TextAnchor.MiddleCenter, true);
        }

        /// Öbür elin tutacağı yer, adamın yanından (soldan kayarak açılır).
        void HandPicture()
        {
            var v = g.View; if (!v || v.Show <= 0) return; bool t = GameInput.Touch; float w = t ? 270 : 370, h = w / HandView.Aspect, s = Mathf.SmoothStep(0, 1, v.Show); var r = new Rect(Mathf.Lerp(-w - 30, 20, s), 122, w, h); Color k = v.Side == 1 ? Amber : new Color(.35f, .72f, 1f);
            Box(new Rect(r.x - 5, r.y - 5, w + 10, h + 46), new Color(Ink.r, Ink.g, Ink.b, .96f)); GUI.DrawTexture(r, v.Picture, ScaleMode.StretchToFill, false);
            float size = 40 + 5 * Mathf.Sin(Time.time * 6), x = r.x + v.Point.x * w, y = r.y + (1 - v.Point.y) * h; if (r.Contains(new Vector2(x, y))) { GUI.color = new Color(k.r, k.g, k.b, .3f); GUI.DrawTexture(new Rect(x - size / 2, y - size / 2, size, size), disc); GUI.color = Color.white; }
            Text(new Rect(r.x + 10, r.yMax + 3, w - 20, 34), (v.Side == 1 ? L.T("Sağ el", "Right hand") : L.T("Sol el", "Left hand")) + " · " + GripRules.Name(v.Kind) + (t ? "" : L.T("   <b>E</b> tut", "   <b>E</b> grab")), 18, k, TextAnchor.MiddleLeft, true);
        }

        /// Öbür taşıyıcının yol tarifi, başının üstünde (ekranda değilse altta).
        void Directions(Job j)
        {
            if (Time.time > j.GuideUntil || !j.Partner) return; float x = W / 2, y = H - 330; var c = Camera.main; if (c) { var v = c.WorldToViewportPoint(j.Partner.Rig.HeadPos + Vector3.up * .38f); if (v.z > 0 && v.x > .16f && v.x < .84f && v.y > .3f && v.y < .72f) { x = v.x * W; y = (1 - v.y) * H - 30; } }
            var r = new Rect(x - 190, y - 24, 380, 48); Box(r, new Color(Paper.r, Paper.g, Paper.b, .95f)); var a = j.GuideArrow; if (a.x == 0 && a.y == 0) { Text(r, j.Guidance, 20, Ink, TextAnchor.MiddleCenter, true); return; }
            Text(new Rect(r.x + 8, r.y, 44, 48), a.x > .5f ? "►" : a.x < -.5f ? "◄" : a.y > .5f ? "▲" : "▼", 28, new Color(.75f, .35f, .05f), TextAnchor.MiddleCenter, true); Text(new Rect(r.x + 54, r.y, 316, 48), j.Guidance, 20, Ink, TextAnchor.MiddleLeft, true);
        }

        /// Geçici: geliştirme sırasında bütün tuşlar sağ altta durur. Kaldırmak için false yap.
        static readonly bool AllKeys = true;
        static readonly string[,] keys =
        {
            { "WASD", "Yürü", "Walk" }, { "Fare", "Bak", "Look" }, { "Shift", "Koş / yükle yavaş yürü", "Run / walk slowly with a load" }, { "E / sol tık", "Tut (iki kez), yere bırak", "Grab (twice), put down" }, { "E", "Baktığın kapıyı, pencereyi aç / kapat", "Open / close the door or window" }, { "S", "İlk eli koyunca: vazgeç", "After the first hand: let go" }, { "B", "Omzuna ya da sırtına al", "On your shoulder or back" },
            { "Boşluk / Ctrl", "Eşyayı kaldır / indir", "Raise / lower the item" }, { "Tekerlek", "Eşyayı kaldır / indir", "Raise / lower the item" }, { "Q / R", "Eşyayı sola / sağa çevir", "Turn the item left / right" }, { "Z / X", "Eşyayı yatır", "Tilt the item" }, { "C", "Eşyayı yana devir", "Roll the item" }, { "T", "Eşyayı düzelt", "Straighten the item" }, { "Sağ tık + fare", "Eşyayı serbest çevir", "Turn the item freely" },
            { "G", "Dinlen", "Rest" }, { "F", "Öbür adamı çağır / bıraktır", "Call / dismiss the other man" }, { "Tab", "Usta - çırak geçişi", "Switch boss / partner" }, { "V", "Birinci / üçüncü şahıs", "First / third person" }, { "Sol Alt + fare", "Başını uzat (birinci şahıs)", "Peek (first person)" }, { "K", "Serbest kamera", "Free camera" }, { "H", "Serbest kamerada yazıları gizle", "Hide text in free camera" }, { "N", "Ek görevi istemiyorum", "Refuse the extra task" }, { "Esc", "Duraklat", "Pause" },
        };
        static readonly string[] keysEn = { "WASD", "Mouse", "Shift", "E / left click", "E", "S", "B", "Space / Ctrl", "Wheel", "Q / R", "Z / X", "C", "T", "Right click + mouse", "G", "F", "Tab", "V", "Left Alt + mouse", "K", "H", "N", "Esc" };
        void Keys()
        {
            if (!AllKeys || GameInput.Touch) return; int n = keys.GetLength(0); const float row = 14, w = 292; var r = new Rect(W - w - 8, H - n * row - 16, w, n * row + 8); Box(r, new Color(Ink.r, Ink.g, Ink.b, .5f));
            for (int i = 0; i < n; i++) { float y = r.y + 4 + i * row; Text(new Rect(r.x + 6, y, 92, row), L.T(keys[i, 0], keysEn[i]), 11, Amber, TextAnchor.MiddleLeft, true); Text(new Rect(r.x + 100, y, w - 104, row), L.T(keys[i, 1], keys[i, 2]), 11, Paper, TextAnchor.MiddleLeft); }
        }

        /// Ev sahibinin sözü
        void Speech(Job j)
        {
            if (Time.time > j.SpeechUntil || string.IsNullOrEmpty(j.Speech)) return; float y = GameInput.Touch ? 270 : H - 262; var r = new Rect(W / 2 - 320, y, 640, 76); Box(r, new Color(Paper.r, Paper.g, Paper.b, .95f)); Text(new Rect(r.x + 22, r.y + 8, 596, 22), j.Speaker, 16, new Color(.62f, .22f, .3f), TextAnchor.UpperLeft, true); Text(new Rect(r.x + 22, r.y + 28, 596, 44), j.Speech, 19, Ink, TextAnchor.MiddleLeft);
        }

        /// Eğitim kutusu: oyun durur, okununca kapanır.
        void Lesson()
        {
            if (g.Cards.Count == 0) return; bool t = GameInput.Touch; string h, b;
            switch (g.Cards[0])
            {
                case 0: h = L.T("Taşıma", "Carrying"); b = t ? L.T("Sol tarafta parmağını kaydırarak yürü, sağ tarafta kaydırarak bak.\n\nEşyaya bak: noktalar tutulacak yerlerdir. AL düğmesine bir kez bas, ilk elini koyar; bir daha bas, öbür eliyle tutup kaldırır.\n\nElinde eşya varken bakış yalnızca kamerayı çevirir. Adam, <b>ileri yürürken</b> baktığın yöne döner.", "Slide on the left to walk, on the right to look.\n\nLook at an item: the dots are the places to hold. Press GRAB once for the first hand and again for the other hand to lift.\n\nWhile carrying, looking only turns the camera. The man turns to face it <b>when you walk forward</b>.") : L.T("<b>W A S D</b> ile yürü, fareyle bak. Eşyadaki noktalar tutulacak yerlerdir: <b>E</b> ile ilk elini koy, bir daha <b>E</b> ile öbür elinle tutup kaldır.\n\nElinde eşya varken fare yalnızca kamerayı çevirir. Adam, <b>W ile ileri giderken</b> baktığın yöne döner.\n\nDar yerde eşyayı <b>Q / R</b> ile çevir.", "Walk with <b>W A S D</b>, look with the mouse. The dots on an item are the places to hold: <b>E</b> puts the first hand, <b>E</b> again the other hand and lifts.\n\nWhile carrying, the mouse only turns the camera. The man turns to face it <b>when you walk forward with W</b>.\n\nIn tight spots turn the item with <b>Q / R</b>."); break;
                case 1: h = L.T("Eğilerek bırak!", "Bend to put it down!"); b = L.T("Yoksa belin ağrır ve eşya kırılabilir.\n\n", "Otherwise your back will hurt and the item may break.\n\n") + (t ? L.T("Bırakma düğmesine <b>bir kez</b> bas: hamal eğilir ve eşyayı yavaşça yere koyar. Bitene kadar bekle.\n\nEğilirken ikinci kez basarsan eşya elinden <b>düşer</b>.", "Press the release button <b>once</b>: he bends and lowers the item slowly. Wait until it is down.\n\nPressing again while bending <b>drops</b> it.") : L.T("<b>E</b> tuşuna <b>bir kez</b> bas: hamal eğilir ve eşyayı yavaşça yere koyar. Bitene kadar bekle.\n\nEğilirken ikinci kez basarsan eşya elinden <b>düşer</b>.", "Press <b>E</b> <b>once</b>: he bends and lowers the item slowly. Wait until it is down.\n\nPressing again while bending <b>drops</b> it.")); break;
                case 2: h = L.T("Yoruldun, dinlen", "You are tired, rest"); b = (t ? L.T("<b>DİNLEN</b> düğmesine bas", "Press <b>REST</b>") : L.T("<b>G</b> tuşuna bas", "Press <b>G</b>")) + L.T(": hamal eşyayı yere dayayıp soluklanır, bel ağrısı geçer. Merdivende de olur.\n\nDinlenmeden de gidebilirsin, ama belin ağrıdıkça yavaşlarsın.", ": he props the item on the floor and catches his breath, and the back pain fades. It works on the stairs too.\n\nYou can go on without resting, but the more it hurts the slower you get."); break;
                default: h = L.T("Eşya bir yere değiyor", "The item is touching something"); b = L.T("Üstteki kutu hangi tarafın değdiğini ve <b>ne yapman gerektiğini</b> yazar. Ok, gideceğin yönü gösterir. Ekrandaki ünlem değen yerdir.\n\n<b>Sarı</b>: yalnızca sürtüyor, zarar yok.\n<b>Kırmızı</b>: çarptın, eşya ya da duvar zarar gördü.", "The box at the top says which side touches and <b>what to do</b>. The arrow shows where to move. The exclamation mark is the contact point.\n\n<b>Yellow</b>: only rubbing, no damage.\n<b>Red</b>: you hit it, the item or the wall is damaged."); break;
            }
            Box(new Rect(-20, -20, W + 40, H + 40), new Color(0, 0, 0, .55f)); var r = new Rect(W / 2 - 310, 130, 620, 440); Box(r, new Color(Ink.r, Ink.g, Ink.b, .98f)); Box(new Rect(r.x, r.y, 620, 78), Amber); Text(new Rect(r.x + 34, r.y, 552, 78), h, 32, Ink, TextAnchor.MiddleLeft, true); Text(new Rect(r.x + 34, r.y + 102, 552, 240), b, 20, Color.white); if (Button(new Rect(r.x + 34, r.yMax - 84, 552, 58), L.T("Anladım", "Got it") + (t ? "" : L.T("  (Enter)", "  (Enter)")), Amber, Ink, true, 24)) g.CloseCard();
        }

        void FreeHint() { Text(new Rect(W / 2 - 560, AllKeys ? 18 : H - 46, 1120, 28), GameInput.Touch ? L.T("Serbest kamera: SERBEST ile çık", "Free camera: press FREE to leave") : L.T("SERBEST KAMERA   <b>WASD</b> uç   <b>Boşluk/Ctrl</b> yüksel–alçal   <b>Shift</b> hızlı   <b>H</b> bu yazıyı gizle   <b>K</b> çık", "FREE CAMERA   <b>WASD</b> fly   <b>Space/Ctrl</b> up–down   <b>Shift</b> fast   <b>H</b> hide this text   <b>K</b> leave"), 17, Color.white, TextAnchor.MiddleCenter); }
        /// Ek görev kutusu
        void Favour(Job j)
        {
            if (!j.Favour) return; var e = j.Errands[j.Asked - 1]; var r = GameInput.Touch ? new Rect(20, 222, 300, 76) : new Rect(W - 320, 122, 300, j.Delivered == j.Count ? 96 : 76); Box(r, new Color(.42f, .18f, .3f, .9f)); Text(new Rect(r.x + 18, r.y + 8, 264, 24), L.T("Ek görev", "Extra task"), 16, Paper); Text(new Rect(r.x + 18, r.y + 8, 264, 24), "+" + Tl(e.Pay), 18, Green, TextAnchor.UpperRight, true); Text(new Rect(r.x + 18, r.y + 36, 264, 30), e.Item.Name + " → " + Errand.Place(e.To.Room), 19, Color.white, TextAnchor.UpperLeft, true); if (!GameInput.Touch && r.height > 80) Text(new Rect(r.x + 18, r.y + 66, 264, 22), L.T("<b>N</b> istemiyorum, işi bitir", "<b>N</b> no thanks, finish the job"), 15, Paper);
            if (GameInput.Touch && Button(new Rect(r.x, r.yMax + 6, 140, 40), L.T("İstemiyorum", "No thanks"), Dim, Ink, true, 15)) j.Refuse();
        }

        void Hint(Player p)
        {
            if (g.Job.InZone && p.Mode != Grip.Lower) { var z = new Rect(W / 2 - 240, H - 204, 480, 34); Box(z, new Color(.1f, .45f, .2f, .92f)); Text(z, GameInput.Touch ? L.T("Doğru yerdesin, bırakabilirsin", "Right place, put it down") : L.T("Doğru yerdesin: <b>E</b> ile bırak, kendisi yerleşir", "Right place: press <b>E</b>, it settles by itself"), 18, Color.white, TextAnchor.MiddleCenter); }
            if (GameInput.Touch) return; string s; if (p.Shoulder == Haul.On) s = L.T("Sırtında taşıyorsun   <b>E</b> çömelip yere bırak   <b>Shift</b> yavaş", "Carrying on your back   <b>E</b> squat and put it down   <b>Shift</b> slow"); else if (p.Shoulder == Haul.Lower) s = L.T("Çömelip bırakıyorsun…", "Squatting to put it down…"); else if (p.Shoulder != Haul.No) s = L.T("Sırtına alıyorsun…", "Getting it on your back…"); else if (p.Item && p.Mode == Grip.Lower) s = L.T("Eğilerek yavaşça bırakıyorsun…   <b>Boşluk</b> vazgeç, kaldır", "Bending to put it down…   <b>Space</b> lift again"); else if (p.Item && p.Resting) s = L.T("<b>G</b> ya da yürü: taşımaya devam   <b>E</b> burada bırak", "<b>G</b> or walk: carry on   <b>E</b> leave it here"); else if (p.Item && p.OnTop) s = L.T("Omzunda taşıyorsun   <b>E</b> indirip yere bırak   <b>B</b> eline al", "Carrying on your shoulder   <b>E</b> take it down and put it on the floor   <b>B</b> back to your hands"); else if (p.Item && AllKeys) s = L.T("<b>E</b> eğilip bırak", "<b>E</b> put down") + (BackCarry.Can(p.Item.Def) ? L.T("   <b>B</b> sırtına al", "   <b>B</b> on your back") : GripRules.Shoulder(p.Item.Def) ? L.T("   <b>B</b> omzuna al", "   <b>B</b> on your shoulder") : "") + (p.Mate ? L.T("   <b>F</b> öbürünü çağır", "   <b>F</b> call the other man") : ""); else if (p.Item) s = (BackCarry.Can(p.Item.Def) ? L.T("<b>B</b> sırtına al   ", "<b>B</b> on your back   ") : GripRules.Shoulder(p.Item.Def) ? L.T("<b>B</b> omzuna al   ", "<b>B</b> on your shoulder   ") : "") + (p.First ? L.T("<b>Alt</b> + fare başını uzat   ", "<b>Alt</b> + mouse peek   ") : "") + L.T("<b>E</b> eğilip bırak   <b>Q/R</b> çevir   <b>Z/X</b> yatır   <b>C</b> devir   <b>Boşluk/Ctrl</b> kaldır–indir   <b>G</b> dinlen   <b>Shift</b> yavaş" + (p.Mate ? "   <b>F</b> çağır   <b>Tab</b> öbürüne geç" : "   <b>K</b> kamera"), "<b>E</b> put down   <b>Q/R</b> turn   <b>Z/X</b> tilt   <b>C</b> roll   <b>Space/Ctrl</b> lift–lower   <b>G</b> rest   <b>Shift</b> slow" + (p.Mate ? "   <b>F</b> call   <b>Tab</b> switch man" : ""));
            else if (p.Reach) s = L.T("Öbür elin için bir yere bak:   <b>E</b> tut ve kaldır   <b>S</b> vazgeç", "Look at a spot for the other hand:   <b>E</b> grab and lift   <b>S</b> let go");
            else if (p.Focus) s = p.Focus.Def.Name + L.T(":  <b>E</b> baktığın yerden tut", ":  <b>E</b> hold it where you look") + (BackCarry.Can(p.Focus.Def) ? L.T("     <b>B</b>  Sırtına al", "     <b>B</b>  Take it on your back") : GripRules.Shoulder(p.Focus.Def) ? L.T("     <b>B</b>  Omzuna al", "     <b>B</b>  Take it on your shoulder") : ""); else if (p.FocusSwitch >= 0 && !p.Pushing) s = L.T("<b>E</b>  Merdiven ışığını yak", "<b>E</b>  Turn on the stair light"); else return; if (p.Pushing && !p.Item) s = L.T("Yaslanıp itiyorsun: ileri yürümeyi sürdür", "Leaning in: keep walking to push"); Text(new Rect(W / 2 - 635, H - 166, 1270, 28), s, p.Item && p.Mode == Grip.Carry ? 16 : 18, Color.white, TextAnchor.MiddleCenter);
        }

        /// Hedefin ekrandaki yeri; kat farklıysa merdiveni gösterir.
        void Arrow(Job j, Player p)
        {
            var c = Camera.main; if (!c) return; Vector3 goal; bool outM = j.C.Has(Mod.MoveOut); var pl = j.Plan; string tag = "";
            if (p.Item) { if (outM) goal = new Vector3(pl.TruckX, 1.5f, pl.TruckBack - 1.5f); else { goal = Vector3.zero; float best = 1e9f; foreach (var s in j.Goals) if (s.Item == p.Item.Def.Id && !j.Items.Exists(i => i.Goal == s)) { float d = (s.Pos - p.Feet).sqrMagnitude; if (d < best) { best = d; goal = s.Pos; } } } }
            else { ItemBody n = null; float best = 1e9f; foreach (var i in j.Items) if (!i.Delivered && i.Carriers == 0 && (!i.Extra || i == j.Favour)) { float d = (i.transform.position - p.Feet).sqrMagnitude; if (d < best) { best = d; n = i; } } if (!n || best < 4) return; goal = n.transform.position; }
            // Farklı kattaysa önce merdivene, dışarıdaysa kapıya yönlendir
            float dy = goal.y - p.Feet.y; bool here = Mathf.Abs(dy) < 2.1f; if (!here) { float fy = Mathf.Round(p.Feet.y / 1.4f); bool mid = ((int)fy & 1) != 0; if (p.Feet.z < 0) goal = new Vector3(pl.SW / 2, 1.2f, .4f); else if (p.Feet.x > pl.Ax0) goal = new Vector3(pl.SW - .4f, p.Feet.y + 1.2f, pl.CorrZ); else goal = mid ? new Vector3(dy > 0 ? pl.W * 1.5f + pl.Gap : pl.W / 2, p.Feet.y + 1.2f, pl.S1 - .2f) : new Vector3(dy > 0 ? pl.W / 2 : pl.W * 1.5f + pl.Gap, p.Feet.y + 1.2f, pl.S0 + .2f); tag = dy > 0 ? "▲ " : "▼ "; }
            else if (goal.x > pl.Ax0 && p.Feet.x < pl.Ax0 && p.Feet.z > 0) goal = new Vector3(pl.Ax0, p.Feet.y + 1.2f, pl.CorrZ); else if (goal.z < -1 && p.Feet.x > pl.Ax0) goal = new Vector3(pl.SW, p.Feet.y + 1.2f, pl.CorrZ); else if (goal.z > 0 != p.Feet.z > 0) goal = new Vector3(pl.SW / 2, 1.2f, 0);
            var v = c.WorldToViewportPoint(goal); if (v.z < 0) { v.x = v.x < .5f ? .95f : .05f; v.y = .4f; } var at = new Vector2(Mathf.Clamp(v.x, .05f, .95f) * W, (1 - Mathf.Clamp(v.y, .24f, .82f)) * H); Box(new Rect(at.x - 38, at.y - 16, 76, 32), new Color(.1f, .45f, .25f, .85f)); Text(new Rect(at.x - 38, at.y - 16, 76, 32), tag + Mathf.RoundToInt((goal - p.Feet).magnitude) + " m", 17, Color.white, TextAnchor.MiddleCenter, true);
        }

        void Touches()
        {
            float k = GameInput.Scale; foreach (var b in GameInput.Buttons) { var p = GameInput.ScreenPos(b) / k; var r = new Rect(p.x - b.R, H - p.y - b.R, b.R * 2, b.R * 2); GUI.color = GameInput.Held(b.Id) ? new Color(1, .69f, .17f, .9f) : new Color(.08f, .1f, .12f, .62f); GUI.DrawTexture(r, disc); GUI.color = Color.white; Text(r, L.T(b.Tr, b.En), b.R > 50 ? 18 : 13, Color.white, TextAnchor.MiddleCenter, true); }
            if (GameInput.StickOn) { Vector2 o = GameInput.StickOrigin / k, n = o + GameInput.Move * 75; GUI.color = new Color(1, 1, 1, .16f); GUI.DrawTexture(new Rect(o.x - 85, H - o.y - 85, 170, 170), disc); GUI.color = new Color(1, 1, 1, .55f); GUI.DrawTexture(new Rect(n.x - 34, H - n.y - 34, 68, 68), disc); GUI.color = Color.white; }
        }

        void Pause()
        {
            Box(new Rect(-20, -20, W + 40, H + 40), new Color(0, 0, 0, .55f)); var r = new Rect(W / 2 - 200, 130, 400, 450); Box(r, new Color(Ink.r, Ink.g, Ink.b, .97f)); Text(new Rect(r.x, r.y + 28, 400, 44), L.T("Mola", "Paused"), 34, Color.white, TextAnchor.UpperCenter, true); float x = r.x + 40;
            if (Button(new Rect(x, r.y + 96, 320, 60), L.T("Devam et", "Resume"), Amber, Ink)) { abandon = false; g.Go(Screen_.Playing); } if (Button(new Rect(x, r.y + 172, 320, 54), L.T("Baştan başla", "Restart"), Paper, Ink)) { abandon = false; g.Retry(); } if (Button(new Rect(x, r.y + 242, 320, 54), L.T("Ayarlar", "Settings"), new Color(.24f, .28f, .31f), Color.white)) g.Go(Screen_.Settings);
            if (!abandon) { if (Button(new Rect(x, r.y + 312, 320, 54), L.T("İşi erken bitir", "End job early"), new Color(.24f, .28f, .31f), Color.white)) abandon = true; } else { Text(new Rect(x, r.y + 306, 320, 50), L.T("Yalnızca teslim edilenlerin parası ödenir.", "Only delivered items are paid."), 16, Amber, TextAnchor.MiddleCenter); if (Button(new Rect(x, r.y + 362, 320, 54), L.T("Evet, bitir", "Yes, end it"), Red, Color.white)) { abandon = false; g.Finish(); } }
        }

        /// İş bitti: ev sahibi "binayı da mahvettin" deyip ücreti kırmaya çalışır.
        void Bargain()
        {
            var d = g.Deal; if (d == null) return; var r = new Rect(W / 2 - 330, 96, 660, 520); Box(new Rect(-20, -20, W + 40, H + 40), new Color(0, 0, 0, .45f)); Box(r, new Color(Ink.r, Ink.g, Ink.b, .97f)); Text(new Rect(r.x + 40, r.y + 26, 580, 44), g.Job.C.Lady.Name, 30, Amber, TextAnchor.UpperLeft, true);
            Box(new Rect(r.x + 40, r.y + 78, 580, 128), Paper); Text(new Rect(r.x + 60, r.y + 84, 540, 116), "“" + d.Line + "”", 23, Ink, TextAnchor.MiddleLeft);
            Text(new Rect(r.x + 40, r.y + 226, 280, 26), L.T("Anlaşılan ücret", "Agreed pay"), 19, Dim); Text(new Rect(r.x + 40, r.y + 252, 280, 46), Tl(d.Full), 34, Color.white, TextAnchor.UpperLeft, true); Text(new Rect(r.x + 340, r.y + 226, 280, 26), L.T("Teklifi", "Her offer"), 19, Dim, TextAnchor.UpperRight); Text(new Rect(r.x + 340, r.y + 252, 280, 46), Tl(d.Offer), 34, d.Offer < d.Full ? Red : Green, TextAnchor.UpperRight, true);
            if (d.Done) { if (Button(new Rect(r.x + 40, r.y + 400, 580, 64), L.T("Parayı al", "Take the money"), Amber, Ink, true, 24)) g.Pay(); return; }
            if (Button(new Rect(r.x + 40, r.y + 322, 580, 56), L.T("Kabul et: ", "Accept: ") + Tl(d.Offer), Green, Ink, true, 22)) { d.Accept(); return; }
            if (Button(new Rect(r.x + 40, r.y + 392, 280, 56), L.T("Orta yolu bulalım", "Let's meet halfway"), Amber, Ink, !d.Last)) d.Halfway(); if (Button(new Rect(r.x + 340, r.y + 392, 280, 56), L.T("Tam ücreti isterim!", "I want full pay!"), Paper, Ink, !d.Last)) d.Insist();
            Text(new Rect(r.x + 40, r.y + 460, 580, 40), d.Last ? L.T("Son teklifi bu.", "This is her final offer.") : L.T("Diretirsen kızıp teklifi düşürebilir.", "Push too hard and she may lower the offer."), 16, Dim, TextAnchor.MiddleCenter);
        }

        void Result()
        {
            var q = g.Last; var r = new Rect(W / 2 - 290, 66, 580, 588); Box(r, new Color(Ink.r, Ink.g, Ink.b, .96f)); Text(new Rect(r.x, r.y + 24, 580, 46), q.Delivered == q.Count ? L.T("İş tamam!", "Job done!") : L.T("İş yarım kaldı", "Job unfinished"), 36, Color.white, TextAnchor.UpperCenter, true); for (int i = 0; i < 3; i++) Text(new Rect(r.x + 170 + i * 80, r.y + 74, 80, 70), "★", 56, i < q.Stars ? Amber : new Color(.28f, .3f, .32f), TextAnchor.MiddleCenter);
            float y = r.y + 160; Line(r, ref y, L.T("Teslim ücreti", "Delivery") + "  " + q.Delivered + "/" + q.Count, q.Base); Line(r, ref y, L.T("Süre bonusu", "Time bonus") + "  " + Clock(q.Seconds), q.TimeBonus); Line(r, ref y, L.T("Özen bonusu", "Care bonus"), q.CareBonus); if (q.Extra > 0) Line(r, ref y, L.T("Ek görev", "Extra task"), q.Extra); Line(r, ref y, L.T("Eşya hasarı", "Item damage") + "  %" + Mathf.RoundToInt((1 - q.Condition) * 100), -q.DamageCost); if (q.Haggled != 0) Line(r, ref y, L.T("Ev sahibiyle pazarlık", "Haggling with the hostess"), q.Haggled); y += 8; Text(new Rect(r.x + 50, y, 300, 44), L.T("Kazanç", "Earned"), 28, Color.white, TextAnchor.UpperLeft, true); Text(new Rect(r.x + 230, y, 300, 44), Tl(q.Total), 34, Green, TextAnchor.UpperRight, true); Text(new Rect(r.x + 50, y + 44, 480, 26), "+" + q.Xp + L.T(" ün puanı", " reputation points"), 18, Dim, TextAnchor.UpperRight);
            if (Button(new Rect(r.x + 50, r.yMax - 88, 480, 60), g.Trial != null ? L.T("Bölümlere dön (kayıt değişmedi)", "Back to chapters (save unchanged)") : L.T("Ofise dön", "Back to office"), Amber, Ink, true, 24)) g.Go(g.Trial != null ? Screen_.Chapters : Screen_.Office);
        }
        void Line(Rect r, ref float y, string t, int v) { Text(new Rect(r.x + 50, y, 340, 30), t, 20, Paper); Text(new Rect(r.x + 230, y, 300, 30), (v > 0 ? "+" : "") + Tl(v), 20, v < 0 ? Red : v > 0 ? Color.white : Dim, TextAnchor.UpperRight); y += 36; }
    }
}
