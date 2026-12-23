import { h, clock } from "/shared/common.js";
import { play } from "/tv/sound.js";
import { setMusic } from "/tv/music.js";
import { confetti, glide, pop } from "/shared/motion.js";
import { rider, SILKS } from "./riders.js";
import { createScene } from "./scene.js";

/** The crash is shown again, slowly, before the winners get their moment. */
const REPLAY = { seconds: 6.5, speed: 0.42, before: 0.7 };
/** The track gets a proper look before the race card slides in. */
const TRACK_SECONDS = 9;
/** How far round the leader is when the music speeds up. */
const HOME_STRAIGHT = 0.8;

/** Draws the derby over the top of the normal TV page. Call update with every view, and stop when it's over. */
export function createDerby(root) {
  let view = null;
  let received = 0;
  let content = "";
  let scene = null;
  let overlay = null;
  let loadedRace = null;
  let frame = null;
  let shownPhase = "";
  let shownPanel = "";
  let shownElapsed = null;
  let phaseBegan = 0;
  let replaying = false;
  let lastDraw = 0;
  let slowFrames = 0;

  function update(newView) {
    view = newView;
    received = performance.now();
    root.hidden = false;
    scene ??= createScene();
    const phase = `${view.phase}:${view.raceNumber}`;
    if (phase !== shownPhase) {
      play(view.phase === "LineUp" ? "bugle" : view.phase === "Result" ? "cheer" : "bell");
      phaseBegan = performance.now();
      shownPhase = phase;
      shownElapsed = null;
    }
    root.dataset.phase = view.phase;
    // Phones coming and going shouldn't restart anything that's moving.
    const newContent = JSON.stringify({ ...view, timing: null, race: null, hostPin: null, volume: null, musicOff: null });
    if (newContent !== content) {
      const race = `${view.raceNumber}${view.track.id}`;
      if (loadedRace !== race) {
        loadedRace = race;
        root.replaceChildren(scene.canvas);
        const started = view;
        // Name tags are drawn with the page's fonts, so those have to be ready first.
        document.fonts.load("20px Righteous").finally(() => {
          if (view && loadedRace === race) {
            scene.load(started);
            overlay = createOverlay(started);
            content = "";
            update(view);
          }
        });
        return;
      }
      if (!overlay) {
        return;
      }
      content = newContent;
      scene.refresh(view.runners);
      showPanels();
    }
    frame ??= requestAnimationFrame(draw);
  }

  function showPanels() {
    const age = (performance.now() - phaseBegan) / 1000;
    // Somebody changing their hat mustn't replay the big entrances.
    const key = `${shownPhase}${replaying}`;
    const isFresh = key !== shownPanel;
    shownPanel = key;
    if (!isFresh && view.phase === "Race") {
      return;
    }
    const panel = replaying ? [h("div", { class: "bars" }), h("div", { class: "replay" }, h("b", {}, "Replay"), h("span", {}, "Because it was funny"))] : PANELS[view.phase]?.(view, age, isFresh);
    root.replaceChildren(...[scene.canvas, view.phase === "Race" && overlay.element, panel, !replaying && coach(view)].flat().filter(Boolean));
  }

  function stop() {
    if (view) {
      cancelAnimationFrame(frame);
      setMusic(null);
      root.hidden = true;
      root.replaceChildren();
      scene?.clear();
      view = overlay = loadedRace = frame = null;
      content = shownPhase = shownPanel = "";
    }
  }

  // ---------- The race ----------

  /** The server's clock, smoothed so a late message never makes the riders jump. */
  function elapsedNow(delta) {
    const { timing } = view;
    const actual = timing.elapsed + (timing.isPaused ? 0 : (performance.now() - received) / 1000);
    if (shownElapsed === null || Math.abs(actual - shownElapsed) > 0.6) {
      shownElapsed = actual;
    } else if (!timing.isPaused) {
      shownElapsed = Math.max(shownElapsed, shownElapsed + delta + (actual - shownElapsed - delta) * 0.06);
    }
    return shownElapsed;
  }

  function raceTime(delta) {
    const { race, timing } = view;
    const elapsed = elapsedNow(delta);
    const end = (race.tracks[0].length - 1) * race.tickSeconds;
    if (view.phase === "Result") {
      const isReplay = race.replay && elapsed < REPLAY.seconds;
      return isReplay ? { time: Math.max(0, race.replay.from - REPLAY.before) + elapsed * REPLAY.speed, toStart: 0, isSlow: true, isReplay } : { time: end, toStart: 0 };
    }
    const time = Math.max(0, elapsed - timing.countdown);
    const slow = Math.max(0, time - race.winningTime + timing.slowMotionLead);
    const played = Math.min(slow * timing.slowMotionRate, timing.slowMotionLength);
    return {
      time: Math.min(end, time - slow + played + Math.max(0, slow - timing.slowMotionLength / timing.slowMotionRate)),
      toStart: timing.countdown - elapsed,
      isSlow: slow > 0 && played < timing.slowMotionLength
    };
  }

  function draw(now) {
    frame = requestAnimationFrame(draw);
    if (!overlay) {
      return;
    }
    const delta = Math.min(0.1, Math.max(0.001, (now - lastDraw) / 1000));
    lastDraw = now;
    if (!document.hidden && delta < 0.1) {
      slowFrames = delta > 1 / 36 ? slowFrames + 1 : Math.max(0, slowFrames - 2);
      if (slowFrames > 40) {
        slowFrames = 0;
        scene.ease();
      }
    }
    const clock = now / 1000;
    const tune = mood => setMusic(view.paused || view.musicOff ? null : view.track.id, mood);
    if (!view.race) {
      tune("lineup");
      scene.draw({ positions: view.runners.map(() => 0), time: 0, clock, delta, mode: "flyover", moving: false, isSlow: false, incidents: [], winningTime: null, paused: view.paused });
      return;
    }
    const { race, phase } = view;
    const { time, toStart, isSlow = false, isReplay = false } = raceTime(delta);
    if (isReplay !== replaying) {
      replaying = isReplay;
      play(isReplay ? "rewind" : "bugle");
      showPanels();
    }
    const positions = race.tracks.map(track => along(track, time / race.tickSeconds));
    const isHomeStraight = Math.max(...positions) > view.courseLength * HOME_STRAIGHT;
    tune(isSlow ? "replay" : phase === "Result" || time >= race.winningTime ? "result" : toStart > 0 ? "lineup" : isHomeStraight ? "final" : "race");
    const state = {
      positions, time, toStart, clock, delta, isSlow, incidents: race.incidents, replay: race.replay, winningTime: race.winningTime, paused: view.paused, order: view.order,
      moving: (phase === "Race" && toStart <= 0 || isReplay) && !view.paused,
      mode: isReplay ? "replay" : phase === "Result" ? "result" : toStart > 0 ? "start" : "racing"
    };
    scene.draw(state);
    if (phase === "Race") {
      overlay.draw(state, view);
    }
  }

  return { update, stop };
}

