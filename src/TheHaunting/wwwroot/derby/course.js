import * as THREE from "three";
import { bake, box, ball, tube, paint } from "./models.js";
import { makePath, GAP, PATH_FROM } from "./path.js";
import { chequers, seeded, sign, surface } from "./kit.js";
import { THEMES, SURFACES } from "./themes.js";

const group = (...parts) => { const g = new THREE.Group(); g.add(...parts); return g; };

/** A strip that follows the road. Each edge says how far across it is, and how high above the road. */
function strip(path, from, to, edges, material) {
  const rows = Math.max(1, Math.ceil((to - from) / 2));
  const positions = [];
  const uvs = [];
  const faces = [];
  const point = new THREE.Vector3();
  let width = 0;
  for (let i = 0; i <= rows; i++) {
    const s = from + (to - from) * i / rows;
    const row = typeof edges === "function" ? edges(s) : edges;
    width = row.length;
    for (const [across, height] of row) {
      path.at(s, across, point, height);
      positions.push(point.x, point.y, point.z);
      uvs.push(s, across + height);
    }
  }
  for (let i = 0; i < rows; i++) {
    for (let j = 0; j < width - 1; j++) {
      const a = i * width + j;
      faces.push(a, a + 1, a + width, a + 1, a + width + 1, a + width);
    }
  }
  const geometry = new THREE.BufferGeometry();
  geometry.setAttribute("position", new THREE.Float32BufferAttribute(positions, 3));
  geometry.setAttribute("uv", new THREE.Float32BufferAttribute(uvs, 2));
  geometry.setIndex(faces);
  geometry.computeVertexNormals();
  const mesh = new THREE.Mesh(geometry, material);
  mesh.castShadow = mesh.receiveShadow = true;
  return mesh;
}

function land(path, theme) {
  const xs = path.points.map(p => p.at.x);
  const zs = path.points.map(p => p.at.z);
  const [left, right, back, near] = [Math.min(...xs) - 420, Math.max(...xs) + 420, Math.min(...zs) - 520, Math.max(...zs) + 420];
  const geometry = new THREE.PlaneGeometry(right - left, near - back, Math.round((right - left) / 13), Math.round((near - back) / 13));
  geometry.rotateX(-Math.PI / 2);
  geometry.translate((left + right) / 2, 0, (near + back) / 2);
  const position = geometry.attributes.position;
  const colours = [];
  const [low, high] = theme.land.map(c => new THREE.Color(c));
  const mix = new THREE.Color();
  for (let i = 0; i < position.count; i++) {
    const [x, z] = [position.getX(i), position.getZ(i)];
    position.setY(i, path.groundAt(x, z));
    mix.lerpColors(low, high, (Math.sin(x * 0.021) * Math.cos(z * 0.027) + 1) / 2);
    colours.push(mix.r, mix.g, mix.b);
  }
  geometry.setAttribute("color", new THREE.Float32BufferAttribute(colours, 3));
  geometry.computeVertexNormals();
  const mesh = new THREE.Mesh(geometry, new THREE.MeshLambertMaterial({ vertexColors: true, flatShading: Boolean(theme.rugged) }));
  mesh.receiveShadow = true;
  return mesh;
}

function arch(text, look, half, height = 11) {
  const wide = half * 2 + 3;
  const g = group(tube(0.45, 0.45, height + 2, look.post, 0, height / 2 - 1, wide / 2), tube(0.45, 0.45, height + 2, look.post, 0, height / 2 - 1, -wide / 2), box(0.5, 3.4, wide, look.post, 0, height, 0));
  const plane = new THREE.PlaneGeometry(wide - 1, 2.8);
  const material = sign(text, { ...look, wide: Math.round(wide * 46) });
  for (const side of [1, -1]) {
    const board = new THREE.Mesh(plane, material);
    board.position.set(side * 0.3, height, 0);
    board.rotation.y = side * Math.PI / 2;
    g.add(board);
  }
  return g;
}

