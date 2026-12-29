// Küçük yönlendirici, istek bağlamı, form/dosya okuma, güvenlik başlıkları.
import { readFileSync, readdirSync, statSync, createReadStream, writeFileSync, rmSync } from 'node:fs';
import { join, extname, relative } from 'node:path';
import { createHash, randomBytes } from 'node:crypto';
import { gzipSync } from 'node:zlib';
import { UPLOADS, get } from './db.js';
import { HttpError, safeNext } from './core.js';
import { sessionUser, COOKIE_AGE } from './auth.js';

const BASE = (process.env.BASE_URL || '').replace(/\/+$/, '');
const PROXY = process.env.TRUST_PROXY === '1';
const TYPES = { '.css': 'text/css; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.svg': 'image/svg+xml', '.png': 'image/png', '.jpg': 'image/jpeg', '.webp': 'image/webp', '.gif': 'image/gif', '.ico': 'image/x-icon', '.webmanifest': 'application/manifest+json' };

const routes = [];
const add = (method) => (path, ...fns) => {
  const keys = [];
  const re = new RegExp('^' + path.replace(/:(\w+)/g, (_, k) => { keys.push(k); return '([^/]+)'; }) + '$');
  routes.push({ method, re, keys, fns });
};
export const GET = add('GET'), POST = add('POST');

// ---- durağan dosyalar: açılışta belleğe alınır ----
const statics = new Map();
const PUB = new URL('../public/', import.meta.url);
const pubDir = decodeURIComponent(PUB.pathname).replace(/^\/([A-Za-z]:)/, '$1');
(function walk(dir) {
  for (const e of readdirSync(dir, { withFileTypes: true })) {
    const f = join(dir, e.name);
    if (e.isDirectory()) walk(f);
    else {
      const body = readFileSync(f);
      statics.set('/s/' + relative(pubDir, f).replaceAll('\\', '/'), { body, gz: /\.(css|js|svg)$/.test(f) ? gzipSync(body) : null, type: TYPES[extname(f)] || 'application/octet-stream', tag: createHash('sha1').update(body).digest('hex').slice(0, 10) });
    }
  }
})(pubDir);
// Tarayıcı ve telefonların kökte aradığı simgeler
for (const [yol, f] of [['/favicon.ico', 'favicon.ico'], ['/apple-touch-icon.png', 'simge-180.png']]) if (statics.has('/s/' + f)) statics.set(yol, statics.get('/s/' + f));
export const asset = (p) => `/s/${p}?v=${statics.get('/s/' + p)?.tag || 0}`;

/** public/ altındaki dosyaların adları. */
export const assets = () => [...statics.keys()].filter((k) => k.startsWith('/s/')).map((k) => k.slice(3));

function send(req, res, status, type, body, headers = {}) {
  let buf = Buffer.isBuffer(body) ? body : Buffer.from(body);
  if (!Buffer.isBuffer(body) && buf.length > 1200 && /\bgzip\b/.test(req.headers['accept-encoding'] || '')) {
    buf = gzipSync(buf); headers['content-encoding'] = 'gzip';
  }
  res.writeHead(status, { 'content-type': type, 'content-length': buf.length, vary: 'Accept-Encoding, Cookie', ...headers });
  res.end(req.method === 'HEAD' ? undefined : buf);
}

const CSP = [
  "default-src 'self'", "script-src 'self'", "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com", 'font-src https://fonts.gstatic.com',
  "img-src 'self' data: blob: https://i.ytimg.com", 'frame-src https://www.youtube-nocookie.com', "connect-src 'self'",
  "object-src 'none'", "base-uri 'none'", "form-action 'self'", "frame-ancestors 'none'",
].join('; ');

async function readBody(req) {
  const max = 9 * 1024 * 1024;
  if (Number(req.headers['content-length'] || 0) > max) throw new HttpError(413, 'Dosya çok büyük. En fazla 8 MB yükleyebilirsin.');
  const chunks = [];
  let n = 0;
  for await (const c of req) {
    if ((n += c.length) > max) throw new HttpError(413, 'Dosya çok büyük. En fazla 8 MB yükleyebilirsin.');
    chunks.push(c);
  }
  const type = req.headers['content-type'] || '';
  const buf = Buffer.concat(chunks);
  if (type.startsWith('application/x-www-form-urlencoded')) return new URLSearchParams(buf.toString('utf8'));
  if (type.startsWith('multipart/form-data')) {
    try { return await new Response(buf, { headers: { 'content-type': type } }).formData(); } catch { throw new HttpError(400, 'Form okunamadı.'); }
  }
  return new URLSearchParams();
}