/** A smooth curve through the positions, so nobody changes speed with a jolt. */
function along(track, place) {
  const last = track.length - 1;
  const i = Math.min(Math.floor(place), last - 1);
  const t = Math.min(1, place - i);
  const at = n => track[Math.min(last, Math.max(0, n))];
  const [a, b] = [at(i), at(i + 1)];
  // Never steeper than the steps either side, so nobody rolls backwards.
  const slope = (before, after) => Math.min((before + after) / 2, 3 * Math.min(before, after));
  const start = i === 0 ? b - a : slope(a - at(i - 1), b - a);
  const end = slope(b - a, i + 2 > last ? b - a : at(i + 2) - b);
  return a + (b - a) * (3 * t * t - 2 * t * t * t) + start * (t * t * t - 2 * t * t + t) + end * (t * t * t - t * t);
}

/** The running order and countdown on top of the race. */
function createOverlay(view) {
  const board = h("ol", { class: "leaders" });
  let heard = null;
  const starter = h("div", { class: "starter" });
  const flash = h("div", { class: "flash" });
  const element = h("div", { class: "track" }, board, starter, flash);
  const finishers = [];
  let boardOrder = "";
  let lastStep = 0;
  let lastCount = null;
  let finished = false;
  let section = -1;

  return {
    element,
    draw({ positions, time, toStart, moving, isSlow }, { race, courseLength, musicOff }) {
      positions.forEach((position, lane) => {
        if (position >= courseLength && !finishers.includes(lane)) {
          finishers.push(lane);
        }
      });
      // Joining halfway through shouldn't set off every noise so far at once.
      heard ??= time;
      for (const incident of race.incidents) {
        if (incident.from > heard && incident.from <= time) {
          play(INCIDENT_SOUNDS[incident.kind]);
        }
      }
      heard = time;
      const leader = view.course.findIndex(c => c.end > Math.max(...positions));
      if (leader !== section && moving) {
        section = leader;
        play(SECTION_SOUNDS[view.course[section]?.kind]);
      }
      const now = performance.now();
      if (now - lastStep > (isSlow ? 620 : 190)) {
        lastStep = now;
        // Hooves would only fight with the drums.
        if (moving && musicOff) {
          play("gallop");
        }
        // Once somebody has crossed the line their place is settled, whatever they do afterwards.
        const running = positions.map((_, i) => i).filter(i => !finishers.includes(i)).sort((a, b) => positions[b] - positions[a]);
        const order = [...finishers, ...running].slice(0, 5);
        if (order.join() !== boardOrder) {
          boardOrder = order.join();
          glide(board, () => board.replaceChildren(...order.map(i => h("li", { style: `--silk: ${SILKS[i]}`, "data-key": String(i) }, h("span", {}, view.runners[i].name)))));
        }
      }
      if (race.winningTime && time >= race.winningTime && !finished) {
        finished = true;
        flash.classList.add("go");
        play("crash");
        play("cheer");
        play("cheer", 1.4);
      }
      const count = toStart > 0 ? Math.ceil(toStart) : 0;
      if (count !== lastCount) {
        if (count === 0 && lastCount) {
          play("bell");
          play("cheer");
        } else if (count > 0 && count <= 3) {
          play("knock");
        }
        lastCount = count;
        starter.classList.toggle("words", count > 3);
        starter.textContent = count > 3 ? "Riders ready" : count > 0 ? count : "";
        if (count > 0 && count <= 3) {
          starter.animate([{ transform: "scale(2.6)", opacity: 0 }, { transform: "scale(1)", opacity: 1, offset: .25 }, { transform: "scale(.9)", opacity: 1, offset: .8 }, { transform: "scale(.5)", opacity: 0 }], { duration: 980, easing: "ease-out" });
        } else {
          pop(starter);
        }
      }
    }
  };
}

