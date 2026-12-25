using System.Collections.Generic;
using Hamal.Core;
using UnityEngine;

namespace Hamal
{
    /// Tek bir nakliye işi: binayı kurar, eşyaları koyar, teslimi ve zararı izler.
    public sealed class Job : MonoBehaviour
    {
        public Contract C; public BuildingPlan Plan; public Save Save; public Player Player; public Partner Partner; public readonly List<ItemBody> Items = new List<ItemBody>();
        public float Seconds, StairLight = 40; public int BuildingCost; public bool Showcase; public string Message = ""; public float MessageUntil; public bool MessageBad; public System.Action Finished; public Host Lady; public string Guidance = ""; public float GuideUntil; public Vector2 GuideArrow; public string Speech = "", Speaker = ""; public float SpeechUntil;
        /// Son temas: hangi taraf, nerede, ne kadar zarar
        public Side TouchSide; public Vector3 TouchAt; public float TouchUntil, TouchLoss; public int TouchCost;
        readonly List<Light> lamps = new List<Light>(); readonly Dictionary<Spot, GameObject> ghosts = new Dictionary<Spot, GameObject>(); Light sun; Material ghostMat, sky; ReflectionProbe probe; ParticleSystem rain; float tick, done;
        public int Delivered { get { return Items.FindAll(i => i.Delivered && !i.Extra).Count; } } public int Count { get { return Items.FindAll(i => !i.Extra).Count; } }
        /// Yeşil yerler: işin eşyaları ve açılan ek görevler
        public readonly List<Spot> Goals = new List<Spot>(); public List<Errand> Errands = new List<Errand>(); public int Asked, ErrandPay; readonly List<ItemBody> favours = new List<ItemBody>(); float ask, warn;
        public ItemBody Favour { get { return Asked > 0 && !favours[Asked - 1].Delivered && !refused ? favours[Asked - 1] : null; } } bool refused;
        public bool Dark { get { return C.Has(Mod.Night) || C.Has(Mod.Blackout) || StairLight <= 0; } }

        public static Job Create(Contract c, Save s, bool showcase)
        {
            var j = new GameObject("İş").AddComponent<Job>(); j.C = c; j.Save = s; j.Showcase = showcase; j.Plan = c.Plan(); j.Build(); return j;
        }

        void Build()
        {
            var world = new GameObject("Bina") { layer = Layers.World }; world.transform.SetParent(transform, false); MeshKitUnity.Combine(Plan.Boxes, world.transform, false, .006f);
            foreach (var b in Plan.Boxes)
            {
                if (b.Kind == Solid.Visual) continue; var host = world;
                if (b.Kind == Solid.PlayerOnly || b.Pitch != 0) { host = new GameObject("Eğik") { layer = b.Kind == Solid.PlayerOnly ? Layers.Ramp : Layers.World }; host.transform.SetParent(world.transform, false); host.transform.SetPositionAndRotation(b.C, Quaternion.Euler(b.Pitch, 0, 0)); host.AddComponent<BoxCollider>().size = b.S; }
                else { var k = host.AddComponent<BoxCollider>(); k.center = b.C; k.size = b.S; }
            }
            Lighting(); foreach (var d in Plan.Doors) AutoDoor.Create(this, d);
            var from = C.Has(Mod.MoveOut) ? Plan.Spots : Plan.TruckSpots; foreach (var p in from) Items.Add(ItemBody.Create(this, ItemCatalog.Get(p.Item), p.Pos, p.Yaw));
            if (!C.Has(Mod.MoveOut) && !Showcase)
            {
                ghostMat = Mats.Ghost(new Color(.25f, 1, .55f)); foreach (var p in Plan.Spots) Goal(p);
                Errands = Errand.For(C, Plan); foreach (var e in Errands) { var b = ItemBody.Create(this, e.Item, e.From.Pos, e.From.Yaw); b.Extra = true; Items.Add(b); favours.Add(b); }
            }
            foreach (var p in Plan.Props) Decor(p); foreach (var q in Plan.Decor) ArtKit.Decor(q, transform); if (C.Has(Mod.Cat)) Cat.Create(this);
            if (Showcase) { Extra.Create(transform, "usta", new Vector3(Plan.SW / 2 + 1.9f, 0, -2.2f), 195, null); Extra.Create(transform, "cirak", new Vector3(Plan.SW / 2 + 3.1f, 0, -1.7f), 215, "box"); Extra.Create(transform, C.Lady.Id, new Vector3(Plan.SW / 2 + .2f, 0, -1.3f), 185, null); return; }
            Player = Player.Create(this); if (Save.HasPartner) Partner = Partner.Create(this, Player); Lady = Host.Create(this); if (Save.Tip(0)) Game.I.Card(0); if (Save.Tip(1)) Game.I.Card(1);
            Say(C.Has(Mod.MoveOut) ? L.T("Dairedeki eşyaları kamyonete taşı.", "Move everything from the flat into the truck.") : L.T("Eşyaları kamyonetten al, " + (C.Floor == 0 ? "zemin kattaki" : C.Floor + ". kattaki") + " yeşil yerlerine koy.", "Take the items from the truck to the green spots on floor " + C.Floor + "."), false); MessageUntil = Time.time + 9;
        }

