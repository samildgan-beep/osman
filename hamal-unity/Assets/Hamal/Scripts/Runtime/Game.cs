using System.Collections.Generic;
using System.IO;
using Hamal.Core;
using UnityEngine;

namespace Hamal
{
    public enum Screen_ { Title, Office, Shop, Settings, Playing, Paused, Result, Card, Chapters, Haggle }

    /// Oyun, hangi sahnede Oynat'a basılırsa basılsın kendini kurar; sahneye elle bir şey koymak gerekmez.
    public sealed class Game : MonoBehaviour
    {
        public static Game I; public HandView View; public Save Save; public Screen_ State = Screen_.Title; public Job Job; public List<Contract> Offers; public JobResult Last; public Haggle Deal; Screen_ back; Camera cam; Post post; float camDist = 2.7f, shake; public Save Trial; public bool Free, HideUi; Vector3 freeAt, freeVel; float freeYaw, freePitch; Vector3 pivot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (!I) new GameObject("HAMAL").AddComponent<Game>(); }

        static string SavePath { get { return Path.Combine(Application.persistentDataPath, "hamal.json"); } }

        void Awake()
        {
            I = this; DontDestroyOnLoad(gameObject); foreach (var c in Camera.allCameras) c.gameObject.SetActive(false); foreach (var l in Compat.Lights()) if (l.type == LightType.Directional) l.enabled = false;
            Time.fixedDeltaTime = .01f; Time.maximumDeltaTime = .1f; Physics.defaultSolverIterations = 10; Application.targetFrameRate = 60; Layers.Setup(); GripTable.Loaded = GripTable.Load(Resources.Load<TextAsset>("Grips").bytes); Load();
            cam = new GameObject("Kamera") { tag = "MainCamera" }.AddComponent<Camera>(); DontDestroyOnLoad(cam.gameObject); cam.gameObject.AddComponent<AudioListener>(); post = cam.gameObject.AddComponent<Post>(); cam.nearClipPlane = .06f; cam.farClipPlane = 140; cam.allowHDR = true; cam.clearFlags = CameraClearFlags.Skybox;
            View = HandView.Create(cam); gameObject.AddComponent<Hud>(); Go(Screen_.Title);
        }

        void Load()
        {
            foreach (string f in new[] { SavePath, SavePath + ".bak" })
                try { if (File.Exists(f)) { Save = JsonUtility.FromJson<Save>(File.ReadAllText(f)); if (Save != null) break; } } catch (System.Exception e) { Debug.LogWarning("Kayıt okunamadı: " + e.Message); }
            if (Save == null) { Save = new Save(); Save.Seed = Random.Range(1, 1000000); } Save.Repair(); ApplySettings();
        }
        public void Store()
        {
            try { string t = SavePath + ".tmp"; File.WriteAllText(t, JsonUtility.ToJson(Save, true)); if (File.Exists(SavePath)) File.Copy(SavePath, SavePath + ".bak", true); File.Copy(t, SavePath, true); File.Delete(t); } catch (System.Exception e) { Debug.LogError("Kayıt yazılamadı: " + e.Message); }
        }
        public void ApplySettings()
        {
            L.Turkish = Save.Language == 0; /* oyun İngilizcedir, Türkçe ayarlardan seçilir */ Sfx.Volume(Save.Volume); GameInput.Sensitivity = Save.Sensitivity; GameInput.InvertY = Save.InvertY; GameInput.LeftHanded = Save.LeftHanded;
        }

        void Replace(Job j) { if (Job) { Job.gameObject.SetActive(false); Destroy(Job.gameObject); } Job = j; }

