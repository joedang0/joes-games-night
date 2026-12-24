import * as THREE from "three";
import { buildCourse, podium, PODIUM } from "./course.js";
import { createGags } from "./gags.js";
import { GAP, smooth } from "./path.js";
import { buildRunner, RIDER_SIZE } from "./models.js";
import { SILKS } from "./riders.js";

const PARTICLES = 420;
/** The order the cameras cut in while nothing special is happening. */
const SHOTS = ["front", "side", "chase", "front", "aerial", "side"];
const SHOT_SECONDS = 6;
/** Things worth cutting to, and how long to stay with them. */
const CLOSE_UPS = { ufo: 3.4, rocket: 2.4, banana: 2.2, gag: 3, geese: 2.6 };

/** The 3D racecourse. It stays alive between races, so the TV never has to reload anything. */
export function createScene() {
  const renderer = new THREE.WebGLRenderer({ antialias: true, powerPreference: "high-performance" });
  renderer.shadowMap.enabled = true;
  renderer.toneMapping = THREE.NeutralToneMapping;
  renderer.domElement.className = "race-canvas";
  const camera = new THREE.PerspectiveCamera(42, 16 / 9, 0.5, 2200);
  let world = null;
  let sharpness = 1;
  let size = "";

  function resize() {
    const { clientWidth: width, clientHeight: height } = renderer.domElement;
    const wanted = `${width}x${height}x${sharpness}`;
    if (width && height && wanted !== size) {
      size = wanted;
      // A 4K telly doesn't need four times the work for a race seen from the sofa.
      renderer.setPixelRatio(Math.min(devicePixelRatio, 1600 / width) * sharpness);
      renderer.setSize(width, height, false);
      camera.aspect = width / height;
      camera.updateProjectionMatrix();
    }
  }

  function clear() {
    if (world) {
      dispose(world.scene);
    }
    world?.course.root.children.forEach(child => child.isMesh && child.geometry.dispose());
    world = null;
  }

  return {
    canvas: renderer.domElement,
    load(view) {
      clear();
      world = buildWorld(view, camera);
      resize();
      // Compiling now means the first strides don't stutter.
      renderer.compile(world.scene, camera);
    },
    draw(state) {
      resize();
      world.draw(state);
      renderer.render(world.scene, camera);
    },
    refresh: runners => world?.refresh(runners),
    clear,
    /** Slower machines get a slightly softer picture rather than a jerky one. */
    ease() {
      if (sharpness > 0.5) {
        sharpness -= 0.2;
      } else {
        renderer.shadowMap.enabled = false;
      }
    }
  };
}

/** Frees everything made for one race. Shared shapes and paints are used again in the next one. */
function dispose(root) {
  root.traverse(thing => {
    if (thing.isInstancedMesh) {
      thing.dispose();
    }
    if (thing.userData.ownShape) {
      thing.geometry.dispose();
    }
    for (const material of [thing.material].flat().filter(m => m?.map)) {
      material.map.dispose();
      material.dispose();
    }
  });
}

function sky(look) {
  const geometry = new THREE.SphereGeometry(1500, 24, 16);
  const [top, low] = [new THREE.Color(look.top), new THREE.Color(look.low)];
  const colour = new THREE.Color();
  const colours = [];
  for (let i = 0; i < geometry.attributes.position.count; i++) {
    colour.lerpColors(low, top, Math.min(1, Math.max(0, geometry.attributes.position.getY(i) / 700)));
    colours.push(colour.r, colour.g, colour.b);
  }
  geometry.setAttribute("color", new THREE.Float32BufferAttribute(colours, 3));
  return new THREE.Mesh(geometry, new THREE.MeshBasicMaterial({ vertexColors: true, side: THREE.BackSide, fog: false, depthWrite: false, toneMapped: false }));
}

