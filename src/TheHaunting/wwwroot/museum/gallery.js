import * as THREE from "three";
import { buildStatue, buildVisitor, PLINTH_HEIGHT } from "./statues.js";

const BAY = 8;
const WALL = -4.2;
const LEAVES = 160;
export const MYSTERY = "mystery";

function painted(width, height, draw) {
  const canvas = document.createElement("canvas");
  canvas.width = width;
  canvas.height = height;
  draw(canvas.getContext("2d"));
  const map = new THREE.CanvasTexture(canvas);
  map.colorSpace = THREE.SRGBColorSpace;
  map.anisotropy = 8;
  return map;
}

const glow = colour => painted(256, 256, pen => {
  const light = pen.createRadialGradient(128, 128, 0, 128, 128, 128);
  light.addColorStop(0, colour);
  light.addColorStop(1, "#00000000");
  pen.fillStyle = light;
  pen.fillRect(0, 0, 256, 256);
});

const tiles = () => {
  const map = painted(512, 512, pen => {
    [[0, 0], [256, 256]].forEach(([x, y]) => { pen.fillStyle = "#30323d"; pen.fillRect(x, y, 256, 256); });
    [[256, 0], [0, 256]].forEach(([x, y]) => { pen.fillStyle = "#14151c"; pen.fillRect(x, y, 256, 256); });
    pen.strokeStyle = "#ffffff12";
    pen.lineWidth = 2;
    for (let i = 0; i < 34; i++) {
      pen.beginPath();
      const [x, y] = [i * 97 % 512, i * 61 % 512];
      pen.moveTo(x, y);
      pen.bezierCurveTo(x + 40, y + 10, x + 20, y + 60, x + 80, y + 90);
      pen.stroke();
    }
  });
  map.wrapS = map.wrapT = THREE.RepeatWrapping;
  return map;
};