        public void Go(Screen_ s)
        {
            if (s == Screen_.Settings) back = State; State = s; Time.timeScale = s == Screen_.Paused || s == Screen_.Card || s == Screen_.Settings && back == Screen_.Paused ? 0 : 1; GameInput.Clear();
            if (s == Screen_.Title || s == Screen_.Office || s == Screen_.Chapters) { if (s != Screen_.Chapters) Trial = null; if (Offers == null) Offers = Company.Offers(Save); if (!Job || !Job.Showcase) Replace(Job.Create(Offers[Offers.Count - 1].Sunny(), Save, true)); }
            Sfx.Music(s == Screen_.Playing ? .12f : .32f); Cursor.lockState = s == Screen_.Playing && !GameInput.Touch ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = s != Screen_.Playing;
        }
        /// Eğitim kutuları sırayla gösterilir; açıkken oyun durur.
        public readonly List<int> Cards = new List<int>();
        public void Card(int i) { Cards.Add(i); if (Trial != null) Save.Tips |= Trial.Tips; Store(); if (State == Screen_.Playing) Go(Screen_.Card); }
        public void CloseCard() { if (Cards.Count > 0) Cards.RemoveAt(0); Sfx.Ui("click"); Go(Cards.Count > 0 ? Screen_.Card : Screen_.Playing); }
        public void CloseSettings() { ApplySettings(); Store(); var b = back; Go(b); }
        public void Begin(Contract c) { Cards.Clear(); Free = HideUi = false; Replace(Job.Create(c, Trial ?? Save, false)); Job.Finished = Finish; pivot = Job.Player.Eye; Go(Cards.Count > 0 ? Screen_.Card : Screen_.Playing); }
        public void Finish()
        {
            if (Job.Player.Item) Job.Player.Release(); Last = Job.Result(); Free = HideUi = false; Deal = null;
            if (Last.Delivered == Last.Count && Last.Total >= 40) { Deal = new Haggle(Last.Total, Last.Condition, Job.Lady.Mind, Job.C.Seed); Go(Screen_.Haggle); Sfx.Ui(Deal.Done ? "success" : "bad"); } else Pay();
        }
        /// Pazarlık bitti (ya da hiç olmadı): para kasaya girer, sonuç ekranı açılır.
        public void Pay()
        {
            if (Deal != null) { if (!Deal.Done) Deal.Accept(); Company.Agree(Last, Deal.Offer); Deal = null; } if (Trial == null) { Company.Apply(Save, Last); Save.TutorialDone = true; Offers = null; Store(); } Go(Screen_.Result); Sfx.Ui(Last.Stars > 0 ? "cash" : "bad");
        }
        public void Retry() { var c = Job.C; Begin(c); }
        void OnApplicationPause(bool p) { if (p && State == Screen_.Playing) Go(Screen_.Paused); }
        void OnApplicationFocus(bool f) { if (!f && !Application.isEditor && State == Screen_.Playing) Go(Screen_.Paused); }

        void Update()
        {
            GameInput.Poll(State == Screen_.Playing); if (State == Screen_.Playing && Job && Job.Player) Fly();
            if (State == Screen_.Card) { if (GameInput.Pause || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) CloseCard(); return; }
            if (GameInput.Pause) { if (State == Screen_.Playing) Go(Screen_.Paused); else if (State == Screen_.Paused) Go(Screen_.Playing); else if (State == Screen_.Settings) CloseSettings(); else if (State == Screen_.Shop) Go(Screen_.Office); else if (State == Screen_.Chapters) Go(Screen_.Title); }
        }

        /// Serbest kamera (K): WASD ile uçar, fareyle bakar, Boşluk/Ctrl yükselir-alçalır, Shift hızlanır. H yazıları gizler.
        void Fly()
        {
            if (GameInput.Free) { Free = !Free; HideUi = false; freeVel = Vector3.zero; Job.Player.Rig.FirstPerson(!Free && Job.Player.First); if (Free) { freeAt = cam.transform.position; var e = cam.transform.eulerAngles; freeYaw = e.y; freePitch = Mathf.DeltaAngle(0, e.x); } else pivot = Job.Player.Eye; }
            if (!Free) return; if (GameInput.Hide) HideUi = !HideUi; float dt = Time.unscaledDeltaTime; freeYaw += GameInput.Look.x; freePitch = Mathf.Clamp(freePitch - GameInput.Look.y, -88, 88);
            var want = Quaternion.Euler(freePitch, freeYaw, 0) * new Vector3(GameInput.Move.x, 0, GameInput.Move.y) + Vector3.up * Mathf.Clamp(GameInput.Lift, -1, 1); freeVel = Vector3.Lerp(freeVel, want * (GameInput.Run ? 9 : 3), 1 - Mathf.Exp(-7 * dt)); freeAt += freeVel * dt;
            freeAt = new Vector3(Mathf.Clamp(freeAt.x, -35, 45), Mathf.Clamp(freeAt.y, .15f, 40), Mathf.Clamp(freeAt.z, -30, 30)); GameInput.Mute();
        }

