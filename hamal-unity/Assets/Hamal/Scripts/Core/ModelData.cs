using System.IO;
using UnityEngine;

namespace Hamal.Core
{
    /// Hazır eşya modeli (Poly Haven, CC0). Dosyaları Tools~/Models/build.mjs üretir; köşeler merkeze göredir.
    public sealed class ModelData
    {
        public sealed class Part { public Vector3[] V, N; public Vector2[] Uv; public int[] T; public bool Cut, Bumps, Orm; }
        public Vector3 Size; public Part[] Parts;

        public static ModelData Load(byte[] file)
        {
            using (var r = new BinaryReader(new MemoryStream(file)))
            {
                if (new string(r.ReadChars(4)) != "MDL1") throw new InvalidDataException("Model dosyası değil"); var m = new ModelData { Size = V3(r) }; m.Parts = new Part[r.ReadInt32()];
                for (int i = 0; i < m.Parts.Length; i++)
                {
                    int v = r.ReadInt32(), t = r.ReadInt32(), f = r.ReadInt32(); var p = m.Parts[i] = new Part { V = new Vector3[v], N = new Vector3[v], Uv = new Vector2[v], T = new int[t], Cut = (f & 1) != 0, Bumps = (f & 2) != 0, Orm = (f & 4) != 0 };
                    for (int k = 0; k < v; k++) p.V[k] = V3(r); for (int k = 0; k < v; k++) p.N[k] = V3(r); for (int k = 0; k < v; k++) { float x = r.ReadSingle(); p.Uv[k] = new Vector2(x, r.ReadSingle()); } for (int k = 0; k < t; k++) p.T[k] = r.ReadInt32();
                }
                return m;
            }
        }
        /// Modeli istenen kutuya oturtur (eşyanın çarpışma kutusu ile görüntüsü aynı olur).
        public ModelData Fit(Vector3 size)
        {
            var k = new Vector3(size.x / Size.x, size.y / Size.y, size.z / Size.z); foreach (var p in Parts) for (int i = 0; i < p.V.Length; i++) { var v = p.V[i]; p.V[i] = new Vector3(v.x * k.x, v.y * k.y, v.z * k.z); var n = p.N[i]; p.N[i] = new Vector3(n.x / k.x, n.y / k.y, n.z / k.z).normalized; }
            Size = size; return this;
        }
        static Vector3 V3(BinaryReader r) { float x = r.ReadSingle(), y = r.ReadSingle(); return new Vector3(x, y, r.ReadSingle()); }
    }
}
