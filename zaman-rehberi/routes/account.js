// Kurulum, kayıt, giriş, şifre yenileme, ayarlar, veri indirme, hesap silme.
import { readFileSync, writeFileSync, existsSync, rmSync } from 'node:fs';
import { join } from 'node:path';
import { randomBytes, timingSafeEqual } from 'node:crypto';
import { GET, POST, saveImage, dropImage } from '../lib/http.js';
import { DATA, all, get, run, set, val, tx, hasAdmin } from '../lib/db.js';
import { h, HttpError, safeNext, httpUrl, HOUR, MIN } from '../lib/core.js';
import { hashPassword, checkPassword, createSession, endSession, endAllSessions, createReset, resetUser, createVerify, verifyRow, limit, clearLimit, validName, validUsername, validEmail, validPassword } from '../lib/auth.js';
import { sendMail, mailReady } from '../lib/mail.js';
import { welcomePost } from '../lib/seed.js';
import { deleteThread, deleteComment, notify } from './community.js';
import * as ui from '../lib/ui.js';

const { layout, field, errorBox } = ui;
const card = (title, inner, foot) => h`<div class="auth"><div class="auth-c"><h1>${title}</h1>${inner}${foot ? h`<p class="meta">${foot}</p>` : ''}</div></div>`;

// ---- ilk kurulum ----
const CODE = join(DATA, 'kurulum-kodu.txt');
export function setupCode() {
  if (hasAdmin()) { rmSync(CODE, { force: true }); return ''; }
  if (!existsSync(CODE)) writeFileSync(CODE, randomBytes(9).toString('base64url'));
  return readFileSync(CODE, 'utf8').trim();
}
const codeOk = (c) => { const real = Buffer.from(setupCode()), got = Buffer.from(String(c || '')); return real.length > 0 && real.length === got.length && timingSafeEqual(real, got); };

const people = (v = {}) => h`${field('Adın', 'name', v.name, { required: true, max: 50, auto: 'name' })}${field('Kullanıcı adı', 'username', v.username, { required: true, max: 20, min: 3, auto: 'username', pattern: '[a-z0-9_]{3,20}', hint: 'Küçük harf, rakam ve alt çizgi. Örnek: zaman_dedektifi' })}${field('E-posta', 'email', v.email, { type: 'email', required: true, max: 200, auto: 'email', hint: 'Başka üyelere gösterilmez.' })}${field('Şifre', 'password', '', { type: 'password', required: true, min: 8, max: 200, auto: 'new-password', hint: 'En az 8 karakter.' })}`;
function readPerson(ctx) {
  const v = { name: ctx.s('name', 50), username: ctx.s('username', 20).toLowerCase(), email: ctx.s('email', 200).toLowerCase(), password: String(ctx.body.get('password') || '') };
  v.error = !validName(v.name) ? 'Adını en az 2 karakterle yaz.' : !validUsername(v.username) ? 'Bu kullanıcı adı kullanılamıyor. 3–20 karakter; küçük harf, rakam ve alt çizgi olmalı.'
    : !validEmail(v.email) ? 'E-posta adresini kontrol et.' : !validPassword(v.password) ? 'Şifre en az 8 karakter olmalı.'
    : get('SELECT 1 FROM users WHERE username=?', v.username) ? 'Bu kullanıcı adı alınmış. Başka bir tane dene.' : get('SELECT 1 FROM users WHERE email=?', v.email) ? 'Bu e-posta ile bir hesap var. Giriş yapmayı dene.' : '';
  return v;
}
async function insertUser(v, role, status) {
  const pass = await hashPassword(v.password), now = Date.now();
  try {
    return Number(run('INSERT INTO users(email,username,name,pass,role,status,created,last_seen) VALUES(?,?,?,?,?,?,?,?)', v.email, v.username, v.name, pass, role, status, now, now).lastInsertRowid);
  } catch { throw new HttpError(409, 'Bu e-posta ya da kullanıcı adı az önce alındı.'); }
}

