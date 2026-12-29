using System.Collections.Generic;
using Hamal.Core;
using UnityEngine;

namespace Hamal
{
    public static class Fx
    {
        static ParticleSystem chips, glass, confetti;
        static ParticleSystem Make(string name, Mat mat, float size, float life, float gravity)
        {
            var g = new GameObject(name); Object.DontDestroyOnLoad(g); var p = g.AddComponent<ParticleSystem>(); p.Stop(); var m = p.main; m.playOnAwake = false; m.loop = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startSize = new ParticleSystem.MinMaxCurve(size * .4f, size); m.startLifetime = new ParticleSystem.MinMaxCurve(life * .5f, life); m.gravityModifier = gravity; m.maxParticles = 600; m.startRotation3D = true;
            var e = p.emission; e.enabled = false; var sh = p.shape; sh.enabled = false; var r = g.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Mesh; var k = new MeshKit(); k.Box(Vector3.zero, new Vector3(1, .25f, .7f), Quaternion.identity, Color.white, 0); r.mesh = k.Build(name); r.sharedMaterial = Mats.Get(mat, true); return p;
        }
        static void Burst(ParticleSystem p, Vector3 at, int n, float speed, System.Func<Color> c)
        {
            for (int i = 0; i < n; i++) { var v = Random.onUnitSphere * speed * Random.Range(.4f, 1); v.y = Mathf.Abs(v.y); p.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * .08f, velocity = v, startColor = c(), rotation3D = Random.insideUnitSphere * 180, angularVelocity3D = Random.insideUnitSphere * 300 }, 1); }
        }
        public static void Chips(Vector3 at, float mass) { if (!chips) chips = Make("Toz", Mat.Plaster, .035f, .8f, 1); Burst(chips, at, 6 + (int)(mass / 12), 1.4f, () => new Color(.85f, .8f, .72f) * Random.Range(.7f, 1)); }
        public static void Glass(Vector3 at) { if (!glass) glass = Make("Cam", Mat.Enamel, .06f, 2.5f, 1); Burst(glass, at, 70, 2.6f, () => new Color(.75f, .92f, .95f)); }
        public static void Confetti(Vector3 at) { if (!confetti) confetti = Make("Konfeti", Mat.Cardboard, .07f, 3.5f, .35f); Burst(confetti, at, 90, 4, () => Color.HSVToRGB(Random.value, .75f, 1)); }

        public static void Scuff(Vector3 at, Vector3 normal, Transform parent)
        {
            var k = new MeshKit(); var q = Quaternion.LookRotation(normal) * Quaternion.Euler(0, 0, Random.Range(-60, 60)); for (int i = 0; i < 3; i++) k.Box(at + normal * .011f + q * new Vector3(0, i * .022f, 0), new Vector3(Random.Range(.05f, .2f), .007f, .003f), q, new Color(.2f, .16f, .13f), 0); k.Object("Çizik", parent, Mats.Get(Mat.Rubber, false));
        }

        public static ParticleSystem Rain(Transform follow)
        {
            var p = Make("Yağmur", Mat.Glass, .02f, 1.2f, 0); p.transform.SetParent(follow, false); var m = p.main; m.loop = true; m.maxParticles = 3000; m.startSpeed = 0; m.startRotation3D = false; m.startSize3D = true; m.startSizeX = .008f; m.startSizeY = 1.6f; m.startSizeZ = .008f;
            var e = p.emission; e.enabled = true; e.rateOverTime = 1500; var s = p.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(26, .1f, 26); var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = 0; v.y = -14; v.z = 0;
            var c = p.collision; c.enabled = true; c.type = ParticleSystemCollisionType.World; c.lifetimeLoss = 1; c.collidesWith = 1 << Layers.World; c.quality = ParticleSystemCollisionQuality.High; p.Play(); return p;
        }
    }

    /// Bütün sesler kodla üretilir; Resources/Ses/<ad> dosyası varsa onun yerine geçer.
    public static class Sfx
    {
        const int SR = 22050; static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); static AudioSource[] pool; static int next; static AudioSource music;
        public static void Volume(float v) { AudioListener.volume = v; }

        static void Init()
        {
            var g = new GameObject("Sesler"); Object.DontDestroyOnLoad(g); pool = new AudioSource[14]; for (int i = 0; i < pool.Length; i++) { var o = new GameObject("Ses " + i); o.transform.SetParent(g.transform); var a = o.AddComponent<AudioSource>(); a.playOnAwake = false; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 1.5f; a.maxDistance = 28; a.dopplerLevel = 0; pool[i] = a; }
            var r = new System.Random(5); System.Func<float> n = () => (float)r.NextDouble() * 2 - 1; float lp = 0; System.Func<float, float> low = k => lp += (n() - lp) * k; System.Func<float, float, float> sin = (t, f) => Mathf.Sin(t * f * 6.28318f);
            // Adım: yumuşak topuk, hemen ardından hafif taban sürtünmesi
            System.Func<float, float, float> hit = (t, k) => t < 0 ? 0 : Mathf.Min(1, t / .005f) * Mathf.Exp(-t * k);
            Add("step", .24f, t => low(.07f) * 2.6f * hit(t, 48) + low(.3f) * .3f * hit(t - .075f, 60)); Add("stepwood", .26f, t => low(.05f) * 2.6f * hit(t, 40) + (sin(t, 96) * .2f + sin(t, 163) * .07f) * hit(t, 34) + low(.22f) * .25f * hit(t - .08f, 55)); Add("slipper", .2f, t => low(.24f) * .5f * hit(t, 45) + low(.35f) * .4f * hit(t - .06f, 40));
            Add("breath", .9f, t => low(.35f) * .5f * Mathf.Sin(Mathf.Clamp01(t / .9f) * 3.14159f) * (.7f + .3f * sin(t, 3)));
             Add("thud", .4f, t => (sin(t, 92 - t * 90) * .9f + low(.1f)) * Mathf.Exp(-t * 14)); Add("clang", .5f, t => (sin(t, 118) * .5f + (sin(t, 611) + sin(t, 987) * .6f + sin(t, 1583) * .4f) * .16f + low(.2f) * .4f) * Mathf.Exp(-t * 11));
            Add("scrape", .35f, t => low(.45f) * (.5f + .5f * sin(t, 31)) * Mathf.Sin(t / .35f * 3.14159f) * .7f); Add("crack", .25f, t => n() * (Mathf.Exp(-t * 60) + (t > .05f ? Mathf.Exp(-(t - .05f) * 70) * .7f : 0) + (t > .11f ? Mathf.Exp(-(t - .11f) * 60) * .5f : 0)) * .7f);
            Add("glass", 1.1f, t => { float s = n() * Mathf.Exp(-t * 26) * .7f; for (int i = 0; i < 9; i++) { float d = t - i * .055f; if (d > 0) s += sin(d, 2300 + i * 733 % 2900) * Mathf.Exp(-d * 17) * .13f; } return s; }); Add("grab", .16f, t => low(.3f) * Mathf.Sin(t / .16f * 3.14159f));
            Add("click", .05f, t => sin(t, 1150) * Mathf.Exp(-t * 95) * .5f); Add("switch", .09f, t => (n() * Mathf.Exp(-t * 220) + (t > .03f ? sin(t, 400) * Mathf.Exp(-(t - .03f) * 90) : 0)) * .6f); Add("latch", .14f, t => (n() * Mathf.Exp(-t * 170) * .5f + sin(t, 190) * Mathf.Exp(-t * 45) * .5f + (t > .05f ? (n() * .3f + sin(t, 320) * .4f) * Mathf.Exp(-(t - .05f) * 90) : 0)) * .7f); Add("creak", .75f, t => (sin(t, 230 + 26 * Mathf.Sin(t * 9)) * .1f * (.55f + .45f * sin(t, 43)) + low(.16f) * .5f) * Mathf.Sin(t / .75f * 3.14159f)); Add("cash", .7f, t => (sin(t, 1318) * Mathf.Exp(-t * 7) + (t > .09f ? sin(t, 1760) * Mathf.Exp(-(t - .09f) * 6) : 0)) * .3f);
            Add("success", 1.3f, t => { float s = 0; float[] f = { 523, 659, 784, 1047 }; for (int i = 0; i < 4; i++) { float d = t - i * .12f; if (d > 0) s += (sin(d, f[i]) + sin(d, f[i] * 2) * .3f) * Mathf.Exp(-d * 4) * .2f; } return s; }); Add("bad", .5f, t => (sin(t, 220 - t * 140) + sin(t, 233 - t * 140)) * Mathf.Exp(-t * 5) * .25f);
            // Ocak: cızırtı, çıtırtı ve tencerenin fokurtusu; başı ile sonu aynı düzeydedir, döngüde kesilmez
            float pop = 0; Add("simmer", 4, t => { if (r.NextDouble() < .0011) pop = 1; pop *= .985f; float b = t * 7 % 1, f = 150 + 60 * Mathf.Sin((int)(t * 7) * 2.4f); return low(.5f) * .16f * (.8f + .2f * sin(t, .5f)) + n() * pop * .22f + sin(b, f * (1 + b)) * Mathf.Exp(-b * 7) * Mathf.Min(1, b * 30) * .16f; });
            Add("meow", .6f, t => { float f = 520 + Mathf.Sin(t / .6f * 3.14159f) * 330; return (sin(t, f) + sin(t, f * 2) * .5f + sin(t, f * 3) * .3f) * Mathf.Sin(t / .6f * 3.14159f) * .22f; });
            // Sakin, döngüsel fon: kürdi renginde pes ve tıngırtı
            float beat = 60f / 84, bar = beat * 4; float[] root = { 146.8f, 130.8f, 116.5f, 130.8f }; int[] mel = { 0, 3, 5, 7, 5, 3, 1, 0, 0, 7, 10, 7, 5, 3, 1, 3 }; Add("music", bar * 8, t => { int b = (int)(t / bar) % 4, q = (int)(t / beat * 2); float d = t - q * beat / 2, note = 293.7f * Mathf.Pow(2, mel[(q * 5 + b) % 16] / 12f), s = sin(t % bar, root[b] / 2) * .22f * Mathf.Min(1, (bar - t % bar) * 6) * Mathf.Min(1, t % bar * 20); if (q % 8 != 3 && q % 8 != 6) s += (sin(d, note) + sin(d, note * 2) * .35f + sin(d, note * 3) * .12f) * Mathf.Exp(-d * 6) * .13f; if (q % 4 == 0) s += sin(d, 70 - d * 60) * Mathf.Exp(-d * 18) * .22f; return s; });
        }
        static void Add(string name, float len, System.Func<float, float> f)
        {
            var file = Resources.Load<AudioClip>("Ses/" + name); if (file) { clips[name] = file; return; }
            var d = new float[(int)(len * SR)]; for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(f(i / (float)SR), -1, 1); var c = AudioClip.Create(name, d.Length, 1, SR, false); c.SetData(d, 0); clips[name] = c;
        }
        public static void Play(string name, Vector3 at, float vol, float pitch) { Emit(name, at, vol, pitch, 1); }
        public static void Ui(string name, float vol = .6f) { Emit(name, Vector3.zero, vol, 1, 0); }
        static void Emit(string name, Vector3 at, float vol, float pitch, float space) { if (pool == null) Init(); var a = pool[next++ % pool.Length]; a.transform.position = at; a.clip = clips[name]; a.volume = vol; a.pitch = pitch; a.spatialBlend = space; a.Play(); }
        /// Yerinde sürekli çalan ses (kaynağı o nesneye eklenir)
        public static AudioSource Loop(GameObject on, string name, float vol, float far) { if (pool == null) Init(); var a = on.AddComponent<AudioSource>(); a.clip = clips[name]; a.loop = true; a.volume = vol; a.spatialBlend = 1; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = .7f; a.maxDistance = far; a.dopplerLevel = 0; a.Play(); return a; }
        public static void Music(float vol) { if (pool == null) Init(); if (!music) { music = pool[0].transform.parent.gameObject.AddComponent<AudioSource>(); music.clip = clips["music"]; music.loop = true; music.Play(); } music.volume = vol; }
    }

    [RequireComponent(typeof(Camera))]
    public sealed class Post : MonoBehaviour
    {
        Material m; Camera cam; public float Exposure = 1.05f, Warm = .6f, Strain, Ao = .9f; bool ssao;
        void Start() { cam = GetComponent<Camera>(); ssao = !Application.isMobilePlatform; if (ssao) cam.depthTextureMode |= DepthTextureMode.DepthNormals; }
        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (!m) { var s = Resources.Load<Shader>("HamalPost"); if (!s || !s.isSupported) { Graphics.Blit(src, dst); return; } m = new Material(s); }
            m.SetFloat("_Exposure", Exposure); m.SetFloat("_Warm", Warm); m.SetFloat("_Strain", Strain); int w = src.width / 2, h = src.height / 2; var a = RenderTexture.GetTemporary(w, h, 0, src.format); a.filterMode = FilterMode.Bilinear; Graphics.Blit(src, a, m, 0);
            for (int i = 0; i < 4; i++) { w = Mathf.Max(1, w / 2); h = Mathf.Max(1, h / 2); var b = RenderTexture.GetTemporary(w, h, 0, src.format); b.filterMode = FilterMode.Bilinear; Graphics.Blit(a, b, m, 1); RenderTexture.ReleaseTemporary(a); a = b; }
            RenderTexture o = null; m.SetFloat("_Ao", ssao ? Ao : 0);
            if (ssao)
            {
                var p = cam.projectionMatrix; m.SetMatrix("_Proj", p); m.SetFloat("_Far", cam.farClipPlane); m.SetMatrix("_InvProj", p.inverse); w = src.width / 2; h = src.height / 2; var t = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); o = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                t.filterMode = FilterMode.Point; o.filterMode = FilterMode.Bilinear; m.SetTexture("_AoTex", null); Graphics.Blit(t, o, m, 3); Graphics.Blit(o, t, m, 4); Graphics.Blit(t, o); RenderTexture.ReleaseTemporary(t); m.SetTexture("_AoTex", o);
            }
            m.SetTexture("_BloomTex", a); Graphics.Blit(src, dst, m, 2); RenderTexture.ReleaseTemporary(a); if (o) RenderTexture.ReleaseTemporary(o);
        }
        void OnDestroy() { if (m) Destroy(m); }
    }
}
