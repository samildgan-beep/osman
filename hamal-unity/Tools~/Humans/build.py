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
def macro(age, muscle, weight, height, prop, sex='male', cup='averagecup-averagefirmness'):   # hepsi 0..1; .5 ortalama
    w = {}; tri = lambda t, lo, mid, hi: [(lo, max(0, 1 - 2 * t)), (mid, 1 - abs(2 * t - 1)), (hi, max(0, 2 * t - 1))]
    for ag, a in (('young', 1 - age), ('old', age)):
        w[f'macrodetails/caucasian-{sex}-{ag}'] = a
        for mu, b in tri(muscle, 'minmuscle', 'averagemuscle', 'maxmuscle'):
            for we, c in tri(weight, 'minweight', 'averageweight', 'maxweight'):
                p = a * b * c
                if p: w[f'macrodetails/universal-{sex}-{ag}-{mu}-{we}'] = p; w[f'macrodetails/height/{sex}-{ag}-{mu}-{we}-{"max" if height > .5 else "min"}height'] = p * abs(height * 2 - 1); w[f'macrodetails/proportions/{sex}-{ag}-{mu}-{we}-idealproportions'] = p * prop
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
    m, a = load(f); r = a['refs'].reshape(-1, 3); w = a['weights'].reshape(-1, 3); o = a['offsets'].reshape(-1, 3).astype(float); sc = [abs(v[p][i] - v[q][i]) / d if d else 1 for i, (p, q, d) in enumerate(x or (0, 0, 0) for x in m['scale'])]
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
    return write(name, v, parts, src, ex, shoes[1][:, 1].min(), height)

def write(name, v, parts, src, ex, lo, height):
    top = v[:13380, 1].max(); sc = height / (top - lo); J = np.array([v[BM['joints'][b + '____head']].mean(0) for b in KEEP]); J = (J - [0, lo, 0]) * sc * [-1, 1, 1]; f = io.BytesIO(); f.write(b'HUM1' + struct.pack('<i', len(KEEP)))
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


