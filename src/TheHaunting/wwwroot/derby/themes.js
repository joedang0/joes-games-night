import * as THREE from "three";
import { box, ball, tube, bake, paint } from "./models.js";
import { fill, sign, speckle } from "./kit.js";

const group = (...parts) => { const g = new THREE.Group(); g.add(...parts); return g; };
const cone = (r, height, colour, x, y, z, options) => tube(0.01, r, height, colour, x, y, z, options);
const one = (random, ...items) => items[Math.floor(random() * items.length)];
const bars = (pen, colours) => colours.forEach((c, i) => { pen.fillStyle = c; pen.fillRect(i * 512 / colours.length, 0, 512 / colours.length, 512); });

// ---------- What the road is made of ----------

export const SURFACES = {
  prom: { shine: 0.9, metres: 10, draw: p => { fill(p, "#e9d3b4"); p.strokeStyle = "#cfb48e"; p.lineWidth = 6; for (let i = 0; i < 4; i++) { p.strokeRect(i * 128, i % 2 ? 0 : 256, 128, 256); p.strokeRect(i * 128, i % 2 ? 256 : 0, 128, 256); } } },
  planks: { shine: 0.85, metres: 9, draw: (p, r) => { for (let i = 0; i < 8; i++) { p.fillStyle = ["#b98a55", "#a97a47", "#c2955f"][Math.floor(r() * 3)]; p.fillRect(i * 64, 0, 64, 512); p.fillStyle = "#6b4526"; p.fillRect(i * 64, 0, 5, 512); } } },
  swirl: { shine: 0.35, metres: 14, draw: p => bars(p, ["#e23d3d", "#fff3d6", "#2f7de1", "#fff3d6"]) },
  water: { shine: 0.08, draw: (p, r) => { fill(p, "#3fa7e0"); speckle(p, r, ["#8fd4f5", "#d8f3ff"], 60, 10, 46, 0.25); } },
  sand: { shine: 1, draw: (p, r) => { fill(p, "#f2d594"); speckle(p, r, ["#e6c47c", "#fbe4b0"], 700, 1.5, 5); } },
  concrete: { shine: 0.9, metres: 18, draw: (p, r) => { fill(p, "#9ba1a5"); speckle(p, r, ["#a5abaf", "#8f9599"], 700, 1, 4); p.fillStyle = "#f5d23e"; for (let i = 0; i < 4; i++) { p.fillRect(i * 128, 0, 8, 190); p.fillRect(i * 128, 322, 8, 190); } } },
  tarmac: { shine: 0.85, metres: 17, draw: (p, r) => { fill(p, "#454b51"); speckle(p, r, ["#4e555b", "#3d4348"], 900, 1, 3); p.fillStyle = "#ffffff"; p.fillRect(0, 0, 230, 11); p.fillRect(0, 256, 230, 11); } },
  snow: { shine: 0.8, draw: (p, r) => { fill(p, "#f2f8fb"); speckle(p, r, ["#dfeaf1", "#ffffff"], 260, 3, 16, 0.6); p.strokeStyle = "#d2e1ea"; p.lineWidth = 5; for (let i = 0; i < 9; i++) { p.beginPath(); p.moveTo(0, i * 57 + 12); p.lineTo(512, i * 57 + 12); p.stroke(); } } },
  ice: { shine: 0.06, draw: (p, r) => { fill(p, "#a9dcf0"); speckle(p, r, ["#d5eff9", "#95cfe8"], 40, 20, 70, 0.6); speckle(p, r, ["#ffffff"], 30, 2, 8); } },
  rock: { shine: 0.95, draw: (p, r) => { fill(p, "#5f4a4d"); speckle(p, r, ["#6e5759", "#4d3b3f"], 200, 8, 32, 0.7); speckle(p, r, ["#f5a52e"], 14, 3, 10); } },
  custard: { shine: 0.15, draw: (p, r) => { fill(p, "#f7cb35"); speckle(p, r, ["#ffdc5c", "#efbd22"], 70, 14, 50); speckle(p, r, ["#fff0a6"], 26, 4, 10); } },
  worktop: { shine: 0.4, metres: 26, draw: (p, r) => { fill(p, "#d9a566"); p.lineWidth = 5; for (let i = 0; i < 26; i++) { p.strokeStyle = one(r, "#c98f4e", "#e3b67d", "#b97f42"); const y = r() * 512; p.beginPath(); p.moveTo(0, y); p.bezierCurveTo(170, y + 22, 340, y - 22, 512, y); p.stroke(); } } },
  gingham: { shine: 0.9, metres: 12, draw: p => { fill(p, "#ffffff"); p.fillStyle = "#e23d3d80"; for (let i = 0; i < 4; i++) { p.fillRect(i * 128, 0, 64, 512); p.fillRect(0, i * 128, 512, 64); } } },
  toy: { shine: 0.25, metres: 12, draw: p => { fill(p, "#ff7f1f"); p.fillStyle = "#ffb03a"; p.fillRect(0, 40, 512, 60); p.fillRect(0, 300, 512, 60); } },
  biscuit: { shine: 0.9, metres: 15, draw: (p, r) => { fill(p, "#c98a45"); speckle(p, r, ["#d79c58", "#b97838"], 200, 3, 12); speckle(p, r, ["#4a2614"], 26, 9, 24); } },
  ruler: { shine: 0.5, metres: 10, draw: p => { fill(p, "#f7d765"); p.fillStyle = "#3b3320"; for (let i = 0; i < 10; i++) { p.fillRect(i * 51.2, 0, 5, i % 5 ? 120 : 220); } } },
  dust: { shine: 1, draw: (p, r) => { fill(p, "#a4a6b2"); speckle(p, r, ["#b4b6c1", "#92949f"], 240, 4, 22, 0.7); speckle(p, r, ["#7d7f8b"], 16, 16, 36, 0.7); } },
  neon: { shine: 0.25, metres: 14, draw: p => { fill(p, "#1c1f4a"); ["#ff4fd8", "#35e6ff", "#ffe14f"].forEach((c, i) => { p.fillStyle = c; p.fillRect(i * 171 + 60, 0, 26, 512); }); } },
  slime: { shine: 0.15, draw: (p, r) => { fill(p, "#59c94c"); speckle(p, r, ["#7ce36b", "#41a838"], 80, 10, 44); } },
  floorboards: { shine: 0.8, metres: 9, draw: (p, r) => { for (let i = 0; i < 8; i++) { p.fillStyle = one(r, "#5e463c", "#523c34", "#6a5045"); p.fillRect(i * 64, 0, 64, 512); p.fillStyle = "#2c1f1b"; p.fillRect(i * 64, 0, 6, 512); } } },
  carpet: { shine: 1, metres: 12, draw: p => { fill(p, "#8c1f33"); p.fillStyle = "#c9993a"; for (let i = 0; i < 4; i++) { for (let j = 0; j < 4; j++) { p.save(); p.translate(i * 128 + 64, j * 128 + 64); p.rotate(Math.PI / 4); p.fillRect(-20, -20, 40, 40); p.fillStyle = "#8c1f33"; p.fillRect(-9, -9, 18, 18); p.fillStyle = "#c9993a"; p.restore(); } } } },
  gravestones: { shine: 1, metres: 14, draw: (p, r) => { fill(p, "#6a7080"); speckle(p, r, ["#747a8b", "#5f6574"], 500, 2, 7); p.strokeStyle = "#474c5a"; p.lineWidth = 7; for (let i = 0; i < 4; i++) { p.strokeRect(i * 128, i % 2 ? 128 : 0, 128, 256); p.strokeRect(i * 128, i % 2 ? 384 : 256, 128, 256); } } },
  flume: { shine: 0.12, metres: 14, draw: p => bars(p, ["#ff5fa2", "#ffd9e8", "#35c9e8", "#d5f6ff"]) },
  pooltiles: { shine: 0.35, metres: 8, draw: (p, r) => { fill(p, "#e9f7fb"); for (let i = 0; i < 8; i++) { for (let j = 0; j < 8; j++) { p.fillStyle = one(r, "#8fdcf0", "#6fcbe6", "#b5e9f6"); p.fillRect(i * 64 + 4, j * 64 + 4, 56, 56); } } } },
  lino: { shine: 0.5, metres: 12, draw: p => { fill(p, "#f3efe2"); p.fillStyle = "#cfdccf"; for (let i = 0; i < 4; i++) { for (let j = i % 2; j < 4; j += 2) { p.fillRect(i * 128, j * 128, 128, 128); } } } },
  belt: { shine: 0.7, metres: 5, draw: p => { fill(p, "#2b2f34"); p.fillStyle = "#43494f"; for (let i = 0; i < 4; i++) { p.fillRect(i * 128, 0, 22, 512); } } },
  eggbox: { shine: 1, metres: 9, draw: p => { fill(p, "#a99a86"); for (let i = 0; i < 4; i++) { for (let j = 0; j < 4; j++) { p.fillStyle = "#8b7d6b"; p.beginPath(); p.arc(i * 128 + 64, j * 128 + 64, 50, 0, 7); p.fill(); p.fillStyle = (i + j) % 2 ? "#e9c9a2" : "#f7ead6"; p.beginPath(); p.ellipse(i * 128 + 64, j * 128 + 64, 34, 40, 0.4, 0, 7); p.fill(); } } } },
  tongue: { shine: 0.45, draw: (p, r) => { fill(p, "#e8677f"); speckle(p, r, ["#f08096", "#d95670"], 420, 4, 12); } },
  gut: { shine: 0.3, metres: 12, draw: (p, r) => { bars(p, ["#c94a63", "#d95f76", "#c94a63", "#e0708a"]); speckle(p, r, ["#f3a0b2"], 40, 4, 12); } },
  hanky: { shine: 1, metres: 14, draw: p => { fill(p, "#ffffff"); p.fillStyle = "#7fb4ea80"; for (const at of [40, 90, 296, 346]) { p.fillRect(at, 0, 22, 512); p.fillRect(0, at, 512, 22); } } }
};

