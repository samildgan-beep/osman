// Yönetici şifresini unuttuysan: node sifre.js eposta@adresin.com
// Tek kullanımlık, iki saat geçerli bir yenileme bağlantısı yazar.
import { existsSync } from 'node:fs';

process.chdir(import.meta.dirname);
if (existsSync('.env')) process.loadEnvFile('.env');
const { get } = await import('./lib/db.js');
const { createReset } = await import('./lib/auth.js');

const email = String(process.argv[2] || '').trim().toLowerCase();
const u = email && get('SELECT id FROM users WHERE lower(email)=?', email);
if (!u) { console.error(email ? 'Bu e-postayla kayıtlı üye yok.' : 'Kullanım: node sifre.js eposta@adresin.com'); process.exit(1); }
const base = (process.env.BASE_URL || `http://localhost:${process.env.PORT || 3000}`).replace(/\/+$/, '');
console.log(`\n  Site açıkken bu adrese git ve yeni şifreni belirle:\n  ${base}/sifre/${createReset(u.id)}\n`);
