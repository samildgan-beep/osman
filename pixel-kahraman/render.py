#!/usr/bin/env python3
"""Pixel art aksiyon: "Ay Kılıcı" - kahraman ve taş dev. 10 sn, 9:16.

270x480 piksel ızgara, 4x en-yakın-komşu büyütme -> 1080x1920.
Her kare yalnızca kare numarasından hesaplanır.
Kullanım: python3 render.py [cikti.mp4]  |  python3 render.py --png 30 64 150
"""
import math
import subprocess
import sys
import wave

import numpy as np
from PIL import Image, ImageDraw

W, H, S = 270, 480, 4
FPS, N = 30, 300
GX, GY = 500, 820            # devin ayak merkezi, zemin çizgisi (dünya koordinatı)


def hx(c):
    c = c.lstrip('#')
    return tuple(int(c[i:i + 2], 16) for i in (0, 2, 4))


# ---------------------------------------------------------------- palet
OL = hx('14121c')                       # dış çizgi
SKY = [hx(c) for c in ('141827', '1a2033', '212a40', '2b344d', '3a425c',
                       '545064', '7a675f', 'a07f5f')]
MOUNT = hx('2a2c3e')
RUIN, RUIN_RIM = hx('23283a'), hx('39415a')
G_TOP, G1, G2, G3 = hx('6d6878'), hx('4c4858'), hx('3a3646'), hx('2b2835')
ST_D, ST_M, ST_L, ST_R = hx('2f3242'), hx('4b4f63'), hx('6a7088'), hx('9aa2bb')
MOSS = hx('4f6b4a')
CR_D, CR, CR_L = hx('1c0e10'), hx('e8552f'), hx('ffb070')
AR_L, AR_M, AR_D = hx('c3cede'), hx('7d8aa3'), hx('48536b')
CAPE, CAPE_D = hx('b5333b'), hx('7a2030')
SKIN, SKIN_D = hx('e9b48f'), hx('c98d6b')
BELT, BOOT = hx('6b4a3a'), hx('3a2f35')
BL_C, BL_E, HILT = hx('eef7f4'), hx('8fd0d0'), hx('d9a441')
MOON, MOON_D = hx('e9e4d0'), hx('c9c2aa')
DUST = hx('8a7f78')
FLASH = hx('eef7f4')


def clamp(x, a=0.0, b=1.0):
    return max(a, min(b, x))


def lerp(a, b, t):
    return a + (b - a) * t


def seg_t(f, f0, f1, ease=lambda x: x):
    return ease(clamp((f - f0) / (f1 - f0)))


def e_out(x):
    return 1 - (1 - x) ** 3


def e_in(x):
    return x * x * x


def e_io(x):
    return 3 * x * x - 2 * x * x * x


def rnd(seed):
    """seed'li rastgele (aynı kare, aynı sayı)."""
    t = (seed * 2654435761 + 0x6D2B79F5) & 0xFFFFFFFF
    t = (t ^ (t >> 15)) * (t | 1) & 0xFFFFFFFF
    t ^= (t + ((t ^ (t >> 7)) * (t | 61))) & 0xFFFFFFFF
    return ((t ^ (t >> 14)) & 0xFFFFFFFF) / 4294967296


# ---------------------------------------------------------------- statik katmanlar (bir kez çizilir)
def checker(w, h):
    yy, xx = np.mgrid[0:h, 0:w]
    return (xx + yy) % 2 == 0


def build_sky():
    h = 620
    arr = np.zeros((h, W, 3), np.uint8)
    n = len(SKY)
    band = h / n
    chk = checker(W, h)
    for y in range(h):
        i = min(n - 1, int(y / band))
        arr[y, :] = SKY[i]
        # bant geçişinde 3 satır dither
        if i + 1 < n and (i + 1) * band - y <= 3:
            arr[y, chk[y]] = SKY[i + 1]
    im = Image.fromarray(arr, 'RGB')
    d = ImageDraw.Draw(im)
    for k in range(70):
        x, y = int(rnd(k) * W), int(rnd(k + 500) * 300)
        c = MOON if rnd(k + 900) > 0.8 else MOON_D
        d.point((x, y), fill=c)
    return im


def build_mountains():
    w, h = 700, 900
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    pts = [(0, 900)]
    x = 0
    k = 0
    while x <= w:
        pts.append((x, 740 - 120 - int(rnd(k + 40) * 110)))
        x += 18 + int(rnd(k + 80) * 30)
        pts.append((x, 740 - 60 - int(rnd(k + 120) * 50)))
        x += 14 + int(rnd(k + 160) * 20)
        k += 1
    pts.append((w, 900))
    d.polygon(pts, fill=MOUNT)
    return im


def build_ruins():
    w, h = 900, 900
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    base = 780
    cols = [(40, 230, 0), (95, 260, 1), (150, 170, 0), (330, 280, 0), (385, 250, 1),
            (470, 190, 0), (610, 270, 0), (660, 220, 1), (760, 240, 0), (820, 160, 0)]
    for x, hgt, broken in cols:
        top = base - hgt
        d.rectangle([x, top, x + 20, base], fill=RUIN)
        d.rectangle([x + 17, top, x + 20, base], fill=RUIN_RIM)
        for yy in range(top + 8, base, 14):
            d.line([(x + 3, yy), (x + 15, yy)], fill=OL)
        if broken:
            d.polygon([(x - 2, top), (x + 8, top - 10), (x + 14, top - 4), (x + 22, top - 14),
                       (x + 22, top)], fill=RUIN)
        else:
            d.rectangle([x - 5, top - 8, x + 25, top], fill=RUIN)
            d.rectangle([x - 5, top - 8, x + 25, top - 7], fill=RUIN_RIM)
    # kemer
    d.rectangle([330, base - 300, 405, base - 280], fill=RUIN)
    d.rectangle([330, base - 300, 405, base - 299], fill=RUIN_RIM)
    return im


def build_ground():
    w, h = 1000, 900
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rectangle([0, GY, w, h], fill=G1)
    d.rectangle([0, GY, w, GY + 1], fill=G_TOP)
    rows = [GY + 2, GY + 16, GY + 34, GY + 58]
    for j, y in enumerate(rows):
        d.line([(0, y), (w, y)], fill=G3)
        if j + 1 < len(rows):
            y2 = rows[j + 1]
            off = (j * 13) % 26
            for x in range(off, w, 26 + j * 6):
                d.line([(x, y), (x, y2)], fill=G3)
                d.line([(x + 1, y + 1), (x + 12, y + 1)], fill=G_TOP if j == 0 else G2)
    d.rectangle([0, GY + 58, w, h], fill=G2)
    for k in range(60):
        x = int(rnd(k + 3000) * w)
        y = GY + 3 + int(rnd(k + 3100) * 50)
        d.point((x, y), fill=G3 if k % 2 else G_TOP)
    # moloz
    for x in (120, 205, 640, 735, 860):
        d.polygon([(x, GY), (x + 4, GY - 5), (x + 10, GY - 6), (x + 13, GY)], fill=G2)
        d.line([(x + 4, GY - 5), (x + 10, GY - 6)], fill=G_TOP)
    return im


SKY_IM = build_sky()
MOUNT_IM = build_mountains()
RUIN_IM = build_ruins()
GROUND_IM = build_ground()