// ---------- Scenery ----------

const palm = () => group(...[0, 1, 2, 3].map(i => tube(0.28 - i * 0.03, 0.34 - i * 0.03, 1.9, "#9a6f3f", i * 0.28, 0.9 + i * 1.75, 0, { rz: -0.15 })), ...Array.from({ length: 7 }, (_, i) => ball(1.9, "#3f9c4a", 1.1 + Math.cos(i * 0.9) * 1.5, 7.3, Math.sin(i * 0.9) * 1.5, { sy: 0.1, sz: 0.28, ry: -i * 0.9 })), ball(0.35, "#6b4526", 1.1, 7, 0.4));
const umbrella = r => { const c = one(r, "#e23d3d", "#2f7de1", "#ff7f32"); return group(tube(0.09, 0.09, 4.4, "#ffffff", 0, 2.2, 0), cone(2.4, 1.1, c, 0, 4.3, 0), box(3, 0.12, 1.2, "#ffffff", 0.4, 0.5, 1.6), box(1.2, 0.12, 1.2, c, -1.5, 0.85, 1.6, { rz: -0.6 })); };
const beachHut = r => { const c = one(r, "#e85aa5", "#2f7de1", "#f5b82e", "#2fa35b"); return group(box(3.4, 3.4, 3.4, c, 0, 1.7, 0, { round: 0.05 }), box(0.5, 3.4, 3.45, "#ffffff", 0, 1.7, 0, { round: 0.02 }), cone(3.1, 1.8, "#ffffff", 0, 4.3, 0, { ry: 0.78 })); };
const boat = r => group(ball(3, one(r, "#e23d3d", "#2f7de1", "#ffffff"), 0, 0.2, 0, { sy: 0.4, sz: 0.45 }), tube(0.12, 0.12, 6.5, "#6b4526", 0, 3.6, 0), box(2.6, 3.6, 0.1, "#fff8e6", 1.4, 3.6, 0, { round: 0.04 }));
const buoy = () => group(ball(1, "#e23d3d", 0, 0.2, 0), tube(0.12, 0.35, 2, "#ffffff", 0, 1.6, 0));
const flats = r => { const [floors, c] = [3 + Math.floor(r() * 6), one(r, "#a8685a", "#8f97a3", "#b3a184", "#6f7d8f")]; const h = floors * 3.4; return group(box(12, h, 12, c, 0, h / 2, 0, { round: 0.05 }), ...Array.from({ length: floors }, (_, i) => box(12.1, 1.3, 9.6, "#ffe9a8", 0, i * 3.4 + 2, 0, { round: 0.02 })), ...Array.from({ length: floors }, (_, i) => box(9.6, 1.3, 12.1, "#bfe3f2", 0, i * 3.4 + 2, 0, { round: 0.02 }))); };
export const car = r => { const c = one(r, "#d33b30", "#2f6fc4", "#e8e8e4", "#f0a92e"); return group(box(5.6, 1.4, 2.8, c, 0, 1.2, 0, { round: 0.4, shine: 0.25 }), box(3, 1.2, 2.5, "#23323d", -0.3, 2.3, 0, { round: 0.4, shine: 0.1 }), ...[1.8, -1.8].flatMap(x => [1.3, -1.3].map(z => tube(0.65, 0.65, 0.4, "#1d2023", x, 0.65, z, { rx: Math.PI / 2 })))); };
const lamp = () => group(tube(0.15, 0.2, 9, "#59636b", 0, 4.5, 0), box(2.6, 0.25, 0.5, "#59636b", 1, 9, 0), ball(0.4, "#fff3b0", 2.1, 8.8, 0));
const cones = () => group(...[-1.5, 0, 1.5].flatMap(x => [tube(0.08, 0.5, 1.4, "#ff6a1f", x, 0.7, 0), tube(0.26, 0.34, 0.3, "#ffffff", x, 0.8, 0)]));
const snowPine = () => group(tube(0.4, 0.5, 2, "#5a3a20", 0, 1, 0), cone(3, 4.6, "#cfe3ea", 0, 3.8, 0), cone(2.3, 3.8, "#e6f2f6", 0, 6, 0), cone(1.5, 3, "#ffffff", 0, 8.2, 0));
const chalet = () => group(box(7, 3.6, 6, "#8a5629", 0, 1.8, 0, { round: 0.06 }), box(8.6, 0.6, 5, "#f7fbfd", 0, 5, 2, { rx: 0.7, round: 0.1 }), box(8.6, 0.6, 5, "#f7fbfd", 0, 5, -2, { rx: -0.7, round: 0.1 }), ...[-2, 2].map(x => box(1.2, 1.2, 6.1, "#ffe08a", x, 2.1, 0, { round: 0.02 })));
const snowman = () => group(ball(1.6, "#ffffff", 0, 1.4, 0), ball(1.15, "#ffffff", 0, 3.6, 0), ball(0.8, "#ffffff", 0, 5.2, 0), tube(0.02, 0.18, 1, "#ff7f32", 0, 5.2, 1.1, { rx: Math.PI / 2 }), ball(0.12, "#111111", 0.28, 5.45, 0.7), ball(0.12, "#111111", -0.28, 5.45, 0.7), tube(0.6, 0.6, 0.9, "#23272b", 0, 6.2, 0), tube(1, 1, 0.12, "#23272b", 0, 5.8, 0));
const hotRock = r => group(ball(1.6 + r() * 2, "#4d3b3f", 0, 0.6, 0, { sy: 0.8 }), ball(1 + r(), "#6e5759", 1.8, 0.3, 0.7));
const deadTree = () => group(tube(0.2, 0.5, 5, "#3a2a2c", 0, 2.5, 0), tube(0.08, 0.16, 3, "#3a2a2c", 0.9, 4.6, 0, { rz: -0.8 }), tube(0.08, 0.16, 2.4, "#3a2a2c", -0.8, 4, 0.2, { rz: 0.9 }));
const bowl = () => group(ball(3.4, "#e8f1f5", 0, 3, 0, { sy: 0.9, shine: 0.2 }), tube(3.42, 3.42, 0.5, "#3f7fc4", 0, 3.3, 0), ball(2.7, "#ffdc5c", 0, 5.4, 0, { sy: 0.55, shine: 0.2 }), tube(0.2, 0.2, 7, "#ccd4d9", 2, 7.2, 0, { rz: -0.5, shine: 0.2 }));
const mug = r => { const c = one(r, "#2f7de1", "#e23d3d", "#2fa35b", "#fff3d6"); return group(tube(4, 3.6, 9, c, 0, 4.5, 0, { shine: 0.2 }), tube(3.5, 3.5, 0.2, "#5a3320", 0, 8.95, 0), box(1.2, 5, 1.1, c, 5.4, 4.8, 0, { round: 0.5 }), box(2.4, 1.1, 1.1, c, 4.4, 7, 0, { round: 0.5 }), box(2.4, 1.1, 1.1, c, 4.4, 2.6, 0, { round: 0.5 })); };
const pear = () => group(ball(3.4, "#b9cf46", 0, 3.2, 0), ball(2.2, "#c6d957", 0, 6.4, 0), tube(0.2, 0.25, 1.8, "#6b4526", 0.2, 9, 0, { rz: -0.2 }));
const strawberry = () => group(ball(3, "#e2333f", 0, 2.8, 0, { sy: 1.1 }), cone(2.4, 1, "#3f9c4a", 0, 6.2, 0));
const spoon = () => group(tube(0.45, 0.6, 15, "#cfd6da", 0, 8.4, 0, { shine: 0.2 }), ball(2.2, "#cfd6da", 0, 16.6, 0, { sz: 0.3, sy: 1.4, shine: 0.2 }));
const jam = () => group(tube(3, 3, 6, "#a3183a", 0, 3, 0, { shine: 0.15 }), tube(3.05, 3.05, 2.4, "#fff3d6", 0, 2.9, 0), tube(3.2, 3.2, 1.4, "#e23d3d", 0, 6.7, 0));
const cereal = r => { const g = group(box(3, 15, 10, one(r, "#f5b82e", "#e85aa5", "#2fa35b"), 0, 7.5, 0, { round: 0.1 })); const words = sign(one(r, "Soggy Hoops", "Bran Regret", "Crunchy Lumps"), { colour: "#ffffff", wide: 640 }); for (const side of [1, -1]) { const face = new THREE.Mesh(new THREE.PlaneGeometry(9, 2.2), words); face.position.set(side * 1.56, 11, 0); face.rotation.y = side * Math.PI / 2; g.add(face); } return g; };
const crater = r => group(tube(3 + r() * 2, 4.4 + r() * 2, 1, "#8b8d99", 0, 0.3, 0), tube(2.6, 2.6, 1.1, "#5d5f6b", 0, 0.35, 0));
const dome = () => group(ball(4.6, "#dfe8f5", 0, 0, 0, { shine: 0.15 }), box(3, 2.6, 2.4, "#b9c3d6", 4.6, 1.3, 0, { round: 0.3 }), box(0.2, 1.8, 1.4, "#35e6ff", 6.1, 1.2, 0), tube(0.08, 0.08, 4, "#ffffff", 0, 6, 0), ball(0.35, "#ff4f4f", 0, 8, 0));
const ship = () => group(tube(1.3, 1.6, 8, "#f1f3f8", 0, 5.4, 0, { shine: 0.2 }), cone(1.4, 3.2, "#e23d3d", 0, 11, 0), ball(0.7, "#35a0ff", 0, 7, 1.1), ...[0, 2.1, 4.2].map(a => box(2.4, 2.6, 0.25, "#e23d3d", Math.cos(a) * 1.9, 2, -Math.sin(a) * 1.9, { ry: a })));
export const alien = () => group(ball(0.95, "#6fdc5a", 0, 1.1, 0, { sy: 1.15 }), ball(0.8, "#6fdc5a", 0, 2.5, 0), ball(0.42, "#ffffff", 0.45, 2.7, 0), ball(0.2, "#111111", 0.8, 2.7, 0), tube(0.05, 0.05, 1, "#6fdc5a", 0.1, 3.5, 0.3, { rx: 0.4 }), tube(0.05, 0.05, 1, "#6fdc5a", 0.1, 3.5, -0.3, { rx: -0.4 }), ball(0.16, "#ff4fd8", 0.1, 4, 0.5), ball(0.16, "#ff4fd8", 0.1, 4, -0.5));

