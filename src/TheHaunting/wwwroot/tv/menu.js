import { h, card, illustration, title } from "/shared/common.js";
import { rider } from "/derby/riders.js";
import { monster } from "/quiz/monster.js";
import { picture } from "/bingo/pictures.js";
import { cargo } from "/overloaded/cargo.js";
import { play } from "./sound.js";
import { setMusic } from "./music.js";
import { createLogan } from "./logan.js";

const SEATS = 10;
const CURTAIN_MS = 750;
const MOUNTS = ["ostrich", "sofa", "pig", "bathtub", "llama", "trolley", "snail", "mower", "panto", "chair"];
const HATS = ["top", "duck", "viking", "party", "cone", "crown", "propeller", "cowboy", "chef", "plant"];
/** They keep the posters busy until somebody joins. */
const STAND_INS = ["Doris", "Nigel", "Pam", "Keith"].map(id => ({ id, isStandIn: true }));
const LINES = ["Looks innocent", "Too quiet", "Shifty eyes", "Was seen nearby", "Has no alibi", "Smiling too much"];

const PROPS = ["cake", "cat", "disco", "bee", "sheep", "elf", "ducks", "hen"];
const LOADS = [["hippo", "piano"], ["bus", "elephant"], ["cow", "sofa"], ["panda", "washer"], ["phonebox", "gorilla"]];

const LABELS = ["Possibly a duke", "Mostly original", "Do not touch", "Used as a doorstop", "Found in a skip", "Worth nine pounds"];

const wait = ms => new Promise(done => setTimeout(done, ms));
const face = player => player.photo ? h("img", { src: player.photo, alt: "" }) : illustration(player);