const INCIDENT_SOUNDS = { hit: "splat", trip: "slip", boost: "whoosh", geese: "honk", rocket: "rocket", banana: "slip", ufo: "ufo", gag: "boing", shortcut: "whoosh", deadend: "wrong" };
const SECTION_SOUNDS = { loop: "whee", corkscrew: "whee", helix: "whee", jump: "launch", drop: "whee", hazard: "warning" };

// ---------- Everything around the race ----------

const courseStrip = view => h("div", { class: "strip" }, view.course.map(s => h("span", { class: `k-${s.kind}`, style: `flex: ${s.end - s.start}` }, h("b", {}, s.name))));

const byId = (view, id) => view.runners.find(r => r.id === id);

const raceName = view => view.tutorial ? "Practice race" : `Race ${view.raceNumber}`;

/** What to do next, in the practice race. It goes once the riders are off, so the race stays clear. */
const coach = view => view.tutorial && h("p", { class: "coach" }, h("b", {}, "Practice"), h("span", {}, view.tutorial.tip));

const PANELS = {
  LineUp: (view, age, isFresh) => [
    age < TRACK_SECONDS && h("section", { class: `track-title ${isFresh || age < 1.5 ? "fresh" : ""}` }, h("p", {}, raceName(view)), h("h1", {}, view.track.name), h("p", {}, view.track.tagline)),
    h("section", { class: `sheet ${age < TRACK_SECONDS ? "later" : ""}`, style: `--at: ${TRACK_SECONDS - 0.4 - age}s; --clock: -${Math.round(performance.now() % 4200)}ms; animation-delay: var(--at)` },
      h("header", { class: "heading" }, h("div", {}, h("p", { class: "eyebrow" }, raceName(view)), h("h1", {}, view.track.name), h("p", {}, "First over the line wins."))),
      courseStrip(view),
      h("div", { class: `runners ${view.runners.length > 6 || view.tutorial ? "two" : ""}` }, view.runners.map((runner, lane) => h("div", { class: "entry", style: `--n: ${lane}; --silk: ${SILKS[lane % SILKS.length]}` },
        rider(runner, lane), h("div", {}, h("h2", {}, runner.name), h("p", {}, `on ${runner.mount}`), h("p", { class: "form" }, runner.form))))))
  ],
  Result: (view, age, isFresh) => [isFresh && confetti(36), h("section", { class: `result ${isFresh ? "fresh" : ""}` },
    h("h1", {}, view.photoFinish ? `Photo finish! ${byId(view, view.order[0]).name} wins!` : `${byId(view, view.order[0]).name} wins!`),
    h("div", { class: "awards" }, view.awards.map((a, n) => h("div", { style: `--n: ${n}` }, h("span", {}, a.title), h("b", {}, byId(view, a.runnerId).name)))))]
};