const gravestone = r => group(box(2.6, 2.6, 0.7, "#8a90a0", 0, 1.3, 0, { round: 0.1 }), ball(1.3, "#8a90a0", 0, 2.6, 0, { sz: 0.27 }), box(1.5, 0.22, 0.74, "#5b6070", 0, 2.5, 0, { round: 0.02 }), box(1.1, 0.22, 0.74, "#5b6070", 0, 1.9, 0, { round: 0.02 }), ball(1.7, "#3d4a3a", 0, 0, 1.2, { sy: 0.2 }));
const pumpkin = () => group(...[0, 1, 2, 3].map(i => ball(1.6, "#f0831f", 0, 1.4, 0, { sx: 0.55, ry: i * 0.785 })), tube(0.15, 0.25, 0.8, "#3f7a2e", 0, 2.9, 0), box(0.5, 0.5, 3.3, "#ffe14f", 0.1, 1.8, 0, { rx: 0.78, glow: 0.8 }), box(1.8, 0.3, 3.2, "#ffe14f", 0, 0.9, 0, { glow: 0.8, round: 0.05 }));
const spookyLamp = () => group(tube(0.16, 0.26, 7, "#1c1e26", 0, 3.5, 0), box(1.1, 1.5, 1.1, "#bdf56a", 0, 7.6, 0, { glow: 0.9 }), cone(1.1, 0.9, "#1c1e26", 0, 8.8, 0));
const coffin = () => group(box(2.2, 5.6, 1, "#4a2f22", 0, 2.8, 0, { rx: -0.15, round: 0.2 }), box(1.4, 0.3, 1.1, "#c9993a", 0, 4, 0.1, { rx: -0.15 }), box(0.3, 2.4, 1.1, "#c9993a", 0, 3.4, 0.1, { rx: -0.15 }), ball(0.55, "#f1efe4", 0.9, 5.7, 0.6), ball(0.12, "#111111", 0.75, 5.8, 1.1), ball(0.12, "#111111", 1.1, 5.8, 1.1));
export const ghost = () => group(ball(1.5, "#f4f8ff", 0, 3.6, 0, { glow: 0.35 }), tube(1.5, 1.9, 2.6, "#f4f8ff", 0, 2.3, 0, { glow: 0.35 }), ...[0, 1, 2, 3, 4, 5].map(i => ball(0.6, "#f4f8ff", Math.cos(i * 1.05) * 1.35, 1, Math.sin(i * 1.05) * 1.35, { glow: 0.35 })), ...[0.55, -0.55].map(z => ball(0.3, "#15161d", 1.35, 3.9, z, { sy: 1.5 })), ball(0.38, "#15161d", 1.45, 3, 0, { sy: 1.4 }));
export const duck = () => group(ball(2.4, "#ffd23f", 0, 1.9, 0, { sx: 1.25, sy: 0.75 }), ball(1.5, "#ffd23f", 1.9, 4.3, 0), box(1.5, 0.45, 1.2, "#f08a24", 3.5, 4.1, 0, { round: 0.2 }), ball(0.28, "#111111", 2.9, 4.9, 0.75), ball(0.28, "#111111", 2.9, 4.9, -0.75), ball(0.9, "#ffd23f", -2.9, 2.9, 0), ball(1.3, "#f2bd22", -0.2, 2.2, 1.7, { sz: 0.4, sx: 1.2, sy: 0.7 }), ball(1.3, "#f2bd22", -0.2, 2.2, -1.7, { sz: 0.4, sx: 1.2, sy: 0.7 }));
const rubberRing = r => { const c = one(r, "#e23d3d", "#ff5fa2", "#2fa35b"); return group(...Array.from({ length: 12 }, (_, i) => ball(1, i % 3 ? c : "#ffffff", Math.cos(i * 0.5236) * 2.4, 0.4, Math.sin(i * 0.5236) * 2.4, { sx: 1.1, sz: 1.1 }))); };
const lifeguard = () => group(...[[1.3, 1.3], [1.3, -1.3], [-1.3, 1.3], [-1.3, -1.3]].map(([x, z]) => tube(0.14, 0.14, 7, "#ffffff", x, 3.5, z)), box(3.4, 0.3, 3.4, "#e23d3d", 0, 7, 0), box(0.3, 2, 3, "#e23d3d", -1.4, 8, 0), ball(0.7, "#f0cfa8", 0, 10, 0), tube(0.6, 0.8, 1.8, "#ffd23f", 0, 8.5, 0), box(0.9, 0.2, 1.5, "#111111", 0.5, 10.1, 0));
const flumeTower = r => { const c = one(r, "#ff5fa2", "#ffd23f", "#9b4fd0"); return group(tube(0.5, 0.5, 18, "#ffffff", 0, 9, 0), ...Array.from({ length: 34 }, (_, i) => ball(1.5, c, Math.cos(i * 0.45) * 4.4, 17 - i * 0.48, Math.sin(i * 0.45) * 4.4, { shine: 0.2 })), box(5, 0.5, 5, "#2f7de1", 0, 18, 0)); };
const shelves = r => group(box(3, 14, 13, "#d5dade", 0, 7, 0, { round: 0.04 }), ...[2.2, 5.6, 9, 12.4].flatMap((y, row) => Array.from({ length: 5 }, (_, i) => box(3.5, 2.2, 1.9, one(r, "#e23d3d", "#f5b82e", "#2fa35b", "#2f7de1", "#ff7f32", "#e85aa5"), 0, y, (i - 2) * 2.4, { round: 0.15 }))));
const tinStack = r => { const c = one(r, "#d33b30", "#2f7de1", "#2fa35b"); return group(...[4, 3, 2, 1].flatMap((n, row) => Array.from({ length: n }, (_, i) => tube(1, 1, 2.2, c, (i - (n - 1) / 2) * 2.15, 1.1 + row * 2.25, 0, { shine: 0.25 }))), ...[4, 3, 2, 1].flatMap((n, row) => Array.from({ length: n }, (_, i) => tube(1.03, 1.03, 0.9, "#fff8e6", (i - (n - 1) / 2) * 2.15, 1.1 + row * 2.25, 0)))); };
const fruitCrate = r => { const c = one(r, "#ff8c1a", "#d3392c", "#8fc93a"); return group(box(6, 2, 4.4, "#a9773f", 0, 1, 0, { round: 0.05 }), ...Array.from({ length: 15 }, (_, i) => ball(0.85, c, (i % 5 - 2) * 1.15, 2.3 + (i % 3) * 0.2, (Math.floor(i / 5) - 1) * 1.3))); };
const saleSign = r => { const words = sign(one(r, "Half off!", "2 for 3!", "Slightly dented", "Buy one, get none"), { colour: "#ffe14f", ink: "#d33b30", wide: 560 }); const g = group(tube(0.2, 0.25, 8, "#8d979e", 0, 4, 0)); for (const side of [1, -1]) { const board = new THREE.Mesh(new THREE.PlaneGeometry(9, 2.1), words); board.position.set(0, 8.4, side * 0.3); board.rotation.y = side < 0 ? Math.PI : 0; g.add(board); } return g; };
const bloodCell = () => group(ball(2.2, "#d62f45", 0, 2.2, 0, { sy: 0.5 }), ball(1.2, "#a81d33", 0, 2.75, 0, { sy: 0.5 }), ball(0.35, "#ffffff", 1.7, 2.7, 0.5), ball(0.35, "#ffffff", 1.7, 2.7, -0.5), ball(0.17, "#111111", 2, 2.75, 0.5), ball(0.17, "#111111", 2, 2.75, -0.5));
const tooth = () => group(box(4, 3.6, 3.6, "#fffdf3", 0, 4, 0, { round: 0.9, shine: 0.2 }), ...[[1, 1], [1, -1], [-1, 1], [-1, -1]].map(([x, z]) => ball(1.15, "#fffdf3", x, 5.7, z, { sy: 0.7, shine: 0.2 })), ball(3, "#e8677f", 0, 0.9, 0, { sy: 0.7 }), box(1.1, 0.8, 0.3, "#8a6a3a", 0.6, 4.2, 1.8, { round: 0.1 }));
const lump = r => { const c = one(r, "#e8677f", "#d95f76", "#b9d62f"); return group(ball(3.4, c, 0, 0, 0, { sy: 0.6 }), ball(2.2, c, 2.8, 0, 1, { sy: 0.7 }), ball(1.6, c, -2.4, 0, -1.4, { sy: 0.7 })); };
const swallowed = r => one(r, () => group(box(4.4, 3.4, 1.4, "#e23d3d", 0, 1.8, 0, { rz: 0.5, round: 0.2 }), ball(0.6, "#ffffff", 0.4, 2.2, 0.7, { sz: 0.3 })), () => group(tube(0.3, 0.4, 9, "#cfd6da", 0, 3.6, 0, { rz: 0.5, shine: 0.2 }), box(2.2, 3, 0.4, "#cfd6da", -2.6, 8, 0, { rz: 0.5, shine: 0.2 })), () => group(ball(2.6, "#7fbf3f", 0, 1.6, 0), ball(0.8, "#4f8a2a", 0, 4, 0)))();
export const germ = () => group(ball(2.2, "#6cc92f", 0, 2.6, 0), ...Array.from({ length: 12 }, (_, i) => { const [turn, lift] = [i * 2.4, (i / 11 - 0.5) * 2.6]; return ball(0.55, "#a6ef62", Math.cos(turn) * Math.cos(lift) * 2.4, 2.6 + Math.sin(lift) * 2.4, Math.sin(turn) * Math.cos(lift) * 2.4); }), ball(0.6, "#ffffff", 1.8, 3.3, 0.7), ball(0.6, "#ffffff", 1.8, 3.3, -0.7), ball(0.28, "#111111", 2.3, 3.3, 0.7), ball(0.28, "#111111", 2.3, 3.3, -0.7));

