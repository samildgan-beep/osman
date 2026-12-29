using System.Collections.Generic;
using Hamal.Core;
using UnityEngine;

namespace Hamal
{
    /// Hazır insan modelini ekrana koyar: duruşu BodyPose hesaplar, burada yalnızca kemiklere ve yüz ifadesine aktarılır.
    public sealed class HumanRig : MonoBehaviour
    {
        sealed class Model { public HumanData D; public Mesh Body, Head; public Material[] BodyMats, HeadMats; }
        static readonly Dictionary<string, Model> models = new Dictionary<string, Model>();
        BodyPose pose; Transform[] bones; SkinnedMeshRenderer body, head; int headBone, eyeL, eyeR, waist;

        public Vector3 HeadPos { get { return pose.P[headBone]; } }
        /// Belin arkası: ağrı işareti burada görünür.
        public Vector3 Waist { get { return pose.P[waist] + pose.R[waist] * new Vector3(0, .05f, -.12f); } }
        public Vector3 EyePos { get { return (pose.P[eyeL] + pose.P[eyeR]) / 2; } }

        public void Build(string who)
        {
            Model m; if (!models.TryGetValue(who, out m) || !m.Body) models[who] = m = Load(who); QualitySettings.skinWeights = SkinWeights.FourBones;
            pose = new BodyPose(m.D); headBone = m.D.Index("head"); waist = m.D.Index("spine05"); eyeL = m.D.Index("eye.L"); eyeR = m.D.Index("eye.R"); bones = new Transform[m.D.Bones.Length];
            for (int i = 0; i < bones.Length; i++) { bones[i] = new GameObject(m.D.Bones[i]).transform; bones[i].SetParent(transform, false); bones[i].localPosition = m.D.Joint[i]; }
            body = Skin("Gövde", m.Body, m.BodyMats); head = Skin("Baş", m.Head, m.HeadMats);
        }

        SkinnedMeshRenderer Skin(string n, Mesh mesh, Material[] mats)
        {
            var g = new GameObject(n); g.transform.SetParent(transform, false); var s = g.AddComponent<SkinnedMeshRenderer>(); s.sharedMesh = mesh; s.sharedMaterials = mats; s.bones = bones; s.rootBone = bones[0]; s.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.6f); s.quality = SkinQuality.Bone4; return s;
        }

        static Model Load(string who)
        {
            var m = new Model { D = HumanData.Load(Resources.Load<TextAsset>("Humans/" + who).bytes) }; var b = new List<HumanData.Part>(); var h = new List<HumanData.Part>(); foreach (var p in m.D.Parts) (p.Name == "limb" || p.Name == "suit" || p.Name == "shoes" || p.Name == "glove" || p.Name == "gold" || p.Name == "under" ? b : h).Add(p);
            m.Body = Merge(m.D, b, who + " gövde"); m.Head = Merge(m.D, h, who + " baş"); m.BodyMats = b.ConvertAll(p => Mats.Human(p.Name, who)).ToArray(); m.HeadMats = h.ConvertAll(p => Mats.Human(p.Name, who)).ToArray(); return m;
        }

