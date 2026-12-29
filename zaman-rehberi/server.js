import http from 'node:http';
import { existsSync } from 'node:fs';
import { spawn } from 'node:child_process';

process.chdir(import.meta.dirname);
if (existsSync('.env')) process.loadEnvFile('.env');

// Modüller .env okunduktan sonra yüklenir.
const { seed } = await import('./lib/seed.js');
const { handle } = await import('./lib/http.js');
const { run, set, db, backup, checkpoint } = await import('./lib/db.js');
const { h, MIN, HOUR } = await import('./lib/core.js');
const { layout } = await import('./lib/ui.js');
const { clearExpired, sessionUser } = await import('./lib/auth.js');
const { syncChannel } = await import('./lib/youtube.js');
seed();
await import('./routes/public.js');
await import('./routes/community.js');
await import('./routes/tools.js');
await import('./routes/uygulama.js');
const { setupCode } = await import('./routes/account.js');
const { announce } = await import('./routes/admin.js');

function onError(ctx, e) {
  if (!ctx) return;
  if (ctx.json) { ctx.res.writeHead(e.status, { 'content-type': 'application/json; charset=utf-8' }); return ctx.res.end(JSON.stringify({ error: e.message })); }
  if (e.status === 401) return ctx.go(`/giris?next=${encodeURIComponent(e.next || '/')}`, e.message);
  const title = e.status === 404 ? 'Bu dosya kayıp' : e.status === 429 ? 'Biraz yavaşlayalım' : e.status >= 500 ? 'Bir şey ters gitti' : 'Bu olmadı';
  ctx.html(layout(ctx, { title, noindex: true }, h`<div class="empty tall"><h1>${title}</h1><p>${e.message}</p><p class="cta"><a class="btn btn-y" href="/">Ana sayfaya dön</a><a class="btn btn-o" href="/ara">Sitede ara</a></p></div>`), e.status);
}

// "Çevrimiçi" bilgisi: üye başına dakikada en çok bir yazma.
const seen = new Map();
const touch = (req) => {
  const t = (req.headers.cookie || '').match(/(?:^|;\s*)zr_oturum=([\w-]+)/)?.[1], now = Date.now();
  if (!t || req.url.startsWith('/s/') || seen.get(t) > now - MIN) return;
  if (seen.size > 10000) seen.clear();
  seen.set(t, now);
  const u = sessionUser(t);
  if (u) run('UPDATE users SET last_seen=? WHERE id=?', now, u.id);
};
const server = http.createServer((req, res) => { touch(req); handle(req, res, onError); });
server.requestTimeout = 60_000;

const job = (fn, every) => { const f = async () => { try { await fn(); } catch (e) { console.error('Görev hatası:', e.message); } }; setInterval(f, every).unref(); return f; };
job(announce, MIN)();
job(clearExpired, HOUR)();
job(checkpoint, MIN);
job(() => backup(), 24 * HOUR)();
job(async () => { if (set('auto_sync') === '1') { await syncChannel({ publish: true }); announce(); } }, HOUR)();

const port = Number(process.env.PORT ?? 3000), host = process.env.HOST || '127.0.0.1';
server.on('error', (e) => { console.error(e.code === 'EADDRINUSE' ? `${port} numaralı kapı dolu. Site zaten açık olabilir: http://localhost:${port}` : e.message); process.exit(1); });
server.listen(port, host, () => {
  const p = server.address().port, base = process.env.BASE_URL || `http://localhost:${p}`, code = setupCode();
  const url = code ? `${base}/kurulum?kod=${code}` : base;
  console.log(`\n  Zaman Rehberi çalışıyor: ${base}`);
  if (code) console.log(`  İlk kurulum için bu adresi aç: ${url}`);
  console.log('  Kapatmak için bu pencerede Ctrl+C.\n');
  if (process.argv.includes('--ac') && process.platform === 'win32') spawn('rundll32.exe', ['url.dll,FileProtocolHandler', url], { detached: true, stdio: 'ignore' }).unref();
});
const bye = () => { server.close(() => { db.close(); process.exit(0); }); server.closeIdleConnections(); setTimeout(() => process.exit(0), 3000).unref(); };
process.on('SIGINT', bye); process.on('SIGTERM', bye);
