"""Kadın ev sahipleri için gerçekçi model parçaları (Blender betiği).

Çalıştırma (Blender ya da `pip install bpy` ile Blender Python modülü):
    blender --background --python tools/blender/make_women.py
    python tools/blender/make_women.py            # bpy modülüyle

Çıktı: models/women.glb — her parça ayrı nesne (malzemesiz; renkler oyunda verilir).
Parçalar oyundaki iskeletin eklem uzayında yazılır (Godot koordinatları: Y yukarı, −Z ön):
  pelvis_*, skirt*, apron_skirt         → kalça (hips) düğümü
  torso_*, neck, necklace, apron_bib, vest*  → gövde (torso) düğümü
  head, nose, lips, ears, hair_*, scarf, glasses, earrings, hardhat → baş (head) düğümü
  upper_arm, sleeve_*                   → omuz düğümü
  forearm, hand, cuff                   → dirsek düğümü
  thigh_*                               → kalça eklemi;  shin_*  → diz;  foot, shoe_* → ayak bileği
Organik parçalar halka halka "loft" edilir, Subdivision Surface ile yumuşatılır.
"""
import math
import os
import sys

import bpy  # noqa: E402  (bmesh/mathutils bpy'den sonra yüklenir)
import bmesh
from mathutils import Vector

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "models", "women.glb")


def G(x, y, z):
    """Godot (x, y, z) → Blender (x, −z, y). glTF dışa aktarımı Y-yukarıya geri çevirir."""
    return Vector((x, -z, y))


# ---------------------------------------------------------------- yardımcılar

def clear_scene():
    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob, do_unlink=True)
    for me in list(bpy.data.meshes):
        bpy.data.meshes.remove(me)


def finish(name, bm, subdiv=1, solidify=0.0, smooth=True):
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    if solidify > 0.0:
        m = ob.modifiers.new("solid", "SOLIDIFY")
        m.thickness = solidify
        m.offset = 0.0
    if subdiv > 0:
        m = ob.modifiers.new("sub", "SUBSURF")
        m.levels = subdiv
        m.render_levels = subdiv
    for p in me.polygons:
        p.use_smooth = smooth
    return ob


