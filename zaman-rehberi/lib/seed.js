// İlk açılışta içerik yükler. "seeded" ayarı yazıldıktan sonra bir daha çalışmaz.
import { readFileSync } from 'node:fs';
import { get, run, tx, uniqueSlug } from './db.js';
import { slugify, MIN } from './core.js';
import { articles } from '../seed/articles.js';
import { pages } from '../seed/pages.js';
import { sozler } from '../seed/sozler.js';

const STAGES = ['Zaman nedir?', 'Zaman algısı', 'Beyin ve davranış', 'Zamanı yönetmek', 'Kapanış'];

const V = (stage, number, title, yt, date, seconds, summary, homework = '') => ({ stage, number, title, yt, date, seconds, summary, homework });
const LONG = [
  V(0, 1, 'Zaman nedir?', '19XJM8q8X6Y', '2026-11-18T10:21:33-08:00', 808, 'Serinin ilk dosyası. Herkesin bildiğini sandığı ama kimsenin anlatamadığı o soru.'),
  V(0, 2, 'Zaman aslında bir icat mı?', 'LZ3UWUS59J0', '2026-11-24T21:06:22-08:00', 502, 'Doğanın zamanı ile saatin zamanı arasındaki fark: 60 dakikanın kökeni, trenler, saat dilimleri ve Einstein.', 'Sen ne düşünüyorsun: Zaman gerçek mi, yoksa bir icat mı? Nedeniyle birlikte yaz.'),
  V(0, 3, 'İçimizdeki saat', '_EKk7CNmiM4', '2026-12-04T01:00:02-08:00', 617, 'Duvardaki saati unut. Vücudunun kendi saati var: sirkadiyen ritmin uykunu, enerjini ve odağını nasıl yönettiğine bakıyoruz.'),
  V(1, 4, 'Zaman algısı: Yıllar niye uçuyor?', '4ZjRCdlEtt4', '2026-12-09T01:22:42-08:00', 714, 'Aslında saat hızlanmıyor. Beynin, birbirine benzeyen günleri tek bir dosyada sıkıştırıyor.', 'Senin bu haftaki "ilk"in ne olacak? Hiç gitmediğin bir sokak, hiç denemediğin bir yemek… Birini seç, dene ve yaz.'),
  V(1, 5, 'Zaman uçup giderken: Akış hali', '5Jsa0EIA5-o', '2026-12-16T02:04:26-08:00', 583, 'Bazı saatler neden dakika gibi geçiyor? Akışın işaretleri, üç kilidi ve onu günlük işe taşımanın yolları.',
    'Bu hafta bir an yakala: saatin uçtuğu bir an. Sonra kendine üç soru sor. Hedefim net miydi? İş beni zorladı ama boyumu aştı mı? Doğru gidip gitmediğimi anında görebiliyor muydum?'),
  V(1, 6, 'Beklemek neden bu kadar zor?'), V(2, 7, 'Neden erteliyoruz?'),
  V(2, 8, 'Neden hep geç kalıyoruz? Planlama yanılgısı'), V(2, 9, 'Çoklu görev efsanesi'),
  V(3, 10, 'Önce neyi yapmalı? Öncelik sanatı'), V(3, 11, 'İş, verilen süreyi doldurur: Parkinson Yasası'),
  V(3, 12, 'Zaman değil, enerji yönetimi'), V(3, 13, 'Zamanı satın alabilir miyiz?'),
  V(3, 14, 'Küçük alışkanlıklar, büyük zaman'), V(4, 15, 'Final: Hayatı haftalarla görmek'),
  V(null, null, 'Acil olan seni yönetmesin!', 'gG-g5PAs5hc', '2026-11-28T02:44:32-08:00', 296, 'Acil olan her zaman önemli değildir. Aradaki farkı görmek üzerine.'),
  V(null, null, 'Cüzdanını çalsalar peşine düşersin, peki zamanını?', 'RTL2momrkaA', '2026-11-12T23:38:44-08:00', 76, 'Zamanına da paran gibi bakmak: bütçe, bilanço, hesap.'),
];
const CATS = [['duyurular', 'Duyurular', 1], ['odev', 'Haftanın ödevi', 0], ['deneyim', 'Deneyimlerim', 0], ['soru', 'Soru sor', 0], ['oneri', 'Araç ve kitap önerileri', 0], ['sohbet', 'Serbest sohbet', 0]];