def scarf(v, q):
    """Başörtüsü: baş ve boyun yüzeyi yumuşatılıp şişirilir, yüz oyuğu açık kalır, etek omuza iner."""
    J = {b: v[KEEPJ(b)].mean(0) for b in ('eye.L', 'head', 'neck01', 'spine01')}; ey, ez = J['eye.L'][1], J['eye.L'][2]; hw = W[:, KEEP.index('head')] + sum(W[:, KEEP.index(f'neck0{i}')] for i in (1, 2, 3)); m = q[(q < 13380).all(1) & (v[q][:, :, 1].mean(1) > J['neck01'][1] - .35) & (hw[q].min(1) > .02)]
    c = v[m].mean(1); face = (c[:, 2] > ez - .8) & ((c[:, 0] / .69) ** 2 + ((c[:, 1] - ey + .27) / np.where(c[:, 1] > ey - .27, .74, 1.02)) ** 2 < 1); m = m[~face]; ids, inv = np.unique(m, return_inverse=True); f = inv.reshape(-1, 4)
    # yalnızca başı saran en büyük parça kalır (ağız içi, göz çukuru gibi iç yüzeyler atılır)
    lab = np.arange(len(ids))
    while True:
        n = lab.copy(); np.minimum.at(n, f.reshape(-1), np.repeat(lab[f].min(1), 4)); n = np.minimum(n, n[n])
        if (n == lab).all(): break
        lab = n
    f = f[lab[f[:, 0]] == np.bincount(lab[f[:, 0]]).argmax()]; k = np.unique(f); mp = np.full(len(ids), -1); mp[k] = np.arange(len(k)); f = mp[f]; ids = ids[k]; p = v[ids].copy()
    e = np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 3]], f[:, [3, 0]]]); u, cnt = np.unique(np.sort(e, 1), axis=0, return_counts=True); rim = np.zeros(len(p), bool); rim[u[cnt == 1]] = True
    def smooth(p, it, lock):
        for _ in range(it): s = np.zeros_like(p); d = np.zeros(len(p)); np.add.at(s, u[:, 0], p[u[:, 1]]); np.add.at(s, u[:, 1], p[u[:, 0]]); np.add.at(d, u.reshape(-1), 1); z = s / np.maximum(d, 1)[:, None]; p = np.where(lock[:, None], p, p * .4 + z * .6)
        return p
    # yüz kenarı düzgün bir oval olur
    top = p[:, 1] > J['neck01'][1] + .25; edge = rim & top & (p[:, 2] > ez - 1.3); snap = p[edge]; th = np.arctan2(snap[:, 1] - ey + .27, snap[:, 0]); p[edge, 0] = np.cos(th) * .69; p[edge, 1] = ey - .27 + np.sin(th) * np.where(np.sin(th) > 0, .74, 1.02); fr = v[:13380][v[:13380, 2] > ez - 1]; p[edge, 2] = [fr[np.argsort(np.hypot(fr[:, 0] - a, fr[:, 1] - b))[:6], 2].max() + .03 for a, b in p[edge, :2]]; base = p.copy(); p = smooth(p, 14, edge); n = normals(p, f); low = np.clip((J['head'][1] - .1 - p[:, 1]) / 1.1, 0, 1); p = p + n * (.075 + .16 * low)[:, None]; p = smooth(p, 8, np.zeros(len(p), bool)); n = normals(p, f)
    gap = ((v[ids] - p) * n).sum(1); p += n * np.maximum(0, gap + .05)[:, None]; p[:, 2] += edge * .03; a = np.arctan2(p[:, 0], p[:, 2] - J['head'][2]); p += n * (np.sin(a * 9 + p[:, 1] * 5) * .022 * low)[:, None]
    uv = np.stack([a / 6.2832 * 4, p[:, 1] * .55], 1); wt = W[ids]; return ['scarf', p, normals(p, f), wt, f, f, uv]

def under(v, q):
    """Yakası açık kıyafetin içindeki kapalı boğazlı bluz."""
    ny = v[KEEPJ('neck01')].mean(0)[1]; sp = sum(W[:, i] for i, b in enumerate(KEEP) if b.startswith(('spine', 'neck', 'clavicle', 'breast'))); c = v[q].mean(1); m = q[(q < 13380).all(1) & (sp[q].min(1) > .55) & (c[:, 1] < ny + .3) & (c[:, 1] > ny - 3.6) & (np.abs(c[:, 0]) < .95) & (c[:, 2] > v[KEEPJ('neck01')].mean(0)[2] - .3)]
    ids, inv = np.unique(m, return_inverse=True); f = inv.reshape(-1, 4); p = v[ids]; n = normals(p, f); p = p + n * .03; return ['under', p, n, W[ids], f, f, p[:, :2] * .4]

def bangles(v, side, count):
    """Altın bilezikler: ön kol ekseni çevresinde ince halkalar."""
    a, b = v[KEEPJ('lowerarm02.' + side)].mean(0), v[KEEPJ('wrist.' + side)].mean(0); ax = (b - a) / np.linalg.norm(b - a); t = np.cross(ax, [0, 0, 1.]); t /= np.linalg.norm(t); o = np.cross(ax, t); V, Q, N = [], [], []; near = v[(W[:, KEEP.index('lowerarm02.' + side)] > .5)]
    for i in range(count):
        c = b - ax * (.12 + i * .052); s = near[np.abs((near - c) @ ax) < .1] - c; r = np.linalg.norm(s - np.outer(s @ ax, ax), axis=1).max() + .035; k = len(V) * 1
        for j in range(33):
            d = t * np.cos(j / 32 * 2 * np.pi) + o * np.sin(j / 32 * 2 * np.pi)
            for l in range(9): h = l / 8 * 2 * np.pi; n = d * np.cos(h) + ax * np.sin(h); V.append(c + d * r + n * .02); N.append(n)
        Q += [(k + j * 9 + l, k + j * 9 + l + 1, k + j * 9 + l + 10, k + j * 9 + l + 9) for j in range(32) for l in range(8)]
    V, N, Q = np.array(V), np.array(N), np.array(Q); f = np.cross(V[Q[:, 2]] - V[Q[:, 0]], V[Q[:, 3]] - V[Q[:, 1]]); bad = (f * N[Q[:, 0]]).sum(1) < 0; Q[bad] = Q[bad][:, ::-1]; return ['gold', V, N, rigid(len(V), 'lowerarm02.' + side), Q, Q, np.zeros((len(V), 2))]

