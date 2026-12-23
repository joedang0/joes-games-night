import * as THREE from "three";
import { illustration } from "/shared/common.js";
import { bake, ball, box, tube } from "/derby/models.js";

// Everything is carved from one kind of stone, stands on y = 0 and faces the camera along +z.
const STONE = "#ffffff";
const SMOOTH = { shine: 0.9 };

const sphere = (r, x, y, z, squash = {}) => ball(r, STONE, x, y, z, { ...SMOOTH, ...squash });
const block = (w, h, d, x, y, z, turn = {}) => box(w, h, d, STONE, x, y, z, { round: 0, ...SMOOTH, ...turn });
const drum = (top, bottom, height, x, y, z, turn = {}) => tube(top, bottom, height, STONE, x, y, z, { ...SMOOTH, ...turn });

/** A tapering piece of stone from one point to another. */
function limb(from, to, r1, r2 = r1) {
  const [a, b] = [new THREE.Vector3(...from), new THREE.Vector3(...to)];
  const mesh = drum(r2, r1, a.distanceTo(b), 0, 0, 0);
  mesh.position.copy(a).lerp(b, 0.5);
  mesh.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), b.sub(a).normalize());
  return mesh;
}
const arm = (shoulder, elbow, hand, r = 0.17) => [limb(shoulder, elbow, r, r * 0.9), limb(elbow, hand, r * 0.9, r * 0.75), sphere(r * 1.15, ...hand), sphere(r, ...elbow)];

