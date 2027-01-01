// Street Kings online sunucusu: eşleşme, maç aktarımı ve liderlik tablosu.
// PORT (8787) ve VERI (./veri) ortam değişkenleriyle ayarlanır.
import http from 'http'; import fs from 'fs'; import path from 'path'; import crypto from 'crypto'; import { WebSocketServer } from 'ws';
const PORT = +(process.env.PORT || 8787), HOST = process.env.HOST || '127.0.0.1', DIR = process.env.VERI || path.join(process.cwd(), 'veri'), FILE = path.join(DIR, 'oyuncular.json'), BOS = +(process.env.BOS_SN || 10) * 1000, TAKIM = 12, SURE = 180, GUNLUK = 3;
fs.mkdirSync(DIR, { recursive: true }); let P = {}; if (fs.existsSync(FILE)) P = JSON.parse(fs.readFileSync(FILE, 'utf8')); // bozuk dosyanın üzerine yazmamak için hata verip durur
const names = new Map(Object.values(P).map(p => [low(p.ad), p.id])); let dirty = false, rank = null;
function low(s) { return s.toLocaleLowerCase('tr'); }
const hash = s => crypto.createHash('sha256').update(s).digest('hex'), now = () => Date.now(), log = (...a) => console.log(new Date().toISOString(), ...a);
function save(sync) { if (!dirty) return; dirty = false; rank = null; const t = FILE + '.yeni'; fs.writeFileSync(t, JSON.stringify(P)); fs.renameSync(t, FILE); }
setInterval(save, 5000).unref(); for (const s of ['SIGTERM', 'SIGINT']) process.on(s, () => { save(); process.exit(0); });
const table = () => rank || (rank = Object.values(P).filter(p => p.m > 0).sort((a, b) => b.puan - a.puan || b.g - a.g || a.m - b.m)), place = p => { const i = table().indexOf(p); return i < 0 ? 0 : i + 1; }, pub = p => ({ ad: p.ad, puan: p.puan, m: p.m, g: p.g, b: p.b, y: p.y, sira: place(p) });
const srv = http.createServer((q, r) => { if (q.url === '/saglik') { r.writeHead(200, { 'content-type': 'application/json' }); r.end(JSON.stringify({ tamam: true, bagli: wss.clients.size, mac: games.size, oyuncu: Object.keys(P).length })); } else { r.writeHead(404); r.end(); } });
const wss = new WebSocketServer({ server: srv, maxPayload: 8192, perMessageDeflate: false }), rooms = new Map(), games = new Set(), ips = new Map(), regs = new Map(), pairs = new Map(); let wait = null;
const tx = (c, o) => { if (c && c.readyState === 1) c.send(JSON.stringify(o)); }, team = t => Number.isInteger(t) && t >= 0 && t < TAKIM ? t : 0;
const code = () => { let k; do k = String(crypto.randomInt(1000, 10000)); while (rooms.has(k)); return k; };
function leaveQueue(c) { if (wait === c) wait = null; if (c.oda) { rooms.delete(c.oda); c.oda = null; } }
function pair(a, b, puanli) { leaveQueue(a); leaveQueue(b); const t = [a.takim, b.takim]; if (t[0] === t[1]) t[1] = (t[1] + 1 + crypto.randomInt(TAKIM - 1)) % TAKIM; const g = { c: [a, b], puanli, t0: now(), skor: [null, null] }; games.add(g); g.c.forEach((c, i) => { c.mac = g; c.rol = i; tx(c, { t: 'mac', rol: i, takim: [t[i], t[1 - i]], sure: SURE, puanli, rakip: { ad: g.c[1 - i].p.ad, puan: g.c[1 - i].p.puan } }); }); log('maç', a.p.ad, b.p.ad, puanli ? 'puanlı' : 'dostluk'); }
// skor: [ev, konuk]; sonuç iki taraftan da aynı gelirse geçerlidir, maçtan kaçan kaybeder
function finish(g, skor, durum) {
  if (!games.delete(g)) return; clearTimeout(g.tm); const [a, b] = g.c.map(c => c.p), fark = [0, 0]; let say = g.puanli && !!skor;
  if (say) { const k = new Date().toISOString().slice(0, 10) + [a.id, b.id].sort().join(), n = (pairs.get(k) || 0) + 1; pairs.set(k, n); if (n > GUNLUK) { say = false; durum = 'sinir'; } }
  if (say) { const s = skor[0] === skor[1] ? .5 : skor[0] > skor[1] ? 1 : 0, d = Math.round(32 * (s - 1 / (1 + 10 ** ((b.puan - a.puan) / 400)))); fark[0] = d; fark[1] = -d; [a, b].forEach((p, i) => { p.puan = Math.max(100, p.puan + fark[i]); p.m++; const w = i ? 1 - s : s; p[w === 1 ? 'g' : w ? 'b' : 'y']++; p.gol += skor[i]; p.son = now(); }); dirty = true; rank = null; }
  g.c.forEach((c, i) => { c.mac = null; tx(c, { t: 'sonuc', durum, puanli: g.puanli, skor: skor ? [skor[i], skor[1 - i]] : null, fark: fark[i], ben: pub(c.p) }); });
}
function quit(c) { const g = c.mac; if (!g) return; const i = c.rol, o = g.skor[1 - i] || g.skor[i]; if (o) finish(g, o, 'tamam'); else finish(g, i ? [3, 0] : [0, 3], 'ayrildi'); }
const H = {
  giris(c, m) {
    if (c.p) return; let p; if (typeof m.id === 'string' && typeof m.anahtar === 'string' && Object.hasOwn(P, m.id) && P[m.id].h === hash(m.anahtar)) p = P[m.id]; let anahtar;
    if (!p) { if (m.ad === undefined) return tx(c, { t: 'hata', kod: 'kayit' }); const ad = String(m.ad).normalize('NFC').trim().replace(/\s+/g, ' '); if (!/^[\p{L}\p{N}][\p{L}\p{N} _.-]{1,13}[\p{L}\p{N}]$/u.test(ad)) return tx(c, { t: 'hata', kod: 'ad' }); if (names.has(low(ad))) return tx(c, { t: 'hata', kod: 'dolu' }); const k = new Date().getUTCDate() + c.ip, n = (regs.get(k) || 0) + 1; if (n > 10) return tx(c, { t: 'hata', kod: 'cok' }); regs.set(k, n); const id = crypto.randomUUID(); anahtar = crypto.randomBytes(24).toString('base64url'); p = P[id] = { id, h: hash(anahtar), ad, puan: 1000, m: 0, g: 0, b: 0, y: 0, gol: 0, son: now() }; names.set(low(ad), id); dirty = true; log('kayıt', ad); }
    for (const o of wss.clients) if (o !== c && o.p === p) { tx(o, { t: 'hata', kod: 'baska' }); drop(o); } c.p = p; tx(c, { t: 'hos', id: p.id, anahtar, ben: pub(p), bagli: wss.clients.size });
  },
  ara(c, m) { if (c.mac) return; leaveQueue(c); c.takim = team(m.takim); if (wait && wait.readyState === 1 && wait !== c) pair(wait, c, true); else { wait = c; tx(c, { t: 'sira' }); } },
  oda(c, m) { if (c.mac) return; leaveQueue(c); c.takim = team(m.takim); c.oda = code(); rooms.set(c.oda, c); tx(c, { t: 'oda', kod: c.oda }); },
  katil(c, m) { if (c.mac) return; if ((c.deneme = (c.deneme || 0) + 1) > 30) return drop(c); const o = rooms.get(String(m.kod)); if (!o || o === c || o.readyState !== 1) return tx(c, { t: 'hata', kod: 'oda' }); c.takim = team(m.takim); pair(o, c, false); },
  iptal(c) { leaveQueue(c); }, cik(c) { quit(c); }, p(c) { tx(c, { t: 'p' }); },
  tablo(c) { tx(c, { t: 'tablo', liste: table().slice(0, 50).map(pub), ben: c.p ? pub(c.p) : null }); },
  son(c, m) { const g = c.mac; if (!g) return; const s = m.skor; if (!Array.isArray(s) || s.length !== 2 || !s.every(x => Number.isInteger(x) && x >= 0 && x < 100)) return; if (now() - g.t0 < SURE * 800 && !process.env.DENEME) return; g.skor[c.rol] = c.rol ? [s[1], s[0]] : s; const [a, b] = g.skor; if (a && b) finish(g, a[0] === b[0] && a[1] === b[1] ? a : null, a[0] === b[0] && a[1] === b[1] ? 'tamam' : 'uyusmadi'); else g.tm = setTimeout(() => finish(g, null, 'uyusmadi'), 20000); }
};
function drop(c) { leaveQueue(c); quit(c); c.p = null; c.terminate(); }
wss.on('connection', (c, q) => {
  c.ip = String(q.headers['x-forwarded-for'] || q.socket.remoteAddress).split(',').pop().trim(); const n = (ips.get(c.ip) || 0) + 1; ips.set(c.ip, n); c.on('close', () => { const k = ips.get(c.ip) - 1; k > 0 ? ips.set(c.ip, k) : ips.delete(c.ip); leaveQueue(c); quit(c); }); c.on('error', () => { }); if (n > 30) return c.terminate(); c.son = now(); c.say = 0;
  c.on('message', (d, bin) => { c.son = now(); if (bin || ++c.say > 150) return drop(c); const s = d.toString(); if (s[0] === 'R') { const o = c.mac && c.mac.c[1 - c.rol]; if (o && o.readyState === 1 && o.bufferedAmount < 65536) o.send(s); return; } let m; try { m = JSON.parse(s); } catch (e) { return drop(c); } if (!m || typeof m.t !== 'string' || !Object.hasOwn(H, m.t) || !c.p && !['giris', 'p', 'tablo'].includes(m.t)) return; try { H[m.t](c, m); } catch (e) { log('hata', m.t, e.stack); } });
});
setInterval(() => { const t = now(); for (const c of wss.clients) { c.say = 0; if (t - c.son > BOS) drop(c); } }, 1000).unref(); setInterval(() => { regs.clear(); const d = new Date().toISOString().slice(0, 10); for (const k of pairs.keys()) if (!k.startsWith(d)) pairs.delete(k); }, 864e5).unref();
srv.listen(PORT, HOST, () => log('sunucu hazır', HOST + ':' + PORT));