def slippers(v, q, n):
    """Ev terliği: ayağın taban ve ön yüzü şişirilir, topuk ve bilek açık kalır."""
    lo = v[:13380, 1].min(); P = []
    for s in 'LR':
        an = v[KEEPJ('foot.' + s)].mean(0); w = W[:, KEEP.index('foot.' + s)] + W[:, KEEP.index('toe2-1.' + s)]; c = v[q].mean(1); P.append((w[q].min(1) > .4) & ((c[:, 1] < lo + .16) | (c[:, 2] > an[2] + .42)))
    m = q[(P[0] | P[1]) & (q < 13380).all(1)]; ids, inv = np.unique(m, return_inverse=True); f = inv.reshape(-1, 4); p = v[ids].copy(); u = np.unique(np.sort(np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 3]], f[:, [3, 0]]]), 1), axis=0)
    for _ in range(25): z = np.zeros_like(p); d = np.zeros(len(p)); np.add.at(z, u[:, 0], p[u[:, 1]]); np.add.at(z, u[:, 1], p[u[:, 0]]); np.add.at(d, u.reshape(-1), 1); p = p * .5 + z / d[:, None] * .5
    k = normals(p, f); p += k * np.maximum(0, ((v[ids] - p) * k).sum(1) + .05)[:, None]; p += k * .02; p[:, 1] = np.where(v[ids][:, 1] < lo + .1, lo - .09, p[:, 1]); return ['shoes', p, normals(p, f), W[ids], f, f, np.stack([p[:, 0], p[:, 2]], 1) * .7]

