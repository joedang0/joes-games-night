import * as THREE from "three";
import { RoundedBoxGeometry } from "/lib/three/RoundedBoxGeometry.js";
import { illustration } from "/shared/common.js";

// Every model faces along +x and stands on y = 0. One unit is about a metre.

const WHITE = new THREE.MeshBasicMaterial({ color: "#ffffff", toneMapped: false });
const materials = new Map();
export function paint(colour, { shine = 0.65, glow = 0 } = {}) {
  const key = `${colour}/${shine}/${glow}`;
  if (!materials.has(key)) {
    materials.set(key, new THREE.MeshStandardMaterial({ color: colour, roughness: shine, emissive: colour, emissiveIntensity: glow }));
  }
  return materials.get(key);
}

const geometries = new Map();
function shape(key, make) {
  if (!geometries.has(key)) {
    geometries.set(key, make());
  }
  return geometries.get(key);
}

function part(geometry, colour, x, y, z, options = {}) {
  const mesh = new THREE.Mesh(geometry, colour.isMaterial ? colour : paint(colour, options));
  mesh.position.set(x, y, z);
  mesh.rotation.set(options.rx ?? 0, options.ry ?? 0, options.rz ?? 0);
  mesh.castShadow = true;
  mesh.receiveShadow = true;
  return mesh;
}

export const box = (w, h, d, colour, x, y, z, options = {}) => {
  const round = Math.min(options.round ?? 0.12, w / 2.1, h / 2.1, d / 2.1);
  // Corners nobody could see from the sofa aren't worth rounding.
  return part(shape(`b${w},${h},${d},${round}`, () => round / Math.max(w, h, d) < 0.03 ? new THREE.BoxGeometry(w, h, d) : new RoundedBoxGeometry(w, h, d, 2, round)), colour, x, y, z, options);
};
export const ball = (r, colour, x, y, z, options = {}) => {
  const mesh = part(shape("ball", () => new THREE.SphereGeometry(1, 18, 11)), colour, x, y, z, options);
  mesh.scale.set(r * (options.sx ?? 1), r * (options.sy ?? 1), r * (options.sz ?? 1));
  return mesh;
};
export const tube = (r1, r2, length, colour, x, y, z, options = {}) =>
  part(shape(`t${r1},${r2},${length}`, () => new THREE.CylinderGeometry(r1, r2, length, 14)), colour, x, y, z, options);
const pill = (r, length, colour, x, y, z, options = {}) =>
  part(shape(`p${r},${length}`, () => new THREE.CapsuleGeometry(r, length, 4, 12)), colour, x, y, z, options);

const BAKED = [new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.2 }), new THREE.MeshLambertMaterial({ vertexColors: true })];

/** Joins lots of little plain-coloured shapes into one or two, which is far less work for the Deck. */
export function bake(...things) {
  const holder = new THREE.Group();
  holder.add(...things);
  holder.updateMatrixWorld(true);
  const batches = BAKED.map(() => ({ positions: [], normals: [], colours: [], faces: [] }));
  const spot = new THREE.Vector3();
  const turn = new THREE.Matrix3();
  const kept = [];
  holder.traverse(thing => {
    if (!thing.isMesh) {
      return;
    }
    if (thing.isInstancedMesh || !thing.material.isMeshStandardMaterial || thing.material.map || thing.material.vertexColors) {
      kept.push(thing);
      return;
    }
    const { positions, normals, colours, faces } = batches[thing.material.roughness < 0.4 ? 0 : 1];
    const { position, normal } = thing.geometry.attributes;
    const { index } = thing.geometry;
    const first = positions.length / 3;
    turn.getNormalMatrix(thing.matrixWorld);
    for (let i = 0; i < position.count; i++) {
      spot.fromBufferAttribute(position, i).applyMatrix4(thing.matrixWorld);
      positions.push(spot.x, spot.y, spot.z);
      spot.fromBufferAttribute(normal, i).applyMatrix3(turn).normalize();
      normals.push(spot.x, spot.y, spot.z);
      colours.push(thing.material.color.r, thing.material.color.g, thing.material.color.b);
    }
    for (let i = 0; i < (index ?? position).count; i++) {
      faces.push(first + (index ? index.getX(i) : i));
    }
  });
  const result = new THREE.Group();
  for (const mesh of kept) {
    const matrix = mesh.matrixWorld.clone();
    mesh.removeFromParent();
    matrix.decompose(mesh.position, mesh.quaternion, mesh.scale);
    result.add(mesh);
  }
  batches.forEach(({ positions, normals, colours, faces }, i) => {
    if (faces.length) {
      const geometry = new THREE.BufferGeometry();
      geometry.setAttribute("position", new THREE.Float32BufferAttribute(positions, 3));
      geometry.setAttribute("normal", new THREE.Float32BufferAttribute(normals, 3));
      geometry.setAttribute("color", new THREE.Float32BufferAttribute(colours, 3));
      geometry.setIndex(faces);
      const mesh = new THREE.Mesh(geometry, BAKED[i]);
      mesh.castShadow = mesh.receiveShadow = true;
      mesh.userData.ownShape = true;
      result.add(mesh);
    }
  });
  return result;
}

function eyes(x, y, gap, size) {
  return [1, -1].flatMap(side => [ball(size, "#ffffff", x, y, side * gap), ball(size * 0.55, "#141414", x + size * 0.65, y, side * gap)]);
}

function place(x, y, z, ...parts) {
  const group = bake(...parts);
  group.position.set(x, y, z);
  return group;
}