/** The museum at night: a long dark hall, one bay for each player, and a polished floor that shows it all again upside down. */
export function createGallery() {
  const renderer = new THREE.WebGLRenderer({ antialias: true, powerPreference: "high-performance" });
  renderer.shadowMap.enabled = true;
  renderer.toneMapping = THREE.ACESFilmicToneMapping;
  renderer.toneMappingExposure = 1.15;
  renderer.domElement.className = "gallery";
  const camera = new THREE.PerspectiveCamera(40, 16 / 9, 0.3, 160);
  const scene = new THREE.Scene();
  scene.background = new THREE.Color("#07080d");
  scene.fog = new THREE.Fog("#07080d", 16, 52);
  scene.add(new THREE.HemisphereLight("#9fb2e6", "#3a2a20", 1.5));
  const spot = new THREE.SpotLight("#ffe3b0", 420, 40, 0.42, 0.6, 1.8);
  spot.castShadow = true;
  spot.shadow.mapSize.set(1024, 1024);
  spot.shadow.bias = -0.0008;
  spot.shadow.normalBias = 0.04;
  scene.add(spot, spot.target);

  const hall = new THREE.Group();
  const statues = [];
  const visitors = [0, 1, 2].map(buildVisitor);
  scene.add(hall, ...visitors);
  const leaves = createLeaves(scene);
  const look = new THREE.Vector3(0, 3, 0);
  const [wantedPlace, wantedLook] = [new THREE.Vector3(), new THREE.Vector3()];
  let sharpness = 1;
  let size = "";
  let isFirst = true;
  let cast = "";
  let mystery = null;

  function buildHall(count) {
    hall.traverse(m => m.isMesh && m.geometry.dispose());
    hall.clear();
    const [left, right] = [-BAY * 2.5, (count + 1.5) * BAY];
    const [width, middle] = [right - left, (left + right) / 2];
    const add = (geometry, material, x, y, z) => {
      const mesh = new THREE.Mesh(geometry, material);
      mesh.position.set(x, y, z);
      mesh.receiveShadow = true;
      hall.add(mesh);
      return mesh;
    };
    const floor = add(new THREE.PlaneGeometry(width, 40), materials.floor, middle, 0, 8);
    floor.rotation.x = -Math.PI / 2;
    materials.floor.map.repeat.set(width / 5, 8);
    floor.renderOrder = 1;
    add(new THREE.PlaneGeometry(width, 14), materials.wall, middle, 7, WALL);
    add(new THREE.BoxGeometry(width, 0.7, 0.18), materials.skirting, middle, 0.35, WALL + 0.1);
    for (const y of [1.6, 7.9]) {
      add(new THREE.BoxGeometry(width, 0.09, 0.14), materials.brass, middle, y, WALL + 0.08);
    }
    const bays = Math.round(width / BAY);
    const columns = new THREE.InstancedMesh(new THREE.CylinderGeometry(0.42, 0.5, 9, 14), materials.column, bays);
    const feet = new THREE.InstancedMesh(new THREE.BoxGeometry(1.35, 0.5, 1.35), materials.column, bays * 2);
    const place = new THREE.Matrix4();
    for (let i = 0; i < bays; i++) {
      const x = left + (i + 1) * BAY;
      columns.setMatrixAt(i, place.makeTranslation(x, 4.5, WALL + 0.9));
      feet.setMatrixAt(i * 2, place.makeTranslation(x, 0.25, WALL + 0.9));
      feet.setMatrixAt(i * 2 + 1, place.makeTranslation(x, 9.1, WALL + 0.9));
    }
    columns.receiveShadow = true;
    hall.add(columns, feet);
    for (let i = -1; i <= count; i++) {
      const pool = add(new THREE.PlaneGeometry(8.5, 9.5), materials.pool, i * BAY, 4.4, WALL + 0.03);
      pool.receiveShadow = false;
      if (i < 0 || i === count) {
        add(new THREE.PlaneGeometry(3, 3.8), materials.brass, i * BAY, 4.7, WALL + 0.06);
        add(new THREE.PlaneGeometry(2.6, 3.4), materials.painting, i * BAY, 4.7, WALL + 0.08);
      }
    }
  }

  const materials = {
    floor: new THREE.MeshStandardMaterial({ map: tiles(), roughness: 0.4, transparent: true, opacity: 0.86 }),
    wall: new THREE.MeshStandardMaterial({ color: "#26324f", roughness: 0.95 }),
    skirting: new THREE.MeshStandardMaterial({ color: "#11131b", roughness: 0.5 }),
    brass: new THREE.MeshStandardMaterial({ color: "#b98a3c", roughness: 0.35, metalness: 0.5, emissive: "#3a2607" }),
    column: new THREE.MeshStandardMaterial({ color: "#6c7085", roughness: 0.8, flatShading: true }),
    pool: new THREE.MeshBasicMaterial({ map: glow("#ffcf8a66"), transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, fog: false }),
    painting: new THREE.MeshStandardMaterial({ roughness: 0.8, map: painted(260, 340, pen => {
      pen.fillStyle = "#3d4a35"; pen.fillRect(0, 0, 260, 340);
      pen.fillStyle = "#8a7a4a"; pen.fillRect(0, 215, 260, 125);
      // A portrait of a goose, for anyone who has played the Derby.
      pen.fillStyle = "#e9e3d2"; pen.beginPath(); pen.ellipse(130, 280, 78, 62, 0, 0, 7); pen.fill();
      pen.fillRect(112, 110, 34, 150); pen.beginPath(); pen.ellipse(136, 108, 36, 29, 0, 0, 7); pen.fill();
      pen.fillStyle = "#c8742a"; pen.beginPath(); pen.moveTo(166, 98); pen.lineTo(212, 112); pen.lineTo(166, 122); pen.fill();
      pen.fillStyle = "#15120c"; pen.beginPath(); pen.arc(146, 101, 5, 0, 7); pen.fill(); pen.fillRect(100, 72, 66, 9); pen.fillRect(112, 36, 42, 40);
    }) })
  };

  const speeds = { place: new THREE.Vector3(), look: new THREE.Vector3() };
  /** Eases in as well as out, so a long walk down the hall doesn't start with a jolt. */
  function drift(from, to, speed, delta) {
    if (isFirst) {
      from.copy(to);
      speed.set(0, 0, 0);
      return;
    }
    const pull = 3.4;
    speed.addScaledVector(from.clone().sub(to), -pull * pull * delta).multiplyScalar(1 / (1 + 2 * pull * delta));
    from.addScaledVector(speed, delta);
  }

  function resize() {
    const { clientWidth: width, clientHeight: height } = renderer.domElement;
    const wanted = `${width}x${height}x${sharpness}`;
    if (width && height && wanted !== size) {
      size = wanted;
      renderer.setPixelRatio(Math.min(devicePixelRatio, 1600 / width) * sharpness);
      renderer.setSize(width, height, false);
      camera.aspect = width / height;
      camera.updateProjectionMatrix();
    }
  }

  function clear() {
    for (const { statue, mirror } of statues) {
      scene.remove(statue.root, mirror);
      statue.dispose();
    }
    statues.length = 0;
    cast = "";
    isFirst = true;
  }

  return {
    canvas: renderer.domElement,
    clear,
    /** One statue each. Players who arrive or leave part-way through get theirs added or taken away. */
    setCast(players) {
      const latest = players.map(p => `${p.id}${p.name}`).join();
      if (latest !== cast) {
        const uncovered = statues.filter(s => !s.statue.isCovered).map(s => s.statue.player.id);
        clear();
        cast = latest;
        // The last plinth is for exhibits that have lost their name.
        const everyone = [...players, { id: MYSTERY, name: "Who is it?" }];
        buildHall(everyone.length);
        everyone.forEach((player, i) => {
          const statue = buildStatue(player, i);
          statue.root.position.set(i * BAY, 0, 0);
          statue.isCovered = !uncovered.includes(player.id);
          // The upside-down copy under the floor is the reflection.
          const mirror = new THREE.Group();
          const copy = statue.root.clone();
          copy.traverse(m => { m.castShadow = m.receiveShadow = false; });
          mirror.add(copy);
          mirror.scale.y = -1;
          scene.add(statue.root, mirror);
          statues.push({ statue, mirror, copy });
        });
        mystery = statues.at(-1).statue;
        renderer.compile(scene, camera);
      }
      players.forEach((player, i) => statues[i].statue.showFace(player));
    },
    uncover(playerId) {
      for (const { statue } of statues) {
        if (statue !== mystery && (!playerId || statue.player.id === playerId)) {
          statue.isCovered = false;
        }
      }
    },
    /** Pass nobody to put the sheet back on. */
    unmask(player) {
      if (player) {
        mystery.showFace(player);
      }
      mystery.isCovered = !player;
    },
    /** @param now shot: hall, exhibit or star, playerId, clock, delta and isExcited */
    draw({ shot, playerId, clock, delta, isExcited }) {
      resize();
      const index = Math.max(0, statues.findIndex(s => s.statue.player.id === playerId));
      const x = index * BAY;
      if (shot === "hall") {
        const end = (statues.length - 1) * BAY;
        const along = end / 2 + Math.sin(clock * 0.07) * end * 0.45;
        wantedPlace.set(along - 3, 3.4, 13);
        wantedLook.set(along + 1, 3, 0);
      } else {
        const sway = Math.sin(clock * 0.3) * 0.35;
        const near = shot === "star" ? 9.2 : 10;
        wantedPlace.set(x + 3.3 + sway, shot === "star" ? 2.1 : 3.3, near);
        wantedLook.set(x + 3.25, shot === "star" ? 3.45 : 2.95, 0);
      }
      const follow = isFirst ? 1 : 1 - Math.exp(-delta * 2.2);
      drift(camera.position, wantedPlace, speeds.place, delta);
      drift(look, wantedLook, speeds.look, delta);
      camera.lookAt(look);
      const lit = shot === "hall" ? look.x : x;
      spot.target.position.lerp(new THREE.Vector3(lit, 2.6, 0), follow);
      spot.position.set(spot.target.position.x + 3, 11.5, 9);
      visitors.forEach((visitor, i) => {
        const goal = (shot === "hall" ? look.x : x) + [-2.4, 2.35, 3][i];
        const gap = goal - visitor.position.x;
        const step = isFirst ? gap : Math.sign(gap) * Math.min(Math.abs(gap), delta * (4.5 + i));
        visitor.position.x += step;
        const isWalking = Math.abs(gap) > 0.05;
        // Round the front of the plinths, not through them.
        const depth = isWalking ? 2.3 + i * 0.2 : [0.9, 1, 0][i];
        visitor.position.z += (depth - visitor.position.z) * (isFirst ? 1 : Math.min(1, delta * 7));
        visitor.position.y = isWalking ? Math.abs(Math.sin(clock * 9 + i)) * 0.14 : isExcited ? Math.abs(Math.sin(clock * 7 + i * 0.8)) * 0.5 : 0;
        visitor.rotation.y = isWalking ? -Math.sign(gap) * 1.1 : [-1.05, 1.1, 1.2][i] + Math.sin(clock * 0.8 + i * 2) * 0.12;
        visitor.rotation.z = isWalking ? 0 : Math.sin(clock * 0.6 + i) * 0.07;
      });
      statues.forEach(({ statue, mirror, copy }) => {
        const isNear = Math.abs(statue.root.position.x - camera.position.x) < 26;
        statue.root.visible = mirror.visible = isNear;
        statue.animate(delta);
        // Only the figure and its sheet ever move.
        [2, 3].forEach(n => {
          const [from, to] = [statue.root.children[n], copy.children[n]];
          to.visible = from.visible;
          to.position.copy(from.position);
          to.scale.copy(from.scale);
        });
      });
      leaves.draw(shot === "star" ? x : null, clock);
      isFirst = false;
      renderer.render(scene, camera);
    },
    crown(playerId) {
      for (const { statue, copy } of statues) {
        if (statue.player.id === playerId) {
          statue.turnGold();
          copy.children[2].children[0].traverse(m => { if (m.isMesh) { m.material = statue.figure.children[0].children[0].material; } });
        }
      }
    },
    jumpTo() { isFirst = true; },
    ease() {
      if (sharpness > 0.5) {
        sharpness -= 0.2;
      } else {
        renderer.shadowMap.enabled = false;
      }
    }
  };
}

/** Gold leaf, drifting down on the winner. */
function createLeaves(scene) {
  const mesh = new THREE.InstancedMesh(new THREE.PlaneGeometry(0.13, 0.13), new THREE.MeshStandardMaterial({ color: "#ffd466", emissive: "#a8720f", side: THREE.DoubleSide, roughness: 0.3 }), LEAVES);
  mesh.frustumCulled = false;
  scene.add(mesh);
  const leaf = new THREE.Object3D();
  return {
    draw(x, clock) {
      mesh.visible = x !== null;
      if (x === null) {
        return;
      }
      for (let i = 0; i < LEAVES; i++) {
        const seed = i * 7.31;
        leaf.position.set(x + 2.5 + Math.sin(seed) * 7 + Math.sin(clock + seed) * 0.4, PLINTH_HEIGHT + 8 - (clock * (0.7 + i % 5 * 0.12) + seed) % 9.2, Math.cos(seed * 1.7) * 3 + 1);
        leaf.rotation.set(clock * 2 + seed, clock * 1.3 + seed, seed);
        leaf.updateMatrix();
        mesh.setMatrixAt(i, leaf.matrix);
      }
      mesh.instanceMatrix.needsUpdate = true;
    }
  };
}
