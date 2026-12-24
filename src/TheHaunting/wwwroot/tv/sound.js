/** Effects made in the browser, with recordings from /sounds in their place on the TV once those have loaded. Phones only make their own. */
let audio = null;
let master = null;
let muted = false;
let volume = 0.7;
let drone = null;

export function wake() {
  if (!audio) {
    audio = new AudioContext();
    master = audio.createGain();
    master.gain.value = muted ? 0 : volume;
    // Catches the odd moment when music and several effects land together at full volume.
    const limiter = audio.createDynamicsCompressor();
    limiter.threshold.value = -6;
    limiter.ratio.value = 12;
    limiter.attack.value = 0.002;
    master.connect(limiter).connect(audio.destination);
  }
  audio.resume();
}

export function toggleMute() {
  muted = !muted;
  applyVolume();
}

export function setVolume(percent) {
  volume = percent / 100;
  applyVolume();
}

function applyVolume() {
  if (master) {
    master.gain.value = muted ? 0 : volume;
  }
}

function tone(frequency, { at = 0, length = 1, volume = 0.2, type = "sine", slideTo = null } = {}) {
  const start = audio.currentTime + at;
  const oscillator = audio.createOscillator();
  const gain = audio.createGain();
  oscillator.type = type;
  oscillator.frequency.setValueAtTime(frequency, start);
  if (slideTo) {
    oscillator.frequency.exponentialRampToValueAtTime(slideTo, start + length);
  }
  gain.gain.setValueAtTime(0.0001, start);
  gain.gain.exponentialRampToValueAtTime(volume, start + 0.02);
  gain.gain.exponentialRampToValueAtTime(0.0001, start + length);
  oscillator.connect(gain).connect(master);
  oscillator.start(start);
  oscillator.stop(start + length + 0.05);
}

function noise(length, frequency, volume, filterType = "highpass") {
  const buffer = audio.createBuffer(1, audio.sampleRate * length, audio.sampleRate);
  const samples = buffer.getChannelData(0);
  for (let i = 0; i < samples.length; i++) {
    samples[i] = (Math.random() * 2 - 1) * (1 - i / samples.length);
  }
  const source = audio.createBufferSource();
  const filter = audio.createBiquadFilter();
  const gain = audio.createGain();
  source.buffer = buffer;
  filter.type = filterType;
  filter.frequency.value = frequency;
  gain.gain.value = volume;
  source.connect(filter).connect(gain).connect(master);
  source.start();
}

/** A drum roll that builds until it stops dead. */
function roll(length) {
  const buffer = audio.createBuffer(1, audio.sampleRate * length, audio.sampleRate);
  const samples = buffer.getChannelData(0);
  for (let i = 0; i < samples.length; i++) {
    const seconds = i / audio.sampleRate;
    const stroke = 1 - (seconds * 19) % 1;
    samples[i] = (Math.random() * 2 - 1) * stroke * stroke * (0.25 + 0.75 * seconds / length);
  }
  const source = audio.createBufferSource();
  const filter = audio.createBiquadFilter();
  source.buffer = buffer;
  filter.type = "lowpass";
  filter.frequency.value = 900;
  source.connect(filter).connect(master);
  source.start();
}

function bell(at = 0) {
  [196, 392, 523, 784].forEach((f, i) => tone(f, { at, length: 3.5 - i * 0.6, volume: 0.2 / (i + 1) }));
}