        void Goal(Spot p)
        {
            Goals.Add(p); var d = ItemCatalog.Get(p.Item); GameObject g; if (d.Art) { g = new GameObject("Hedef " + d.Id); g.transform.SetParent(transform, false); ArtKit.Build(d.Id, g.transform, ghostMat); } else { var k = new MeshKit(); foreach (var b in ItemCatalog.Model(d)) k.Box(b.C, b.S, Quaternion.identity, Color.white, .01f); g = k.Object("Hedef " + d.Id, transform, ghostMat); g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } g.transform.SetPositionAndRotation(p.Pos, Quaternion.Euler(0, p.Yaw, 0)); ghosts[p] = g;
        }

        void Lighting()
        {
            bool night = C.Has(Mod.Night), wet = C.Has(Mod.Rain); UnityEngine.Rendering.GraphicsSettings.lightsUseLinearIntensity = true; sun = new GameObject("Güneş").AddComponent<Light>(); sun.transform.SetParent(transform, false); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.renderMode = LightRenderMode.ForcePixel; sun.shadowBias = .03f; sun.shadowNormalBias = .3f; sun.transform.rotation = Quaternion.Euler(night ? 55 : 42, 28, 0); sun.color = night ? new Color(.45f, .55f, .85f) : wet ? new Color(.75f, .8f, .88f) : new Color(1, .93f, .8f); sun.intensity = night ? .3f : wet ? .35f : 1.1f;
            RenderSettings.sun = sun; var fog = night ? new Color(.035f, .05f, .1f) : wet ? new Color(.5f, .55f, .6f) : new Color(.62f, .76f, .88f); sky = new Material(Resources.Load<Shader>("HamalSky")); sky.SetColor("_Horizon", fog); sky.SetColor("_Top", night ? new Color(.012f, .02f, .055f) : wet ? new Color(.36f, .41f, .47f) : new Color(.17f, .38f, .74f)); sky.SetColor("_SunColor", night ? new Color(.75f, .82f, 1) : wet ? new Color(.62f, .66f, .7f) : new Color(1, .93f, .8f)); sky.SetVector("_SunDir", -sun.transform.forward); sky.SetFloat("_Cloud", wet ? .95f : night ? .34f : .46f); sky.SetFloat("_Night", night ? 1 : 0); RenderSettings.skybox = sky; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; float k = night ? .55f : wet ? .85f : 1; var tint = night ? new Color(.6f, .7f, 1) : Color.white; ambient = new[] { new Color(.6f, .7f, .83f) * tint * k, new Color(.55f, .59f, .64f) * tint * k, new Color(.5f, .48f, .45f) * tint * k }; Ambient(1);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = wet ? .018f : .008f; RenderSettings.fogColor = fog; QualitySettings.shadowDistance = 42; QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowCascades = Application.isMobilePlatform ? 2 : 4; QualitySettings.shadowResolution = UnityEngine.ShadowResolution.VeryHigh; QualitySettings.pixelLightCount = 12; if (!Application.isMobilePlatform) QualitySettings.antiAliasing = 4; Mats.Wet(wet ? 1 : 0);
            foreach (var l in Plan.Lamps) { var o = new GameObject("Lamba").AddComponent<Light>(); o.transform.SetParent(transform, false); o.transform.position = l.Pos + Vector3.down * .12f; o.range = l.Range; o.intensity = 0; o.enabled = false; o.color = new Color(1, .84f, .62f); o.renderMode = LightRenderMode.ForcePixel; lamps.Add(o); }
            if (night) MeshKitUnity.Combine(Plan.LitWindows, transform, false, 0);
            if (night) foreach (var p in Plan.LampPosts) { var o = new GameObject("Sokak lambası").AddComponent<Light>(); o.transform.SetParent(transform, false); o.transform.SetPositionAndRotation(p, Quaternion.Euler(90, 0, 0)); o.type = LightType.Spot; o.spotAngle = 135; o.range = 13; o.intensity = 7; o.color = new Color(1, .72f, .42f); o.shadows = Application.isMobilePlatform ? LightShadows.None : LightShadows.Soft; o.renderMode = LightRenderMode.ForcePixel; }
            probe = new GameObject("Yansıma").AddComponent<ReflectionProbe>(); probe.transform.SetParent(transform, false); probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime; probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting; probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces; probe.resolution = 128; probe.size = Vector3.one * 120; probe.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.Skybox; probe.backgroundColor = RenderSettings.fogColor; probe.transform.position = new Vector3(Plan.SW / 2, 1.7f, -2);
        }

