"""Doğal ses modelini (ZONOS3-Mini web/ klasörü) sitenin indirdiği küçük biçime çevirir.

Kullanım: ses_kucult.py <web klasörü: backbone/ ve zac/> <çıktı klasörü>

- Uzman matrisleri (q4) kayıpsız: sıfır ölçekli bloklar yazılmaz, ölçekler f16.
- Ses kodu tabloları 8 boyutlu çarpanlarından yeniden hesaplanır.
- Kalan matrisler satır başına adımla yuvarlanır (adım x satırın etkin değeri). Adımlar,
  her parçanın sese etkisi ayrı ayrı ölçülerek seçildi; dikkat ve GDN katmanları kayıpsızdır.
Dosyalar gzip; tarayıcı kendi açıcısıyla açar (tool/dogal_yukle.ts).
"""
import json, os, re, sys, zlib
import numpy as np

ADIM = [  # None: kayıpsız
    (r'embd_all', 1 / 7), (r'output\.weight', 1 / 5),
    (r'blk\.\d+\.(attn_|gdn_)', None), (r'blk\.', 1 / 40),
    (r'sem_head|stage\.4', 1 / 16), (r'stage|head', 1 / 20),
]
DOSYA = 90 << 20  # açılmış boyut sınırı


def oku(kok, ad):
    m = json.load(open(f'{kok}/{ad}/manifest.json'))
    harita = [np.memmap(f'{kok}/{ad}/{s}', np.uint8, 'r') for s in m['shards']]
    al = lambda t, k: np.array(harita[t['shard']][t[k + 'offset']:t[k + 'offset'] + t[k + 'nbytes']])
    for n, t in m['tensors'].items():
        yield m, n, t, al(t, ''), al(t, 'scales_').view(np.float32) if 'scales_offset' in t else None


def duzlem(a):
    b = np.ascontiguousarray(a).view(np.uint8).reshape(-1, a.itemsize)
    return b.T.tobytes()


def yuvarla(x, adim):
    s = np.maximum(np.sqrt((x ** 2).mean(1)) * adim, np.abs(x).max(1) / 127).astype(np.float32)
    s[s == 0] = 1
    return np.rint(x / s[:, None]).clip(-127, 127).astype(np.int8), s


def adim(n):
    return next((a for r, a in ADIM if re.match(r, n)), 1 / 40)


def kodla(ad, n, t, ham, olcek):
    """(tür, baytlar, ek bilgi, tarayıcıda oluşacak ham, ölçek)"""
    if t['dtype'] == 'q4':
        h = olcek.astype(np.float16)
        assert (h.astype(np.float32) == olcek).all()
        dolu = olcek != 0
        kod = ham.reshape(-1, 16)[dolu]
        geri = np.zeros((dolu.size, 16), np.uint8)
        geri[dolu] = kod
        return 'q4', np.packbits(dolu, bitorder='little').tobytes() + duzlem(h[dolu]) + kod.tobytes(), {'dolu': int(dolu.sum())}, geri.reshape(-1), np.where(dolu, olcek, 0).astype(np.float32)
    if n in ('res.tables', 'sem.table'):
        x = ham.view(np.float16).astype(np.float32).reshape(-1, 4096, t['shape'][0])
        U, V = [], []
        for k in x:
            w, v = np.linalg.eigh(k.T.astype(np.float64) @ k)
            v = v[:, -8:]
            U.append((k @ v).astype(np.float32)); V.append(v.T.astype(np.float32))
        U, V = np.stack(U), np.stack(V)
        y = np.einsum('nkr,nrd->nkd', U, V).astype(np.float16)
        assert np.abs(y - x).max() < 0.01, (n, np.abs(y - x).max())
        return 'carpim', U.tobytes() + V.tobytes(), {'n': len(x)}, y.view(np.uint8).reshape(-1), None
    buyuk = len(t['shape']) == 2 and t['nbytes'] > 100_000 and not t.get('host')
    if t['dtype'] == 'q8' or (t['dtype'] == 'f16' and buyuk):
        if t['dtype'] == 'q8' and adim(n) is None:
            h = olcek.astype(np.float16)
            assert (h.astype(np.float32) == olcek).all()
            return 'q8', duzlem(h) + ham.tobytes(), {}, ham, olcek
        c = t['shape'][0]
        x = ham.view(np.int8).reshape(-1, 32) * olcek[:, None] if t['dtype'] == 'q8' else ham.view(np.float16).astype(np.float32)
        kod, s = yuvarla(x.reshape(-1, c), adim(n))
        veri = duzlem(s) + kod.tobytes()
        if t['dtype'] == 'q8':
            return 'satir', veri, {}, kod.view(np.uint8).reshape(-1), np.repeat(s, c // 32)
        return 'satir', veri, {}, (kod * s[:, None]).astype(np.float16).view(np.uint8).reshape(-1), None
    return 'ham', ham.tobytes(), {}, ham, None


def main(kok, cikti):
    os.makedirs(cikti, exist_ok=True)
    dizin, toplam = {}, 0
    for ad in ('backbone', 'zac'):
        dosyalar, liste, tampon = [], [], b''

        def yaz():
            nonlocal tampon, liste, toplam
            z = zlib.compressobj(9, zlib.DEFLATED, 31, 9)
            b = z.compress(tampon) + z.flush()
            isim = f'{ad}-{len(dosyalar)}.gz'
            open(f'{cikti}/{isim}', 'wb').write(b)
            dosyalar.append({'ad': isim, 'boyut': len(b), 'acik': len(tampon), 'parca': liste})
            toplam += len(b)
            tampon, liste = b'', []

        for m, n, t, ham, olcek in oku(kok, ad):
            tur, veri, ek, _, _ = kodla(ad, n, t, ham, olcek)
            if tampon and len(tampon) + len(veri) > DOSYA:
                yaz()
            liste.append({'ad': n, 'tur': tur, 'dtype': t['dtype'], 'shape': t['shape'], 'yer': len(tampon), 'boy': len(veri), **ek, **({'host': True} if t.get('host') else {})})
            tampon += veri + b'\0' * (-len(veri) % 4)
        yaz()
        dizin[ad] = {'meta': m['meta'], 'dosyalar': dosyalar}
        print(ad, [round(d['boyut'] / 1e6, 1) for d in dosyalar])
    json.dump(dizin, open(f'{cikti}/dizin.json', 'w'), separators=(',', ':'))
    print('toplam MB', round(toplam / 1e6, 1))


if __name__ == '__main__':
    main(*sys.argv[1:])
