#!/usr/bin/env python3
"""Pixel art Reels: "16 Kutu" - zamani iyi kullanmak uzerine 30 sn.

Her kare yalnizca kare numarasindan hesaplanir (kare saati).
Dusuk cozunurlukte (135x240) cizilir, 8x en-yakin-komsu ile 1080x1920'ye buyutulur.
Kullanim: python3 render.py [cikti.mp4] [--png KARE ...]
"""
import subprocess
import sys
import wave

import numpy as np
from PIL import Image, ImageDraw

W, H, S = 135, 240, 8
FPS, N = 30, 900
AY = 48                      # sanat alaninin ekrandaki ust kenari
AW, AH = 135, 192

# ---------------------------------------------------------------- palet
P = {
    'k': (30, 32, 51),     # murekkep (zemin, siyah yerine)
    'h': (43, 29, 26),     # sac
    's': (233, 180, 143),  # ten
    'S': (201, 141, 107),  # ten golge
    'g': (92, 127, 79),    # gomlek
    'G': (63, 90, 55),     # gomlek golge
    'p': (239, 230, 210),  # kagit (beyaz yerine)
    'P': (203, 191, 166),  # kagit golge
    'y': (240, 180, 60),   # altin kutu
    'Y': (184, 130, 42),   # altin koyu
    'r': (214, 75, 60),    # bildirim kirmizisi
    'w': (107, 74, 58),    # ahsap
    'W': (74, 50, 40),     # ahsap koyu
    'b': (59, 68, 102),    # duvar
    'B': (86, 98, 138),    # duvar acik
    'm': (109, 111, 120),  # gri (harcanmis kutu)
    'M': (68, 70, 79),     # gri koyu
    'n': (47, 58, 92),     # pantolon
    'l': (140, 63, 90),    # battaniye
    'L': (106, 47, 69),    # battaniye koyu
}
SKY_DAWN = [(246, 220, 169), (243, 197, 138), (226, 150, 110), (150, 110, 140)]
SKY_DAY = [(170, 205, 228), (143, 184, 216), (120, 160, 200)]
SKY_PM = [(240, 214, 160), (233, 195, 138), (200, 150, 120)]
SKY_SET = [(240, 180, 60), (224, 122, 74), (184, 80, 90), (106, 58, 94), (42, 35, 70)]


def C(c):
    return P[c] if isinstance(c, str) else c


# ---------------------------------------------------------------- yardimcilar
def clamp(x, a=0.0, b=1.0):
    return max(a, min(b, x))


def lerp_f(f, f0, f1, a, b, ease=lambda x: x):
    return a + (b - a) * ease(clamp((f - f0) / (f1 - f0)))


def ease_out(x):
    return 1 - (1 - x) ** 3


def ease_in_out(x):
    return 3 * x * x - 2 * x * x * x