const EFFECTS = {
  crash: () => noise(2.5, 240, 1.6, "lowpass"),
  bell,
  midnight: () => [0, 1.3, 2.6].forEach(bell),
  sting: () => [110, 116.5, 164.8, 233].forEach(f => tone(f, { length: 2.4, volume: 0.13, type: "sawtooth" })),
  relief: () => [262, 330, 392, 523].forEach((f, i) => tone(f, { at: i * 0.12, length: 1.4, volume: 0.13, type: "triangle" })),
  whisper: () => [520, 610, 480].forEach((f, i) => tone(f, { at: i * 0.5, length: 1.6, volume: 0.07, slideTo: f * 0.6 })),
  jingle: () => [392, 523, 659, 523, 784].forEach((f, i) => tone(f, { at: i * 0.16, length: 0.45, volume: 0.12, type: "triangle" })),
  bugle: () => [392, 523, 659, 523, 659, 784].forEach((f, i) => tone(f, { at: [0, .16, .32, .56, .72, .88][i], length: i === 5 ? 0.9 : 0.2, volume: 0.09, type: "sawtooth" })),
  gallop: () => tone(120, { length: 0.07, volume: 0.22, type: "triangle", slideTo: 60 }),
  cheer: () => noise(2.2, 1300, 0.35),
  honk: () => [330, 247].forEach((f, i) => tone(f, { at: i * 0.16, length: 0.2, volume: 0.16, type: "sawtooth", slideTo: f * 0.8 })),
  splat: () => { noise(0.35, 500, 1.2, "lowpass"); tone(260, { length: 0.4, volume: 0.25, slideTo: 60 }); },
  slip: () => tone(420, { length: 0.55, volume: 0.2, type: "triangle", slideTo: 1500 }),
  whoosh: () => noise(0.7, 900, 0.5),
  whee: () => [500, 1100, 620].forEach((f, i) => tone(f, { at: i * 0.5, length: 0.55, volume: 0.1, type: "triangle", slideTo: [1100, 620, 1300][i] })),
  launch: () => [180, 260, 380, 560].forEach((f, i) => tone(f, { at: i * 0.09, length: 0.25, volume: 0.18, type: "triangle", slideTo: f * 1.5 })),
  rocket: () => { noise(2.4, 700, 1, "lowpass"); tone(160, { length: 2, volume: 0.14, type: "sawtooth", slideTo: 900 }); },
  ufo: () => Array.from({ length: 12 }).forEach((_, i) => tone(i % 2 ? 620 : 880, { at: i * 0.24, length: 0.26, volume: 0.1, slideTo: i % 2 ? 880 : 620 })),
  // Logan's. All kept quiet, as he's about all evening.
  woof: () => [0, 0.3].forEach(at => {
    tone(210, { at, length: 0.17, volume: 0.2, type: "sawtooth", slideTo: 95 });
    tone(430, { at, length: 0.1, volume: 0.09, type: "square", slideTo: 170 });
  }),
  ballBounce: () => tone(300, { length: 0.09, volume: 0.1, type: "triangle", slideTo: 130 }),
  squeak: () => [0, 0.17].forEach(at => tone(950, { at, length: 0.13, volume: 0.05, type: "triangle", slideTo: 1500 })),
  snore: () => tone(62, { length: 1.1, volume: 0.09, type: "sawtooth", slideTo: 88 }),
  scamper: () => [0, 0.07, 0.17, 0.24, 0.34, 0.41, 0.51, 0.58].forEach(at => tone(720, { at, length: 0.03, volume: 0.035, type: "triangle", slideTo: 320 })),
  hop: () => tone(330, { length: 0.16, volume: 0.07, type: "triangle", slideTo: 760 }),
  thump: () => [0, 0.16, 0.32, 0.48].forEach(at => tone(105, { at, length: 0.07, volume: 0.13, type: "triangle", slideTo: 60 })),
  pant: () => [0, 0.27, 0.54, 0.81].forEach((at, i) => tone(i % 2 ? 260 : 330, { at, length: 0.11, volume: 0.035, type: "triangle", slideTo: i % 2 ? 210 : 390 })),
  digging: () => [0, 0.1, 0.2, 0.32, 0.42, 0.52].forEach(at => tone(210, { at, length: 0.06, volume: 0.06, type: "sawtooth", slideTo: 90 })),
  slurp: () => tone(380, { length: 0.24, volume: 0.07, type: "triangle", slideTo: 1250 }),
  howl: () => { tone(290, { length: 0.5, volume: 0.09, type: "triangle", slideTo: 560 }); tone(560, { at: 0.42, length: 1.3, volume: 0.1, type: "triangle", slideTo: 430 }); },
  sneeze: () => { noise(0.28, 2600, 0.35); tone(620, { length: 0.2, volume: 0.09, type: "triangle", slideTo: 190 }); },
  boing: () => [0, 0.22, 0.4, 0.54].forEach((at, i) => tone(170 + i * 40, { at, length: 0.24, volume: 0.24 - i * 0.04, type: "triangle", slideTo: 480 + i * 60 })),
  wrong: () => [311, 294, 277, 262].forEach((f, i) => tone(f, { at: i * 0.32, length: i === 3 ? 1.1 : 0.32, volume: 0.12, type: "sawtooth", slideTo: i === 3 ? 233 : f })),
  warning: () => [0, 0.3, 0.6].forEach(at => tone(740, { at, length: 0.18, volume: 0.1, type: "square" })),
  rewind: () => [900, 1300, 1000, 1500].forEach((f, i) => tone(f, { at: i * 0.11, length: 0.12, volume: 0.09, type: "sawtooth", slideTo: f * 0.5 })),
  creak: () => tone(190, { length: 1.1, volume: 0.1, type: "sawtooth", slideTo: 330 }),
  glass: () => noise(0.5, 5000, 0.3),
  crackle: () => noise(0.45, 2600, 0.25),
  // The laboratory's.
  zap: () => { [0, 0.09, 0.2, 0.27, 0.42].forEach(at => tone(90 + at * 300, { at, length: 0.1, volume: 0.14, type: "sawtooth", slideTo: 1900 })); noise(0.6, 3800, 0.3); },
  thunder: () => { noise(2.6, 130, 1.5, "lowpass"); tone(48, { length: 2.2, volume: 0.4, slideTo: 28 }); },
  bubble: () => [0, 0.13, 0.22, 0.37, 0.46].forEach((at, i) => tone(240 + i * 55, { at, length: 0.12, volume: 0.13, slideTo: 620 + i * 90 })),
  powerUp: () => { tone(60, { length: 1.7, volume: 0.16, type: "sawtooth", slideTo: 760 }); noise(0.5, 3200, 0.2); },
  // The paper theatre's.
  lever: () => { tone(110, { length: 0.25, volume: 0.3, type: "triangle", slideTo: 60 }); Array.from({ length: 9 }).forEach((_, i) => tone(900 - i % 2 * 180, { at: 0.12 + i * 0.09, length: 0.04, volume: 0.07, type: "square" })); },
  unfold: () => { noise(0.35, 2200, 0.35); tone(220, { at: 0.05, length: 0.4, volume: 0.16, type: "triangle", slideTo: 880 }); },
  ding: () => [1568, 2349].forEach((f, i) => tone(f, { length: 1.3 - i * 0.4, volume: 0.12 / (i + 1) })),
  dab: () => tone(240, { length: 0.1, volume: 0.16, type: "triangle", slideTo: 120 }),
  // The harbour's.
  foghorn: () => [73, 98, 147].forEach((f, i) => tone(f, { length: 2.4, volume: 0.17 / (i + 1), type: "sawtooth", slideTo: f * 0.94 })),
  seagull: () => [0, 0.32, 0.6].forEach(at => tone(1250, { at, length: 0.26, volume: 0.05, type: "sawtooth", slideTo: 760 })),
  crane: () => { tone(82, { length: 1, volume: 0.09, type: "sawtooth", slideTo: 104 }); Array.from({ length: 6 }).forEach((_, i) => tone(420, { at: i * 0.15, length: 0.04, volume: 0.05, type: "square" })); },
  splash: () => { noise(1.3, 750, 1.3, "lowpass"); noise(0.8, 2400, 0.35); tone(150, { length: 0.5, volume: 0.35, slideTo: 40 }); },
  toll: () => [147, 294, 349].forEach((f, i) => tone(f, { length: 2.6 - i * 0.5, volume: 0.14 / (i + 1) })),
  horn: () => [87, 110].forEach(f => tone(f, { length: 1.3, volume: 0.1, type: "sawtooth" })),
  gong: () => [92, 139, 221, 303].forEach((f, i) => tone(f, { length: 3.2 - i * 0.5, volume: 0.17 / (i + 1) })),
  heartbeat: () => [0, 0.28].forEach(at => tone(62, { at, length: 0.3, volume: 0.7, slideTo: 38 })),
  powerDown: () => tone(420, { length: 1.8, volume: 0.2, type: "sawtooth", slideTo: 28 }),
  phone: () => [0, 0.45].forEach(at => [0, 0.06, 0.12, 0.18, 0.24, 0.3].forEach((t, i) => tone(i % 2 ? 1180 : 950, { at: at + t, length: 0.08, volume: 0.16, type: "square" }))),
  buzzer: () => [98, 104].forEach(f => tone(f, { length: 0.9, volume: 0.22, type: "sawtooth" })),
  drumroll: () => roll(1.5),
  longroll: () => {
    roll(5.9);
    tone(55, { length: 5.9, volume: 0.16, type: "sawtooth", slideTo: 220 });
  },
  slam: () => {
    tone(95, { length: 0.9, volume: 0.9, slideTo: 28 });
    noise(0.5, 500, 0.9, "lowpass");
  },
  knock: () => tone(140, { length: 0.25, volume: 0.5, type: "triangle", slideTo: 60 }),
  tick: () => tone(1400, { length: 0.05, volume: 0.09, type: "square" }),
  pop: () => tone(300, { length: 0.13, volume: 0.28, slideTo: 900 }),
  snap: () => { noise(0.07, 3000, 0.7); setTimeout(() => noise(0.09, 1800, 0.5), 90); },
  fanfare: () => [523, 659, 784, 1047].forEach((f, i) => { tone(f, { at: i * 0.09, length: i === 3 ? 0.8 : 0.16, volume: 0.09, type: "sawtooth" }); tone(f / 2, { at: i * 0.09, length: i === 3 ? 0.8 : 0.16, volume: 0.12, type: "triangle" }); }),
  reveal: () => [147, 175, 220, 294, 415].forEach((f, i) => tone(f, { at: i * 0.11, length: 1.7 - i * 0.2, volume: 0.1, type: "sawtooth" })),
  curtain: () => { noise(0.8, 500, 0.9, "lowpass"); [523, 659, 784, 1047, 1319].forEach((f, i) => tone(f, { at: 0.5 + i * 0.06, length: 0.9, volume: 0.07, type: "triangle" })); }
};

