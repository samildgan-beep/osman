"""Hazır (CC0) MakeHuman verisinden oyundaki iskeletli insanları üretir.
   python3 build.py <ara3d-data/assets klasörü>      (npm: ara3d-data 1.4.0, lisans: CC0)
   Çıktı: Assets/Hamal/Resources/Humans/*.bytes + dokular. Birim metre, y yukarı, yüz +z, Unity gibi sol elli eksen."""
import gzip, io, json, os, struct, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SRC = sys.argv[1]; OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Hamal/Resources/Humans')
TYPES = dict(Float32Array='<f4', Uint32Array='<u4', Uint8Array='u1', Uint16Array='<u2')

def load(f):
    b = gzip.decompress(open(os.path.join(SRC, f), 'rb').read()); n = struct.unpack('<I', b[4:8])[0]; h = json.loads(b[8:8 + n]); o = (8 + n + 3) // 4 * 4
    return h['meta'], {a['name']: np.frombuffer(b, TYPES[a['type']], a['length'], o + a['offset']) for a in h['arrays']}
def tex(n): return Image.open(os.path.join(SRC, 'textures', n))

BM, BA = load('base.pack'); TM, TA = load('targets.pack'); BASE = BA['positions'].reshape(-1, 3).astype(float); BF = BA['faceVerts'].reshape(-1, 4).astype(int); BU = BA['faceUVs'].reshape(-1, 4).astype(int); BUV = BA['uvs'].reshape(-1, 2)

KEEP = ['root', 'spine05', 'spine04', 'spine03', 'spine02', 'spine01', 'neck01', 'neck02', 'neck03', 'head', 'eye.L', 'eye.R']
for s in 'LR':
    KEEP += [b + '.' + s for b in ['clavicle', 'shoulder01', 'upperarm01', 'upperarm02', 'lowerarm01', 'lowerarm02', 'wrist'] + [f'finger{f}-{j}' for f in range(1, 6) for j in (1, 2, 3)] + ['upperleg01', 'upperleg02', 'lowerleg01', 'lowerleg02', 'foot', 'toe2-1']]
PAR = {b['name']: b['parent'] for b in BM['bones']}; NAMES = [b['name'] for b in BM['bones']]
def home(b):
    if b.startswith('toe'): return 'toe2-1' + b[-2:]
    while b not in KEEP: b = PAR[b]
    return b
MAP = np.array([KEEP.index(home(b)) for b in NAMES])
W = np.zeros((len(BASE), len(KEEP)))   # köşe × kemik
_o = BA['wOff']; np.add.at(W, (np.repeat(np.arange(len(BASE)), np.diff(_o)), MAP[BA['wBone']]), BA['wVal']); W /= np.maximum(W.sum(1, keepdims=True), 1e-9)

def target(name):   # sıra numarası da kayma da bir öncekinden fark olarak saklanır
    s, n, q = TM['targets'][name]; sl = slice(s, s + n); d = [(TA[c + 'lo'][sl].astype('u2') | TA[c + 'hi'][sl].astype('u2') << 8).astype('<i2') for c in 'xyz']; return np.cumsum(TA['idx'][sl].astype(int)), np.cumsum(np.stack(d, 1).astype(float), 0) * q

def morph(w):
    v = BASE.copy()
    for k, a in w.items():
        for n in ([k.replace('*', c) for c in 'lr'] if '*' in k else [k]):
            if a: i, d = target(n); v[i] += d * a
    return v