        /// Gök, ufuk ve yerden gelen dolgu ışığı; içeride kısılır.
        Color[] ambient; float indoors; readonly List<int> near = new List<int>(); static int LampLimit { get { return Application.isMobilePlatform ? 3 : 6; } }
        void Ambient(float k) { RenderSettings.ambientSkyColor = ambient[0] * k; RenderSettings.ambientEquatorColor = ambient[1] * k; RenderSettings.ambientGroundColor = ambient[2] * k; }

        void Decor(PropSpec p)
        {
            var k = new List<Box>(); Color blue = new Color(.2f, .4f, .65f); float h = .5f;
            if (p.Kind == "shoes") { h = .16f; for (int i = 0; i < 4; i++) k.Add(new Box(new Vector3(-.15f + i * .1f, .06f, i / 2 * .05f), new Vector3(.08f, .11f, .27f), Mat.Rubber, i < 2 ? new Color(.2f, .13f, .1f) : blue, Solid.Visual)); }
            
            var g = new GameObject(p.Kind) { layer = Layers.Prop }; g.transform.SetParent(transform, false); g.transform.position = p.Pos; if (k.Count > 0) MeshKitUnity.Combine(k, g.transform, true, .02f); else { string id = p.Kind == "vase" ? "vase" : "d_pot"; var a = new GameObject(id).transform; a.SetParent(g.transform, false); float size = h / ArtKit.Size(id).y; a.localScale = Vector3.one * size; a.localPosition = new Vector3(0, h / 2, 0); ArtKit.Build(id, a, null); } var c = g.AddComponent<BoxCollider>(); c.center = new Vector3(0, h / 2, 0); c.size = new Vector3(p.Kind == "shoes" ? .42f : .26f, h, .28f); var b = g.AddComponent<Rigidbody>(); b.mass = 3; b.interpolation = RigidbodyInterpolation.Interpolate;
            var r = g.AddComponent<Prop>(); r.OnHit = s => { if (s < .7f || p.Kind == "shoes") return; Fx.Glass(g.transform.position + Vector3.up * .2f); Sfx.Play("glass", g.transform.position, .8f, 1.2f); BuildingDamage(p.Cost, g.transform.position); Say(L.T("Saksı kırıldı! −", "You broke a pot! −") + p.Cost + " ₺", true); g.SetActive(false); };
        }

        public void Say(string m, bool bad) { Message = m; MessageBad = bad; MessageUntil = Time.time + 3.5f; }
        public void BuildingDamage(int cost, Vector3 at) { BuildingCost += cost; }
        public void Tip(int i) { if (!Showcase && Save.Tip(i)) Game.I.Card(i); }
        public void HostSay(Talk t) { if (Lady) Lady.Say(t); }

