// Ortak yardımcılar: güvenli HTML şablonu, tarih/sayı biçimleri, slug, hata sınıfı.

export class Raw {
  constructor(s) { this.s = s; }
  toString() { return this.s; }
}
export const raw = (s) => new Raw(String(s ?? ''));

const MAP = { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' };
export const esc = (s) => String(s ?? '').replace(/[&<>"']/g, (c) => MAP[c]);

const show = (v) => {
  if (v === null || v === undefined || v === false || v === true) return '';
  if (Array.isArray(v)) return v.map(show).join('');
  return v instanceof Raw ? v.s : esc(v);
};
// Şablona giren her değer kaçışlanır; yalnız Raw olanlar olduğu gibi basılır.
export const h = (parts, ...vals) =>
  new Raw(parts.reduce((out, p, i) => out + p + (i < vals.length ? show(vals[i]) : ''), ''));

export class HttpError extends Error {
  constructor(status, message) { super(message); this.status = status; }
}

export const TZ = 'Europe/Istanbul';
const dtf = (o) => new Intl.DateTimeFormat('tr-TR', { timeZone: TZ, ...o });
const F = {
  date: dtf({ day: 'numeric', month: 'long', year: 'numeric' }),
  short: dtf({ day: 'numeric', month: 'short' }),
  full: dtf({ weekday: 'long', day: 'numeric', month: 'long', hour: '2-digit', minute: '2-digit' }),
  time: dtf({ hour: '2-digit', minute: '2-digit' }),
  month: dtf({ month: 'long', year: 'numeric' }),
};
export const fmt = (kind, ms) => (ms ? F[kind].format(new Date(ms)) : '');
export const num = (n) => Number(n || 0).toLocaleString('tr-TR');

export const MIN = 60_000, HOUR = 60 * MIN, DAY = 24 * HOUR;

export function ago(ms, now = Date.now()) {
  const d = now - ms;
  if (d < MIN) return 'az önce';
  if (d < HOUR) return `${Math.floor(d / MIN)} dk önce`;
  if (d < DAY) return `${Math.floor(d / HOUR)} sa önce`;
  if (d < 7 * DAY) return `${Math.floor(d / DAY)} gün önce`;
  return fmt('date', ms);
}

// Türkiye saatiyle gün anahtarı (YYYY-MM-DD). Türkiye yıl boyunca UTC+3 kullanır.
const OFFSET = 3 * HOUR;
export const dayKey = (ms = Date.now()) => new Date(ms + OFFSET).toISOString().slice(0, 10);
export const toLocalInput = (ms) => (ms ? new Date(ms + OFFSET).toISOString().slice(0, 16) : '');
export const fromLocalInput = (s) => {
  if (!/^\d{4}-\d\d-\d\dT\d\d:\d\d/.test(s || '')) return null;
  const t = Date.parse(s.slice(0, 16) + ':00+03:00');
  return Number.isFinite(t) ? t : null;
};
export const weekStart = (ms = Date.now()) => {
  const d = new Date(ms + OFFSET);
  const back = (d.getUTCDay() + 6) % 7;
  return Date.UTC(d.getUTCFullYear(), d.getUTCMonth(), d.getUTCDate() - back) - OFFSET;
};

const FOLD = { ı: 'i', ğ: 'g', ü: 'u', ş: 's', ö: 'o', ç: 'c', â: 'a', î: 'i', û: 'u' };
export const fold = (s) =>
  String(s ?? '').toLocaleLowerCase('tr-TR').replace(/[ığüşöçâîû]/g, (c) => FOLD[c]);
export const slugify = (s) =>
  fold(s).replace(/['’]/g, '').replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, 80).replace(/-+$/, '') || 'icerik';

export const clip = (s, n) => {
  const t = String(s ?? '').replace(/\s+/g, ' ').trim();
  if (t.length <= n) return t;
  const cut = t.slice(0, n);
  return cut.slice(0, Math.max(cut.lastIndexOf(' '), n * 0.6)).trimEnd() + '…';
};
export const minutesToRead = (s) => Math.max(1, Math.round(String(s || '').split(/\s+/).length / 150));
export const clock = (sec) => {
  if (!sec) return '';
  const hh = Math.floor(sec / 3600), mm = Math.floor((sec % 3600) / 60), ss = String(sec % 60).padStart(2, '0');
  return hh ? `${hh}:${String(mm).padStart(2, '0')}:${ss}` : `${mm}:${ss}`;
};
export const mins = (m) => {
  m = Math.round(m || 0);
  if (m < 60) return `${m} dk`;
  return m % 60 ? `${num(Math.floor(m / 60))} sa ${m % 60} dk` : `${num(m / 60)} sa`;
};

export const safeNext = (s, fallback = '/') =>
  typeof s === 'string' && /^\/(?![\/\\])[^\s\\]*$/.test(s) ? s : fallback;

export const httpUrl = (s) => {
  try {
    const u = new URL(String(s || '').trim());
    return u.protocol === 'https:' || u.protocol === 'http:' ? u.href : '';
  } catch { return ''; }
};
