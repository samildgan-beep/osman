using System.Collections.Generic;
using Hamal.Core;
using UnityEngine;

namespace Hamal
{
    public static class Layers
    {
        public const int World = 8, Ramp = 9, Item = 10, Person = 11, Prop = 12;
        public const int Ground = 1 << World | 1 << Ramp;
        public static void Setup()
        {
            Physics.IgnoreLayerCollision(Ramp, Item); Physics.IgnoreLayerCollision(Ramp, Prop); Physics.IgnoreLayerCollision(Person, Person); Physics.IgnoreLayerCollision(Person, Prop);
        }
    }

    /// Unity 2021–6 arası adı değişen API'ler tek yerde.
    public static class Compat
    {
        public static void Halt(Rigidbody b) { SetVel(b, Vector3.zero); b.angularVelocity = Vector3.zero; }
#if UNITY_6000_0_OR_NEWER
        public static Vector3 Vel(Rigidbody b) { return b.linearVelocity; }
        public static void SetVel(Rigidbody b, Vector3 v) { b.linearVelocity = v; }
        public static void Damping(Rigidbody b, float l, float a) { b.linearDamping = l; b.angularDamping = a; }
        public static Light[] Lights() { return Object.FindObjectsByType<Light>(FindObjectsSortMode.None); }
        static PhysicsMaterial slick;
        public static void Slick(Collider c) { if (!slick) slick = new PhysicsMaterial("Eşya") { dynamicFriction = .32f, staticFriction = .38f, bounciness = .02f, frictionCombine = PhysicsMaterialCombine.Multiply }; c.sharedMaterial = slick; }
#else
        public static Vector3 Vel(Rigidbody b) { return b.velocity; }
        public static void SetVel(Rigidbody b, Vector3 v) { b.velocity = v; }
        public static void Damping(Rigidbody b, float l, float a) { b.drag = l; b.angularDrag = a; }
        public static Light[] Lights() { return Object.FindObjectsOfType<Light>(); }
        static PhysicMaterial slick;
        public static void Slick(Collider c) { if (!slick) slick = new PhysicMaterial("Eşya") { dynamicFriction = .32f, staticFriction = .38f, bounciness = .02f, frictionCombine = PhysicMaterialCombine.Multiply }; c.sharedMaterial = slick; }
#endif
    }

    public static class Mats
    {
        static readonly Dictionary<int, Material> cache = new Dictionary<int, Material>();
        static Shader surface, glass, human; static readonly Dictionary<string, Material> humans = new Dictionary<string, Material>();
        static readonly float[] Gloss = { .12f, .55f, .62f, .72f, .5f, .75f, .15f, .12f, .15f, .1f, .65f, .38f, 0, .7f, .06f, .25f, .1f, .3f, .1f, .92f };

