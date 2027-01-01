// Market: yalnızca oynayarak kazanılan jetonla alınan görünüm seçenekleri. Gerçek para yoktur, oyuncu gücünü değiştirmez.
export const SHOP = [
  { k: 'top', ad: 'Toplar', L: [['klasik', 'Klasik', 0, ['#14161f', '#f7f7f2']], ['portakal', 'Portakal', 120, ['#1b1d27', '#ff8a2b']], ['deniz', 'Deniz', 180, ['#f5f1e6', '#1f7fd6']], ['cim', 'Çimen', 240, ['#f7e04a', '#1f9d57']], ['altin', 'Altın', 500, ['#5a3606', '#ffce4a'], .12], ['neon', 'Neon', 700, ['#18f0d0', '#1a1440'], .75], ['lav', 'Lav', 900, ['#ff5a14', '#2a1216'], .9]] },
  { k: 'saha', ad: 'Sahalar', L: [['asfalt', 'Asfalt', 0, '#6f7a86'], ['mavi', 'Mavi kort', 250, '#3f6f9e'], ['yesil', 'Yeşil halı', 350, '#4c8a57'], ['kiremit', 'Kiremit', 350, '#a65b45'], ['mor', 'Gece moru', 600, '#5d4a86']] },
  { k: 'gol', ad: 'Gol efekti', L: [['konfeti', 'Konfeti', 0], ['fisek', 'Havai fişek', 300], ['alev', 'Alev sütunu', 450], ['simsek', 'Şimşek', 600]] },
  { k: 'sevinc', ad: 'Sevinç', L: [['karisik', 'Karışık', 0, null], ['diz', 'Diz kayışı', 150, 'CelebKneeSlide'], ['robot', 'Robot', 200, 'CelebRobot'], ['amut', 'Amuda kalk', 300, 'CelebHandstand'], ['takla', 'Geri takla', 400, 'CelebBackflip'], ['break', 'Breakdans', 550, 'CelebBreakdance']] }
];
export const item = (k, id) => { const L = SHOP.find(s => s.k === k).L; return L.find(x => x[0] === id) || L[0]; };
// ödül: sonuç + gol, zorlukla artar
export const prize = (w, goals, lv, net) => Math.round(((w === 1 ? 60 : w === 0 ? 30 : 15) + Math.min(goals, 8) * 5) * (net ? 1.5 : [.7, 1, 1.4][lv]));
export function effect(fx, id, cols, z, x = 0) {
  if (id === 'fisek') { for (let i = 0; i < 9; i++) fx.later(i * .28, () => { const v = { x: x + (Math.random() - .5) * 9, y: 3.2 + Math.random() * 2.6, z: z + (Math.random() - .5) * 7 }, c = cols[i % cols.length]; for (let k = 0; k < 64; k++) { const a = Math.random() * 6.28, b = Math.random() * 2 - 1, r = Math.sqrt(1 - b * b), s = 4.2 + Math.random(); fx.put(v.x, v.y, v.z, Math.cos(a) * r * s, b * s, Math.sin(a) * r * s, .7 + Math.random() * .5, .3, c, 3); } }); }
  else if (id === 'alev') { for (let i = 0; i < 40; i++) fx.later(i * .05, () => { for (const s of [-1, 1]) for (let k = 0; k < 5; k++) fx.put(x + s * 2.6 + (Math.random() - .5) * .3, .1, z + (Math.random() - .5) * .3, (Math.random() - .5) * .8, 5 + Math.random() * 3, (Math.random() - .5) * .8, .5 + Math.random() * .3, .6, k % 2 ? 0xffa63a : 0xff3a08, 0); }); }
  else if (id === 'simsek') { for (let i = 0; i < 7; i++) fx.later(i * .24, () => { let a = x + (Math.random() - .5) * 8, c = z + (Math.random() - .5) * 6; for (let y = 6; y > .1; y -= .12) { a += (Math.random() - .5) * .34; c += (Math.random() - .5) * .34; fx.put(a, y, c, 0, 0, 0, .22 + Math.random() * .12, .34, y % .24 < .12 ? 0xcfeaff : 0x7a8cff); } fx.ring({ x: a, z: c }, 0x9fd8ff, 1.8); }); }
  else fx.confetti({ c: cols, z });
}
