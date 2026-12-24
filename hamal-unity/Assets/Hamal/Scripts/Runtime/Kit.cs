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
#if UNITY_6000_0_OR_NEWER
        public static Vector3 Vel(Rigidbody b) { return b.linearVelocity; }
        public static void SetVel(Rigidbody b, Vector3 v) { b.linearVelocity = v; }
        public static void Damping(Rigidbody b, float l, float a) { b.linearDamping = l; b.angularDamping = a; }
        static PhysicsMaterial slick;
        public static void Slick(Collider c) { if (!slick) slick = new PhysicsMaterial("Eşya") { dynamicFriction = .32f, staticFriction = .38f, bounciness = .02f, frictionCombine = PhysicsMaterialCombine.Multiply }; c.sharedMaterial = slick; }
#else
        public static Vector3 Vel(Rigidbody b) { return b.velocity; }
        public static void SetVel(Rigidbody b, Vector3 v) { b.velocity = v; }
        public static void Damping(Rigidbody b, float l, float a) { b.drag = l; b.angularDrag = a; }
        static PhysicMaterial slick;
        public static void Slick(Collider c) { if (!slick) slick = new PhysicMaterial("Eşya") { dynamicFriction = .32f, staticFriction = .38f, bounciness = .02f, frictionCombine = PhysicMaterialCombine.Multiply }; c.sharedMaterial = slick; }
