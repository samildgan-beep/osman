// Veritabanı: Node'un yerleşik SQLite'ı. Tek dosya: data/zaman.db
import { DatabaseSync } from 'node:sqlite';
import { mkdirSync, readdirSync, rmSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { fold, dayKey } from './core.js';

export const DATA = resolve(process.env.DATA_DIR || 'data');
export const UPLOADS = join(DATA, 'yukleme');
const BACKUPS = join(DATA, 'yedek');
mkdirSync(UPLOADS, { recursive: true });
mkdirSync(BACKUPS, { recursive: true });

export const db = new DatabaseSync(join(DATA, 'zaman.db'));
db.exec('PRAGMA journal_mode=WAL; PRAGMA foreign_keys=ON; PRAGMA busy_timeout=5000; PRAGMA synchronous=NORMAL;');
db.function('fold', { deterministic: true }, (s) => fold(s)); // Türkçe harfe duyarsız arama

db.exec(`
CREATE TABLE IF NOT EXISTS settings(key TEXT PRIMARY KEY, value TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS users(
  id INTEGER PRIMARY KEY, email TEXT NOT NULL UNIQUE COLLATE NOCASE, username TEXT NOT NULL UNIQUE,
  name TEXT NOT NULL, pass TEXT NOT NULL, role TEXT NOT NULL DEFAULT 'uye' CHECK(role IN('uye','mod','admin')),
  status TEXT NOT NULL DEFAULT 'aktif' CHECK(status IN('aktif','bekliyor','yasakli')),
  bio TEXT NOT NULL DEFAULT '', link TEXT NOT NULL DEFAULT '', avatar TEXT NOT NULL DEFAULT '',
  created INTEGER NOT NULL, last_seen INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS sessions(hash TEXT PRIMARY KEY, user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE, expires INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS resets(hash TEXT PRIMARY KEY, user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE, expires INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS stages(id INTEGER PRIMARY KEY, name TEXT NOT NULL, pos INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS videos(
  id INTEGER PRIMARY KEY, slug TEXT NOT NULL UNIQUE, yt TEXT NOT NULL DEFAULT '', title TEXT NOT NULL,
  summary TEXT NOT NULL DEFAULT '', body TEXT NOT NULL DEFAULT '', homework TEXT NOT NULL DEFAULT '',
  kind TEXT NOT NULL DEFAULT 'uzun' CHECK(kind IN('uzun','short')), stage_id INTEGER REFERENCES stages(id) ON DELETE SET NULL,
  number INTEGER, seconds INTEGER, status TEXT NOT NULL DEFAULT 'taslak' CHECK(status IN('taslak','sirada','yayinda')),
  published_at INTEGER, announced INTEGER NOT NULL DEFAULT 0, created INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS articles(
  id INTEGER PRIMARY KEY, slug TEXT NOT NULL UNIQUE, title TEXT NOT NULL, excerpt TEXT NOT NULL DEFAULT '',
  body TEXT NOT NULL DEFAULT '', cover TEXT NOT NULL DEFAULT '', category TEXT NOT NULL DEFAULT '',
  video_id INTEGER REFERENCES videos(id) ON DELETE SET NULL, author_id INTEGER REFERENCES users(id) ON DELETE SET NULL,
  status TEXT NOT NULL DEFAULT 'taslak' CHECK(status IN('taslak','yayinda')), published_at INTEGER,
  views INTEGER NOT NULL DEFAULT 0, announced INTEGER NOT NULL DEFAULT 0, created INTEGER NOT NULL, updated INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS cats(id INTEGER PRIMARY KEY, slug TEXT NOT NULL UNIQUE, name TEXT NOT NULL, pos INTEGER NOT NULL, staff_only INTEGER NOT NULL DEFAULT 0);
CREATE TABLE IF NOT EXISTS posts(
  id INTEGER PRIMARY KEY, user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE, cat_id INTEGER REFERENCES cats(id) ON DELETE SET NULL,
  title TEXT NOT NULL, body TEXT NOT NULL DEFAULT '', image TEXT NOT NULL DEFAULT '', yt TEXT NOT NULL DEFAULT '',
  pinned INTEGER NOT NULL DEFAULT 0, locked INTEGER NOT NULL DEFAULT 0, hidden INTEGER NOT NULL DEFAULT 0,
  created INTEGER NOT NULL, edited INTEGER, active INTEGER NOT NULL);
CREATE INDEX IF NOT EXISTS posts_feed ON posts(hidden, pinned, active);
CREATE TABLE IF NOT EXISTS poll_opts(id INTEGER PRIMARY KEY, post_id INTEGER NOT NULL REFERENCES posts(id) ON DELETE CASCADE, text TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS poll_votes(post_id INTEGER NOT NULL REFERENCES posts(id) ON DELETE CASCADE, user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE, opt_id INTEGER NOT NULL REFERENCES poll_opts(id) ON DELETE CASCADE, PRIMARY KEY(post_id,user_id));
CREATE TABLE IF NOT EXISTS comments(
  id INTEGER PRIMARY KEY, kind TEXT NOT NULL CHECK(kind IN('video','yazi','gonderi')), ref_id INTEGER NOT NULL,
  parent_id INTEGER REFERENCES comments(id) ON DELETE CASCADE, user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE,
  body TEXT NOT NULL, hidden INTEGER NOT NULL DEFAULT 0, created INTEGER NOT NULL, edited INTEGER);
CREATE INDEX IF NOT EXISTS comments_ref ON comments(kind, ref_id, created);
CREATE INDEX IF NOT EXISTS comments_user ON comments(user_id, created);
CREATE TABLE IF NOT EXISTS likes(kind TEXT NOT NULL, ref_id INTEGER NOT NULL, user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE, created INTEGER NOT NULL, PRIMARY KEY(kind,ref_id,user_id)) WITHOUT ROWID;
CREATE TABLE IF NOT EXISTS saves(kind TEXT NOT NULL, ref_id INTEGER NOT NULL, user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE, created INTEGER NOT NULL, PRIMARY KEY(kind,ref_id,user_id)) WITHOUT ROWID;
CREATE TABLE IF NOT EXISTS watched(user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE, video_id INTEGER NOT NULL REFERENCES videos(id) ON DELETE CASCADE, created INTEGER NOT NULL, PRIMARY KEY(user_id,video_id)) WITHOUT ROWID;
CREATE TABLE IF NOT EXISTS points(key TEXT PRIMARY KEY, user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE, amount INTEGER NOT NULL, created INTEGER NOT NULL);
CREATE INDEX IF NOT EXISTS points_user ON points(user_id, created);
CREATE TABLE IF NOT EXISTS events(id INTEGER PRIMARY KEY, title TEXT NOT NULL, body TEXT NOT NULL DEFAULT '', url TEXT NOT NULL DEFAULT '', starts INTEGER NOT NULL, ends INTEGER NOT NULL, created INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS rsvps(event_id INTEGER NOT NULL REFERENCES events(id) ON DELETE CASCADE, user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE, PRIMARY KEY(event_id,user_id)) WITHOUT ROWID;
CREATE TABLE IF NOT EXISTS notifs(id INTEGER PRIMARY KEY, user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE, actor_id INTEGER REFERENCES users(id) ON DELETE CASCADE, text TEXT NOT NULL, url TEXT NOT NULL, seen INTEGER NOT NULL DEFAULT 0, created INTEGER NOT NULL);
CREATE INDEX IF NOT EXISTS notifs_user ON notifs(user_id, created);
CREATE TABLE IF NOT EXISTS reports(id INTEGER PRIMARY KEY, user_id INTEGER REFERENCES users(id) ON DELETE SET NULL, kind TEXT NOT NULL, ref_id INTEGER NOT NULL, reason TEXT NOT NULL, done INTEGER NOT NULL DEFAULT 0, created INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS focus(id INTEGER PRIMARY KEY, user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE, task TEXT NOT NULL DEFAULT '', minutes INTEGER NOT NULL, created INTEGER NOT NULL);
CREATE INDEX IF NOT EXISTS focus_user ON focus(user_id, created);
CREATE TABLE IF NOT EXISTS tasks(id INTEGER PRIMARY KEY, user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE, day TEXT NOT NULL, text TEXT NOT NULL, done INTEGER NOT NULL DEFAULT 0);
CREATE INDEX IF NOT EXISTS tasks_user ON tasks(user_id, day);
CREATE TABLE IF NOT EXISTS oyun(user_id INTEGER PRIMARY KEY REFERENCES users(id) ON DELETE CASCADE, adim INTEGER NOT NULL DEFAULT 0, saniye INTEGER NOT NULL DEFAULT 0, his TEXT NOT NULL DEFAULT '', updated INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS quotes(id INTEGER PRIMARY KEY, place TEXT NOT NULL, text TEXT NOT NULL, who TEXT NOT NULL DEFAULT '', source TEXT NOT NULL DEFAULT '');
CREATE TABLE IF NOT EXISTS refs(id INTEGER PRIMARY KEY, user_id INTEGER UNIQUE REFERENCES users(id) ON DELETE CASCADE, name TEXT NOT NULL, detail TEXT NOT NULL DEFAULT '', body TEXT NOT NULL, status TEXT NOT NULL DEFAULT 'bekliyor' CHECK(status IN('bekliyor','yayinda')), created INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS pages(slug TEXT PRIMARY KEY, title TEXT NOT NULL, body TEXT NOT NULL, updated INTEGER NOT NULL);
CREATE TABLE IF NOT EXISTS verify(hash TEXT PRIMARY KEY, user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE, email TEXT NOT NULL, expires INTEGER NOT NULL);
`);
if (!db.prepare('PRAGMA table_info(users)').all().some((c) => c.name === 'email_ok')) db.exec('ALTER TABLE users ADD COLUMN email_ok INTEGER NOT NULL DEFAULT 0');
/** Son yazılanları zaman.db dosyasına aktarır; yoksa yalnız zaman.db kopyalandığında yedek eksik olur. */
export const checkpoint = () => db.exec('PRAGMA wal_checkpoint(TRUNCATE)');
checkpoint();

const cache = new Map();
const st = (sql) => { let s = cache.get(sql); if (!s) cache.set(sql, (s = db.prepare(sql))); return s; };
export const all = (sql, ...a) => st(sql).all(...a);
export const get = (sql, ...a) => st(sql).get(...a);
export const run = (sql, ...a) => st(sql).run(...a);
export const val = (sql, ...a) => { const r = get(sql, ...a); return r ? Object.values(r)[0] : undefined; };
export function tx(fn) {
  db.exec('BEGIN IMMEDIATE');
  try { const r = fn(); db.exec('COMMIT'); return r; } catch (e) { db.exec('ROLLBACK'); throw e; }
}

// Site ayarları: varsayılanlar + panelden değiştirilenler.
const DEFAULTS = {
  site_name: 'Zaman Rehberi',
  headline: 'Cebindeki her kuruşun hesabını biliyorsun. Peki zamanının?',
  tagline: 'Zaman Rehberi, zamanına sahip çıkmak isteyenlerin buluşma yeri. Videoyu izle, haftanın ödevini yap, sonucunu toplulukla paylaş.',
  youtube: 'https://www.youtube.com/@zamanrehberi',
  channel_id: 'UCBGajP-Qr2NS8nMYdMCn1Qw',
  instagram: 'https://www.instagram.com/zamanrehberin/',
  contact: 'zamanrehberim@gmail.com',
  registration: 'acik',      // acik | onayli | kapali
  community: 'acik',         // acik: herkes okur | uye: yalnız üyeler okur
  auto_sync: '0',            // 1: kanaldaki yeni videolar kendiliğinden yayınlanır
  announcement: '',
};
export const SETTING_KEYS = Object.keys(DEFAULTS);
let settings;
const loadSettings = () => { settings = { ...DEFAULTS, ...Object.fromEntries(all('SELECT key,value FROM settings').map((r) => [r.key, r.value])) }; };
loadSettings();
export const set = (k) => settings[k];
export const saveSetting = (k, v) => { run('INSERT INTO settings VALUES(?,?) ON CONFLICT(key) DO UPDATE SET value=excluded.value', k, String(v)); loadSettings(); };

export const uniqueSlug = (table, base, id = 0) => {
  let s = base, i = 2;
  while (get(`SELECT 1 FROM ${table} WHERE slug=? AND id<>?`, s, id)) s = `${base}-${i++}`;
  return s;
};

export const hasAdmin = () => !!get("SELECT 1 FROM users WHERE role='admin'");

export function backup(name = `zaman-${dayKey()}.db`) {
  const file = join(BACKUPS, name);
  rmSync(file, { force: true });
  db.prepare('VACUUM INTO ?').run(file);
  const daily = readdirSync(BACKUPS).filter((f) => /^zaman-\d{4}-\d\d-\d\d\.db$/.test(f)).sort();
  for (const old of daily.slice(0, -7)) rmSync(join(BACKUPS, old), { force: true });
  return file;
}