/** Sözler sonradan eklendi: eski veritabanlarına da bir kez yüklenir, silinen söz geri gelmez. */
function seedQuotes() {
  if (get("SELECT 1 FROM settings WHERE key='sozler_yuklendi'")) return;
  tx(() => {
    for (const q of sozler) run('INSERT INTO quotes(place,text,who,source) VALUES(?,?,?,?)', ...q);
    run("INSERT INTO settings VALUES('sozler_yuklendi','1')");
  });
}

export function seed() {
  seedQuotes();
  if (get("SELECT 1 FROM settings WHERE key='seeded'")) return;
  const now = Date.now();
  tx(() => {
    const stage = STAGES.map((name, i) => Number(run('INSERT INTO stages(name,pos) VALUES(?,?)', name, i).lastInsertRowid));
    const byNumber = {};
    const add = (v, kind) => {
      const live = !!v.yt;
      const id = Number(run(`INSERT INTO videos(slug,yt,title,summary,homework,kind,stage_id,number,seconds,status,published_at,announced,created)
        VALUES(?,?,?,?,?,?,?,?,?,?,?,1,?)`, uniqueSlug('videos', slugify(v.title)), v.yt || '', v.title, v.summary || '', v.homework || '', kind,
        v.stage == null ? null : stage[v.stage], v.number ?? null, v.seconds ?? null, live ? 'yayinda' : 'sirada', live ? Date.parse(v.date) : null, now).lastInsertRowid);
      if (v.number) byNumber[v.number] = id;
    };
    LONG.forEach((v) => add(v, 'uzun'));
    JSON.parse(readFileSync(new URL('../seed/shorts.json', import.meta.url), 'utf8'))
      .forEach((v) => add({ ...v, title: v.title.replace(/\s*#\S+/g, '').trim() }, 'short'));
    articles.forEach((a, i) => run(`INSERT INTO articles(slug,title,excerpt,body,cover,category,video_id,status,published_at,announced,created,updated)
      VALUES(?,?,?,?,?,?,?,'yayinda',?,1,?,?)`, a.slug, a.title, a.excerpt, a.body, `/s/kapak/${a.cover}.svg`, a.category, byNumber[a.video] ?? null, now - i * MIN, now, now));
    CATS.forEach(([slug, name, staff], i) => run('INSERT INTO cats(slug,name,pos,staff_only) VALUES(?,?,?,?)', slug, name, i, staff));
    pages.forEach((p) => run('INSERT INTO pages VALUES(?,?,?,?)', p.slug, p.title, p.body, now));
    run("INSERT INTO settings VALUES('seeded',?)", String(now));
  });
}

/** İlk yönetici hesabı açılınca topluluğa sabit bir karşılama gönderisi ekler. */
export function welcomePost(userId) {
  const now = Date.now();
  const cat = get("SELECT id FROM cats WHERE slug='duyurular'");
  run(`INSERT INTO posts(user_id,cat_id,title,body,pinned,created,active) VALUES(?,?,?,?,1,?,?)`, userId, cat?.id ?? null,
    'Hoş geldin! Önce tanışalım',
    `Bu topluluk, zamanının nereye gittiğini merak edenler için.

Altına üç satır yazarak başla:

1. Adın ve bu aralar en çok neyle uğraştığın
2. Zamanını en çok nereye kaptırdığın
3. Haftada bir saat geri kazansan ne yapacağın

Yazmadan önce [topluluk kurallarına](/sayfa/kurallar) bir göz at. Görüşmek üzere.`, now, now);
}