        static Mesh Merge(HumanData d, List<HumanData.Part> parts, string name)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var w = new List<BoneWeight>(); var from = new List<int>(); int morphs = 0;
            foreach (var p in parts)
            {
                from.Add(v.Count); v.AddRange(p.V); n.AddRange(p.N); uv.AddRange(p.Uv); morphs = Mathf.Max(morphs, p.Morph.Length);
                for (int i = 0; i < p.V.Length; i++) { int k = i * 4; w.Add(new BoneWeight { boneIndex0 = p.Bone[k], boneIndex1 = p.Bone[k + 1], boneIndex2 = p.Bone[k + 2], boneIndex3 = p.Bone[k + 3], weight0 = p.Weight[k] / 255f, weight1 = p.Weight[k + 1] / 255f, weight2 = p.Weight[k + 2] / 255f, weight3 = p.Weight[k + 3] / 255f }); }
            }
            var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.subMeshCount = parts.Count; for (int i = 0; i < parts.Count; i++) m.SetTriangles(parts[i].T, i, true, from[i]); m.RecalculateTangents(); m.boneWeights = w.ToArray();
            var bind = new Matrix4x4[d.Joint.Length]; for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.Translate(-d.Joint[i]); m.bindposes = bind;
            for (int s = 0; s < morphs; s++) { var dv = new Vector3[v.Count]; for (int i = 0; i < parts.Count; i++) if (parts[i].Morph.Length > s) parts[i].Morph[s].CopyTo(dv, from[i]); m.AddBlendShapeFrame(s == 0 ? "Göz kırpma" : "Zorlanma", 100, dv, null, null); }
            m.RecalculateBounds(); return m;
        }

        /// Birinci şahısta baş yalnızca gölge düşürür; kollar ve gövde görünür kalır.
        public void FirstPerson(bool on) { head.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On; }

        public BodyPose Body { get { return pose; } }
        public int Strike { get { return pose.Strike; } }
        public bool Stoop { set { pose.Stoop = value; } }
        public HandHold[] Knees(Vector3 feet, float yaw) { return pose.Knees(feet, yaw); }
        /// feet: ayak zemini, load: 0..1 zorlanma, hands: null ise kollar sallanır.
        public void Pose(Vector3 feet, float yaw, Vector3 vel, float load, float tired, HandHold[] hands, Vector3 lookAt, float dt)
        {
            pose.Step(feet, yaw, vel, load, tired, hands, lookAt, p => Ground(p, feet.y), Time.time, dt);
            for (int i = 0; i < bones.Length; i++) bones[i].SetPositionAndRotation(pose.P[i], pose.R[i]); head.SetBlendShapeWeight(0, pose.Blink * 100); head.SetBlendShapeWeight(1, pose.Strain * 100);
        }
        static float Ground(Vector3 p, float feet) { RaycastHit h; return Physics.Raycast(new Vector3(p.x, feet + .55f, p.z), Vector3.down, out h, 1.1f, 1 << Layers.World) ? h.point.y : feet; }
    }

    /// Menü sahnesindeki figüran: yerinde durur, isterse elinde bir eşya tutar.
    public sealed class Extra : MonoBehaviour
    {
        HumanRig rig; Vector3 at; float yaw; Transform item; readonly HandHold[] local = new HandHold[2], hands = new HandHold[2];
        public static void Create(Transform parent, string who, Vector3 at, float yaw, string carry)
        {
            var g = new GameObject(who); g.transform.SetParent(parent, false); var e = g.AddComponent<Extra>(); RaycastHit h; Physics.SyncTransforms(); if (Physics.Raycast(at + Vector3.up * 2, Vector3.down, out h, 4, 1 << Layers.World)) at.y = h.point.y; e.at = at; e.yaw = yaw; e.rig = g.AddComponent<HumanRig>(); e.rig.Build(who);
            if (carry == null) return; var d = ItemCatalog.Get(carry); e.item = new GameObject(carry).transform; e.item.SetParent(parent, false); ArtKit.Item(d, e.item, .006f); var q = Quaternion.Euler(0, yaw, 0); e.item.SetPositionAndRotation(at + q * new Vector3(0, 1.05f, .34f + d.Size.z / 2), q); for (int i = 0; i < 2; i++) e.local[i] = GripTable.Hold(d, GripTable.Nearest(Quaternion.identity), i);
        }
        void LateUpdate()
        {
            var cam = Camera.main; if (!cam) return; if (item) { var p = item.position; p.y = at.y + 1.05f + Mathf.Sin(Time.time * 1.5f) * .004f; item.position = p; for (int i = 0; i < 2; i++) hands[i] = local[i].Turn(item.rotation, item.position); }
            float s = Mathf.Sin(Time.time * .23f + yaw); rig.Body.Counter = item ? 4 : 0; rig.Pose(at, yaw, Vector3.zero, item ? .25f : 0, 0, item ? hands : null, s > .2f ? cam.transform.position : at + Quaternion.Euler(0, yaw + s * 40, 0) * new Vector3(0, 1.55f, 5), Time.deltaTime);
        }
    }
}