        /// Taşınan eşya bir yere değdi: yönü ve zararı arayüze yazar.
        public void Touched(ItemBody it, Vector3 at, Vector3 normal, float loss, int cost)
        {
            if (loss > .03f) HostSay(Talk.Hurt); else if (cost > 0) HostSay(Talk.Wall); if (!Player || Player.Item != it) return;
            var side = ContactAdvice.Where(Quaternion.Euler(0, -Player.LookYaw, 0) * (at - it.transform.position), CarryMath.Extents(Quaternion.Euler(0, Player.Yaw - Player.LookYaw, 0) * Player.Hold, it.Def.Size), normal.y); // sağ-sol, ekranda görülen yöndür
            if (side == Side.Bottom && Player.Mode != Grip.Carry) return;
            bool hard = loss > .004f || cost > 0; if (!hard && Time.time < TouchUntil && (TouchLoss > 0 || TouchCost > 0)) return; TouchSide = side; TouchAt = at; TouchLoss = loss; TouchCost = cost; TouchUntil = Time.time + (hard ? 2.6f : 1.1f); Tip(3);
        }
        public void PressSwitch() { Sfx.Play("switch", Player.Eye, .7f, 1); if (C.Has(Mod.Blackout)) Say(L.T("Elektrik kesik.", "The power is out."), true); else StairLight = 45; }

        void Update()
        {
            var cam = Camera.main; if (!cam) return; if (probe && (tick -= Time.deltaTime) <= 0) { tick = 2.5f; if (Player) probe.transform.position = Player.Eye; probe.RenderProbe(); }
            var eye = cam.transform.position; indoors = Mathf.MoveTowards(indoors, eye.z > .1f && eye.z < Plan.D && eye.x > 0 && eye.x < Plan.Ax1 ? 1 : 0, Time.deltaTime * 2); Ambient(Mathf.Lerp(1, .72f, indoors));
            // Yalnızca en yakın birkaç lamba yanar. Bina tek ağ olduğundan her lamba bütün binayı yeniden çizdirir.
            StairLight -= Showcase ? 0 : Time.deltaTime; bool power = !C.Has(Mod.Blackout); near.Clear(); for (int i = 0; i < lamps.Count; i++) if (power && (!Plan.Lamps[i].Stair || StairLight > 0)) near.Add(i);
            near.Sort((x, y) => (lamps[x].transform.position - eye).sqrMagnitude.CompareTo((lamps[y].transform.position - eye).sqrMagnitude)); for (int i = 0; i < lamps.Count; i++)
            {
                int rank = near.IndexOf(i); float d = (lamps[i].transform.position - eye).magnitude, f = Plan.Lamps[i].Stair && StairLight < 4 && StairLight > 0 ? (Mathf.PerlinNoise(Time.time * 9, i) > .4f ? 1 : .5f) : 1;
                float want = rank >= 0 && rank < LampLimit ? 2 * f * Mathf.Clamp01((11 - d) / 2.5f) : 0; lamps[i].intensity = power ? Mathf.MoveTowards(lamps[i].intensity, want, Time.deltaTime * 14) : 0; lamps[i].enabled = lamps[i].intensity > .01f;
            }
            if (Showcase) return; if (!Game.I.Free) Seconds += Time.deltaTime;
            if (C.Has(Mod.Rain)) { if (!rain) rain = Fx.Rain(transform); rain.transform.position = new Vector3(cam.transform.position.x, Mathf.Max(18, cam.transform.position.y + 8), Mathf.Min(cam.transform.position.z, -3)); }
            foreach (var it in Items) Deliver(it);
            Favours(); if (Delivered == Count && (Asked == Errands.Count && !Favour || refused)) { done += Time.deltaTime; if (done > 1.6f && Finished != null) { var f = Finished; Finished = null; f(); } } else done = 0;
        }