/** The main menu on the TV. It's drawn once and then nudged along, so nothing jumps when somebody joins. */
export function createMenu(root) {
  let view = null;
  let parts = null;
  let suspect = 0;
  let suspectTimer = null;
  const queue = [];
  let isWelcoming = false;
  const curtain = h("div", { class: "curtain", "aria-hidden": "true" }, h("i", {}), h("i", {}));
  root.after(curtain);
  const logan = createLogan(root);

  function build() {
    const bulbs = side => h("div", { class: `bulbs ${side}` }, Array.from({ length: 32 }, () => h("i", {})));
    parts = {
      code: h("img", { class: "qr", src: "/qr.svg", alt: "QR code to join the game" }),
      url: h("b", {}),
      count: h("p", { class: "count" }),
      seats: h("div", { class: "seats" }, Array.from({ length: SEATS }, () => h("div", { class: "seat" }))),
      screen: h("div", { class: "screen" }),
      bust: h("div", { class: "bust" }),
      slab: h("div", { class: "slab" }),
      prop: h("div", { class: "prop" }),
      boat: h("div", { class: "boat" }),
      riders: h("div", { class: "field" }),
      posters: {}
    };
    parts.posters.broadcast = h("section", { class: "poster broadcast" }, studio(parts.screen), h("div", { class: "words" }, h("h2", {}), h("p", {})));
    parts.posters.derby = h("section", { class: "poster derby" }, meadow(parts.riders), h("div", { class: "words" }, h("h2", {}), h("p", {})));
    parts.posters.museum = h("section", { class: "poster museum" }, gallery(parts.bust), h("div", { class: "words" }, h("h2", {}), h("p", {})));
    parts.posters.quiz = h("section", { class: "poster quiz" }, laboratory(parts.slab), h("div", { class: "words" }, h("h2", {}), h("p", {})));
    parts.posters.bingo = h("section", { class: "poster bingo" }, theatre(parts.prop), h("div", { class: "words" }, h("h2", {}), h("p", {})));
    parts.posters.overloaded = h("section", { class: "poster overloaded" }, docks(parts.boat), h("div", { class: "words" }, h("h2", {}), h("p", {})));
    root.replaceChildren(
      h("div", { class: "rays" }), ...Object.keys(parts.posters).map(id => h("div", { class: `tint ${id}` })), bulbs("top"), bulbs("bottom"),
      h("header", {}, title("Joe's Games Night"), h("div", { class: "join" }, h("div", {}, h("p", {}, "Scan to join"), parts.url, h("p", { class: "wifi" }, "on this Wi-Fi")), parts.code)),
      h("div", { class: "posters" }, Object.values(parts.posters)),
      h("footer", {}, parts.seats, parts.count));
  }

  function update(newView) {
    const isNew = !view;
    const before = view;
    view = newView;
    if (isNew) {
      build();
      root.hidden = false;
      openCurtain(true);
      logan.arrive();
      clearInterval(suspectTimer);
      suspectTimer = setInterval(nextSuspect, 2800);
    }
    root.dataset.choice = view.gameChoice ?? "";
    root.classList.toggle("has-choice", Boolean(view.gameChoice));
    parts.url.textContent = view.joinUrl.replace("http://", "");
    for (const game of view.menu) {
      const poster = parts.posters[game.id];
      poster.querySelector("h2").textContent = game.title;
      poster.querySelector(".words p").textContent = game.tagline;
      poster.classList.toggle("chosen", game.id === view.gameChoice);
    }
    parts.count.textContent = countLine();
    seatPlayers(before?.players ?? view.players, isNew);
    if (!isNew && view.gameChoice && view.gameChoice !== before.gameChoice) {
      play({ derby: "bugle", museum: "gong", quiz: "zap", bingo: "unfold", overloaded: "foghorn" }[view.gameChoice] ?? "reveal");
    }
    setMusic(view.musicOff ? null : view.gameChoice ? `menu-${view.gameChoice}` : "menu", "menu");
  }

  function countLine() {
    const game = view.menu.find(g => g.id === view.gameChoice);
    const missing = (game?.minPlayers ?? 0) - view.players.length;
    if (view.players.length === 0) {
      return "Scan the code to join";
    }
    if (missing > 0) {
      return `${missing} more needed for ${game.title}`;
    }
    return game ? "Ready when the host is" : `${view.players.length} in. Which game will it be?`;
  }

  // ---------- Players ----------

  function seatPlayers(before, isNew) {
    [...parts.seats.children].forEach((seat, i) => {
      const player = view.players[i];
      const key = player ? `${player.id}|${player.photo}|${player.fullName}` : "";
      if (seat.dataset.key === key) {
        return;
      }
      seat.dataset.key = key;
      const wasHere = player && before.find(p => p.id === player.id);
      seat.style.setProperty("--fit", Math.min(1, 8.5 / (player?.fullName.length ?? 1)));
      seat.replaceChildren(...player ? [card(player)] : []);
      if (!player || isNew) {
        return;
      }
      if (player.photo && !wasHere?.photo) {
        // Their big entrance: the selfie fills the screen, then flies to its seat.
        seat.classList.add("away");
        queue.push({ player, seat });
        welcomeNext();
      } else if (!wasHere) {
        seat.animate([{ transform: "scale(0) rotate(-25deg)" }, { transform: "scale(1.15) rotate(6deg)", offset: 0.7 }, { transform: "none" }], { duration: 480, easing: "ease-out" });
        play("pop");
      }
    });
    const cast = JSON.stringify(view.players.map(p => [p.id, p.photo]));
    if (parts.riders.dataset.cast !== cast) {
      parts.riders.dataset.cast = cast;
      const field = view.players.length ? view.players : STAND_INS;
      parts.riders.replaceChildren(...field.map((player, i) => h("div", { class: "lane", style: `--n: ${i}; --of: ${field.length}; --row: ${i % 3}` },
        rider({ ...player, mountId: MOUNTS[i % MOUNTS.length], hat: HATS[i % HATS.length] }, i))));
      nextSuspect();
    }
  }

  async function welcomeNext() {
    if (isWelcoming || !queue.length) {
      return;
    }
    isWelcoming = true;
    const { player, seat } = queue.shift();
    if (view && seat.dataset.key.startsWith(player.id)) {
      const quick = queue.length > 1;
      const star = h("div", { class: "star" }, h("div", { class: "burst" }), h("div", { class: "face" }, face(player)), h("b", {}, `${player.fullName} is in!`));
      root.append(star);
      play("snap");
      play("fanfare", 0.15);
      star.querySelector(".face").animate([{ transform: "scale(0) rotate(-30deg)" }, { transform: "scale(1.12) rotate(5deg)", offset: 0.65 }, { transform: "none" }], { duration: 520, easing: "ease-out" });
      await wait(quick ? 850 : 1700);
      const from = star.querySelector(".face").getBoundingClientRect();
      const to = seat.querySelector(".frame")?.getBoundingClientRect() ?? from;
      star.classList.add("leaving");
      const [x, y] = [to.left + to.width / 2 - from.left - from.width / 2, to.top + to.height / 2 - from.top - from.height / 2];
      const flight = star.querySelector(".face").animate([{ transform: "none" }, { transform: `translate(${x}px, ${y}px) scale(${to.width / from.width})` }], { duration: 520, easing: "cubic-bezier(.6, 0, .8, .6)", fill: "forwards" });
      await Promise.race([flight.finished.catch(() => {}), wait(900)]);
      star.remove();
      play("pop");
    }
    seat.classList.remove("away");
    seat.animate([{ transform: "scale(1.25, .8)" }, { transform: "scale(.92, 1.1)", offset: 0.5 }, { transform: "none" }], { duration: 320, easing: "ease-out" });
    isWelcoming = false;
    welcomeNext();
  }

  function nextSuspect() {
    const field = view?.players.length ? view.players : STAND_INS;
    const player = field[suspect++ % field.length];
    parts?.screen.replaceChildren(h("div", { class: "mugshot" }, face(player)), h("span", {}, LINES[suspect % LINES.length]), h("i", { class: "snow" }));
    const other = field[(suspect + 1) % field.length];
    parts?.bust.replaceChildren(h("div", { class: "carved" }, h("div", { class: "oval" }, face(other))), h("span", {}, LABELS[suspect % LABELS.length]));
    if (!parts) {
      return;
    }
    // Stitches a different pair together each time.
    const pair = [field[suspect % field.length], field[(suspect + 1) % field.length]];
    const creature = monster({ id: "poster", memberIds: pair.map(p => p.id), name: "", score: 0, colour: suspect }, pair);
    creature.classList.add("charged");
    parts.slab.replaceChildren(creature);
    const third = field[(suspect + 2) % field.length];
    parts.prop.replaceChildren(h("div", { class: "pop" }, picture(PROPS[suspect % PROPS.length])), h("div", { class: "stick" }, h("i", {}), face(third)));
    const [one, two] = LOADS[suspect % LOADS.length];
    parts.boat.style.setProperty("--tilt", suspect % 2 ? "9deg" : "-9deg");
    parts.boat.replaceChildren(h("div", { class: "keel" }), cargo(one), cargo(two), h("div", { class: "mate" }, face(third)));
  }

  // ---------- The curtain ----------

  function openCurtain(isShut) {
    curtain.className = `curtain ${isShut ? "shut" : ""}`;
    void curtain.offsetWidth;
    curtain.className = "curtain opening";
    setTimeout(() => { if (curtain.className === "curtain opening") { curtain.className = "curtain"; } }, 1500);
  }

  /** Shuts the curtain on the menu and opens it on whatever comes next. */
  function stop() {
    if (!view) {
      return;
    }
    view = null;
    queue.length = 0;
    logan.leave();
    clearInterval(suspectTimer);
    setMusic(null);
    play("curtain");
    curtain.className = "curtain closing";
    setTimeout(() => {
      // They might have come straight back.
      if (!view) {
        root.hidden = true;
        root.replaceChildren();
        parts = null;
        openCurtain(false);
      }
    }, CURTAIN_MS);
  }

  return { update, stop };
}

