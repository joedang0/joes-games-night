import { h, illustration } from "./common.js";
import { pop } from "./motion.js";

export const face = player => h("div", { class: "face" }, player.photo ? h("img", { src: player.photo, alt: "" }) : illustration(player));

/** Shrinks a long name so it stays on one line. */
export const nameTag = (player, letters = 8) => h("b", { style: `--fit: ${Math.min(1, letters / player.fullName.length)}` }, player.fullName);

/** Everybody along the bottom of the TV. They stay put, and only what has changed about them moves. */
export function createCrowd(root) {
  const seats = new Map();

  function update(players, mark) {
    const key = JSON.stringify(players.map(p => [p.id, p.photo, p.fullName]));
    if (root.dataset.crowd !== key) {
      root.dataset.crowd = key;
      seats.clear();
      root.replaceChildren(...players.map(player => {
        const seat = h("div", { class: "guest" }, h("div", { class: "cameo" }, face(player)), nameTag(player), h("div", { class: "extra" }), h("span", { class: "score" }, String(player.score)));
        seats.set(player.id, seat);
        return seat;
      }));
    }
    for (const player of players) {
      const seat = seats.get(player.id);
      const score = seat.querySelector(".score");
      if (score.textContent !== String(player.score)) {
        score.textContent = String(player.score);
        pop(score, 1.6, 420);
      }
      mark?.(seat, player);
    }
  }

  return { update };
}

/** The scores, best first. People who are level share a place. */
export function standings(players) {
  const ranked = [...players].sort((a, b) => b.score - a.score);
  return h("ol", { class: "standings" }, ranked.map((player, n) => h("li", { style: `--n: ${n}` },
    h("i", {}, String(1 + ranked.findIndex(p => p.score === player.score))), face(player), nameTag(player, 12), h("span", {}, String(player.score)))));
}