/** How many recordings there are, so it isn't the same one every time, and how loud. Layered ones play on top of the made-up sound. */
const RECORDINGS = {
  crash: { takes: 3, volume: 0.6 }, slam: { takes: 3, volume: 0.6, layered: true }, splat: { takes: 2, volume: 0.6 }, creak: { takes: 3, volume: 0.45 },
  rocket: { takes: 1, volume: 0.45 }, ufo: { takes: 1, volume: 0.4 }, tick: { takes: 1, volume: 0.35 }, pop: { takes: 2, volume: 0.4 }, gallop: { takes: 6, volume: 0.3 },
  crackle: { takes: 3, volume: 0.25 }, glass: { takes: 2, volume: 0.5 }, curtain: { takes: 1, volume: 0.5, layered: true }, knock: { takes: 3, volume: 0.55 },
  fanfare: { takes: 1, volume: 0.45 }, jingle: { takes: 1, volume: 0.45 }, relief: { takes: 1, volume: 0.45 }, wrong: { takes: 1, volume: 0.4 }
};
const clips = new Map();

export function loadRecordings() {
  for (const [name, { takes }] of Object.entries(RECORDINGS)) {
    for (let take = 1; take <= takes; take++) {
      // Decoding works before the browser allows sound. If one won't load, the made-up sound plays instead.
      fetch(`/sounds/${name}${take}.ogg`).then(r => r.arrayBuffer()).then(data => new OfflineAudioContext(1, 1, 48000).decodeAudioData(data))
        .then(clip => clips.set(name, [...clips.get(name) ?? [], clip])).catch(() => {});
    }
  }
}

