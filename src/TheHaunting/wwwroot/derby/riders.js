import { illustration } from "/shared/common.js";

/** Racing colours, one for each lane. */
export const SILKS = ["#e23d3d", "#2f7de1", "#f5b82e", "#2fa35b", "#9b4fd0", "#ff7f32", "#18b5b0", "#e85aa5", "#6b4a2f", "#f4f1e6"];

const wheel = (x, y, r) => `<g class="wheel" style="transform-origin:${x}px ${y}px"><circle cx="${x}" cy="${y}" r="${r}" fill="#23272b"/>
  <circle cx="${x}" cy="${y}" r="${r * .6}" fill="#c6ccd1"/><path d="M${x - r * .6} ${y}h${r * 1.2}M${x} ${y - r * .6}v${r * 1.2}" stroke="#23272b" stroke-width="2"/></g>`;
const leg = (x, y, length, colour, step, width = 7) => `<path class="leg ${step}" style="transform-origin:${x}px ${y}px" d="M${x} ${y}v${length}h5" fill="none" stroke="${colour}" stroke-width="${width}" stroke-linecap="round" stroke-linejoin="round"/>`;

/** Each mount faces right and stands on y=126. The rider sits between the back and the front of it. */
const MOUNTS = {
  sofa: {
    seat: 66, back: `<rect x="14" y="66" width="106" height="40" rx="11" fill="#7a3f94"/><path d="M67 70v30" stroke="#5f2f75" stroke-width="3"/>`,
    front: `${wheel(26, 118, 8)}${wheel(108, 118, 8)}<rect x="10" y="91" width="114" height="22" rx="8" fill="#9a56b8"/><rect x="4" y="79" width="19" height="35" rx="8" fill="#8a48a7"/><rect x="111" y="79" width="19" height="35" rx="8" fill="#8a48a7"/>`
  },
  trolley: {
    seat: 66, back: `<path d="M20 76l-12-14H-2" fill="none" stroke="#d63c2f" stroke-width="6" stroke-linecap="round"/><path d="M20 76h98l-13 34H36z" fill="#6f7c86"/>`,
    front: `<path d="M20 78h98l-13 32H36z" fill="#dfe6eacc" stroke="#8d9aa3" stroke-width="4"/><path d="M38 78l8 32M56 78l5 32M76 78l-1 32M96 78l-6 32M27 90h85" stroke="#8d9aa3" stroke-width="2.5"/>${wheel(44, 118, 8)}${wheel(98, 118, 8)}`
  },
  bathtub: {
    seat: 60, back: `<path d="M112 80V62q0-7 9-7h4v9h-5v16z" fill="#c9a24a"/>`,
    front: `${wheel(38, 118, 8)}${wheel(102, 118, 8)}<path d="M8 82h124q-2 33-32 33H40q-30 0-32-33z" fill="#f4f7f8"/><rect x="2" y="77" width="136" height="9" rx="4.500" fill="#fff"/><g fill="#dff3fb" stroke="#a9d8ea"><circle cx="24" cy="75" r="9"/><circle cx="37" cy="71" r="7"/><circle cx="92" cy="74" r="9"/><circle cx="105" cy="76" r="6"/></g>`
  },
  chair: {
    seat: 70, back: `<rect x="32" y="60" width="15" height="44" rx="7" fill="#2f3b46"/>`,
    front: `<rect x="36" y="93" width="66" height="13" rx="6" fill="#3d4d5b"/><path d="M69 106v8M42 116h54" stroke="#77838d" stroke-width="6"/><path d="M58 84h36" stroke="#2f3b46" stroke-width="7" stroke-linecap="round"/>${wheel(44, 119, 7)}${wheel(69, 119, 7)}${wheel(94, 119, 7)}`
  },
  mower: {
    seat: 48, back: `<rect x="22" y="68" width="12" height="32" rx="5" fill="#23272b"/>`,
    front: `<path d="M20 96h42l8-14h42q14 0 14 14v14H20z" fill="#d3392c"/><path d="M78 88h40" stroke="#f7d23e" stroke-width="5"/><path d="M80 82l-9-14" stroke="#23272b" stroke-width="4"/><path d="M62 70l18-6" stroke="#23272b" stroke-width="5" stroke-linecap="round"/>${wheel(36, 109, 17)}${wheel(110, 115, 11)}`
  },
  ostrich: {
    seat: 56, back: `${leg(66, 100, 24, "#e6a58c", "b")}<path d="M22 84q-22-14-16 8 8 10 20 6z" fill="#f4f1e6"/>`,
    front: `<ellipse cx="60" cy="93" rx="39" ry="18" fill="#2c2a2e"/><path d="M90 90q18-8 16-44" fill="none" stroke="#e6a58c" stroke-width="10" stroke-linecap="round"/><circle cx="108" cy="42" r="10" fill="#e6a58c"/><path d="M114 38l20 5-20 5z" fill="#f0b23c"/><circle cx="110" cy="39" r="3.500" fill="#fff"/><circle cx="111" cy="39" r="1.800" fill="#111"/>${leg(56, 102, 22, "#e6a58c", "a")}`
  },
  snail: {
    seat: 54, back: `<path d="M8 126q-4-10 14-12h78q10-2 10-28 0-10 9-10t10 12q0 38-24 38z" fill="#b8a86a"/><path d="M114 80l-4-24M123 80l7-22" stroke="#b8a86a" stroke-width="5" stroke-linecap="round"/><circle cx="110" cy="54" r="6" fill="#fff"/><circle cx="131" cy="56" r="6" fill="#fff"/><circle cx="112" cy="54" r="2.800" fill="#111"/><circle cx="133" cy="56" r="2.800" fill="#111"/>`,
    front: `<circle cx="54" cy="96" r="27" fill="#a9572c"/><path d="M54 96q0-7 7-7t7 9-14 10-17-14 18-19 22 20" fill="none" stroke="#7a3a19" stroke-width="5" stroke-linecap="round"/><path d="M118 100q6 5 10-1" fill="none" stroke="#7d7040" stroke-width="3"/>`
  },
  llama: {
    seat: 54, back: `${leg(38, 104, 20, "#d9c7a4", "b")}${leg(88, 104, 20, "#d9c7a4", "b")}`,
    front: `<rect x="22" y="82" width="82" height="30" rx="15" fill="#f1e4c8"/><path d="M40 82h34v18H40z" fill="#d6455f"/><path d="M40 90h34" stroke="#f7d23e" stroke-width="4"/><path d="M96 94V52" stroke="#f1e4c8" stroke-width="18" stroke-linecap="round"/><path d="M92 42l-3-15 9 11M103 41l5-15 3 16" fill="#f1e4c8"/><ellipse cx="106" cy="50" rx="17" ry="11" fill="#f1e4c8"/><circle cx="105" cy="46" r="2.800" fill="#111"/><path d="M114 54h9" stroke="#8a7651" stroke-width="3"/>${leg(32, 106, 18, "#f1e4c8", "a")}${leg(94, 106, 18, "#f1e4c8", "a")}`
  },
  pig: {
    seat: 54, back: `${leg(40, 112, 12, "#dd8796", "b", 9)}${leg(86, 112, 12, "#dd8796", "b", 9)}<path d="M18 92q-14-8-8 4t-8 4" fill="none" stroke="#f2a3b1" stroke-width="4"/>`,
    front: `<ellipse cx="60" cy="98" rx="46" ry="20" fill="#f2a3b1"/><path d="M92 78l4-16 13 13z" fill="#dd8796"/><circle cx="106" cy="91" r="18" fill="#f2a3b1"/><ellipse cx="121" cy="95" rx="8" ry="9" fill="#dd8796"/><circle cx="119" cy="93" r="1.800" fill="#7a3a45"/><circle cx="124" cy="93" r="1.800" fill="#7a3a45"/><circle cx="107" cy="85" r="2.800" fill="#111"/>${leg(34, 113, 11, "#f2a3b1", "a", 9)}${leg(80, 113, 11, "#f2a3b1", "a", 9)}`
  },
  panto: {
    seat: 54, back: `${leg(34, 102, 21, "#3d5a80", "b", 9)}${leg(88, 102, 21, "#3d5a80", "b", 9)}`,
    front: `<path d="M16 84q44-10 88 0l4 22q-24 8-46 2-26 8-50-2z" fill="#a8703f"/><circle cx="34" cy="94" r="8" fill="#7f4f28"/><circle cx="84" cy="98" r="6" fill="#7f4f28"/><path d="M92 92l6-42 20-6 20 20-6 10-18-4-8 26z" fill="#a8703f"/><path d="M95 46l-7 38" stroke="#4a2c14" stroke-width="8" stroke-linecap="round"/><path d="M101 47l2-13 8 11z" fill="#a8703f"/><circle cx="115" cy="54" r="5" fill="#fff"/><circle cx="117" cy="55" r="2.500" fill="#111"/><path d="M128 71l5-5" stroke="#fff" stroke-width="5"/>${leg(28, 104, 19, "#6b7f3a", "a", 9)}${leg(82, 104, 19, "#6b7f3a", "a", 9)}<path d="M12 88q-14 10-6 26" fill="none" stroke="#4a2c14" stroke-width="7" stroke-linecap="round"/>`
  }
};