function buildWorld(view, camera) {
  const scene = new THREE.Scene();
  const course = buildCourse(view);
  const { path, theme } = course;
  const look = theme.sky;
  scene.fog = new THREE.Fog(look.low, look.near, look.far);
  const dome = sky(look);
  const sun = new THREE.DirectionalLight(look.sun, look.light);
  sun.castShadow = true;
  sun.shadow.mapSize.set(1536, 1536);
  Object.assign(sun.shadow.camera, { left: -60, right: 60, top: 60, bottom: -60, near: 10, far: 260 });
  sun.shadow.bias = -0.0006;
  sun.shadow.normalBias = 0.05;
  scene.add(dome, new THREE.HemisphereLight("#eaf6ff", theme.land[0], look.fill), sun, sun.target, course.root);

  const count = view.runners.length;
  const lanes = view.runners.map((_, i) => count === 1 ? 0 : i / (count - 1) * 2 - 1);
  const runners = [];
  const gags = [];
  function dress(runner, i) {
    if (runners[i]) {
      scene.remove(runners[i].root);
      dispose(runners[i].root);
    }
    runners[i] = buildRunner(runner, SILKS[i % SILKS.length], view.track.id);
    gags[i] = createGags(runners[i].root, view.track.id, runners[i].top);
    scene.add(runners[i].root);
  }
  view.runners.forEach(dress);
  const particles = createParticles(scene);
  const snow = theme.snows ? createSnow(scene) : null;
  const stunts = view.course.filter(s => ["loop", "helix", "jump", "corkscrew"].includes(s.kind)).map(section => {
    const inside = path.points.filter(p => p.piece === section);
    const middle = inside.reduce((sum, p) => sum.add(p.at), new THREE.Vector3()).divideScalar(inside.length);
    const [low, high] = [Math.min(...inside.map(p => p.at.y)), Math.max(...inside.map(p => p.at.y))];
    middle.y = (low + high) / 2;
    return { section, middle, low, high, reach: Math.max(...inside.map(p => Math.hypot(p.at.x - middle.x, p.at.z - middle.z))) };
  });

  const last = new Array(count).fill(null);
  const speeds = new Array(count).fill(0);
  const shot = { name: "", began: 0, focus: 0, spread: 20, victim: 0 };
  const eye = new THREE.Vector3();
  const target = new THREE.Vector3();
  const spare = new THREE.Vector3();
  let celebrated = false;
  // Past the line, in front of the last grandstand.
  const ceremony = view.courseLength + 52;
  let steps = null;

  /** Alternately left and right of the steps. */
  /** Two rows, with the front one standing in the gaps. */
  const aside = n => (n % 2 ? 1 : -1) * [14, 18.6, 16.3, 11.7][Math.floor(n / 2) % 4];

  /** Winners on the steps, everyone else sulking on the grass. */
  function holdCeremony(order) {
    if (!steps) {
      steps = podium();
      path.beside(ceremony, -6, steps.position);
      steps.rotation.y = path.yawAt(ceremony);
      scene.add(steps);
      particles.celebrate(path.beside(ceremony, 0));
    }
    view.runners.forEach((runner, i) => {
      const place = order.indexOf(runner.id);
      const step = PODIUM[place];
      const { position, rotation } = runners[i].root;
      path.beside(ceremony + (step ? step.along : aside(place - 3)), step ? -6 : place < 7 ? -7 : -1, position).y += step?.height ?? 0;
      rotation.set(0, path.yawAt(ceremony) - (step ? 1.15 : 1.4), 0);
    });
  }

  function chooseShot({ mode, time, incidents, positions, winningTime, replay }) {
    if (mode === "replay") {
      shot.victim = replay.runnerIndex;
      return "replay";
    }
    if (mode !== "racing") {
      return mode;
    }
    const front = Math.max(...positions);
    if (front > view.courseLength - 60 || winningTime && time > winningTime) {
      return "finish";
    }
    const star = incidents.filter(i => CLOSE_UPS[i.kind] && time > i.from - 0.3 && time < i.from + CLOSE_UPS[i.kind])
      // There's no good place for a close-up inside a loop.
      .filter(i => !["loop", "helix", "corkscrew"].includes(path.pointAt(positions[i.runnerIndex]).piece.kind)).at(-1);
    if (star) {
      shot.victim = star.runnerIndex;
      return `victim:${star.runnerIndex}`;
    }
    const stunt = stunts.findIndex(({ section }) => front > section.start + 4 && front < section.end + 30);
    if (stunt >= 0) {
      return `stunt:${stunt}`;
    }
    if (path.pointAt(front - 15).piece.kind === "zigzag") {
      return "aerial";
    }
    return SHOTS[Math.floor(time / SHOT_SECONDS) % SHOTS.length];
  }

  function moveCamera(state) {
    const { positions, delta, clock } = state;
    const name = chooseShot(state);
    const isCut = name !== shot.name;
    if (isCut) {
      Object.assign(shot, { name, began: clock });
    }
    const since = clock - shot.began;
    const order = [...positions].sort((a, b) => b - a);
    const front = order[0];
    // Follows the riders in contention, and lets anyone hopeless drop out of the picture.
    const contenders = order.filter((p, i) => front - p < (i < 3 ? 58 : 32));
    const spreadNow = Math.max(12, front - contenders.at(-1));
    const focusNow = front - spreadNow * 0.42;
    const pace = Math.max(...speeds);
    shot.focus = isCut || Math.abs(focusNow - shot.focus) > 60 ? focusNow : shot.focus + pace * delta + (focusNow - shot.focus - pace * delta) * (1 - Math.exp(-delta * 1.6));
    shot.spread += (spreadNow - shot.spread) * (isCut ? 1 : 1 - Math.exp(-delta * 1.2));
    const { focus: s, spread } = shot;
    const reach = 13 + spread * 0.52;
    const [kind, which] = name.split(":");
    let fov = 42;
    let steady = false;
    switch (kind) {
      case "flyover": {
        const along = 30 + (clock * 34) % (view.courseLength - 60);
        path.beside(along - 70, 58, eye).y += 38;
        path.beside(along + 25, 0, target).y += 4;
        steady = true;
        break;
      }
      case "start": {
        // A slow pass along the line, nose to nose with every rider.
        const across = -9 + Math.min(1, since / 5) * 18;
        path.beside(17.5, across * 0.6 + 4, eye).y += 4.6;
        path.beside(-3, across * 0.75, target).y += 3.4;
        break;
      }
      case "stunt": {
        const { section, middle, low, high, reach: size } = stunts[which];
        const s0 = (section.start + section.end) / 2;
        const [along, across] = [path.pointAt(section.start + 2).forward, path.pointAt(section.start + 2).beside];
        path.at(s, 0, spare);
        if (section.kind === "loop") {
          eye.copy(middle).addScaledVector(across, 58).addScaledVector(along, 26).setY(low + 12);
          target.copy(middle).lerp(spare, 0.4);
          fov = 46;
        } else if (section.kind === "helix") {
          eye.copy(middle).addScaledVector(across, size + 40).setY(high + 24);
          target.copy(middle).lerp(spare, 0.55);
          fov = 50;
        } else if (section.kind === "corkscrew") {
          // Rides ahead of them, always on the side of the road they're stuck to, looking back.
          path.at(s + 27, 3, eye, 13);
          path.at(s - 4, 0, target, 2);
          fov = 58;
        } else {
          // Low down by the landing, looking up at the bottoms going over.
          path.beside(s0 + 34, 27, eye).setY(low + 3.5);
          target.copy(spare).y += 1.5;
          fov = 46;
        }
        break;
      }
      case "replay":
      case "victim": {
        const { position } = runners[shot.victim].root;
        const at = path.pointAt(positions[shot.victim]);
        const isUfo = state.incidents.some(i => i.kind === "ufo" && i.runnerIndex === shot.victim && state.time >= i.from - 0.5 && state.time <= i.to);
        const isGag = state.incidents.some(i => i.kind === "gag" && i.runnerIndex === shot.victim && state.time >= i.from - 0.5 && state.time <= i.to);
        const far = isUfo ? 27 : isGag ? 21 : kind === "replay" ? 11 + since * 0.5 : 15;
        spare.copy(at.forward).setY(0).normalize();
        eye.copy(position).addScaledVector(spare, far * 0.85).addScaledVector(at.beside, far * 0.75);
        eye.y += (isUfo ? 9 : 5.5) + at.bowl * 1.6;
        target.copy(position);
        target.y += isUfo ? 7 : isGag ? 5 : 3;
        break;
      }
      case "front":
        path.beside(s + reach * 1.05, reach * 0.62, eye).y += 4 + reach * 0.2;
        path.beside(s, 0, target).y += 2;
        break;
      case "side":
        path.beside(s + 4, path.widthAt(s) + reach * 0.78, eye).y += 5 + reach * 0.16;
        path.beside(s, -1, target).y += 2.2;
        break;
      case "chase":
        path.beside(s - reach * 1.05, reach * 0.5, eye).y += 6 + reach * 0.35;
        path.beside(s + 6, 0, target).y += 1.5;
        break;
      case "aerial":
        path.beside(s - reach * 0.5, reach * 0.75, eye).y += 11 + reach * 0.85;
        path.beside(s + 2, 0, target);
        break;
      case "result":
        path.beside(ceremony, -6, target).y += 6.6;
        path.beside(ceremony + Math.sin(clock * 0.35) * 6, 30 - Math.min(1, since / 4) * 4, eye).y += 6;
        break;
      default:
        path.beside(view.courseLength + 25, 27, eye).y += 7;
        path.beside(Math.min(view.courseLength - 2, Math.max(view.courseLength - 26, front - 4)), -1, target).y += 2.2;
        fov = state.isSlow ? 33 : 40;
    }
    // Never under a hill, or the sea.
    eye.y = Math.max(eye.y, path.groundAt(eye.x, eye.z) + 3, (path.liquid ?? -Infinity) + 3);
    const settle = isCut || !steady && kind !== "stunt" ? 1 : 1 - Math.exp(-delta * 4);
    camera.position.lerp(eye, settle);
    aim.lerp(target, settle);
    if (state.mode === "racing" && !state.isSlow && kind !== "finish") {
      // Just enough shake to feel like somebody is hanging out of a car with a camera.
      camera.position.y += Math.sin(clock * 7.3) * 0.05;
    }
    camera.lookAt(aim);
    if (isCut || Math.abs(camera.fov - fov) > 0.05) {
      camera.fov += (fov - camera.fov) * (isCut ? 1 : 1 - Math.exp(-delta * 3));
      camera.updateProjectionMatrix();
    }
    dome.position.copy(camera.position);
    if (kind === "victim" || kind === "replay") {
      sun.target.position.copy(runners[shot.victim].root.position);
    } else if (kind === "flyover") {
      sun.target.position.copy(target);
    } else {
      path.at(kind === "result" ? ceremony : s, 0, sun.target.position);
    }
    sun.position.copy(sun.target.position).add({ x: 38, y: 95, z: 46 });
  }
  const aim = new THREE.Vector3();
  const flip = new THREE.Quaternion();
  const sideways = new THREE.Vector3(0, 0, 1);

  return {
    scene, course,
    /** Riders can change their mind about everything until the race starts, and their selfie or name at any time. */
    refresh: latest => latest.forEach((runner, i) => {
      const now = runners[i].runner;
      if (["mountId", "hat", "dance", "name"].some(key => runner[key] !== now[key])) {
        dress(runner, i);
      } else {
        runners[i].showFace(runner);
      }
    }),
    /** @param state positions, time, clock, delta, mode, moving, isSlow, incidents, replay and winningTime */
    draw(state) {
      const { positions, time, clock, delta, moving, incidents, mode } = state;
      if (mode === "result") {
        holdCeremony(state.order);
      }
      runners.forEach((runner, i) => {
        const s = positions[i];
        const raw = last[i] === null || delta <= 0 || !moving ? 0 : Math.min(60, Math.max(0, (s - last[i]) / delta));
        last[i] = s;
        speeds[i] += (raw - speeds[i]) * (1 - Math.exp(-delta * 10));
        const mine = incidents.filter(m => m.runnerIndex === i);
        const active = {};
        for (const m of mode === "result" ? [] : mine.filter(m => time >= m.from && time <= m.to)) {
          active[m.kind] = (time - m.from) / (m.to - m.from);
        }
        runner.dirty(mine.filter(m => mode === "result" || time >= m.from + (m.kind === "hit" ? 0.1 : 0.6)).map(m => m.kind).filter((kind, n, all) => all.indexOf(kind) === n));
        // Their nose is what crosses the line, not their middle.
        const middle = s - 1.9 * RIDER_SIZE;
        const { piece, t } = path.pointAt(middle);
        const flight = piece.kind === "jump" ? smooth(GAP[0] - 0.03, GAP[1] + 0.03, t) : 0;
        if (mode !== "result") {
          const onBranch = piece.kind === "fork" && mine.some(m => m.kind === "shortcut" && time >= m.from);
          const across = onBranch ? path.branch(middle) + lanes[i] * 1.5 : lanes[i] * (path.widthAt(middle) - 2.2);
          path.at(middle, across, runner.root.position);
          path.align(middle, across, runner.root.quaternion);
          if (active.ufo !== undefined) {
            runner.root.rotation.set(0, path.yawAt(middle), 0);
          } else if (flight > 0 && flight < 1) {
            // Everybody somersaults. Some of them even mean to.
            runner.root.quaternion.multiply(flip.setFromAxisAngle(sideways, -Math.PI * 2 * flight));
          }
        }
        runner.root.updateMatrixWorld(true);
        runner.animate({ speed: speeds[i], active, flying: flight > 0 && flight < 1, clock, delta, cheering: mode === "result" }, camera);
        gags[i].show(active, clock);
        const away = camera.position.distanceTo(runner.root.position);
        // Nobody gets to block the lens.
        runner.root.visible = mode === "result" || (mode === "replay" ? i === state.replay.runnerIndex || away > 14 : away > 9);
        const height = Math.min(3, Math.max(1, away * 0.028));
        runner.tag.scale.set(height * runner.tag.userData.shape / RIDER_SIZE, height / RIDER_SIZE, 1);
        runner.tag.position.y = (active.hit !== undefined ? 2.5 : runner.top) + height * 0.5 + runner.body.position.y;
        if (moving && speeds[i] > 3 && !flight) {
          const hot = active.rocket !== undefined || active.boost !== undefined;
          particles.kick(runner.root.position, path.yawAt(middle), hot ? "#ffb52e" : theme.dust, hot ? 3 : 1, delta);
        }
      });
      moveCamera(state);
      const over = state.winningTime && time >= state.winningTime;
      if (over && !celebrated && mode === "racing") {
        celebrated = true;
        particles.celebrate(path.beside(view.courseLength, 0));
      }
      particles.animate(moving || mode === "result" ? delta * (state.isSlow ? 0.3 : 1) : 0);
      snow?.(state.paused ? 0 : delta, camera);
      course.animate(clock, over || mode === "start" ? 1 : moving ? 0.4 : 0);
    }
  };
}

