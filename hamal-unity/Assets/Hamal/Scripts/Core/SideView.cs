using System;
using UnityEngine;

namespace Hamal.Core
{
    /// İkinci el seçilirken tutulacak yeri adamın yanından gösteren küçük görüntü: kamera nereye konur?
    public static class SideView
    {
        public const float Far = 1.45f, Near = .5f;
        // Yan yönden sapma (eksi: adamın arkasına doğru) ve yukarıdan bakış açısı; başta gelen yeğlenir
        static readonly float[,] Ways = { { -12, 14 }, { 14, 14 }, { -12, 3 }, { -35, 12 }, { 35, 14 }, { -35, 3 }, { -60, 14 }, { -12, 40 }, { -60, 40 }, { 35, 45 } };

        /// at: elin yeri, yaw: adamın baktığı yön, side: elin tarafı (0 sol, 1 sağ). below: el eşyanın altında, alçaktan bakılır. free: noktadan o yöne, verilen uzunluğa kadar kaç metre boş.
        public static Vector3 Eye(Vector3 at, float yaw, int side, bool below, Func<Vector3, Vector3, float, float> free)
        {
            float m = side * 2 - 1, best = 1e9f; var eye = at;
            for (int i = 0; i < Ways.GetLength(0); i++)
            {
                var dir = Quaternion.Euler(0, yaw, 0) * (Quaternion.Euler(0, -m * Ways[i, 0], 0) * (Quaternion.Euler(0, 0, m * Ways[i, 1] * (below ? .12f : 1)) * new Vector3(m, 0, 0)));
                float open = Mathf.Min(Far, free(at + dir * .05f, dir, Far) - .1f), cost = i * .06f + (Far - open) * 1.2f + (open < Near ? 10 : 0); if (cost < best) { best = cost; eye = at + dir * Mathf.Max(open, .3f); }
            }
            return eye;
        }
    }
}