def macro(age, muscle, weight, height, prop):   # hepsi 0..1; .5 ortalama
    w = {}; tri = lambda t, lo, mid, hi: [(lo, max(0, 1 - 2 * t)), (mid, 1 - abs(2 * t - 1)), (hi, max(0, 2 * t - 1))]
    for ag, a in (('young', 1 - age), ('old', age)):
        w[f'macrodetails/caucasian-male-{ag}'] = a
        for mu, b in tri(muscle, 'minmuscle', 'averagemuscle', 'maxmuscle'):
            for we, c in tri(weight, 'minweight', 'averageweight', 'maxweight'):
                p = a * b * c
                if p: w[f'macrodetails/universal-male-{ag}-{mu}-{we}'] = p; w[f'macrodetails/height/male-{ag}-{mu}-{we}-{"max" if height > .5 else "min"}height'] = p * abs(height * 2 - 1); w[f'macrodetails/proportions/male-{ag}-{mu}-{we}-idealproportions'] = p * prop
    return w

def normals(v, q):
    n = np.zeros_like(v); f = np.cross(v[q[:, 2]] - v[q[:, 0]], v[q[:, 3]] - v[q[:, 1]])
    for i in range(4): np.add.at(n, q[:, i], f)
    return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)

class Part:
    """Köşeleri (konum, uv) çiftine göre böler, dörtgenleri üçgenler."""
    def __init__(s, name, v, n, w, q, uq, uv):
        key = q.reshape(-1).astype(np.int64) << 32 | uq.reshape(-1); u, inv = np.unique(key, return_inverse=True); a, b = u >> 32, u & 0xffffffff; inv = inv.reshape(-1, 4)
        s.a, s.name, s.v, s.n, s.w, s.uv = a, name, v[a], n[a], w[a], uv[b]; s.t = np.concatenate([inv[:, [0, 1, 2]], inv[inv[:, 2] != inv[:, 3]][:, [0, 2, 3]]])

def fit(v, f, name):   # giysi köşesi = üç vücut köşesinin karışımı + ölçekli uzaklık
    m, a = load(f); r = a['refs'].reshape(-1, 3); w = a['weights'].reshape(-1, 3); o = a['offsets'].reshape(-1, 3).astype(float); sc = [abs(v[p][i] - v[q][i]) / d for i, (p, q, d) in enumerate(m['scale'])]
    p = (v[r] * w[..., None]).sum(1) + o * sc; bw = np.maximum((W[r] * w[..., None]).sum(1), 0); bw /= np.maximum(bw.sum(1, keepdims=True), 1e-9); q = a['faceVerts'].reshape(-1, 4).astype(int)
    return [name, p, normals(p, q), bw, q, a['faceUVs'].reshape(-1, 4).astype(int), a['uvs'].reshape(-1, 2)], a['deleteVerts'] if 'deleteVerts' in a else []

def rigid(n, bone): w = np.zeros((n, len(KEEP))); w[:, KEEP.index(bone)] = 1; return w