        void LateUpdate()
        {
            Aim(); View.Tick(Job ? Job.Player : null, post, State == Screen_.Playing && !Free);
        }
        void Aim()
        {
            if (!Job) return; cam.backgroundColor = RenderSettings.fogColor; var p = Job.Player; post.Exposure = Job.C.Has(Mod.Night) ? 1.25f : 1.05f;
            if (!p) { float a = Time.unscaledTime * .05f + .4f; var c = new Vector3(Job.Plan.SW / 2 + 3, Job.Plan.FloorY * .4f + 1.5f, 1); var at = c + new Vector3(Mathf.Sin(a) * 7 - 3, 2.4f, -13.4f + Mathf.Cos(a) * 1.5f); cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(c - at)); cam.fieldOfView = 55; post.Strain = 0; return; }
            if (Free) { post.Strain = 0; post.Ao = .9f; cam.fieldOfView = 60; cam.transform.SetPositionAndRotation(freeAt, Quaternion.Euler(freePitch, freeYaw, 0)); return; }
            if (Time.timeScale == 0 && State != Screen_.Card) return; float dt = Time.deltaTime; if (p.Item && Time.time - p.Item.LastHit < .05f) shake = .035f; shake = Mathf.MoveTowards(shake, 0, dt * .1f); post.Strain = Mathf.Clamp01(Mathf.Max(p.Tired * 1.6f - .9f, p.Item ? (p.Back - 45) / 60 : 0)); var rot = p.LookRot;
            post.Ao = Job.C.Has(Mod.Night) ? .7f : .9f; if (p.First) { cam.fieldOfView = 72; cam.transform.SetPositionAndRotation(p.Rig.EyePos + rot * Vector3.forward * .03f + Vector3.up * p.HeadBob, rot); }
            else
            {   // Omuz üstü: eşya büyüdükçe yükselir, duvara girmez, karakter hiç saydamlaşmaz
                bool onBack = p.Shoulder != Haul.No; float big = onBack ? 1 : p.Item ? CarryMath.Extents(p.Hold, p.Item.Def.Size).y : 0; pivot = Vector3.Lerp(pivot, p.Feet + Vector3.up * (1.62f + Mathf.Clamp(big - .35f, 0, .5f)), 1 - Mathf.Exp(-18 * dt)); int mask = 1 << Layers.World; RaycastHit h; Vector3 side = rot * (p.OnTop && p.TopSide == 1 ? Vector3.left : Vector3.right); /* omuzdaki eşya görüşü kapatmasın */ float off = onBack ? .8f : p.Item ? .62f : .42f; if (Physics.SphereCast(pivot, .14f, side, out h, off, mask)) off = h.distance; var from = pivot + side * off;
                float want = onBack ? 3.3f : p.Item ? 2.9f : 2.5f; if (Physics.SphereCast(from, .16f, rot * Vector3.back, out h, want, mask)) want = Mathf.Max(.45f, h.distance); camDist = want < camDist ? want : Mathf.Lerp(camDist, want, 1 - Mathf.Exp(-4 * dt)); cam.fieldOfView = 62; cam.transform.SetPositionAndRotation(from + rot * Vector3.back * camDist, rot);
            }
            if (shake > 0) cam.transform.position += Random.insideUnitSphere * shake;
        }
    }
}
