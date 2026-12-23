import { h, card } from "/shared/common.js";
import { play } from "./sound.js";

const CLOSE_UP_SECONDS = 2.6;
const STAR_SECONDS = 1.15;
const CALM = matchMedia("(prefers-reduced-motion: reduce)");

/** Everyone gets a turn, in the same order, so the camera never points at anybody for a reason. */
const REMARKS = [
  name => `Could it be ${name}?`,
  name => `${name} is saying nothing.`,
  name => `Would ${name} lie to you?`,
  name => `Look closely at ${name}.`,
  name => `${name} seems very calm.`,
  name => `How well do you know ${name}?`,
  name => `Do you trust ${name}?`
];

const face = player => card(player, { asLiving: true }).querySelector(".frame");

/** How far through a loop the clock is, so redrawing the page doesn't start it again. */
export const inTime = seconds => `--clock: ${(performance.now() / 1000 % seconds).toFixed(2)}s`;

/** The opening titles: one contestant at a time, then the story's own title. Returns how long they last. */
export function openingTitles(players) {
  if (CALM.matches) {
    return 0;
  }
  const seconds = players.length * STAR_SECONDS + 0.4;
  const titles = h("div", { id: "titles", style: `--length: ${seconds}s` }, players.map((player, n) =>
    h("div", { class: `star ${n % 2 ? "right" : ""}`, style: `--n: ${n}` }, face(player), h("p", {}, h("span", {}, n ? "and" : "Starring"), h("b", {}, player.fullName)))));
  document.body.append(titles);
  players.forEach((_, n) => play("whoosh", n * STAR_SECONDS));
  setTimeout(() => titles.remove(), seconds * 1000 + 600);
  return seconds;
}

export function endTitles() {
  document.getElementById("titles")?.remove();
}

/** The camera moves from face to face while everybody votes. */
export function closeUp(players) {
  const now = performance.now() / 1000;
  const turn = Math.floor(now / CLOSE_UP_SECONDS);
  const player = players[turn % players.length];
  return h("figure", { id: "close-up", "data-turn": String(turn), style: `--clock: ${(now % CLOSE_UP_SECONDS).toFixed(2)}s` },
    face(player), h("figcaption", {}, REMARKS[turn % REMARKS.length](player.name)));
}

/** Moves the camera on when it's time. */
export function changeCloseUp(players) {
  const shown = document.getElementById("close-up");
  if (shown && Number(shown.dataset.turn) !== Math.floor(performance.now() / 1000 / CLOSE_UP_SECONDS)) {
    shown.replaceWith(closeUp(players));
  }
}

/** The dead drift about behind the words. All of them, always, so it says nothing about who wrote what. */
export function haunt(players) {
  const layer = document.getElementById("haunt");
  const ids = players.map(p => p.id).join();
  if (layer.dataset.ids === ids) {
    return;
  }
  layer.dataset.ids = ids;
  layer.replaceChildren(...players.map((player, n) => h("div", { class: "ghost", style: `--n: ${n}; left: ${6 + (n * 61.8) % 80}%` }, face(player))));
}