const KINDS = {
  emperor: () => ({ stone: "#efe9dd", head: [0, 3.05, 0.1], parts: [
    drum(0.5, 0.95, 2, 0, 1, 0), sphere(0.62, 0, 2.05, 0, { sz: 0.75 }), ...[0, 1, 2, 3, 4].map(i => limb([-0.6 + i * 0.12, 2.3 - i * 0.12, 0.45], [0.55 + i * 0.07, 0.5 - i * 0.08, 0.7], 0.08)),
    ...arm([0.5, 2.3, 0], [1.05, 2.6, 0.2], [1.25, 3.4, 0.35]), ...arm([-0.5, 2.3, 0], [-0.85, 1.7, 0.2], [-0.4, 1.35, 0.7]),
    ...Array.from({ length: 9 }, (_, i) => sphere(0.17, Math.cos(i / 8 * Math.PI) * 0.82, 3.35 + Math.sin(i / 8 * Math.PI) * 0.55, 0.05, { sx: 0.6 }))] }),
  knight: () => ({ stone: "#8f98a3", metal: true, head: [0, 3.05, 0.15], parts: [
    block(1.25, 1.2, 0.75, 0, 1.9, 0), drum(0.55, 0.75, 0.45, 0, 1.2, 0), limb([0.33, 1.1, 0], [0.4, 0.1, 0.05], 0.27, 0.22), limb([-0.33, 1.1, 0], [-0.4, 0.1, 0.05], 0.27, 0.22), block(0.4, 0.2, 0.75, 0.4, 0.1, 0.2), block(0.4, 0.2, 0.75, -0.4, 0.1, 0.2),
    sphere(0.36, 0.8, 2.35, 0), sphere(0.36, -0.8, 2.35, 0), ...arm([0.8, 2.3, 0], [0.85, 1.75, 0.35], [0.12, 1.7, 0.75]), ...arm([-0.8, 2.3, 0], [-0.85, 1.75, 0.35], [-0.12, 1.7, 0.75]),
    block(0.18, 1.9, 0.07, 0, 0.75, 0.8), block(0.75, 0.13, 0.13, 0, 1.65, 0.8), drum(0.02, 0.2, 0.9, 0, 4.15, 0), block(0.1, 0.5, 0.9, 0, 3.95, -0.3)] }),
  pharaoh: () => ({ stone: "#c9a45c", head: [0, 3, 0.28], parts: [
    block(1.5, 2.3, 0.7, 0, 1.15, 0), block(1.9, 0.6, 0.75, 0, 2.15, 0), block(1.1, 0.5, 0.9, 0, 0.25, 0.1), block(1.75, 1.5, 0.5, 0, 2.95, -0.2), limb([0.8, 2.6, 0.1], [0.62, 1.8, 0.4], 0.24, 0.12), limb([-0.8, 2.6, 0.1], [-0.62, 1.8, 0.4], 0.24, 0.12),
    limb([0.75, 1.9, 0.4], [-0.45, 1.5, 0.55], 0.14), limb([-0.75, 1.9, 0.4], [0.45, 1.5, 0.55], 0.14), ...[0, 1, 2].map(i => block(1.54, 0.08, 0.74, 0, 0.5 + i * 0.3, 0)), limb([0, 3.6, 0.35], [0, 4.2, 0.55], 0.12, 0.05), sphere(0.14, 0, 4.2, 0.6)] }),
  dinosaur: () => ({ stone: "#e6dcc0", head: [0.75, 3.35, 0.55], turn: 0.25, parts: [
    limb([-0.6, 1.7, 0], [0.3, 2, 0.1], 0.13), limb([0.3, 2, 0.1], [0.7, 3, 0.3], 0.13, 0.1), limb([-0.6, 1.7, 0], [-1.7, 1.2, -0.2], 0.13, 0.08), limb([-1.7, 1.2, -0.2], [-2.3, 1.7, -0.3], 0.08, 0.02),
    ...[0, 1, 2, 3, 4].flatMap(i => [1, -1].map(s => limb([-0.55 + i * 0.2, 1.75 + i * 0.05, 0.05 * s], [-0.45 + i * 0.2, 1, 0.42 * s], 0.055, 0.03))),
    ...[0, 1, 2, 3, 4, 5].map(i => sphere(0.16, -1.5 + i * 0.36, 1.36 + i * 0.13, 0)), ...[0.35, -0.35].flatMap(z => [limb([-0.5, 1.6, z * 0.5], [-0.15, 0.95, z], 0.14, 0.09), limb([-0.15, 0.95, z], [-0.45, 0.12, z], 0.09, 0.08), block(0.65, 0.12, 0.3, -0.25, 0.06, z)]),
    ...[0.18, -0.18].flatMap(z => [limb([0.35, 1.9, z], [0.75, 1.65, z * 1.5], 0.06, 0.05), limb([0.75, 1.65, z * 1.5], [0.95, 1.85, z * 1.6], 0.05, 0.02)])] }),
  urn: () => ({ stone: "#b5532f", head: [0, 1.95, 0.82], parts: [
    drum(0.55, 0.75, 0.25, 0, 0.12, 0), drum(1.1, 0.4, 1.1, 0, 0.8, 0), drum(1.05, 1.1, 0.9, 0, 1.8, 0), drum(0.45, 1.05, 0.7, 0, 2.6, 0), drum(0.65, 0.45, 0.4, 0, 3.12, 0), drum(0.75, 0.75, 0.12, 0, 3.35, 0),
    ...[1, -1].flatMap(s => [limb([s * 0.55, 3, 0], [s * 1.4, 2.9, 0], 0.11), limb([s * 1.4, 2.9, 0], [s * 1.45, 2.2, 0], 0.11), limb([s * 1.45, 2.2, 0], [s * 1, 1.8, 0], 0.11)]), ...Array.from({ length: 5 }, (_, i) => limb([0, 3.4, 0], [Math.cos(i * 1.3) * 0.5, 4.3 + i % 2 * 0.3, Math.sin(i * 1.3) * 0.4], 0.05, 0.12))] }),
  discus: () => ({ stone: "#f2f0ec", head: [0.35, 2.85, 0.45], parts: [
    limb([-0.25, 1.25, 0], [0.2, 2.35, 0.1], 0.42, 0.58), limb([-0.35, 1.2, 0], [0.25, 0.75, 0.4], 0.3, 0.2), limb([0.25, 0.75, 0.4], [0, 0.1, 0.1], 0.2, 0.14), limb([-0.35, 1.2, -0.1], [-0.9, 0.75, 0], 0.28, 0.19), limb([-0.9, 0.75, 0], [-1.45, 0.2, -0.3], 0.19, 0.12),
    block(0.3, 0.16, 0.65, 0.02, 0.08, 0.25), block(0.55, 0.16, 0.28, -1.5, 0.12, -0.3), ...arm([-0.2, 2.3, 0], [-0.95, 2.75, -0.2], [-1.5, 3.4, -0.1]), drum(0.52, 0.52, 0.12, -1.65, 3.65, 0, { rx: 1.35 }), ...arm([0.65, 2.15, 0.1], [0.8, 1.5, 0.4], [0.35, 0.95, 0.65]), drum(0.42, 0.55, 0.35, -0.3, 1.15, 0)] }),
  ballerina: () => ({ stone: "#7d5a34", metal: true, head: [0, 3.3, 0.1], parts: [
    limb([0, 0.05, 0], [0, 1.5, 0], 0.09, 0.2), limb([0.05, 1.45, 0], [0.75, 1.05, 0.1], 0.2, 0.15), limb([0.75, 1.05, 0.1], [0.08, 0.75, 0.15], 0.15, 0.08), drum(0.25, 1.25, 0.28, 0, 1.65, 0), drum(1.25, 1.1, 0.06, 0, 1.5, 0), limb([0, 1.6, 0], [0, 2.5, 0], 0.27, 0.36),
    ...arm([0.35, 2.45, 0], [1.05, 3, 0.1], [0.5, 4.15, 0.1], 0.11), ...arm([-0.35, 2.45, 0], [-1.05, 3, 0.1], [-0.5, 4.15, 0.1], 0.11), sphere(0.28, 0, 4.15, -0.05)] }),
  thinker: () => ({ stone: "#4f6b5c", metal: true, head: [0.15, 2.65, 0.7], parts: [
    block(1.3, 1, 1.1, 0, 0.5, -0.25), limb([0, 1.05, -0.2], [0.05, 2.1, 0.25], 0.5, 0.52), limb([0.35, 1.1, 0], [0.45, 1.15, 0.95], 0.27, 0.22), limb([0.45, 1.15, 0.95], [0.45, 0.1, 0.8], 0.2, 0.15), limb([-0.35, 1.1, 0], [-0.45, 1.15, 0.95], 0.27, 0.22), limb([-0.45, 1.15, 0.95], [-0.45, 0.1, 0.8], 0.2, 0.15),
    block(0.32, 0.18, 0.6, 0.45, 0.09, 0.95), block(0.32, 0.18, 0.6, -0.45, 0.09, 0.95), ...arm([0.55, 2, 0.2], [0.6, 1.35, 0.95], [0.3, 1.9, 1.15]), ...arm([-0.55, 2, 0.2], [-0.85, 1.4, 0.5], [-0.35, 1.35, 1])] }),
  octopus: () => ({ stone: "#5d6f8f", head: [0, 2.15, 0.85], parts: [
    sphere(1.05, 0, 2.3, 0, { sy: 1.25 }), drum(0.8, 0.95, 0.7, 0, 1.2, 0), ...Array.from({ length: 8 }, (_, i) => {
      const [c, s] = [Math.cos(i * 0.785 + 0.39), Math.sin(i * 0.785 + 0.39)];
      const up = i % 3 === 0 ? 1.3 : 0.25;
      return [limb([c * 0.6, 1.1, s * 0.5], [c * 1.15, 0.35, s * 0.8], 0.26, 0.2), limb([c * 1.15, 0.35, s * 0.8], [c * 1.65, up, s], 0.2, 0.11), limb([c * 1.65, up, s], [c * 1.45, up + 0.5, s * 1.1], 0.11, 0.04)];
    }).flat()] }),
  gnome: () => ({ stone: "#a79c8c", head: [0, 2, 0.5], parts: [
    drum(0.55, 0.9, 1.4, 0, 0.95, 0), block(0.55, 0.3, 0.9, 0.4, 0.15, 0.25), block(0.55, 0.3, 0.9, -0.4, 0.15, 0.25), drum(0.78, 0.86, 0.16, 0, 0.95, 0), block(0.34, 0.26, 0.2, 0, 0.95, 0.8), drum(0.02, 0.85, 1.9, 0, 3.4, -0.05), drum(0.92, 0.92, 0.16, 0, 2.5, 0),
    ...arm([0.55, 1.5, 0.1], [0.95, 1.15, 0.4], [1.05, 1.5, 0.7]), ...arm([-0.55, 1.5, 0.1], [-0.95, 1.15, 0.3], [-0.6, 0.9, 0.75]), limb([1.05, 0.1, 0.75], [1.05, 3.1, 0.75], 0.06), sphere(0.22, 1.05, 3.15, 0.75, { sx: 0.3 })] })
};
const ORDER = Object.keys(KINDS);

