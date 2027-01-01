// Online bağlantı ve konuk tarafının maç kopyası. Maçı ev sahibinin telefonu hesaplar, konuk anlık durumu izler.
import { Vector3 } from 'three';
import { Ball, RB } from './ball.js';
import { Player, wrap } from './player.js';
import { Lib } from './anim.js';
const KEY = 'sk-online', r2 = (v, k = 100) => Math.round(v * k), lerp = (a, b, k) => a + (b - a) * k;
export const Net = {
  url: '', ws: null, me: null, rtt: 0, on: () => { }, peer: () => { }, kim() { try { return JSON.parse(localStorage.getItem(KEY)) || {}; } catch (e) { return {}; } },
  open(ad) {
    if (!this.url) return this.on('yok'); if (this.ws && this.ws.readyState < 2) { if (this.ws.readyState === 1) this.hi(ad); else this.ad = ad; return; } this.ad = ad; const w = this.ws = new WebSocket(this.url), dead = setTimeout(() => w.close(), 9000);
    w.onopen = () => { clearTimeout(dead); this.hi(this.ad); this.tm = setInterval(() => { this.pt = performance.now(); this.tx({ t: 'p' }); }, 3000); };
    w.onmessage = e => { const s = e.data; if (s[0] === 'R') return this.peer(JSON.parse(s.slice(1))); const m = JSON.parse(s); if (m.t === 'p') { this.rtt = performance.now() - this.pt; return; } if (m.t === 'hos') { const k = this.kim(); if (m.anahtar) { k.id = m.id; k.anahtar = m.anahtar; try { localStorage.setItem(KEY, JSON.stringify(k)); } catch (_) { } } this.me = m.ben; } if (m.ben && (m.t === 'sonuc' || m.t === 'tablo')) this.me = m.ben; this.on(m.t, m); };
    w.onclose = () => { clearTimeout(dead); clearInterval(this.tm); if (this.ws === w) { this.ws = null; this.on('koptu'); } };
  },
  hi(ad) { this.tx({ t: 'giris', ...this.kim(), ad: ad || undefined }); }, get up() { return !!this.ws && this.ws.readyState === 1 && !!this.me; },
  tx(o) { if (this.ws && this.ws.readyState === 1) this.ws.send(JSON.stringify(o)); }, rel(o) { if (this.ws && this.ws.readyState === 1) this.ws.send('R' + JSON.stringify(o)); }, close() { const w = this.ws; this.ws = null; if (w) { clearInterval(this.tm); w.close(); } }
};
// ---- ev sahibi: durum paketi
let NI; const clipIx = n => { if (!NI) { NI = {}; Lib.clips.forEach((c, i) => NI[c.name] = i); } return NI[n]; };
export class Host {
  constructor(m) { this.m = m; this.ev = []; this.last = 0; this.inp = { move: { x: 0, z: 0 }, sprint: false, defend: false, shootHeld: false, shootDown: false, passDown: false, skillDown: false, powerDown: false, swap: false, chip: false }; this.held = false; this.tap = 0; }
  enc(a) { const i = this.m.all.indexOf(a); return i >= 0 ? { p: i } : a && a.isVector3 ? { v: [r2(a.x), r2(a.y), r2(a.z)] } : a; }
  fx(n, a) { this.ev.push([n, ...a.map(x => this.enc(x))]); } sfx(k, v) { if (v > .05) this.ev.push(['~', k, r2(v)]); }
  input(d) { const I = this.inp, [x, z, f, e] = d; I.move.x = Math.max(-1, Math.min(1, x / 100 || 0)); I.move.z = Math.max(-1, Math.min(1, z / 100 || 0)); I.sprint = !!(f & 1); I.defend = !!(f & 2); this.held = !!(f & 4); if (e & 1) { I.shootDown = true; this.tap = 2; } if (e & 2) I.passDown = true; if (e & 4) I.skillDown = true; if (e & 8) I.powerDown = true; if (e & 16) I.swap = true; }
  pre() { this.inp.shootHeld = this.held || this.tap-- > 0; } post() { const I = this.inp; I.shootDown = I.passDown = I.skillDown = I.powerDown = I.swap = false; }
  send(now, force) {
    if (!force && now - this.last < 48) return; this.last = now; const m = this.m, b = m.ball, o = b.owner ? m.all.indexOf(b.owner) : -1, a = [r2(m.clock, 1000), 'kick,play,goal,end'.split(',').indexOf(m.state), r2(m.time, 10), m.score[0], m.score[1], m.all.indexOf(m.curs[1]), m.chging[1] ? r2(m.chg[1]) : -1, o, b.hold ? 1 : 0, r2(b.p.x), r2(b.p.y), r2(b.p.z), r2(b.v.x, 10), r2(b.v.y, 10), r2(b.v.z, 10)];
    for (const p of m.all) { const A = p.anim; a.push(r2(p.pos.x), r2(p.pos.z), r2(wrap(p.yaw), 1000), r2(p.vel.x, 20), r2(p.vel.z, 20), A.cur ? clipIx(A.cur.name) : -1, A.seq || 0, r2(A.t), r2(A.spd), r2(p.stamina), r2(p.power)); } Net.rel({ s: a, e: this.ev.length ? this.ev : undefined }); this.ev = [];
  }
}
const H = 15, W = 11, GEC = .11;
// ---- konuk: saha 180° çevrilir, böylece kendi takımı hep aşağıdan yukarı oynar
export class Remote {
  constructor(home, away, heads, hooks) { this.ball = new Ball(); this.hooks = hooks; this.auto = false; this.online = true; this.time = 180; this.total = 180; this.score = [0, 0]; this.state = 'kick'; this.clock = 0; this.charge = 0; this.charging = false; this.bounds = { x: 99, z: 99 }; this.powerRate = 0; this.squads = [home, away].map((t, i) => t.map(p => new Player(p, heads[p.id], i, this))); this.all = [...this.squads[0], ...this.squads[1]]; this.cur = this.squads[0][3]; this.buf = []; this.q = []; this.at = 0; this.all.forEach((p, i) => { p.pos.set(i % 4 * 2 - 3, 0, p.team ? 6 : -6); p.sq = -1; }); }
  log() { } sfx() { } onContact() { } skill() { return 1; } human() { return false; }
  push(m) { const s = m.s; if (this.buf.length && s[0] < this.buf.at(-1)[0]) return; this.buf.push(s); this.at = performance.now(); if (m.e) this.q.push([s[0], m.e]); if (this.buf.length > 40) this.buf.shift(); if (!this.on) { this.on = true; this.rt = s[0] / 1000; } }
  get lag() { return this.on ? (performance.now() - this.at) / 1000 : 0; }
  dec(x) { return x && x.p !== undefined ? this.all[(x.p + 4) % 8] : x && x.v ? new Vector3(-x.v[0] / 100, x.v[1] / 100, -x.v[2] / 100) : x; }
  events() { while (this.q.length && this.q[0][0] / 1000 <= this.rt) for (const e of this.q.shift()[1]) { const n = e[0]; if (n === '~') { this.hooks.sfx(e[1], e[2] / 100); continue; } if (n === 'end') { const st = e[1]; this.all.forEach((p, i) => { const q = st[(i + 4) % 8]; p.stat = { shots: q[0], passes: q[1], saves: q[2], tackles: q[3] }; p.goals = q[4]; }); this.state = 'end'; this.score = [e[2][1], e[2][0]]; this.hooks.fx('end'); continue; } const a = e.slice(1).map(x => this.dec(x)); if ((n === 'say' || n === 'goal') && a[1] >= 0) a[1] = 1 - a[1]; this.hooks.fx(n, ...a); } }
  step(dt) {
    const B = this.buf; if (!this.on) { for (const p of this.all) p.animate(dt); return; } const L = B.at(-1)[0] / 1000, tg = L + Math.min(.15, this.lag) - GEC; this.rt += dt; const df = tg - this.rt; this.rt = Math.abs(df) > .4 ? tg : this.rt + df * .06; if (this.rt > L + .05) this.rt = L + .05; while (B.length > 2 && B[1][0] / 1000 <= this.rt) B.shift(); const a = B[0], b = B[1] || a, D = b[0] - a[0], k = D > 0 ? Math.max(0, Math.min(1.3, (this.rt * 1000 - a[0]) / D)) : 0, g = i => lerp(a[i], b[i], k);
    this.clock = this.rt; if (this.state !== 'end') { this.state = ['kick', 'play', 'goal', 'end'][a[1]]; this.score[0] = a[4]; this.score[1] = a[3]; this.time = a[2] / 10; } this.cur = this.all[(a[5] + 4) % 8] || this.cur; this.charging = a[6] >= 0; this.charge = Math.max(0, a[6] / 100); const q = this.ball; q.time += dt; q.p.set(-g(9) / 100, Math.max(RB, g(10) / 100), -g(11) / 100); q.v.set(-a[12] / 10, a[13] / 10, -a[14] / 10); q.owner = a[7] < 0 ? null : this.all[(a[7] + 4) % 8]; if (a[8]) q.rot.set(0, 0, 0); else q.rot.set(q.v.z, 0, -q.v.x).multiplyScalar(dt / RB);
    this.all.forEach((p, i) => {
      const o = H + (i + 4) % 8 * W, A = p.anim; p.pos.set(-g(o) / 100, 0, -g(o + 1) / 100); p.yaw = a[o + 2] / 1000 + wrap((b[o + 2] - a[o + 2]) / 1000) * k + Math.PI; p.vel.set(-g(o + 3) / 20, 0, -g(o + 4) / 20); p.stamina = a[o + 9] / 100; A.fatigue = 1 - p.stamina; p.power = a[o + 10] / 100; const c = a[o + 5], sq = a[o + 6], t = a[o + 7] / 100 + (this.rt - a[0] / 1000) * a[o + 8] / 100;
      if (c >= 0) { const C = Lib.clips[c]; if (sq !== p.sq) { p.sq = sq; if (C.loop || t < C.duration - .05) { A.play(C.name, .1, a[o + 8] / 100); A.t = Math.max(0, t - dt); } } else if (A.cur === C && Math.abs(A.t - t) > .12) A.t = Math.max(0, t); } else if (A.cur) A.stop(.16); p.animate(dt);
    }); this.events();
  }
}