def loft(rings, n=22, cap=True, shape=None):
    """Y ekseni boyunca halkalar. ring: (y, rx, r_front, r_back[, cx, cz]); aşağıdan yukarı.
    shape(x, y, z, th, front) → (x, y, z) isteğe bağlı biçim değiştirici."""
    bm = bmesh.new()
    vr = []
    for r in rings:
        y, rx, rf, rb = r[0], r[1], r[2], r[3]
        cx = r[4] if len(r) > 4 else 0.0
        cz = r[5] if len(r) > 5 else 0.0
        ring = []
        for i in range(n):
            th = 2.0 * math.pi * i / n
            s, c = math.sin(th), math.cos(th)
            dz = -c                      # th=0 → ön (−z)
            rz = rf if dz < 0 else rb
            x, yy, z = cx + s * rx, y, cz + dz * rz
            if shape:
                x, yy, z = shape(x, yy, z, th, dz < 0)
            ring.append(bm.verts.new(G(x, yy, z)))
        vr.append(ring)
    for a, b in zip(vr, vr[1:]):
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((a[i], a[j], b[j], b[i]))
    if cap:
        bm.faces.new(list(reversed(vr[0])))
        bm.faces.new(vr[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def tube(points, radii, n=10, cap=True, bm=None):
    """Nokta dizisi boyunca boru (parmak, at kuyruğu, gözlük sapı)."""
    own = bm is None
    if own:
        bm = bmesh.new()
    pts = [Vector(p) for p in points]
    rings = []
    for k, p in enumerate(pts):
        t = (pts[min(k + 1, len(pts) - 1)] - pts[max(k - 1, 0)]).normalized()
        up = Vector((0, 1, 0)) if abs(t.y) < 0.9 else Vector((1, 0, 0))
        u = t.cross(up).normalized()
        v = t.cross(u).normalized()
        ring = []
        for i in range(n):
            a = 2.0 * math.pi * i / n
            q = p + (u * math.cos(a) + v * math.sin(a)) * radii[k]
            ring.append(bm.verts.new(G(q.x, q.y, q.z)))
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((a[i], a[j], b[j], b[i]))
    if cap:
        bm.faces.new(list(reversed(rings[0])))
        bm.faces.new(rings[-1])
    if own:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def ellipsoid(c, r, bm=None, seg=16, rings=10):
    own = bm is None
    if own:
        bm = bmesh.new()
    res = bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=1.0)
    for v in res["verts"]:
        gx, gy, gz = v.co.x, v.co.z, -v.co.y          # Blender → Godot yönü
        v.co = G(c[0] + gx * r[0], c[1] + gy * r[1], c[2] + gz * r[2])
    return bm


def torus(c, major, minor, axis="z", bm=None, seg=24, rseg=8):
    """Halka (gözlük çerçevesi, küpe, kolye). axis: halkanın baktığı Godot ekseni."""
    own = bm is None
    if own:
        bm = bmesh.new()
    vs = []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        ring = []
        for j in range(rseg):
            b = 2 * math.pi * j / rseg
            rr = major + minor * math.cos(b)
            h = minor * math.sin(b)
            if axis == "z":
                p = (c[0] + rr * math.cos(a), c[1] + rr * math.sin(a), c[2] + h)
            elif axis == "y":
                p = (c[0] + rr * math.cos(a), c[1] + h, c[2] + rr * math.sin(a))
            else:
                p = (c[0] + h, c[1] + rr * math.cos(a), c[2] + rr * math.sin(a))
            ring.append(bm.verts.new(G(*p)))
        vs.append(ring)
    for i in range(seg):
        a, b = vs[i], vs[(i + 1) % seg]
        for j in range(rseg):
            k = (j + 1) % rseg
            bm.faces.new((a[j], b[j], b[k], a[k]))
    return bm


def delete_faces(bm, pred):
    """Merkezi Godot koordinatında pred(x, y, z) doğru olan yüzleri sil (açıklık)."""
    kill = []
    for f in bm.faces:
        c = f.calc_center_median()
        if pred(c.x, c.z, -c.y):
            kill.append(f)
    bmesh.ops.delete(bm, geom=kill, context="FACES")


def gauss(d2, w):
    return math.exp(-d2 / (w * w))


# ---------------------------------------------------------------- gövde

BODY = {
    # (genişlik, derinlik, göğüs, bel, kalça, karın)
    "slim":   (0.93, 0.92, 0.030, 0.94, 0.95, 0.0),
    "avg":    (1.00, 1.00, 0.042, 1.00, 1.03, 0.004),
    "curvy":  (1.00, 1.02, 0.058, 0.93, 1.14, 0.0),
    "plump":  (1.16, 1.20, 0.060, 1.20, 1.18, 0.035),
}


def torso_rings_shape(kind, grow=0.0):
    w, d, bust, waist, _hip, belly = BODY[kind]
    rings = [
        # y,    rx,   rf,    rb
        (0.05, 0.128, 0.094, 0.098),
        (0.13, 0.114, 0.086, 0.092),
        (0.21, 0.116, 0.086, 0.092),
        (0.28, 0.128, 0.093, 0.097),
        (0.335, 0.136, 0.100, 0.099),
        (0.39, 0.143, 0.104, 0.099),
        (0.44, 0.150, 0.096, 0.098),
        (0.475, 0.160, 0.086, 0.094),
        (0.5, 0.156, 0.076, 0.086),
        (0.522, 0.135, 0.066, 0.076),
        (0.545, 0.105, 0.058, 0.066),
        (0.565, 0.075, 0.05, 0.056),
        (0.59, 0.05, 0.044, 0.046),
    ]
    out = []
    for (y, rx, rf, rb) in rings:
        wm = w * (waist if 0.08 < y < 0.26 else 1.0)
        out.append((y, rx * wm + grow, rf * d + grow, rb * d + grow))

    def shape(x, y, z, th, front):
        if front:
            b = bust * gauss((y - 0.385) ** 2, 0.055) * gauss((abs(x) - 0.068 * w) ** 2, 0.052)
            z -= b * (1.0 + grow * 8.0)
            z -= belly * gauss((y - 0.12) ** 2, 0.07) * gauss(x * x, 0.09)
        else:
            z += 0.006 * gauss((y - 0.43) ** 2, 0.05) * gauss((abs(x) - 0.07) ** 2, 0.05)
        return x, y, z

    return out, shape


def make_apron_bib(kind):
    rings, shape = torso_rings_shape(kind, grow=0.007)
    rings = [r for r in rings if 0.14 <= r[0] <= 0.45]
    bm = loft(rings, n=32, cap=False, shape=shape)
    delete_faces(bm, lambda x, y, z: z > -0.035 or abs(x) > 0.075)
    finish("apron_bib_" + kind, bm, subdiv=1, solidify=0.004)


def make_torso(kind):
    rings, shape = torso_rings_shape(kind)
    return finish("torso_" + kind, loft(rings, n=28, shape=shape), subdiv=1)


def make_pelvis(kind):
    w, d, _b, _wa, hip, _be = BODY[kind]
    rings = [
        (-0.135, 0.020, 0.020, 0.020),
        (-0.12, 0.075, 0.060, 0.065),
        (-0.085, 0.132, 0.090, 0.104),
        (-0.04, 0.164, 0.104, 0.124),
        (0.0, 0.170, 0.110, 0.126),
        (0.05, 0.152, 0.104, 0.112),
        (0.10, 0.126, 0.092, 0.096),
    ]
    out = [(y, rx * w * hip, rf * d, rb * d * (1.0 + 0.5 * (hip - 1.0))) for (y, rx, rf, rb) in rings]
    return finish("pelvis_" + kind, loft(out, n=26), subdiv=1)


def make_thigh(kind):
    f = {"slim": 0.92, "avg": 1.0, "curvy": 1.08, "plump": 1.2}[kind]
    rings = [(-0.47, 0.012, 0.012, 0.012), (-0.45, 0.046, 0.046, 0.046), (-0.38, 0.052, 0.050, 0.054),
             (-0.25, 0.064, 0.064, 0.066), (-0.10, 0.078, 0.078, 0.082), (0.0, 0.084, 0.084, 0.088),
             (0.04, 0.06, 0.06, 0.06)]
    out = [(y, r1 * f, r2 * f, r3 * f) for (y, r1, r2, r3) in rings]
    return finish("thigh_" + kind, loft(out, n=16), subdiv=1)


def make_shin(kind):
    f = {"slim": 0.93, "avg": 1.0, "curvy": 1.04, "plump": 1.16}[kind]
    rings = [(-0.43, 0.010, 0.010, 0.010), (-0.415, 0.028, 0.028, 0.030), (-0.36, 0.032, 0.032, 0.034),
             (-0.25, 0.043, 0.040, 0.050), (-0.13, 0.050, 0.044, 0.062), (-0.04, 0.048, 0.046, 0.050),
             (0.02, 0.049, 0.05, 0.048), (0.05, 0.03, 0.03, 0.03)]
    out = [(y, r1 * f, r2 * f, r3 * f) for (y, r1, r2, r3) in rings]
    return finish("shin_" + kind, loft(out, n=16), subdiv=1)


def make_arm():
    rings = [(-0.31, 0.012, 0.012, 0.012), (-0.295, 0.031, 0.031, 0.031), (-0.22, 0.034, 0.034, 0.035),
             (-0.12, 0.040, 0.040, 0.042), (-0.03, 0.045, 0.045, 0.046), (0.02, 0.048, 0.048, 0.048),
             (0.05, 0.03, 0.03, 0.03)]
    finish("upper_arm", loft(rings, n=14), subdiv=1)
    rings = [(-0.27, 0.010, 0.010, 0.010), (-0.255, 0.021, 0.024, 0.024), (-0.18, 0.026, 0.028, 0.028),
             (-0.07, 0.033, 0.034, 0.034), (0.0, 0.032, 0.033, 0.033), (0.03, 0.02, 0.02, 0.02)]
    finish("forearm", loft(rings, n=14), subdiv=1)
    # El: avuç (yanlara bakar), dört parmak hafif kıvrık, başparmak önde
    bm = ellipsoid((0.0, -0.305, -0.002), (0.016, 0.042, 0.038), seg=14, rings=10)
    for zi, (z, ln) in enumerate([(-0.022, 0.066), (-0.007, 0.074), (0.008, 0.07), (0.022, 0.058)]):
        pts = [(0.0, -0.335, z), (0.0, -0.335 - ln * 0.45, z - 0.004), (0.002, -0.335 - ln * 0.8, z - 0.012),
               (0.004, -0.335 - ln, z - 0.022)]
        tube(pts, [0.0085, 0.0078, 0.007, 0.0055], n=8, bm=bm)
    tube([(0.0, -0.29, -0.03), (0.004, -0.31, -0.046), (0.006, -0.33, -0.056), (0.006, -0.35, -0.06)],
         [0.01, 0.0092, 0.008, 0.006], n=8, bm=bm)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    finish("hand", bm, subdiv=1)


# ---------------------------------------------------------------- baş

def head_rings(scale=1.0, back_extra=0.0, y_from=-0.005):
    rings = [
        # y,     rx,    rf,    rb,   cx,  cz
        (-0.005, 0.012, 0.012, 0.012, 0.0, -0.058),
        (0.012, 0.034, 0.03, 0.034, 0.0, -0.05),
        (0.035, 0.054, 0.05, 0.06, 0.0, -0.032),
        (0.065, 0.068, 0.072, 0.078, 0.0, -0.014),
        (0.095, 0.076, 0.088, 0.09, 0.0, -0.004),
        (0.125, 0.079, 0.094, 0.098, 0.0, 0.003),
        (0.155, 0.079, 0.092, 0.101, 0.0, 0.008),
        (0.185, 0.074, 0.083, 0.099, 0.0, 0.011),
        (0.215, 0.061, 0.066, 0.086, 0.0, 0.014),
        (0.237, 0.040, 0.04, 0.058, 0.0, 0.016),
        (0.25, 0.012, 0.012, 0.018, 0.0, 0.017),
    ]
    out = []
    for (y, rx, rf, rb, cx, cz) in rings:
        if y < y_from:
            continue
        out.append((y * (1.0 + (scale - 1.0) * 0.6) - (scale - 1.0) * 0.02, rx * scale, rf * scale,
                    rb * scale + back_extra, cx, cz))
    return out


def head_shape(x, y, z, th, front):
    if front:
        # Göz çukurları (hafif içe), elmacık kemikleri, burun kökü
        for sx in (-1, 1):
            z += 0.007 * gauss((x - sx * 0.035) ** 2 + (y - 0.133) ** 2, 0.018)
            z -= 0.004 * gauss((x - sx * 0.05) ** 2 + (y - 0.1) ** 2, 0.02)
        # Yüz önü hafif düzleşir
        z += 0.006 * gauss(x * x, 0.03) * gauss((y - 0.07) ** 2, 0.05)
    return x, y, z


def make_head():
    finish("head", loft(head_rings(), n=32, shape=head_shape), subdiv=1)
    bm = tube([(0.0, 0.148, -0.091), (0.0, 0.128, -0.098), (0.0, 0.108, -0.106)], [0.006, 0.009, 0.012], n=10)
    ellipsoid((0.0, 0.098, -0.106), (0.016, 0.011, 0.012), bm=bm)
    for sx in (-1, 1):
        ellipsoid((sx * 0.011, 0.096, -0.1), (0.008, 0.007, 0.008), bm=bm)   # burun kanatları
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    finish("nose", bm, subdiv=1)
    bm = ellipsoid((0.0, 0.067, -0.091), (0.021, 0.0055, 0.0085))
    ellipsoid((0.0, 0.058, -0.09), (0.019, 0.0068, 0.0095), bm=bm)
    finish("lips", bm, subdiv=1)
    bm = ellipsoid((-0.083, 0.118, 0.012), (0.011, 0.027, 0.017))
    ellipsoid((0.083, 0.118, 0.012), (0.011, 0.027, 0.017), bm=bm)
    finish("ears", bm, subdiv=1)
    rings = [(0.545, 0.05, 0.046, 0.05), (0.6, 0.045, 0.042, 0.046), (0.66, 0.042, 0.038, 0.044), (0.69, 0.04, 0.036, 0.042)]
    finish("neck", loft(rings, n=16), subdiv=1)


# ---------------------------------------------------------------- saç

def hair_shell(bottom_y, hang_rx=0.094, hang_rb=0.112, hang_rf=0.07, front_y=0.178, bang_y=None,
               lift=0.013, strands=0.010, ears_free=False, nape_y=None, flare=0.0):
    """Kafadan bağımsız saç kabuğu: tepede kafayı sarar, kulak hizasından aşağı düz dökülür.
    Ön yüz açık; saç çizgisi kavisli (şakaklarda aşağı iner). strands: tel tel ince çizgiler."""
    rings = []
    hr = head_rings()
    def head_at(y):
        for a, b in zip(hr, hr[1:]):
            if a[0] <= y <= b[0]:
                t = (y - a[0]) / (b[0] - a[0])
                return [a[k] + (b[k] - a[k]) * t for k in range(6)]
        return list(hr[-1]) if y > hr[-1][0] else list(hr[0])
    ys = []
    y = 0.262
    while y > bottom_y:
        ys.append(y)
        y -= 0.022 if y > 0.1 else 0.035
    ys.append(bottom_y)
    for y in reversed(ys):
        h = head_at(min(y, 0.25))
        if y >= 0.25:
            rx, rf, rb, cz = 0.01, 0.01, 0.014, h[5]
        elif y > 0.125:
            rx, rf, rb, cz = h[1] + lift, h[2] + lift, h[3] + lift + 0.008, h[5]
        else:
            t = min(1.0, (0.125 - y) / 0.12)
            rx = hang_rx + flare * max(0.0, -y) * 2.0
            rf, rb, cz = hang_rf, hang_rb + flare * max(0.0, -y), 0.01
        rings.append((y, rx, rf, rb, 0.0, cz))

    def strand(x, y, z, th, front):
        if strands > 0 and y < 0.245:
            m = 1.0 + strands * math.sin(th * 46.0) * (0.6 + 0.4 * math.sin(th * 7.0))
            x *= m
            z = z * m if not front else z
        if y > 0.23 and abs(x) < 0.012:          # ayrım çizgisi
            y -= 0.004
        return x, y, z

    bm = loft(rings, n=48, cap=False, shape=strand)
    hl = front_y if bang_y is None else bang_y

    def cut(x, y, z):
        if y > 0.24:
            return False
        line = hl - 0.55 * x * x / 0.0049 * 0.04         # şakaklara doğru kavisle iner
        if z < -0.03 and y < line and abs(x) < 0.078:
            return True
        if z < -0.045 and abs(x) < 0.084 and y < 0.11:     # yüz yanları açık
            return True
        if nape_y is not None and y < nape_y and z > -0.02 and abs(x) < 0.07:
            return True
        if ears_free and abs(x) > 0.06 and 0.085 < y < 0.15 and -0.03 < z < 0.04:
            return True
        return False

    delete_faces(bm, cut)
    return bm


def make_hair():
    # Toplu saç tabanı (topuz, at kuyruğu): başa yakın, kulak üstünde biter
    finish("hair_cap", hair_shell(0.075, hang_rx=0.084, hang_rb=0.1, hang_rf=0.06, lift=0.009, strands=0.006,
                                  ears_free=True), subdiv=1, solidify=0.007)
    # Uzun düz: omuz altına kadar dökülür; önde iki tutam omuzlara düşer
    bm = hair_shell(-0.3, hang_rx=0.1, hang_rb=0.118, hang_rf=0.075, strands=0.012, flare=0.08)
    delete_faces(bm, lambda x, y, z: y < 0.03 and z < 0.03)       # çene altı önü açık (sırtta perde)
    finish("hair_long", bm, subdiv=1, solidify=0.012)
    bm = tube([(-0.077, 0.15, -0.035), (-0.092, 0.06, -0.038), (-0.103, -0.05, -0.045), (-0.11, -0.14, -0.055)],
              [0.02, 0.025, 0.023, 0.01], n=10)
    tube([(0.077, 0.15, -0.035), (0.092, 0.06, -0.038), (0.103, -0.05, -0.045), (0.11, -0.14, -0.055)],
         [0.02, 0.025, 0.023, 0.01], n=10, bm=bm)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    finish("hair_long_front", bm, subdiv=1)
    # Küt (bob): çene hizasına dökülür, kahküllü, uçları hafif içe kıvrık
    finish("hair_bob", hair_shell(0.035, hang_rx=0.098, hang_rb=0.114, hang_rf=0.076, bang_y=0.158,
                                  strands=0.012), subdiv=1, solidify=0.012)
    # Topuz
    bm = ellipsoid((0.0, 0.205, 0.098), (0.046, 0.042, 0.04))
    torus((0.0, 0.192, 0.085), 0.034, 0.008, axis="x", bm=bm)
    finish("hair_bun", bm, subdiv=1)
    # At kuyruğu (toka + kuyruk)
    bm = torus((0.0, 0.175, 0.104), 0.016, 0.006, axis="x")
    tube([(0.0, 0.175, 0.11), (0.0, 0.15, 0.142), (0.0, 0.08, 0.152), (0.0, 0.0, 0.142), (0.0, -0.09, 0.125)],
         [0.022, 0.028, 0.026, 0.018, 0.006], n=12, bm=bm)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    finish("hair_pony", bm, subdiv=1)
    # Kıvırcık afro: kafa çevresinde kıvrım topları (yüz açık)
    bm = bmesh.new()
    import random
    rnd = random.Random(7)
    for i in range(170):
        u = rnd.random() * 2 - 1
        a = rnd.random() * math.tau
        s = math.sqrt(1 - u * u)
        dx, dy, dz = s * math.cos(a), u, s * math.sin(a)
        if dy < -0.35:
            continue
        if dz < -0.25 and dy < 0.55:          # yüz önü açık
            continue
        r = 0.13 + rnd.random() * 0.02
        c = (dx * r * 0.95, 0.15 + dy * r * 0.9, 0.02 + dz * r)
        rr = rnd.uniform(0.026, 0.04)
        res = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=rr)
        for v in res["verts"]:
            gx, gy, gz = v.co.x, v.co.z, -v.co.y
            v.co = G(c[0] + gx, c[1] + gy, c[2] + gz)
    finish("hair_curly", bm, subdiv=0)
    # Kısa (pixie): kulak üstünde biter, ense kısa, dağınık
    bm = hair_shell(0.09, hang_rx=0.087, hang_rb=0.104, hang_rf=0.066, lift=0.011, strands=0.018, ears_free=True,
                    front_y=0.172)
    finish("hair_pixie", bm, subdiv=1, solidify=0.009)