        public static Material Get(Mat m, bool local)
        {
            int key = (int)m * 2 + (local ? 1 : 0); Material r;
            if (cache.TryGetValue(key, out r) && r) return r;
            if (!surface) { surface = Resources.Load<Shader>("HamalSurface"); glass = Resources.Load<Shader>("HamalGlass"); }
            if (m == Mat.Glass) { r = new Material(glass); r.SetFloat("_Alpha", .22f); }
            else
            {
                r = new Material(surface); r.SetFloat("_Pattern", (int)m); r.SetFloat("_Gloss", Gloss[(int)m]); r.SetFloat("_Local", local ? 1 : 0);
                r.SetFloat("_Metal", m == Mat.Metal ? .8f : 0); r.SetFloat("_Glow", m == Mat.Glow ? 2.2f : 0);
            }
            r.name = "Hamal " + m; cache[key] = r; return r;
        }
        /// İnsan parçasının malzemesi. Doku, parlaklık, deri altı ışık, kumaş tüyü, saydam kenar.
        public static Material Human(string part, string who)
        {
            Material r; string key = part + who; if (humans.TryGetValue(key, out r) && r) return r; if (!human) human = Resources.Load<Shader>("HamalHuman"); r = new Material(human) { name = "İnsan " + key }; string tex = part; float gloss = .15f, sss = 0, sheen = 0; bool cut = false;
            switch (part)
            {
                case "skin": case "limb": tex = "skin_" + who; gloss = .42f; sss = .55f; break;
                case "eyes": gloss = .94f; break;
                case "brow": tex = "brow_" + who; cut = true; break;
                case "lash": case "fur": cut = true; gloss = .3f; break;
                case "hair": tex = "hair_" + who; cut = true; gloss = .45f; break;
                case "suit": tex = "suit_" + who; sheen = .5f; var bump = Resources.Load<Texture2D>("Humans/suitn_" + who); if (bump) { r.SetTexture("_Bumps", bump); r.SetFloat("_BumpScale", 1); } r.SetFloat("_Cull", 0); break;
                case "shoes": tex = "shoes_" + who; gloss = .5f; break;
                case "scarf": tex = "scarf_" + who; gloss = .35f; sheen = .4f; r.SetFloat("_Cull", 0); break;
                case "gold": gloss = .85f; r.SetFloat("_Metal", .9f); break;
                case "glove": gloss = .28f; sheen = .3f; break;
                case "cap": sheen = .5f; break;
            }
            r.mainTexture = Resources.Load<Texture2D>("Humans/" + tex); r.SetFloat("_Gloss", gloss); r.SetFloat("_Sss", sss); r.SetFloat("_Sheen", sheen); if (cut) { r.SetFloat("_Cutoff", .4f); r.SetFloat("_Cull", 0); } return humans[key] = r;
        }
        /// Hazır eşya modelinin malzemesi (Resources/Models): renk, kabartma, pürüz-metal dokuları.
        public static Material Model(string id, int k, ModelData.Part p)
        {
            Material r; string key = "model " + id + k; if (humans.TryGetValue(key, out r) && r) return r; if (!human) human = Resources.Load<Shader>("HamalHuman"); r = new Material(human) { name = key }; string f = "Models/" + id + "_" + k + "_"; r.mainTexture = Resources.Load<Texture2D>(f + "c"); r.SetFloat("_Gloss", .3f);
            if (p.Bumps) { r.SetTexture("_Bumps", Resources.Load<Texture2D>(f + "n")); r.SetFloat("_BumpScale", 1); } if (p.Orm) { r.SetTexture("_Orm", Resources.Load<Texture2D>(f + "m")); r.SetFloat("_OrmOn", 1); } if (p.Cut) { r.SetFloat("_Cutoff", .4f); r.SetFloat("_Cull", 0); } return humans[key] = r;
        }
        public static Material Ghost(Color c) { Get(Mat.Glass, false); var m = new Material(glass); m.SetFloat("_Alpha", .16f); m.SetFloat("_Pulse", 1); m.SetColor("_Tint", c); return m; }
        public static void Wet(float w) { foreach (var m in new[] { Mat.Asphalt, Mat.Paving }) Get(m, false).SetFloat("_Wet", w); }
    }