const setupPage = (ctx, v, code) => layout(ctx, { title: 'Kurulum', noindex: true }, card('Sitenin yöneticisi sen ol', h`<p>Bu hesap bütün siteyi yönetir. Bu sayfa yalnızca bir kez açılır.</p>${errorBox(v.error)}<form class="form" method="post" action="/kurulum"><input type="hidden" name="kod" value="${code}">${people(v)}<button class="btn btn-y">Yönetici hesabını oluştur</button></form>`));
GET('/kurulum', (ctx) => {
  if (hasAdmin()) return ctx.go('/giris', 'Site zaten kurulmuş.');
  if (!codeOk(ctx.q.get('kod'))) throw new HttpError(403, 'Kurulum kodu eksik ya da yanlış. Siteyi başlattığın pencerede yazan adresi aç.');
  ctx.html(setupPage(ctx, {}, ctx.q.get('kod')));
});
POST('/kurulum', async (ctx) => {
  limit(`kurulum:${ctx.ip}`, 20, 15 * MIN);
  if (hasAdmin() || !codeOk(ctx.s('kod'))) throw new HttpError(403, 'Kurulum kodu geçersiz ya da site zaten kurulmuş.');
  const v = readPerson(ctx);
  if (v.error) return ctx.html(setupPage(ctx, v, ctx.s('kod')), 422);
  const id = await insertUser(v, 'admin', 'aktif');
  tx(() => { welcomePost(id); run('UPDATE articles SET author_id=? WHERE author_id IS NULL', id); });
  setupCode();
  ctx.login(createSession(id));
  ctx.go('/panel', 'Hoş geldin. Site artık senin.');
});

// ---- e-posta doğrulama (yalnızca e-posta gönderimi açıksa) ----
const sendVerify = (ctx, u, email) => { if (mailReady()) sendMail(email, `${set('site_name')}: e-postanı doğrula`, `Merhaba ${u.name},\n\nBu adresin sana ait olduğunu doğrulamak için üç gün içinde şu bağlantıyı aç:\n${ctx.origin}/eposta/${createVerify(u.id, email)}\n\nBunu sen istemediysen bu iletiyi görmezden gelebilirsin.`).catch((e) => console.error('E-posta gönderilemedi:', e.message)); };
const verifyOf = (ctx) => { const v = verifyRow(ctx.params.token); if (!v) throw new HttpError(410, 'Bu bağlantının süresi dolmuş ya da daha önce kullanılmış. Ayarlar sayfasından yenisini isteyebilirsin.'); return v; };
GET('/eposta/:token', (ctx) => { const v = verifyOf(ctx); ctx.html(layout(ctx, { title: 'E-postanı doğrula', noindex: true }, card('E-postanı doğrula', h`<p><b>${v.email}</b> adresini hesabına bağlıyorsun.</p><form class="form" method="post"><button class="btn btn-y">Adresimi doğrula</button></form>`))); });
POST('/eposta/:token', (ctx) => {
  const v = verifyOf(ctx), old = val('SELECT email FROM users WHERE id=?', v.user_id);
  if (get('SELECT 1 FROM users WHERE email=? AND id<>?', v.email, v.user_id)) throw new HttpError(409, 'Bu e-posta başka bir hesapta kullanılıyor.');
  tx(() => { run('UPDATE users SET email=?,email_ok=1 WHERE id=?', v.email, v.user_id); run('DELETE FROM verify WHERE user_id=?', v.user_id); if (old !== v.email) run('DELETE FROM resets WHERE user_id=?', v.user_id); });
  if (old !== v.email) sendMail(old, `${set('site_name')}: e-posta adresin değişti`, 'Hesabının e-posta adresi değiştirildi. Bunu sen yapmadıysan hemen bize yaz.').catch((e) => console.error('E-posta gönderilemedi:', e.message));
  ctx.go(ctx.user ? '/ayarlar' : '/giris', 'E-posta adresin doğrulandı.');
});