SMILE = {**{f'expression/units/caucasian/mouth-corner-puller': .75}, **{f'expression/units/caucasian/eye-{s}-slit': .25 for s in ('left', 'right')}, **{f'expression/units/caucasian/eyebrows-{s}-up': .25 for s in ('left', 'right')}}
CALM = {**{f'expression/units/caucasian/eyebrows-{s}-{k}': a for s in ('left', 'right') for k, a in (('inner-up', .35), ('up', .3))}, 'expression/units/caucasian/mouth-corner-puller': .3, 'neck/neck-scale-horiz-decr': .35, 'chin/chin-width-decr': .35, 'head/head-scale-horiz-decr': .15, 'nose/nose-scale-horiz-decr': .2, 'torso/torso-scale-horiz-decr': .45, 'torso/torso-vshape-decr': .4}
def woman(name, mac, face, height, hair, brow, outfit, gold=0, shoe=None):
    """Ev sahibi. hair None ise başörtülü."""
    base = {**macro(**mac, sex='female'), **CALM, **face}; v = morph(base); q = BF; suit, d1 = fit(v, f'proxies/outfit_{outfit}.pack', 'suit'); shoes, d2 = (fit(v, f'proxies/shoes_{shoe}.pack', 'shoes') if shoe else (slippers(v, q, None), [])); eyes, _ = fit(v, 'proxies/eyes_high-poly.pack', 'eyes'); eu = eyes[6][eyes[5]].mean(1); al = np.asarray(tex('eyes_brown.png').convert('RGBA'))[..., 3]; ok = al[np.clip((1 - eu[:, 1]) * 1024, 0, 1023).astype(int), np.clip(eu[:, 0] * 1024, 0, 1023).astype(int)] > 128; eyes[4], eyes[5] = eyes[4][ok], eyes[5][ok]
    fits = {'brow': f'proxies/eyebrows_{brow}.pack', 'lash': 'proxies/eyelashes_eyelashes02.pack'}; br, la = [fit(v, f, k)[0] for k, f in fits.items()]; hide = np.zeros(len(v), bool); hide[np.asarray(d1, int)] = hide[np.asarray(d2, int)] = True; vis = ~hide[q].all(1); n = normals(v, q); limb = sum(W[:, i] for i, b in enumerate(KEEP) if b.startswith(('upperarm', 'lowerarm', 'wrist', 'finger', 'upperleg', 'lowerleg', 'foot', 'toe')))[q].mean(1) > .5
    if hair is None: ny = v[KEEPJ('neck01')].mean(0)[1]; tr = sum(W[:, i] for i, b in enumerate(KEEP) if b.startswith(('spine', 'breast', 'clavicle', 'shoulder', 'upperarm'))); vis &= ~((tr[q].min(1) > .5) & (v[q][:, :, 1].mean(1) < ny + .1))   # kapalı giysinin altında kalan deri
    extra = [scarf(v, q)] if hair is None else [fit(v, f'proxies/hair_{hair}.pack', 'hair')[0]]
    if gold: extra.append(bangles(v, 'L', gold))
    if hair is None: extra.append(under(v, q))
    parts = [Part('skin', v, n, W, q[vis & ~limb], BU[vis & ~limb], BUV), Part('limb', v, n, W, q[vis & limb], BU[vis & limb], BUV)] + [Part(*p) for p in [eyes, br, la, suit, shoes] + extra]; ex = []
    for e in (BLINK, SMILE): z = morph({**base, **e}); ex.append({'skin': z, **{k: fit(z, f, k)[0][1] for k, f in fits.items()}})
    return write(name, v, parts, {'skin': v, 'brow': br[1], 'lash': la[1]}, ex, min(shoes[1][:, 1].min(), v[:13380, 1].min()), height)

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

def dye(src, out, col, size, gain=1.35, keep=0.):
    """Beyaz (_dye) dokuyu istenen renge boyar; saydamlık korunur."""
    a = np.asarray(tex(src).convert('RGBA').resize((size, size), Image.LANCZOS), float); l = a[..., :3].mean(2, keepdims=True) / 255; c = np.asarray(col) * (l ** gain * 1.1 + .06); Image.fromarray(np.clip(np.concatenate([c * 255, a[..., 3:]], 2), 0, 255).astype('u1')).save(f'{OUT}/{out}', optimize=True)

def cloth(src, out, size, *rules):
    """Kıyafeti yeniden renklendirir. kural: (x0, y0, x1, y1, renk, desen) — bölgenin ışık-gölgesi korunur."""
    a = np.asarray(tex(src).convert('RGB').resize((size, size), Image.LANCZOS), float) / 255; y, x = np.mgrid[:size, :size] / size
    for x0, y0, x1, y1, col, pat in rules:
        m = (x >= x0) & (x < x1) & (y >= y0) & (y < y1); l = a.max(2); ref = np.median(l[m]); t = np.clip(l / max(ref, .02), .45, 1.5)[..., None] ** .8; c = np.broadcast_to(np.asarray(col, float), a.shape) * t
        if pat == 'çiçek': c = floral(size, c)
        elif pat == 'örgü': c = c * (.92 + .1 * np.sin(x * size * .9) * np.sin(y * size * .45))[..., None]
        a = np.where(m[..., None], c, a)
    save(a * 255, out)

