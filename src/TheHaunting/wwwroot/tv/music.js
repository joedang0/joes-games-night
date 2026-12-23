import { speakers } from "./sound.js";

/**
 * The band. Every tune is written out here and played by the browser, so there's no music to license or load.
 *
 * Tunes are in 16-step phrases, two bars each. Numbers are steps of the scale, "-" holds the note and "." is a rest.
 * Each tune plays its phrases in the order a, b, a, c, over one chord per bar.
 */
const MAJOR = [0, 2, 4, 5, 7, 9, 11];
const MINOR = [0, 2, 3, 5, 7, 8, 10];
const SPOOKY = [0, 2, 3, 5, 7, 8, 11];
const BLUES = [0, 3, 5, 6, 7, 10, 11];

const TUNES = {
  // A smart hotel lounge, with somebody showing off on the vibraphone.
  menu: { bpm: 120, key: 60, scale: MAJOR, lead: "triangle", swing: 0.22, chords: [0, 5, 1, 4, 2, 5, 1, 4], bass: "walk", drums: ["x..x..x.", "..x...x.", "x.xxx.xx"],
    a: "4 . 6 7 . 6 4 . 5 . 4 2 . 1 - .", b: "3 . 5 7 . 8 - . 6 . 5 3 1 - - .", c: "9 - 8 7 . 5 . 4 3 . 1 . 0 - - ." },
  // The same hotel, after a murder.
  "menu-broadcast": { bpm: 104, key: 57, scale: SPOOKY, lead: "triangle", swing: 0.26, chords: [0, 0, 3, 3, 5, 4, 0, 4], bass: "walk", drums: ["x.....x.", "..x...x.", "x.xxx.xx"],
    a: "0 . 2 4 . 6 7 . 6 . 4 . 2 - . .", b: "5 . 7 5 . 3 - . 4 . 6 4 . 1 - .", c: "9 . 8 7 . 6 . 4 6 . 1 . 0 - - ." },
  // Hooves, hats and a lost sense of dignity.
  "menu-derby": { bpm: 150, key: 62, scale: MAJOR, lead: "square", chords: [0, 0, 3, 4, 0, 5, 4, 0], bass: "oompah", drums: ["x.x.x.xx", "..x...x.", "xxxxxxxx"],
    a: "0 0 0 2 4 - 2 4 7 - 4 2 0 - . .", b: "3 3 3 5 7 - 5 3 6 - 4 2 1 - . .", c: "7 7 6 5 4 4 3 2 1 3 6 4 0 - . 0" },
  // Someone tiptoeing round a gallery in very shiny shoes.
  "menu-museum": { bpm: 96, key: 62, scale: MAJOR, lead: "triangle", chords: [0, 4, 5, 2, 3, 0, 3, 4], bass: "walk", drums: ["x...x...", "......x.", "x.x.x.x."],
    a: "7 6 5 4 3 2 3 4 5 - 4 2 4 - . .", b: "5 4 3 2 1 0 1 2 3 - 5 4 4 - . .", c: "9 8 7 6 5 7 6 5 4 5 6 4 7 - . ." },
  // A harpsichord, wound up five hundred years ago and still going.
  museum: { bpm: 88, key: 57, scale: SPOOKY, lead: "sawtooth", chords: [0, 3, 6, 2, 5, 3, 4, 0], bass: "walk", drums: ["x.......", "........", "..x...x."],
    a: "7 4 2 4 7 4 3 5 8 6 4 6 9 - 8 .", b: "7 5 4 2 5 4 3 1 4 2 1 -1 0 - . .", c: "4 5 6 7 8 6 7 8 9 7 5 4 7 - . ." },
  // An end-of-the-pier organ.
  pier: { bpm: 152, key: 60, scale: MAJOR, lead: "square", chords: [0, 0, 4, 0, 3, 0, 4, 0], bass: "oompah", drums: ["x...x...", "..x...x.", "x.x.x.x."],
    a: "4 - 2 4 7 - 4 - 6 5 4 5 6 - . .", b: "5 - 3 5 8 - 5 - 7 6 4 2 0 - . .", c: "8 7 6 5 4 3 2 1 0 - 4 - 0 - . ." },
  // A seventies police chase.
  carpark: { bpm: 126, key: 57, scale: MINOR, lead: "sawtooth", chords: [0, 0, 5, 6, 0, 0, 3, 4], bass: "funk", drums: ["x..x..x.", "..x...x.", "xxxxxxxx"],
    a: "0 . 0 2 . 4 . 3 . 2 0 . -1 - 0 .", b: "4 . 4 6 . 7 . 6 . 4 3 . 2 - . .", c: "7 - 6 - 4 - 3 4 . 2 . 0 . . 0 0" },
  // Oompah, with yodelling.
  alps: { bpm: 144, key: 62, scale: MAJOR, lead: "triangle", chords: [0, 0, 4, 4, 0, 3, 4, 0], bass: "oompah", drums: ["x...x...", "..x...x.", "..x...x."],
    a: "0 2 4 7 4 7 4 - 0 2 4 9 7 - . .", b: "1 3 4 8 4 8 4 - 6 4 3 1 0 - . .", c: "7 4 9 4 7 4 2 - 4 1 3 1 0 - . ." },
  // Hot and heavy, for a mountain of pudding.
  volcano: { bpm: 132, key: 53, scale: MINOR, lead: "square", chords: [0, 0, 6, 0, 5, 6, 0, 0], bass: "mambo", drums: ["x..x..x.", "...x..x.", "x.xxx.xx"],
    a: "4 4 . 5 . 4 . 2 4 - . 2 0 - . .", b: "7 7 . 6 . 4 . 6 7 - . 6 4 - . .", c: "9 . 8 . 7 . 6 . 4 3 2 1 0 - . ." },
  // Tiptoeing past a cat.
  kitchen: { bpm: 138, key: 60, scale: MAJOR, lead: "triangle", swing: 0.3, chords: [0, 5, 1, 4, 0, 5, 1, 4], bass: "walk", drums: ["x...x...", "..x...x.", "x.xxx.xx"],
    a: "4 . 2 . 0 . 2 . 4 5 4 . 2 . . .", b: "3 . 1 . -1 . 1 . 3 4 3 . 1 . . .", c: "7 . 6 5 4 . 3 2 1 . 4 . 0 . . 0" },
  // Bleeps from outer space.
  moon: { bpm: 128, key: 57, scale: MINOR, lead: "sawtooth", chords: [0, 5, 2, 6, 0, 5, 3, 4], bass: "pulse", drums: ["x...x...", "..x...x.", "..x...x."],
    a: "0 4 7 4 0 4 7 4 -2 2 5 2 -2 2 5 2", b: "7 - - 6 4 - - - 5 - - 4 2 - - -", c: "9 - 7 - 6 - 4 - 7 6 4 2 4 - - ." },
  // An organ that nobody is playing.
  haunted: { bpm: 120, key: 57, scale: SPOOKY, lead: "square", swing: 0.18, chords: [0, 0, 3, 4, 0, 5, 4, 0], bass: "oompah", drums: ["x...x...", "..x...x.", "....x..."],
    a: "0 - 2 4 7 - 6 - 7 - 4 2 0 - . .", b: "3 - 5 7 9 - 8 - 6 - 4 6 7 - . .", c: "7 6 7 6 5 4 5 4 3 2 1 -1 0 - . ." },
  // Surf's up, in a leisure centre.
  splash: { bpm: 164, key: 64, scale: MAJOR, lead: "sawtooth", chords: [0, 5, 3, 4, 0, 5, 3, 4], bass: "pulse", drums: ["x.x.x...", "..x...xx", "xxxxxxxx"],
    a: "4 4 4 2 0 - 2 - 5 5 5 4 2 - . .", b: "3 3 3 5 7 - 5 - 6 6 4 6 8 - . .", c: "9 - 7 - 5 - 4 - 6 5 4 3 4 - . ." },
  // What plays while you look for the eggs.
  market: { bpm: 118, key: 65, scale: MAJOR, lead: "sine", swing: 0.12, chords: [0, 0, 1, 4, 2, 5, 1, 4], bass: "mambo", drums: ["x..xx..x", "..x..x..", "x.x.x.x."],
    a: "4 - . 6 - . 4 - 2 - . 4 1 - - .", b: "3 - . 5 - . 3 - 1 - . 3 4 - - .", c: "8 - 7 - 6 5 4 - 3 - 1 - 0 - - ." },
  // Squelchy.
  body: { bpm: 112, key: 50, scale: BLUES, lead: "sawtooth", swing: 0.22, chords: [0, 0, 0, 0, 2, 2, 4, 0], bass: "funk", drums: ["x..x.x..", "..x...x.", "x.x.x.x."],
    a: "7 . 9 7 . 5 . 7 . . 4 5 3 . 0 .", b: "7 . 9 10 . 9 . 7 . 5 4 3 0 - . .", c: "14 - 12 - 11 - 9 7 . 5 . 3 0 - . ." }
};