// ---------- The giant things in the distance ----------

function mountains({ path, random, root, view }, colour, cap, count, size) {
  const parts = [];
  for (let i = 0; i < count; i++) {
    const side = i % 5 === 0 ? 1 : -1;
    const at = path.beside(view.courseLength * (i + 0.5) / count, side * (330 + random() * 160));
    const h = size * (0.7 + random() * 0.7);
    parts.push(tube(0.01, h * 0.95, h, colour, at.x, at.y + h / 2 - 25, at.z, { ry: random() * 3 }), tube(0.01, h * 0.36, h * 0.38, cap, at.x, at.y + h * 0.82 - 25, at.z));
  }
  root.add(bake(...parts));
}

function bigWheel({ root, path, view, moving }) {
  const [r, wheel] = [34, new THREE.Group()];
  const rim = new THREE.Mesh(new THREE.TorusGeometry(r, 0.7, 8, 60), paint("#ffffff"));
  wheel.add(rim, ...Array.from({ length: 6 }, (_, i) => box(r * 2, 0.5, 0.5, "#ffffff", 0, 0, 0, { rz: i * Math.PI / 6 })));
  const cabins = Array.from({ length: 12 }, (_, i) => { const c = box(4.4, 4, 4, ["#e23d3d", "#f5b82e", "#2f7de1"][i % 3], Math.cos(i * Math.PI / 6) * r, Math.sin(i * Math.PI / 6) * r, 0, { round: 0.8 }); wheel.add(c); return c; });
  const frame = new THREE.Group();
  frame.add(wheel, tube(1, 1.6, 48, "#e23d3d", 11, -21, 3, { rz: 0.5 }), tube(1, 1.6, 48, "#e23d3d", -11, -21, 3, { rz: -0.5 }));
  path.beside(view.courseLength * 0.45, -130, frame.position);
  frame.position.y = path.liquid + 42;
  frame.rotation.y = path.yawAt(view.courseLength * 0.45);
  root.add(frame);
  moving.push(clock => { wheel.rotation.z = clock * 0.12; cabins.forEach(c => { c.rotation.z = -wheel.rotation.z; }); });
}