function createParticles(scene) {
  const mesh = new THREE.InstancedMesh(new THREE.IcosahedronGeometry(1, 1), new THREE.MeshStandardMaterial({ roughness: 0.9 }), PARTICLES);
  mesh.frustumCulled = false;
  const bits = Array.from({ length: PARTICLES }, () => ({ life: 0, full: 1, size: 0, fall: 9, at: new THREE.Vector3(), move: new THREE.Vector3() }));
  const matrix = new THREE.Matrix4();
  const colour = new THREE.Color();
  let next = 0;
  bits.forEach((_, i) => { mesh.setMatrixAt(i, matrix.makeScale(0, 0, 0)); mesh.setColorAt(i, colour.set("#ffffff")); });
  scene.add(mesh);
  function add(x, y, z, vx, vy, vz, size, life, fall, shade) {
    const bit = bits[next];
    bit.at.set(x, y, z);
    bit.move.set(vx, vy, vz);
    Object.assign(bit, { size, life, full: life, fall, flat: fall < 5 });
    mesh.setColorAt(next, colour.set(shade));
    mesh.instanceColor.needsUpdate = true;
    next = (next + 1) % PARTICLES;
  }
  const some = size => (Math.random() - 0.5) * size;
  return {
    kick(from, turn, shade, amount, delta) {
      if (Math.random() < delta * 11 * amount) {
        const back = 2 + Math.random() * 3;
        add(from.x - Math.cos(turn) * 1.6 + some(0.8), from.y + 0.25, from.z + Math.sin(turn) * 1.6 + some(1.2), -Math.cos(turn) * back + some(2), 2 + Math.random() * 3, Math.sin(turn) * back + some(2), 0.14 + Math.random() * 0.24, 0.8, 9, shade);
      }
    },
    celebrate(at) {
      for (let i = 0; i < 300; i++) {
        add(at.x + some(14), at.y + 11 + some(5), at.z + some(28), some(9), 4 + Math.random() * 7, some(9), 0.16 + Math.random() * 0.14, 5 + Math.random() * 3, 3, SILKS[i % SILKS.length]);
      }
    },
    animate(delta) {
      bits.forEach((bit, i) => {
        if (bit.life <= 0 || delta === 0) {
          return;
        }
        bit.life -= delta;
        bit.move.y -= bit.fall * delta;
        bit.at.addScaledVector(bit.move, delta);
        const size = Math.max(0, bit.size * Math.min(1, bit.life / bit.full * 2));
        mesh.setMatrixAt(i, matrix.makeScale(size, bit.flat ? size * 0.2 : size, size).setPosition(bit.at));
      });
      mesh.instanceMatrix.needsUpdate = true;
    }
  };
}

function createSnow(scene) {
  const [count, wide, tall] = [700, 80, 40];
  const flakes = Array.from({ length: count }, () => [Math.random() * wide, Math.random() * tall, Math.random() * wide]);
  const positions = new Float32Array(count * 3);
  const geometry = new THREE.BufferGeometry();
  geometry.setAttribute("position", new THREE.BufferAttribute(positions, 3));
  const points = new THREE.Points(geometry, new THREE.PointsMaterial({ color: "#ffffff", size: 0.28 }));
  points.frustumCulled = false;
  scene.add(points);
  const wrap = (value, middle, range) => middle + ((value - middle) % range + range * 1.5) % range - range / 2;
  return (delta, camera) => {
    flakes.forEach((flake, i) => {
      flake[0] += 3 * delta;
      flake[1] -= 7 * delta;
      positions.set([wrap(flake[0], camera.position.x, wide), wrap(flake[1], camera.position.y, tall), wrap(flake[2], camera.position.z, wide)], i * 3);
    });
    geometry.attributes.position.needsUpdate = true;
  };
}
