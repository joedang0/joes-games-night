import { byId, h } from "/shared/common.js";
import { createCrowd, face, standings } from "/shared/crowd.js";
import { confetti, fadeAway, pop } from "/shared/motion.js";
import { play } from "/tv/sound.js";
import { setMusic } from "/tv/music.js";
import { cargo } from "./cargo.js";

/** Matches DropSeconds in the rules. */
const DROP_MS = 8000;
const PLUNGE_MS = 5200;
const HANG = "translateY(-8.5rem)";
const TILT = 12;

const waves = (name, colour) => {
  const holder = h("div", { class: `waves ${name}` });
  const one = `<svg viewBox="0 0 800 100" preserveAspectRatio="none"><path d="M0 22${Array.from({ length: 8 }, (_, i) => `Q${i * 100 + 50} ${i % 2 ? -2 : 46} ${i * 100 + 100} 22`).join("")}V100H0Z" fill="${colour}"/></svg>`;
  holder.innerHTML = one + one;
  return holder;
};
const drawn = (name, box, inside) => {
  const holder = h("div", { class: name });
  holder.innerHTML = `<svg viewBox="${box}" preserveAspectRatio="none">${inside}</svg>`;
  return holder;
};
const splash = side => drawn(`splash ${side}`, "0 0 200 120", `<path d="M10 120Q24 40 4 26Q48 44 58 82Q58 26 40 0Q84 26 96 70Q104 12 122 4Q120 42 134 80Q150 38 190 22Q170 60 188 120Z" fill="#bfe6f2"/><g fill="#eaf8fc"><circle cx="30" cy="20" r="6"/><circle cx="78" cy="8" r="5"/><circle cx="150" cy="16" r="7"/><circle cx="108" cy="44" r="5"/></g>`);

/** Somebody in a striped jersey and a sailor's hat. */
const sailor = (player, isCaptain = false) => h("div", { class: `sailor ${isCaptain ? "captain" : ""}`, "data-id": player.id }, h("div", { class: "jersey" }), face(player), h("div", { class: "hat" }));