function sharks({ root, path, view, moving }) {
  const gap = view.course.find(s => s.kind === "jump");
  const middle = path.beside((gap.start + gap.end) / 2, 0);
  [0, 1, 2].forEach(i => {
    const shark = group(ball(3, "#6d8796", 0, 0, 0, { sy: 0.45, sz: 0.45 }), tube(0.05, 1.1, 2.6, "#5a7382", 0, 1.8, 0, { rz: 0.35 }), ball(0.25, "#ffffff", 2.1, 0.7, 0.8), ball(0.25, "#ffffff", 2.1, 0.7, -0.8), box(1.2, 0.2, 1.4, "#ffffff", 2.3, -0.1, 0));
    root.add(shark);
    moving.push(clock => {
      const angle = clock * 0.7 + i * 2.1;
      shark.position.set(middle.x + Math.cos(angle) * 9, path.liquid + 0.3 + Math.max(0, Math.sin(clock * 1.3 + i * 2)) * 5, middle.z + Math.sin(angle) * 9);
      shark.rotation.set(0, -angle - Math.PI / 2, Math.cos(clock * 1.3 + i * 2) * 0.6);
    });
  });
}

/** Watches the race from behind the worktop. */
function cat({ root, path, view, moving }) {
  const c = "#e8963c";
  const head = group(ball(24, c, 0, 0, 0, { sy: 0.88, sz: 0.9 }), cone(9, 15, c, 13, 23, 0, { rz: -0.3 }), cone(9, 15, c, -13, 23, 0, { rz: 0.3 }), ball(10, "#fff3e0", 0, -8, 17, { sy: 0.7 }), ball(2.6, "#e85a7a", 0, -3, 26), ...[1, -1].flatMap(s => [ball(5.6, "#d8f25a", s * 9, 5, 18, { shine: 0.1 }), ball(2.9, "#111111", s * 9, 5, 22.6, { sx: 0.5, sy: 1.3 }), ...[0, 1, 2].map(i => box(17, 0.35, 0.35, "#ffffff", s * 17, -7 + i * 2.4, 19, { rz: s * (i - 1) * 0.14 }))]), ...[-6, 0, 6].map(x => box(2, 9, 2, "#b96a1c", x, 19, 9, { rx: -0.5 })));
  const s = view.courseLength * 0.55;
  const holder = group(head, ball(30, c, 0, -42, -8, { sy: 1.2 }));
  path.beside(s, -135, holder.position);
  holder.position.y += 46;
  holder.rotation.y = path.yawAt(s);
  root.add(holder);
  moving.push(clock => { head.rotation.set(0.12, Math.sin(clock * 0.35) * 0.55, Math.sin(clock * 0.5) * 0.08); });
}