def floral(S, base, cells=26):
    """Küçük çiçekli basma desen."""
    o = base.copy(); r = np.random.default_rng(9); im = Image.new('RGBA', (S, S)); d = ImageDraw.Draw(im); g = S / cells
    for i in range(cells):
        for j in range(cells):
            cx, cy = (i + .5 + r.uniform(-.25, .25)) * g, (j + .5 + r.uniform(-.25, .25)) * g; R = g * r.uniform(.14, .24); col = [(236, 214, 190), (214, 120, 120), (240, 196, 120)][r.integers(3)]; a0 = r.uniform(0, 6)
            for k in range(2): b = a0 + 2 + k * 2; d.ellipse([cx + np.cos(b) * R * 1.9 - R * .45, cy + np.sin(b) * R * 1.9 - R * .45, cx + np.cos(b) * R * 1.9 + R * .45, cy + np.sin(b) * R * 1.9 + R * .45], fill=(104, 134, 92, 255))
            for k in range(5): b = a0 + k * 1.2566; d.ellipse([cx + np.cos(b) * R - R * .62, cy + np.sin(b) * R - R * .62, cx + np.cos(b) * R + R * .62, cy + np.sin(b) * R + R * .62], fill=col + (255,))
            d.ellipse([cx - R * .4, cy - R * .4, cx + R * .4, cy + R * .4], fill=(226, 168, 60, 255))
    f = np.asarray(im, float) / 255; return o * (1 - f[..., 3:]) + f[..., :3] * f[..., 3:] * (.8 + .2 * base.mean() / max(base.mean(), .01))