function playRecording(name) {
  const takes = clips.get(name);
  const source = audio.createBufferSource();
  const gain = audio.createGain();
  source.buffer = takes[Math.floor(Math.random() * takes.length)];
  gain.gain.value = RECORDINGS[name].volume;
  source.connect(gain).connect(master);
  source.start();
}

export function play(name, delaySeconds = 0) {
  setTimeout(() => {
    if (audio?.state === "running") {
      if (clips.has(name)) {
        playRecording(name);
      }
      if (!clips.has(name) || RECORDINGS[name].layered) {
        EFFECTS[name]?.();
      }
    }
  }, delaySeconds * 1000);
}

/** A low, uneasy hum under the night, the ghosts and the votes. */
export function setDrone(on) {
  if (audio?.state !== "running" || on === Boolean(drone)) {
    return;
  }
  if (on) {
    const gain = audio.createGain();
    gain.gain.setValueAtTime(0.0001, audio.currentTime);
    gain.gain.exponentialRampToValueAtTime(0.09, audio.currentTime + 3);
    gain.connect(master);
    const voices = [55, 55.6, 82.4].map(f => {
      const voice = audio.createOscillator();
      voice.type = "triangle";
      voice.frequency.value = f;
      voice.connect(gain);
      voice.start();
      return voice;
    });
    drone = { gain, voices };
  } else {
    drone.gain.gain.setTargetAtTime(0.0001, audio.currentTime, 0.6);
    drone.voices.forEach(v => v.stop(audio.currentTime + 3));
    drone = null;
  }
}

/** Where the band plugs in. Null until the browser allows sound. */
export const speakers = () => audio?.state === "running" ? { audio, master } : null;