/** The order the bass plays the chord in, one entry for each half beat. */
const BASS = { oompah: "0...4...", funk: "0.07..0.", mambo: "0..4..7.", walk: "0.2.4.5.", pulse: "00000000" };
const PLAN = ["a", "b", "a", "c"];

/** What changes as a race goes on, and for the menu. */
const MOODS = {
  menu: { speed: 1, shift: 0, drums: true, loud: 0.6 },
  lineup: { speed: 0.82, shift: 0, drums: false, loud: 0.6 },
  race: { speed: 1, shift: 0, drums: true, loud: 0.8 },
  final: { speed: 1.22, shift: 2, drums: true, loud: 1 },
  replay: { speed: 0.5, shift: -12, drums: false, loud: 0.9 },
  gallery: { speed: 1, shift: 0, drums: true, loud: 0.45 },
  hush: { speed: 0.55, shift: -12, drums: false, loud: 0.6 },
  result: { speed: 1.05, shift: 0, drums: true, loud: 1 }
};

const phrases = new Map();
function phrase(text) {
  if (!phrases.has(text)) {
    const steps = text.split(" ");
    phrases.set(text, steps.map((step, i) => {
      let held = 1;
      while (steps[i + held] === "-") {
        held++;
      }
      return step === "." || step === "-" ? null : { degree: Number(step), held };
    }));
  }
  return phrases.get(text);
}