/** Each hat sits on y=0, centred on x=0, above a face about 50 wide. {silk} is the rider's own colour. */
const HATS = {
  cap: `<path d="M-26 8Q-22 -14 0 -14T26 8l13 2q0 4-13 4-26-6-52-4z" fill="{silk}"/>`,
  top: `<path d="M-17-24h34l-3 30h-28z" fill="#2b2f36"/><path d="M-15-3h30v7h-29z" fill="{silk}"/><rect x="-27" y="4" width="54" height="6" rx="3" fill="#2b2f36"/>`,
  crown: `<path d="M-22 10v-26l11 11L0-22-11-5" fill="none"/><path d="M-22 10v-26l11 12L0-21l11 17 11-12v26z" fill="#f5b82e"/><circle cy="2" r="4" fill="{silk}"/><circle cx="-13" cy="3" r="3" fill="#e23d3d"/><circle cx="13" cy="3" r="3" fill="#2f7de1"/>`,
  party: `<path d="M-17 9L0-27 17 9z" fill="{silk}"/><path d="M-11-3L8-10M-15 6L13 0" stroke="#fff" stroke-width="4"/><circle cy="-26" r="5" fill="#fff"/>`,
  cone: `<path d="M-13 6L-3-26h6L13 6z" fill="#ff6a1f"/><path d="M-9-8L9-8 11 0H-11z" fill="#fff"/><rect x="-23" y="4" width="46" height="6" rx="2" fill="#ff6a1f"/>`,
  viking: `<path d="M-20 0Q-40-2-35-24-28-12-15-12M20 0Q40-2 35-24 28-12 15-12" fill="#f4ead0"/><path d="M-23 9q0-28 23-28T23 9z" fill="#9aa5ae"/><path d="M-3-19h6V9h-6z" fill="#d9a93b"/><rect x="-25" y="4" width="50" height="7" rx="3" fill="#d9a93b"/>`,
  cowboy: `<path d="M-17 6q-2-28 9-28 8 6 16 0 11 0 9 28z" fill="#a8703f"/><path d="M-16-1h32v6h-32z" fill="{silk}"/><path d="M-37-4q8 10 37 8T37-4q-3 17-37 17T-37-4z" fill="#8a5629"/>`,
  chef: `<path d="M-19 8V-6q-13-4-8-15 7-9 15-4 6-8 13-8t12 8q9-4 14 4 4 11-8 15V8z" fill="#fff"/><path d="M-19 8h38V1h-38z" fill="#e4eaed"/>`,
  propeller: `<path d="M-23 9q0-24 23-24V9z" fill="#e23d3d"/><path d="M23 9q0-24-23-24V9z" fill="#2f7de1"/><path d="M0-15v-8" stroke="#23272b" stroke-width="3"/><ellipse cx="-12" cy="-24" rx="12" ry="4" fill="#f5b82e"/><ellipse cx="12" cy="-24" rx="12" ry="4" fill="#2fa35b"/>`,
  plant: `<path d="M0-6Q-24-12-20-28-4-24 0-8 4-26 20-28 22-10 0-6z" fill="#3f9c4a"/><path d="M-19-6h38l-6 16h-26z" fill="#c9683c"/><rect x="-22" y="-9" width="44" height="7" rx="2" fill="#dd7d4f"/>`,
  duck: `<path d="M-22-4q-6-6-4-12 20 6 26 6 14 0 14 10T-2 11q-20 0-20-15z" fill="#ffd23f"/><circle cx="12" cy="-15" r="11" fill="#ffd23f"/><path d="M21-17l12 3-12 5z" fill="#f08a24"/><circle cx="15" cy="-18" r="2.2" fill="#111"/>`,
  pan: `<path d="M-22-16h44V2q0 7-7 7h-30q-7 0-7-7z" fill="#7d8992"/><path d="M20-12h26" stroke="#23272b" stroke-width="6" stroke-linecap="round"/><path d="M-22-16h44v5h-44z" fill="#aab4bb"/>`
};

