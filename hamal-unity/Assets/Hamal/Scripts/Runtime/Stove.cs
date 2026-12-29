using System.Collections.Generic;
using Hamal.Core;
using UnityEngine;

namespace Hamal
{
    /// Pişen yemek: tencereden buhar, tavadan duman, mutfak tavanında ince pus ve cızırtı. Mutfak penceresi açılınca duman dışarı akar.
    public sealed class Stove : MonoBehaviour
    {
        Job job; Mesh mesh; Material mat; AudioSource sound; Openable window; MeshRenderer show; float draught, lit = 1; bool told; Vector3 way; readonly List<Puff> puffs = new List<Puff>(); readonly List<float> smoke = new List<float>(); readonly List<Vector3> v = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(), uv2 = new List<Vector2>(); readonly List<Color> col = new List<Color>();

        public static void Create(Job j)
        {
            var g = new GameObject("Ocak"); g.transform.SetParent(j.transform, false); var s = g.AddComponent<Stove>(); s.job = j; s.way = j.Plan.KitchenWindow - j.Plan.Stove; s.mat = new Material(Resources.Load<Shader>("HamalSteam")); s.mat.SetFloat("_Ceil", j.Plan.FloorY + BuildingPlan.H - BuildingPlan.Slab);
            int n = j.Plan.Steams.Count * Cooking.Plume + Cooking.Haze; s.mesh = new Mesh { name = "Buhar" }; s.mesh.MarkDynamic(); var t = new List<int>(); for (int i = 0; i < n; i++) { int k = i * 4; t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k); t.Add(k + 2); t.Add(k + 3); } s.Fill(0); s.Build(Vector3.right, Vector3.up); s.mesh.SetTriangles(t, 0);
            g.AddComponent<MeshFilter>().sharedMesh = s.mesh; var r = s.show = g.AddComponent<MeshRenderer>(); r.sharedMaterial = s.mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; var p = j.Plan; s.mesh.bounds = new Bounds(new Vector3((p.Ax0 + p.MidX) / 2, p.FloorY + 1.4f, (p.BackZ + p.D) / 2), new Vector3(p.AW * .6f, 3, p.D - p.BackZ + 1));
            foreach (var o in j.Openables) if (!o.Door && o.Spot.Out > 0 && Mathf.Abs(o.Spot.C.x - p.KitchenWindow.x) < .1f) s.window = o; if (!j.Showcase) { var a = new GameObject("Cızırtı"); a.transform.SetParent(g.transform, false); a.transform.position = p.Stove; s.sound = Sfx.Loop(a, "simmer", .3f, 6.5f); }
        }

        void Fill(float time)
        {
            puffs.Clear(); smoke.Clear(); foreach (var s in job.Plan.Steams) for (int i = 0; i < Cooking.Plume; i++) { puffs.Add(Cooking.Rise(s, i, time, way, draught)); smoke.Add(s.Smoke); } for (int i = 0; i < Cooking.Haze; i++) { puffs.Add(Cooking.Drift(job.Plan, i, time, draught)); smoke.Add(.4f); }
        }
        void Build(Vector3 right, Vector3 up)
        {
            v.Clear(); uv.Clear(); uv2.Clear(); col.Clear();
            for (int i = 0; i < puffs.Count; i++)
            {
                var p = puffs[i]; Vector3 r = right * p.Size / 2, u = up * p.Size / 2; v.Add(p.At - r - u); v.Add(p.At - r + u); v.Add(p.At + r + u); v.Add(p.At + r - u); uv.Add(new Vector2(-1, -1)); uv.Add(new Vector2(-1, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, -1));
                var c = Color.Lerp(new Color(.95f, .96f, .97f), new Color(.68f, .69f, .71f), smoke[i]); c.a = p.Alpha; var k = new Vector2(i * 3.7f % 50, p.Spin % 6.2832f); for (int q = 0; q < 4; q++) { uv2.Add(k); col.Add(c); }
            }
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetUVs(1, uv2); mesh.SetColors(col);
        }

        void LateUpdate()
        {
            var cam = Camera.main; if (!cam) return; draught = Mathf.MoveTowards(draught, window && window.Open ? 1 : 0, Time.deltaTime * .35f); if (sound) sound.mute = Time.timeScale == 0;
            // Karanlıkta buhar parlamaz: gündüz pencereden, gece lambadan ışık alır
            bool night = job.C.Has(Mod.Night), power = !job.C.Has(Mod.Blackout); lit = Mathf.MoveTowards(lit, night ? power ? .8f : .16f : power ? 1 : .7f, Time.deltaTime); mat.SetFloat("_Lit", lit);
            if (!told && job.Player && HostPath.InFlat(job.Plan, job.Player.FeetNow) && Time.time > job.MessageUntil) { told = true; job.Say(Cooking.Smell(job.Plan.Dish), false); }
            bool near = (cam.transform.position - job.Plan.Stove).sqrMagnitude < 18 * 18; show.enabled = near; if (!near) return; Fill(Time.time); Build(cam.transform.right, cam.transform.up);
        }
        void OnDestroy() { if (mesh) Destroy(mesh); if (mat) Destroy(mat); }
    }
}