def held(f, n=3):
    """Piksel animasyonu: hareketi n karede bir guncelle (10 fps his)."""
    return (f // n) * n


class Canvas:
    def __init__(self, w, h, bg='k'):
        self.im = Image.new('RGB', (w, h), C(bg))
        self.d = ImageDraw.Draw(self.im)

    def rect(self, x, y, w, h, c):
        if w <= 0 or h <= 0:
            return
        self.d.rectangle([x, y, x + w - 1, y + h - 1], fill=C(c))

    def frame(self, x, y, w, h, c):
        self.d.rectangle([x, y, x + w - 1, y + h - 1], outline=C(c))

    def px(self, x, y, c):
        self.d.point((x, y), fill=C(c))

    def ellipse(self, x, y, w, h, c):
        self.d.ellipse([x, y, x + w - 1, y + h - 1], fill=C(c))

    def poly(self, pts, c):
        self.d.polygon(pts, fill=C(c))

    def dither(self, x, y, w, h, c, phase=0):
        col = C(c)
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                if (xx + yy + phase) % 2 == 0:
                    self.d.point((xx, yy), fill=col)

    def sprite(self, rows, x, y, flip=False):
        for j, row in enumerate(rows):
            if flip:
                row = row[::-1]
            for i, ch in enumerate(row):
                if ch != '.':
                    self.d.point((x + i, y + j), fill=C(ch))

    def bands(self, x, y, w, h, cols):
        n = len(cols)
        for i, col in enumerate(cols):
            y0 = y + h * i // n
            y1 = y + h * (i + 1) // n
            self.rect(x, y0, w, y1 - y0, col)


# ---------------------------------------------------------------- 5x7 piksel font (Turkce dahil)
G = {
 'A': [".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
 'B': ["####.", "#...#", "#...#", "####.", "#...#", "#...#", "####."],
 'C': [".###.", "#...#", "#....", "#....", "#....", "#...#", ".###."],
 'D': ["####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####."],
 'E': ["#####", "#....", "#....", "####.", "#....", "#....", "#####"],
 'F': ["#####", "#....", "#....", "####.", "#....", "#....", "#...."],
 'G': [".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".####"],
 'H': ["#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
 'I': [".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###."],
 'J': ["..###", "...#.", "...#.", "...#.", "#..#.", "#..#.", ".##.."],
 'K': ["#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#"],
 'L': ["#....", "#....", "#....", "#....", "#....", "#....", "#####"],
 'M': ["#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#"],
 'N': ["#...#", "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#"],
 'O': [".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."],
 'P': ["####.", "#...#", "#...#", "####.", "#....", "#....", "#...."],
 'R': ["####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#"],
 'S': [".####", "#....", "#....", ".###.", "....#", "....#", "####."],
 'T': ["#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.."],
 'U': ["#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."],
 'V': ["#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.."],
 'W': ["#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#"],
 'Y': ["#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.."],
 'Z': ["#####", "....#", "...#.", "..#..", ".#...", "#....", "#####"],
 '0': [".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###."],
 '1': ["..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###."],
 '2': [".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####"],
 '3': ["####.", "....#", "....#", ".###.", "....#", "....#", "####."],
 '4': ["...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#."],
 '5': ["#####", "#....", "####.", "....#", "....#", "#...#", ".###."],
 '6': [".###.", "#....", "#....", "####.", "#...#", "#...#", ".###."],
 '7': ["#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..."],
 '8': [".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###."],
 '9': [".###.", "#...#", "#...#", ".####", "....#", "....#", ".###."],
 '?': [".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.."],
 '.': [".", ".", ".", ".", ".", ".", "#"],
 ',': [".", ".", ".", ".", ".", "#", "#"],
 ':': [".", ".", "#", ".", ".", "#", "."],
 '!': ["#", "#", "#", "#", "#", ".", "#"],
 ' ': ["...", "...", "...", "...", "...", "...", "..."],
}
# Turkce: (govde, ust aksan, alt aksan)
ACC = {
 'Ç': ('C', None, ["..#..", ".#..."]),
 'Ş': ('S', None, ["..#..", ".#..."]),
 'Ğ': ('G', ".###.", None),
 'İ': ('I', "..#..", None),
 'Ö': ('O', ".#.#.", None),
 'Ü': ('U', ".#.#.", None),
}


def glyph(ch):
    """11 satirlik izgara: 0-1 ust aksan, 2-8 govde, 9-10 alt aksan."""
    if ch in ACC:
        base, top, bot = ACC[ch]
        body = G[base]
    else:
        body, top, bot = G[ch], None, None
    w = len(body[0])
    rows = ["." * w] * 11
    if top:
        rows[0] = top
    rows[2:9] = body
    if bot:
        rows[9:11] = bot
    return rows


def text(cv, s, x, y, c='p', scale=1):
    cx = x
    for ch in s:
        g = glyph(ch)
        for j, row in enumerate(g):
            for i, b in enumerate(row):
                if b == '#':
                    cv.rect(cx + i * scale, y + j * scale, scale, scale, c)
        cx += (len(g[0]) + 1) * scale
    return cx


def text_w(s, scale=1):
    return sum((len(glyph(ch)[0]) + 1) * scale for ch in s) - scale


# ---------------------------------------------------------------- spritelar
CLOCK = [
    ".yy...yy.",
    "yyy...yyy",
    "..rrrrr..",
    ".rpppppr.",
    "rppppkppr",
    "rppppkppr",
    "rppppkkpr",
    ".rpppppr.",
    "..rrrrr..",
    ".k.....k.",
]
HEAD_LYING = [
    "..hhh...",
    ".hhhhss.",
    "hhhsssss",
    "hhhsssss",
    ".hhhsss.",
]
SIT = [
    "..hhhhh.....",
    ".hhhhhhh....",
    ".hhhhssss...",
    ".hhhsssks...",
    ".hhhssssss..",
    "..hhsssss...",
    "...sssss....",
    "....ss......",
    "..ggggg.....",
    ".ggggggg....",
    ".gggggggg...",
    ".ggggGgg....",
    ".gggGGgg....",
    ".ggggggg....",
    ".ggggggg....",
    ".nnnnnnnnnn.",
    ".nnnnnnnnnn.",
    "........nn..",
    "........nn..",
    "........nn..",
    "........nn..",
    "........kkk.",
]


# ---------------------------------------------------------------- zaman cizelgesi
SC = [  # (baslangic, bitis, ad)
    (0, 120, 'yatak'), (120, 240, 'telefon'), (240, 390, 'masa'),
    (390, 510, 'omuz'), (510, 660, 'calisma'), (660, 780, 'aksam'),
    (780, 900, 'kutular'),
]
WASTE_AT = [145, 170, 195]                      # kutu 0-2 griye doner
GOLD_AT = [530 + i * 16 for i in range(8)] + [695, 728]   # kutu 3-12 altina doner
FILL = 6                                         # altin dolum suresi (kare)

TEXTS = [  # (bas, bit, satirlar[(metin, olcek, gorunme karesi)])
    (66, 120, [("HER SABAH", 2, 66), ("16 KUTU VERİLİR.", 1, 82)]),
    (128, 240, [("BİR KAYDIRMA...", 1, 128), ("ÜÇ SAAT GİTTİ.", 1, 200)]),
    (262, 390, [("DUR.", 2, 262), ("TELEFONU KALDIR.", 1, 300)]),
    (445, 510, [("TEK İŞ.", 2, 445), ("GERİSİ BEKLESİN.", 1, 462)]),
    (540, 660, [("BİR KUTU,", 2, 540), ("BİR İŞ. SONRAKİ.", 1, 566)]),
    (692, 780, [("AKŞAM.", 2, 692), ("10 ALTIN, 3 GRİ.", 1, 740)]),
    (850, 900, [("KUTULARIN", 2, 850), ("NE RENK?", 2, 862)]),
]


def hud_state(f):
    st = [0] * 16          # 0 bos, 1 gri, 2 altin; altin icin dolum orani
    fill = [0.0] * 16
    hour = 8
    for i, t in enumerate(WASTE_AT):
        if f >= t:
            st[i] = 1
            hour = 9 + i
    for k, t in enumerate(GOLD_AT):
        if f >= t:
            st[3 + k] = 2
            fill[3 + k] = clamp((held(f, 2) - t) / FILL)
            hour = 12 + k
    return st, fill, hour


def draw_hud(cv, f):
    if f < 30:
        return
    st, fill, hour = hud_state(f)
    text(cv, f"{hour:02d}:00", 6, 27, 'p')
    text(cv, "GÜN", 102, 27, 'B')
    shown = min(16, (f - 30) // 2 + 1)
    for i in range(shown):
        x, y = 6 + i * 7, 39
        if st[i] == 1:
            cv.rect(x, y, 6, 6, 'm')
        elif st[i] == 2:
            cv.frame(x, y, 6, 6, 'Y')
            h = max(1, round(6 * fill[i]))
            cv.rect(x, y + 6 - h, 6, h, 'y')
        else:
            cv.frame(x, y, 6, 6, 'B')


def draw_dialog(cv, f):
    for f0, f1, lines in TEXTS:
        if f0 <= f < f1:
            hts = [11 * sc + 1 for s, sc, fa in lines]
            h = sum(hts) + 6
            y0 = 190 - h
            cv.rect(4, y0, 127, h, 'k')
            cv.frame(4, y0, 127, h, 'P')
            y = y0 + 3
            for s, sc, fa in lines:
                if f >= fa:
                    text(cv, s, 9, y, 'p', sc)
                y += 11 * sc + 1
            return


# ---------------------------------------------------------------- sahneler (135x192 sanat alani)
def s_yatak(f):
    UP = 24
    cv = Canvas(AW, AH + UP, 'b')
    cv.rect(0, 124, AW, AH + UP - 124, 'w')
    for y in range(130, AH + UP, 9):
        cv.rect(0, y, AW, 1, 'W')
    # pencere ve dogan gunes
    wx, wy, ww, wh = 92, 12 + UP, 34, 56
    cv.rect(wx - 2, wy - 2, ww + 4, wh + 4, 'W')
    cv.bands(wx, wy, ww, wh, SKY_DAWN[::-1][1:] + [SKY_DAWN[0]])
    sun_y = int(lerp_f(held(f), 0, 120, 62, 44)) + UP
    cv.ellipse(wx + 8, sun_y, 14, 14, 'y')
    cv.rect(wx, wy + wh, ww, 4, 'W')       # pencere alt kenari gunesi keser
    cv.rect(wx + ww // 2 - 1, wy, 2, wh, 'W')
    cv.rect(wx, wy + wh // 2 - 1, ww, 2, 'W')
    # isik huzmesi (dither)
    for yy in range(wy + wh + 4, 124):
        k = yy - (wy + wh + 4)
        x0 = wx - k
        for xx in range(max(0, x0), x0 + ww):
            if (xx + yy) % 2 == 0:
                cv.px(xx, yy, 'B')
    # komodin + calar saat
    cv.rect(4, 100, 18, 24, 'w')
    cv.rect(4, 100, 18, 2, 'W')
    cv.rect(6, 110, 14, 1, 'W')
    cv.rect(12, 105, 2, 1, 'y')
    ringing = 10 <= f < 72 and (f - 10) % 10 < 6
    dx = (1 if (f // 2) % 2 else -1) if ringing else 0
    cv.sprite(CLOCK, 8 + dx, 90)
    if ringing:
        for (x, y) in [(5, 90), (4, 92), (19, 90), (20, 92)]:
            cv.px(x + dx, y, 'p')
    # yatak
    cv.rect(24, 78, 4, 46, 'W')
    cv.rect(104, 94, 4, 30, 'W')
    cv.rect(28, 104, 76, 7, 'p')
    cv.rect(28, 111, 76, 4, 'W')
    cv.rect(30, 115, 3, 9, 'W')
    cv.rect(99, 115, 3, 9, 'W')
    cv.rect(28, 93, 17, 6, 'p')
    cv.rect(28, 98, 17, 1, 'P')
    awake = f >= 80
    cv.sprite(HEAD_LYING, 31, 88)
    cv.px(36, 90, 'k')
    if awake:
        cv.px(37, 90, 'p')
    # battaniye
    cv.rect(40, 96, 64, 10, 'l')
    cv.rect(46, 93, 40, 3, 'l')
    cv.rect(40, 104, 64, 2, 'L')
    cv.rect(58, 96, 1, 8, 'L')
    # uzanan kol (alarmi kapatir)
    reach = 0
    if 58 <= f < 90:
        reach = int(lerp_f(held(f), 58, 70, 0, 1, ease_out) * 18)
        if f >= 78:
            reach = int(lerp_f(held(f), 78, 88, 18, 0))
    if reach > 0:
        cv.rect(40 - reach, 96, reach, 2, 's')
        cv.rect(40 - reach - 1, 95, 2, 3, 's')
    # zzz
    if f < 56:
        for i in range(3):
            t = (held(f) + i * 18) % 54
            zx, zy = 40 + t // 6, 82 - t // 2
            for (a, b) in [(0, 0), (1, 0), (2, 0), (1, 1), (0, 2), (1, 2), (2, 2)]:
                cv.px(zx + a, zy + b, 'B')
    return cv.im.crop((0, UP, AW, AH + UP))


def s_telefon(f):
    cv = Canvas(AW, AH, 'L')
    cv.dither(0, 0, AW, AH, 'l')
    # eller
    cv.rect(14, 118, 26, 74, 's')
    cv.rect(95, 118, 26, 74, 's')
    cv.rect(14, 118, 26, 3, 'S')
    # telefon
    px0, py0, pw, ph = 30, 8, 75, 150
    cv.rect(px0, py0, pw, ph, 'k')
    sx, sy, sw, sh = px0 + 4, py0 + 8, pw - 8, ph - 16
    scr = Canvas(sw, sh, 'p')
    # akis: firlatmalar
    flicks = [130, 150, 172, 190, 205]
    off = 0
    for t in flicks:
        off += int(lerp_f(held(f, 2), t, t + 8, 0, 46, ease_out))
    cols = [(196, 120, 90), (120, 150, 190), (150, 170, 110), (210, 170, 80),
            (170, 110, 150), (110, 160, 160)]
    for i in range(12):
        cy = 4 + i * 46 - off
        if -46 < cy < sh:
            scr.rect(4, cy, sw - 8, 26, cols[i % len(cols)])
            scr.rect(4, cy + 29, sw - 20, 2, 'P')
            scr.rect(4, cy + 34, sw - 34, 2, 'P')
            scr.ellipse(sw - 14, cy + 30, 6, 6, 'r' if i % 3 == 1 else 'P')
    # bildirimler
    for t in [140, 165, 185]:
        if t <= f < t + 16:
            by = int(lerp_f(held(f, 2), t, t + 4, -12, 3, ease_out))
            scr.rect(3, by, sw - 6, 11, 'k')
            scr.ellipse(6, by + 3, 5, 5, 'r')
            scr.rect(14, by + 3, 30, 2, 'p')
            scr.rect(14, by + 7, 20, 1, 'B')
    cv.im.paste(scr.im, (sx, sy))
    cv.rect(px0 + pw // 2 - 6, py0 + 3, 12, 2, 'M')
    # basparmak firlatmada yukari
    lift = 0
    for t in flicks:
        if t <= f < t + 8:
            lift = int(lerp_f(held(f, 2), t, t + 8, 0, 22))
    cv.rect(84, 130 - lift, 14, 26, 's')
    cv.rect(84, 130 - lift, 14, 3, 'S')
    cv.rect(92, 156 - lift, 6, 36 + lift, 's')
    return cv


PAPERS_MESSY = [(8, 68, 1), (52, 76, 0), (24, 104, 0), (88, 112, 1), (60, 138, 0)]


def paper(cv, x, y, tilt):
    cv.rect(x + 1, y + 1, 24, 30, 'P')
    cv.rect(x, y, 24, 30, 'p')
    for j in range(5):
        cv.rect(x + 3 + tilt, y + 4 + j * 5, 16 - (j * 3) % 7, 1, 'B')


def s_masa(f):
    cv = Canvas(AW, AH, 'w')
    for y in range(3, AH, 7):
        cv.rect(0, y, AW, 1, 'W')
        cv.rect((y * 37) % 120, y, 9, 1, 'w')
    tidy = f >= 350
    # laptop (tepeden)
    cv.rect(18, 14, 64, 44, 'm')
    cv.rect(20, 16, 60, 40, 'M')
    for r in range(4):
        for c in range(9):
            cv.rect(23 + c * 6, 19 + r * 6, 4, 4, 'm')
    cv.rect(36, 44, 28, 9, 'm')
    # kahve
    cv.ellipse(98, 16, 22, 22, 'p')
    cv.ellipse(101, 19, 16, 16, 'W')
    cv.rect(104, 22, 3, 2, (150, 110, 80))
    if not tidy:
        for x, y, t in PAPERS_MESSY:
            paper(cv, x, y, t)
    else:
        for k in range(4):
            cv.rect(14 + k, 74 - k * 2, 24, 30, 'P' if k < 3 else 'p')
        paper(cv, 17, 68, 0)
        paper(cv, 48, 64, 0)
        cv.rect(50, 67, 3, 3, 'y')
    # telefon ve el
    hand_y = 999
    phone = (92, 78)
    if 290 <= f < 320:
        hand_y = int(lerp_f(held(f), 290, 318, 200, 84, ease_out))
    elif 320 <= f < 336:
        hand_y = int(lerp_f(held(f), 320, 334, 84, 230, lambda x: x * x))
    if f < 320:
        buzz = f < 320 and (f // 3) % 2 == 0
        dx = (1 if (f // 3) % 4 == 0 else -1) if buzz else 0
        x, y = phone[0] + dx, phone[1]
        cv.rect(x, y, 14, 24, 'k')
        cv.rect(x + 2, y + 3, 10, 17, 'B')
        cv.ellipse(x + 8, y + 4, 4, 4, 'r')
        if buzz:
            for k in range(3):
                cv.px(x - 3, y + 8 + k * 3, 'p')
                cv.px(x + 17, y + 8 + k * 3, 'p')
    elif f < 336:
        x, y = phone[0], hand_y - 4
        cv.rect(x, y, 14, 24, 'k')
        cv.rect(x + 2, y + 3, 10, 17, 'B')
    if hand_y < AH:
        cv.rect(91, hand_y + 6, 16, AH, 'g')
        cv.rect(91, hand_y + 6, 2, AH, 'G')
        cv.rect(90, hand_y - 2, 18, 10, 's')
        cv.rect(88, hand_y, 3, 6, 's')
    return cv


def s_omuz(f):
    big = Canvas(150, 204, 'b')
    for x in range(0, 150, 12):
        big.rect(x, 0, 1, 204, 'B')
    # mantar pano + liste
    big.rect(50, 8, 86, 116, 'W')
    big.rect(53, 11, 80, 110, (150, 110, 80))
    big.rect(60, 16, 66, 100, 'p')
    big.rect(91, 13, 4, 4, 'r')
    chosen = f >= 440
    lens = [44, 36, 50, 30, 40]
    for i, ln in enumerate(lens):
        y = 26 + i * 17
        dim = chosen and i != 2
        c = 'P' if dim else 'k'
        big.frame(66, y, 6, 6, c)
        big.rect(76, y + 2, ln, 2, c)
    if chosen:
        big.frame(62, 26 + 2 * 17 - 4, 62, 14, 'y')
        big.frame(63, 26 + 2 * 17 - 3, 60, 12, 'y')
    # on plan: bas ve omuz (siluet)
    big.ellipse(-30, 150, 120, 80, 'G')
    big.ellipse(4, 92, 46, 58, 'h')
    big.rect(20, 140, 16, 14, 'S')
    big.ellipse(44, 112, 6, 12, 'S')
    # kamera: sola-yukari hafif itme
    ox = int(lerp_f(held(f), 390, 426, 0, 14, ease_in_out))
    oy = int(lerp_f(held(f), 390, 426, 12, 4, ease_in_out))
    return big.im.crop((ox, oy, ox + AW, oy + AH))


def s_calisma(f):
    UP = 30
    cv = Canvas(AW, AH + UP, 'b')
    # pencere: gokyuzu ogleden aksama
    wx, wy, ww, wh = 14, 10 + UP, 54, 46
    cv.rect(wx - 2, wy - 2, ww + 4, wh + 4, 'W')
    t = clamp((f - 510) / 150)
    sky = SKY_DAY if t < 0.5 else SKY_PM
    cv.bands(wx, wy, ww, wh, sky)
    sx = int(wx + 4 + held(f) % 1000 * 0 + t * (ww - 16))
    sy = int(wy + 6 + 4 * (2 * t - 1) ** 2 * 10)
    cv.ellipse(sx, sy, 10, 10, 'y')
    cv.rect(wx + ww // 2 - 1, wy, 2, wh, 'W')
    cv.rect(wx - 2, wy + wh, ww + 4, 3, 'W')
    # masa, laptop
    cv.rect(0, 128, AW, AH + UP - 128, 'w')
    cv.rect(54, 104, 80, 4, 'W')
    cv.rect(124, 108, 4, 20, 'W')
    cv.rect(58, 108, 4, 20, 'W')
    cv.rect(84, 100, 34, 4, 'm')          # klavye
    cv.rect(113, 74, 4, 28, 'M')          # ekran (yandan)
    cv.rect(112, 74, 1, 28, 'B')
    cv.rect(96, 98, 10, 2, 'p')           # tek kagit
    # kahve
    cv.rect(66, 96, 8, 8, 'p')
    cv.rect(74, 98, 2, 4, 'p')
    # sandalye
    cv.rect(38, 84, 3, 44, 'W')
    cv.rect(38, 106, 26, 3, 'W')
    cv.rect(60, 109, 3, 19, 'W')
    # karakter (yan profil), yazarken eller
    x0, y0 = 40, 84
    cv.sprite(SIT, x0, y0 + 0)
    tap = (f // 3) % 2
    cv.rect(x0 + 7, y0 + 12, 10, 2, 'g')
    cv.rect(x0 + 17, y0 + 13 + tap, 4, 2, 's')
    cv.rect(x0 + 6, y0 + 11, 1, 3, 'G')
    return cv.im.crop((0, UP, AW, AH + UP))


def s_aksam(f):
    G0 = 100
    cv = Canvas(AW, AH, 'k')
    cv.bands(0, 0, AW, G0 + 4, SKY_SET[::-1])
    sun_y = int(lerp_f(held(f), 660, 780, 52, 76))
    cv.ellipse(96, sun_y, 22, 22, 'y')
    # uzak sehir
    rnd = np.random.default_rng(7)
    x = 0
    while x < AW:
        w = int(rnd.integers(8, 18))
        h = int(rnd.integers(6, 22))
        base = G0 - 4
        cv.rect(x, base - h, w, h + 6, (60, 40, 70))
        for wy in range(base - h + 3, base, 5):
            for wx in range(x + 2, x + w - 2, 4):
                if (wx * 7 + wy * 3) % 5 == 0:
                    cv.px(wx, wy, 'y')
        x += w + 1
    # cati: alt aci, kamera zemine yakin
    cv.rect(0, G0, AW, AH - G0, 'k')
    cv.rect(0, G0, AW, 2, (60, 40, 70))
    # karakter silueti, alttan bakis: ayaklar genis, bas kucuk
    cx, k = 40, 'k'
    T = lambda pts: [(round(cx + (x - 42) * 0.75), round(G0 - (146 - y) * 0.75)) for x, y in pts]
    up = 700 <= f < 744
    cv.poly(T([(32, 146), (38, 96), (42, 96), (39, 146)]), k)
    cv.poly(T([(45, 146), (43, 96), (47, 96), (53, 146)]), k)
    cv.poly(T([(33, 98), (34, 62), (51, 62), (52, 98)]), k)
    cv.poly(T([(40, 56), (44, 56), (44, 63), (40, 63)]), k)
    (hx, hy), = T([(35, 42)])
    cv.ellipse(hx, hy, 11, 12, k)
    if up:
        cv.poly(T([(34, 64), (28, 30), (32, 29), (38, 64)]), k)
        cv.poly(T([(50, 64), (56, 30), (52, 29), (46, 64)]), k)
    else:
        cv.poly(T([(33, 64), (29, 96), (33, 96), (36, 66)]), k)
        cv.poly(T([(51, 64), (55, 96), (51, 96), (48, 66)]), k)
    # kuslar
    for i, (bx, by) in enumerate([(70, 22), (84, 30)]):
        xx = (bx + held(f) // 3) % 160 - 10
        wing = (f // 6 + i) % 2
        cv.px(xx, by + wing, 'k')
        cv.px(xx + 1, by + 1, 'k')
        cv.px(xx + 2, by + wing, 'k')
    return cv


def s_kutular(f):
    st, fill, _ = hud_state(f)
    bw, gap = 22, 4
    full = 16 * (bw + gap) + 20
    big = Canvas(full, AH, 'k')
    for i in range(16):
        x, y = 10 + i * (bw + gap), 44,
        y = 44
        if st[i] == 1:
            big.rect(x, y, bw, bw, 'm')
        elif st[i] == 2:
            big.rect(x, y, bw, bw, 'y')
            big.rect(x, y + bw - 3, bw, 3, 'Y')
        else:
            big.frame(x, y, bw, bw, 'B')
        hh = 8 + i
        text(big, f"{hh:02d}", x + 5, y + bw + 4, 'B')
    ox = int(lerp_f(held(f), 786, 846, 0, full - AW, ease_in_out))
    return big.im.crop((ox, 0, ox + AW, AH))


SCENES = {'yatak': s_yatak, 'telefon': s_telefon, 'masa': s_masa, 'omuz': s_omuz,
          'calisma': s_calisma, 'aksam': s_aksam, 'kutular': s_kutular}


def render(f):
    cv = Canvas(W, H, 'k')
    for f0, f1, name in SC:
        if f0 <= f < f1:
            art = SCENES[name](f)
            art = art.im if isinstance(art, Canvas) else art
            cv.im.paste(art, (0, AY))
            break
    cv.rect(0, AY - 1, W, 1, 'M')
    draw_hud(cv, f)
    draw_dialog(cv, f)
    return cv.im.resize((W * S, H * S), Image.NEAREST)


# ---------------------------------------------------------------- ses (her olay ekrandaki bir nesneye bagli)
SR = 44100


def tone(freq, dur, kind='sq', vol=0.25, decay=0.0):
    t = np.arange(int(SR * dur)) / SR
    if kind == 'sq':
        w = np.sign(np.sin(2 * np.pi * freq * t))
    elif kind == 'tri':
        w = 2 * np.abs(2 * ((t * freq) % 1) - 1) - 1
    else:
        w = np.random.default_rng(1).uniform(-1, 1, t.size)
    env = np.ones_like(t)
    a = min(len(t), int(SR * 0.004))
    env[:a] = np.linspace(0, 1, a)
    r = min(len(t), int(SR * 0.02))
    env[-r:] *= np.linspace(1, 0, r)
    if decay:
        env *= np.exp(-t * decay)
    return w * env * vol


def audio(path):
    out = np.zeros(int(SR * N / FPS) + SR)

    def put(frame, sig):
        i = int(frame / FPS * SR)
        out[i:i + sig.size] += sig[:max(0, out.size - i)]

    # calar saat (cift bip)
    for f0 in range(10, 72, 10):
        put(f0, tone(1320, 0.08, vol=0.12))
        put(f0 + 3, tone(1320, 0.08, vol=0.12))
    # kutular beliriyor: tek yumusak nota dizisi
    for i in range(16):
        put(30 + i * 2, tone(440 * 2 ** ((i % 8) / 12), 0.05, 'tri', 0.06))
    # bildirimler
    for t in [140, 165, 185]:
        put(t, tone(988, 0.05, vol=0.08))
        put(t + 2, tone(1480, 0.07, vol=0.08))
    # saat griye: donuk, inen ton
    for t in WASTE_AT:
        put(t, tone(180, 0.25, 'tri', 0.22, decay=9))
    # telefon titresimi
    for f0 in range(240, 320, 6):
        put(f0, tone(95, 0.09, 'sq', 0.07))
    # cekmece kapanir: alcak gurultu darbesi, sonra tam sessizlik
    thud = tone(0, 0.12, 'noise', 0.35, decay=40)
    thud = np.convolve(thud, np.ones(30) / 30, mode='same')
    put(336, thud * 3)
    put(336, tone(70, 0.15, 'tri', 0.3, decay=25))
    # secim isareti
    put(440, tone(660, 0.12, 'tri', 0.12, decay=8))
    # yazma: hafif tuslar yerine tek nabiz yok; altin kutular yukselen pentatonik
    penta = [0, 2, 4, 7, 9, 12, 14, 16, 19, 21]
    for k, t in enumerate(GOLD_AT):
        put(t, tone(392 * 2 ** (penta[k] / 12), 0.22, 'tri', 0.14, decay=6))
        put(t + 2, tone(392 * 2 ** ((penta[k] + 12) / 12), 0.15, 'tri', 0.05, decay=8))
    # son soru: tek alcak nota, sonra sessizlik
    put(862, tone(196, 0.6, 'tri', 0.16, decay=3))
    out = out[:int(SR * N / FPS)]
    out = np.clip(out, -1, 1)
    with wave.open(path, 'wb') as wv:
        wv.setnchannels(1)
        wv.setsampwidth(2)
        wv.setframerate(SR)
        wv.writeframes((out * 32767).astype('<i2').tobytes())


def main():
    args = sys.argv[1:]
    if '--png' in args:
        i = args.index('--png')
        for fs in args[i + 1:]:
            render(int(fs)).save(f"kare_{int(fs):03d}.png")
        return
    outp = args[0] if args else 'zaman_16_kutu.mp4'
    wav = outp.replace('.mp4', '.wav')
    audio(wav)
    cmd = ['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24',
           '-s', f'{W * S}x{H * S}', '-r', str(FPS), '-i', '-', '-i', wav,
           '-c:v', 'libx264', '-preset', 'slow', '-crf', '14', '-tune', 'animation',
           '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '192k',
           '-af', 'loudnorm=I=-16:TP=-1.5:LRA=11', '-ar', '48000',
           '-movflags', '+faststart', '-shortest', outp]
    p = subprocess.Popen(cmd, stdin=subprocess.PIPE)
    for f in range(N):
        p.stdin.write(render(f).tobytes())
    p.stdin.close()
    p.wait()
    print('yazildi:', outp)


if __name__ == '__main__':
    main()