/** A hat on its own, for choosing. */
export function hatPicture(id, lane) {
  const element = document.createElement("div");
  element.className = "hat";
  element.innerHTML = `<svg viewBox="-46 -34 92 50" aria-hidden="true">${HATS[id].replaceAll("{silk}", SILKS[lane % SILKS.length])}</svg>`;
  return element;
}

let clips = 0;

/** A selfie in a hat, riding whatever it was given. */
export function rider(runner, lane) {
  const { seat, back, front } = MOUNTS[runner.mountId];
  const silk = SILKS[lane % SILKS.length];
  const clip = `head-${clips++}`;
  const holder = document.createElement("div");
  holder.innerHTML = `<svg class="rider" viewBox="-4 -16 146 146" aria-hidden="true"><defs><clipPath id="${clip}"><circle cx="${seat}" cy="34" r="25"/></clipPath></defs>
    <ellipse cx="68" cy="126" rx="60" ry="5" fill="#0003"/><g class="body">${back}
    <path d="M${seat - 18} 92q0-36 18-36t18 36z" fill="${silk}" stroke="#0003" stroke-width="2"/>
    <circle cx="${seat}" cy="34" r="28" fill="#fff"/><g class="face" clip-path="url(#${clip})"></g>
    <g transform="translate(${seat} 14)">${HATS[runner.hat].replaceAll("{silk}", silk)}</g>${front}</g></svg>`;
  const svg = holder.firstElementChild;
  let face;
  if (runner.photo) {
    face = document.createElementNS("http://www.w3.org/2000/svg", "image");
    face.setAttribute("href", runner.photo);
    face.setAttribute("preserveAspectRatio", "xMidYMid slice");
  } else {
    face = illustration({ id: runner.playerId ?? runner.id });
  }
  for (const [name, value] of Object.entries({ x: seat - 25, y: 9, width: 50, height: 50 })) {
    face.setAttribute(name, value);
  }
  svg.querySelector(".face").append(face);
  return svg;
}