function wheel(x, z, r, wide = 0.22) {
  const group = place(x, r, z, tube(r, r, wide, "#1d2023", 0, 0, 0, { rx: Math.PI / 2 }), tube(r * 0.6, r * 0.6, wide + 0.03, "#c9ced2", 0, 0, 0, { rx: Math.PI / 2, shine: 0.3 }),
    box(r * 1.1, r * 0.2, wide + 0.06, "#6a7278", 0, 0, 0, { round: 0.02 }));
  group.userData.r = r;
  return group;
}

function leg(x, z, length, r, colour, phase, foot = "#3a2a20") {
  const group = place(x, length, z, pill(r, length - r * 2, colour, 0, -length / 2, 0), ball(r * 1.25, foot, r * 0.5, -length + r * 0.7, 0, { sy: 0.6, sx: 1.2 }));
  group.userData.phase = phase;
  return group;
}

const fourLegs = (front, back, z, length, r, colour, foot) =>
  [leg(front, z, length, r, colour, 0, foot), leg(front, -z, length, r, colour, Math.PI, foot), leg(back, z, length, r, colour, Math.PI, foot), leg(back, -z, length, r, colour, 0, foot)];

const MOUNTS = {
  sofa: () => ({
    seat: [0, 1.15],
    wheels: [wheel(1.2, 0.75, 0.26), wheel(1.2, -0.75, 0.26), wheel(-1.2, 0.75, 0.26), wheel(-1.2, -0.75, 0.26)],
    parts: [box(3.2, 0.5, 1.7, "#8a44ab", 0, 0.7, 0), box(3.2, 1.3, 0.45, "#6f358b", 0, 1.35, -0.75, { round: 0.2 }), box(0.45, 0.95, 1.8, "#7b3c9a", 1.5, 1.1, 0, { round: 0.2 }),
      box(0.45, 0.95, 1.8, "#7b3c9a", -1.5, 1.1, 0, { round: 0.2 }), box(1.25, 0.28, 1.2, "#a75cc9", 0.65, 1.02, 0.1), box(1.25, 0.28, 1.2, "#a75cc9", -0.65, 1.02, 0.1), box(0.6, 0.6, 0.2, "#f5b82e", 1, 1.4, -0.35, { rz: 0.4 })]
  }),
  trolley: () => {
    const wire = paint("#c4ced5", { shine: 0.25 });
    const bars = [];
    for (let i = 0; i <= 7; i++) {
      bars.push(box(0.05, 1, 0.05, wire, -1.15 + i * 0.34, 1.35, 0.72, { round: 0.02 }), box(0.05, 1, 0.05, wire, -1.15 + i * 0.34, 1.35, -0.72, { round: 0.02 }));
    }
    for (let i = 0; i <= 4; i++) {
      bars.push(box(0.05, 1, 0.05, wire, 1.25, 1.35, -0.7 + i * 0.35, { round: 0.02 }));
    }
    for (const y of [0.88, 1.35, 1.85]) {
      bars.push(box(2.5, 0.07, 0.07, wire, 0.03, y, 0.72, { round: 0.02 }), box(2.5, 0.07, 0.07, wire, 0.03, y, -0.72, { round: 0.02 }), box(0.07, 0.07, 1.45, wire, 1.25, y, 0, { round: 0.02 }));
    }
    return {
      seat: [0, 1.0],
      wheels: [wheel(0.95, 0.6, 0.24, 0.14), wheel(0.95, -0.6, 0.24, 0.14), wheel(-0.95, 0.6, 0.24, 0.14), wheel(-0.95, -0.6, 0.24, 0.14)],
      parts: [...bars, box(2.4, 0.08, 1.4, wire, 0, 0.85, 0), box(2.2, 0.1, 1.2, "#5f6b74", 0, 0.52, 0), box(0.12, 0.14, 1.6, "#e0362c", -1.6, 2.05, 0), box(0.5, 0.08, 0.08, wire, -1.38, 1.98, 0.65), box(0.5, 0.08, 0.08, wire, -1.38, 1.98, -0.65)]
    };
  },
  bathtub: () => ({
    seat: [-0.3, 1.0],
    wheels: [wheel(1, 0.6, 0.26), wheel(1, -0.6, 0.26), wheel(-1, 0.6, 0.26), wheel(-1, -0.6, 0.26)],
    parts: [box(3.1, 0.95, 1.6, "#f3f7f8", 0, 0.98, 0, { round: 0.42, shine: 0.2 }), box(3.4, 0.16, 1.85, "#ffffff", 0, 1.45, 0, { shine: 0.2, round: 0.07 }), box(2.9, 0.12, 1.45, "#8fd4ee", 0, 1.5, 0),
      ...[[0.7, 0.3, 0.3], [1.1, -0.3, 0.26], [0.4, -0.45, 0.3], [-1.1, 0.35, 0.28], [-1, -0.4, 0.24], [0.9, 0.05, 0.36], [1.55, 0.6, 0.18]].map(([x, z, r]) => ball(r, "#ffffff", x, 1.6, z, { shine: 0.15 })),
      tube(0.08, 0.08, 0.8, "#d9a93b", 1.55, 1.75, 0, { shine: 0.2 }), tube(0.08, 0.08, 0.4, "#d9a93b", 1.38, 2.12, 0, { rz: Math.PI / 2, shine: 0.2 }), ball(0.26, "#ffd23f", 0.65, 1.8, 0.35), ball(0.17, "#ffd23f", 0.8, 2.1, 0.35), box(0.16, 0.07, 0.14, "#f08a24", 0.98, 2.08, 0.35)]
  }),
  chair: () => ({
    seat: [0, 1.35],
    wheels: Array.from({ length: 5 }, (_, i) => wheel(Math.cos(i * 1.257) * 0.95, Math.sin(i * 1.257) * 0.95, 0.17, 0.14)),
    parts: [...Array.from({ length: 5 }, (_, i) => box(0.95, 0.11, 0.16, "#2d343a", Math.cos(i * 1.257) * 0.48, 0.38, Math.sin(i * 1.257) * 0.48, { ry: -i * 1.257 })), tube(0.1, 0.1, 0.8, "#8b959c", 0, 0.75, 0, { shine: 0.2 }),
      box(1.5, 0.3, 1.45, "#35506b", 0, 1.2, 0), box(0.28, 1.6, 1.3, "#2d4359", -0.85, 2.05, 0, { rz: 0.1, round: 0.14 }), box(0.85, 0.12, 0.2, "#1d2328", 0.05, 1.75, 0.8), box(0.85, 0.12, 0.2, "#1d2328", 0.05, 1.75, -0.8), box(0.1, 0.5, 0.1, "#1d2328", 0, 1.5, 0.8), box(0.1, 0.5, 0.1, "#1d2328", 0, 1.5, -0.8)]
  }),
  mower: () => ({
    seat: [-0.6, 1.25],
    wheels: [wheel(-0.85, 0.75, 0.55, 0.34), wheel(-0.85, -0.75, 0.55, 0.34), wheel(1.15, 0.65, 0.34, 0.24), wheel(1.15, -0.65, 0.34, 0.24)],
    parts: [box(1.5, 0.75, 1.1, "#d3392c", 0.95, 1.05, 0, { round: 0.25, shine: 0.3 }), box(1.8, 0.35, 1.2, "#a92a20", -0.7, 0.85, 0), box(0.16, 0.16, 1, "#ffd23f", 1.7, 1.1, 0, { glow: 0.5 }), box(2.2, 0.2, 2.1, "#23272b", 0.1, 0.42, 0), box(0.2, 0.6, 0.9, "#23272b", -1.25, 1.5, 0),
      tube(0.05, 0.05, 0.8, "#23272b", 0.15, 1.65, 0, { rz: 0.5 }), tube(0.34, 0.34, 0.07, "#23272b", -0.05, 1.98, 0, { rz: 0.5 }), tube(0.07, 0.07, 0.6, "#5a6268", 1.3, 1.6, 0.3)]
  }),
  ostrich: () => ({
    seat: [-0.25, 2.1],
    legs: [leg(0, 0.3, 1.3, 0.11, "#e6a58c", 0, "#c47d63"), leg(0, -0.3, 1.3, 0.11, "#e6a58c", Math.PI, "#c47d63")],
    parts: [ball(0.95, "#26242a", -0.1, 1.75, 0, { sy: 0.62, sz: 0.68 }), ball(0.4, "#f4f1e6", -1.05, 1.95, 0, { sy: 0.9 }), ball(0.3, "#f4f1e6", -1.3, 2.2, 0.1), ball(0.5, "#38343d", -0.2, 1.75, 0.55, { sx: 1.3, sz: 0.4 }), ball(0.5, "#38343d", -0.2, 1.75, -0.55, { sx: 1.3, sz: 0.4 }),
      pill(0.13, 1.35, "#e6a58c", 1, 2.55, 0, { rz: -0.25 }), ball(0.3, "#e6a58c", 1.22, 3.4, 0), box(0.55, 0.12, 0.24, "#f0b23c", 1.6, 3.34, 0), ...eyes(1.34, 3.5, 0.2, 0.12)]
  }),
  snail: () => ({
    seat: [-0.4, 2.2],
    slides: true,
    parts: [pill(0.36, 2.6, "#c0b06c", 0, 0.32, 0, { rz: Math.PI / 2 }), pill(0.32, 0.9, "#c0b06c", 1.45, 0.85, 0, { rz: -0.2 }), ball(1.05, "#a9572c", -0.35, 1.35, 0, { sz: 0.62 }), ball(0.74, "#c97a45", -0.35, 1.35, 0.22, { sz: 0.7 }), ball(0.45, "#8c4420", -0.35, 1.35, 0.48, { sz: 0.7 }), ball(0.74, "#c97a45", -0.35, 1.35, -0.22, { sz: 0.7 }), ball(0.45, "#8c4420", -0.35, 1.35, -0.48, { sz: 0.7 }),
      tube(0.05, 0.05, 0.7, "#c0b06c", 1.6, 1.75, 0.2, { rx: 0.25 }), tube(0.05, 0.05, 0.7, "#c0b06c", 1.6, 1.75, -0.2, { rx: -0.25 }), ...eyes(1.6, 2.15, 0.3, 0.19)]
  }),
  llama: () => ({
    seat: [-0.2, 1.95],
    legs: fourLegs(0.75, -0.85, 0.32, 1.05, 0.14, "#e6d6b4", "#6b5a3c"),
    parts: [box(2.4, 0.95, 0.95, "#f3e7cd", -0.05, 1.45, 0, { round: 0.42 }), ball(0.5, "#fbf3e0", 0.8, 1.65, 0), box(0.9, 0.12, 1.05, "#d6455f", -0.2, 1.93, 0), box(0.9, 0.5, 1.08, "#d6455f", -0.2, 1.65, 0, { round: 0.05 }), box(0.92, 0.1, 1.1, "#f7d23e", -0.2, 1.55, 0, { round: 0.03 }),
      pill(0.28, 1.1, "#f3e7cd", 1.2, 2.3, 0, { rz: -0.15 }), box(0.8, 0.45, 0.5, "#f3e7cd", 1.5, 3.1, 0, { round: 0.2 }), box(0.25, 0.25, 0.32, "#c9b48a", 1.88, 3.02, 0), box(0.12, 0.45, 0.12, "#f3e7cd", 1.25, 3.5, 0.16), box(0.12, 0.45, 0.12, "#f3e7cd", 1.25, 3.5, -0.16), ball(0.28, "#fbf3e0", 1.3, 3.35, 0), ...eyes(1.6, 3.2, 0.24, 0.09), ball(0.2, "#fbf3e0", -1.3, 1.7, 0)]
  }),
  pig: () => ({
    seat: [-0.2, 1.65],
    legs: fourLegs(0.7, -0.8, 0.38, 0.62, 0.17, "#e58d9c", "#8f4a56"),
    parts: [ball(1, "#f4a7b5", -0.1, 1.1, 0, { sx: 1.35, sy: 0.72, sz: 0.76 }), ball(0.62, "#f4a7b5", 1.2, 1.35, 0), tube(0.27, 0.3, 0.3, "#e58d9c", 1.82, 1.3, 0, { rz: Math.PI / 2 }), ball(0.06, "#7a3a45", 1.98, 1.34, 0.1), ball(0.06, "#7a3a45", 1.98, 1.34, -0.1), box(0.1, 0.4, 0.34, "#e58d9c", 1.15, 1.92, 0.36, { rx: 0.4 }), box(0.1, 0.4, 0.34, "#e58d9c", 1.15, 1.92, -0.36, { rx: -0.4 }), ...eyes(1.62, 1.6, 0.25, 0.1),
      part(shape("tail", () => new THREE.TorusGeometry(0.16, 0.05, 8, 16)), "#e58d9c", -1.5, 1.3, 0)]
  }),
  panto: () => ({
    seat: [-0.2, 2],
    legs: [leg(0.75, 0.32, 1.1, 0.17, "#3d5a80", 0, "#111111"), leg(0.75, -0.32, 1.1, 0.17, "#3d5a80", Math.PI, "#111111"), leg(-0.85, 0.32, 1.1, 0.17, "#6b7f3a", Math.PI, "#7a4a1f"), leg(-0.85, -0.32, 1.1, 0.17, "#6b7f3a", 0, "#7a4a1f")],
    parts: [box(2.5, 1, 1.05, "#b1773f", -0.05, 1.5, 0, { round: 0.3 }), box(0.06, 1.04, 1.09, "#8a5629", -0.15, 1.5, 0, { round: 0.02 }), ball(0.28, "#7f4f28", -0.8, 1.6, 0.42, { sz: 0.45 }), ball(0.22, "#7f4f28", 0.4, 1.35, 0.44, { sz: 0.4 }), box(0.65, 1.3, 0.7, "#b1773f", 1.15, 2.3, 0, { rz: -0.3, round: 0.25 }), box(1.2, 0.7, 0.72, "#b1773f", 1.7, 2.95, 0, { round: 0.25, rz: -0.15 }), box(0.35, 0.55, 0.74, "#e8c39a", 2.2, 2.85, 0, { round: 0.15 }), box(0.1, 0.16, 0.5, "#ffffff", 2.4, 2.65, 0, { round: 0.02 }),
      ...eyes(1.75, 3.3, 0.3, 0.17), box(0.16, 0.4, 0.16, "#8a5629", 1.3, 3.45, 0.2), box(0.16, 0.4, 0.16, "#8a5629", 1.3, 3.45, -0.2), ...[0, 1, 2, 3].map(i => box(0.3, 0.4, 0.14, "#4a2c14", 1.2 - i * 0.22, 3.2 - i * 0.42, 0)), pill(0.13, 0.8, "#4a2c14", -1.45, 1.4, 0, { rz: -0.35 })]
  })
};