function grandstand(random) {
  const g = new THREE.Group();
  const [rows, seats] = [6, 34];
  for (let row = 0; row < rows; row++) {
    g.add(box(46, 1.1, 2, "#e9dfc6", 0, 0.6 + row * 1.1, -row * 2, { round: 0.04 }));
  }
  g.add(box(48, 0.4, 15, "#d63c2f", 0, 13, -5.5), ...[-22, -7, 7, 22].map(x => tube(0.25, 0.25, 13, "#ffffff", x, 6.5, -12)), box(48, 13, 0.4, "#1f5b36", 0, 6.5, -13));
  const bodies = new THREE.CapsuleGeometry(0.34, 0.6, 2, 7);
  const heads = new THREE.SphereGeometry(0.34, 8, 6);
  const plain = new THREE.MeshStandardMaterial({ roughness: 0.9 });
  const place = new THREE.Matrix4();
  const colour = new THREE.Color();
  const stand = bake(g);
  const waves = [0, 1, 2, 3].map(() => new THREE.Group());
  waves.forEach((wave, w) => {
    const count = rows * seats / 4;
    const [torsos, faces] = [new THREE.InstancedMesh(bodies, plain, count), new THREE.InstancedMesh(heads, plain, count)];
    for (let i = 0; i < count; i++) {
      const seat = i * 4 + w;
      const row = Math.floor(seat / seats);
      const x = (seat % seats - (seats - 1) / 2) * 1.32 + random() * 0.3;
      torsos.setMatrixAt(i, place.makeTranslation(x, 1.9 + row * 1.1, -row * 2));
      torsos.setColorAt(i, colour.set(["#e23d3d", "#2f7de1", "#f5b82e", "#ffffff", "#2fa35b", "#9b4fd0", "#ff7f32", "#2b3a4a"][Math.floor(random() * 8)]));
      faces.setMatrixAt(i, place.makeTranslation(x, 2.85 + row * 1.1, -row * 2));
      faces.setColorAt(i, colour.set(["#f0cfa8", "#d9a577", "#a9744c", "#74492f"][Math.floor(random() * 4)]));
    }
    wave.add(torsos, faces);
    stand.add(wave);
  });
  stand.userData.waves = waves;
  return stand;
}

/** Three steps facing the near side, for the winners to stand on. */
export const PODIUM = [{ along: 0, height: 3.4, label: "1st", colour: "#f5b82e" }, { along: -7.4, height: 2.2, label: "2nd", colour: "#dfe5e8" }, { along: 7.4, height: 1.4, label: "3rd", colour: "#d08a52" }];

export function podium() {
  const g = new THREE.Group();
  PODIUM.forEach(({ along, height, label, colour }) => {
    g.add(box(7, height, 5.4, colour, along, height / 2, 0, { round: 0.1 }));
    const front = new THREE.Mesh(new THREE.PlaneGeometry(6, 1.2), sign(label, { colour, ink: "#1f2a1c", wide: 640 }));
    front.position.set(along, height - 0.7, 2.75);
    g.add(front);
  });
  return g;
}