// ---- kayıt / giriş ----
const regPage = (ctx, v) => layout(ctx, { title: 'Topluluğa katıl', noindex: true }, card('Topluluğa katıl', h`${set('registration') === 'kapali' ? h`<p>Yeni üyelikler şu anda kapalı. Videoları ve yazıları üye olmadan da izleyip okuyabilirsin.</p>` : h`<p>${v.next === '/oyun' ? 'Ücretsiz. Bekle ve Gör oyununda kaldığın adım hesabında saklanır. Aynı hesapla toplulukta da yazabilirsin.' : 'Ücretsiz. Ödevlerini yaz, soru sor, odak kayıtlarını tut.'}</p>${errorBox(v.error)}<form class="form" method="post" action="/kayit"><input type="hidden" name="next" value="${v.next}">${people(v)}<label class="hp" aria-hidden="true">Web<input name="web" tabindex="-1" autocomplete="off"></label><label class="ck"><input type="checkbox" name="ok" value="1" required><span><a href="/sayfa/kurallar" target="_blank">Topluluk kurallarını</a> kabul ediyorum, <a href="/sayfa/gizlilik" target="_blank">aydınlatma metnini</a> okudum.</span></label><button class="btn btn-y">Hesabımı oluştur</button></form>`}`, h`Zaten üye misin? <a href="/giris?next=${encodeURIComponent(v.next)}">Giriş yap</a>`));
GET('/kayit', (ctx) => (ctx.user ? ctx.go(safeNext(ctx.q.get('next'))) : ctx.html(regPage(ctx, { next: safeNext(ctx.q.get('next')) }))));
POST('/kayit', async (ctx) => {
  if (!hasAdmin()) throw new HttpError(503, 'Site henüz kurulmadı.');
  if (set('registration') === 'kapali') throw new HttpError(403, 'Yeni üyelikler şu anda kapalı.');
  if (ctx.s('web')) return ctx.go('/'); // tuzak alanı yalnızca botlar doldurur
  limit(`kayit-dene:${ctx.ip}`, 15, 15 * MIN); // kayıtlı adresler tek tek sorulamasın
  const v = { ...readPerson(ctx), next: ctx.back('/') };
  if (!v.error && !ctx.s('ok')) v.error = 'Devam etmek için kuralları kabul etmelisin.';
  if (v.error) return ctx.html(regPage(ctx, v), 422);
  limit(`kayit:${ctx.ip}`, 6, HOUR);
  const wait = set('registration') === 'onayli';
  const id = await insertUser(v, 'uye', wait ? 'bekliyor' : 'aktif');
  sendVerify(ctx, { id, name: v.name }, v.email);
  if (wait) {
    for (const a of all("SELECT id FROM users WHERE role='admin'")) notify(a.id, null, `${v.name} üyelik için onay bekliyor`, '/panel/uyeler?durum=bekliyor');
    return ctx.go(v.next === '/' ? '/giris' : `/giris?next=${encodeURIComponent(v.next)}`, 'Başvurun alındı. Yönetici onayladığında giriş yapabilirsin.');
  }
  ctx.login(createSession(id));
  ctx.go(v.next === '/' ? '/topluluk' : v.next, `Hoş geldin ${v.name.split(' ')[0]}.`);
});

const loginPage = (ctx, v) => layout(ctx, { title: 'Giriş yap', noindex: true }, card('Giriş yap', h`${errorBox(v.error)}<form class="form" method="post" action="/giris"><input type="hidden" name="next" value="${v.next}">${field('E-posta ya da kullanıcı adı', 'login', v.login, { required: true, max: 200, auto: 'username' })}${field('Şifre', 'password', '', { type: 'password', required: true, max: 200, auto: 'current-password' })}<button class="btn btn-y">Giriş yap</button></form><p><a href="/sifre">Şifremi unuttum</a></p>`, h`Hesabın yok mu? <a href="/kayit?next=${encodeURIComponent(v.next)}">Topluluğa katıl</a>`));
GET('/giris', (ctx) => (ctx.user ? ctx.go(safeNext(ctx.q.get('next'))) : ctx.html(loginPage(ctx, { next: safeNext(ctx.q.get('next')) }))));
POST('/giris', async (ctx) => {
  const v = { login: ctx.s('login', 200).toLowerCase(), next: ctx.back('/') };
  limit(`giris:${ctx.ip}`, 30, 15 * MIN); limit(`giris:${v.login}`, 10, 15 * MIN);
  const u = get('SELECT * FROM users WHERE email=? OR username=?', v.login, v.login);
  if (!(await checkPassword(String(ctx.body.get('password') || ''), u?.pass))) return ctx.html(loginPage(ctx, { ...v, error: 'E-posta, kullanıcı adı ya da şifre yanlış.' }), 401);
  if (u.status !== 'aktif') return ctx.html(loginPage(ctx, { ...v, error: u.status === 'bekliyor' ? 'Üyeliğin henüz onaylanmadı.' : 'Bu hesap yöneticiler tarafından kapatıldı.' }), 403);
  clearLimit(`giris:${v.login}`);
  ctx.login(createSession(u.id));
  ctx.go(v.next);
});
POST('/cikis', (ctx) => { endSession(ctx.token); ctx.logout(); ctx.go('/', 'Çıkış yaptın.'); });