/** The player's selfie, or their cartoon face, in a circle, plus whatever has been thrown at it. */
function createPortrait(runner, trackId) {
  const canvas = document.createElement("canvas");
  canvas.width = canvas.height = 256;
  const pen = canvas.getContext("2d");
  const texture = new THREE.CanvasTexture(canvas);
  texture.colorSpace = THREE.SRGBColorSpace;
  texture.anisotropy = 4;
  let picture = null;
  let mess = [];
  function draw() {
    if (picture) {
      const size = Math.min(picture.width, picture.height) || 256;
      pen.drawImage(picture, (picture.width - size) / 2, (picture.height - size) / 2, size, size, 0, 0, 256, 256);
    }
    for (const kind of mess) {
      const paintOn = MESS[kind]?.[trackId] ?? MESS[kind];
      paintOn?.(pen);
    }
    texture.needsUpdate = true;
  }
  function load(latest) {
    const next = new Image();
    next.onload = () => { picture = next; draw(); };
    if (latest.photo) {
      next.src = latest.photo;
    } else {
      const svg = illustration({ id: latest.playerId ?? latest.id });
      svg.setAttribute("xmlns", "http://www.w3.org/2000/svg");
      svg.setAttribute("width", 256);
      svg.setAttribute("height", 256);
      next.src = `data:image/svg+xml,${encodeURIComponent(svg.outerHTML)}`;
    }
  }
  load(runner);
  return {
    texture, load,
    dirty(kinds) {
      if (kinds.join() !== mess.join()) {
        mess = kinds;
        draw();
      }
    }
  };
}