function volcano({ root, path, view, moving, random }) {
  const s = view.courseLength * 0.6;
  const at = path.beside(s, -330);
  const hill = bake(tube(34, 190, 190, "#4a3437", at.x, at.y + 70, at.z), tube(35, 37, 9, "#f7cb35", at.x, at.y + 163, at.z), ...Array.from({ length: 9 }, (_, i) => tube(4, 9, 80 + random() * 40, "#f7cb35", at.x + Math.cos(i * 0.7) * 74, at.y + 112, at.z + Math.sin(i * 0.7) * 74, { rz: Math.cos(i * 0.7) * 0.69, rx: -Math.sin(i * 0.7) * 0.69 })));
  root.add(hill);
  const blobs = Array.from({ length: 26 }, () => ({ mesh: ball(4 + random() * 7, "#ffdc5c", 0, 0, 0, { glow: 0.35 }), phase: random(), angle: random() * 6.28, reach: 40 + random() * 90 }));
  blobs.forEach(b => { b.mesh.castShadow = false; root.add(b.mesh); });
  moving.push(clock => blobs.forEach(b => {
    const t = (clock * 0.16 + b.phase) % 1;
    b.mesh.position.set(at.x + Math.cos(b.angle) * b.reach * t, at.y + 165 + 330 * t - 420 * t * t, at.z + Math.sin(b.angle) * b.reach * t);
  }));
}

function outerSpace({ root, path, view, random, moving }) {
  const middle = path.beside(view.courseLength / 2, 0);
  const points = [];
  for (let i = 0; i < 1800; i++) {
    const [turn, lift] = [random() * 6.28, random() * 1.5];
    points.push(middle.x + Math.cos(turn) * Math.cos(lift) * 1300, 30 + Math.sin(lift) * 1100, middle.z + Math.sin(turn) * Math.cos(lift) * 1300);
  }
  const stars = new THREE.BufferGeometry();
  stars.setAttribute("position", new THREE.Float32BufferAttribute(points, 3));
  root.add(new THREE.Points(stars, new THREE.PointsMaterial({ color: "#ffffff", size: 5, fog: false })));
  const sky = colour => new THREE.MeshLambertMaterial({ color: colour, fog: false, emissive: colour, emissiveIntensity: 0.35 });
  const earth = group(ball(95, sky("#2f7de1"), 0, 0, 0), ...[[40, 50, 60, 50], [-50, 10, 65, 46], [20, -50, 66, 38], [-20, 68, 40, 34]].map(([x, y, z, r]) => ball(r, sky("#4fae54"), x, y, z)));
  earth.position.set(middle.x - 150, 330, middle.z - 950);
  root.add(earth);
  moving.push(clock => { earth.rotation.y = clock * 0.03; });
  // Locals, out to watch.
  const crowd = Array.from({ length: 16 }, (_, i) => {
    const s = 80 + i * 78;
    const local = bake(alien());
    local.scale.setScalar(1.7);
    path.beside(s, -(path.widthAt(s) + 6), local.position);
    local.rotation.y = path.yawAt(s) - Math.PI / 2;
    local.userData.ground = local.position.y = path.groundAt(local.position.x, local.position.z);
    root.add(local);
    return local;
  });
  moving.push(clock => crowd.forEach((c, i) => { c.position.y = c.userData.ground + Math.abs(Math.sin(clock * 2.2 + i)) * 2.4; }));
}

function clouds({ path, random, root, view }, colour = "#ffffff") {
  const material = new THREE.MeshBasicMaterial({ color: colour, transparent: true, opacity: 0.85, fog: false });
  for (let i = 0; i < 20; i++) {
    const puff = group(...[0, 1, 2, 3].map(j => { const b = ball(14 + random() * 12, material, j * 16 - 24, random() * 6, random() * 12, { sy: 0.55 }); b.castShadow = false; return b; }));
    path.beside(random() * view.courseLength, (random() - 0.5) * 1300, puff.position);
    puff.position.y += 140 + random() * 80;
    root.add(puff);
  }
}

function hauntedHouse({ root, path, view, moving, random }) {
  const s = view.courseLength * 0.5;
  const at = path.beside(s, -190);
  const lit = i => ["#ffd76a", "#ffd76a", "#2a2233", "#9dff6a"][i % 4];
  const windows = [];
  for (let i = 0; i < 26; i++) {
    windows.push(box(6, 9, 1, lit(Math.floor(random() * 4)), -62 + (i % 9) * 15.5, 16 + Math.floor(i / 9) * 21, 15.4, { glow: 0.6, round: 0.3 }));
  }
  const house = bake(box(140, 68, 30, "#3a3347", 0, 30, 0, { round: 0.3 }), box(150, 5, 36, "#231e2e", 0, 66, 0), ...[-62, 0, 62].flatMap((x, i) => [box(26, 100 + (i === 1 ? 28 : 0), 34, "#443b54", x, 45 + (i === 1 ? 14 : 0), 0, { round: 0.3 }), cone(23, 38, "#231e2e", x, 114 + (i === 1 ? 28 : 0), 0), box(7, 12, 1, "#ffd76a", x, 80, 17.4, { glow: 0.7 })]), box(16, 24, 1.4, "#1a1420", 0, 10, 17.6), ...windows);
  house.position.copy(at).y -= 6;
  house.rotation.y = path.yawAt(s);
  root.add(house);
  const moon = ball(60, new THREE.MeshBasicMaterial({ color: "#f4f0cf", fog: false, toneMapped: false }), 0, 0, 0);
  moon.castShadow = false;
  path.beside(s + 260, -900, moon.position).y += 330;
  root.add(moon);
  Array.from({ length: 10 }, (_, i) => {
    const spook = bake(ghost());
    spook.scale.setScalar(1.6);
    root.add(spook);
    const [home, side] = [70 + i * 130, i % 3 ? -1 : 1];
    moving.push(clock => {
      path.beside(home + Math.sin(clock * 0.35 + i) * 30, side * (28 + Math.sin(clock * 0.5 + i * 2) * 8), spook.position).y += 5 + Math.sin(clock * 1.7 + i) * 3;
      spook.rotation.y = path.yawAt(home) + (Math.cos(clock * 0.35 + i) < 0 ? Math.PI : 0);
    });
  });
}

