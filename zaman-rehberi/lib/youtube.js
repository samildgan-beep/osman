// YouTube: bağlantıdan başlık çekme ve kanal akışından (RSS) yeni videoları alma. API anahtarı gerekmez.
import { all, run, set, uniqueSlug } from './db.js';
import { slugify } from './core.js';

const grab = async (url) => {
  const r = await fetch(url, { signal: AbortSignal.timeout(10_000) });
  if (!r.ok) throw new Error(`YouTube ${r.status} döndürdü`);
  return r;
};
export const videoTitle = async (id) =>
  (await (await grab(`https://www.youtube.com/oembed?format=json&url=https://youtu.be/${id}`)).json()).title || '';

const un = (s) => s.replace(/&(amp|lt|gt|quot|apos|#39);/g, (_, n) => ({ amp: '&', lt: '<', gt: '>', quot: '"', apos: "'", '#39': "'" }[n]));
export function parseFeed(xml) {
  return xml.split('<entry>').slice(1).map((e) => {
    const g = (re) => un((e.match(re) || [, ''])[1].trim());
    return {
      yt: g(/<yt:videoId>([\w-]{11})</), title: g(/<title>([^<]*)</).replace(/\s*#\S+/g, '').trim(),
      kind: /href="https:\/\/www\.youtube\.com\/shorts\//.test(e) ? 'short' : 'uzun', at: Date.parse(g(/<published>([^<]+)</)) || Date.now(),
    };
  }).filter((v) => v.yt && v.title);
}

/** Kanalda olup sitede olmayan videoları ekler. publish=false ise taslak olarak bırakır. */
export async function syncChannel({ publish }) {
  const id = set('channel_id');
  if (!/^UC[\w-]{22}$/.test(id)) throw new Error('Ayarlar bölümünde geçerli bir kanal kimliği yok.');
  const list = parseFeed(await (await grab(`https://www.youtube.com/feeds/videos.xml?channel_id=${id}`)).text());
  const have = new Set(all("SELECT yt FROM videos WHERE yt<>''").map((r) => r.yt));
  const fresh = list.filter((v) => !have.has(v.yt)).reverse();
  for (const v of fresh) {
    run(`INSERT INTO videos(slug,yt,title,kind,status,published_at,created) VALUES(?,?,?,?,?,?,?)`,
      uniqueSlug('videos', slugify(v.title)), v.yt, v.title, v.kind, publish ? 'yayinda' : 'taslak', v.at, Date.now());
  }
  return fresh.length;
}