function nameTag(name, colour) {
  const canvas = document.createElement("canvas");
  const pen = canvas.getContext("2d");
  const font = "64px Righteous, sans-serif";
  pen.font = font;
  canvas.width = Math.ceil(pen.measureText(name).width) + 76;
  canvas.height = 92;
  pen.font = font;
  pen.fillStyle = "#ffffff";
  pen.beginPath();
  pen.roundRect(0, 0, canvas.width, 92, 18);
  pen.fill();
  pen.fillStyle = colour;
  pen.fillRect(18, 16, 16, 60);
  pen.fillStyle = "#1f2a1c";
  pen.textBaseline = "middle";
  pen.fillText(name, 50, 49);
  const map = new THREE.CanvasTexture(canvas);
  map.colorSpace = THREE.SRGBColorSpace;
  const sprite = new THREE.Sprite(new THREE.SpriteMaterial({ map, toneMapped: false, fog: false, depthTest: false }));
  sprite.userData.shape = canvas.width / canvas.height;
  sprite.renderOrder = 10;
  return sprite;
}

function goose() {
  const group = new THREE.Group();
  const wings = [1, -1].map(side => {
    const wing = new THREE.Group();
    wing.position.set(0, 0.1, side * 0.22);
    wing.add(box(0.6, 0.07, 1, "#e9edf0", 0, 0, side * 0.5, { round: 0.03 }));
    wing.userData.side = side;
    return wing;
  });
  group.add(bake(ball(0.5, "#ffffff", 0, 0, 0, { sy: 0.6, sz: 0.6 }), pill(0.1, 0.6, "#ffffff", 0.55, 0.35, 0, { rz: -0.6 }), ball(0.18, "#ffffff", 0.8, 0.7, 0), box(0.34, 0.09, 0.14, "#f08a24", 1.05, 0.68, 0, { round: 0.03 }), ...eyes(0.88, 0.76, 0.12, 0.05)), ...wings);
  group.userData.wings = wings;
  return group;
}