def make_scarf():
    # Başörtüsü: başı saran kukuleta (yüz açık) + omuzlara dökülen etek
    rings = head_rings(scale=1.16, back_extra=0.012, y_from=-0.005)
    bm = loft(rings, n=32, cap=False)

    def face_open(x, y, z):
        return z < -0.02 and 0.015 < y < 0.172 and abs(x) < 0.068 + 0.012 * (y > 0.05)

    delete_faces(bm, face_open)
    finish("scarf", bm, subdiv=1, solidify=0.008)
    rings = []
    for y, rx, rf, rb in [(0.03, 0.075, 0.07, 0.085), (-0.03, 0.1, 0.085, 0.1), (-0.09, 0.15, 0.115, 0.115),
                          (-0.15, 0.2, 0.13, 0.13)]:
        rings.append((y, rx, rf, rb))

    def drape(x, y, z, th, front):
        if front:
            y -= 0.07 * gauss(x * x, 0.09) * max(0.0, -y) / 0.15     # önde sivri iner
        return x, y, z

    finish("scarf_drape", loft(rings, n=28, cap=False, shape=drape), subdiv=1, solidify=0.008)


# ---------------------------------------------------------------- giysi

def make_clothes():
    def folds(k, depth):
        def f(x, y, z, th, front):
            t = max(0.0, min(1.0, (0.05 - y) / depth))
            m = 1.0 + 0.045 * math.sin(th * k) * t
            return x * m, y, z * m
        return f

    rings = [(0.085, 0.13, 0.098, 0.104), (0.03, 0.172, 0.12, 0.13), (-0.08, 0.19, 0.14, 0.15),
             (-0.2, 0.21, 0.16, 0.17), (-0.32, 0.228, 0.175, 0.186), (-0.42, 0.24, 0.186, 0.196)]
    finish("skirt", loft(rings, n=32, cap=False, shape=folds(9, 0.45)), subdiv=1, solidify=0.006)
    rings = rings[:-1] + [(-0.42, 0.25, 0.2, 0.21), (-0.6, 0.27, 0.22, 0.23), (-0.79, 0.29, 0.24, 0.25)]
    finish("skirt_long", loft(rings, n=32, cap=False, shape=folds(11, 0.8)), subdiv=1, solidify=0.006)
    # Önlük: etek önünde panel + göğüs parçası + askılar
    rings = [(0.075, 0.15, 0.115, 0.0), (-0.1, 0.205, 0.158, 0.0), (-0.33, 0.236, 0.188, 0.0)]
    bm = loft(rings, n=32, cap=False, shape=folds(5, 0.4))
    delete_faces(bm, lambda x, y, z: z > -0.07 or abs(x) > 0.13)
    finish("apron_skirt", bm, subdiv=1, solidify=0.004)
    for kind in BODY:
        make_apron_bib(kind)
    # Kollar
    rings = [(-0.12, 0.048, 0.048, 0.049), (-0.05, 0.051, 0.051, 0.052), (0.01, 0.052, 0.052, 0.052),
             (0.045, 0.034, 0.04, 0.04)]
    finish("sleeve_short", loft(rings, n=16, cap=False), subdiv=1, solidify=0.004)
    rings = [(-0.3, 0.039, 0.039, 0.04), (-0.2, 0.042, 0.042, 0.043), (-0.08, 0.048, 0.048, 0.05),
             (0.03, 0.055, 0.055, 0.055)]
    finish("sleeve_long", loft(rings, n=16, cap=False), subdiv=1, solidify=0.005)
    rings = [(-0.235, 0.03, 0.03, 0.03), (-0.12, 0.036, 0.037, 0.037), (0.03, 0.04, 0.04, 0.04)]
    finish("cuff", loft(rings, n=16, cap=False), subdiv=1, solidify=0.005)
    # İşçi yeleği (fabrika): gövdeyi saran, önü açık + iki yansıtıcı şerit
    rings = [(0.1, 0.13, 0.1, 0.104), (0.25, 0.14, 0.104, 0.104), (0.38, 0.156, 0.12, 0.106),
             (0.48, 0.17, 0.098, 0.1)]
    bm = loft(rings, n=28, cap=False)
    delete_faces(bm, lambda x, y, z: z < -0.06 and abs(x) < 0.035)
    finish("vest", bm, subdiv=1, solidify=0.006)
    bm = bmesh.new()
    for y in (0.17, 0.3):
        part = loft([(y - 0.014, 0.142, 0.112, 0.112), (y + 0.014, 0.146, 0.114, 0.113)], n=28, cap=False)
        delete_faces(part, lambda x, yy, z: z < -0.06 and abs(x) < 0.035)
        me = bpy.data.meshes.new("tmp")
        part.to_mesh(me)
        part.free()
        bm.from_mesh(me)
        bpy.data.meshes.remove(me)
    finish("vest_stripes", bm, subdiv=0, solidify=0.004)
    # Baret
    rings = [(0.15, 0.1, 0.112, 0.112), (0.2, 0.098, 0.11, 0.11), (0.25, 0.08, 0.09, 0.09), (0.285, 0.045, 0.05, 0.05),
             (0.298, 0.01, 0.01, 0.01)]
    bm = loft(rings, n=28, cap=False)
    brim = loft([(0.148, 0.112, 0.15, 0.122), (0.156, 0.11, 0.146, 0.12)], n=28)
    me = bpy.data.meshes.new("tmp")
    brim.to_mesh(me)
    brim.free()
    bm.from_mesh(me)
    bpy.data.meshes.remove(me)
    finish("hardhat", bm, subdiv=1, solidify=0.006)


