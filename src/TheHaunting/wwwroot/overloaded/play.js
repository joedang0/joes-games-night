import { byId, h } from "/shared/common.js";
import { cargo } from "./cargo.js";

/** Only this phone's own things, so somebody else choosing can't move a button you're about to tap. */
export const overloadedContent = view => JSON.stringify([view.phase, view.number, view.left, view.right, view.amounts, view.isSettled, view.task, view.you, view.paused, view.tutorial, byId(view, view.you.id), view.winnerIds]);

export function overloadedScreen(view, { send }) {
  const score = h("p", { class: "points" }, `${byId(view, view.you.id).score} points`);
  return [SCREENS[view.phase](view, send), score];
}

function chooseScreen(view, send) {
  const pick = (n, inside, name) => h("button", { type: "button", class: "side", "aria-pressed": String(view.task.choice === n), onclick: () => send("Tap", n) }, inside, h("b", {}, name), h("small", {}, view.task.choice === n ? "Your pick" : ""));
  const again = h("p", {}, view.task.choice === null ? "Take your time." : "Got it. You can still change your mind.");
  if (view.amounts) {
    return [h("h1", {}, `How many ${view.left.many} would balance ${view.right.name}?`), h("div", { class: "sides amounts" }, view.amounts.map((amount, n) => pick(n, null, amount.toLocaleString("en-GB")))), again];
  }
  return [h("h1", {}, "Which is heavier?"), h("div", { class: "sides" }, ["left", "right"].map((side, n) => pick(n, cargo(view[side].id), view[side].name))), again];
}

function dropScreen(view) {
  if (!view.isSettled) {
    return [h("h1", { class: "big" }, "Hold on tight!"), h("p", {}, "Watch the TV.")];
  }
  if (view.task.choice === null) {
    return [h("h1", { class: "big" }, "You didn't pick"), h("p", {}, "Never mind. Have a go at the next one.")];
  }
  return view.task.isRight ? [h("h1", { class: "big good" }, "You stayed dry!"), h("p", {}, `${view.points} points for you.`)] : [h("h1", { class: "big" }, "Splash!"), h("p", {}, "Wrong one. You're in the sea.")];
}

const SCREENS = {
  Intro: () => [h("h1", {}, "Overloaded"), h("p", {}, "Tap whichever side you think is heavier. That's the whole game."), h("p", {}, "There's no clock, so take your time.")],
  Choose: chooseScreen,
  Drop: dropScreen,
  Scores: () => [h("h1", {}, "Back on deck!"), h("p", {}, "The scores are on the TV.")],
  Winner: view => view.winnerIds.includes(view.you.id) ? [h("h1", { class: "big good" }, "Aye aye, captain!"), h("p", {}, "You won.")] : [h("h1", { class: "big" }, "All ashore!"), h("p", {}, "Salute the new captain.")],
  PracticeOver: () => [h("h1", {}, "That's all there is to it!"), h("p", {}, "Ready for the real thing?")]
};