/** A television on a stage, with somebody suspicious on it. */
const studio = screen => h("div", { class: "scene", "aria-hidden": "true" },
  h("div", { class: "stripes" }), h("div", { class: "beam one" }), h("div", { class: "beam two" }), h("div", { class: "beam three" }),
  h("div", { class: "floor" }), h("div", { class: "telly" }, h("div", { class: "aerial" }), h("div", { class: "case" }, screen, h("div", { class: "dials" }, h("i", {}), h("i", {}), h("u", {})))));

/** A bust on a plinth in a dark hall, with somebody's face on it. */
const gallery = bust => h("div", { class: "scene", "aria-hidden": "true" },
  h("div", { class: "pillar" }), h("div", { class: "pillar right" }), h("div", { class: "lamp" }), h("div", { class: "tiles" }), h("div", { class: "rope" }), bust);

/** A paper stage with something popping up on it. */
const theatre = prop => h("div", { class: "scene", "aria-hidden": "true" }, h("div", { class: "paper-hill" }), h("div", { class: "paper-hill two" }), prop, h("div", { class: "side-drape" }), h("div", { class: "side-drape right" }), h("div", { class: "scallops" }));

/** A ship with a bad idea on each end. */
const docks = boat => h("div", { class: "scene", "aria-hidden": "true" }, h("div", { class: "moon" }), boat, h("div", { class: "sea" }));

/** Two people on one body, by lightning. */
const laboratory = slab => h("div", { class: "scene", "aria-hidden": "true" }, h("div", { class: "night" }), h("div", { class: "strike" }), h("div", { class: "table" }), slab);

const HILLS = "M0 90Q80 10 200 60T400 50T600 40T800 90V200H0z";
const layer = (name, colour, extra = "") => {
  const holder = h("div", { class: `hills ${name}` });
  const one = `<svg viewBox="0 0 800 200" preserveAspectRatio="none"><path d="${HILLS}" fill="${colour}"/>${extra}</svg>`;
  holder.innerHTML = one + one;
  return holder;
};
const TREES = [60, 170, 330, 480, 610, 730].map((x, i) => `<path d="M${x} ${66 + i % 2 * 8}v30" stroke="#6b4526" stroke-width="5"/><ellipse cx="${x}" cy="${54 + i % 2 * 8}" rx="15" ry="22" fill="${i % 2 ? "#2f8a48" : "#3fa557"}"/>`).join("");
const cloud = n => h("div", { class: "cloud", style: `--n: ${n}` }, h("i", {}), h("i", {}), h("i", {}));

/** Everybody, on something ridiculous, going past. */
const meadow = field => h("div", { class: "scene", "aria-hidden": "true" },
  h("div", { class: "sun" }), cloud(0), cloud(1), cloud(2), layer("far", "#8fd08a"), layer("near", "#5cb862", TREES), h("div", { class: "turf" }), h("div", { class: "fence" }), field);
