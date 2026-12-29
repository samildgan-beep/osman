// Küçük ve güvenli Markdown çevirici. Girdi önce kaçışlanır; HTML asla geçmez.
import { esc, raw } from './core.js';

const okHref = (u) => /^(https?:\/\/|mailto:|\/(?!\/))/i.test(u);

function inline(text, o) {
  const stash = [];
  const keep = (html) => `\u0000${stash.push(html) - 1}\u0000`;
  const link = (href, label) => {
    const ext = /^https?:/i.test(href);
    const rel = o.rich ? 'noopener' : 'noopener nofollow ugc';
    return keep(`<a href="${href}"${ext ? ` target="_blank" rel="${rel}"` : ''}>${label}</a>`);
  };
  let s = esc(text);
  s = s.replace(/`([^`\n]+)`/g, (_, c) => keep(`<code>${c}</code>`));
  if (o.rich) {
    s = s.replace(/!\[([^\]\n]*)\]\((\/yukleme\/[\w.-]+)\)/g, (_, alt, src) =>
      keep(`<img src="${src}" alt="${alt}" loading="lazy">`));
  }
  s = s.replace(/\[([^\]\n]+)\]\(([^)\s]+)\)/g, (m, label, href) => (okHref(href) ? link(href, label) : m));
  s = s.replace(/https?:\/\/[^\s<\u0000]+/g, (u) => {
    const tail = (u.match(/(?:&quot;|&#39;|&gt;|[.,!?;:)])+$/) || [''])[0];
    const href = tail ? u.slice(0, -tail.length) : u;
    const label = href.replace(/^https?:\/\/(www\.)?/, '');
    return link(href, label.length > 60 ? label.slice(0, 57) + '…' : label) + tail;
  });
  s = s.replace(/(^|[\s(])@([a-z0-9_]{3,20})\b/g, (_, pre, u) => `${pre}${keep(`<a class="mention" href="/uye/${u}">@${u}</a>`)}`);
  s = s.replace(/\*\*([^*\n]+)\*\*/g, '<strong>$1</strong>').replace(/\*([^*\n]+)\*/g, '<em>$1</em>');
  s = s.replace(/\n/g, '<br>');
  // Bağlantı etiketi içinde saklanmış parça olabildiği için iki tur çözülür.
  for (let i = 0; i < 3 && s.includes('\u0000'); i++) s = s.replace(/\u0000(\d+)\u0000/g, (_, n) => stash[n] ?? '');
  return s;
}

function blocks(src, o) {
  const lines = src.split('\n');
  const out = [];
  let para = [];
  const flush = () => { if (para.length) { out.push(`<p>${inline(para.join('\n'), o)}</p>`); para = []; } };
  for (let i = 0; i < lines.length; i++) {
    const l = lines[i];
    if (/^```/.test(l)) {
      flush();
      const buf = [];
      while (++i < lines.length && !/^```/.test(lines[i])) buf.push(lines[i]);
      out.push(`<pre><code>${esc(buf.join('\n'))}</code></pre>`);
      continue;
    }
    if (!l.trim()) { flush(); continue; }
    const head = l.match(/^(#{1,4})\s+(.+)$/);
    if (head) {
      flush();
      const n = o.rich ? Math.min(4, Math.max(2, head[1].length)) : 4;
      out.push(`<h${n}>${inline(head[2], o)}</h${n}>`);
      continue;
    }
    if (/^(-{3,}|\*{3,})\s*$/.test(l)) { flush(); out.push('<hr>'); continue; }
    if (/^>\s?/.test(l)) {
      flush();
      const buf = [];
      while (i < lines.length && /^>\s?/.test(lines[i])) buf.push(lines[i++].replace(/^>\s?/, ''));
      i--;
      out.push(`<blockquote><p>${inline(buf.join('\n'), o)}</p></blockquote>`);
      continue;
    }
    const li = /^\s*([-*•]|\d{1,3}[.)])\s+/;
    if (li.test(l)) {
      flush();
      const ol = /^\s*\d/.test(l);
      const items = [];
      while (i < lines.length && li.test(lines[i]) && /^\s*\d/.test(lines[i]) === ol) items.push(lines[i++].replace(li, ''));
      i--;
      const tag = ol ? 'ol' : 'ul';
      out.push(`<${tag}>${items.map((t) => `<li>${inline(t, o)}</li>`).join('')}</${tag}>`);
      continue;
    }
    para.push(l);
  }
  flush();
  return out.join('\n');
}

const clean = (s) => String(s ?? '').replace(/\r\n?/g, '\n').replace(/\u0000/g, '');
/** Yazılar ve sayfalar: başlık ve görsel de serbest. */
export const mdRich = (s) => raw(blocks(clean(s), { rich: true }));
/** Üye gönderileri ve yorumlar. */
export const mdLite = (s) => raw(blocks(clean(s), { rich: false }));
/** Kart özetleri için düz metin. */
export const mdText = (s) => clean(s)
  .replace(/```[\s\S]*?```/g, ' ').replace(/!\[[^\]]*\]\([^)]*\)/g, ' ')
  .replace(/\[([^\]]+)\]\([^)]*\)/g, '$1').replace(/^\s*(#{1,4}|>)\s+/gm, '').replace(/^\s*([-*•]|\d+[.)])\s+/gm, '• ')
  .replace(/[*`]/g, '').replace(/\s+/g, ' ').trim();

export const mentions = (s) => [...new Set([...clean(s).matchAll(/(?:^|[\s(])@([a-z0-9_]{3,20})\b/g)].map((m) => m[1]))].slice(0, 10);

export const ytId = (s) => {
  const m = String(s ?? '').match(/(?:youtu\.be\/|youtube(?:-nocookie)?\.com\/(?:watch\?(?:[^\s#]*&)?v=|shorts\/|embed\/|live\/))([\w-]{11})(?![\w-])/);
  return m ? m[1] : /^[\w-]{11}$/.test(String(s ?? '').trim()) ? String(s).trim() : '';
};
export const ytInText = (s) => { const m = clean(s).match(/https?:\/\/\S*youtu\S+/); return m ? ytId(m[0]) : ''; };