function poolside(tools) {
  const { root, path, view, moving, random } = tools;
  clouds(tools);
  const s = view.courseLength * 0.5;
  const giant = bake(duck());
  giant.scale.setScalar(11);
  root.add(giant);
  moving.push(clock => { path.beside(s, -170, giant.position).y = path.liquid - 6 + Math.sin(clock * 0.7) * 2.5; giant.rotation.set(Math.sin(clock * 0.6) * 0.05, path.yawAt(s) - 1.1, Math.sin(clock * 0.7) * 0.07); });
  // Slides in the distance, for anybody not in the race.
  const pieces = [];
  for (const [along, turns, colour] of [[0.2, 3, "#ff5fa2"], [0.78, 4, "#9b4fd0"]]) {
    const at = path.beside(view.courseLength * along, -190);
    for (let i = 0; i < turns * 26; i++) {
      const a = i * 0.2417;
      pieces.push(ball(6, i % 6 < 3 ? colour : "#ffffff", at.x + Math.cos(a) * 30, path.liquid + 8 + i * 0.95, at.z + Math.sin(a) * 30, { shine: 0.2 }));
    }
    pieces.push(tube(3, 4, turns * 26, "#e8f4fa", at.x, path.liquid + turns * 13, at.z));
  }
  root.add(bake(...pieces));
}

function superstore({ root, path, view, random }) {
  const pieces = [];
  for (let i = 0; i < 13; i++) {
    const s = 40 + i * view.courseLength / 13;
    const at = path.beside(s, -(120 + (i % 3) * 38));
    const yaw = path.yawAt(s);
    const unit = group(box(74, 74, 12, "#cbd2d7", 0, 30, 0, { round: 0.2 }), ...Array.from({ length: 36 }, (_, j) => box(6.4, 12, 13.5, one(random, "#e23d3d", "#f5b82e", "#2fa35b", "#2f7de1", "#ff7f32", "#e85aa5", "#fff3d6"), -31 + (j % 9) * 7.8, 6 + Math.floor(j / 9) * 17, 0, { round: 0.4 })));
    unit.position.copy(at);
    unit.rotation.y = yaw;
    pieces.push(unit);
  }
  root.add(bake(...pieces));
  const glow = new THREE.MeshBasicMaterial({ color: "#ffffff", fog: false, toneMapped: false });
  for (let i = 0; i < 26; i++) {
    const strip = box(46, 1.4, 5, glow, 0, 0, 0);
    path.beside(view.courseLength * (i + 0.5) / 26, (i % 2 ? -1 : 1) * 60 - 40, strip.position).y += 120;
    strip.rotation.y = path.yawAt(view.courseLength * (i + 0.5) / 26);
    strip.castShadow = false;
    root.add(strip);
  }
}

function insides({ root, path, view, moving }) {
  // A heart, beating rather faster than it should.
  const heart = bake(ball(30, "#c21f3d", -19, 12, 0, { sz: 0.8 }), ball(30, "#c21f3d", 19, 12, 0, { sz: 0.8 }), tube(44, 3, 58, "#c21f3d", 0, -27, 0), tube(8, 8, 44, "#7a2fae", 16, 48, 0, { rz: -0.3 }), tube(10, 10, 40, "#e85a7a", -12, 48, 0, { rz: 0.3 }));
  const s = view.courseLength * 0.48;
  path.beside(s, -170, heart.position).y += 48;
  heart.rotation.y = path.yawAt(s);
  root.add(heart);
  moving.push(clock => { const beat = clock * 1.5 % 1; heart.scale.setScalar(1 + (beat < 0.16 ? Math.sin(beat / 0.16 * Math.PI) * 0.13 : beat < 0.36 && beat > 0.2 ? Math.sin((beat - 0.2) / 0.16 * Math.PI) * 0.08 : 0)); });
  // Ribs over the bridge.
  const bone = paint("#f7eedb");
  const cage = view.course.find(c => c.kind === "bridge");
  const ribs = [];
  for (let along = cage.start + 14; along < cage.end - 8; along += 24) {
    const rib = new THREE.Mesh(new THREE.TorusGeometry(path.widthAt(along) + 5, 1.1, 8, 22, Math.PI), bone);
    path.beside(along, 0, rib.position).y -= 1;
    rib.rotation.y = path.yawAt(along) + Math.PI / 2;
    ribs.push(rib);
  }
  root.add(bake(...ribs));
  Array.from({ length: 14 }, (_, i) => {
    const cell = bake(bloodCell());
    cell.scale.setScalar(1.7);
    root.add(cell);
    moving.push(clock => {
      const along = (clock * 9 + i * 100) % view.courseLength;
      path.beside(along, -(34 + i % 4 * 12), cell.position).y += 12 + Math.sin(clock + i) * 6;
      cell.rotation.set(Math.sin(clock * 0.8 + i) * 0.5, path.yawAt(along), Math.cos(clock * 0.7 + i) * 0.5);
    });
  });
}

// ---------- The ten worlds ----------

const beachBall = () => group(ball(2.4, "#ffffff", 0, 2.4, 0), ball(2.43, "#e23d3d", 0, 2.4, 0, { sx: 0.45 }), ball(2.43, "#2f7de1", 0, 2.4, 0, { sz: 0.45 }));
/** Turns about its own middle, rather than the bit that touches the ground. */
const rolling = (thing, r) => { thing.children.forEach(c => { c.position.y -= r; }); const g = group(thing); thing.position.y = 0; g.position.y = r; return g; };