const GOLD = new THREE.MeshStandardMaterial({ color: "#f0b93a", roughness: 0.22, metalness: 0.75, emissive: "#6b4708", emissiveIntensity: 0.55, flatShading: true });
const BRASS = new THREE.MeshStandardMaterial({ color: "#c8973f", roughness: 0.3, metalness: 0.6, emissive: "#3d2a08" });
const CLOTH = new THREE.MeshStandardMaterial({ color: "#cfc9bd", roughness: 1, side: THREE.DoubleSide, flatShading: true });
const PLINTH = new THREE.MeshStandardMaterial({ color: "#3a3d4a", roughness: 0.55, flatShading: true });
export const PLINTH_HEIGHT = 1.25;

/** The selfie itself is left alone: it's set into the stone in a brass ring. */
function facePlate(player) {
  const canvas = document.createElement("canvas");
  canvas.width = canvas.height = 384;
  const texture = new THREE.CanvasTexture(canvas);
  texture.colorSpace = THREE.SRGBColorSpace;
  texture.anisotropy = 4;
  const plate = new THREE.Group();
  const disc = new THREE.Mesh(new THREE.CircleGeometry(0.7, 40), new THREE.MeshBasicMaterial({ map: texture, color: "#e4e0d8", toneMapped: false }));
  disc.position.z = 0.36;
  const ring = new THREE.Mesh(new THREE.TorusGeometry(0.72, 0.075, 8, 40), BRASS);
  ring.position.z = 0.35;
  plate.add(disc, ring);
  let shown;
  plate.userData.show = latest => {
    if (latest.photo === shown) {
      return;
    }
    shown = latest.photo;
    const picture = new Image();
    picture.onload = () => {
      const size = Math.min(picture.width, picture.height) || 384;
      canvas.getContext("2d").drawImage(picture, (picture.width - size) / 2, (picture.height - size) / 2, size, size, 0, 0, 384, 384);
      texture.needsUpdate = true;
    };
    if (latest.photo) {
      picture.src = latest.photo;
    } else {
      const svg = illustration(latest);
      svg.setAttribute("xmlns", "http://www.w3.org/2000/svg");
      svg.setAttribute("width", 384);
      svg.setAttribute("height", 384);
      picture.src = `data:image/svg+xml,${encodeURIComponent(svg.outerHTML)}`;
    }
  };
  plate.userData.show(player);
  return plate;
}