def cap(v, hair):
    """Kafaya oturan kasket: kubbe + kavisli siperlik. uv: x dilim açısı, y tepeden kenara."""
    s = np.concatenate([v[:13380][W[:13380, KEEP.index('head')] > .9], hair]) if hair is not None else v[:13380][W[:13380, KEEP.index('head')] > .9]; top = s[:, 1].max(); eye = v[KEEPJ('eye.L')].mean(0)
    rim = eye[1] + .36; b = s[(s[:, 1] > rim) & (np.abs(s[:, 0]) < .95)]; cz = (b[:, 2].max() + b[:, 2].min()) / 2; rx, rz = np.abs(b[:, 0]).max() + .05, (b[:, 2].max() - b[:, 2].min()) / 2 + .05; h = top - rim + .1; prof = np.array([[np.cos(t) ** .92, max(.002, np.sin(t) ** .82)] for t in np.linspace(0, np.pi / 2, 60)])[::-1]
    o = s[s[:, 1] > rim]; k = np.interp((o[:, 1] - rim) / h, prof[:, 0], prof[:, 1]); g = max(1, (np.hypot(o[:, 0] / rx, (o[:, 2] - cz) / rz) / k)[o[:, 1] < top - .12].max()); rx, rz = rx * g + .02, rz * g + .02; R, S = 14, 48; V, Q, U = [], [], []
    ring = lambda a, k, y: (np.sin(a) * rx * k * (1 - .012 * abs(np.sin(3 * a)) * (k < .99)), y + .16 * max(0, -np.cos(a)) * -k, cz + np.cos(a) * rz * k)
    for i in range(R + 1):
        t = i / R * np.pi / 2; k = max(.002, np.sin(t) ** .82); y = rim + h * np.cos(t) ** .92 if i < R else rim - .06
        for j in range(S + 1): V.append(ring(j / S * 2 * np.pi, k, y)); U.append((j / S, 1 - i / R * .7))
    for i in range(R):
        for j in range(S): a = i * (S + 1) + j; Q.append((a, a + 1 + S, a + S + 2, a + 1))
    for side in (1, -1):   # siperliğin iki yüzü
        o = len(V); M, N = 28, 7
        for i in range(N + 1):
            for j in range(M + 1):
                a = (j / M - .5) * 2 * 1.22; e = i / N; f = max(0, np.cos(a / 1.22 * np.pi / 2)) ** .55; x, y, z = ring(a, 1.0, rim - .05); V.append((x * (1 + .05 * e), y - .14 * e * f - .3 * e * (a / 1.22) ** 2 * f + side * .018 * (1 - .5 * e), z + .74 * e * f)); U.append((j / M, .02 + .26 * i / N))
        for i in range(N):
            for j in range(M): a = o + i * (M + 1) + j; q = (a, a + M + 1, a + M + 2, a + 1); Q.append(q[::-1] if side > 0 else q)
    V, Q, U = np.array(V), np.array(Q), np.array(U); return ['cap', V, normals(V, Q), rigid(len(V), 'head'), Q, Q, U], (rim, rx, rz, cz, h)

def KEEPJ(b, end='head'): return BM['joints'][f'{b}____{end}']

def moustache(v, q, ref=None):
    """Üst dudağın üstünde kat kat kıl: her kat dokuda bir satır, biçimi dokuya boyanır."""
    rv = v if ref is None else ref; n = normals(rv, q); lip = rv[KEEPJ('oris05', 'tail')].mean(0); c = q[(np.abs(rv[q].mean(1)[:, 0]) < .42) & (rv[q].mean(1)[:, 1] > lip[1] - .22) & (rv[q].mean(1)[:, 1] < lip[1] + .34) & (n[q].mean(1)[:, 2] > -.1) & (rv[q].mean(1)[:, 2] > lip[2] - .45)]; V, N, Wt, Q, U = [], [], [], [], []; ids, inv = np.unique(c, return_inverse=True); inv = inv.reshape(-1, 4)
    for s in range(10):
        p = v[ids] + n[ids] * (.012 + s * .009) + np.array([0, -.004 * s, 0]); u = np.stack([(rv[ids][:, 0] + .42) / .84, (s + .02 + .96 * np.clip((rv[ids][:, 1] - lip[1] + .24) / .6, 0, 1)) / 10], 1); Q.append(inv + len(ids) * s); V.append(p); N.append(n[ids]); Wt.append(W[ids]); U.append(u)
    V, Q = np.concatenate(V), np.concatenate(Q); return ['fur', V, np.concatenate(N), np.concatenate(Wt), Q, Q, np.concatenate(U)]

BLINK = {f'expression/units/caucasian/eye-{s}-closure': 1 for s in ('left', 'right')}
STRAIN = {**{f'expression/units/caucasian/eye-{s}-slit': .7 for s in ('left', 'right')}, **{f'expression/units/caucasian/eyebrows-{s}-down': .9 for s in ('left', 'right')}, 'expression/units/caucasian/mouth-compression': .7, 'expression/units/caucasian/mouth-retraction': .5, 'expression/units/caucasian/nose-compression': .4}

