import { speakers } from "./sound.js";

/** The band. Each tune is a file in /music, credited in /music/CREDITS.txt. Only the TV plays them. */
const LOUDNESS = 1.2;
const FADE_SECONDS = 0.7;
const PLAYED_ONCE = ["titles"];

/** What changes as a race goes on, how far the music drops under people talking, and so on. Cut takes the brightness off, as if it's in the next room. */
const MOODS = {
  menu: { speed: 1, loud: 0.7 },
  lineup: { speed: 1, loud: 0.45, cut: 1600 },
  race: { speed: 1, loud: 0.8 },
  final: { speed: 1.15, loud: 1 },
  replay: { speed: 0.6, loud: 0.8 },
  gallery: { speed: 1, loud: 0.4 },
  talk: { speed: 1, loud: 0.22 },
  hush: { speed: 1, loud: 0.25, cut: 700 },
  result: { speed: 1, loud: 1 }
};

let wanted = null;
let playing = null;

/** Starts, changes or stops the music. A new mood, or stopping and starting the same tune, carries on from the same place. */
export function setMusic(trackId, mood) {
  if (wanted?.trackId === trackId && wanted.mood === mood || !wanted && !trackId) {
    return;
  }
  wanted = trackId ? { trackId, mood } : null;
  follow();
}

function start(trackId, { audio, master }) {
  const tune = new Audio(`/music/${trackId}.ogg`);
  const filter = audio.createBiquadFilter();
  const gain = audio.createGain();
  tune.loop = !PLAYED_ONCE.includes(trackId);
  // Speeding up should raise the pitch too, like a record.
  tune.preservesPitch = false;
  filter.type = "lowpass";
  filter.frequency.value = 20000;
  gain.gain.value = 0;
  audio.createMediaElementSource(tune).connect(filter).connect(gain).connect(master);
  return { trackId, tune, filter, gain, stopping: null };
}

function fadeOut(old, audio, isFinished) {
  old.gain.gain.cancelScheduledValues(audio.currentTime);
  old.gain.gain.setTargetAtTime(0, audio.currentTime, FADE_SECONDS / 4);
  clearTimeout(old.stopping);
  old.stopping = setTimeout(() => {
    old.tune.pause();
    if (isFinished) {
      old.gain.disconnect();
      old.tune.removeAttribute("src");
      old.tune.load();
    }
  }, FADE_SECONDS * 1000);
}

function follow() {
  const out = speakers();
  if (!out) {
    return;
  }
  const { audio } = out;
  if (!wanted) {
    if (playing && !playing.stopping) {
      fadeOut(playing, audio, false);
    }
    return;
  }
  if (playing?.trackId !== wanted.trackId) {
    if (playing) {
      fadeOut(playing, audio, true);
    }
    playing = start(wanted.trackId, out);
  }
  clearTimeout(playing.stopping);
  playing.stopping = null;
  const { speed, loud, cut = 20000 } = MOODS[wanted.mood];
  playing.tune.playbackRate = speed;
  playing.gain.gain.cancelScheduledValues(audio.currentTime);
  playing.gain.gain.setTargetAtTime(loud * LOUDNESS, audio.currentTime, FADE_SECONDS / 3);
  playing.filter.frequency.setTargetAtTime(cut, audio.currentTime, FADE_SECONDS / 3);
  if (playing.tune.paused && !playing.tune.ended) {
    playing.tune.play().catch(() => {});
  }
}

// The browser may not allow sound until somebody touches the page, so keep trying.
setInterval(() => {
  if (wanted && (!playing || playing.trackId !== wanted.trackId || playing.tune.paused && !playing.tune.ended)) {
    follow();
  }
}, 500);