function dustSheet() {
  const points = [[0.05, 4.7], [0.7, 4.5], [1, 3.6], [1.15, 2.4], [1.45, 1.1], [1.75, 0.05]].map(p => new THREE.Vector2(...p));
  const geometry = new THREE.LatheGeometry(points, 26);
  const { position } = geometry.attributes;
  for (let i = 0; i < position.count; i++) {
    const [x, y, z] = [position.getX(i), position.getY(i), position.getZ(i)];
    const fold = 1 + Math.sin(Math.atan2(z, x) * 9) * 0.09 * (1 - y / 4.7);
    position.setXYZ(i, x * fold, y, z * fold);
  }
  geometry.computeVertexNormals();
  const sheet = new THREE.Mesh(geometry, CLOTH.clone());
  sheet.material.transparent = true;
  sheet.castShadow = true;
  return sheet;
}

/** A statue of one player, on its plinth. Number decides what they've been carved as. */
export function buildStatue(player, number) {
  const { stone, metal, head, turn = 0, parts } = KINDS[ORDER[number % ORDER.length]]();
  const root = new THREE.Group();
  const carving = bake(...parts, sphere(0.82, head[0], head[1], head[2] - 0.2, { sy: 1.05, sz: 0.62 }));
  const material = new THREE.MeshStandardMaterial({ color: stone, roughness: metal ? 0.38 : 0.7, metalness: metal ? 0.35 : 0, flatShading: true });
  carving.traverse(m => { if (m.isMesh) { m.material = material; } });
  const plate = facePlate(player);
  plate.position.set(...head);
  const figure = new THREE.Group();
  figure.add(carving, plate);
  figure.position.y = PLINTH_HEIGHT;
  figure.rotation.y = turn;
  const plinth = new THREE.Group();
  for (const [w, h, y] of [[3.3, 0.22, 0.11], [2.9, 0.83, 0.62], [3.2, 0.22, 1.14]]) {
    const slab = new THREE.Mesh(new THREE.BoxGeometry(w, h, w * 0.8), PLINTH);
    slab.position.y = y;
    slab.castShadow = slab.receiveShadow = true;
    plinth.add(slab);
  }
  const name = namePlate(player.name);
  name.position.set(0, 0.62, 1.17);
  const sheet = dustSheet();
  sheet.position.y = PLINTH_HEIGHT;
  root.add(plinth, name, figure, sheet);
  let lift = 0;
  return {
    root, figure, player,
    isCovered: true,
    showFace: plate.userData.show,
    turnGold() { carving.traverse(m => { if (m.isMesh) { m.material = GOLD; } }); },
    animate(delta) {
      lift = this.isCovered ? 0 : Math.min(1, lift + delta / 0.9);
      sheet.visible = lift < 1;
      sheet.position.y = PLINTH_HEIGHT + lift * lift * 5;
      sheet.scale.set(1 - lift * 0.55, 1 + lift * 0.3, 1 - lift * 0.55);
      sheet.rotation.y = lift * 1.4;
      sheet.material.opacity = Math.min(1, (1 - lift) * 2);
      figure.visible = lift > 0;
    },
    dispose() {
      root.traverse(m => {
        if (m.userData.ownShape || m === sheet) {
          m.geometry.dispose();
        }
        if (m.material?.map) {
          m.material.map.dispose();
          m.material.dispose();
        }
      });
      sheet.material.dispose();
      material.dispose();
    }
  };
}