def human(name, mac, face, height, hair, brow, shoe, stache):
    v = morph({**macro(**mac), **face}); q = BF; suit, d1 = fit(v, 'proxies/outfit_male_worksuit01.pack', 'suit'); shoes, d2 = fit(v, f'proxies/shoes_{shoe}.pack', 'shoes'); eyes, _ = fit(v, 'proxies/eyes_high-poly.pack', 'eyes'); eu = eyes[6][eyes[5]].mean(1); al = np.asarray(tex('eyes_brown.png').convert('RGBA'))[..., 3]; ok = al[np.clip((1 - eu[:, 1]) * 1024, 0, 1023).astype(int), np.clip(eu[:, 0] * 1024, 0, 1023).astype(int)] > 128; eyes[4], eyes[5] = eyes[4][ok], eyes[5][ok]; br, _ = fit(v, f'proxies/eyebrows_{brow}.pack', 'brow'); la, _ = fit(v, 'proxies/eyelashes_eyelashes01.pack', 'lash'); hr, _ = fit(v, f'proxies/hair_{hair}.pack', 'hair')
    hide = np.zeros(len(v), bool); hide[d1] = hide[d2] = True; vis = ~hide[q].all(1); n = normals(v, q); hand = sum(W[:, i] for i, b in enumerate(KEEP) if b.startswith(('wrist', 'finger'))); gv = hand > .45; g_all, g_any = gv[q].all(1), gv[q].any(1)
    cp, (rim, rx, rz, cz, h) = cap(v, None); hv = hr[1]; inside = (hv[:, 1] > rim - .02); keep = ~inside[hr[4]].all(1); r = np.hypot(hv[:, 0] / rx, (hv[:, 2] - cz) / rz); k = np.where(hv[:, 1] > rim - .3, np.minimum(1, .985 / np.maximum(r, .01)), 1); hv[:, 0] *= k; hv[:, 2] = cz + (hv[:, 2] - cz) * k; hr[4], hr[5] = hr[4][keep], hr[5][keep]
    st = moustache(v, q) if stache else None; glove = ['glove', v + n * .022 * np.clip((hand[:, None] - .1) * 3, .25, 1), n, W, q[g_any], BU[g_any], BUV]
    limb = sum(W[:, i] for i, b in enumerate(KEEP) if b.startswith(('upperarm', 'lowerarm', 'wrist', 'finger', 'upperleg', 'lowerleg', 'foot', 'toe')))[q].mean(1) > .5; vis &= ~(v[q][:, :, 1] > rim + .12).all(1); f0, f1 = vis & ~g_all & ~limb, vis & ~g_all & limb
    parts = [Part('skin', v, n, W, q[f0], BU[f0], BUV), Part('limb', v, n, W, q[f1], BU[f1], BUV)] + [Part(*p) for p in [eyes, br, la, hr, suit, shoes, glove, cp] + ([st] if stache else [])]
    base = {**macro(**mac), **face}; ex = []
    for e in (BLINK, STRAIN):   # yüz ifadeleri: aynı ağın kaymış köşeleri
        z = morph({**base, **e}); r = {'skin': z, 'brow': fit(z, f'proxies/eyebrows_{brow}.pack', 'brow')[0][1], 'lash': fit(z, 'proxies/eyelashes_eyelashes01.pack', 'lash')[0][1]}
        if stache: r['fur'] = moustache(z, q, v)[1]
        ex.append(r)
    src = {'skin': v, 'brow': br[1], 'lash': la[1], **({'fur': st[1]} if stache else {})}
    lo = shoes[1][:, 1].min(); top = v[:13380, 1].max(); sc = height / (top - lo); J = np.array([v[BM['joints'][b + '____head']].mean(0) for b in KEEP]); J = (J - [0, lo, 0]) * sc * [-1, 1, 1]; f = io.BytesIO(); f.write(b'HUM1' + struct.pack('<i', len(KEEP)))
    for i, b in enumerate(KEEP):
        p = b
        while True:
            p = PAR[p]
            if p is None or p in KEEP: break
        f.write(bytes([len(b)]) + b.encode() + struct.pack('<i3f', KEEP.index(p) if p else -1, *J[i]))
    f.write(struct.pack('<i', len(parts))); tot = 0
    for p in parts:
        P = (p.v - [0, lo, 0]) * sc * [-1, 1, 1]; o = np.argsort(-p.w, 1)[:, :4]; w = np.take_along_axis(p.w, o, 1); w /= np.maximum(w.sum(1, keepdims=True), 1e-9); b = np.round(w * 255).astype(int); b[:, 0] += 255 - b.sum(1); T = p.t[:, [0, 2, 1]]
        f.write(bytes([len(p.name)]) + p.name.encode() + struct.pack('<ii', len(P), T.size) + P.astype('<f4').tobytes() + (p.n * [-1, 1, 1]).astype('<f4').tobytes() + p.uv.astype('<f4').tobytes() + o.astype('u1').tobytes() + b.astype('u1').tobytes() + T.astype('<i4').tobytes()); mo = [(e[p.name] - src[p.name])[p.a] * sc * [-1, 1, 1] for e in ex] if p.name in src else []; f.write(struct.pack('<i', len(mo)) + b''.join(d.astype('<f4').tobytes() for d in mo)); tot += len(T); print(f'  {p.name}: {len(P)} köşe, {len(T)} üçgen')
    open(f'{OUT}/{name}.bytes', 'wb').write(f.getvalue()); print(name, f'{height} m, {tot} üçgen, {len(f.getvalue()) >> 10} KB'); return parts[:2]

