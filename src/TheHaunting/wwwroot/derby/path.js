import * as THREE from "three";

export const PATH_FROM = -140;
const RUN_OFF = 220;

export const smooth = (from, to, x) => {
  const t = Math.min(1, Math.max(0, (x - from) / (to - from)));
  return t * t * (3 - 2 * t);
};

const swell = t => Math.sin(Math.PI * t) ** 2;
const window = t => smooth(0, 0.16, t) * (1 - smooth(0.84, 1, t));
/** Half the width of the road. */
const WIDTHS = { loop: 9, corkscrew: 9, helix: 10, bridge: 8.5, zigzag: 10.5, pipe: 12, jump: 12 };
const WIDTH = 14;
/** The part of a jump with no road under it. */
export const GAP = [0.36, 0.64];
const LOOP = [0.14, 0.86];

/**
 * How each kind of section steers. Given how far through it is (0 to 1), says which way the road points:
 * pitch and turn in radians, side as a sideways slide, and dig as how far the land falls away underneath.
 */
const SHAPES = {
  straight: () => () => ({}),
  hazard: () => () => ({}),
  fork: () => () => ({}),
  climb: ({ length }) => t => ({ pitch: 2 * 24 / length * swell(t) }),
  drop: ({ length, y }) => t => ({ pitch: -2 * Math.min(36, Math.max(22, y)) / length * swell(t) }),
  bends: () => t => ({ turn: 0.85 * Math.sin(t * Math.PI * 2) * window(t) }),
  zigzag: () => t => ({ turn: 0.72 * Math.sin(t * Math.PI * 6) * window(t) }),
  pipe: () => t => ({ turn: 0.6 * Math.sin(t * Math.PI * 2) * window(t), pitch: -0.05 * window(t) }),
  bumps: ({ length }) => t => ({ pitch: 0.34 * Math.sin(t * Math.PI * 2 * Math.round(length / 34)) * window(t) }),
  bridge: () => t => ({ pitch: -0.2 * Math.sin(t * Math.PI * 2) * window(t), dig: 20 * swell(t) }),
  // Up, then a flight through the air, then down the other side.
  jump: () => t => ({ pitch: t < 0.32 ? 0.42 * smooth(0, 0.32, t) : t < 0.68 ? 0.42 * (0.5 - t) / 0.18 : -0.42 * (1 - smooth(0.68, 1, t)), dig: 13 * swell(t), low: 0 }),
  helix: ({ length, y }) => {
    const rise = y > 14 ? -18 : 18;
    return t => ({ turn: Math.PI * 2 * (t - Math.sin(t * Math.PI * 2) / (Math.PI * 4)), pitch: rise / length * 1.19 * window(t), low: Math.min(0, rise) });
  },
  // The whole road turns over, once, while carrying on in a straight line.
  corkscrew: ({ length }) => t => ({ roll: Math.PI * 2 * smooth(0.18, 0.82, t), pitch: 2 * 11 / length * Math.sin(t * Math.PI * 2) * window(t) * 2, low: -10 * swell(t) }),
  loop: ({ length }) => t => {
    const v = Math.min(1, Math.max(0, (t - LOOP[0]) / (LOOP[1] - LOOP[0])));
    const around = v > 0 && v < 1;
    return { pitch: around ? Math.PI * 2 * (v * 0.55 + v * v * (3 - 2 * v) * 0.45) : 0, side: around ? 2 * (WIDTHS.loop * 2 + 5) / (length * (LOOP[1] - LOOP[0])) * swell(v) : 0, low: 0 };
  }
};

