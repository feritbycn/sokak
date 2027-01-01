// Ortak animasyon kütüphanesi: kanonik yerel dönüşler her karakterin iskeletine oran bağımsız uygulanır.
import { Object3D, Quaternion, Vector3, Matrix4 } from 'three';
export const Lib = {
  ready: false,
  init(data, buf) { Object.assign(this, data); this.raw = new Int16Array(buf); this.map = {}; for (const c of data.clips) this.map[c.name] = c; this.N = data.bones.length; this.ix = {}; data.bones.forEach((b, i) => this.ix[b] = i); this.ready = true; },
  get(n) { return this.map[n]; },
  sample(c, t, out) { // out: Float32Array(N*4+3)
    const S = this.stride, r = this.raw, L = c.duration; if (c.loop) { t %= L; if (t < 0) t += L; } else t = Math.min(Math.max(t, 0), L);
    let f = t * (c.n - 1) / L, i = Math.min(c.n - 2, f | 0), k = f - i, a = c.o + i * S, b = a + S, m = this.N * 4;
    for (let j = 0; j < m; j += 4) {
      const ax = r[a + j], ay = r[a + j + 1], az = r[a + j + 2], aw = r[a + j + 3]; let bx = r[b + j], by = r[b + j + 1], bz = r[b + j + 2], bw = r[b + j + 3];
      if (ax * bx + ay * by + az * bz + aw * bw < 0) { bx = -bx; by = -by; bz = -bz; bw = -bw; }
      out[j] = (ax + (bx - ax) * k) / 32767; out[j + 1] = (ay + (by - ay) * k) / 32767; out[j + 2] = (az + (bz - az) * k) / 32767; out[j + 3] = (aw + (bw - aw) * k) / 32767;
    }
    for (let j = m; j < m + 3; j++) out[j] = (r[a + j] + (r[b + j] - r[a + j]) * k) / 8000;
    return out;
  },
  root(c, t) { // [sağ, ileri, yaw°]
    const T = c.rootT, n = T.length; if (!n) return [0, 0, 0]; if (t <= T[0]) return [c.rootX[0], c.rootZ[0], c.rootYaw[0]];
    for (let i = 1; i < n; i++) if (t <= T[i]) { const k = (t - T[i - 1]) / (T[i] - T[i - 1]); const l = a => a[i - 1] + (a[i] - a[i - 1]) * k; return [l(c.rootX), l(c.rootZ), l(c.rootYaw)]; }
    return [c.rootX[n - 1], c.rootZ[n - 1], c.rootYaw[n - 1]];
  }
};
const _q = new Quaternion(), _q2 = new Quaternion(), _v = new Vector3(), _v2 = new Vector3(), _v3 = new Vector3(), _v4 = new Vector3(), DOWN = new Vector3(0, -1, 0);
export const UPPER = new Set(['Spine', 'Chest', 'Neck', 'Head', 'LeftShoulder', 'LeftUpperArm', 'LeftLowerArm', 'LeftHand', 'LeftFingers', 'LeftThumb', 'RightShoulder', 'RightUpperArm', 'RightLowerArm', 'RightHand', 'RightFingers', 'RightThumb']);
export class Rig {
  constructor(head) {
    this.head = head; this.root = new Object3D(); this.bones = []; this.by = {}; const J = head.joint, P = i => new Vector3(J[i * 3], J[i * 3 + 1], J[i * 3 + 2]), ix = {}; head.bones.forEach((b, i) => ix[b] = i);
    head.bones.forEach((b, i) => { const o = new Object3D(); o.name = b; const p = head.parent[i]; o.position.copy(P(i)); if (p >= 0) { o.position.sub(P(p)); this.bones[p].add(o); } else this.root.add(o); this.bones.push(o); this.by[b] = o; });
    this.hip = P(ix.Hips); const d = (a, b) => P(ix[a]).distanceTo(P(ix[b])); this.leg = d('RightUpperLeg', 'RightLowerLeg') + d('RightLowerLeg', 'RightFoot') + P(ix.RightFoot).y; this.scale = this.leg / Lib.refLeg; this.ankle = P(ix.RightFoot).y;
    // bağlama pozu (A-poz) -> kanonik (uzuv aşağı) hizalama
    const ch = {}; for (const s of ['Left', 'Right']) Object.assign(ch, { [s + 'UpperArm']: s + 'LowerArm', [s + 'LowerArm']: s + 'Hand', [s + 'UpperLeg']: s + 'LowerLeg', [s + 'LowerLeg']: s + 'Foot' });
    const A = head.bones.map((b, i) => ch[b] ? new Quaternion().setFromUnitVectors(P(ix[ch[b]]).sub(P(i)).normalize(), DOWN) : null); head.bones.forEach((b, i) => { if (!A[i]) A[i] = /Hand|Fingers|Thumb/.test(b) ? A[ix[(b[0] === 'L' ? 'Left' : 'Right') + 'LowerArm']] : new Quaternion(); });
    this.post = A; this.pre = head.bones.map((b, i) => head.parent[i] >= 0 ? A[head.parent[i]].clone().invert() : new Quaternion()); this.inv = head.bones.map((b, i) => new Matrix4().makeTranslation(-J[i * 3], -J[i * 3 + 1], -J[i * 3 + 2])); this.map = head.bones.map(b => Lib.ix[b]);
  }
  apply(p) { const B = this.bones, m = Lib.N * 4, s = this.scale; for (let i = 0; i < B.length; i++) { const j = this.map[i] * 4; _q.set(p[j], p[j + 1], p[j + 2], p[j + 3]).normalize(); B[i].quaternion.copy(this.pre[i]).multiply(_q).multiply(this.post[i]); } B[0].position.set(this.hip.x + p[m] * s, this.hip.y + p[m + 1] * s, this.hip.z + p[m + 2] * s); }
  update() { this.root.updateMatrixWorld(true); }
  pos(n, v = new Vector3()) { return v.setFromMatrixPosition(this.by[n].matrixWorld); }
  worldRotate(o, q) { o.parent.getWorldQuaternion(_q2); const inv = _q2.clone().invert(); o.quaternion.premultiply(inv.clone().multiply(q).multiply(_q2)); o.updateMatrixWorld(true); }
  // iki kemikli analitik IK; diz/dirsek mevcut bükülme yönünü korur
  ik(a, b, c, target, w, pole) {
    if (w <= .001) return; const A = this.by[a], B = this.by[b], C = this.by[c], pa = this.pos(a, _v).clone(), pb = this.pos(b, _v2).clone(), pc = this.pos(c, _v3).clone(), cq = C.getWorldQuaternion(new Quaternion()); const t = pc.clone().lerp(target, w), l1 = pa.distanceTo(pb), l2 = pb.distanceTo(pc), n = t.clone().sub(pa), L = Math.min(Math.max(n.length(), Math.abs(l1 - l2) + .001), (l1 + l2) * .998); n.normalize();
    const pl = pb.clone().sub(pa.clone().add(pc).multiplyScalar(.5)); if (pl.lengthSq() < 1e-5) pl.copy(pole); pl.addScaledVector(n, -pl.dot(n)); if (pl.lengthSq() < 1e-8) return; pl.normalize(); const cs = Math.min(1, Math.max(-1, (l1 * l1 + L * L - l2 * l2) / (2 * l1 * L))), k = pa.clone().addScaledVector(n, cs * l1).addScaledVector(pl, Math.sqrt(1 - cs * cs) * l1), e = pa.clone().addScaledVector(n, L);
    this.worldRotate(A, new Quaternion().setFromUnitVectors(pb.sub(pa).normalize(), k.clone().sub(pa).normalize())); const b2 = this.pos(b, _v4).clone(), c2 = this.pos(c, _v3).clone(); this.worldRotate(B, new Quaternion().setFromUnitVectors(c2.sub(b2).normalize(), e.sub(b2).normalize())); C.parent.getWorldQuaternion(_q2); C.quaternion.copy(_q2.invert().multiply(cq)); C.updateMatrixWorld(true);
  }
}
const FW = { Normal: ['Run', 'Sprint'], Heavy: ['Run_Heavy', 'Sprint_Heavy'], Agile: ['Run_Agile', 'Sprint_Agile'] };
export class Animator {
  constructor(rig, info) { this.rig = rig; const n = Lib.stride; this.pose = new Float32Array(n); this.tmp = new Float32Array(n); this.from = new Float32Array(n); this.fade = 0; this.fadeT = 0; this.phase = Math.random(); this.time = Math.random() * 4; this.cur = null; this.t = 0; this.spd = 1; this.keeper = info.position === 0; this.style = FW[info.style]; this.up = null; this.upT = 0; this.upW = 0; this.idleIn = 1.5 + Math.random() * 6; this.fatigue = 0; this.ball = 0; this.lean = 0; this.look = null; this.lw = 0; this.cycle = .7; this.mask = Lib.bones.map(b => UPPER.has(b)); this.first = true; }
  get busy() { return !!this.cur; }
  blendFrom(f) { this.from.set(this.pose); this.fade = this.fadeT = Math.max(.001, f); }
  play(n, fade = .09, spd = 1, end = null) { const c = Lib.get(n); if (!c) { console.error('klip yok', n); return false; } this.blendFrom(fade); this.seq = ((this.seq || 0) + 1) % 1000; this.cur = c; this.t = 0; this.spd = spd; this.end = end; this.up = null; return true; }
  stop(f = .16) { if (!this.cur) return; this.cur = null; this.end = null; this.blendFrom(f); this.idleIn = 2 + Math.random() * 5; }
  add(out, c, t, w) { if (w <= .001) return; const s = Lib.sample(c, t, this.tmp), m = Lib.N * 4; if (this.acc === 0) { for (let i = 0; i < out.length; i++) out[i] = s[i] * w; } else { for (let j = 0; j < m; j += 4) { const d = out[j] * s[j] + out[j + 1] * s[j + 1] + out[j + 2] * s[j + 2] + out[j + 3] * s[j + 3], g = d < 0 ? -w : w; out[j] += s[j] * g; out[j + 1] += s[j + 1] * g; out[j + 2] += s[j + 2] * g; out[j + 3] += s[j + 3] * g; } for (let j = m; j < m + 3; j++) out[j] += s[j] * w; } this.acc += w; }
  // vr: sağ hız, vf: ileri hız (m/sn, karakter ölçeğinden arındırılmış)
  locomotion(dt, vr, vf) {
    const s = Math.hypot(vr, vf), P = this.pose, L = []; this.time += dt; const idle = this.keeper ? 'GKReady' : this.fatigue > .75 ? 'TiredBreathe' : 'Idle', b = this.ball && !this.keeper;
    const fw = b ? [['DribbleSlow', 1.45], [this.ball === 1 ? 'DribbleRight' : this.ball === 2 ? 'DribbleLeft' : 'DribbleInside', 3], ['DribbleRun', 5], ['DribbleSprint', 7]] : [['WalkSlow', .9], ['Walk', 1.45], ['Jog', 3], [this.fatigue > .8 ? 'Run_Tired' : this.style[0], this.fatigue > .8 ? 4 : 5], [this.style[1], Lib.get(this.style[1]).velZ], ['SprintMax', 8.4]];
    let side = s > .05 ? Math.min(1, Math.max(0, (Math.abs(vr) / s - .35) / .45)) : 0; const back = vf < -.1; const line = (arr, w) => { if (s <= arr[0][1]) { const k = s / arr[0][1]; L.push([idle, w * (1 - k), 0], [arr[0][0], w * k, 1]); return; } for (let i = 1; i < arr.length; i++) if (s <= arr[i][1] || i === arr.length - 1) { const k = Math.min(1, (s - arr[i - 1][1]) / (arr[i][1] - arr[i - 1][1])); L.push([arr[i - 1][0], w * (1 - k), 1], [arr[i][0], w * k, 1]); return; } };
    line(back ? [['WalkBack', 1.1], ['RunBack', 3]] : fw, 1 - side); if (side > 0) line([[this.keeper ? (vr > 0 ? 'GKShuffleRight' : 'GKShuffleLeft') : vr > 0 ? 'StrafeRight' : 'StrafeLeft', 2.2], [this.keeper ? (vr > 0 ? 'GKShuffleRight' : 'GKShuffleLeft') : vr > 0 ? 'StrafeRight' : 'StrafeLeft', 2.3]], side);
    let st = 0, sw = 0, du = 0; for (const [n, w, m] of L) if (m && w > 0) { const c = Lib.get(n); st += Math.hypot(c.velX, c.velZ) * c.duration * w; du += c.duration * w; sw += w; } if (sw > 0) { st /= sw; this.cycle = s > .2 ? st / s : 1; this.phase = (this.phase + (s > .05 ? s * dt / st : 0)) % 1; } // adım uzunluğu = gerçek yol: ayak kaymaz
    this.acc = 0; for (const [n, w, m] of L) { const c = Lib.get(n); this.add(P, c, m ? this.phase * c.duration : this.time, w); }
  }
  update(dt, vr, vf) {
    const P = this.pose, m = Lib.N * 4; let ended = null;
    if (this.cur) { this.t += dt * this.spd; if (!this.cur.loop && this.t >= this.cur.duration - .01) { ended = this.end || (() => { }); const c = this.cur; this.acc = 0; this.add(P, c, c.duration, 1); this.stop(.18); } }
    if (this.cur) { this.acc = 0; this.add(P, this.cur, this.t, 1); } else {
      this.locomotion(dt, vr, vf);
      this.idleIn -= dt; if (this.idleIn < 0 && !this.keeper) { this.idleIn = 3.5 + Math.random() * 6; const A = this.fatigue > .7 ? ['TiredKnees', 'TiredBreathe'] : ['ShiftWeight', 'TrackBall', 'CallForPass', 'PointSpace', 'Shout', 'PointMark', 'FixJersey', 'LookRight', 'LookLeft', 'Breathe']; if (!this.noIdle && Math.hypot(vr, vf) < 4) { this.up = Lib.get(A[Math.random() * A.length | 0]); this.upT = 0; } }
      if (this.up) { this.upT += dt; const d = Math.min(this.up.duration, 3.2), w = Math.min(1, this.upT / .25, (d - this.upT) / .3); if (w <= 0) this.up = null; else { const s = Lib.sample(this.up, this.upT, this.tmp); for (let i = 0; i < Lib.N; i++) if (this.mask[i]) { const j = i * 4, dd = P[j] * s[j] + P[j + 1] * s[j + 1] + P[j + 2] * s[j + 2] + P[j + 3] * s[j + 3], g = dd < 0 ? -w : w; for (let k = 0; k < 4; k++) P[j + k] = P[j + k] * (1 - w) + s[j + k] * g; } } }
    }
    if (this.fade > 0 && !this.first) { this.fade -= dt; const k = Math.max(0, this.fade / this.fadeT), w = k * k * (3 - 2 * k), F = this.from; for (let j = 0; j < m; j += 4) { const d = P[j] * F[j] + P[j + 1] * F[j + 1] + P[j + 2] * F[j + 2] + P[j + 3] * F[j + 3], g = d < 0 ? -w : w; for (let i = j; i < j + 4; i++) P[i] = P[i] * (1 - w) + F[i] * g; } for (let j = m; j < m + 3; j++) P[j] = P[j] * (1 - w) + F[j] * w; }
    for (let j = 0; j < m; j += 4) { const l = 1 / (Math.hypot(P[j], P[j + 1], P[j + 2], P[j + 3]) || 1); P[j] *= l; P[j + 1] *= l; P[j + 2] *= l; P[j + 3] *= l; } this.first = false;
    this.rig.apply(P); this.procedural(dt); return ended;
  }
  procedural(dt) { // dönüş yatışı ve top bakışı
    const R = this.rig; if (!this.cur && Math.abs(this.lean) > .3) { _q.setFromAxisAngle(_v.set(0, 0, 1), this.lean * .0174533 * .6); R.by.Spine.quaternion.premultiply(_q); }
    this.lw += ((this.look && !this.cur ? 1 : 0) - this.lw) * Math.min(1, dt * 5); if (this.lw > .02 && this.look) { const y = Math.max(-1.15, Math.min(1.15, this.look[0])) * this.lw, p = Math.max(-.45, Math.min(.5, this.look[1])) * this.lw; R.by.Neck.quaternion.premultiply(_q.setFromAxisAngle(_v.set(0, 1, 0), y * .4)); R.by.Head.quaternion.premultiply(_q.setFromAxisAngle(_v.set(0, 1, 0), y * .5)).premultiply(_q.setFromAxisAngle(_v.set(1, 0, 0), p * .5)); }
  }
}