# ---------------------------------------------------------------- ayak ve ayakkabı

def make_feet():
    # Çıplak ayak (bileğe göre): topuk arkada, parmaklar önde
    bm = ellipsoid((0.0, -0.05, -0.05), (0.038, 0.028, 0.105))
    ellipsoid((0.0, -0.035, 0.0), (0.032, 0.04, 0.04), bm=bm)
    finish("foot", bm, subdiv=1)
    # Ev terliği: yumuşak taban + üstte geniş bant
    bm = ellipsoid((0.0, -0.072, -0.05), (0.048, 0.011, 0.122))
    finish("slipper_sole", bm, subdiv=1)
    bm = ellipsoid((0.0, -0.06, -0.085), (0.05, 0.034, 0.055), seg=20)
    delete_faces(bm, lambda x, y, z: y < -0.062)
    finish("slipper_band", bm, subdiv=1, solidify=0.006)
    # Babet: ayağı saran kapalı ayakkabı + taban
    bm = ellipsoid((0.0, -0.052, -0.052), (0.043, 0.03, 0.112))
    delete_faces(bm, lambda x, y, z: y > -0.035 and z > -0.06)
    finish("shoe_flat", bm, subdiv=1, solidify=0.006)
    # Topuklu: babet + topuk bloğu
    bm = ellipsoid((0.0, 0.012, 0.03), (0.014, 0.03, 0.014))
    finish("heel", bm, subdiv=0)


