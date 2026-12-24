import { byId, h } from "/shared/common.js";

/** Only this phone's own things. Somebody else's card mustn't move a number you're about to tap. */
export const bingoContent = view => JSON.stringify([view.phase, view.number, view.task, view.you, view.paused, view.tutorial, view.winnerIds, view.prize, byId(view, view.you.id), ["Scores", "Winner"].includes(view.phase) ? view.players : null]);

export function bingoScreen(view, { send }) {
  const { task } = view;
  const me = byId(view, view.you.id);
  const score = h("p", { class: "points" }, `${me.score} points`);
  if (["Scores", "Winner", "PracticeOver", "Intro"].includes(view.phase) || !task) {
    return [MESSAGES[view.phase]?.(view) ?? [h("h1", {}, "You're in!"), h("p", {}, "You'll get a card when the next game starts.")], score];
  }
  if (task.hasWon) {
    return [h("h1", {}, "It's you!"), h("button", { type: "button", class: "shout", onclick: () => send("Tap", 0) }, "BINGO!")];
  }
  const glowing = task.numbers.filter(n => n.isGlowing);
  return [
    h("h1", {}, headline(view, glowing)),
    h("div", { class: `numbers ${task.hasFree ? "free" : ""}` }, task.numbers.map(n => h("button", {
      type: "button", class: `number ${n.isTapped ? "tapped" : n.isGlowing ? "glowing" : ""}`, disabled: n.isTapped, "aria-label": `${n.number}${n.isTapped ? ", done" : n.isGlowing ? ", tap it" : ""}`,
      onclick: () => send("Tap", n.number)
    }, String(n.number)))),
    score
  ];
}

function headline(view, glowing) {
  if (view.phase === "Prize") {
    return view.winnerIds.includes(view.you.id) ? "Bingo! You won!" : "Not this time!";
  }
  if (view.phase === "Claim") {
    return "Somebody's got it. Not you!";
  }
  if (view.task.hasFree) {
    return "Tap any number. It's free!";
  }
  if (view.phase === "Logan") {
    return "Good choice!";
  }
  return glowing.length ? `Tap number ${glowing.map(n => n.number).join(" and ")}!` : view.ball ? `Number ${view.ball.number}. Listen for the next one` : "Eyes down!";
}

const MESSAGES = {
  Intro: () => [h("h1", {}, "Pop-up Bingo"), h("p", {}, "You'll get a card with nine numbers. When one of yours is called, tap it."), h("p", {}, "There's no rush. It'll wait for you.")],
  Scores: () => [h("h1", {}, "New cards coming up"), h("p", {}, "The scores are on the TV.")],
  Winner: view => view.winnerIds.includes(view.you.id) ? [h("h1", {}, "You're the star of the show!"), h("p", {}, "Take a bow.")] : [h("h1", {}, "That's the end of the show"), h("p", {}, "Give the winner a round of applause.")],
  PracticeOver: () => [h("h1", {}, "That's all there is to it!"), h("p", {}, "Ready for the real thing?")]
};