rng = np.random.default_rng(4)
def noise(w, h, cells, tile=True):
    o = np.zeros((h, w))
    for i, c in enumerate(cells): o += np.asarray(Image.fromarray((rng.random((c, c)) * 255).astype('u1')).resize((w, h), Image.BICUBIC), float) / 255 / (i + 1)
    return o / sum(1 / (i + 1) for i in range(len(cells)))
def save(a, n, q=90): im = a if isinstance(a, Image.Image) else Image.fromarray(np.clip(a, 0, 255).astype('u1')); im.save(f'{OUT}/{n}', quality=q, optimize=True)

def skin(src, parts, out, tint):
    """Yalnızca görünen bölgelerin derisi kalır; kıyafetin altındaki alan düz renge boyanır."""
    im = tex(src).convert('RGB'); S = im.size[0]; m = Image.new('L', im.size); d = ImageDraw.Draw(m)
    for part in parts:
        uv = part.uv * [S, -S] + [0, S]
        for t in part.t: d.polygon([tuple(uv[i]) for i in t], fill=255)
    m = m.filter(ImageFilter.MaxFilter(17)); a = np.asarray(im, float) * tint; mk = np.asarray(m)[..., None] / 255.; mean = np.median(a[mk[..., 0] > .5], 0); save(a * mk + mean * (1 - mk), out)