const MAGIC = [
  ['.jpg', (b) => b[0] === 0xff && b[1] === 0xd8 && b[2] === 0xff], ['.png', (b) => b.subarray(0, 8).equals(Buffer.from('89504e470d0a1a0a', 'hex'))],
  ['.gif', (b) => /^GIF8[79]a/.test(b.subarray(0, 6).toString('latin1'))],
  ['.webp', (b) => b.subarray(0, 4).toString('latin1') === 'RIFF' && b.subarray(8, 12).toString('latin1') === 'WEBP'],
];
/** Yüklenen görseli içeriğine bakarak doğrular, rastgele adla kaydeder, adresini döndürür. Dosya yoksa ''. */
export async function saveImage(file) {
  if (!file || typeof file === 'string' || !file.size) return '';
  if (file.size > 8 * 1024 * 1024) throw new HttpError(413, 'Görsel en fazla 8 MB olabilir.');
  const buf = Buffer.from(await file.arrayBuffer());
  const kind = MAGIC.find(([, ok]) => ok(buf));
  if (!kind) throw new HttpError(400, 'Yalnızca JPG, PNG, WebP ya da GIF yükleyebilirsin.');
  const name = randomBytes(12).toString('hex') + kind[0];
  writeFileSync(join(UPLOADS, name), buf);
  return `/yukleme/${name}`;
}
export const dropImage = (url) => { const m = String(url || '').match(/^\/yukleme\/([a-f0-9]{24}\.\w+)$/); if (m) rmSync(join(UPLOADS, m[1]), { force: true }); };

const cookies = (req) => Object.fromEntries((req.headers.cookie || '').split(/;\s*/).filter(Boolean).map((c) => { const i = c.indexOf('='); return [c.slice(0, i), c.slice(i + 1)]; }));

export class Ctx {
  constructor(req, res) {
    this.req = req; this.res = res; this.setCookies = [];
    const xf = PROXY ? req.headers : {};
    this.secure = BASE ? BASE.startsWith('https:') : (xf['x-forwarded-proto'] || '').split(',')[0].trim() === 'https';
    this.origin = BASE || `${this.secure ? 'https' : 'http'}://${req.headers.host || 'localhost'}`;
    this.url = new URL(req.url, 'http://x');
    this.path = this.url.pathname;
    this.q = this.url.searchParams;
    this.ip = (PROXY && xf['x-forwarded-for']?.split(',').pop().trim()) || req.socket.remoteAddress || '';
    this.cookies = cookies(req);
    this.token = this.cookies.zr_oturum;
    this.user = sessionUser(this.token);
    this.json = (req.headers.accept || '').includes('application/json');
    try { this.flash = this.cookies.zr_mesaj ? decodeURIComponent(this.cookies.zr_mesaj) : ''; } catch { this.flash = ''; }
  }
  cookie(name, value, age) {
    this.setCookies.push(`${name}=${value}; Path=/; HttpOnly; SameSite=Lax; Max-Age=${age}${this.secure ? '; Secure' : ''}`);
  }
  login(token) { this.cookie('zr_oturum', token, COOKIE_AGE); }
  logout() { this.cookie('zr_oturum', '', 0); }
  /** Formdan kırpılmış metin alanı. */
  s(name, max = 200) {
    const v = this.body?.get(name);
    return typeof v === 'string' ? v.replace(/\r\n?/g, '\n').replace(/[\u0000\u202A-\u202E\u2066-\u2069]/g, '').trim().slice(0, max) : '';
  }
  n(name) { const v = Number(this.body?.get(name)); return Number.isSafeInteger(v) && v > 0 ? v : 0; }
  id() { const v = Number(this.params.id); if (!Number.isSafeInteger(v) || v < 1) throw new HttpError(404, 'Sayfa bulunamadı.'); return v; }
  pageNo(name = 'sayfa') { return Math.min(5000, Math.max(1, Math.floor(Number(this.q.get(name))) || 1)); }
  back(fallback = '/') { return safeNext(this.s('next', 300), fallback); }
  /** Formun gönderildiği sayfa: girişten sonra oraya dönülür. */
  from() {
    try { const u = new URL(this.req.headers.referer); return u.host === this.req.headers.host || u.origin === this.origin ? safeNext(u.pathname + u.search) : '/'; } catch { return '/'; }
  }
  /** Metin kaydedildi: app.js tarayıcıdaki taslağı ancak bunu görünce siler. */
  saved() { this.setCookies.push(`zr_tamam=1; Path=/; SameSite=Lax; Max-Age=60${this.secure ? '; Secure' : ''}`); }
  need() {
    if (this.user) return this.user;
    const e = new HttpError(401, 'Bunun için giriş yapmalısın.');
    e.next = this.req.method === 'GET' ? this.path + this.url.search : this.back(this.from());
    throw e;
  }
  staff() { if (!this.need().staff) throw new HttpError(403, 'Bu bölüm yalnızca yöneticilere açık.'); return this.user; }
  admin() { if (!this.need().admin) throw new HttpError(403, 'Bu işlemi yalnızca yönetici yapabilir.'); return this.user; }
  headers(extra = {}) { return { ...(this.setCookies.length ? { 'set-cookie': this.setCookies } : {}), ...extra }; }
  html(body, status = 200) {
    if (this.flash) this.cookie('zr_mesaj', '', 0);
    send(this.req, this.res, status, 'text/html; charset=utf-8', '<!doctype html>' + body, this.headers({ 'cache-control': 'private, no-store', 'content-security-policy': CSP }));
  }
  send(type, body, extra = {}) { send(this.req, this.res, 200, type, body, this.headers(extra)); }
  ok(obj) { send(this.req, this.res, 200, 'application/json; charset=utf-8', JSON.stringify(obj), this.headers({ 'cache-control': 'no-store' })); }
  go(to, message) {
    if (message) this.cookie('zr_mesaj', encodeURIComponent(message), 30);
    this.res.writeHead(303, this.headers({ location: to.replace(/[^\x21-\x7e]/gu, encodeURIComponent), 'cache-control': 'no-store' }));
    this.res.end();
  }
}