function namePlate(text) {
  const canvas = document.createElement("canvas");
  canvas.width = 512;
  canvas.height = 112;
  const pen = canvas.getContext("2d");
  pen.fillStyle = "#c8973f";
  pen.fillRect(0, 0, 512, 112);
  pen.strokeStyle = "#5a3d10";
  pen.lineWidth = 5;
  pen.strokeRect(9, 9, 494, 94);
  pen.fillStyle = "#2b1b05";
  pen.font = "700 66px Alegreya, serif";
  pen.textAlign = "center";
  pen.textBaseline = "middle";
  pen.fillText(text, 256, 60, 460);
  const map = new THREE.CanvasTexture(canvas);
  map.colorSpace = THREE.SRGBColorSpace;
  map.anisotropy = 4;
  return new THREE.Mesh(new THREE.PlaneGeometry(2.3, 0.5), new THREE.MeshStandardMaterial({ map, roughness: 0.5 }));
}

/** Tourists from the year 2526. */
export function buildVisitor(number) {
  const skin = ["#7fb8a0", "#b38fc4", "#c9a06a"][number % 3];
  const eyes = [1, 3, 2][number % 3];
  const tall = [1, 0.72, 1.25][number % 3];
  // They're seen from behind and side-on, so the eyes are on stalks.
  const visitor = bake(tube(0.25, 0.42, tall, skin, 0, tall / 2, 0), ball(0.36, skin, 0, tall + 0.1, 0),
    ...Array.from({ length: eyes }, (_, i) => (i - (eyes - 1) / 2) * 0.34).flatMap(x => [tube(0.04, 0.04, 0.4, skin, x, tall + 0.55, 0), ball(0.14, "#f4f1e6", x, tall + 0.8, 0), ball(0.07, "#111111", x, tall + 0.82, -0.1)]),
    box(0.3, 0.2, 0.18, "#2a2d36", 0, tall * 0.62, -0.42), box(0.46, 0.55, 0.2, "#7a4b32", 0, tall * 0.55, 0.42));
  return visitor;
}