const pitch = (tune, degree, shift = 0) => {
  const size = tune.scale.length;
  const octave = Math.floor(degree / size);
  return 440 * 2 ** ((tune.key + shift + octave * 12 + tune.scale[degree - octave * size] - 69) / 12);
};

/** Plays one half beat into any audio context. Separate from the clock so it can be checked without speakers. */
export function playStep(audio, out, trackId, mood, step, at) {
  const tune = TUNES[trackId];
  const { shift, drums, loud, speed } = MOODS[mood];
  const length = 30 / (tune.bpm * speed);
  const bar = Math.floor(step / 8) % 8;
  const place = step % 8;
  const chord = tune.chords[bar];

  function note(frequency, volume, seconds, type, { cut = 2400, start = at, slide = 1 } = {}) {
    const voice = audio.createOscillator();
    const gain = audio.createGain();
    const filter = audio.createBiquadFilter();
    voice.type = type;
    voice.frequency.setValueAtTime(frequency, start);
    if (slide !== 1) {
      voice.frequency.exponentialRampToValueAtTime(frequency * slide, start + seconds);
    }
    filter.type = "lowpass";
    filter.frequency.value = cut;
    gain.gain.setValueAtTime(0.0001, start);
    gain.gain.exponentialRampToValueAtTime(volume * loud, start + 0.012);
    gain.gain.exponentialRampToValueAtTime(0.0001, start + seconds);
    voice.connect(filter).connect(gain).connect(out);
    voice.start(start);
    voice.stop(start + seconds + 0.02);
  }

  const tuneNote = phrase(tune[PLAN[Math.floor(step / 16) % 4]])[step % 16];
  if (tuneNote) {
    const soft = { square: 0.09, sawtooth: 0.09, triangle: 0.2, sine: 0.2 }[tune.lead];
    // Every other time round, the tune goes up an octave.
    const up = Math.floor(step / 64) % 2 ? 12 : 0;
    note(pitch(tune, tuneNote.degree, shift + up), soft, length * tuneNote.held * 0.95 + 0.05, tune.lead);
  }
  const low = BASS[tune.bass][place];
  if (low !== ".") {
    note(pitch(tune, chord + Number(low), shift - 24), 0.26, length * 1.6, "triangle", { cut: 900 });
  }
  if (tune.bass === "oompah" ? place === 2 || place === 6 : place === 3 || place === 6) {
    [0, 2, 4].forEach(n => note(pitch(tune, chord + n, shift - 12), 0.045, length * 0.9, "square", { cut: 1500 }));
  }
  if (drums) {
    const [kick, snare, hat] = tune.drums;
    if (kick[place] === "x") {
      note(130, 0.4, 0.16, "sine", { slide: 0.33 });
    }
    if (snare[place] === "x") {
      hiss(audio, out, at, 0.13, 1500, 0.16 * loud);
    }
    if (hat[place] === "x") {
      hiss(audio, out, at, 0.04, 7000, 0.07 * loud);
    }
  }
}

