// Kurulum dosyasını üretir: node kurulum/yap.mjs
// Oyunda (public/oyun) bir şey değişince yeniden çalıştır, sonra siteyi yeniden başlat. Windows'un kendi derleyicisini kullanır; ek program gerekmez.
import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, mkdtempSync, readdirSync, rmSync, statSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const K = import.meta.dirname, OYUN = join(K, '..', 'public', 'oyun'), deneme = process.argv[2] === '--deneme', cikti = deneme ? process.argv[3] : join(K, '..', 'public', 'indir');
const CSC = ['Framework64', 'Framework'].map((f) => join(process.env.WINDIR || 'C:/Windows', 'Microsoft.NET', f, 'v4.0.30319', 'csc.exe')).find(existsSync);
if (!CSC) throw new Error('Windows derleyicisi (csc.exe) bulunamadı; bu betik yalnızca Windows\'ta çalışır.');
mkdirSync(cikti, { recursive: true });
const ara = mkdtempSync(join(tmpdir(), 'bvg-')), acan = join(ara, 'BekleVeGor.exe'), kurulum = join(cikti, 'Bekle-ve-Gor-Kurulum.exe');
const derle = (out, kaynak, ek = []) => execFileSync(CSC, ['/nologo', `/target:${deneme ? 'exe' : 'winexe'}`, '/optimize+', '/platform:anycpu', '/codepage:65001', '/utf8output', ...(deneme ? ['/define:DENEME'] : []), '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', `/win32icon:${join(K, 'oyun.ico')}`, `/win32manifest:${join(K, 'program.manifest')}`, `/out:${out}`, ...ek, join(K, 'Ortak.cs'), join(K, kaynak)], { stdio: 'inherit' });
try {
  derle(acan, 'Oyun.cs');
  derle(kurulum, 'Kurulum.cs', [`/resource:${acan},BekleVeGor.exe`, ...readdirSync(OYUN).map((f) => `/resource:${join(OYUN, f)},oyun/${f}`)]);
} finally { rmSync(ara, { recursive: true, force: true }); }
console.log(`Hazır: ${deneme ? kurulum : 'public/indir/Bekle-ve-Gor-Kurulum.exe'} (${Math.round(statSync(kurulum).size / 1024)} KB)`);