        void Deliver(ItemBody it)
        {
            if (it.Carriers > 0) { if (it.Delivered) it.Delivered = false; return; }
            bool still = Compat.Vel(it.Body).sqrMagnitude < .02f && it.Body.angularVelocity.sqrMagnitude < .05f;
            if (C.Has(Mod.MoveOut)) { bool inside = still && Plan.InTruck(it.transform.position); if (inside && !it.Delivered) Celebrate(it); it.Delivered = inside; return; }
            if (it.Delivered || !still) return;
            // Yeşil yere yakın bırakmak yeter: yönü, yatıklığı önemli değildir; en yakın boş yere kendisi yerleşir
            Spot best = null; float near = 1e9f; foreach (var s in Goals) if (Fits(it, s)) { float d = (it.transform.position - s.Pos).sqrMagnitude; if (d < near) { near = d; best = s; } }
            if (best == null) return; foreach (var c in Physics.OverlapBox(best.Pos, it.Def.Size * .44f, Quaternion.Euler(0, best.Yaw, 0), 1 << Layers.Item)) if (c != it.Col) { if (Time.time > warn) { warn = Time.time + 6; Say(L.T("Yeşil yerde başka bir eşya duruyor, önce onu çek.", "Another item is on the green spot. Move it first."), true); } return; }
            it.Goal = best; it.Delivered = true; it.Body.isKinematic = true; Player.Pass(it); if (Partner) Partner.Pass(it); Celebrate(it); StartCoroutine(Settle(it, best));
        }
        /// Eşya bu yeşil yere bırakılabilir mi? Arada duvar varsa sayılmaz.
        bool Fits(ItemBody it, Spot s)
        {
            if (s.Item != it.Def.Id || !Delivery.Near(it.transform.position, it.Def.Size, s) || Items.Exists(o => o != it && o.Goal == s)) return false; var d = it.transform.position - s.Pos; d.y = 0; Vector3 up = Vector3.up * .25f; return d.magnitude < .45f || !Physics.Linecast(it.transform.position + up, s.Pos + up, 1 << Layers.World);
        }
        /// Elindeki eşya şu an bırakılsa teslim olur mu?
        public bool InZone { get; private set; }

        public void Refuse() { if (!Favour || Player.Item == Favour) return; refused = true; ghostsRefresh = true; Say(L.T("Ek görevi geri çevirdin.", "You turned the favour down."), false); }
        /// İlk teslimden sonra, el boşken ev sahibi ek ricada bulunur; N ile geri çevrilebilir.
        void Favours()
        {
            if (GameInput.No) Refuse();
            if (refused || Asked >= Errands.Count || Favour || Player.Item || Delivered < Mathf.Min(Asked + 1, Count) || Delivered < Count && !HostPath.InFlat(Plan, Player.FeetNow)) { ask = 0; return; }
            if ((ask += Time.deltaTime) < 3) return; ask = 0; var e = Errands[Asked]; favours[Asked].Open = true; Asked++; Goal(e.To); ghostsRefresh = true; Lady.Ask(e.Ask); Sfx.Ui("click"); Say(L.T("Ek görev: ", "Extra task: ") + e.Item.Name + " → " + Errand.Place(e.To.Room) + "  +" + e.Pay + " ₺", false); MessageUntil = Time.time + 7;
        }
        System.Collections.IEnumerator Settle(ItemBody it, Spot s) { var p = it.transform.position; var q = it.transform.rotation; float lift = .04f + (1 - Mathf.Clamp01(it.transform.up.y)) * .3f; for (float t = 0; t < 1 && it.Delivered; t += Time.deltaTime * 3) { float k = Mathf.SmoothStep(0, 1, t); it.transform.SetPositionAndRotation(Vector3.Lerp(p, s.Pos, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * lift), Quaternion.Slerp(q, Quaternion.Euler(0, s.Yaw, 0), k)); yield return null; } }
        void Celebrate(ItemBody it) { ghostsRefresh = true; if (it.Extra) { int pay = Mathf.RoundToInt(Errands[favours.IndexOf(it)].Pay * it.Condition); ErrandPay += pay; ask = 0; } HostSay(Items.TrueForAll(i => i == it || i.Delivered) ? Talk.Bye : Talk.Done); Sfx.Ui("success"); Fx.Confetti(it.transform.position + Vector3.up * it.Def.Size.y / 2); Say(it.Def.Name + L.T(" teslim edildi — sağlamlık %", " delivered — condition ") + Mathf.RoundToInt(it.Condition * 100) + L.T("", "%"), false); }
        bool ghostsRefresh;
        void LateUpdate()
        {
            InZone = Player && Player.Item && Goals.Exists(g => Fits(Player.Item, g)); if (ghostMat) { ghostMat.SetFloat("_Alpha", InZone ? .42f : .16f); ghostMat.SetColor("_Tint", InZone ? new Color(.55f, 1, .25f) : new Color(.25f, 1, .55f)); }
            if (!ghostsRefresh && Player && !Player.Item) return; ghostsRefresh = false; foreach (var g in ghosts) { bool free = !Items.Exists(i => i.Goal == g.Key); bool hot = !Player || !Player.Item || Player.Item.Def.Id == g.Key.Item; bool open = !refused || Plan.Spots.Contains(g.Key); g.Value.SetActive(free && hot && open); }
        }