#endif
    }

    public static class Mats
    {
        static readonly Dictionary<int, Material> cache = new Dictionary<int, Material>();
        static Shader surface, glass;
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
        public static Material Ghost(Color c) { Get(Mat.Glass, false); var m = new Material(glass); m.SetFloat("_Alpha", .16f); m.SetFloat("_Pulse", 1); m.SetColor("_Tint", c); return m; }
        public static void Wet(float w) { foreach (var m in new[] { Mat.Asphalt, Mat.Paving }) Get(m, false).SetFloat("_Wet", w); }
    }

    /// Köşe renkli ağ üretici. Dönüş yönü dışa bakan referansla kendiliğinden düzeltilir.
    public sealed class MeshKit
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>();
        public bool Empty { get { return t.Count == 0; } }

        void Tri(int a, int b, int d, Vector3 outward)
        {
            if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[d] - v[a]), outward) < 0) { int k = b; b = d; d = k; }
            t.Add(a); t.Add(b); t.Add(d);
        }
        void Quad(int a, int b, int d, int e, Vector3 o) { Tri(a, b, d, o); Tri(a, d, e, o); }
        int Vert(Vector3 p, Vector3 nn, Color col) { v.Add(p); n.Add(nn); c.Add(col); return v.Count - 1; }

        /// Kenarları pahlı kutu: 24 köşe, 6 yüz + 12 kenar + 8 köşe üçgeni.
        public void Box(Vector3 center, Vector3 size, Quaternion q, Color col, float bevel)
        {
            Vector3 h = size / 2; bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .45f); int s = v.Count;
            for (int k = 0; k < 8; k++) for (int a = 0; a < 3; a++)
            {
                var sg = new Vector3((k & 1) != 0 ? 1 : -1, (k & 2) != 0 ? 1 : -1, (k & 4) != 0 ? 1 : -1); var p = Vector3.zero; var nn = Vector3.zero;
                for (int i = 0; i < 3; i++) p[i] = sg[i] * (h[i] - (i == a ? 0 : bevel)); nn[a] = sg[a]; Vert(center + q * p, q * nn, col);
            }
            for (int a = 0; a < 3; a++)
            {
                int b = (a + 1) % 3, d = (a + 2) % 3;
                for (int sa = 0; sa < 2; sa++)
                {
                    int o = sa << a; var face = Vector3.zero; face[a] = sa * 2 - 1;
                    Quad(s + o * 3 + a, s + (o | 1 << b) * 3 + a, s + (o | 1 << b | 1 << d) * 3 + a, s + (o | 1 << d) * 3 + a, q * face);
                    if (bevel > 0) for (int sb = 0; sb < 2; sb++)
                    {
                        int e = o | sb << b, f = e | 1 << d; var edge = face; edge[b] = sb * 2 - 1;
                        Quad(s + e * 3 + a, s + f * 3 + a, s + f * 3 + b, s + e * 3 + b, q * edge);
                    }
                }
            }
            if (bevel > 0) for (int k = 0; k < 8; k++) Tri(s + k * 3, s + k * 3 + 1, s + k * 3 + 2, q * new Vector3((k & 1) != 0 ? 1 : -1, (k & 2) != 0 ? 1 : -1, (k & 4) != 0 ? 1 : -1));
        }

        public void Sphere(Vector3 center, Vector3 r, Color col, int seg = 12)
        {
            int s = v.Count, rings = seg / 2;
            for (int i = 0; i <= rings; i++) for (int j = 0; j <= seg; j++)
            {
                float a = Mathf.PI * i / rings, b = Mathf.PI * 2 * j / seg; var d = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                Vert(center + Vector3.Scale(d, r), new Vector3(d.x / r.x, d.y / r.y, d.z / r.z).normalized, col);
            }
            for (int i = 0; i < rings; i++) for (int j = 0; j < seg; j++) { int a = s + i * (seg + 1) + j; Quad(a, a + 1, a + seg + 2, a + seg + 1, n[a] + n[a + seg + 2]); }
        }

        /// a'dan b'ye konik silindir, uçları yarım küre gibi kapanır.
        public void Tube(Vector3 a, Vector3 b, float ra, float rb, Color col, int seg = 12)
        {
            var q = Quaternion.FromToRotation(Vector3.up, b - a); int s = v.Count;
            for (int j = 0; j <= seg; j++) { float w = Mathf.PI * 2 * j / seg; var d = q * new Vector3(Mathf.Cos(w), 0, Mathf.Sin(w)); Vert(a + d * ra, d, col); Vert(b + d * rb, d, col); }
            for (int j = 0; j < seg; j++) { int i = s + j * 2; Quad(i, i + 1, i + 3, i + 2, n[i] + n[i + 2]); }
            Sphere(a, Vector3.one * ra, col, seg); Sphere(b, Vector3.one * rb, col, seg);
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }
        public GameObject Object(string name, Transform parent, Material mat)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = Build(name); g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            g.AddComponent<MeshOwner>(); return g;
        }

        /// Kutu listesini malzemeye göre tek ağlarda birleştirir (az çizim çağrısı).
        public static void Combine(IEnumerable<Box> boxes, Transform parent, bool local, float bevel)
        {
            var by = new Dictionary<Mat, MeshKit>();
            foreach (var b in boxes)
            {
                if (b.Kind == Solid.PlayerOnly) continue;
                MeshKit k; if (!by.TryGetValue(b.M, out k)) by[b.M] = k = new MeshKit();
                if (b.M == Mat.Leaf && b.S.y > .15f && b.S.y < 4) k.Sphere(b.C, b.S * .56f, b.Tint, 14);
                else if (b.M == Mat.Rubber && b.Kind == Solid.Visual && b.S.y > .7f && Mathf.Abs(b.S.y - b.S.z) < .01f) k.Tube(b.C - Vector3.right * b.S.x * .2f, b.C + Vector3.right * b.S.x * .2f, b.S.y / 2, b.S.y / 2, b.Tint, 18);
                else k.Box(b.C, b.S, Quaternion.Euler(b.Pitch, 0, 0), b.Tint, bevel);
            }
            foreach (var p in by)
            {
                var r = p.Value.Object(p.Key.ToString(), parent, Mats.Get(p.Key, local)).GetComponent<MeshRenderer>();
                if (p.Key == Mat.Glass || p.Key == Mat.Glow) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }

    /// Kodla üretilen ağ, nesnesiyle birlikte bellekten silinir.
    public sealed class MeshOwner : MonoBehaviour { void OnDestroy() { var f = GetComponent<MeshFilter>(); if (f && f.sharedMesh) Destroy(f.sharedMesh); } }
}
