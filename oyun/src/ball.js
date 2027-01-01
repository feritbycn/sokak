import { Vector3 } from 'three';
export const RB = .11, ROLL = 2.6, G = 9.81, F = { L: 15, W: 9, gw: 2, gh: 2.2, H: 3.2 };
export const flat = (a, b) => Math.hypot(a.x - b.x, a.z - b.z);
export function ballistic(a, b, T, ground) { T = Math.max(T, .03); const d = new Vector3().subVectors(b, a), v = d.clone().divideScalar(T); if (ground) { d.y = 0; const s = d.length(); if (s < 1e-4) return d.set(0, 0, 0); const k = .5 * ROLL * T * T; v.copy(d).multiplyScalar((s + (s > k * .5 ? k : 0)) / T / s); return v; } v.y += .5 * G * T; return v; }
export class Ball {
  constructor() { this.p = new Vector3(0, RB, 0); this.v = new Vector3(); this.curve = 0; this.owner = null; this.last = null; this.lastT = 0; this.hold = null; this.ign = new Map(); this.time = 0; this.on = {}; this.shock = false; this.goal = -1; this.rot = new Vector3(); }
  emit(n, ...a) { if (this.on[n]) this.on[n](...a); }
  ignore(p, t) { if (p) this.ign.set(p, this.time + t); }
  setOwner(p) { if (this.owner === p) return; if (this.owner) this.ignore(this.owner, .3); this.owner = p; }
  strike(by, v, curve = 0) { this.hold = null; this.v.copy(v); this.curve = curve; this.last = by; this.lastT = this.time; this.ignore(by, .3); this.emit('touch', by); }
  grab(by, fn) { this.rot.set(0, 0, 0); this.hold = fn; this.owner = by; this.last = by; this.lastT = this.time; this.curve = 0; }
  place(p) { this.hold = null; this.owner = null; this.p.copy(p); this.v.set(0, 0, 0); this.curve = 0; this.shock = false; }
  get grounded() { return this.p.y < RB + .05; }
  roll(p, v, dt) { if (p.y <= RB + .02 && Math.abs(v.y) < .7) { const s = Math.hypot(v.x, v.z), n = Math.max(0, s - ROLL * dt); if (s > 0) { v.x *= n / s; v.z *= n / s; } v.y = 0; p.y = RB; return true; } v.y -= G * dt; return false; }
  predict(t) { const p = this.p.clone(), v = this.v.clone(), dt = .02; for (let a = 0; a < t; a += dt) { this.roll(p, v, dt); p.addScaledVector(v, dt); if (p.y < RB) { p.y = RB; v.y = -v.y * .6; } if (Math.abs(p.x) > F.W - RB) { p.x = Math.sign(p.x) * (F.W - RB); v.x *= -.7; } } return p; }
  step(dt, players) {
    this.time += dt; const p = this.p, v = this.v;
    if (this.hold && !this.owner) this.hold = null; if (this.hold) { this.rot.set(0, 0, 0); const t = this.hold(), d = t.sub(p); v.copy(d).multiplyScalar(.6 / dt); if (v.length() > 22) v.setLength(22); p.addScaledVector(v, dt); return; }
    const n = Math.max(1, Math.ceil(v.length() * dt / .09)), h = dt / n;
    for (let i = 0; i < n; i++) {
      if (!this.roll(p, v, h) && v.lengthSq() > 1) { const c = this.curve * .055 * h, x = v.x; v.x += v.z * c; v.z -= x * c; v.multiplyScalar(1 - v.length() * .0035 * h); } this.curve -= Math.sign(this.curve) * Math.min(Math.abs(this.curve), .45 * h); p.addScaledVector(v, h);
      if (p.y < RB) { p.y = RB; if (v.y < -.7) { if (this.shock) { this.shock = false; this.emit('shock', p); } if (v.y < -2) this.emit('bounce', -v.y); v.y = -v.y * .6; v.x *= .97; v.z *= .97; } else v.y = 0; }
      this.walls(p, v); if (players) for (const q of players) this.body(q);
    }
    this.rot.set(v.z, 0, -v.x).multiplyScalar(dt / RB);
  }
  walls(p, v) {
    const hit = (ax, s) => { const o = v[ax]; if (o * s > 0) { if (Math.abs(o) > 2.5) this.emit('wall', Math.abs(o)); v[ax] = -o * .7; } };
    const mouth = Math.abs(p.x) < F.gw - RB && p.y < F.gh - RB, zz = Math.abs(p.z), s = Math.sign(p.z);
    if (zz > F.L - RB - .05 && zz < F.L + .2 && !(Math.abs(p.x) < F.gw - .2 && p.y < F.gh - .2)) { // direkler
      for (const sx of [-1, 1]) { const dx = p.x - sx * F.gw, dz = p.z - s * F.L, d = Math.hypot(dx, dz), R = RB + .05; if (d < R && p.y < F.gh) { const nx = dx / (d || 1), nz = dz / (d || 1), q = v.x * nx + v.z * nz; p.x = sx * F.gw + nx * R; p.z = s * F.L + nz * R; if (q < 0) { v.x -= 1.7 * q * nx; v.z -= 1.7 * q * nz; this.emit('post', -q); } return; } }
      if (Math.abs(p.x) < F.gw) { const dy = p.y - F.gh, dz = p.z - s * F.L, d = Math.hypot(dy, dz), R = RB + .05; if (d < R) { const ny = dy / (d || 1), nz = dz / (d || 1), q = v.y * ny + v.z * nz; p.y = F.gh + ny * R; p.z = s * F.L + nz * R; if (q < 0) { v.y -= 1.7 * q * ny; v.z -= 1.7 * q * nz; this.emit('post', -q); } return; } }
    }
    if (zz > F.L - RB && zz <= F.L + .12 && !mouth && !this.inGoal) { p.z = s * (F.L - RB); hit('z', s); }
    if (zz > F.L + RB && mouth) { if (this.goal < 0) { this.goal = s > 0 ? 1 : 0; this.inGoal = true; } }
    if (this.inGoal) { if (zz > F.L + 1.5) { p.z = s * (F.L + 1.5); v.z *= -.12; v.x *= .5; } if (Math.abs(p.x) > F.gw - RB) { p.x = Math.sign(p.x) * (F.gw - RB); v.x *= -.2; } if (p.y > F.gh - RB) { p.y = F.gh - RB; v.y *= -.2; } v.multiplyScalar(.985); if (zz < F.L - .3) this.inGoal = false; return; }
    if (Math.abs(p.x) > F.W - RB) { p.x = Math.sign(p.x) * (F.W - RB); hit('x', Math.sign(p.x)); } if (zz > F.L + .12) { p.z = s * (F.L - RB); hit('z', s); }
  }
  body(q) { const t = this.ign.get(q); if (t !== undefined) { if (t > this.time) return; this.ign.delete(q); } if (this.owner === q || q.down) return; const p = this.p, dx = p.x - q.pos.x, dz = p.z - q.pos.z, R = q.radius + RB, d = Math.hypot(dx, dz); if (d > R || p.y > q.info.height) return; const nx = dx / (d || 1), nz = dz / (d || 1), v = this.v, r = (v.x - q.vel.x) * nx + (v.z - q.vel.z) * nz; p.x = q.pos.x + nx * R; p.z = q.pos.z + nz * R; if (r < 0) { v.x -= 1.35 * r * nx; v.z -= 1.35 * r * nz; v.multiplyScalar(.75); this.last = q; if (this.owner && this.owner !== q) this.setOwner(null); this.emit('body', q, -r); } }
}
