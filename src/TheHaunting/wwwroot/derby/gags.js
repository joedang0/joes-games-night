import * as THREE from "three";
import { bake, ball, box, tube } from "./models.js";
import { sign } from "./kit.js";
import { alien, ghost, THEMES } from "./themes.js";

const group = (...parts) => { const g = new THREE.Group(); g.add(...parts); return g; };
const beamPaint = new THREE.MeshBasicMaterial({ color: "#b6ff8a", transparent: true, opacity: 0.35, side: THREE.DoubleSide, depthWrite: false });

function notice(text, colour, ink = "#ffffff") {
  const words = sign(text, { colour, ink, wide: 420 });
  const holder = group(tube(0.1, 0.1, 3.4, "#e8e8e8", 0, 1.7, 0));
  for (const side of [1, -1]) {
    const face = new THREE.Mesh(new THREE.PlaneGeometry(3.6, 1.1), words);
    face.position.set(side * 0.08, 3.6, 0);
    face.rotation.y = side * Math.PI / 2;
    holder.add(face);
  }
  return holder;
}

/** Each gag makes its model, and says where it goes as time passes. t runs from 0 to 1. */
const GAGS = {
  pier: () => {
    const wings = [1, -1].map(side => { const w = group(box(1, 0.12, 2.6, "#c9d1d6", 0, 0, side * 1.4, { round: 0.05 })); w.position.y = 1; return w; });
    const bird = group(bake(ball(1.1, "#ffffff", 0, 0.8, 0, { sx: 1.3 }), ball(0.65, "#ffffff", 1.1, 1.9, 0), box(1, 0.25, 0.3, "#f5b82e", 1.9, 1.8, 0), ball(0.13, "#111111", 1.45, 2.1, 0.45), ball(0.13, "#111111", 1.45, 2.1, -0.45)), ...wings);
    return { model: bird, move(t, clock, top) {
      const down = Math.min(1, t * 6) * Math.min(1, (1 - t) * 6);
      bird.position.set((1 - down) * -8, top - 0.2 + (1 - down) * 14, 0);
      wings.forEach((w, i) => { w.rotation.x = Math.sin(clock * 16) * (i ? -0.8 : 0.8); });
      bird.rotation.z = down > 0.9 ? Math.sin(clock * 15) * 0.25 : 0;
    } };
  },
  carpark: () => {
    const model = group(bake(tube(1.5, 1.5, 0.5, "#f5d23e", 0, 1.2, 1.5, { rx: Math.PI / 2 }), tube(0.7, 0.7, 0.7, "#d33b30", 0, 1.2, 1.6, { rx: Math.PI / 2 }), box(3.4, 0.6, 0.6, "#f5d23e", 0, 0.4, 1.7)), notice("Clamped!", "#d33b30"));
    model.children[1].position.set(2.6, 0, 0);
    return { model, move(t) { model.scale.setScalar(Math.min(1, t * 9, (1 - t) * 9)); } };
  },
  alps: () => {
    const arms = [1, -1].map(side => { const a = group(ball(0.75, "#e8f2f7", 1.4, 0, 0, { sx: 2.4 })); a.position.set(-1.4, 3.4, side * 1.5); a.rotation.y = side * 0.35; return a; });
    const yeti = group(bake(ball(2.2, "#e8f2f7", -2.4, 2.6, 0, { sy: 1.3 }), ball(1.5, "#e8f2f7", -2.1, 6, 0), ball(1, "#8fb4d8", -1.2, 5.9, 0, { sx: 0.5 }), ball(0.2, "#111111", -0.72, 6.2, 0.4), ball(0.2, "#111111", -0.72, 6.2, -0.4), box(0.2, 0.25, 0.9, "#ffffff", -0.7, 5.5, 0)), ...arms);
    return { model: yeti, move(t, clock) { const s = Math.min(1, t * 7, (1 - t) * 7); yeti.scale.setScalar(s); yeti.rotation.x = Math.sin(clock * 6) * 0.16; } };
  },
  volcano: () => {
    const splat = bake(ball(2.4, "#f7cb35", 0, 1.4, 0, { sy: 0.9, shine: 0.15 }), ...Array.from({ length: 9 }, (_, i) => ball(0.9, "#ffdc5c", Math.cos(i * 0.7) * 2.6, 0.3, Math.sin(i * 0.7) * 2.6, { shine: 0.15 })), box(0.8, 0.8, 0.8, "#c98a45", 0.6, 3.4, 0.8, { rx: 0.4 }));
    const model = group(splat);
    return { model, move(t, clock) { const drop = Math.min(1, t * 8); model.position.y = (1 - drop) * 20; const s = drop < 1 ? 0.8 : Math.min(1, (1 - t) * 5); model.scale.set(s, s * (1 + Math.sin(clock * 11) * 0.09), s); } };
  },
  kitchen: () => {
    const paw = bake(tube(1.5, 2, 24, "#e8963c", 0, 13, 0), ball(2.5, "#fff3e0", 0, 1.4, 0, { sy: 0.7 }), ...[-1.3, 0, 1.3].map(z => ball(0.9, "#fff3e0", 1.9, 0.9, z)));
    const model = group(paw);
    return { model, move(t, clock, top) { const near = Math.min(1, t * 6, (1 - t) * 6); model.position.set(0, top * 0.75 + (1 - near) * 30 + Math.abs(Math.sin(clock * 6)) * 4, 0); } };
  },
  moon: () => {
    const officer = bake(alien(), box(1.5, 0.35, 1.4, "#1c2a5a", 0, 3.35, 0), box(0.7, 0.1, 1.2, "#111111", 0.8, 3.2, 0));
    officer.scale.setScalar(1.3);
    officer.rotation.y = Math.PI;
    const board = notice("Customs", "#1c5fa8");
    board.position.set(0, 0, 2.6);
    const model = group(officer, board);
    return { model, move(t, clock) { model.position.set(4.4, Math.abs(Math.sin(clock * 7)) * 0.4, 0); model.scale.setScalar(Math.min(1, t * 9, (1 - t) * 9)); } };
  },
  haunted: () => {
    const arms = [1, -1].map(side => { const a = group(ball(0.6, "#f4f8ff", 1.3, 0, 0, { sx: 2.6, glow: 0.35 })); a.position.set(-2.6, 2.6, side * 2); a.rotation.y = side * 0.25; return a; });
    const spook = bake(ghost());
    spook.position.set(-4.4, -0.4, 0);
    spook.scale.setScalar(1.7);
    const model = group(spook, ...arms);
    return { model, move(t, clock) { const near = Math.min(1, t * 6, (1 - t) * 6); model.position.set((1 - near) * -9, (1 - near) * 9 + Math.sin(clock * 4) * 0.5, 0); model.rotation.x = Math.sin(clock * 5) * 0.15; } };
  },
  splash: () => {
    const legs = Array.from({ length: 8 }, (_, i) => { const a = i * 0.785 + 0.39; const l = group(...[0, 1, 2, 3].map(j => ball(0.45 - j * 0.07, "#8a4fc0", Math.cos(a) * (1.2 + j * 0.28), -0.3 - j * 0.75, Math.sin(a) * (1.2 + j * 0.28)))); return l; });
    const octopus = group(bake(ball(1.6, "#9b5fd0", 0, 1.1, 0, { sy: 1.15 }), ball(0.4, "#ffffff", 1.1, 1.5, 0.6), ball(0.4, "#ffffff", 1.1, 1.5, -0.6), ball(0.2, "#111111", 1.45, 1.5, 0.6), ball(0.2, "#111111", 1.45, 1.5, -0.6)), ...legs);
    return { model: octopus, move(t, clock, top) { const down = Math.min(1, t * 7, (1 - t) * 7); octopus.position.set(0, top + (1 - down) * 14, 0); octopus.rotation.y = Math.sin(clock * 3) * 0.5; legs.forEach((l, i) => { l.rotation.x = Math.sin(clock * 9 + i) * 0.16; }); } };
  },
  market: () => {
    const light = ball(0.5, "#ff3b30", 0, 5.6, 0, { glow: 1 });
    const till = group(bake(box(1.6, 3.4, 2.4, "#dfe5e8", 0, 1.7, 0, { round: 0.2 }), box(0.3, 1.5, 1.9, "#2f7de1", -0.75, 3.9, 0, { rz: 0.25, glow: 0.5 }), tube(0.09, 0.09, 2, "#8d979e", 0, 4.5, 0)), light);
    const words = notice("Unexpected item!", "#d33b30");
    words.position.set(3.2, -0.4, 0.4);
    words.scale.setScalar(0.8);
    const model = group(till, words);
    return { model, move(t, clock) { model.position.set(4, 0, 0); model.scale.setScalar(Math.min(1, t * 9, (1 - t) * 9)); light.scale.setScalar(0.5 + (Math.sin(clock * 14) > 0 ? 0.25 : 0)); } };
  },
  body: () => {
    const bubble = ball(3.1, new THREE.MeshStandardMaterial({ color: "#fff1f4", transparent: true, opacity: 0.42, roughness: 0.2, depthWrite: false }), 0, 2.9, 0);
    bubble.castShadow = false;
    const model = group(bubble, bake(ball(0.5, "#ffffff", 2.4, 5.1, 0.8), ball(0.5, "#ffffff", 2.4, 5.1, -0.8), ball(0.24, "#111111", 2.8, 5.2, 0.8), ball(0.24, "#111111", 2.8, 5.2, -0.8)));
    return { model, move(t, clock) { const s = Math.min(1, t * 7, (1 - t) * 7); model.scale.set(s * (1 + Math.sin(clock * 9) * 0.06), s * (1 - Math.sin(clock * 9) * 0.06), s); model.position.x = (1 - s) * -4; } };
  }
};