export const RIDER_SIZE = 1.3;

/** Hats perch on top of the head, so they never cover the selfie. Each stands on y = 0 and is about 1.5 wide. */
const HATS = {
  cap: c => [ball(0.72, c, 0, 0, 0), box(1, 0.09, 0.6, c, 0, 0.06, 0.62, { rx: 0.1, round: 0.04 }), ball(0.1, "#ffffff", 0, 0.72, 0)],
  top: c => [tube(0.95, 0.95, 0.1, "#2b2f36", 0, 0.1, 0), tube(0.62, 0.55, 1.15, "#2b2f36", 0, 0.65, 0), tube(0.6, 0.6, 0.24, c, 0, 0.28, 0)],
  crown: c => [tube(0.72, 0.66, 0.42, "#f5b82e", 0, 0.25, 0, { shine: 0.25 }), ...Array.from({ length: 7 }, (_, i) => tube(0.01, 0.2, 0.5, "#f5b82e", Math.cos(i * 0.9) * 0.6, 0.66, Math.sin(i * 0.9) * 0.6, { shine: 0.25 })), ball(0.13, c, 0, 0.27, 0.7), ball(0.1, "#e23d3d", 0.4, 0.27, 0.56), ball(0.1, "#2f7de1", -0.4, 0.27, 0.56)],
  party: c => [tube(0.01, 0.6, 1.5, c, 0, 0.75, 0), tube(0.32, 0.42, 0.16, "#ffffff", 0, 0.6, 0), ball(0.18, "#ffffff", 0, 1.5, 0)],
  cone: () => [box(1.4, 0.12, 1.4, "#ff6a1f", 0, 0.08, 0, { round: 0.05 }), tube(0.1, 0.52, 1.5, "#ff6a1f", 0, 0.85, 0), tube(0.26, 0.38, 0.42, "#ffffff", 0, 0.8, 0)],
  viking: () => [ball(0.76, "#9aa5ae", 0, 0, 0, { shine: 0.25 }), tube(0.79, 0.79, 0.18, "#d9a93b", 0, 0.1, 0, { shine: 0.25 }), ...[1, -1].flatMap(s => [pill(0.17, 0.4, "#f4ead0", s * 0.9, 0.4, 0, { rz: s * -1.1 }), tube(0.01, 0.16, 0.6, "#f4ead0", s * 1.22, 0.82, 0, { rz: s * -0.15 })])],
  cowboy: c => [ball(1.2, "#8a5629", 0, 0.1, 0, { sy: 0.1, sz: 0.8 }), box(1, 0.75, 0.85, "#a8703f", 0, 0.48, 0, { round: 0.3 }), box(1.03, 0.16, 0.88, c, 0, 0.24, 0, { round: 0.06 }), ...[1, -1].map(s => ball(0.3, "#8a5629", s * 1.1, 0.24, 0, { sy: 0.5, sz: 1.7 }))],
  chef: () => [tube(0.6, 0.6, 0.7, "#ffffff", 0, 0.3, 0), ...Array.from({ length: 6 }, (_, i) => ball(0.42, "#ffffff", Math.cos(i * 1.05) * 0.42, 0.9, Math.sin(i * 1.05) * 0.42)), ball(0.5, "#ffffff", 0, 1.15, 0)],
  propeller: () => [ball(0.72, "#e23d3d", -0.02, 0, 0), ball(0.73, "#2f7de1", 0.03, 0, 0, { sx: 0.5 }), tube(0.05, 0.05, 0.4, "#23272b", 0, 0.85, 0), ball(0.1, "#f5b82e", 0, 1.05, 0)],
  plant: () => [tube(0.68, 0.48, 0.75, "#c9683c", 0, 0.4, 0), tube(0.76, 0.76, 0.18, "#dd7d4f", 0, 0.75, 0), ...Array.from({ length: 6 }, (_, i) => ball(0.55, i % 2 ? "#3f9c4a" : "#59b862", Math.cos(i * 1.05) * 0.4, 1.25, Math.sin(i * 1.05) * 0.4, { sx: 0.35, sz: 0.35, sy: 1.1 })), ball(0.24, "#e85aa5", 0, 1.8, 0)],
  duck: () => [ball(0.72, "#ffd23f", 0, 0.35, 0, { sy: 0.65 }), ball(0.42, "#ffd23f", 0.3, 1.05, 0.1), box(0.36, 0.12, 0.3, "#f08a24", 0.75, 1, 0.1), ball(0.08, "#111111", 0.55, 1.2, 0.38), ball(0.24, "#ffd23f", -0.7, 0.6, 0)],
  pan: () => [tube(0.75, 0.75, 0.8, "#7d8992", 0, 0.4, 0, { shine: 0.25 }), tube(0.78, 0.78, 0.1, "#aab4bb", 0, 0.05, 0, { shine: 0.25 }), box(1.2, 0.14, 0.2, "#23272b", 1.25, 0.25, 0)]
};