const hisses = new WeakMap();
function hiss(audio, out, at, seconds, frequency, volume) {
  if (!hisses.has(audio)) {
    const buffer = audio.createBuffer(1, audio.sampleRate * 0.2, audio.sampleRate);
    buffer.getChannelData(0).forEach((_, i, samples) => { samples[i] = Math.random() * 2 - 1; });
    hisses.set(audio, buffer);
  }
  const source = audio.createBufferSource();
  const filter = audio.createBiquadFilter();
  const gain = audio.createGain();
  source.buffer = hisses.get(audio);
  filter.type = "highpass";
  filter.frequency.value = frequency;
  gain.gain.setValueAtTime(volume, at);
  gain.gain.exponentialRampToValueAtTime(0.0001, at + seconds);
  source.connect(filter).connect(gain).connect(out);
  source.start(at, 0, seconds);
}

export const stepSeconds = (trackId, mood) => 30 / (TUNES[trackId].bpm * MOODS[mood].speed);

const AHEAD = 0.3;
let playing = null;
let band = null;
let step = 0;
let nextAt = 0;

/** Starts, changes or stops the music. A new mood carries on from the same place in the tune. */
export function setMusic(trackId, mood) {
  if (playing?.trackId !== trackId) {
    step = 0;
  }
  playing = trackId ? { trackId, mood } : null;
}

setInterval(() => {
  const out = speakers();
  if (!playing || !out) {
    // Cut off anything already on its way.
    band?.disconnect();
    band = null;
    return;
  }
  const { audio, master } = out;
  if (!band) {
    band = audio.createGain();
    band.gain.value = 0.55;
    band.connect(master);
  }
  if (nextAt < audio.currentTime) {
    nextAt = audio.currentTime + 0.05;
  }
  while (nextAt < audio.currentTime + AHEAD) {
    const length = stepSeconds(playing.trackId, playing.mood);
    const late = step % 2 ? length * (TUNES[playing.trackId].swing ?? 0) : 0;
    playStep(audio, band, playing.trackId, playing.mood, step, nextAt + late);
    nextAt += length;
    step++;
  }
}, 60);
