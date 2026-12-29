// Şifre, oturum, tek kullanımlık bağlantı ve hız sınırı.
import { scrypt, randomBytes, timingSafeEqual, createHash } from 'node:crypto';
import { promisify } from 'node:util';
import { get, run, val } from './db.js';
import { DAY, HOUR, MIN, HttpError } from './core.js';

const kdf = promisify(scrypt);
const N = 32768, OPTS = { N, r: 8, p: 1, maxmem: 64 * 1024 * 1024 };

export async function hashPassword(pw) {
  const salt = randomBytes(16);
  const key = await kdf(pw.normalize('NFKC'), salt, 32, OPTS);
  return `s1$${salt.toString('base64url')}$${key.toString('base64url')}`;
}
const DUMMY = await hashPassword(randomBytes(12).toString('hex'));
// Hesap yoksa da aynı süre harcanır; böylece e-postanın kayıtlı olup olmadığı süreden anlaşılmaz.
export async function checkPassword(pw, stored) {
  const [, salt, key] = (stored || DUMMY).split('$');
  const got = await kdf(String(pw).normalize('NFKC'), Buffer.from(salt, 'base64url'), 32, OPTS);
  return timingSafeEqual(got, Buffer.from(key, 'base64url')) && !!stored;
}

const sha = (t) => createHash('sha256').update(t).digest('hex');
const SESSION_DAYS = 30;
export const COOKIE_AGE = SESSION_DAYS * 86400;

export function createSession(userId) {
  const token = randomBytes(32).toString('base64url');
  run('INSERT INTO sessions VALUES(?,?,?)', sha(token), userId, Date.now() + SESSION_DAYS * DAY);
  return token;
}
export function sessionUser(token) {
  if (!token) return null;
  const u = get("SELECT u.* FROM sessions s JOIN users u ON u.id=s.user_id WHERE s.hash=? AND s.expires>? AND u.status='aktif'", sha(token), Date.now());
  if (!u) return null;
  delete u.pass;
  u.staff = u.role !== 'uye';
  u.admin = u.role === 'admin';
  return u;
}
export const endSession = (token) => token && run('DELETE FROM sessions WHERE hash=?', sha(token));
export const endAllSessions = (userId, exceptToken) => run('DELETE FROM sessions WHERE user_id=? AND hash<>?', userId, exceptToken ? sha(exceptToken) : '');

export function createReset(userId, ttl = 2 * HOUR) {
  const token = randomBytes(24).toString('base64url');
  run('DELETE FROM resets WHERE user_id=?', userId);
  run('INSERT INTO resets VALUES(?,?,?)', sha(token), userId, Date.now() + ttl);
  return token;
}
export const resetUser = (token) => val('SELECT user_id FROM resets WHERE hash=? AND expires>?', sha(String(token || '')), Date.now());
/** E-posta doğrulama: bağlantı açılınca adres hesaba bağlanır. */
export function createVerify(userId, email) {
  const token = randomBytes(24).toString('base64url');
  run('DELETE FROM verify WHERE user_id=?', userId);
  run('INSERT INTO verify VALUES(?,?,?,?)', sha(token), userId, email, Date.now() + 3 * DAY);
  return token;
}
export const verifyRow = (token) => get('SELECT * FROM verify WHERE hash=? AND expires>?', sha(String(token || '')), Date.now());
export const clearExpired = () => { const n = Date.now(); run('DELETE FROM verify WHERE expires<?', n); run('DELETE FROM sessions WHERE expires<?', n); run('DELETE FROM resets WHERE expires<?', n); };

// Sabit pencereli, bellek içi hız sınırı.
const hits = new Map();
export function limit(key, max, windowMs) {
  const now = Date.now();
  let e = hits.get(key);
  if (!e || e.until < now) hits.set(key, (e = { n: 0, until: now + windowMs }));
  if (++e.n > max) {
    const m = Math.ceil((e.until - now) / MIN);
    throw new HttpError(429, `Çok sık denedin. ${m} dakika sonra tekrar dene.`);
  }
}
export const clearLimit = (key) => hits.delete(key);
setInterval(() => { const n = Date.now(); for (const [k, e] of hits) if (e.until < n) hits.delete(k); }, 5 * MIN).unref();

export const validName = (s) => s.length >= 2 && s.length <= 50;
export const validUsername = (s) => /^[a-z0-9_]{3,20}$/.test(s) && !['admin', 'yonetici', 'moderator', 'sistem', 'zamanrehberi'].includes(s);
export const validEmail = (s) => s.length <= 200 && /^[^\s@<>"',;]+@[^\s@<>"',;]+\.[^\s@<>"',;]{2,}$/.test(s);
export const validPassword = (s) => s.length >= 8 && s.length <= 200;