def suit(out, col, shirt):
    """Tulumu boyar, gömleğe örgü ve renk verir."""
    a = np.asarray(tex('outfit_male_worksuit01.jpg').convert('RGB'), float) / 255; S = a.shape[0]; lum = a @ [.3, .59, .11]; sat = a.max(2) - a.min(2); y, x = np.mgrid[:S, :S] / S; body = np.clip((sat - .12) / .12, 0, 1)[..., None]; white = ((x > .31) & (x < .69) & (y > .05) & (y < .34) & (lum > .8))[..., None]
    t = np.asarray(col)[None, None] * (lum[..., None] / .62) ** 1.25; o = a * (1 - body) + t * body; knit = .93 + .05 * np.sin(x * S * 1.6) * np.sin(y * S * 1.6) + .1 * (noise(S, S, [9, 40, 200]) - .5); o = np.where(white, np.asarray(shirt) * knit[..., None], o); save(o * 255, out)

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    a = human('usta', dict(age=.42, muscle=.72, weight=.66, height=.5, prop=.35), {'stomach/stomach-pregnant-incr': .22, 'nose/nose-hump-incr': .55, 'nose/nose-scale-depth-incr': .25, 'chin/chin-width-incr': .3, 'head/head-fat-incr': .25, 'neck/neck-scale-horiz-incr': .2}, 1.75, 'short02', 'eyebrow008', 'shoes02', True)
    b = human('cirak', dict(age=.04, muscle=.62, weight=.45, height=.6, prop=.5), {'nose/nose-hump-incr': .2, 'head/head-oval': .3, '*'.join(['cheek/', '-cheek-bones-incr']): .3}, 1.8, 'short04', 'eyebrow001', 'shoes01', False)
    skin('skin_middleage_caucasian_male.jpg', a, 'skin_usta.jpg', [.93, .83, .76]); skin('skin_young_caucasian_male.jpg', b, 'skin_cirak.jpg', [.95, .88, .83])
    suit('suit_usta.jpg', [.13, .19, .32], [.47, .13, .1]); suit('suit_cirak.jpg', [.42, .27, .12], [.8, .78, .7]); save(tex('outfit_male_worksuit01_normal.jpg').convert('RGB'), 'suit_normal.jpg')
    for i in ('01', '02'): save(tex(f'outfit_shoes{i}.jpg').convert('RGB'), f'shoes{i}.jpg')
    save(tex('eyes_brown.png').convert('RGB').resize((512, 512), Image.LANCZOS), 'eyes.jpg')
    for s, o, z in (('hair_short02', 'hair_usta', 1024), ('hair_short04', 'hair_cirak', 1024), ('eyebrows_eyebrow008', 'brow_usta', 512), ('eyebrows_eyebrow001', 'brow_cirak', 512), ('eyelashes_eyelashes01', 'lash', 512)): tex(s + '.png').convert('RGBA').resize((z, z), Image.LANCZOS).save(f'{OUT}/{o}.png', optimize=True)
    S = 1024; n = noise(S, S, [40, 130, 420]); y, x = np.mgrid[:S, :S]; save(np.array([196, 142, 62]) * (.72 + .5 * n)[..., None], 'glove.jpg')
    n = noise(512, 512, [256, 200]); y, x = np.mgrid[:512, :512] / 512; tw = .92 + .08 * np.sin((x * 512 + y * 512) * 1.6); seam = 1 - .35 * (np.abs((x * 6 + .5) % 1 - .5) < .012) * (y < .7); c = np.array([222, 150, 38]) * (.85 + .3 * n)[..., None] * (tw * seam)[..., None]; save(c, 'cap.jpg')
    H, X = 128, 1024; al = np.zeros((H * 10, X, 4)); fx = (np.arange(X) / X - .5) * .84; st = np.asarray(Image.fromarray((rng.random((16, 340)) * 255).astype('u1')).resize((X, H), Image.BICUBIC), float) / 255
    for s in range(10):   # satır s: uv.y s/10'dan başlar; görüntü üstten okunur
        fy = np.arange(H)[::-1, None] / H * .6 - .24; top = .19 - .62 * np.abs(fx) ** 1.35; bot = .035 - .42 * np.abs(fx) ** 1.5 + .03 * np.exp(-(fx / .03) ** 2); e = np.minimum(np.minimum(top - fy, fy - bot) / .05, (.36 - np.abs(fx)) / .07); sh = np.stack([np.roll(st[r], int((r - H / 2) * -.35)) if False else st[r] for r in range(H)]); al[(9 - s) * H:(10 - s) * H, :, 3] = np.clip((np.minimum(e, 1.3) - .45 + (sh - .5) * .8 - s * .07) * 5 + .5, 0, 1) * 255; al[(9 - s) * H:(10 - s) * H, :, :3] = np.array([44, 33, 26]) * (.45 + .06 * s + .45 * sh)[..., None]
    Image.fromarray(al.astype('u1')).save(f'{OUT}/fur.png', optimize=True)