/** Builds the whole racecourse for one race. */
export function buildCourse(view) {
  const theme = THEMES[view.track.id];
  const random = seeded(`${view.raceNumber}${view.track.id}`);
  const path = makePath(view, theme, [random() * 9, random() * 9]);
  const root = new THREE.Group();
  const crowds = [];
  const moving = [];
  const place = (thing, s, across, { turn = 0, onGround = false } = {}) => {
    path.beside(s, across, thing.position);
    if (onGround) {
      thing.position.y = path.groundAt(thing.position.x, thing.position.z) - 0.1;
    }
    thing.rotation.y = path.yawAt(s) + turn;
    root.add(thing);
    return thing;
  };

  root.add(land(path, theme));
  if (theme.liquid) {
    const middle = path.beside(view.courseLength / 2, 0);
    const sea = new THREE.Mesh(new THREE.PlaneGeometry(5200, 5200), new THREE.MeshStandardMaterial({ color: theme.liquid.colour, roughness: 0.18, emissive: theme.liquid.colour, emissiveIntensity: theme.liquid.glow ?? 0 }));
    sea.rotation.x = -Math.PI / 2;
    sea.position.set(middle.x, path.liquid, middle.z);
    sea.receiveShadow = true;
    root.add(sea);
    moving.push(clock => { sea.position.y = path.liquid + Math.sin(clock * 0.8) * 0.35; });
  }

  // ---------- The road ----------

  const roads = new Map();
  const roadOf = name => {
    if (!roads.has(name)) {
      const look = SURFACES[name];
      roads.set(name, look.shine > 0.45
        ? new THREE.MeshLambertMaterial({ map: surface(pen => look.draw(pen, random), look.metres) })
        : new THREE.MeshStandardMaterial({ map: surface(pen => look.draw(pen, random), look.metres), roughness: look.shine }));
    }
    return roads.get(name);
  };
  const kerbMap = surface(pen => theme.kerb.forEach((colour, i) => { pen.fillStyle = colour; pen.fillRect(i * 256, 0, 256, 512); }), 8);
  const kerb = new THREE.MeshLambertMaterial({ map: kerbMap, side: THREE.DoubleSide });
  const under = new THREE.MeshLambertMaterial({ color: theme.under, side: THREE.DoubleSide });
  const acrossRoad = s => { const w = path.widthAt(s); return [-1, -0.75, -0.5, -0.25, 0, 0.25, 0.5, 0.75, 1].map(f => [f * w, 0]); };
  path.pieces.forEach((piece, i) => {
    const surfaceName = i === 0 || i === 1 ? theme.road.start ?? theme.road.normal : i >= path.pieces.length - 2 ? theme.road.finish ?? theme.road.normal : theme.road[piece.kind] ?? theme.road.normal;
    const length = piece.end - piece.start;
    const parts = piece.kind === "jump" ? [[piece.start, piece.start + length * GAP[0]], [piece.start + length * GAP[1], piece.end]] : [[piece.start, piece.end]];
    for (const [from, to] of parts) {
      root.add(strip(path, from, to, acrossRoad, roadOf(surfaceName)),
        strip(path, from, to, s => { const w = path.widthAt(s); return [[-w, -0.9], [0, -0.9], [w, -0.9]]; }, under),
        ...[1, -1].map(side => strip(path, from, to, s => { const w = path.widthAt(s); return [[side * w, 0], [side * w, 0.6], [side * (w + 0.8), 0.6], [side * (w + 0.8), -0.9]]; }, kerb)));
    }
    if (piece.kind === "fork") {
      const [from, to] = [piece.start + length * 0.05, piece.end - length * 0.05];
      root.add(strip(path, from, to, s => { const m = path.branch(s); return [[m - 4.5, 0.08], [m, 0.08], [m + 4.5, 0.08]]; }, roadOf(theme.road.fork)));
      const board = new THREE.Mesh(new THREE.PlaneGeometry(9, 2.4), sign("Short cut?", { colour: "#f5b82e", wide: 512 }));
      const post = group(tube(0.25, 0.25, 7, "#6b4526", 0, 3.5, 3.4), tube(0.25, 0.25, 7, "#6b4526", 0, 3.5, -3.4), board);
      board.position.set(0, 6.4, 0);
      board.rotation.y = -Math.PI / 2;
      const back = board.clone();
      back.rotation.y = Math.PI / 2;
      post.add(back);
      place(post, piece.start + length * 0.3, path.branch(piece.start + length * 0.3));
    }
    if (i > 0 && i < path.pieces.length - 1) {
      const s = Math.max(piece.start, 24);
      if (piece.kind === "loop") {
        const middle = path.points.filter(p => p.piece === piece).sort((a, b) => b.at.y - a.at.y)[0];
        const [top, bottom] = [middle.at.y + 5, path.groundAt(middle.at.x, middle.at.z)];
        const gantry = group(...[25, -25].map(z => tube(0.9, 1.2, top - bottom, theme.kerb[0], 0, (bottom - top) / 2, z)), box(1.4, 1.4, 52, theme.kerb[0], 0, 0, 0));
        const words = sign(piece.name, { colour: theme.kerb[0], ink: "#ffffff", wide: 900 });
        for (const side of [1, -1]) {
          const board = new THREE.Mesh(new THREE.PlaneGeometry(30, 4.2), words);
          board.position.set(side * 0.9, 2, 0);
          board.rotation.y = side * Math.PI / 2;
          gantry.add(board);
        }
        gantry.position.copy(middle.at).setY(top);
        gantry.rotation.y = middle.yaw;
        root.add(gantry);
      }
      // An arch straight after a loop would hide the best bit.
      if (path.pieces[i - 1].kind !== "loop") {
        const entrance = arch(piece.name, { post: theme.kerb[0], colour: "#ffffff" }, path.widthAt(s), 12);
        place(entrance, s, 0);
        path.align(s, 0, entrance.quaternion);
      }
    }
  });

  // Legs, anywhere the road is up in the air.
  const legs = [];
  for (let i = 0; i < path.points.length; i += 13) {
    const p = path.points[i];
    if (p.up.y < 0.75 || p.piece.kind === "loop" || p.piece.kind === "bridge" || path.isGap(PATH_FROM + i)) {
      continue;
    }
    for (const side of [1, -1]) {
      const foot = p.at.clone().addScaledVector(p.beside, side * (p.width - 1.5));
      const ground = path.groundAt(foot.x, foot.z);
      const blocked = path.points.some((q, j) => j % 3 === 0 && Math.abs(j - i) > 45 && q.at.y < p.at.y - 3 && Math.hypot(q.at.x - foot.x, q.at.z - foot.z) < q.width + 2);
      if (foot.y - ground > 3 && !blocked) {
        legs.push([foot, ground]);
      }
    }
  }
  if (legs.length) {
    const pillars = new THREE.InstancedMesh(new THREE.CylinderGeometry(0.6, 0.75, 1, 10), paint(theme.under), legs.length);
    const matrix = new THREE.Matrix4();
    legs.forEach(([foot, ground], i) => pillars.setMatrixAt(i, matrix.makeScale(1, foot.y - ground, 1).setPosition(foot.x, (foot.y + ground) / 2 - 0.9, foot.z)));
    pillars.castShadow = true;
    pillars.frustumCulled = false;
    root.add(pillars);
  }

  // ---------- Hazards ----------

  for (const piece of view.course.filter(p => p.kind === "hazard")) {
    piece.hazards.forEach((s, h) => {
      for (const n of [0, 1]) {
        const thing = theme.hazard(random);
        const holder = group(thing);
        const phase = h * 0.31 + n * 0.5;
        const reach = path.widthAt(s) + 9;
        root.add(holder);
        moving.push(clock => {
          const t = (clock * 0.21 + phase) % 1;
          const across = (n ? 1 : -1) * (t * 2 - 1) * reach;
          path.at(s + n * 9 - 4, across, holder.position, theme.hazardFalls ? 0 : -Math.max(0, Math.abs(across) - reach + 7) * 1.6);
          if (theme.hazardFalls) {
            const falling = (clock * 0.55 + phase) % 1;
            holder.position.y += Math.abs(Math.cos(falling * Math.PI * 1.5)) * 26 * (1 - falling);
          }
          holder.rotation.y = path.yawAt(s) + (theme.hazardRolls ? 0 : n ? -Math.PI / 2 : Math.PI / 2);
          if (theme.hazardRolls) {
            thing.rotation.x = across / 2.4;
          }
        });
      }
    });
  }

  // ---------- Scenery ----------

  const isClear = (x, z, room) => !path.points.some((q, j) => j % 6 === 0 && Math.hypot(q.at.x - x, q.at.z - z) < q.width + room);
  /** Nothing tall may stand between a loop and the camera watching it. */
  const views = view.course.filter(c => c.kind === "loop").map(c => {
    const from = path.beside((c.start + c.end) / 2, 0, new THREE.Vector3());
    const { forward, beside } = path.pointAt(c.start + 2);
    return { from, to: from.clone().addScaledVector(beside, 66).addScaledVector(forward, 30) };
  });
  const blocks = ({ from, to }) => {
    const [dx, dz] = [to.x - from.x, to.z - from.z];
    const t = Math.min(1, Math.max(0, ((spot.x - from.x) * dx + (spot.z - from.z) * dz) / (dx * dx + dz * dz)));
    return Math.hypot(spot.x - from.x - dx * t, spot.z - from.z - dz * t) < 14 + 14 * (1 - t);
  };
  const scenery = [];
  const spot = new THREE.Vector3();
  for (let s = 18; s < view.courseLength - 5; s += 8) {
    for (const side of [-1, 1]) {
      // The cameras work from the near side, so anything there stands well back.
      const across = side < 0 ? 24 + random() * 34 : 46 + random() * 30;
      const { kind } = path.pointAt(s).piece;
      if (side < 0 && (s < 60 || s > view.courseLength - 90 || kind === "fork")) {
        continue;
      }
      path.beside(s, side * across, spot);
      const ground = path.groundAt(spot.x, spot.z);
      const isWet = path.liquid !== null && ground < path.liquid;
      const choices = isWet ? theme.afloat : theme.things;
      if (!choices?.length || isWet && random() < 0.6 || !isClear(spot.x, spot.z, 7) || views.some(blocks)) {
        continue;
      }
      const thing = choices[Math.floor(random() * choices.length)](random);
      thing.scale.setScalar(0.9 + random() * 0.5);
      thing.position.set(spot.x, isWet ? path.liquid : ground - 0.15, spot.z);
      thing.rotation.y = random() * 6.28;
      scenery.push(thing);
      if (scenery.length === 24) {
        root.add(bake(...scenery.splice(0)));
      }
    }
  }
  root.add(bake(...scenery));
  theme.backdrop({ view, path, random, root, place, moving, bake });

  // ---------- The start and finish ----------

  const finish = arch("Finish", { post: "#d63c2f", colour: "#d63c2f", ink: "#ffffff" }, path.widthAt(view.courseLength), 13);
  place(finish, view.courseLength, 0);
  const map = chequers();
  map.repeat.set(0.25, 0.25);
  const lineAcross = height => s => { const w = path.widthAt(s); return [[-w, height], [w, height]]; };
  root.add(strip(path, view.courseLength - 2, view.courseLength + 2, lineAcross(0.06), new THREE.MeshStandardMaterial({ map, roughness: 0.8 })));
  root.add(strip(path, -0.5, 0.5, lineAcross(0.06), new THREE.MeshStandardMaterial({ color: "#ffffff" })));
  for (const s of [-24, 24, view.courseLength - 50, view.courseLength, view.courseLength + 50]) {
    const stand = grandstand(random);
    place(stand, s, -(path.widthAt(s) + 5));
    stand.position.y -= 0.9;
    crowds.push(...stand.userData.waves);
  }

  return {
    root, path, theme,
    animate(clock, excitement) {
      moving.forEach(move => move(clock));
      crowds.forEach((c, i) => { c.position.y = Math.abs(Math.sin(clock * (4 + excitement * 5) + i * 1.3)) * (0.12 + excitement * 0.5); });
    }
  };
}