def suit(out, col, shirt):
    """Tulumu boyar, gömleğe örgü ve renk verir."""
    a = np.asarray(tex('outfit_male_worksuit01.jpg').convert('RGB'), float) / 255; S = a.shape[0]; lum = a @ [.3, .59, .11]; sat = a.max(2) - a.min(2); y, x = np.mgrid[:S, :S] / S; body = np.clip((sat - .12) / .12, 0, 1)[..., None]; white = ((x > .31) & (x < .69) & (y > .05) & (y < .34) & (lum > .8))[..., None]
    t = np.asarray(col)[None, None] * (lum[..., None] / .62) ** 1.25; o = a * (1 - body) + t * body; knit = .93 + .05 * np.sin(x * S * 1.6) * np.sin(y * S * 1.6) + .1 * (noise(S, S, [9, 40, 200]) - .5); o = np.where(white, np.asarray(shirt) * knit[..., None], o); save(o * 255, out)

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    a = human('usta', dict(age=.42, muscle=.72, weight=.66, height=.5, prop=.35), {'stomach/stomach-pregnant-incr': .22, 'nose/nose-hump-incr': .55, 'nose/nose-scale-depth-incr': .25, 'chin/chin-width-incr': .3, 'head/head-fat-incr': .25, 'neck/neck-scale-horiz-incr': .2}, 1.75, 'short02', 'eyebrow008', 'shoes02', True)
    thin = {f'armslegs/*-{x}-scale-horiz-decr': k for x, k in (('upperarm', .45), ('lowerarm', .35), ('upperleg', .4), ('lowerleg', .4))}   # çırak: kısa boylu, sıska
    b = human('cirak', dict(age=.02, muscle=.22, weight=.04, height=.42, prop=.4), {**thin, 'torso/torso-scale-horiz-decr': .55, 'torso/torso-scale-depth-decr': .4, 'torso/torso-muscle-pectoral-decr': .5, 'torso/torso-muscle-dorsi-decr': .6, 'armslegs/*-upperarm-shoulder-muscle-decr': .6, 'hip/hip-scale-horiz-decr': .35, 'neck/neck-scale-horiz-decr': .4, 'nose/nose-hump-incr': .2, 'head/head-oval': .5, 'cheek/*-cheek-bones-incr': .5, 'cheek/*-cheek-volume-decr': .8}, 1.62, 'short04', 'eyebrow001', 'shoes01', False)
    skin('skin_middleage_caucasian_male.jpg', a, 'skin_usta.jpg', [.93, .83, .76]); skin('skin_young_caucasian_male.jpg', b, 'skin_cirak.jpg', [.95, .88, .83])
    suit('suit_usta.jpg', [.13, .19, .32], [.47, .13, .1]); suit('suit_cirak.jpg', [.42, .27, .12], [.8, .78, .7]); save(tex('outfit_male_worksuit01_normal.jpg').convert('RGB'), 'suitn_usta.jpg')
    for i, who in (('02', 'usta'), ('01', 'cirak')): save(tex(f'outfit_shoes{i}.jpg').convert('RGB'), f'shoes_{who}.jpg')
    save(tex('eyes_brown.png').convert('RGB').resize((512, 512), Image.LANCZOS), 'eyes.jpg')
    for s, o, z in (('hair_short02', 'hair_usta', 1024), ('hair_short04', 'hair_cirak', 1024), ('eyebrows_eyebrow008', 'brow_usta', 512), ('eyebrows_eyebrow001', 'brow_cirak', 512), ('eyelashes_eyelashes01', 'lash', 512)): tex(s + '.png').convert('RGBA').resize((z, z), Image.LANCZOS).save(f'{OUT}/{o}.png', optimize=True)
    S = 1024; n = noise(S, S, [40, 130, 420]); y, x = np.mgrid[:S, :S]; save(np.array([196, 142, 62]) * (.72 + .5 * n)[..., None], 'glove.jpg')
    n = noise(512, 512, [256, 200]); y, x = np.mgrid[:512, :512] / 512; tw = .92 + .08 * np.sin((x * 512 + y * 512) * 1.6); seam = 1 - .35 * (np.abs((x * 6 + .5) % 1 - .5) < .012) * (y < .7); c = np.array([222, 150, 38]) * (.85 + .3 * n)[..., None] * (tw * seam)[..., None]; save(c, 'cap.jpg')
    H, X = 128, 1024; al = np.zeros((H * 10, X, 4)); fx = (np.arange(X) / X - .5) * .84; st = np.asarray(Image.fromarray((rng.random((16, 340)) * 255).astype('u1')).resize((X, H), Image.BICUBIC), float) / 255
    for s in range(10):   # satır s: uv.y s/10'dan başlar; görüntü üstten okunur
        fy = np.arange(H)[::-1, None] / H * .6 - .24; top = .19 - .62 * np.abs(fx) ** 1.35; bot = .035 - .42 * np.abs(fx) ** 1.5 + .03 * np.exp(-(fx / .03) ** 2); e = np.minimum(np.minimum(top - fy, fy - bot) / .05, (.36 - np.abs(fx)) / .07); sh = np.stack([np.roll(st[r], int((r - H / 2) * -.35)) if False else st[r] for r in range(H)]); al[(9 - s) * H:(10 - s) * H, :, 3] = np.clip((np.minimum(e, 1.3) - .45 + (sh - .5) * .8 - s * .07) * 5 + .5, 0, 1) * 255; al[(9 - s) * H:(10 - s) * H, :, :3] = np.array([44, 33, 26]) * (.45 + .06 * s + .45 * sh)[..., None]
    Image.fromarray(al.astype('u1')).save(f'{OUT}/fur.png', optimize=True)
    # Ev sahipleri: her biri ayrı yaş, yüz, saç ve kıyafet
    F, M, O = 'skin_young_caucasian_female.jpg', 'skin_middleage_caucasian_female.jpg', 'skin_old_caucasian_female.jpg'; shape = dict(height=.5, prop=.7)
    ladies = [
        ('elif', dict(age=0, muscle=.35, weight=.42, **shape), {'eyes/*-eye-scale-incr': .3, 'mouth/mouth-lowerlip-volume-incr': .4, 'mouth/mouth-upperlip-volume-incr': .3, 'cheek/*-cheek-bones-incr': .4}, 1.66, 'long01', 'eyebrow010', 'female_casualsuit01', 5, F, [.96, .87, .8], [.2, .12, .08]),
        ('pelin', dict(age=.12, muscle=.35, weight=.4, **shape), {'head/head-oval': .5, 'nose/nose-hump-incr': .25, 'eyes/*-eye-scale-incr': .15}, 1.7, 'toigo_curled_under_bob', 'eyebrow010', 'female_elegantsuit01', 0, F, [.97, .9, .84], [.5, .27, .13]),
        ('nermin', dict(age=.45, muscle=.35, weight=.56, **shape), {'head/head-round': .3, 'nose/nose-point-down': .3, 'cheek/*-cheek-volume-incr': .3}, 1.63, 'rehmanpolanski_hair_bun_brown', 'eyebrow011', 'toigo_female_suit', 0, M, [.95, .86, .79], [.17, .1, .07]),
        ('ayla', dict(age=.3, muscle=.35, weight=.52, **shape), {'head/head-invertedtriangular': .3, 'nose/nose-curve-concave': .3, 'mouth/mouth-scale-horiz-incr': .3}, 1.67, 'braid01', 'eyebrow010', 'toigo_dress_with_tiered_skirt', 2, M, [.97, .88, .82], [.3, .15, .09]),
        ('muzeyyen', dict(age=.78, muscle=.3, weight=.74, **shape), {'head/head-round': .5, 'cheek/*-cheek-volume-incr': .5, 'nose/nose-volume-incr': .3}, 1.58, None, 'eyebrow011', 'mindfront_kimono', 3, O, [.95, .87, .8], None)]
    for who, mac, face, h, hair, brow, fit_, gold, sk, tint, hc in ladies:
        ps = woman(who, mac, face, h, hair, brow, fit_, gold); skin(sk, ps, f'skin_{who}.jpg', tint); tex(f'eyebrows_{brow}.png').convert('RGBA').resize((512, 512), Image.LANCZOS).save(f'{OUT}/brow_{who}.png', optimize=True)
        if hair: dye(f'hair_{hair}_dye.png', f'hair_{who}.png', hc, 1024)
        nm = os.path.join(SRC, 'textures', f'outfit_{fit_}_normal.jpg')
        if os.path.exists(nm): save(Image.open(nm).convert('RGB').resize((1024, 1024), Image.LANCZOS), f'suitn_{who}.jpg')
        n = noise(256, 256, [90, 200]); save(np.asarray(dict(elif_=[196, 74, 92], pelin=[70, 80, 95], nermin=[120, 50, 55], ayla=[210, 160, 160], muzeyyen=[95, 70, 60])[who + ('_' if who == 'elif' else '')], float) * (.75 + .4 * n)[..., None], f'shoes_{who}.jpg')
    cloth('outfit_female_casualsuit01_solid.jpg', 'suit_elif.jpg', 1024, (0, 0, 1, .43, [.86, .8, .7], 'örgü'), (.72, .43, 1, 1, [.86, .8, .7], 'örgü'), (0, .43, .72, 1, [.2, .29, .42], None))
    save(tex('outfit_female_elegantsuit01.jpg').convert('RGB').resize((1024, 1024), Image.LANCZOS), 'suit_pelin.jpg'); save(tex('outfit_toigo_female_suit.png').convert('RGB').resize((1024, 1024), Image.LANCZOS), 'suit_nermin.jpg'); save(tex('outfit_toigo_dress_with_tiered_skirt.jpg').convert('RGB').resize((1024, 1024), Image.LANCZOS), 'suit_ayla.jpg')
    cloth('outfit_mindfront_kimono.jpg', 'suit_muzeyyen.jpg', 1024, (0, 0, 1, 1, [.36, .2, .27], None)); S = 512; save(floral(S, np.broadcast_to(np.array([.1, .32, .36]), (S, S, 3)) * (.94 + .08 * noise(S, S, [120, 250]))[..., None], 12) * 255, 'scarf_muzeyyen.jpg'); save(np.broadcast_to(np.array([214, 200, 178]), (16, 16, 3)), 'under.jpg'); save(np.broadcast_to(np.array([232, 172, 66]), (16, 16, 3)), 'gold.jpg')
