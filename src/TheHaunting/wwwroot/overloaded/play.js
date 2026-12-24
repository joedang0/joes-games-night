import { byId, h } from "/shared/common.js";
import { cargo } from "./cargo.js";

/** Only this phone's own things, so somebody else choosing can't move a button you're about to tap. */
export const overloadedContent = view => JSON.stringify([view.phase, view.number, view.left, view.middle, view.right, view.amounts, view.smuggler, view.heat, view.result, view.isSettled, view.task, view.you, view.paused, view.tutorial, byId(view, view.you.id), view.winnerIds]);

export function overloadedScreen(view, { send }) {
  const score = h("p", { class: "points" }, `${byId(view, view.you.id).score} points`);
  return [SCREENS[view.phase](view, send), score];
}

function chooseScreen(view, send) {
  const pick = (n, inside, name) => h("button", { type: "button", class: "side", "aria-pressed": String(view.task.choice === n), onclick: () => send("Tap", n) }, inside, h("b", {}, name), h("small", {}, view.task.choice === n ? view.task.isSmuggler ? "You're telling them this" : "Your pick" : ""));
  const loads = view.middle ? ["left", "middle", "right"] : ["left", "right"];
  const buttons = h("div", { class: `sides ${view.middle ? "three" : ""}` }, loads.map((side, n) => pick(n, view.amounts ? null : cargo(view[side].id), view[side].name)));
  if (view.task.isOut) {
    return [h("h1", { class: "big" }, "You're in the sea!"), h("p", {}, "Shout some advice. You'll be back on deck for the next load.")];
  }
  if (view.task.isSmuggler) {
    return [h("h1", {}, "You're the smuggler!"), h("p", { class: "secret" }, `Only you know: it's ${view[loads[view.task.secret]].name}.`), h("p", {}, "What will you tell them? You score for everybody who gets it wrong."), buttons];
  }
  const again = h("p", {}, view.task.choice === null ? "Take your time." : "Got it. You can still change your mind.");
  if (view.amounts) {
    return [h("h1", {}, `How many ${view.left.many} would balance ${view.right.name}?`), h("div", { class: "sides amounts" }, view.amounts.map((amount, n) => pick(n, null, amount.toLocaleString("en-GB")))), again];
  }
  const smuggler = view.smuggler && (byId(view, view.smuggler.id)?.name ?? "The smuggler");
  return [h("h1", {}, view.middle ? "Which is the heaviest?" : "Which is heavier?"),
    smuggler && h("p", { class: "secret" }, view.smuggler.claim === null ? `${smuggler} knows, but hasn't said yet.` : `${smuggler} says it's ${view[loads[view.smuggler.claim]].name}. Is that true?`), buttons, again];
}

function dropScreen(view) {
  if (!view.isSettled) {
    return [h("h1", { class: "big" }, "Hold on tight!"), h("p", {}, "Watch the TV.")];
  }
  if (view.heat) {
    return view.task.isOut ? [h("h1", { class: "big" }, "Splash!"), h("p", {}, view.heat.isLast ? view.result : "You're in the sea. Shout some advice!")]
      : view.heat.isLast ? [h("h1", { class: "big good" }, "Treasure!"), h("p", {}, `${view.task.earned} points for you.`)]
        : [h("h1", { class: "big good" }, "Still aboard!"), h("p", {}, "Get ready for the next one.")];
  }
  if (view.task.isSmuggler) {
    return view.task.earned ? [h("h1", { class: "big good" }, "They fell for it!"), h("p", {}, `${view.task.earned} points for you.`)] : [h("h1", { class: "big" }, "Nobody was fooled"), h("p", {}, "Try a more honest face next time.")];
  }
  if (view.task.choice === null) {
    return [h("h1", { class: "big" }, "You didn't pick"), h("p", {}, "Never mind. Have a go at the next one.")];
  }
  return view.task.isRight ? [h("h1", { class: "big good" }, "You stayed dry!"), h("p", {}, `${view.task.earned} points for you.`)] : [h("h1", { class: "big" }, "Splash!"), h("p", {}, "Wrong one. You're in the sea.")];
}

const SCREENS = {
  Intro: () => [h("h1", {}, "Overloaded"), h("p", {}, "Tap whatever you think is heaviest. That's the whole game."), h("p", {}, "There's no clock, so take your time.")],
  Choose: chooseScreen,
  Drop: dropScreen,
  Scores: () => [h("h1", {}, "Back on deck!"), h("p", {}, "The scores are on the TV.")],
  Winner: view => view.winnerIds.includes(view.you.id) ? [h("h1", { class: "big good" }, "Aye aye, captain!"), h("p", {}, "You won.")] : [h("h1", { class: "big" }, "All ashore!"), h("p", {}, "Salute the new captain.")],
  PracticeOver: () => [h("h1", {}, "That's all there is to it!"), h("p", {}, "Ready for the real thing?")]
};
