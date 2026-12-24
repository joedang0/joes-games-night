import { byId, h } from "/shared/common.js";
import { createCrowd, face, standings } from "/shared/crowd.js";
import { confetti, fadeAway, pop } from "/shared/motion.js";
import { play } from "/tv/sound.js";
import { setMusic } from "/tv/music.js";
import { cargo } from "./cargo.js";

/** How far through the drop the ship tips right over. */
const PLUNGE = .65;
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

const CHEST = `<svg viewBox="0 0 120 90"><path d="M12 40Q12 8 60 8Q108 8 108 40Z" fill="#a5703f" stroke="#3b2412" stroke-width="5"/><path d="M10 40H110V84H10Z" fill="#7d4f28" stroke="#3b2412" stroke-width="5"/><path d="M16 40Q30 24 44 34Q58 18 74 32Q90 22 104 40Z" fill="#ffd27a"/><path d="M30 42V82M90 42V82" stroke="#ffd27a" stroke-width="6"/><rect x="50" y="46" width="20" height="20" rx="3" fill="#ffd27a" stroke="#3b2412" stroke-width="4"/></svg>`;
const chest = () => {
  const holder = h("div", { class: "chest" });
  holder.innerHTML = CHEST;
  return holder;
};

/** A foggy harbour at night. Draws over the top of the normal TV page. Call update with every view, and stop when it's over. */
export function createOverloaded(root) {
  let view = null;
  let scene = "";
  let loadKey = "";
  let acts = [];
  let hasDropped = false;
  let party = null;
  const signs = ["left", "middle", "right"].map(side => h("div", { class: `load-sign ${side}` }));
  const cargoDeck = h("div", { class: "holds" });
  const crew = h("div", { class: "crew" });
  const rogue = h("div", { class: "rogue" });
  const ship = h("div", { class: "ship" }, drawn("hull", "0 0 640 130", `<path d="M0 6H640L596 118Q590 130 572 130H68Q50 130 44 118Z" fill="#7d2b2b"/><path d="M0 6H640L632 26H8Z" fill="#e9dcc0"/><path d="M22 62H618" stroke="#a43c37" stroke-width="5"/><g fill="#ffd27a" stroke="#4f1818" stroke-width="5"><circle cx="120" cy="84" r="13"/><circle cx="210" cy="84" r="13"/><circle cx="430" cy="84" r="13"/><circle cx="520" cy="84" r="13"/></g><path d="M0 0H640V9H0Z" fill="#a5703f"/>`),
    h("b", { class: "ship-name" }, "Wobbly Bottom"), h("div", { class: "funnel" }), chest(), cargoDeck, rogue, crew);
  const water = h("div", { class: "swimmers" });
  const splashes = { left: splash("left"), right: splash("right") };
  const banner = h("div", { class: "banner" });
  const panel = h("div", { class: "notice" });
  const guests = h("div", { class: "guests" });
  const dog = h("div", { class: "dock-dog", "aria-hidden": "true" }, h("i", {}), chest());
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
    root.dataset.kind = view.kind ?? "";
    root.classList.toggle("dogs-treasure", Boolean(view.isSettled && view.heat?.isLast && view.heat.overboard.length >= view.players.length));
    root.classList.toggle("coached", Boolean(view.tutorial?.tip));
    coach.hidden = !view.tutorial?.tip;
    coach.replaceChildren(...view.tutorial?.tip ? [h("b", {}, "Practice"), h("span", {}, view.tutorial.tip)] : []);
    crowd.update(view.players, markGuest);
    drawLoads();
    drawRogue();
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
    const latest = `${view.phase} ${view.number} ${view.heat?.number} ${view.left?.id} ${view.right?.id} ${view.isSettled}`;
    if (latest !== scene) {
      scene = latest;
      fadeAway(panel);
      panel.replaceChildren(...[NOTICES[view.phase]?.(view)].flat().filter(Boolean));
      clearTimeout(party);
      soundsFor();
    }
    const mood = { Intro: "lineup", Choose: view.heat ? "race" : view.smuggler ? "hush" : "talk", Drop: view.isSettled ? "gallery" : "race", Scores: "lineup", Winner: "result" }[view.phase] ?? "gallery";
    setMusic(view.musicOff || view.paused ? null : "overloaded", mood);
  }

  function markGuest(seat, player) {
    seat.classList.toggle("ready", view.inIds?.includes(player.id) ?? false);
    const isSmuggler = view.smuggler?.id === player.id;
    const isOut = view.heat?.overboard.includes(player.id) ?? false;
    const earned = view.earned?.[player.id];
    const isRight = view.isSettled && (view.heat ? !isOut : isSmuggler ? Boolean(earned) : view.choices[player.id] === view.correct);
    seat.classList.toggle("dry", isRight);
    seat.classList.toggle("wet", isOut || view.isSettled && !isRight && !isSmuggler);
    seat.querySelector(".extra").textContent = isOut ? view.isSettled && view.choices[player.id] !== undefined ? "Splash!" : "In the sea"
      : view.isSettled ? earned ? `+${earned}` : isSmuggler ? "Fooled nobody" : isRight ? "Aboard" : "Splash!"
        : view.phase !== "Choose" ? "" : isSmuggler ? "Smuggler" : view.inIds.includes(player.id) ? "Picked" : "";
  }

  const sides = () => view.middle ? ["left", "middle", "right"] : ["left", "right"];

  /** Whoever knows the answer sits on top of the funnel, telling everybody what to pick. */
  function drawRogue() {
    const player = view.smuggler && byId(view, view.smuggler.id);
    const claim = view.smuggler?.claim;
    const says = !player ? "" : claim === null ? "I've seen the paperwork..." : view.isSettled ? claim === view.correct ? "I did tell you!" : "You believed me?" : `It's ${view[sides()[claim]].name}. Honest!`;
    const key = player ? `${player.id} ${player.photo} ${says}` : "";
    if (rogue.dataset.key === key) {
      return;
    }
    rogue.dataset.key = key;
    rogue.replaceChildren(...player ? [h("p", {}, says), sailor(player)] : []);
    if (player) {
      pop(rogue.firstChild);
      play(claim === null ? "" : "whisper");
    }
  }

  /** Hangs the next loads from the cranes. */
  function drawLoads() {
    const key = view.left ? `${view.number} ${view.heat?.number} ${view.left.id} ${view.right.id}` : "";
    if (key !== loadKey) {
      loadKey = key;
      hasDropped = false;
      acts.forEach(act => act.cancel());
      acts = [];
      crew.replaceChildren();
      water.replaceChildren(...key ? (view.heat?.overboard ?? []).map(swimmer) : []);
      cargoDeck.replaceChildren(...key ? sides().map(side => load(side, view[side])) : []);
      hookUp();
    }
    if (view.amounts && view.isSettled) {
      cargoDeck.querySelector(".left > span").textContent = `×${view.amounts[view.correct].toLocaleString("en-GB")}`;
    }
    ["left", "middle", "right"].forEach((side, i) => {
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
      signs[i].classList.toggle("heavier", view.isSettled && !view.amounts && sides()[view.correct] === side);
      pop(signs[i]);
    });
  }

  /** Up to five are drawn, and the sign says how many there really are. */
  function load(side, item) {
    const shown = Math.min(5, view.amounts && side === "left" ? 3 : item.count);
    return h("div", { class: `load ${side} of-${shown}`, style: `transform: ${HANG}` }, h("div", { class: "rope" }), h("div", { class: "pile" }, Array.from({ length: shown }, () => cargo(item.id))),
      item.count > 1 && h("span", {}, `×${item.count}`), view.amounts && side === "left" && h("span", {}, "×?"));
  }

  /** Some cargo is a lot flatter than the rest, so the rope reaches down to whatever sticks up the furthest. */
  function hookUp() {
    for (const pile of cargoDeck.querySelectorAll(".pile")) {
      const tops = [...pile.children].map(svg => {
        const { bottom, height } = getComputedStyle(svg);
        return parseFloat(bottom) + parseFloat(height) * (1 - svg.getBBox().y / 100);
      });
      const top = Math.max(...tops) / pile.clientHeight * 100;
      pile.previousSibling.style.bottom = top > 0 ? `${Math.min(96, top - 3)}%` : "";
    }
  }

  function swimmer(id, n) {
    const player = byId(view, id);
    return player ? h("div", { class: "swimmer", "data-id": id, style: `--n: ${n}` }, h("div", { class: "bob" }, h("div", { class: "ring" }), face(player))) : "";
  }

  /** Where somebody stands: with the load they picked, on top of it if it's in the middle, or anywhere on the deck for the last one. */
  function boardCrew() {
    const places = [[], [], []];
    // In Man Overboard, not choosing is as bad as being wrong, so they need to be there to fall off.
    view.players.filter(p => view.choices[p.id] !== undefined || view.heat && !view.heat.overboard.includes(p.id)).forEach((player, n) => {
      const choice = view.choices[player.id];
      places[view.amounts || choice === undefined ? n % 2 * 2 : ["left", "middle", "right"].indexOf(sides()[choice])].push(player);
    });
    crew.replaceChildren(...places.flatMap((players, place) => players.map((player, n) => {
      if (place === 1) {
        const figure = sailor(player);
        const inRow = Math.min(5, players.length - Math.floor(n / 5) * 5);
        figure.dataset.place = place;
        figure.style.cssText = `left: calc(50% + ${(n % 5 - (inRow - 1) / 2) * 3.9}rem); bottom: ${9.4 + Math.floor(n / 5) * 3.4}rem; z-index: ${1 - Math.floor(n / 5)}`;
        return figure;
      }
      const side = place / 2;
      const perRow = players.length > 4 ? Math.ceil(players.length / 2) : players.length;
      const [row, spot] = [Math.floor(n / perRow), n % perRow];
      const x = (view.middle ? 5.6 : 2.2) + (spot + .5) * 15 / perRow + (row ? .9 : 0);
      const figure = sailor(player);
      figure.dataset.place = place;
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
    const dropMs = view.dropSeconds * 1000;
    const plungeMs = dropMs * PLUNGE;
    const heaviest = view.amounts ? "" : sides()[view.correct];
    const end = { left: -TILT, right: TILT }[heaviest] ?? 0;
    // The middle one pushes the whole ship straight down.
    const sink = heaviest === "middle" ? 4.6 : 0;
    cargoDeck.querySelectorAll(".load").forEach((item, i) => {
      act(item, [{ transform: HANG, easing: "ease-in" }, { transform: "none", offset: .62 }, { transform: "translateY(-1.1rem)", offset: .8 }, { transform: "none" }], { duration: 1000, delay: 150 + i * 60 });
      act(item.querySelector(".rope"), [{ opacity: 1 }, { opacity: 0 }], { duration: 120, delay: 100 });
    });
    const lean = [3, -5, 6.5, -7.5, 8, -6].map((degrees, i) => ({ transform: `rotate(${degrees * (end < 0 ? -1 : 1)}deg)`, offset: .13 + i * (PLUNGE - .17) / 6, easing: "ease-in-out" }));
    act(ship, [{ transform: "none", offset: 0 }, { transform: "none", offset: .09 }, ...lean, { transform: `rotate(${end * 1.3}deg) translateY(${1.4 + sink}rem)`, offset: PLUNGE, easing: "ease-out" }, { transform: `rotate(${end * .85}deg)`, offset: PLUNGE + .1, easing: "ease-in-out" }, { transform: `rotate(${end}deg) translateY(${.6 + sink * .5}rem)`, offset: 1 }], { duration: dropMs });
    (sink ? ["left", "right"] : [end > 0 ? "right" : "left"]).forEach(side => act(splashes[side], [{ transform: "scale(.3, 0)", opacity: 1 }, { transform: "scale(1.15, 1.2)", opacity: 1, offset: .3, easing: "ease-in" }, { transform: "scale(1.3, 0)", opacity: .7 }], { duration: 1300, delay: plungeMs - 200 }));
    const wrong = [...crew.children].filter(figure => view.choices[figure.dataset.id] !== view.correct);
    wrong.forEach((figure, n) => {
      const away = view.amounts ? n % 2 ? 1 : -1 : view.middle && figure.dataset.place !== "1" ? Number(figure.dataset.place) - 1 : heaviest === "left" ? 1 : -1;
      act(figure, [{ transform: "none", opacity: 1, easing: "ease-out" }, { transform: `translate(${away * (9 + n * 1.6)}rem, ${-15 - n % 3 * 3}rem) rotate(${away * 260}deg)`, opacity: 1, offset: .45, easing: "ease-in" }, { transform: `translate(${away * (17 + n * 2)}rem, 13rem) rotate(${away * 640}deg)`, opacity: 1, offset: .96 }, { transform: `translate(${away * (17 + n * 2)}rem, 15rem) rotate(${away * 660}deg)`, opacity: 0 }], { duration: 1500, delay: plungeMs + n * 70 });
    });
    const wet = [...water.children].map(s => s.dataset.id);
    const falling = wrong.map(figure => figure.dataset.id).filter(id => !wet.includes(id)).map((id, n) => swimmer(id, wet.length + n));
    water.append(...falling);
    falling.forEach((faller, n) => act(faller, [{ transform: "translateY(9rem)", opacity: 0 }, { transform: "none", opacity: 1 }], { duration: 450, delay: plungeMs + 1500 + n * 70, easing: "cubic-bezier(.3, 1.6, .5, 1)" }));
    if (!view.isSettled) {
      play("crane");
      play("slam", 0.75);
      (view.heat ? [1.3, 2.2] : [1.4, 2.4, 3.3, 4.2]).forEach(at => play("creak", at));
      play("drumroll", plungeMs / 1000 - 1.6);
      play("splash", plungeMs / 1000);
      if (wrong.length) {
        play("whee", plungeMs / 1000);
        play("splash", plungeMs / 1000 + 1.4);
      }
    }
  }

  function drawBanner() {
    const smuggler = view.smuggler && byId(view, view.smuggler.id)?.name;
    const question = { Cranes: "Three cranes! Which is the heaviest?", Smuggler: `Can you trust ${smuggler ?? "the smuggler"}?`, Overboard: "Man Overboard! Which one is heavier?" }[view.kind];
    const text = { Choose: question ? question : view.amounts ? "The last load. How many would balance it?" : view.isLogans ? "Who let the dog on the crane?" : "Which one is heavier?", Drop: view.isSettled ? view.fact : "Hold on tight!" }[view.phase] ?? "";
    const small = view.phase === "Choose" ? `${view.smuggler ? "They know the answer, but they score if you're wrong" : view.heat ? `Quick load ${view.heat.number} of ${view.heat.total}` : `${view.tutorial ? "Practice load" : "Load"} ${view.number} of ${view.total}`}. ${view.ready.done} of ${view.ready.total} have picked` : view.result ?? "";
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
        play(view.heat ? "bell" : "crane");
        play(view.middle ? "crane" : "", 0.5);
        play(view.isLogans ? "woof" : view.number % 3 === 1 ? "seagull" : "", 0.9);
        break;
      case "Drop":
        if (view.isSettled) {
          const isAnyoneDry = view.heat ? view.heat.overboard.length < view.players.length : Object.values(view.choices).includes(view.correct);
          play(isAnyoneDry ? "relief" : "wrong");
          play(isAnyoneDry ? "cheer" : "", 0.2);
          play("woof", 0.9);
          play(view.heat?.isLast && isAnyoneDry ? "ding" : "", 0.5);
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
    rogue.replaceChildren();
    delete rogue.dataset.key;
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