# ---------------------------------------------------------------- çizim yardımcıları
def thick(d, p0, p1, w, fill, outline=OL):
    (x0, y0), (x1, y1) = p0, p1
    dx, dy = x1 - x0, y1 - y0
    L = math.hypot(dx, dy) or 1
    nx, ny = -dy / L * w / 2, dx / L * w / 2
    pts = [(x0 + nx, y0 + ny), (x1 + nx, y1 + ny), (x1 - nx, y1 - ny), (x0 - nx, y0 - ny)]
    if outline:
        nx2, ny2 = -dy / L * (w / 2 + 1), dx / L * (w / 2 + 1)
        ex, ey = dx / L, dy / L
        d.polygon([(x0 + nx2 - ex, y0 + ny2 - ey), (x1 + nx2 + ex, y1 + ny2 + ey),
                   (x1 - nx2 + ex, y1 - ny2 + ey), (x0 - nx2 - ex, y0 - ny2 - ey)], fill=outline)
    d.polygon(pts, fill=fill)
    return pts


def disc(d, cx, cy, r, fill):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=fill)


def rect(d, x0, y0, x1, y1, fill):
    d.rectangle([round(x0), round(y0), round(x1), round(y1)], fill=fill)


# ---------------------------------------------------------------- dev (golem)
L_SH = (GX - 100, GY - 225)
R_SH = (GX + 100, GY - 225)
UA, FA = 110, 105

CRACKS = [  # (seviye, nokta listesi; devin ayak merkezine göre)
    (0, [(0, -240), (-6, -225), (4, -210), (-3, -195), (5, -180)]),
    (0, [(-14, -300), (-8, -290), (-12, -280)]),
    (1, [(12, -306), (5, -292), (14, -282), (8, -268)]),
    (1, [(-95, -250), (-82, -238), (-90, -224)]),
    (1, [(-30, -300), (-22, -286), (-28, -274)]),
    (2, [(-60, -250), (-30, -230), (-40, -205), (-10, -190), (20, -170), (50, -150)]),
    (2, [(-35, -120), (-30, -95), (-38, -70)]),
    (2, [(35, -110), (30, -80), (38, -55)]),
    (2, [(-50, -112), (0, -100), (45, -114)]),
    (2, [(0, -306), (2, -290), (-2, -275), (1, -256)]),
    (2, [(60, -245), (40, -220), (55, -200)]),
]


def ik(sh, target, a, b, left=True):
    sx, sy = sh
    tx, ty = target
    dx, dy = tx - sx, ty - sy
    d = min(math.hypot(dx, dy), a + b - 0.5)
    base = math.atan2(dy, dx)
    cosA = clamp((a * a + d * d - b * b) / (2 * a * d), -1, 1)
    A = math.acos(cosA)
    best = None
    for sgn in (1, -1):
        ang = base + sgn * A
        e = (sx + a * math.cos(ang), sy + a * math.sin(ang))
        if best is None or (e[0] < best[0] if left else e[0] > best[0]):
            best = e
    ex, ey = best
    ang2 = math.atan2(ty - ey, tx - ex)
    f = (ex + b * math.cos(ang2), ey + b * math.sin(ang2))
    return best, f