        public JobResult Result() { var q = new List<float>(); foreach (var i in Items) if (i.Delivered && !i.Extra) q.Add(i.Condition); return Company.Settle(C, q, Seconds, BuildingCost, ErrandPay); }
        void OnDestroy() { if (sky) Destroy(sky); if (ghostMat) Destroy(ghostMat); }
    }

    /// Yaklaşınca açılan, eşya aradayken kapanmayan kapı kanadı.
    public sealed class AutoDoor : MonoBehaviour
    {
        DoorSpec d; Job job; float open; Rigidbody body;
        public static void Create(Job j, DoorSpec d)
        {
            var g = new GameObject("Kapı") { layer = Layers.World }; g.transform.SetParent(j.transform, false); g.transform.SetPositionAndRotation(d.Hinge, Quaternion.Euler(0, d.Yaw, 0)); float w = d.Width, h = d.Height; var c = new Color(.18f, .3f, .27f); var k = new List<Box>();
            k.Add(new Box(new Vector3(w / 2, .2f, 0), new Vector3(w, .38f, .045f), Mat.Metal, c, Solid.Visual)); k.Add(new Box(new Vector3(w / 2, h - .06f, 0), new Vector3(w, .1f, .045f), Mat.Metal, c, Solid.Visual)); foreach (float x in new[] { .035f, w - .035f }) k.Add(new Box(new Vector3(x, h / 2, 0), new Vector3(.07f, h - .02f, .05f), Mat.Metal, c, Solid.Visual));
            k.Add(new Box(new Vector3(w / 2, h / 2 + .13f, 0), new Vector3(w - .12f, h - .5f, .012f), Mat.Glass, new Color(.75f, .9f, .88f), Solid.Visual)); for (int i = 1; i < 4; i++) k.Add(new Box(new Vector3(w * i / 4, h / 2 + .13f, .015f), new Vector3(.015f, h - .5f, .015f), Mat.Metal, c, Solid.Visual)); k.Add(new Box(new Vector3(w - .1f, 1.05f, -.05f), new Vector3(.03f, .3f, .05f), Mat.Metal, new Color(.8f, .7f, .4f), Solid.Visual)); MeshKitUnity.Combine(k, g.transform, true, .006f);
            var b = g.AddComponent<BoxCollider>(); b.center = new Vector3(w / 2, h / 2, 0); b.size = new Vector3(w, h - .03f, .05f); var a = g.AddComponent<AutoDoor>(); a.d = d; a.job = j; a.body = g.AddComponent<Rigidbody>(); a.body.isKinematic = true;
        }
        void FixedUpdate()
        {
            float near = 99; if (job.Player) near = Flat(job.Player.FeetNow); if (job.Partner) near = Mathf.Min(near, Flat(job.Partner.FeetNow));
            bool want = near < 2.6f || open > 0 && (near < 4 || Physics.CheckBox(d.Hinge + new Vector3(0, 1.1f, -.4f), new Vector3(1, 1, .9f), Quaternion.identity, 1 << Layers.Item)); open = Mathf.MoveTowards(open, want ? 1 : 0, Time.fixedDeltaTime * 1.6f); body.MoveRotation(Quaternion.Euler(0, d.Yaw + d.OpenYaw * Mathf.SmoothStep(0, 1, open), 0));
        }
        float Flat(Vector3 p) { p -= d.Hinge; return Mathf.Abs(p.y) > 1.5f ? 99 : new Vector2(p.x, p.z).magnitude; }
    }