// ---------- What the race does to their faces ----------

const blob = (pen, colour, x, y, r, drips = 0) => {
  pen.fillStyle = colour;
  pen.beginPath();
  for (let i = 0; i <= 24; i++) {
    const far = r * (0.78 + 0.22 * Math.sin(i * 2.6 + x) + (i % 4 === 0 ? 0.25 : 0));
    pen.lineTo(x + Math.cos(i * 0.2618) * far, y + Math.sin(i * 0.2618) * far);
  }
  pen.fill();
  for (let i = 0; i < drips; i++) {
    const at = x - r * 0.6 + i * r * 1.2 / Math.max(1, drips - 1);
    pen.beginPath();
    pen.roundRect(at - r * 0.13, y, r * 0.26, r * (1.1 + (i * 7 % 5) * 0.22), r * 0.13);
    pen.fill();
  }
};
const splats = (pen, colour, light) => {
  [[52, 62, 40, 3], [205, 95, 34, 2], [70, 205, 30, 0], [176, 218, 24, 0], [140, 26, 26, 2]].forEach(([x, y, r, drips]) => blob(pen, colour, x, y, r, drips));
  [[42, 52, 11], [198, 86, 9], [64, 198, 8]].forEach(([x, y, r]) => blob(pen, light, x, y, r));
};
const wash = (pen, colour, strength) => { pen.globalAlpha = strength; pen.fillStyle = colour; pen.fillRect(0, 0, 256, 256); pen.globalAlpha = 1; };
const label = (pen, text, colour, ink, turn = -0.18, y = 190) => {
  pen.save();
  pen.translate(128, y);
  pen.rotate(turn);
  pen.fillStyle = colour;
  pen.fillRect(-104, -27, 208, 54);
  pen.fillStyle = ink;
  pen.font = "36px Righteous, sans-serif";
  pen.textAlign = "center";
  pen.textBaseline = "middle";
  pen.fillText(text, 0, 2, 194);
  pen.restore();
};
const plaster = (pen, x, y, turn) => {
  pen.save();
  pen.translate(x, y);
  pen.rotate(turn);
  pen.fillStyle = "#f0c08f";
  pen.beginPath();
  pen.roundRect(-38, -13, 76, 26, 12);
  pen.fill();
  pen.fillStyle = "#d99c63";
  pen.fillRect(-13, -13, 26, 26);
  pen.restore();
};
const tyre = pen => {
  pen.save();
  pen.translate(128, 128);
  pen.rotate(0.45);
  pen.fillStyle = "#1d2023d0";
  for (let y = -170; y < 170; y += 24) {
    pen.fillRect(-34, y, 30, 14);
    pen.fillRect(4, y + 10, 30, 14);
  }
  pen.restore();
};
const web = pen => {
  pen.strokeStyle = "#ffffffe0";
  pen.lineWidth = 3.5;
  for (const [x, y, from] of [[18, 40, 0], [238, 216, Math.PI]]) {
    for (let i = 0; i < 5; i++) {
      pen.beginPath();
      pen.moveTo(x, y);
      pen.lineTo(x + Math.cos(from - 0.5 + i * 0.5) * 130, y + Math.sin(from - 0.5 + i * 0.5) * 130);
      pen.stroke();
    }
    for (const r of [35, 65, 95]) {
      pen.beginPath();
      pen.arc(x, y, r, from - 0.5, from + 1.5);
      pen.stroke();
    }
  }
};
const frost = pen => { wash(pen, "#5fc4ff", 0.42); [[30, 70, 26], [220, 60, 30], [60, 225, 30], [200, 215, 26], [128, 18, 30]].forEach(([x, y, r]) => blob(pen, "#ffffff", x, y, r)); };