/** A foggy harbour at night. Draws over the top of the normal TV page. Call update with every view, and stop when it's over. */
export function createOverloaded(root) {
  let view = null;
  let scene = "";
  let loadKey = "";
  let acts = [];
  let hasDropped = false;
  let party = null;
  const signs = ["left", "right"].map(side => h("div", { class: `load-sign ${side}` }));
  const cargoDeck = h("div", { class: "holds" });
  const crew = h("div", { class: "crew" });
  const ship = h("div", { class: "ship" }, drawn("hull", "0 0 640 130", `<path d="M0 6H640L596 118Q590 130 572 130H68Q50 130 44 118Z" fill="#7d2b2b"/><path d="M0 6H640L632 26H8Z" fill="#e9dcc0"/><path d="M22 62H618" stroke="#a43c37" stroke-width="5"/><g fill="#ffd27a" stroke="#4f1818" stroke-width="5"><circle cx="120" cy="84" r="13"/><circle cx="210" cy="84" r="13"/><circle cx="430" cy="84" r="13"/><circle cx="520" cy="84" r="13"/></g><path d="M0 0H640V9H0Z" fill="#a5703f"/>`),
    h("b", { class: "ship-name" }, "Wobbly Bottom"), h("div", { class: "funnel" }), cargoDeck, crew);
  const water = h("div", { class: "swimmers" });
  const splashes = { left: splash("left"), right: splash("right") };
  const banner = h("div", { class: "banner" });
  const panel = h("div", { class: "notice" });
  const guests = h("div", { class: "guests" });
  const dog = h("div", { class: "dock-dog", "aria-hidden": "true" }, h("i", {}));
  const coach = h("p", { class: "coach" });
  const crowd = createCrowd(guests);
  const harbour = h("div", { class: "harbour", "aria-hidden": "true" },
    h("div", { class: "stars" }), h("div", { class: "moon" }), h("div", { class: "town" }),
    drawn("cranes", "0 0 952 400", `<g fill="none" stroke="#0c1624" stroke-width="9"><path d="M70 400V40L250 62M70 40L20 120M70 90L170 52M52 400L70 200L88 400"/><path d="M882 400V40L702 62M882 40L932 120M882 90L782 52M864 400L882 200L900 400"/></g>`),
    h("div", { class: "beam" }), waves("back", "#24506d"), h("div", { class: "fog" }));

  function update(newView) {
    const isNew = !view;
    view = newView;
    if (isNew) {
      root.hidden = false;
      root.replaceChildren(harbour, ship, splashes.left, splashes.right, waves("front", "#1b4059"), water, h("div", { class: "fog low" }), ...signs, banner, panel, h("div", { class: "quay" }), dog, guests, coach);
    }
    root.dataset.phase = view.phase;
    root.classList.toggle("settled", view.isSettled);
    root.classList.toggle("logans", view.isLogans);
    root.classList.toggle("coached", Boolean(view.tutorial?.tip));
    coach.hidden = !view.tutorial?.tip;
    coach.replaceChildren(...view.tutorial?.tip ? [h("b", {}, "Practice"), h("span", {}, view.tutorial.tip)] : []);
    crowd.update(view.players, markGuest);
    drawLoads();
    if (view.phase === "Drop") {
      if (!hasDropped) {
        hasDropped = true;
        drop();
      }
      acts.forEach(act => { if (act.playState !== "finished") { view.paused ? act.pause() : act.play(); } });
      if (view.isSettled) {
        acts.forEach(act => act.finish());
      }
    }
    drawBanner();
    const latest = `${view.phase} ${view.number} ${view.left?.id} ${view.right?.id} ${view.isSettled}`;
    if (latest !== scene) {
      scene = latest;
      fadeAway(panel);
      panel.replaceChildren(...[NOTICES[view.phase]?.(view)].flat().filter(Boolean));
      clearTimeout(party);
      soundsFor();
    }
    const mood = { Intro: "lineup", Choose: "talk", Drop: view.isSettled ? "gallery" : "race", Scores: "lineup", Winner: "result" }[view.phase] ?? "gallery";
    setMusic(view.musicOff || view.paused ? null : "overloaded", mood);
  }

  function markGuest(seat, player) {
    seat.classList.toggle("ready", view.inIds?.includes(player.id) ?? false);
    const isRight = view.isSettled && view.choices?.[player.id] === view.correct;
    seat.classList.toggle("dry", isRight);
    seat.classList.toggle("wet", view.isSettled && !isRight);
    seat.querySelector(".extra").textContent = view.phase === "Drop" && view.isSettled ? isRight ? `+${view.points}` : "Splash!" : view.phase === "Choose" && view.inIds.includes(player.id) ? "Picked" : "";
  }

  /** Hangs the next two loads from the cranes. */
  function drawLoads() {
    const key = view.left ? `${view.number} ${view.left.id} ${view.right.id}` : "";
    if (key !== loadKey) {
      loadKey = key;
      hasDropped = false;
      acts.forEach(act => act.cancel());
      acts = [];
      crew.replaceChildren();
      water.replaceChildren();
      cargoDeck.replaceChildren(...key ? ["left", "right"].map(side => load(side, view[side])) : []);
    }
    if (view.amounts && view.isSettled) {
      cargoDeck.querySelector(".left > span").textContent = `×${view.amounts[view.correct].toLocaleString("en-GB")}`;
    }
    ["left", "right"].forEach((side, i) => {
      const item = view[side];
      const isGuess = view.amounts && side === "left";
      const count = isGuess && view.isSettled ? view.amounts[view.correct] : null;
      const text = JSON.stringify([key, item?.name, view.isSettled, count]);
      if (signs[i].dataset.text === text) {
        return;
      }
      signs[i].dataset.text = text;
      signs[i].hidden = !item;
      signs[i].replaceChildren(...item ? [h("b", {}, isGuess ? count ? `About ${count.toLocaleString("en-GB")}` : "How many" : ""), h("h2", {}, isGuess ? item.many : item.name), view.isSettled && !view.amounts && h("p", {}, item.weight)].filter(e => e && e.textContent) : []);
      signs[i].classList.toggle("heavier", view.isSettled && !view.amounts && view.correct === i);
      pop(signs[i]);
    });
  }

  /** Up to five are drawn, and the sign says how many there really are. */
  function load(side, item) {
    const shown = Math.min(5, view.amounts && side === "left" ? 3 : item.count);
    return h("div", { class: `load ${side} of-${shown}`, style: `transform: ${HANG}` }, h("div", { class: "rope" }), h("div", { class: "pile" }, Array.from({ length: shown }, () => cargo(item.id))),
      item.count > 1 && h("span", {}, `×${item.count}`), view.amounts && side === "left" && h("span", {}, "×?"));
  }

  /** Where somebody stands: with the side they picked, or anywhere on the deck for the last one. */
  function boardCrew() {
    const sides = [[], []];
    view.players.filter(p => view.choices[p.id] !== undefined).forEach((player, n) => sides[view.amounts ? n % 2 : view.choices[player.id]].push(player));
    crew.replaceChildren(...sides.flatMap((players, side) => players.map((player, n) => {
      const perRow = players.length > 4 ? Math.ceil(players.length / 2) : players.length;
      const [row, place] = [Math.floor(n / perRow), n % perRow];
      const x = 2.2 + (place + .5) * 15 / perRow + (row ? .9 : 0);
      const figure = sailor(player);
      figure.style.cssText = `${side ? "left" : "right"}: calc(50% + ${x - 2.2}rem); bottom: ${row ? 2.6 : 0}rem; z-index: ${row ? 0 : 1}`;
      if (view.amounts) {
        figure.append(h("b", {}, view.amounts[view.choices[player.id]].toLocaleString("en-GB")));
      }
      return figure;
    })));
  }

  function act(element, frames, options) {
    const animation = element.animate(frames, { fill: "both", ...options });
    acts.push(animation);
    return animation;
  }

  function drop() {
    boardCrew();
    const end = view.amounts ? 0 : view.correct === 0 ? -TILT : TILT;
    cargoDeck.querySelectorAll(".load").forEach((item, i) => {
      act(item, [{ transform: HANG, easing: "ease-in" }, { transform: "none", offset: .62 }, { transform: "translateY(-1.1rem)", offset: .8 }, { transform: "none" }], { duration: 1000, delay: 150 + i * 60 });
      act(item.querySelector(".rope"), [{ opacity: 1 }, { opacity: 0 }], { duration: 120, delay: 100 });
    });
    const plunge = PLUNGE_MS / DROP_MS;
    const lean = [3, -5, 6.5, -7.5, 8, -6].map((degrees, i) => ({ transform: `rotate(${degrees * (end < 0 ? -1 : 1)}deg)`, offset: .13 + i * (plunge - .17) / 6, easing: "ease-in-out" }));
    act(ship, [{ transform: "none", offset: 0 }, { transform: "none", offset: .09 }, ...lean, { transform: `rotate(${end * 1.3}deg) translateY(1.4rem)`, offset: plunge, easing: "ease-out" }, { transform: `rotate(${end * .85}deg)`, offset: plunge + .1, easing: "ease-in-out" }, { transform: `rotate(${end}deg) translateY(.6rem)`, offset: 1 }], { duration: DROP_MS });
    act(splashes[end > 0 ? "right" : "left"], [{ transform: "scale(.3, 0)", opacity: 1 }, { transform: "scale(1.15, 1.2)", opacity: 1, offset: .3, easing: "ease-in" }, { transform: "scale(1.3, 0)", opacity: .7 }], { duration: 1300, delay: PLUNGE_MS - 200 });
    const wrong = [...crew.children].filter(figure => view.choices[figure.dataset.id] !== view.correct);
    wrong.forEach((figure, n) => {
      const away = view.amounts ? n % 2 ? 1 : -1 : view.correct === 0 ? 1 : -1;
      act(figure, [{ transform: "none", opacity: 1, easing: "ease-out" }, { transform: `translate(${away * (9 + n * 1.6)}rem, ${-15 - n % 3 * 3}rem) rotate(${away * 260}deg)`, opacity: 1, offset: .45, easing: "ease-in" }, { transform: `translate(${away * (17 + n * 2)}rem, 13rem) rotate(${away * 640}deg)`, opacity: 1, offset: .96 }, { transform: `translate(${away * (17 + n * 2)}rem, 15rem) rotate(${away * 660}deg)`, opacity: 0 }], { duration: 1500, delay: PLUNGE_MS + n * 70 });
    });
    water.replaceChildren(...wrong.map((figure, n) => h("div", { class: "swimmer", style: `--n: ${n}` }, h("div", { class: "bob" }, h("div", { class: "ring" }), face(byId(view, figure.dataset.id))))));
    [...water.children].forEach((swimmer, n) => act(swimmer, [{ transform: "translateY(9rem)", opacity: 0 }, { transform: "none", opacity: 1 }], { duration: 450, delay: PLUNGE_MS + 1500 + n * 70, easing: "cubic-bezier(.3, 1.6, .5, 1)" }));
    if (!view.isSettled) {
      play("crane");
      play("slam", 0.75);
      [1.4, 2.4, 3.3, 4.2].forEach(at => play("creak", at));
      play("drumroll", 3.6);
      play("splash", PLUNGE_MS / 1000);
      if (wrong.length) {
        play("whee", PLUNGE_MS / 1000);
        play("splash", PLUNGE_MS / 1000 + 1.4);
      }
    }
  }

  function drawBanner() {
    const text = { Choose: view.amounts ? "The last load. How many would balance it?" : view.isLogans ? "Who let the dog on the crane?" : "Which one is heavier?", Drop: view.isSettled ? view.fact : "Hold on tight!" }[view.phase] ?? "";
    const small = view.phase === "Choose" ? `${view.tutorial ? "Practice load" : "Load"} ${view.number} of ${view.total}. ${view.ready.done} of ${view.ready.total} have picked` : "";
    const amounts = view.phase === "Choose" || view.phase === "Drop" ? view.amounts : null;
    const key = JSON.stringify([text, small, amounts, view.isSettled]);
    if (banner.dataset.key === key) {
      return;
    }
    const isNewText = banner.dataset.words !== text;
    banner.dataset.key = key;
    banner.dataset.words = text;
    banner.hidden = !text;
    banner.replaceChildren(h("h1", {}, text), ...small ? [h("p", {}, small)] : [], ...amounts ? [h("div", { class: "amounts" }, amounts.map((amount, n) => h("b", { class: view.isSettled ? n === view.correct ? "right" : "wrong" : "" }, amount.toLocaleString("en-GB"))))] : []);
    if (isNewText) {
      pop(banner, 1.08);
    }
  }

  function soundsFor() {
    switch (view.phase) {
      case "Intro":
        play("foghorn");
        play("seagull", 1.6);
        break;
      case "Choose":
        play("crane");
        play(view.isLogans ? "woof" : view.number % 3 === 1 ? "seagull" : "", 0.9);
        break;
      case "Drop":
        if (view.isSettled) {
          const isAnyoneDry = Object.values(view.choices).includes(view.correct);
          play(isAnyoneDry ? "relief" : "wrong");
          play(isAnyoneDry ? "cheer" : "", 0.2);
          play("woof", 0.9);
        }
        break;
      case "Winner":
        play("foghorn");
        play("fanfare", 0.9);
        play("cheer", 1.4);
        party = setTimeout(() => { if (view?.phase === "Winner") { root.append(confetti()); } }, 900);
        break;
      default:
        play("bell");
    }
  }

  function stop() {
    if (!view) {
      return;
    }
    view = null;
    scene = "";
    loadKey = "";
    hasDropped = false;
    acts.forEach(a => a.cancel());
    acts = [];
    crew.replaceChildren();
    cargoDeck.replaceChildren();
    clearTimeout(party);
    setMusic(null);
    root.hidden = true;
    root.replaceChildren();
  }

  return { update, stop };
}

const NOTICES = {
  Intro: view => h("div", { class: "plate" }, h("h1", {}, "Overloaded"), h("p", {}, view.tutorial ? "A quick practice" : "Two cranes. One ship. Terrible planning.")),
  Scores: view => h("div", { class: "plate wide" }, h("h1", {}, "Top of the crew"), standings(view.players)),
  Winner: view => h("div", { class: "plate" }, h("h1", {}, view.winnerIds.length > 1 ? "Your new captains!" : "Your new captain!"),
    h("div", { class: "captains" }, view.winnerIds.map(id => byId(view, id)).filter(Boolean).map(player => h("div", {}, sailor(player, true), h("b", {}, player.fullName)))), h("p", {}, `${Math.max(0, ...view.players.map(p => p.score))} points`)),
  PracticeOver: () => h("div", { class: "plate" }, h("h1", {}, "That's all there is to it!"), h("p", {}, "The real game has 12 loads"))
};