function sameOrigin(req, ctx) {
  const o = req.headers.origin;
  if (o && o !== 'null') return o === ctx.origin || (() => { try { return new URL(o).host === req.headers.host; } catch { return false; } })();
  return ['same-origin', 'none'].includes(req.headers['sec-fetch-site']);
}

export async function handle(req, res, onError) {
  res.setHeader('x-content-type-options', 'nosniff');
  res.setHeader('referrer-policy', 'strict-origin-when-cross-origin');
  res.setHeader('permissions-policy', 'camera=(), microphone=(), geolocation=()');
  let ctx;
  try {
    const path = req.url.split('?')[0];
    const f = statics.get(path);
    if (f) {
      if (req.headers['if-none-match'] === `"${f.tag}"`) { res.writeHead(304); return res.end(); }
      const gz = f.gz && /\bgzip\b/.test(req.headers['accept-encoding'] || '');
      return send(req, res, 200, f.type, gz ? f.gz : f.body, { etag: `"${f.tag}"`, 'cache-control': req.url.includes('?v=') ? 'public, max-age=31536000, immutable' : 'public, max-age=3600', ...(gz ? { 'content-encoding': 'gzip' } : {}) });
    }
    const up = path.match(/^\/yukleme\/([a-f0-9]{24}(\.\w+))$/);
    if (up) {
      const file = join(UPLOADS, up[1]);
      let size;
      try { size = statSync(file).size; } catch { res.writeHead(404); return res.end(); }
      res.writeHead(200, { 'content-type': TYPES[up[2]] || 'application/octet-stream', 'content-length': size, 'cache-control': 'public, max-age=31536000, immutable', 'content-security-policy': "default-src 'none'" });
      return req.method === 'HEAD' ? res.end() : createReadStream(file).on('error', () => res.destroy()).pipe(res);
    }
    ctx = new Ctx(req, res);
    const method = req.method === 'HEAD' ? 'GET' : req.method;
    let known = false;
    for (const r of routes) {
      const m = ctx.path.match(r.re);
      if (!m) continue;
      known = true;
      if (r.method !== method) continue;
      ctx.params = Object.fromEntries(r.keys.map((k, i) => { try { return [k, decodeURIComponent(m[i + 1])]; } catch { return [k, '']; } }));
      if (method === 'POST') {
        // CSRF: yalnızca kendi sayfalarımızdan gelen formlar kabul edilir.
        if (!sameOrigin(req, ctx)) throw new HttpError(403, 'İstek bu siteden gelmedi. Sayfayı yenileyip tekrar dene.');
        ctx.body = await readBody(req);
      }
      for (const fn of r.fns) await fn(ctx);
      return;
    }
    if (!known && method === 'GET' && /.\/$/.test(ctx.path)) { res.writeHead(301, { location: '/' + ctx.path.replace(/^\/+|\/+$/g, '') + ctx.url.search }); return res.end(); }
    throw new HttpError(known ? 405 : 404, 'Aradığın sayfa burada değil.');
  } catch (e) {
    if (!(e instanceof HttpError)) console.error(new Date().toISOString(), req.method, req.url, e);
    if (res.headersSent) return res.destroy();
    onError(ctx, e instanceof HttpError ? e : new HttpError(500, 'Bizim tarafta bir şey ters gitti. Biraz sonra tekrar dene.'));
  }
}
export const unread = (u) => (u ? get('SELECT COUNT(*) n FROM notifs WHERE user_id=? AND seen=0', u.id).n : 0);
