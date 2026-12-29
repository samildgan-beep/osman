// En küçük SMTP istemcisi: TLS (465) ile düz metin posta. .env içindeki SMTP_* değerleri yoksa kapalıdır.
import tls from 'node:tls';
import net from 'node:net';

const E = process.env;
export const mailReady = () => !!(E.SMTP_HOST && E.SMTP_FROM);
const b64 = (s) => Buffer.from(s, 'utf8').toString('base64');

export function sendMail(to, subject, text) {
  return new Promise((resolve, reject) => {
    if (!mailReady()) return reject(new Error('SMTP ayarlı değil'));
    if (/[\r\n<>]/.test(to)) return reject(new Error('Geçersiz alıcı'));
    const port = Number(E.SMTP_PORT || 465);
    const plain = E.SMTP_PLAIN === '1'; // yalnızca yerel test sunucusu için
    const sock = plain ? net.connect(port, E.SMTP_HOST) : tls.connect({ host: E.SMTP_HOST, port, servername: E.SMTP_HOST });
    const addr = (E.SMTP_FROM.match(/<([^>]+)>/) || [, E.SMTP_FROM])[1];
    const nameOf = (E.SMTP_FROM.match(/^(.*?)\s*</) || [])[1];
    const msg = [
      `From: ${nameOf ? `=?UTF-8?B?${b64(nameOf)}?= ` : ''}<${addr}>`, `To: <${to}>`, `Subject: =?UTF-8?B?${b64(subject)}?=`,
      `Date: ${new Date().toUTCString()}`, `Message-ID: <${Date.now()}.${Math.random().toString(36).slice(2)}@${addr.split('@')[1]}>`,
      'MIME-Version: 1.0', 'Content-Type: text/plain; charset=utf-8', 'Content-Transfer-Encoding: base64', '',
      b64(text).replace(/.{76}/g, '$&\r\n'), '.',
    ].join('\r\n');
    const steps = [[220, 'EHLO zaman-rehberi'], [250, null], [250, `MAIL FROM:<${addr}>`], [250, `RCPT TO:<${to}>`], [250, 'DATA'], [354, msg], [250, 'QUIT']];
    if (E.SMTP_USER) steps.splice(1, 1, [250, 'AUTH LOGIN'], [334, b64(E.SMTP_USER)], [334, b64(E.SMTP_PASS || '')], [235, null]);
    // null adımı: bir sonraki komutu aynı yanıta karşılık gönder
    const flat = [];
    for (let i = 0; i < steps.length; i++) {
      if (steps[i][1] === null) { flat.push([steps[i][0], steps[i + 1][1]]); i++; } else flat.push(steps[i]);
    }
    let buf = '', i = 0;
    const fail = (e) => { sock.destroy(); reject(e); };
    sock.setTimeout(15000, () => fail(new Error('SMTP zaman aşımı')));
    sock.on('error', fail);
    sock.on('data', (d) => {
      buf += d;
      let m;
      while ((m = buf.match(/^(?:\d{3}-[^\n]*\n)*(\d{3}) [^\n]*\n/))) {
        buf = buf.slice(m[0].length);
        if (i >= flat.length) return;
        const [code, cmd] = flat[i++];
        if (Number(m[1]) !== code) return fail(new Error(`SMTP ${m[0].trim()}`));
        sock.write(cmd + '\r\n');
        if (cmd === 'QUIT') { sock.end(); resolve(); }
      }
    });
  });
}