/** Turns a distance along the race, and how far across the road, into a place in the world. */
export function makePath(view, theme, seeds) {
  const hand = view.track.mirrored ? -1 : 1;
  const pathTo = view.courseLength + RUN_OFF;
  const pieces = [{ kind: "straight", start: PATH_FROM, end: 0 }, ...view.course, { kind: "straight", start: view.courseLength, end: pathTo }];
  const points = [];
  const at0 = new THREE.Vector3();
  let turnSoFar = 0;
  for (const piece of pieces) {
    const length = piece.end - piece.start;
    const steer = SHAPES[piece.kind]({ length, y: at0.y });
    const entry = at0.y;
    let turn = 0;
    for (let s = piece.start; s < piece.end; s++) {
      const t = (s - piece.start) / length;
      const now = { pitch: 0, turn: 0, side: 0, dig: 0, ...steer(t) };
      turn = now.turn * hand;
      const yaw = turnSoFar + turn;
      const [c, z, cp, sp] = [Math.cos(yaw), Math.sin(yaw), Math.cos(now.pitch), Math.sin(now.pitch)];
      const forward = new THREE.Vector3(c * cp, sp, -z * cp);
      const beside = new THREE.Vector3(z, 0, c);
      const [up, side] = [new THREE.Vector3(-c * sp, cp, z * sp), beside.clone()];
      if (now.roll) {
        side.applyAxisAngle(forward, now.roll * hand);
        up.applyAxisAngle(forward, now.roll * hand);
      }
      points.push({
        at: at0.clone(), forward, up, side, beside, yaw, piece, t,
        floor: (now.low === undefined ? at0.y : entry + now.low) - 0.9 - now.dig, width: WIDTHS[piece.kind] ?? WIDTH, bowl: piece.kind === "pipe" ? window(t) * 5.5 : 0
      });
      at0.add(forward).addScaledVector(beside, now.side * hand);
    }
    if (piece.kind === "helix") {
      turnSoFar += Math.PI * 2 * hand;
    }
  }
  const last = points.length - 1;
  const widths = points.map(p => p.width);
  points.forEach((p, i) => {
    let total = 0;
    for (let j = -14; j <= 14; j++) {
      total += widths[Math.min(last, Math.max(0, i + j))];
    }
    p.width = total / 29;
    // Leans into the bends.
    const bend = points[Math.min(last, i + 3)].yaw - points[Math.max(0, i - 3)].yaw;
    const lean = -Math.max(-0.38, Math.min(0.38, bend * 1.3));
    const [up, side] = [p.up.clone(), p.side.clone()];
    p.floor -= Math.abs(Math.sin(lean)) * (p.width + 6);
    p.up.copy(up).multiplyScalar(Math.cos(lean)).addScaledVector(side, Math.sin(lean));
    p.side.copy(side).multiplyScalar(Math.cos(lean)).addScaledVector(up, -Math.sin(lean));
  });

  // ---------- The land underneath ----------

  const lowest = Math.min(...points.map(p => p.at.y));
  const liquid = theme.liquid ? lowest - theme.liquid.below : null;
  const samples = points.filter((_, i) => i % 10 === 0).map(p => {
    const onStilts = theme.stilts && view.course.indexOf(p.piece) > 0 && p.piece !== view.course.at(-1);
    return { x: p.at.x, z: p.at.z, floor: onStilts ? Math.min(p.floor, liquid - 9) : p.floor, flat: p.piece.kind === "fork" ? 52 : 34 };
  });
  const [a, b] = seeds;
  /** Never higher than the road, with hills further off. */
  const groundAt = (x, z) => {
    let nearest = Infinity;
    let here = null;
    let most = Infinity;
    for (const sample of samples) {
      const away = Math.hypot(sample.x - x, sample.z - z);
      if (away < nearest) {
        nearest = away;
        here = sample;
      }
      most = Math.min(most, sample.floor + Math.max(0, away - sample.flat) * 0.42);
    }
    const rolling = (Math.sin(x * 0.011 + a) * Math.cos(z * 0.013 + b) + 1) * 0.5;
    const far = (theme.stilts ? liquid - 12 : here.floor) + rolling * theme.hills;
    return Math.min(most, here.floor + (far - here.floor) * smooth(here.flat, here.flat + 160, nearest));
  };

  // ---------- Finding places ----------

  const pointAt = s => points[Math.round(Math.min(last, Math.max(0, s - PATH_FROM)))];
  const mixed = { at: new THREE.Vector3(), up: new THREE.Vector3(), side: new THREE.Vector3(), forward: new THREE.Vector3() };
  function blend(s) {
    const place = Math.min(last - 0.001, Math.max(0, s - PATH_FROM));
    const i = Math.floor(place);
    const f = place - i;
    for (const key of ["at", "up", "side", "forward"]) {
      mixed[key].lerpVectors(points[i][key], points[i + 1][key], f);
    }
    mixed.width = points[i].width + (points[i + 1].width - points[i].width) * f;
    mixed.bowl = points[i].bowl + (points[i + 1].bowl - points[i].bowl) * f;
    return mixed;
  }
  /** On the road, or above it, wherever the road happens to be pointing. */
  const at = (s, across, target = new THREE.Vector3(), above = 0) => {
    const p = blend(s);
    return target.copy(p.at).addScaledVector(p.side, across).addScaledVector(p.up, above + p.bowl * (across / p.width) ** 2);
  };
  const basis = new THREE.Matrix4();
  const [x, y, z] = [new THREE.Vector3(), new THREE.Vector3(), new THREE.Vector3()];
  /** Points something along the road, with its feet on the ground, even if that's the ceiling. */
  const align = (s, across, quaternion) => {
    const p = blend(s);
    const tilt = Math.atan(2 * across * p.bowl / p.width ** 2);
    x.copy(p.forward).normalize();
    y.copy(p.up).multiplyScalar(Math.cos(tilt)).addScaledVector(p.side, -Math.sin(tilt)).normalize();
    z.crossVectors(x, y).normalize();
    y.crossVectors(z, x);
    return quaternion.setFromRotationMatrix(basis.makeBasis(x, y, z));
  };
  /** Level with the road but always the right way up, for cameras and scenery. */
  const beside = (s, across, target = new THREE.Vector3()) => target.copy(blend(s).at).addScaledVector(pointAt(s).beside, across);
  /** How far off the main road the short cut runs. */
  const branch = s => {
    const { piece } = pointAt(s);
    const t = (s - piece.start) / (piece.end - piece.start);
    return piece.kind === "fork" ? -34 * smooth(0.02, 0.32, t) * (1 - smooth(0.68, 0.98, t)) : 0;
  };
  const isGap = s => {
    const { piece, t } = pointAt(s);
    return piece.kind === "jump" && t > GAP[0] && t < GAP[1];
  };
  return { at, align, beside, branch, isGap, groundAt, pointAt, points, pieces, liquid, pathTo, widthAt: s => pointAt(s).width, yawAt: s => pointAt(s).yaw };
}