/** The props that can turn up on one rider, each made the first time it's needed. */
export function createGags(root, trackId, top) {
  const props = {};
  const made = {
    gag: GAGS[trackId],
    hit: () => {
      const model = group(THEMES[trackId].hazard(Math.random));
      return { model, move(t) {
        const fall = Math.min(1, t * 9);
        const off = Math.max(0, t - 0.55) / 0.45;
        model.position.set(off * -7, (1 - fall) * 16 + (fall === 1 ? 0.9 : 0) + Math.sin(off * Math.PI) * 5, off * 11);
        model.scale.setScalar(1 - off * 0.6);
      } };
    },
    rocket: () => {
      const flame = tube(0.01, 0.55, 2.6, "#ffb52e", 0, 0, 0, { rz: Math.PI / 2, glow: 1 });
      flame.position.x = -3.6;
      const model = group(bake(tube(0.6, 0.6, 3.4, "#e23d3d", -0.6, 0, 0, { rz: Math.PI / 2 }), tube(0.01, 0.6, 1.2, "#ffffff", 1.7, 0, 0, { rz: -Math.PI / 2 }), ...[0, 2.1, 4.2].map(a => box(1, 0.12, 1, "#2f7de1", -2, Math.cos(a) * 0.7, Math.sin(a) * 0.7, { rx: a }))), flame);
      return { model, move(t, clock) { model.position.set(-0.6, 1.3, 1.5); flame.scale.set(1, 0.7 + Math.abs(Math.sin(clock * 40)) * 0.8, 1); } };
    },
    banana: () => {
      const model = group(bake(...[0, 1, 2, 3].map(i => box(1.7, 0.2, 0.55, "#ffe14f", Math.cos(i * 1.57) * 0.9, 0.25, Math.sin(i * 1.57) * 0.9, { ry: -i * 1.57, rz: -0.25 })), tube(0.15, 0.3, 0.6, "#8a6a1c", 0, 0.6, 0)));
      return { model, move(t, clock) { model.position.set(-2.6 - t * 5, Math.abs(Math.sin(t * 9)) * 2.5 * (1 - t), Math.sin(t * 5) * 2); model.rotation.y = clock * 6; } };
    },
    ufo: () => {
      const beam = new THREE.Mesh(new THREE.CylinderGeometry(1.4, 3.4, 13, 24, 1, true), beamPaint);
      beam.position.y = -6.8;
      const lights = group(...Array.from({ length: 8 }, (_, i) => ball(0.4, i % 2 ? "#ff4fd8" : "#ffe14f", Math.cos(i * 0.785) * 4, 0, Math.sin(i * 0.785) * 4, { glow: 1 })));
      const model = group(bake(ball(4.6, "#b9c3d6", 0, 0, 0, { sy: 0.24, shine: 0.15 }), ball(2, "#9ff0ff", 0, 0.9, 0, { shine: 0.1 }), ball(0.7, "#6fdc5a", 0, 2.3, 0)), lights, beam);
      return { model, move(t, clock) { const near = Math.min(1, t * 6, (1 - t) * 6); model.position.set(0, 14 + (1 - near) * 40, 0); lights.rotation.y = clock * 4; beam.visible = near === 1; } };
    },
    deadend: () => {
      const model = notice("Dead end", "#d33b30");
      return { model, move(t) { model.position.set(3.6, 0, 0); model.scale.setScalar(Math.min(1, t * 9, (1 - t) * 9)); } };
    }
  };
  return {
    /** @param active the kinds of trouble going on now, each with how far through it is */
    show(active, clock) {
      for (const [kind, make] of Object.entries(made)) {
        const t = active[kind];
        if (t !== undefined && !props[kind]) {
          props[kind] = make();
          root.add(props[kind].model);
        }
        if (props[kind]) {
          props[kind].model.visible = t !== undefined;
          if (t !== undefined) {
            props[kind].move(t, clock, top);
          }
        }
      }
    }
  };
}