def stone_block(d, x0, y0, x1, y1, seed, flash=False):
    if flash:
        rect(d, x0 - 1, y0 - 1, x1 + 1, y1 + 1, FLASH)
        return
    rect(d, x0 - 1, y0 - 1, x1 + 1, y1 + 1, OL)
    rect(d, x0, y0, x1, y1, ST_M)
    rect(d, x0, y0, x1, y0 + 2, ST_L)
    rect(d, x1 - 2, y0, x1, y1, ST_L)
    rect(d, x1, y0, x1, y1 - 3, ST_R)
    rect(d, x0, y1 - 3, x1, y1, ST_D)
    rect(d, x0, y0, x0 + 1, y1, ST_D)
    w, h = int(x1 - x0), int(y1 - y0)
    for k in range(max(2, w * h // 140)):
        px = x0 + 3 + int(rnd(seed * 31 + k) * max(1, w - 6))
        py = y0 + 4 + int(rnd(seed * 37 + k + 7) * max(1, h - 8))
        d.point((px, py), fill=ST_D if k % 3 else ST_L)
    if seed % 3 == 0:
        mx = x0 + 2 + int(rnd(seed + 99) * max(1, w - 14))
        rect(d, mx, y0, mx + 10, y0 + 3, MOSS)
        rect(d, mx + 3, y0 + 4, mx + 6, y0 + 5, MOSS)


def stone_limb(d, p0, p1, w, flash=False):
    if flash:
        thick(d, p0, p1, w, FLASH, outline=FLASH)
        return
    thick(d, p0, p1, w, ST_M)
    (x0, y0), (x1, y1) = p0, p1
    L = math.hypot(x1 - x0, y1 - y0) or 1
    nx, ny = -(y1 - y0) / L, (x1 - x0) / L
    if nx < 0:
        nx, ny = -nx, -ny
    o = w / 2 - 2
    d.line([(x0 + nx * o, y0 + ny * o), (x1 + nx * o, y1 + ny * o)], fill=ST_L, width=3)
    d.line([(x0 - nx * o, y0 - ny * o), (x1 - nx * o, y1 - ny * o)], fill=ST_D, width=3)
    # taş ekleri
    for t in (0.33, 0.66):
        cx, cy = lerp(x0, x1, t), lerp(y0, y1, t)
        d.line([(cx - nx * (w / 2 - 1), cy - ny * (w / 2 - 1)),
                (cx + nx * (w / 2 - 1), cy + ny * (w / 2 - 1))], fill=OL, width=1)


def draw_crack(d, pts, ox, oy, glow, jx=0):
    P = [(GX + x + ox + jx, GY + y + oy) for x, y in pts]
    d.line(P, fill=CR_D, width=3)
    if glow > 0:
        d.line(P, fill=CR, width=1)
    if glow > 0.6:
        for (x, y) in P[1:-1]:
            d.point((x, y), fill=CR_L)


def draw_golem(d, ox, oy, st):
    fl = st['flash']
    jx = st.get('jit', 0)
    hd = st.get('head', 0)
    O = lambda p: (p[0] + ox + jx, p[1] + oy)
    # uzak kol (arkada, koyu)
    e, fst = ik(R_SH, st['rfist'], UA, FA, left=False)
    if not fl:
        thick(d, O(R_SH), O(e), 32, ST_D)
        thick(d, O(e), O(fst), 36, ST_D)
        rect(d, *O((fst[0] - 22, fst[1] - 20)), *O((fst[0] + 22, fst[1] + 20)), OL)
        rect(d, *O((fst[0] - 21, fst[1] - 19)), *O((fst[0] + 21, fst[1] + 19)), ST_D)
    else:
        thick(d, O(R_SH), O(e), 32, FLASH, FLASH)
        thick(d, O(e), O(fst), 36, FLASH, FLASH)
    # bacaklar
    stone_block(d, *O((GX - 56, GY - 90)), *O((GX - 10, GY - 12)), 3, fl)
    stone_block(d, *O((GX + 10, GY - 90)), *O((GX + 56, GY - 12)), 4, fl)
    stone_block(d, *O((GX - 62, GY - 14)), *O((GX - 6, GY)), 5, fl)
    stone_block(d, *O((GX + 6, GY - 14)), *O((GX + 62, GY)), 7, fl)
    # leğen
    stone_block(d, *O((GX - 70, GY - 126)), *O((GX + 70, GY - 90)), 9, fl)
    # gövde (yamuk)
    tor = [O((GX - 70, GY - 126)), O((GX + 70, GY - 126)), O((GX + 100, GY - 250)),
           O((GX - 100, GY - 250))]
    if fl:
        d.polygon(tor, fill=FLASH)
    else:
        d.polygon([(x - 1, y + 1) if i < 2 else (x - 1, y - 1) for i, (x, y) in
                   enumerate(tor)], fill=OL)
        d.polygon(tor, fill=ST_M)
        d.line([tor[1], tor[2]], fill=ST_L, width=3)
        d.line([tor[2], tor[3]], fill=ST_R, width=2)
        d.line([tor[0], tor[3]], fill=ST_D, width=3)
        # göğüs plakası
        stone_block(d, *O((GX - 44, GY - 232)), *O((GX + 44, GY - 168)), 12)
        # taş dikişleri
        for yy in (-150, -200):
            d.line([O((GX - 60 + (yy + 150) * -0.2, GY + yy)), O((GX - 44, GY + yy))], fill=OL)
            d.line([O((GX + 44, GY + yy)), O((GX + 60 - (yy + 150) * -0.2, GY + yy))], fill=OL)
    # baş
    hx0 = GX - 35 + hd
    stone_block(d, *O((hx0, GY - 306)), *O((hx0 + 70, GY - 252)), 15, fl)
    stone_block(d, *O((hx0 + 8, GY - 262)), *O((hx0 + 62, GY - 246)), 16, fl)   # çene
    if not fl:
        eye = st['eye']
        for ex in (hx0 + 12, hx0 + 44):
            rect(d, *O((ex - 1, GY - 287)), *O((ex + 14, GY - 280)), OL)
            if eye > 0:
                rect(d, *O((ex, GY - 286)), *O((ex + 13, GY - 281)), CR if eye < 1 else CR_L)
                if eye >= 1:
                    rect(d, *O((ex + 3, GY - 285)), *O((ex + 9, GY - 282)), FLASH)
    # omuz kayaları
    stone_block(d, *O((GX + 70, GY - 262)), *O((GX + 130, GY - 210)), 18, fl)
    # yakın kol
    e, fst = ik(L_SH, st['lfist'], UA, FA, left=True)
    stone_limb(d, O(L_SH), O(e), 34, fl)
    stone_limb(d, O(e), O(fst), 40, fl)
    stone_block(d, *O((fst[0] - 25, fst[1] - 23)), *O((fst[0] + 25, fst[1] + 23)), 21, fl)
    if not fl:
        for k in range(3):   # parmak boğumları
            fx = fst[0] - 25 + 4 + k * 15
            d.line([O((fx + 10, fst[1] - 22)), O((fx + 10, fst[1] - 6))], fill=OL)
    stone_block(d, *O((GX - 130, GY - 262)), *O((GX - 70, GY - 210)), 24, fl)
    # çatlaklar
    if not fl:
        for lvl, pts in CRACKS:
            if lvl <= st['crack']:
                pts2 = [(x + (hd if y < -250 else 0), y) for x, y in pts]
                draw_crack(d, pts2, ox, oy, st['glow'], jx)
    return fst


# ---------------------------------------------------------------- kahraman
POSES = {
    'stand': dict(lean=0, th1=12, sh1=0, th2=-12, sh2=0, ua1=25, fa1=70, ua2=-10, fa2=10, sw=125),
    'r0': dict(lean=22, th1=50, sh1=-5, th2=-40, sh2=-95, ua1=-35, fa1=-70, ua2=45, fa2=95, sw=-110),
    'r1': dict(lean=22, th1=15, sh1=-50, th2=-5, sh2=-25, ua1=-20, fa1=-60, ua2=20, fa2=70, sw=-115),
    'r2': dict(lean=22, th1=-40, sh1=-95, th2=50, sh2=-5, ua1=-45, fa1=-80, ua2=-20, fa2=20, sw=-105),
    'r3': dict(lean=22, th1=-5, sh1=-25, th2=15, sh2=-50, ua1=-30, fa1=-65, ua2=10, fa2=50, sw=-112),
    'dash': dict(lean=50, th1=75, sh1=20, th2=-55, sh2=-70, ua1=-70, fa1=-95, ua2=70, fa2=100, sw=-100),
    'jump': dict(lean=10, th1=75, sh1=-15, th2=25, sh2=-70, ua1=150, fa1=170, ua2=-50, fa2=-30, sw=175),
    'fall': dict(lean=0, th1=45, sh1=-35, th2=20, sh2=-55, ua1=130, fa1=155, ua2=150, fa2=170, sw=165),
    'land': dict(lean=38, th1=88, sh1=0, th2=-40, sh2=-92, ua1=60, fa1=95, ua2=-65, fa2=-35, sw=95),
    'up': dict(lean=-8, th1=45, sh1=-20, th2=-20, sh2=-60, ua1=170, fa1=195, ua2=-60, fa2=-40, sw=215),
    'down': dict(lean=28, th1=35, sh1=-30, th2=-45, sh2=-80, ua1=85, fa1=70, ua2=-75, fa2=-50, sw=55),
    'side': dict(lean=15, th1=40, sh1=-25, th2=-35, sh2=-75, ua1=100, fa1=95, ua2=-80, fa2=-60, sw=95),
    'dive': dict(lean=168, th1=172, sh1=178, th2=192, sh2=186, ua1=8, fa1=2, ua2=-12, fa2=-4, sw=0),
    'plant': dict(lean=30, th1=85, sh1=0, th2=-35, sh2=-100, ua1=40, fa1=15, ua2=-70, fa2=-40, sw=0),
    'kick': dict(lean=-25, th1=100, sh1=95, th2=40, sh2=-30, ua1=140, fa1=150, ua2=-120, fa2=-140, sw=160),
}
THIGH, SHIN, UARM, FARM, TORSO, BLADE = 12, 12, 9, 9, 18, 30


def vec(a, L, face):
    r = math.radians(a)
    return math.sin(r) * L * face, math.cos(r) * L


def leg_extent(p):
    return max(math.cos(math.radians(p['th1'])) * THIGH + math.cos(math.radians(p['sh1'])) * SHIN,
               math.cos(math.radians(p['th2'])) * THIGH + math.cos(math.radians(p['sh2'])) * SHIN)


def draw_hero(d, x, y, pose, face, f, ox, oy, grounded=True, wind=0.3, glow=0.0, tint=None):
    p = POSES[pose]
    hipx = x + ox
    hipy = y + oy - (leg_extent(p) if grounded else 0)
    lr = math.radians(p['lean'])
    up = (math.sin(lr) * face, -math.cos(lr))
    T = (hipx + up[0] * TORSO, hipy + up[1] * TORSO)
    Hc = (hipx + up[0] * (TORSO + 9), hipy + up[1] * (TORSO + 9))
    C = lambda c: tint if tint else c

    def limb(start, a1, l1, a2, l2, w, c1, c2):
        v1 = vec(a1, l1, face)
        j = (start[0] + v1[0], start[1] + v1[1])
        v2 = vec(a2, l2, face)
        e = (j[0] + v2[0], j[1] + v2[1])
        thick(d, start, j, w, C(c1), C(OL) if not tint else tint)
        thick(d, j, e, w, C(c2), C(OL) if not tint else tint)
        return e

    # pelerin
    back = -face
    flap = math.sin(f * 0.7) * 2 + math.sin(f * 1.9) * 1
    ang = math.radians(20 + wind * 55)
    cl = 24 + wind * 6
    tipx = T[0] + back * math.sin(ang) * cl
    tipy = T[1] + math.cos(ang) * cl
    cape = [(T[0] - back * 3, T[1] - 1), (T[0] + back * 4, T[1] - 3),
            (tipx + back * 5 + flap * 0.8, tipy - 3 + flap),
            (tipx - back * 3, tipy + 4 - flap * 0.6), (hipx, hipy - 3)]
    d.polygon([(a + 1, b + 1) for a, b in cape], fill=C(OL))
    d.polygon(cape, fill=C(CAPE_D))
    d.polygon(cape[:3] + [(T[0], T[1] + 6)], fill=C(CAPE))
    # arka bacak ve kol
    limb((hipx, hipy), p['th2'], THIGH, p['sh2'], SHIN, 6, AR_D, BOOT)
    limb(T, p['ua2'], UARM, p['fa2'], FARM, 5, AR_D, AR_D)
    # gövde
    thick(d, (hipx, hipy), T, 12, C(AR_M), C(OL) if not tint else tint)
    if not tint:
        thick(d, (hipx + up[0] * 7 + face * 2, hipy + up[1] * 7), (T[0] + face * 2, T[1] + 2), 4, AR_L, None)
        thick(d, (hipx - face * 3, hipy + up[1] * 3), (T[0] - face * 3, T[1]), 2, AR_D, None)
        thick(d, (hipx, hipy), (hipx + up[0] * 3, hipy + up[1] * 3), 12, BELT, None)
        d.point((hipx + up[0] * 1.5 + face * 2, hipy + up[1] * 1.5), fill=HILT)
    # ön bacak
    limb((hipx, hipy), p['th1'], THIGH, p['sh1'], SHIN, 6, AR_M, BOOT)
    # baş: miğfer + yüz (yüz, bakış yönünde)
    hxp, hyp = Hc
    disc(d, hxp, hyp, 9, C(OL))
    disc(d, hxp, hyp, 8, C(AR_M))
    if not tint:
        d.chord([hxp - 7, hyp - 8, hxp + 7, hyp + 2], 180, 360, fill=AR_L)
        d.arc([hxp - 8, hyp - 8, hxp + 8, hyp + 8], 280, 340, fill=BL_C)
        fx0, fx1 = sorted((hxp + face * 1, hxp + face * 7))
        d.rectangle([fx0, hyp - 3, fx1, hyp + 5], fill=SKIN)
        d.rectangle([fx0, hyp + 3, fx1, hyp + 5], fill=SKIN_D)
        d.rectangle([min(hxp + face * 4, hxp + face * 5), hyp - 1,
                     max(hxp + face * 4, hxp + face * 5), hyp], fill=OL)
        b0, b1 = sorted((hxp - face * 1, hxp + face * 8))
        d.rectangle([b0, hyp - 5, b1, hyp - 4], fill=AR_D)
        g0, g1 = sorted((hxp - face * 2, hxp + face * 1))
        d.rectangle([g0, hyp - 3, g1, hyp + 6], fill=AR_D)
        # sorguç
        d.line([(hxp, hyp - 9), (hxp - face * 6, hyp - 12), (hxp - face * 13, hyp - 9 + flap * 0.7)],
               fill=OL, width=4)
        d.line([(hxp, hyp - 9), (hxp - face * 6, hyp - 12), (hxp - face * 13, hyp - 9 + flap * 0.7)],
               fill=CAPE, width=2)
    # ön kol + kılıç
    hand = limb(T, p['ua1'], UARM, p['fa1'], FARM, 5, AR_M, AR_L)
    bv = vec(p['sw'], BLADE, face)
    tip = (hand[0] + bv[0], hand[1] + bv[1])
    if glow > 0 and not tint:
        for k in range(1, 9):
            t = k / 9
            bx, by = lerp(hand[0], tip[0], t), lerp(hand[1], tip[1], t)
            r = 3 + glow * 4
            for q in range(6):
                a = q * 1.047 + f * 0.3
                d.point((bx + math.cos(a) * r, by + math.sin(a) * r), fill=BL_E)
    gv = vec(p['sw'] + 90, 5, face)
    d.line([(hand[0] - gv[0], hand[1] - gv[1]), (hand[0] + gv[0], hand[1] + gv[1])],
           fill=C(HILT), width=2)
    d.line([hand, tip], fill=C(OL), width=5)
    d.line([hand, tip], fill=C(BL_E), width=3)
    d.line([(hand[0] + bv[0] * 0.15, hand[1] + bv[1] * 0.15), tip], fill=C(BL_C), width=1)
    return hand, tip


# ---------------------------------------------------------------- olaylar: parçacıklar, sarsıntı
def burst(t0, x, y, n, sp, life, cols, g=0.25, up=1.0, seed=0, size=(1, 3), spread=math.pi):
    out = []
    for k in range(n):
        a = -math.pi / 2 + (rnd(seed + k * 3) - 0.5) * 2 * spread
        v = sp * (0.35 + rnd(seed + k * 3 + 1) * 0.9)
        out.append(dict(t0=t0 + int(rnd(seed + k * 7) * 2), x=x, y=y,
                        vx=math.cos(a) * v, vy=math.sin(a) * v * up, g=g,
                        life=int(life * (0.6 + rnd(seed + k * 5) * 0.6)),
                        c=cols[k % len(cols)], s=size[0] + int(rnd(seed + k * 11) * (size[1] - size[0] + 1))))
    return out


PARTS = []
PARTS += burst(28, 322, GY, 14, 2.2, 18, [DUST, G_TOP], g=0.12, seed=10, spread=1.3)
PARTS += burst(64, 330, GY - 4, 46, 5.5, 34, [ST_M, ST_L, G_TOP, ST_D], g=0.35, seed=40, size=(2, 5))
PARTS += burst(64, 330, GY - 2, 26, 3.0, 26, [DUST], g=0.05, seed=90, size=(3, 6), spread=1.5)
for i, t in enumerate((144, 151, 158)):
    PARTS += burst(t, 466, 544 - i * 6, 16, 4.0, 12, [BL_C, BL_E, CR_L], g=0.15, seed=200 + i * 40,
                   spread=1.2)
    PARTS += burst(t, 466, 544 - i * 6, 6, 2.5, 22, [ST_L, ST_M], g=0.3, seed=300 + i * 40, size=(2, 4))
PARTS += burst(238, 500, GY - 306, 60, 6.0, 30, [BL_C, BL_E, CR_L, CR], g=0.2, seed=500, spread=1.6)
PARTS += burst(274, 360, GY, 16, 2.4, 20, [DUST, G_TOP], g=0.12, seed=700, spread=1.3)

SHAKES = [(28, 3, 8), (64, 9, 16), (144, 2, 4), (151, 2, 4), (158, 3, 5), (238, 12, 20),
          (256, 5, 40), (274, 3, 8), (6, 2, 10)]


def shake(f):
    ax = ay = 0.0
    for t0, amp, dur in SHAKES:
        if t0 <= f < t0 + dur:
            k = amp * (1 - (f - t0) / dur)
            ax += (rnd(f * 3 + t0) - 0.5) * 2 * k
            ay += (rnd(f * 5 + t0 + 1) - 0.5) * 2 * k
    return round(ax), round(ay)


def draw_parts(d, f, ox, oy):
    for p in PARTS:
        a = f - p['t0']
        if 0 <= a < p['life']:
            x = p['x'] + p['vx'] * a
            y = p['y'] + p['vy'] * a + 0.5 * p['g'] * a * a
            if y > GY - 1 and p['g'] > 0.1:
                y = GY - 1
            s = p['s'] if a < p['life'] * 0.6 else max(1, p['s'] - 1)
            rect(d, x + ox, y + oy, x + ox + s - 1, y + oy + s - 1, p['c'])


EMBERS = [dict(x=rnd(i + 4000) * 1000, y=300 + rnd(i + 4100) * 560, sp=0.4 + rnd(i + 4200) * 0.8,
               ph=rnd(i + 4300) * 6.28) for i in range(70)]


def draw_embers(d, f, ox, oy):
    for e in EMBERS:
        y = (e['y'] - f * e['sp']) % 600 + 260
        x = e['x'] + math.sin(f * 0.08 + e['ph']) * 6
        c = CR if (int(e['ph'] * 10) + f // 4) % 3 else CR_L
        d.point((x + ox, y + oy), fill=c)


# ---------------------------------------------------------------- devin yıkılışı: parçalar önceden simüle edilir
def make_chunks():
    regions = [(GX - 56, GY - 90, GX - 10, GY - 12), (GX + 10, GY - 90, GX + 56, GY - 12),
               (GX - 70, GY - 126, GX + 70, GY - 90), (GX - 95, GY - 250, GX + 95, GY - 126),
               (GX - 35, GY - 306, GX + 35, GY - 246), (GX - 130, GY - 262, GX - 70, GY - 210),
               (GX + 70, GY - 262, GX + 130, GY - 210), (305, GY - 46, 355, GY),
               (340, 640, 390, 760)]
    ch = []
    k = 0
    for x0, y0, x1, y1 in regions:
        cs = 16
        for yy in range(y0, y1, cs):
            for xx in range(x0, x1, cs):
                s = int(cs * (0.6 + rnd(k + 6000) * 0.5))
                ch.append(dict(x=xx + cs / 2, y=yy + cs / 2, s=s,
                               vx=(xx - GX) * 0.012 + (rnd(k + 6100) - 0.5) * 1.6,
                               vy=-rnd(k + 6200) * 2.0, delay=int((GY - yy) * 0.01 + rnd(k + 6300) * 6),
                               crack=rnd(k + 6400) > 0.75, seed=k))
                k += 1
    T0 = 256
    sim = {}
    hits = []
    for c in ch:
        x, y, vx, vy = c['x'], c['y'], c['vx'], c['vy']
        rest = False
        track = []
        for f in range(T0, N):
            if f >= T0 + c['delay'] and not rest:
                vy += 0.45
                x += vx
                y += vy
                if y >= GY - c['s'] / 2:
                    y = GY - c['s'] / 2
                    if abs(vy) > 2.5:
                        hits.append(f)
                        vy = -vy * 0.25
                        vx *= 0.5
                    else:
                        rest = True
            track.append((x, y))
        sim[c['seed']] = track
    return ch, sim, sorted(hits)


CHUNKS, CHUNK_SIM, CHUNK_HITS = make_chunks()


def draw_chunks(d, f, ox, oy):
    for c in CHUNKS:
        x, y = CHUNK_SIM[c['seed']][f - 256]
        s = c['s']
        x0, y0 = x - s / 2 + ox, y - s / 2 + oy
        rect(d, x0 - 1, y0 - 1, x0 + s, y0 + s, OL)
        rect(d, x0, y0, x0 + s - 1, y0 + s - 1, ST_M)
        rect(d, x0, y0, x0 + s - 1, y0 + 1, ST_L)
        rect(d, x0, y0 + s - 2, x0 + s - 1, y0 + s - 1, ST_D)
        if c['crack'] and f < 290:
            d.line([(x0 + 2, y0 + s / 2), (x0 + s - 3, y0 + s / 2 - 2)], fill=CR, width=1)


def draw_dust_cloud(im, f, ox, oy):
    if f < 256:
        return
    a = f - 256
    ov = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    alpha = 150 if a < 20 else (100 if a < 34 else 60)
    for k in range(16):
        cx = GX + (rnd(k + 7000) - 0.5) * 300
        cy = GY - 8 - rnd(k + 7100) * 30
        r = 10 + a * (0.6 + rnd(k + 7200) * 0.8)
        r = min(r, 46)
        d.ellipse([cx - r + ox, cy - r * 0.6 + oy, cx + r + ox, cy + r * 0.6 + oy],
                  fill=DUST + (alpha,))
    m = Image.fromarray((checker(W, H) * 255).astype(np.uint8), 'L')
    al = Image.fromarray(np.minimum(np.array(ov.split()[3]), np.array(m) // 255 * 255), 'L')
    if a < 20:
        al = ov.split()[3]
    ov.putalpha(al)
    im.alpha_composite(ov)


# ---------------------------------------------------------------- zaman çizelgesi
SLAM = ik(L_SH, (330, GY - 23), UA, FA, left=True)    # (dirsek, yumruk)
ARM_PATH = [(345, GY - 47), (SLAM[0][0] + 4, SLAM[0][1] - 20), (L_SH[0] + 4, L_SH[1] - 24)]


def path_pt(pts, t):
    segs = [math.dist(pts[i], pts[i + 1]) for i in range(len(pts) - 1)]
    L = sum(segs) * clamp(t)
    for i, s in enumerate(segs):
        if L <= s or i == len(segs) - 1:
            u = clamp(L / s) if s else 0
            return (lerp(pts[i][0], pts[i + 1][0], u), lerp(pts[i][1], pts[i + 1][1], u))
        L -= s


def run_pose(f, n=3):
    return ['r0', 'r1', 'r2', 'r3'][(f // n) % 4]


def golem_state(f):
    st = dict(flash=False, eye=0, crack=0, glow=0, head=0, jit=0,
              lfist=(385, GY - 40), rfist=(632, GY - 40))
    st['eye'] = 0 if f < 6 else (0.5 if f < 12 else 1)
    st['glow'] = 0 if f < 6 else 1
    if 45 <= f < 58:
        t = seg_t(f, 45, 58, e_io)
        st['lfist'] = (lerp(385, 330, t), lerp(GY - 40, 460, t))
    elif 58 <= f < 64:
        t = seg_t(f, 58, 64, e_in)
        st['lfist'] = (330, lerp(460, GY - 23, t))
    elif f >= 64:
        st['lfist'] = (330, GY - 23)
    if 45 <= f < 64:
        st['jit'] = 1 if (f // 2) % 2 else 0
    for t0 in (144, 151, 158):
        if f == t0 + 1:
            st['flash'] = True
        if t0 <= f < t0 + 5:
            st['head'] = 4 - (f - t0)
    if f >= 160:
        st['crack'] = 1
    if f >= 238:
        st['crack'] = 2
        st['jit'] = (1 if f % 2 else -1) if f < 256 else 0
        st['eye'] = 1 if (f // 2) % 2 else 0.5
    if f == 239:
        st['flash'] = True
    return st


def hero_state(f):
    """(x, y, poz, yön, yerde mi, rüzgar, parlaklık)"""
    if f < 18:
        return None
    if f < 28:
        t = seg_t(f, 18, 28, lambda x: x * x)
        return (322, lerp(GY - 520, GY, t), 'fall', 1, True, 0.9, 0)
    if f < 36:
        return (322, GY, 'land', 1, True, 0.2, 0)
    if f < 56:
        return (322, GY, 'stand', 1, True, 0.15, 0)
    if f < 62:
        t = seg_t(f, 56, 62, e_out)
        return (lerp(322, 252, t), GY, 'dash', -1, True, 1.0, 0)
    if f < 80:
        return (252, GY, 'land' if f < 70 else 'stand', 1, True, 0.3, 0)
    if f < 92:
        t = seg_t(f, 80, 92)
        return (lerp(252, 312, t), GY, run_pose(f), 1, True, 0.8, 0)
    if f < 98:
        t = seg_t(f, 92, 98)
        return (lerp(312, 345, t), lerp(GY, GY - 47, t) - math.sin(t * math.pi) * 22, 'jump', 1, True,
                0.8, 0)
    if f < 132:
        t = seg_t(f, 98, 132, lambda x: x)
        x, y = path_pt(ARM_PATH, t)
        return (x, y, run_pose(f, 2), 1, True, 1.0, 0)
    if f < 142:
        t = seg_t(f, 132, 142, e_out)
        x0, y0 = ARM_PATH[-1]
        return (lerp(x0, 440, t), lerp(y0, 548, t) - math.sin(t * math.pi) * 30, 'jump', 1, True,
                0.9, 0)
    if f < 162:
        k = (f - 142) % 7
        pose = 'up' if k < 2 else ('down' if (f - 142) // 7 != 1 else 'side')
        return (444, 548 - (f - 142) * 0.3, pose, 1, True, 0.7, 0)
    if f < 166:
        t = seg_t(f, 162, 166, e_out)
        return (lerp(444, 412, t), lerp(542, 556, t), 'kick', 1, True, 0.9, 0)
    if 210 <= f < 224:
        t = seg_t(f, 210, 224, e_out)
        return (lerp(412, 470, t), lerp(556, 300, t), 'jump', 1, True, 1.0, 0.7)
    if 224 <= f < 230:
        return (470, 300 - (f - 224) * 0.5, 'up', 1, True, 0.5, 1.0)
    if 230 <= f < 238:
        t = seg_t(f, 230, 238, e_in)
        return (lerp(470, 498, t), lerp(270, GY - 306 - 6, t), 'dive', 1, False, 1.0, 1.0)
    if 238 <= f < 262:
        return (500, GY - 306, 'plant', 1, True, 0.4, 0.4 if f < 250 else 0)
    if 262 <= f < 274:
        t = seg_t(f, 262, 274, lambda x: x * x)
        return (lerp(500, 360, t), lerp(GY - 306, GY, t) - math.sin(t * math.pi) * 40, 'fall', -1,
                True, 0.9, 0)
    if 274 <= f < 284:
        return (360, GY, 'land', -1, True, 0.3, 0)
    if f >= 284:
        return (360, GY, 'stand', -1, True, 0.15, 0)
    return None


CAMS = [  # (kare, kamera x, kamera y)
    (0, 290, 380), (44, 290, 380), (45, 230, 380), (100, 236, 380), (106, 220, 390),
    (132, 290, 300), (142, 330, 300), (164, 336, 296),
    (210, 330, 300), (224, 330, 130), (230, 330, 130), (238, 330, 290), (255, 330, 300),
    (256, 250, 380), (300, 250, 380),
]


def camera(f):
    for (f0, x0, y0), (f1, x1, y1) in zip(CAMS, CAMS[1:]):
        if f0 <= f <= f1:
            if f1 - f0 <= 1:
                return x1, y1
            t = seg_t(f, f0, f1, e_io)
            return lerp(x0, x1, t), lerp(y0, y1, t)
    return CAMS[-1][1], CAMS[-1][2]


# ---------------------------------------------------------------- yakın plan (portre) sahnesi
def closeup(f):
    im = Image.new('RGBA', (W, H))
    im.paste(SKY_IM.crop((0, 40, W, 40 + H)), (0, 0))
    d = ImageDraw.Draw(im)
    # büyük ay
    disc(d, 182, 138, 74, MOON_D)
    disc(d, 182, 138, 72, MOON)
    for cx, cy, r in ((160, 110, 12), (205, 160, 9), (190, 95, 6), (150, 168, 7), (225, 120, 5)):
        disc(d, cx, cy, r, MOON_D)
    im.alpha_composite(MOUNT_IM.crop((100, 380, 100 + W, 380 + H)))
    d = ImageDraw.Draw(im)
    t = seg_t(f, 168, 205)
    flap = math.sin(f * 0.5) * 3 + math.sin(f * 1.3) * 2
    # pelerin yakası (arka)
    d.polygon([(0, 330), (60, 300), (95, 330), (70, 480), (0, 480)], fill=CAPE_D)
    d.polygon([(0, 340), (50, 312), (70, 330), (40, 480), (0, 480)], fill=CAPE)
    # omuzluk
    d.ellipse([40, 318, 196, 420], fill=OL)
    d.ellipse([42, 320, 194, 418], fill=AR_M)
    d.ellipse([60, 324, 188, 380], fill=AR_L)
    d.ellipse([60, 344, 186, 400], fill=AR_M)
    d.rectangle([42, 400, 196, 480], fill=AR_D)
    # boyun
    d.rectangle([102, 290, 150, 330], fill=OL)
    d.rectangle([104, 290, 148, 328], fill=AR_D)
    # sorguç (miğfer tüyü) rüzgarda
    pl = [(120, 168), (90, 160 + flap), (50, 170 + flap * 1.5), (20, 190 + flap * 2),
          (40, 196 + flap), (80, 184 + flap * 0.5), (110, 182)]
    d.polygon([(x, y + 2) for x, y in pl], fill=OL)
    d.polygon(pl, fill=CAPE)
    d.line(pl[:4], fill=CAPE_D, width=2)
    # miğfer
    d.ellipse([62, 168, 182, 300], fill=OL)
    d.ellipse([64, 170, 180, 298], fill=AR_M)
    d.ellipse([70, 174, 170, 240], fill=AR_L)
    d.ellipse([74, 190, 176, 296], fill=AR_M)
    d.chord([64, 170, 180, 298], 120, 230, fill=AR_D)
    d.arc([64, 170, 180, 298], 270, 360, fill=BL_C, width=2)      # ay kenar ışığı
    d.arc([64, 170, 180, 298], 300, 360, fill=MOON, width=1)
    # yüz açıklığı
    d.polygon([(132, 224), (184, 222), (194, 250), (186, 270), (176, 290), (138, 292)], fill=OL)
    d.polygon([(136, 228), (182, 226), (190, 250), (183, 268), (173, 286), (140, 288)], fill=SKIN)
    d.polygon([(136, 228), (150, 228), (150, 288), (140, 288)], fill=SKIN_D)
    # göz, kaş, burun, ağız
    d.rectangle([156, 238, 180, 240], fill=OL)                     # kaş
    d.rectangle([162, 246, 172, 251], fill=OL)
    glint = f >= 198
    d.rectangle([166, 247, 170, 250], fill=BL_C if glint else hx('5a7a8a'))
    if glint:
        d.point((171, 247), fill=FLASH)
        k = min(6, (f - 198))
        d.line([(169 - k, 248), (169 + k, 248)], fill=BL_C)
        d.line([(169, 248 - k), (169, 248 + k)], fill=BL_C)
    d.polygon([(186, 252), (194, 262), (186, 266)], fill=SKIN_D)
    d.line([(168, 276), (182, 274)], fill=OL, width=2)
    # siperlik ve yanak koruması
    d.rectangle([128, 218, 186, 224], fill=OL)
    d.rectangle([128, 218, 184, 222], fill=AR_D)
    d.polygon([(112, 232), (140, 226), (144, 296), (112, 300)], fill=OL)
    d.polygon([(114, 234), (138, 229), (141, 293), (114, 297)], fill=AR_D)
    for yy in range(240, 290, 12):
        d.point((126, yy), fill=AR_L)
    # kılıç: ay ışığı damlaları kılıca akar
    bx = 214
    halo = int(2 + t * 7)
    if t > 0:
        for yy in range(80, 372, 2):
            for q in range(-halo, halo + 1, 2):
                if (yy // 2 + q) % 2 == 0:
                    d.point((bx + 3 + q, yy), fill=BL_E)
    d.rectangle([bx - 2, 70, bx + 9, 372], fill=OL)
    d.rectangle([bx, 74, bx + 7, 372], fill=BL_E)
    d.rectangle([bx + 2, 80, bx + 5, 372], fill=BL_C)
    d.polygon([(bx - 2, 72), (bx + 3, 56), (bx + 9, 72)], fill=OL)
    d.polygon([(bx, 72), (bx + 3, 60), (bx + 7, 72)], fill=BL_C)
    d.rectangle([bx - 20, 370, bx + 27, 380], fill=OL)
    d.rectangle([bx - 18, 372, bx + 25, 378], fill=HILT)
    # eldiven
    d.rectangle([bx - 12, 380, bx + 20, 420], fill=OL)
    d.rectangle([bx - 10, 382, bx + 18, 418], fill=AR_M)
    d.rectangle([bx - 10, 382, bx + 18, 388], fill=AR_L)
    for k in range(4):
        d.line([(bx - 10, 392 + k * 7), (bx + 18, 392 + k * 7)], fill=AR_D)
    # aydan kılıca akan ışık
    for k in range(40):
        ph = rnd(k + 8000)
        u = ((f - 166) * 0.025 + ph) % 1.0
        if f < 168:
            continue
        sx = 182 + math.cos(ph * 6.28) * 60
        sy = 138 + math.sin(ph * 6.28) * 60
        tx, ty = bx + 3, 90 + rnd(k + 8100) * 260
        x = lerp(sx, tx, u * u)
        y = lerp(sy, ty, u * u)
        d.point((x, y), fill=BL_C if k % 3 else BL_E)
        if u > 0.5:
            d.point((x, y - 1), fill=BL_E)
    # yatay rüzgar çizgileri (köz)
    for k in range(10):
        y = 100 + rnd(k + 8200) * 360
        x = (rnd(k + 8300) * 400 - (f - 165) * (3 + rnd(k + 8400) * 3)) % 300 - 15
        d.line([(x, y), (x + 4, y)], fill=CR)
    return im


# ---------------------------------------------------------------- efekt: kılıç izleri
def smear(d, f, ox, oy):
    for t0 in (144, 151, 158):
        if t0 + 2 <= f < t0 + 5:
            a = f - t0 - 2
            cx, cy = 444 + ox, 530 + oy
            r1, r2 = 26, 20 - a * 3
            a0, a1 = -100, 60
            pts = [(cx + math.cos(math.radians(t)) * r1, cy + math.sin(math.radians(t)) * r1)
                   for t in range(a0, a1 + 1, 10)]
            pts += [(cx + math.cos(math.radians(t)) * r2 + 4, cy + math.sin(math.radians(t)) * r2)
                    for t in range(a1, a0 - 1, -10)]
            d.polygon(pts, fill=BL_E if a else BL_C)
    # dalış izi
    if 230 <= f < 244:
        hs = hero_state(min(f, 237))
        x1, y1 = hs[0] + ox, hs[1] + oy
        x0, y0 = 470 + ox, 280 + oy
        w = 6 if f < 238 else max(1, 6 - (f - 238))
        d.line([(x0, y0), (x1, y1)], fill=BL_E, width=w + 2)
        d.line([(x0, y0), (x1, y1)], fill=BL_C, width=max(1, w - 2))
    # şok dalgası halkası
    if 238 <= f < 256:
        a = f - 238
        r = 8 + a * 9
        cx, cy = 500 + ox, GY - 306 + oy
        d.ellipse([cx - r, cy - r * 0.45, cx + r, cy + r * 0.45], outline=BL_C, width=max(1, 3 - a // 6))
    # yumruk darbesi halkası
    if 64 <= f < 76:
        a = f - 64
        r = 10 + a * 8
        cx, cy = 330 + ox, GY + oy
        d.ellipse([cx - r, cy - r * 0.25, cx + r, cy + r * 0.25], outline=G_TOP, width=2)


def ground_crack(d, f, ox, oy):
    if f >= 64:
        pts = [(330, GY), (312, GY + 6), (300, GY + 4), (286, GY + 12)]
        pts2 = [(330, GY), (348, GY + 8), (362, GY + 6), (380, GY + 16)]
        for P in (pts, pts2):
            d.line([(x + ox, y + oy) for x, y in P], fill=G3, width=2)


# ---------------------------------------------------------------- kare
def render(f):
    if 166 <= f < 210:
        im = closeup(f)
        return im.convert('RGB').resize((W * S, H * S), Image.NEAREST)
    cx, cy = camera(f)
    sx, sy = shake(f)
    cx, cy = round(cx) + sx, round(cy) + sy
    ox, oy = -cx, -cy
    im = Image.new('RGBA', (W, H))
    sky_off = int(clamp((cy - 100) * 0.3, 0, 140))
    im.paste(SKY_IM.crop((0, sky_off, W, sky_off + H)), (0, 0))
    d = ImageDraw.Draw(im)
    mx, my = 245 - cx * 0.15, 150 - cy * 0.15 + 30
    disc(d, mx, my, 27, MOON_D)
    disc(d, mx, my, 26, MOON)
    disc(d, mx - 7, my - 6, 5, MOON_D)
    disc(d, mx + 9, my + 7, 4, MOON_D)
    im.alpha_composite(MOUNT_IM, (round(-cx * 0.3), round(-cy * 0.3)))
    im.alpha_composite(RUIN_IM, (round(-cx * 0.6), round(-cy * 0.6)))
    im.alpha_composite(GROUND_IM, (ox, oy))
    d = ImageDraw.Draw(im)
    ground_crack(d, f, ox, oy)
    draw_embers(d, f, ox, oy)
    if f < 256:
        draw_golem(d, ox, oy, golem_state(f))
    else:
        draw_chunks(d, f, ox, oy)
    # kahraman ve hayalet izler
    hs = hero_state(f)
    if hs:
        if 56 <= f < 64 or 230 <= f < 238:
            for back in (4, 2):
                g = hero_state(f - back)
                if g:
                    ghost = Image.new('RGBA', (W, H), (0, 0, 0, 0))
                    gd = ImageDraw.Draw(ghost)
                    draw_hero(gd, g[0], g[1], g[2], g[3], f, ox, oy, g[4], g[5], 0, tint=BL_E)
                    m = checker(W, H) if back == 2 else (checker(W, H) & (np.mgrid[0:H, 0:W][0] % 2 == 0))
                    al = np.array(ghost.split()[3]) * m
                    ghost.putalpha(Image.fromarray(al.astype(np.uint8), 'L'))
                    im.alpha_composite(ghost)
            d = ImageDraw.Draw(im)
        draw_hero(d, hs[0], hs[1], hs[2], hs[3], f, ox, oy, hs[4], hs[5], hs[6])
    # hız çizgileri (atılma)
    if 56 <= f < 64:
        for k in range(7):
            y = GY - 6 - k * 5 + oy
            x = 280 + ox + rnd(f * 9 + k) * 50
            d.line([(x, y), (x + 18 + rnd(k + f) * 14, y)], fill=BL_E)
    smear(d, f, ox, oy)
    draw_parts(d, f, ox, oy)
    draw_dust_cloud(im, f, ox, oy)
    if f == 238:
        im = Image.new('RGBA', (W, H), FLASH + (255,))
    return im.convert('RGB').resize((W * S, H * S), Image.NEAREST)


# ---------------------------------------------------------------- ses
SR = 44100


def env_sig(sig, decay):
    t = np.arange(sig.size) / SR
    a = min(sig.size, 80)
    e = np.exp(-t * decay)
    e[:a] *= np.linspace(0, 1, a)
    return sig * e


def noise(dur, seed=1):
    return np.random.default_rng(seed).uniform(-1, 1, int(SR * dur))


def lowpass(x, k):
    return np.convolve(x, np.ones(k) / k, mode='same')


def sine(freq, dur, sweep=None):
    t = np.arange(int(SR * dur)) / SR
    if sweep:
        fr = np.linspace(freq, sweep, t.size)
        ph = 2 * np.pi * np.cumsum(fr) / SR
        return np.sin(ph)
    return np.sin(2 * np.pi * freq * t)


def square(freq, dur):
    return np.sign(sine(freq, dur))


def audio(path):
    out = np.zeros(int(SR * N / FPS) + SR * 2)

    def put(frame, sig, vol=1.0):
        i = int(frame / FPS * SR)
        n = min(sig.size, out.size - i)
        out[i:i + n] += sig[:n] * vol

    def boom(fr, vol, low=45, dur=0.9, seed=1):
        put(fr, env_sig(sine(low * 1.6, dur, low), 5), vol)
        put(fr, env_sig(lowpass(noise(dur, seed), 40), 6), vol * 0.9)

    # devin gözleri yanar: alçak uğultu
    put(6, env_sig(sine(55, 1.0, 48), 2.5), 0.35)
    put(6, env_sig(lowpass(noise(0.9, 3), 80), 3), 0.3)
    boom(28, 0.45, 70, 0.4, 4)                                   # iniş
    put(45, env_sig(lowpass(noise(0.6, 5), 25), 2), 0.3)         # taş kol kalkar
    put(56, env_sig(noise(0.14, 6) * np.linspace(0.2, 1, int(SR * 0.14)), 18), 0.22)   # atılma
    boom(64, 1.0, 42, 1.1, 7)                                    # yumruk yere
    for k in range(14):
        put(66 + k * 1.5, env_sig(noise(0.03, 20 + k), 90), 0.12)  # moloz
    for fr in list(range(80, 92, 4)) + list(range(98, 132, 3)):   # ayak sesleri
        put(fr, env_sig(lowpass(noise(0.04, fr), 6), 70), 0.18)
    put(92, env_sig(noise(0.08, 9), 30), 0.1)
    for t0 in (144, 151, 158):                                    # kılıç darbeleri
        put(t0, env_sig(square(1760, 0.25) * 0.5 + sine(2637, 0.25), 14), 0.16)
        put(t0, env_sig(lowpass(noise(0.15, t0), 4), 25), 0.3)
    put(162, env_sig(noise(0.08, 10), 30), 0.12)
    # yakın plan: sessizliğe yakın, yükselen şarj tonu
    put(170, env_sig(sine(220, 1.3, 880) * np.linspace(0, 1, int(SR * 1.3)), 0.3), 0.1)
    put(198, env_sig(sine(1760, 0.4) + sine(2637, 0.4) * 0.5, 8), 0.1)  # göz parıltısı
    put(210, env_sig(noise(0.25, 11) * np.linspace(0.1, 1, int(SR * 0.25)), 8), 0.2)  # sıçrayış
    put(230, env_sig(noise(0.27, 12) * np.linspace(0.1, 1, int(SR * 0.27)), 2), 0.25)  # dalış
    boom(238, 1.0, 38, 1.6, 13)                                  # büyük darbe
    put(238, env_sig(square(880, 0.5) * 0.3 + sine(1320, 0.5), 6), 0.12)
    for k in range(10):
        put(242 + k * 1.3, env_sig(noise(0.04, 40 + k), 70), 0.15)   # çatırtı
    put(256, env_sig(lowpass(noise(1.2, 14), 60), 1.6), 0.5)    # yıkılış gürlemesi
    for i, fr in enumerate(CHUNK_HITS[::3]):                      # parçalar yere
        put(fr, env_sig(lowpass(noise(0.05, 100 + i), 10), 60), 0.1)
    boom(274, 0.35, 80, 0.3, 15)                                 # kahraman iner
    out = out[:int(SR * N / FPS)]
    out /= max(1e-6, np.abs(out).max()) / 0.9
    with wave.open(path, 'wb') as wv:
        wv.setnchannels(1)
        wv.setsampwidth(2)
        wv.setframerate(SR)
        wv.writeframes((out * 32767).astype('<i2').tobytes())


def main():
    args = sys.argv[1:]
    if '--png' in args:
        for fs in args[args.index('--png') + 1:]:
            render(int(fs)).save(f"kare_{int(fs):03d}.png")
        return
    outp = args[0] if args else 'ay_kilici.mp4'
    wav = outp.replace('.mp4', '.wav')
    audio(wav)
    cmd = ['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24',
           '-s', f'{W * S}x{H * S}', '-r', str(FPS), '-i', '-', '-i', wav,
           '-c:v', 'libx264', '-preset', 'slow', '-crf', '14', '-tune', 'animation',
           '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '192k',
           '-af', 'loudnorm=I=-14:TP=-1.0:LRA=11', '-ar', '48000',
           '-movflags', '+faststart', '-shortest', outp]
    p = subprocess.Popen(cmd, stdin=subprocess.PIPE)
    for f in range(N):
        p.stdin.write(render(f).tobytes())
    p.stdin.close()
    p.wait()
    print('yazildi:', outp)


if __name__ == '__main__':
    main()