/** Cartoon mess, drawn over the selfie. It stays there until the next race. */
const MESS = {
  banana: pen => splats(pen, "#ffe14f", "#fff6b8"),
  rocket: pen => { wash(pen, "#1b1512", 0.4); [[40, 90, 34], [215, 150, 38], [120, 232, 30], [150, 24, 24]].forEach(([x, y, r]) => blob(pen, "#1b1512c0", x, y, r)); },
  ufo: pen => wash(pen, "#5dff4a", 0.38),
  trip: pen => { [[45, 190, 36], [212, 70, 28], [200, 215, 24]].forEach(([x, y, r]) => blob(pen, "#6b4a2b", x, y, r)); plaster(pen, 172, 48, 0.4); },
  geese: pen => { plaster(pen, 70, 78, -0.6); plaster(pen, 190, 190, 0.5); pen.fillStyle = "#ffffff"; [[190, 60, 0.6], [60, 190, -0.7], [128, 226, 1.4], [40, 128, 1]].forEach(([x, y, turn]) => { pen.beginPath(); pen.ellipse(x, y, 32, 9, turn, 0, 7); pen.fill(); }); },
  deadend: pen => label(pen, "Lost", "#f5b82e", "#1f2a1c", 0.14, 218),
  hit: {
    pier: pen => splats(pen, "#e6c47c", "#fbe4b0"), carpark: tyre, alps: frost, volcano: pen => splats(pen, "#ff7a1f", "#ffd23f"), kitchen: pen => splats(pen, "#ff9d2e", "#ffd08a"), moon: pen => splats(pen, "#b04fff", "#e0b3ff"),
    haunted: web, splash: pen => { wash(pen, "#2fa7ff", 0.25); [[50, 80, 18], [200, 60, 22], [70, 200, 22], [190, 200, 16], [128, 30, 14]].forEach(([x, y, r]) => { blob(pen, "#bfe9ffd0", x, y, r); }); }, market: pen => splats(pen, "#ffc52e", "#ffe9a0"), body: pen => splats(pen, "#7ed63a", "#c8f58f")
  },
  gag: {
    pier: pen => splats(pen, "#ffffff", "#d8dfe2"), carpark: pen => label(pen, "Fined £60", "#ffe14f", "#1f2a1c"), alps: pen => { [[62, 84, 0.5], [196, 112, -0.4], [92, 204, 0.2]].forEach(([x, y, turn]) => { pen.save(); pen.translate(x, y); pen.rotate(turn); pen.fillStyle = "#e2336a"; pen.beginPath(); pen.ellipse(-13, -5, 18, 9, 0.35, 0, 7); pen.ellipse(13, -5, 18, 9, -0.35, 0, 7); pen.ellipse(0, 8, 26, 9, 0, 0, 7); pen.fill(); pen.restore(); }); },
    volcano: pen => { wash(pen, "#f7cb35", 0.35); splats(pen, "#f7cb35", "#fff0a6"); }, kitchen: pen => { plaster(pen, 80, 70, 0.5); plaster(pen, 178, 96, -0.5); plaster(pen, 120, 212, 0.1); }, moon: pen => label(pen, "Rejected", "#d33b30", "#ffffff"),
    haunted: pen => { wash(pen, "#dff2ff", 0.6); web(pen); }, splash: pen => splats(pen, "#2a1f4a", "#6d5aa8"), market: pen => label(pen, "Reduced 9p", "#ffe14f", "#d33b30"), body: pen => { wash(pen, "#ff9db0", 0.35); splats(pen, "#ffd9e2", "#ffffff"); }
  }
};

/** How the rest of them moves on the podium. t is a clock, and each says how to hold the body. */
const DANCES = {
  hop: t => ({ y: Math.abs(Math.sin(t * 6)) * 0.9 }),
  spin: t => ({ ry: t * 7, y: Math.abs(Math.sin(t * 3.5)) * 0.4 }),
  worm: t => ({ rz: Math.sin(t * 6) * 0.55, y: Math.abs(Math.cos(t * 6)) * 0.5 }),
  flip: t => { const f = Math.min(1, (t * 0.75 % 1) * 1.6); return { rz: -Math.PI * 2 * f, y: Math.sin(Math.PI * f) * 3.2 }; },
  robot: t => ({ ry: Math.round(Math.sin(t * 2.2) * 2) * 0.55, rx: Math.round(Math.sin(t * 4.4)) * 0.22, y: 0 }),
  moonwalk: t => ({ x: Math.sin(t * 1.6) * 0.8, rz: Math.sin(t * 8) * 0.08 - 0.15, y: 0 })
};