// ---- şifre yenileme ----
GET('/sifre', (ctx) => ctx.html(layout(ctx, { title: 'Şifremi unuttum', noindex: true }, card('Şifremi unuttum', mailReady() ? h`<p>E-posta adresini yaz, yenileme bağlantısını gönderelim.</p><form class="form" method="post" action="/sifre">${field('E-posta', 'email', '', { type: 'email', required: true, auto: 'email' })}<button class="btn btn-y">Bağlantı gönder</button></form>` : h`<p>Şifreni yenilemek için ${set('contact') ? h`<a href="mailto:${set('contact')}">${set('contact')}</a> adresine` : 'yöneticiye'} kayıtlı e-postandan yaz. Sana tek kullanımlık bir bağlantı göndereceğiz.</p>`, h`<a href="/giris">Girişe dön</a>`))));
POST('/sifre', (ctx) => {
  limit(`sifre:${ctx.ip}`, 5, HOUR);
  const u = get("SELECT id,email,name FROM users WHERE email=? AND status='aktif'", ctx.s('email'));
  if (u && mailReady()) sendMail(u.email, `${set('site_name')}: şifreni yenile`, `Merhaba ${u.name},\n\nŞifreni yenilemek için iki saat içinde şu bağlantıyı aç:\n${ctx.origin}/sifre/${createReset(u.id)}\n\nBunu sen istemediysen bu iletiyi görmezden gelebilirsin.`).catch((e) => console.error('E-posta gönderilemedi:', e.message));
  ctx.go('/giris', 'Bu adresle bir hesap varsa bağlantıyı gönderdik. Gelen kutunu kontrol et.');
});
const newPass = (ctx, error) => layout(ctx, { title: 'Yeni şifre', noindex: true }, card('Yeni şifreni belirle', h`${errorBox(error)}<form class="form" method="post">${field('Yeni şifre', 'password', '', { type: 'password', required: true, min: 8, max: 200, auto: 'new-password', hint: 'En az 8 karakter. Diğer cihazlardaki oturumlar kapanır.' })}<button class="btn btn-y">Şifreyi değiştir</button></form>`));
const resetId = (ctx) => { const id = resetUser(ctx.params.token); if (!id) throw new HttpError(410, 'Bu bağlantının süresi dolmuş ya da daha önce kullanılmış. Yeni bir bağlantı iste.'); return id; };
GET('/sifre/:token', (ctx) => { resetId(ctx); ctx.html(newPass(ctx)); });
POST('/sifre/:token', async (ctx) => {
  const id = resetId(ctx), pw = String(ctx.body.get('password') || '');
  if (!validPassword(pw)) return ctx.html(newPass(ctx, 'Şifre en az 8 karakter olmalı.'), 422);
  const pass = await hashPassword(pw);
  tx(() => { run('UPDATE users SET pass=? WHERE id=?', pass, id); run('DELETE FROM resets WHERE user_id=?', id); endAllSessions(id); });
  ctx.go('/giris', 'Şifren değişti. Yeni şifrenle giriş yap.');
});