export const THEMES = {
  pier: {
    sky: { top: "#2f8fdc", low: "#cdeaf8", sun: "#fff3d6", light: 3, fill: 1.3, near: 220, far: 1100 }, land: ["#f0d190", "#e2bd76"], hills: 5, dust: "#f4dca0",
    stilts: true, liquid: { colour: "#2b93c9", below: 2.6 }, under: "#7a5230", kerb: ["#e23d3d", "#ffffff"],
    road: { normal: "planks", start: "prom", climb: "prom", helix: "swirl", loop: "swirl", drop: "water", finish: "sand" },
    things: [palm, umbrella, beachHut, beachHut], afloat: [boat, buoy, boat],
    hazard: () => rolling(beachBall(), 2.4), hazardRolls: true,
    backdrop: tools => { bigWheel(tools); sharks(tools); clouds(tools); }
  },
  carpark: {
    sky: { top: "#28406b", low: "#f3a77c", sun: "#ffc890", light: 2.4, fill: 1.3, near: 160, far: 850 }, land: ["#6f777d", "#7d868c"], hills: 4, dust: "#c4c9cc",
    under: "#5d656b", kerb: ["#f5b82e", "#23272b"], road: { normal: "concrete", fork: "tarmac", drop: "tarmac", finish: "tarmac" },
    things: [flats, flats, car, lamp, cones, flats], hazard: car, hazardRolls: false, backdrop: tools => clouds(tools, "#f7c9ae")
  },
  alps: {
    sky: { top: "#3f8fd6", low: "#e4f3fb", sun: "#fff8ea", light: 2.6, fill: 1.2, near: 170, far: 950 }, land: ["#eef6fa", "#d9e8f0"], hills: 50, dust: "#ffffff", snows: true,
    under: "#8fb4c8", kerb: ["#2f7de1", "#ffffff"], road: { normal: "snow", pipe: "ice", fork: "ice" },
    things: [snowPine, snowPine, snowPine, chalet, snowman], hazard: () => rolling(group(ball(3, "#ffffff", 0, 3, 0), ball(1.4, "#dbe9f1", 1.9, 3.6, 0), ball(1.2, "#dbe9f1", -1.6, 2.2, 1.2)), 3), hazardRolls: true,
    backdrop: tools => { mountains(tools, "#7f93a8", "#ffffff", 16, 230); clouds(tools); }
  },
  volcano: {
    sky: { top: "#4a2440", low: "#f29a5b", sun: "#ffb46b", light: 2.8, fill: 1.3, near: 150, far: 900 }, land: ["#4a3a3e", "#5d474a"], hills: 34, rugged: true, dust: "#8d7175",
    liquid: { colour: "#f7c52e", below: 7, glow: 0.35 }, under: "#3b2c30", kerb: ["#ff6a1f", "#3b2c30"], road: { normal: "rock", bridge: "planks", pipe: "custard", bumps: "custard", loop: "custard" },
    things: [hotRock, hotRock, deadTree, bowl], hazard: () => group(ball(2.2, "#5a4043", 0, 2.2, 0), ball(2.5, "#ff7a1f", 0, 2.4, 0, { sy: 0.8, glow: 0.6 }), ball(1.5, "#ffd23f", 0, 4, 0, { glow: 0.7 })), hazardFalls: true,
    backdrop: volcano
  },
  kitchen: {
    sky: { top: "#fff1cf", low: "#ffe3b3", sun: "#fff6df", light: 2.6, fill: 1.4, near: 190, far: 900 }, land: ["#8fb9a8", "#a3cab9"], hills: 3, dust: "#fff3d6",
    under: "#b97f42", kerb: ["#2f7de1", "#fff3d6"], road: { normal: "worktop", bends: "gingham", loop: "toy", bumps: "biscuit", bridge: "ruler", fork: "biscuit" },
    things: [mug, pear, strawberry, spoon, jam, cereal], hazard: () => rolling(group(ball(3, "#ff8c1a", 0, 3, 0, { shine: 0.4 }), tube(0.3, 0.3, 0.3, "#3f7a2e", 0, 6, 0)), 3), hazardRolls: true,
    backdrop: cat
  },
  moon: {
    sky: { top: "#04050d", low: "#14183a", sun: "#ffffff", light: 3.2, fill: 0.7, near: 260, far: 1300 }, land: ["#8f919d", "#a7a9b5"], hills: 26, rugged: true, dust: "#c9cbd6",
    under: "#4b4f78", kerb: ["#ff4fd8", "#35e6ff"], road: { normal: "dust", loop: "neon", helix: "neon", bends: "slime" },
    things: [crater, crater, dome, ship, crater], hazard: () => group(ball(2.4, "#6b5a63", 0, 2.2, 0, { sy: 0.9 }), ball(1.3, "#b04fff", 0.6, 3.6, 0, { glow: 0.6 }), ball(0.9, "#ff8c4f", -1, 3, 1, { glow: 0.6 })), hazardFalls: true,
    backdrop: outerSpace
  },
  haunted: {
    sky: { top: "#15132b", low: "#5b4a7d", sun: "#cfd8ff", light: 3, fill: 2.4, near: 160, far: 820 }, land: ["#56705c", "#628069"], hills: 24, dust: "#8f8aa6",
    under: "#2b2433", kerb: ["#7a4fc0", "#1f1b29"], road: { normal: "floorboards", start: "gravestones", helix: "carpet", bends: "carpet", drop: "flume", finish: "gravestones" },
    things: [gravestone, gravestone, deadTree, pumpkin, spookyLamp, coffin],
    hazard: () => group(tube(0.12, 0.12, 7, "#c9993a", 0, 7, 0), tube(2.6, 2.6, 0.35, "#d9a93b", 0, 2.4, 0, { shine: 0.25 }), tube(1.5, 1.5, 0.35, "#d9a93b", 0, 3.8, 0, { shine: 0.25 }), ...Array.from({ length: 8 }, (_, i) => { const [x, z] = [Math.cos(i * 0.785) * 2.5, Math.sin(i * 0.785) * 2.5]; return [tube(0.16, 0.16, 0.9, "#fff8e6", x, 3, z), ball(0.26, "#ffb52e", x, 3.6, z, { sy: 1.6, glow: 1 })]; }).flat()), hazardFalls: true,
    backdrop: hauntedHouse
  },
  splash: {
    sky: { top: "#1f9fe0", low: "#d3f4fb", sun: "#fff8e0", light: 2.9, fill: 1.3, near: 220, far: 1100 }, land: ["#f6e6b8", "#e8d39a"], hills: 5, dust: "#ffffff",
    stilts: true, liquid: { colour: "#28c3dd", below: 2.6 }, under: "#e8f4fa", kerb: ["#ffd23f", "#ff5fa2"],
    road: { normal: "pooltiles", corkscrew: "flume", helix: "flume", pipe: "water", bumps: "water", drop: "water", finish: "pooltiles" },
    things: [palm, umbrella, lifeguard, flumeTower], afloat: [rubberRing, rubberRing, duck, flumeTower],
    hazard: duck, hazardRolls: false, backdrop: poolside
  },
  market: {
    sky: { top: "#5fb3c9", low: "#fdebc8", sun: "#fff6e0", light: 2.5, fill: 1.3, near: 200, far: 860 }, land: ["#d8bd8a", "#cfb27c"], hills: 2, dust: "#ffffff",
    under: "#9aa5ac", kerb: ["#2fa35b", "#ffffff"], road: { normal: "lino", bumps: "eggbox", bridge: "belt", loop: "toy", fork: "belt" },
    things: [shelves, shelves, tinStack, fruitCrate, saleSign], hazard: () => rolling(group(tube(2.8, 2.8, 1.7, "#d33b30", 0, 2.8, 0, { rz: Math.PI / 2 }), tube(2.4, 2.4, 1.8, "#ffd75a", 0, 2.8, 0, { rz: Math.PI / 2 }), ...[[1, 3.8, 0.8], [1, 2.2, -0.9], [1, 1.9, 1], [-1, 3.6, -0.7], [-1, 2, 0.6]].map(([side, y, z]) => ball(0.42, "#d9a92f", side * 0.9, y, z, { sx: 0.2 }))), 2.8), hazardRolls: true,
    backdrop: superstore
  },
  body: {
    sky: { top: "#6d1733", low: "#f08c96", sun: "#ffd9d0", light: 2.4, fill: 1.5, near: 130, far: 800 }, land: ["#c9566c", "#d96a80"], hills: 30, dust: "#ffc2cc",
    liquid: { colour: "#b9d62f", below: 7, glow: 0.3 }, under: "#8c2f45", kerb: ["#ffffff", "#e8677f"],
    road: { normal: "gut", start: "tongue", bridge: "tongue", pipe: "slime", jump: "slime", finish: "hanky" },
    things: [tooth, lump, swallowed, swallowed, bloodCell], hazard: () => rolling(germ(), 2.6), hazardRolls: true,
    backdrop: insides
  }
};