    /// Çekirdekteki ağ verisini Unity nesnesine çevirir.
    public static class MeshKitUnity
    {
        public static Mesh Build(this MeshKit k, string name)
        {
            var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(k.V); m.SetNormals(k.N); Tangents(m, k.N); m.SetColors(k.Col); m.SetTriangles(k.T, 0); m.RecalculateBounds(); return m;
        }
        /// Kabartma için teğet gerekir; desen dünyadan geldiğinden herhangi bir dik yön yeter
        public static void Tangents(Mesh m, List<Vector3> normals)
        {
            var t = new List<Vector4>(normals.Count); foreach (var n in normals) { var d = Vector3.Cross(n, Mathf.Abs(n.y) < .9f ? Vector3.up : Vector3.right).normalized; t.Add(new Vector4(d.x, d.y, d.z, 1)); } m.SetTangents(t);
        }
        public static GameObject Object(this MeshKit k, string name, Transform parent, Material mat)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = k.Build(name); g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            g.AddComponent<MeshOwner>(); return g;
        }
        /// Parçaları malzemeye göre tek ağlarda birleştirir (az çizim çağrısı).
        public static void Combine(IEnumerable<Box> boxes, Transform parent, bool local, float bevel)
        {
            foreach (var p in MeshKit.Group(boxes, bevel))
            {
                var r = p.Value.Object(p.Key.ToString(), parent, Mats.Get(p.Key, local)).GetComponent<MeshRenderer>();
                if (p.Key == Mat.Glass || p.Key == Mat.Glow) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }

    /// Evde duran, taşınmayan eşyanın işareti: duvar gibi çarpar ama üstüne duvar çiziği çizilmez.
    public sealed class Furniture : MonoBehaviour { }

    /// Hazır modeli sahneye koyar. Ağlar paylaşılır; ezilen eşya kendi kopyasını alır.
    public static class ArtKit
    {
        sealed class Entry { public ModelData D; public Mesh[] Mesh; }
        static readonly Dictionary<string, Entry> cache = new Dictionary<string, Entry>();
        static Entry Get(string id)
        {
            Entry e; if (cache.TryGetValue(id, out e) && e.Mesh[0]) return e; e = new Entry { D = ModelData.Load(Resources.Load<TextAsset>("Models/" + id).bytes) }; var it = ItemCatalog.Get(id); if (it != null) e.D.Fit(it.Size); e.Mesh = new Mesh[e.D.Parts.Length];
            for (int i = 0; i < e.Mesh.Length; i++) { var p = e.D.Parts[i]; var m = new Mesh { name = id + " " + i, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.vertices = p.V; m.normals = p.N; m.uv = p.Uv; m.triangles = p.T; m.RecalculateTangents(); m.RecalculateBounds(); e.Mesh[i] = m; } return cache[id] = e;
        }
        public static Vector3 Size(string id) { return Get(id).D.Size; }
        /// Modelin ortası parent'ın kökündedir. ghost verilirse yalnızca o malzemeyle çizilir.
        public static void Build(string id, Transform parent, Material ghost)
        {
            var e = Get(id); for (int i = 0; i < e.Mesh.Length; i++) { var g = new GameObject(e.Mesh[i].name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = e.Mesh[i]; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = ghost ? ghost : Mats.Model(id, i, e.D.Parts[i]); if (ghost) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        }
        /// Eşyanın görüntüsü: hazır model ya da kodla kurulan ağ.
        public static void Item(ItemDef d, Transform parent, float bevel) { if (d.Art) Build(d.Id, parent, null); else MeshKitUnity.Combine(ItemCatalog.Model(d), parent, true, bevel); }
        /// Döşeli evin eşyası: yerinden oynamaz, süsler dışında çarpışır.
        static void Furnish(DecorSpec s, Transform parent)
        {
            var size = ItemCatalog.HomeSize(s.Model); var d = ItemCatalog.Get(s.Model); var g = new GameObject("Ev " + s.Model) { layer = Layers.World }; g.transform.SetParent(parent, false); g.transform.SetPositionAndRotation(s.Pos + Vector3.up * size.y / 2, Quaternion.Euler(0, s.Yaw, 0)); if (d != null && d.Art) Build(d.Id, g.transform, null); else MeshKitUnity.Combine(ItemCatalog.Home(s.Model), g.transform, true, .008f);
            if (!s.Solid) return; var c = g.AddComponent<BoxCollider>(); c.size = new Vector3(size.x * .97f, size.y, size.z * .97f); g.AddComponent<Furniture>();
        }
        public static void Decor(DecorSpec s, Transform parent)
        {
            if (s.Home) { Furnish(s, parent); return; }
            var g = new GameObject(s.Model) { layer = Layers.World }; g.transform.SetParent(parent, false); var size = Size(s.Model); g.transform.position = s.Pos + Vector3.up * size.y * s.Scale / 2; g.transform.rotation = Quaternion.Euler(0, s.Yaw, 0); g.transform.localScale = Vector3.one * s.Scale; Build(s.Model, g.transform, null); if (s.Solid) { var c = g.AddComponent<BoxCollider>(); c.size = new Vector3(size.x * .85f, size.y, size.z * .85f); }
        }
    }

    /// Kodla üretilen ağ, nesnesiyle birlikte bellekten silinir.
    public sealed class MeshOwner : MonoBehaviour
    {
        /// Paylaşılan ağın yalnızca bu nesneye ait kopyası
        public void Copy(MeshFilter f) { f.sharedMesh = Instantiate(f.sharedMesh); }
        void OnDestroy() { var f = GetComponent<MeshFilter>(); if (f && f.sharedMesh) Destroy(f.sharedMesh); }
    }
}
