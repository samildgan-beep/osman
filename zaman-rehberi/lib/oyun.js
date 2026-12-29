// Bekle ve Gör oyununun üyeye bağlı kaydı: kaç adım geçti, toplam ne kadar bekledi.
import { get, run } from './db.js';
import { HttpError } from './core.js';

export const ADIM = 60;
/** Adım n, n dakikadır. İlk k adımı geçmek için en az bu kadar saniye beklenmiş olmalı. */
const enAz = (k) => (k * (k + 1)) / 2 * 60;

export const oyunOf = (id) => get('SELECT adim,saniye,his,updated FROM oyun WHERE user_id=?', id);
/** Üyenin kaldığı yer, okunur biçimde. Kayıt yoksa ''. */
export const oyunText = (r) => (!r || r.adim == null ? '' : r.adim >= ADIM ? `${ADIM} adım tamam` : `${r.adim + 1}. adımda`);

/** İlerleme yalnızca artar: iki cihazdan gelen kayıtların ileride olanı kalır, bekleme süreleri toplanır. */
export function oyunYaz(id, { adim, saniye, his }) {
  if (![adim, saniye].every(Number.isSafeInteger) || adim < 0 || adim > ADIM || saniye < 0 || saniye > 400000) throw new HttpError(422, 'Oyun kaydı okunamadı.');
  const r = oyunOf(id), a = Math.max(adim, r?.adim || 0), s = Math.min((r?.saniye || 0) + saniye, 1e9);
  if (s < enAz(a)) throw new HttpError(422, 'Bu adım için beklenen süre eksik.');
  const h = his.filter((v) => Number.isSafeInteger(v) && v >= 6 && v <= 180).slice(-12).join(',') || r?.his || '';
  run('INSERT INTO oyun(user_id,adim,saniye,his,updated) VALUES(?,?,?,?,?) ON CONFLICT(user_id) DO UPDATE SET adim=excluded.adim,saniye=excluded.saniye,his=excluded.his,updated=excluded.updated', id, a, s, h, Date.now());
  return { adim: a, saniye: s };
}