/** A rider on their mount. Call animate every frame. */
export function buildRunner(runner, colour, trackId) {
  const mount = MOUNTS[runner.mountId]();
  const { wheels = [], legs = [], parts, slides } = mount;
  const [seatX, seatY] = mount.seat;
  const root = new THREE.Group();
  root.scale.setScalar(RIDER_SIZE);
  const body = new THREE.Group();
  root.add(body);
  body.add(bake(...parts), ...legs, ...wheels);

  const jockey = new THREE.Group();
  jockey.position.set(seatX, seatY, 0);
  const clothes = [pill(0.42, 0.5, colour, 0, 0.62, 0), box(0.2, 0.7, 0.87, "#ffffff", 0, 0.62, 0, { round: 0.08 })];
  for (const side of [1, -1]) {
    clothes.push(pill(0.14, 0.55, colour, 0.38, 0.75, side * 0.4, { rz: 1.15 }), ball(0.16, "#ffffff", 0.75, 0.62, side * 0.36),
      pill(0.17, 0.5, "#f6f3ea", 0.3, 0.18, side * 0.42, { rz: 1.25 }), pill(0.15, 0.35, "#23272b", 0.66, -0.12, side * 0.46));
  }
  jockey.add(bake(...clothes));
  const portrait = createPortrait(runner, trackId);
  // The head turns to face the camera, so everyone can always see who it is.
  const head = new THREE.Group();
  head.position.set(0.05, 2.15, 0);
  const face = new THREE.Mesh(shape("face", () => new THREE.CircleGeometry(1.02, 48)), new THREE.MeshBasicMaterial({ map: portrait.texture, toneMapped: false }));
  face.position.z = 0.13;
  const hat = place(0, 0.94, 0, ...HATS[runner.hat](colour));
  head.add(part(shape("rim", () => new THREE.CylinderGeometry(1.12, 1.12, 0.22, 48)), WHITE, 0, 0, 0, { rx: Math.PI / 2 }), face, hat);
  const blades = runner.hat === "propeller" ? place(0, 1.05, 0, box(1.7, 0.05, 0.26, "#f5b82e", 0, 0, 0, { round: 0.02 })) : null;
  if (blades) {
    hat.add(blades);
  }
  jockey.add(head);
  body.add(jockey);

  const tag = nameTag(runner.name, colour);
  root.add(tag);
  const flock = [0, 1, 2, 3].map(() => goose());
  flock.forEach(bird => { bird.visible = false; });
  root.add(...flock);

  let photo = runner.photo;
  let travelled = 0;
  let attack = 0;
  let lean = 0;
  let squashed = false;
  const wanted = new THREE.Vector3();
  const seed = Math.random() * 10;
  return {
    root, body, tag, runner,
    top: seatY + 4.4,
    /** Whatever has happened to them so far shows on their face for the rest of the race. */
    dirty(kinds) {
      portrait.dirty(kinds);
      squashed = kinds.includes("hit");
    },
    /** Puts a new selfie on, if they've taken one since the race was drawn. */
    showFace(latest) {
      if (latest.photo !== photo) {
        photo = latest.photo;
        portrait.load(latest);
      }
    },
    /**
     * @param now speed, clock, delta, cheering, and active: the kinds of thing happening to them, each with how far through it is
     */
    animate(now, camera) {
      const { speed, clock, delta, active } = now;
      travelled += speed * delta;
      for (const w of wheels) {
        w.rotation.z = -travelled / w.userData.r * 0.45;
      }
      const has = kind => active[kind] !== undefined;
      const stride = travelled * 0.85;
      // Legs keep going in mid-air, which is half the fun.
      const swing = has("ufo") || now.flying ? 1.1 : Math.min(1, speed / 7) * 0.85;
      for (const l of legs) {
        l.rotation.z = Math.sin((has("ufo") || now.flying ? clock * 22 : stride) + l.userData.phase) * swing;
      }
      const going = Math.min(1, speed / 12);
      const bounce = legs.length ? Math.abs(Math.sin(stride)) * 0.28 : Math.abs(Math.sin(stride * 1.7 + seed)) * 0.07;
      const dance = now.cheering ? DANCES[runner.dance](clock + seed) : null;
      const trouble = has("geese") || has("deadend") || has("gag");
      const ease = 1 - Math.exp(-delta * 7);
      const lifted = has("ufo") ? 7 * Math.min(1, active.ufo * 5, (1 - active.ufo) * 5) / RIDER_SIZE : 0;
      body.position.y += (bounce * going + lifted + (has("trip") ? 0.7 : 0) - body.position.y) * Math.min(1, ease * 3);
      lean += ((has("boost") || has("rocket") ? 0.25 : trouble ? -0.12 : 0) - lean) * ease;
      body.rotation.z = lean + Math.sin(stride) * 0.045 * going;
      body.rotation.x += ((has("trip") ? 1.45 : has("ufo") ? Math.sin(clock * 3) * 0.5 : trouble ? Math.sin(clock * 13 + seed) * 0.26 : Math.sin(stride * 0.5 + seed) * 0.03) - body.rotation.x) * ease;
      const spinning = has("banana") || has("ufo");
      body.rotation.y = spinning ? body.rotation.y + delta * (has("ufo") ? 2.5 : 15) : has("deadend") ? Math.sin(clock * 5) * 1.2 : body.rotation.y % (Math.PI * 2) * (1 - ease);
      // Flat as a pancake, then back up with a wobble.
      const flat = has("hit") ? active.hit < 0.1 ? 1 : active.hit < 0.75 ? 0.22 : 0.22 + (active.hit - 0.75) * 4 * 0.9 : 1;
      body.scale.set(1 + (1 - flat) * 0.45, flat, 1 + (1 - flat) * 0.45);
      if (dance) {
        body.position.set(dance.x ?? 0, dance.y, 0);
        body.rotation.set(dance.rx ?? 0, dance.ry ?? 0, dance.rz ?? 0);
      } else {
        body.position.x = 0;
      }
      head.scale.x += ((squashed ? 1.22 : 1) - head.scale.x) * ease;
      head.scale.y = 2 - head.scale.x - (squashed ? 0.08 : 0);
      if (blades) {
        blades.rotation.y = clock * (2 + speed);
      }
      if (slides) {
        const squash = 1 + Math.sin(clock * 9 + seed) * 0.07 * going;
        body.scale.x *= squash;
        body.scale.y *= 2 - squash;
      }
      jockey.position.y = seatY + Math.abs(Math.sin(stride + 0.6)) * 0.16 * going;
      jockey.rotation.z = -0.16 * going;
      root.updateWorldMatrix(true, false);
      head.parent.updateWorldMatrix(true, false);
      wanted.copy(camera.position);
      head.parent.worldToLocal(wanted).sub(head.position);
      head.rotation.set(0, Math.atan2(wanted.x, wanted.z), 0);
      head.rotateX(-Math.atan2(wanted.y, Math.hypot(wanted.x, wanted.z)) * 0.8);

      attack += ((has("geese") ? 1 : 0) - attack) * (1 - Math.exp(-delta * 3));
      flock.forEach((bird, i) => {
        bird.visible = attack > 0.02;
        const angle = clock * 3.4 + i * 1.57;
        const far = 1.9 + (1 - attack) * 26;
        bird.position.set(Math.cos(angle) * far, seatY + 1.4 + Math.sin(clock * 6 + i * 2) * 0.7 + (1 - attack) * 16, Math.sin(angle) * far);
        bird.rotation.y = Math.PI - angle + (Math.sin(clock * 4 + i) > 0 ? 0 : Math.PI / 2);
        bird.userData.wings.forEach(w => { w.rotation.x = Math.sin(clock * 24 + i) * 0.9 * w.userData.side; });
      });
    }
  };
}