    /// Sahanlıkta dolaşan kedi: yaklaşınca kenara çekilir, çarpılırsa ceza yazar.
    public sealed class Cat : MonoBehaviour
    {
        Job job; float t, wait, cool; readonly List<Transform> legs = new List<Transform>(); Transform tail; Rigidbody body;
        public static void Create(Job j)
        {
            var g = new GameObject("Kedi") { layer = Layers.Prop }; g.transform.SetParent(j.transform, false); g.transform.position = j.Plan.CatA; var c = g.AddComponent<Cat>(); c.job = j; Color o = new Color(.9f, .52f, .18f), w = new Color(.97f, .93f, .86f); var m = Mats.Get(Mat.Fabric, true); var k = new MeshKit();
            k.Tube(new Vector3(0, .2f, -.13f), new Vector3(0, .21f, .12f), .078f, .07f, o); k.Sphere(new Vector3(0, .29f, .2f), new Vector3(.068f, .06f, .062f), o); k.Sphere(new Vector3(0, .272f, .25f), new Vector3(.03f, .022f, .025f), w); foreach (int s in new[] { -1, 1 }) { k.Tube(new Vector3(s * .04f, .33f, .19f), new Vector3(s * .046f, .372f, .19f), .02f, .004f, o, 8); k.Sphere(new Vector3(s * .027f, .303f, .252f), Vector3.one * .011f, new Color(.1f, .25f, .08f), 8); } k.Object("Gövde", g.transform, m);
            for (int i = 0; i < 4; i++) { k = new MeshKit(); k.Tube(Vector3.zero, Vector3.down * .15f, .024f, .019f, i > 1 ? w : o, 8); var l = k.Object("Bacak", g.transform, m).transform; l.localPosition = new Vector3(i % 2 == 0 ? -.045f : .045f, .17f, i < 2 ? .1f : -.11f); c.legs.Add(l); } k = new MeshKit(); k.Tube(Vector3.zero, new Vector3(0, .26f, -.09f), .02f, .013f, o, 8); c.tail = k.Object("Kuyruk", g.transform, m).transform; c.tail.localPosition = new Vector3(0, .24f, -.18f);
            var b = g.AddComponent<BoxCollider>(); b.center = new Vector3(0, .2f, .03f); b.size = new Vector3(.17f, .36f, .5f); c.body = g.AddComponent<Rigidbody>(); c.body.isKinematic = true; c.body.interpolation = RigidbodyInterpolation.Interpolate;
            var p = g.AddComponent<Prop>(); p.Soft = true; p.OnHit = s => { if (Time.time < c.cool || s < .4f) return; c.cool = Time.time + 3; Sfx.Play("meow", g.transform.position, 1, 1.25f); j.BuildingDamage(30, g.transform.position); j.Say(L.T("Kediye dikkat! −30 ₺", "Mind the cat! −30 ₺"), true); };
        }
        void FixedUpdate()
        {
            Vector3 a = job.Plan.CatA, b = job.Plan.CatB, pos = body.position; bool scared = job.Player && (job.Player.FeetNow - pos).magnitude < 1.5f; Vector3 goal = scared ? ((a - job.Player.FeetNow).sqrMagnitude > (b - job.Player.FeetNow).sqrMagnitude ? a : b) : t > 0 ? b : a; if (t == 0) t = 1; var d = goal - pos; d.y = 0; float v = 0;
            if (d.magnitude < .06f) { wait += Time.fixedDeltaTime; if (wait > 4) { wait = 0; t = -t; } } else if (scared || wait <= 0) v = scared ? 1.7f : .45f; else wait = Mathf.Max(0, wait - Time.fixedDeltaTime);
            if (v > 0) { body.MovePosition(pos + Vector3.ClampMagnitude(d, v * Time.fixedDeltaTime)); body.MoveRotation(Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(d), 400 * Time.fixedDeltaTime)); }
            for (int i = 0; i < 4; i++) legs[i].localRotation = Quaternion.Euler(Mathf.Sin(Time.time * (6 + v * 9) + (i == 0 || i == 3 ? 0 : Mathf.PI)) * (v > 0 ? 28 : 0), 0, 0); tail.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 2.2f) * 22);
        }
    }
}