# ---------------------------------------------------------------- aksesuar

def make_accessories():
    bm = bmesh.new()
    for sx in (-1, 1):
        torus((sx * 0.036, 0.135, -0.108), 0.021, 0.0028, axis="z", bm=bm, seg=20, rseg=6)
        tube([(sx * 0.057, 0.137, -0.106), (sx * 0.08, 0.14, -0.07), (sx * 0.085, 0.137, 0.0), (sx * 0.08, 0.115, 0.03)],
             [0.0026, 0.0026, 0.0026, 0.0026], n=6, bm=bm)
    tube([(-0.015, 0.138, -0.112), (0.0, 0.142, -0.114), (0.015, 0.138, -0.112)], [0.0025, 0.0025, 0.0025], n=6, bm=bm)
    finish("glasses", bm, subdiv=0)
    bm = bmesh.new()
    for sx in (-1, 1):
        torus((sx * 0.087, 0.085, 0.01), 0.009, 0.0018, axis="x", bm=bm, seg=16, rseg=6)
    finish("earrings", bm, subdiv=0)
    bm = torus((0.0, 0.565, 0.0), 0.062, 0.0028, axis="y", seg=32, rseg=6)
    ellipsoid((0.0, 0.53, -0.066), (0.008, 0.011, 0.004), bm=bm)
    finish("necklace", bm, subdiv=0)


def main():
    clear_scene()
    for k in BODY:
        make_torso(k)
        make_pelvis(k)
        make_thigh(k)
        make_shin(k)
    make_arm()
    make_head()
    make_hair()
    make_scarf()
    make_clothes()
    make_feet()
    make_accessories()
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=os.path.abspath(OUT), export_format="GLB", export_apply=True,
                              export_materials="NONE", export_yup=True, use_selection=False)
    print("yazıldı:", os.path.abspath(OUT), "nesne:", len(bpy.data.objects))
    tri = 0
    for ob in bpy.data.objects:
        dg = bpy.context.evaluated_depsgraph_get()
        me = ob.evaluated_get(dg).to_mesh()
        me.calc_loop_triangles()
        tri += len(me.loop_triangles)
        ob.evaluated_get(dg).to_mesh_clear()
    print("toplam üçgen (tüm parçalar):", tri)


if __name__ == "__main__":
    main()
