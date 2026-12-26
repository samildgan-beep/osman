using Hamal.Core;
using UnityEngine;

namespace Hamal
{
    /// İkinci el seçilirken köşede açılan küçük görüntü: bakılan tutma yerini ve oraya uzanan eli adamın yanından gösterir.
    public sealed class HandView : MonoBehaviour
    {
        public RenderTexture Picture; public float Show; /// Tutulacak yerin küçük görüntüdeki konumu (0..1, sol alttan)
        public Vector2 Point; public int Side; public GripKind Kind;
        public const float Aspect = 370f / 292;
        Camera cam; Post post; Player player; Vector3 eye, focus;

        public static HandView Create(Camera main)
        {
            var g = new GameObject("El kamerası"); DontDestroyOnLoad(g); var v = g.AddComponent<HandView>(); var c = v.cam = g.AddComponent<Camera>(); int h = Application.isMobilePlatform ? 420 : 760;
            v.Picture = new RenderTexture(Mathf.RoundToInt(h * Aspect), h, 24) { name = "El görüntüsü" }; c.targetTexture = v.Picture; c.nearClipPlane = .05f; c.farClipPlane = main.farClipPlane; c.allowHDR = main.allowHDR; c.clearFlags = main.clearFlags; c.fieldOfView = 40; c.enabled = false; v.post = g.AddComponent<Post>(); return v;
        }

        /// Her karede, asıl kamera yerleştikten sonra çağrılır. on: oyun görüntüsü açık mı.
        public void Tick(Player p, Post main, bool on)
        {
            Vector3 at = Vector3.zero; float yaw = 0; int side; GripKind kind; bool want = false; if (on && p && p.Choosing(out at, out yaw, out side, out kind)) { want = true; Side = side; Kind = kind; }
            bool fresh = Show <= 0; Show = on ? Mathf.MoveTowards(Show, want ? 1 : 0, Time.deltaTime * 5) : 0; player = p; cam.enabled = Show > 0; if (!cam.enabled) return;
            if (want)
            {   // Hedefin yanından, duvar ve eşya araya girmeyecek yerden bakar; gövde de karede kalsın diye biraz adama dönüktür
                var e = SideView.Eye(at, yaw, Side, Kind == GripKind.Under, Free); var f = Vector3.Lerp(at, p.Feet + Vector3.up * .95f, .2f); float k = fresh ? 1 : 1 - Mathf.Exp(-9 * Time.deltaTime); eye = Vector3.Lerp(eye, e, k); focus = Vector3.Lerp(focus, f, k);
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye)); var v = cam.WorldToViewportPoint(at); Point = new Vector2(v.x, v.y);
            }
            cam.backgroundColor = RenderSettings.fogColor; post.Exposure = main.Exposure; post.Ao = main.Ao; post.Strain = 0;
        }
        static float Free(Vector3 from, Vector3 dir, float max) { RaycastHit h; return Physics.SphereCast(from, .04f, dir, out h, max, 1 << Layers.World | 1 << Layers.Item) ? h.distance : max; }

        // Birinci şahısta gizlenen baş, bu görüntüde yerinde olmalı
        void OnPreCull() { if (player && player.First) player.Rig.FirstPerson(false); }
        void OnPostRender() { if (player && player.First) player.Rig.FirstPerson(!Game.I.Free); }
        void OnDestroy() { if (Picture) Picture.Release(); }
    }
}