// ---- ayarlar ----
const settingsPage = (ctx, error, v = ctx.user) => layout(ctx, { title: 'Ayarlar', noindex: true }, h`<div class="wrap page narrow"><h1>Ayarlar</h1>${errorBox(error)}
<section><h2>Profil</h2><form class="form" method="post" action="/ayarlar" enctype="multipart/form-data"><div class="avrow">${ui.avatar(ctx.user, 'av-l')}${field('Profil fotoğrafı', 'avatar', '', { type: 'file', accept: 'image/jpeg,image/png,image/webp' })}</div>${ctx.user.avatar ? h`<label class="ck"><input type="checkbox" name="drop" value="1"> Fotoğrafı kaldır</label>` : ''}${field('Adın', 'name', v.name, { required: true, max: 50 })}${field('Kısa tanıtım', 'bio', v.bio, { rows: 3, max: 300, ph: 'Neyle uğraşıyorsun, zamanını neye ayırmak istiyorsun?' })}${field('Bağlantı', 'link', v.link, { type: 'url', max: 200, ph: 'https://' })}<button class="btn btn-y">Profili kaydet</button></form></section>
<section><h2>E-posta</h2><p>Şu anki adresin: <b>${ctx.user.email}</b>${mailReady() ? (ctx.user.email_ok ? ' (doğrulandı)' : ' (doğrulanmadı)') : ''}</p>${mailReady() && !ctx.user.email_ok ? h`<form method="post" action="/ayarlar/dogrula"><button class="btn btn-o">Doğrulama iletisi gönder</button></form>` : ''}<form class="form" method="post" action="/ayarlar/eposta">${field('Yeni e-posta', 'email', '', { type: 'email', required: true, max: 200, auto: 'email', hint: mailReady() ? 'Yeni adresine bir bağlantı göndeririz. Bağlantıyı açınca değişir.' : 'Bir dahaki girişinde bu adresi kullanırsın.' })}${field('Onaylamak için şifren', 'password', '', { type: 'password', required: true, auto: 'current-password' })}<button class="btn">E-postayı değiştir</button></form></section>
<section><h2>Şifre</h2><form class="form" method="post" action="/ayarlar/sifre">${field('Şimdiki şifre', 'old', '', { type: 'password', required: true, auto: 'current-password' })}${field('Yeni şifre', 'password', '', { type: 'password', required: true, min: 8, max: 200, auto: 'new-password' })}<button class="btn">Şifreyi değiştir</button></form></section>
<section><h2>Verilerin</h2><p>Profilini, paylaşımlarını, yorumlarını, odak ve oyun kayıtlarını tek dosyada indirebilirsin.</p><p><a class="btn btn-o" href="/ayarlar/verilerim">Verilerimi indir</a></p></section>
${ctx.user.admin ? '' : h`<section><h2>Hesabı sil</h2><p>Profilin, gönderilerin, yorumların, odak ve oyun kayıtların kalıcı olarak silinir. Geri alınamaz.</p><form class="form" method="post" action="/ayarlar/sil" data-confirm="Hesabın ve bütün paylaşımların kalıcı olarak silinsin mi?">${field('Onaylamak için şifren', 'password', '', { type: 'password', required: true, auto: 'current-password' })}<button class="btn btn-r">Hesabımı kalıcı olarak sil</button></form></section>`}</div>`);
GET('/ayarlar', (ctx) => { ctx.need(); ctx.html(settingsPage(ctx)); });
POST('/ayarlar', async (ctx) => {
  const u = ctx.need(), v = { name: ctx.s('name', 50), bio: ctx.s('bio', 300), link: ctx.s('link', 200) };
  if (!validName(v.name)) return ctx.html(settingsPage(ctx, 'Adını en az 2 karakterle yaz.', v), 422);
  const link = v.link ? httpUrl(v.link) : '';
  if (v.link && !link) return ctx.html(settingsPage(ctx, 'Bağlantı https:// ile başlamalı.', v), 422);
  const up = await saveImage(ctx.body.get('avatar')), avatar = up || (ctx.s('drop') ? '' : u.avatar);
  if (avatar !== u.avatar) dropImage(u.avatar);
  run('UPDATE users SET name=?,bio=?,link=?,avatar=? WHERE id=?', v.name, v.bio, link, avatar, u.id);
  ctx.go('/ayarlar', 'Profilin güncellendi.');
});
const confirmPass = async (ctx, name) => { limit(`onay:${ctx.user.id}`, 8, 15 * MIN); return checkPassword(String(ctx.body.get(name) || ''), val('SELECT pass FROM users WHERE id=?', ctx.user.id)); };
POST('/ayarlar/sifre', async (ctx) => {
  const u = ctx.need(), pw = String(ctx.body.get('password') || '');
  if (!(await confirmPass(ctx, 'old'))) return ctx.html(settingsPage(ctx, 'Şimdiki şifren yanlış.'), 422);
  if (!validPassword(pw)) return ctx.html(settingsPage(ctx, 'Yeni şifre en az 8 karakter olmalı.'), 422);
  run('UPDATE users SET pass=? WHERE id=?', await hashPassword(pw), u.id);
  endAllSessions(u.id, ctx.token);
  ctx.go('/ayarlar', 'Şifren değişti. Diğer cihazlardaki oturumlar kapatıldı.');
});
POST('/ayarlar/eposta', async (ctx) => {
  const u = ctx.need(), email = ctx.s('email', 200).toLowerCase(), no = (m) => ctx.html(settingsPage(ctx, m), 422);
  if (!(await confirmPass(ctx, 'password'))) return no('Şifren yanlış. E-posta adresin değişmedi.');
  if (!validEmail(email)) return no('E-posta adresini kontrol et.');
  if (email === u.email.toLowerCase()) return no('Bu zaten şu anki adresin.');
  if (get('SELECT 1 FROM users WHERE email=?', email)) return no('Bu adres kullanılamıyor. Başka bir adres dene.');
  if (mailReady()) { sendVerify(ctx, u, email); return ctx.go('/ayarlar', 'Yeni adresine bir bağlantı gönderdik. Açınca adresin değişecek.'); }
  tx(() => { run('UPDATE users SET email=?,email_ok=0 WHERE id=?', email, u.id); run('DELETE FROM resets WHERE user_id=?', u.id); });
  ctx.go('/ayarlar', 'E-posta adresin değişti.');
});
POST('/ayarlar/dogrula', (ctx) => { const u = ctx.need(); limit(`dogrula:${u.id}`, 4, HOUR); if (!u.email_ok) sendVerify(ctx, u, u.email); ctx.go('/ayarlar', 'Doğrulama iletisini gönderdik. Gelen kutunu kontrol et.'); });
GET('/ayarlar/verilerim', (ctx) => {
  const u = ctx.need(), id = u.id, q = (s) => all(s, id);
  ctx.send('application/json; charset=utf-8', JSON.stringify({
    profil: get('SELECT name,username,email,bio,link,avatar,role,created FROM users WHERE id=?', id), gonderiler: q('SELECT id,title,body,image,created FROM posts WHERE user_id=?'), yorumlar: q('SELECT kind,ref_id,body,created FROM comments WHERE user_id=?'),
    begeniler: q('SELECT kind,ref_id,created FROM likes WHERE user_id=?'), kaydedilenler: q('SELECT kind,ref_id,created FROM saves WHERE user_id=?'), izlenenler: q('SELECT video_id,created FROM watched WHERE user_id=?'), anket_oylari: q('SELECT post_id,opt_id FROM poll_votes WHERE user_id=?'),
    etkinlikler: q('SELECT event_id FROM rsvps WHERE user_id=?'), puanlar: q('SELECT amount,created FROM points WHERE user_id=?'), odak: q('SELECT task,minutes,created FROM focus WHERE user_id=?'), isler: q('SELECT day,text,done FROM tasks WHERE user_id=?'), oyun: q('SELECT adim gecilen_adim,saniye beklenen_saniye,his bir_dakika_denemeleri,updated FROM oyun WHERE user_id=?'), referans: q('SELECT body,detail,status,created FROM refs WHERE user_id=?'),
  }, null, 2), { 'content-disposition': 'attachment; filename="zaman-rehberi-verilerim.json"', 'cache-control': 'no-store' });
});
export function removeUser(id) {
  tx(() => {
    for (const p of all('SELECT id FROM posts WHERE user_id=?', id)) deleteThread('gonderi', p.id);
    let c; while ((c = get('SELECT * FROM comments WHERE user_id=? LIMIT 1', id))) deleteComment(c);
    dropImage(val('SELECT avatar FROM users WHERE id=?', id));
    run('DELETE FROM points WHERE key LIKE ?', `like:%:%:${id}`);
    run('DELETE FROM users WHERE id=?', id);
  });
}
POST('/ayarlar/sil', async (ctx) => {
  const u = ctx.need();
  if (u.admin) throw new HttpError(403, 'Yönetici hesabı buradan silinemez.');
  if (!(await confirmPass(ctx, 'password'))) return ctx.html(settingsPage(ctx, 'Şifre yanlış. Hesabın silinmedi.'), 422);
  removeUser(u.id); ctx.logout(); ctx.go('/', 'Hesabın ve bütün verilerin silindi.');
});
