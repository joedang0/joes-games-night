import { h, illustration } from "/shared/common.js";
import { colourOf } from "./monster.js";

/** Only the parts that should redraw this phone. Another team scoring mustn't move a button you're about to tap. */
export const quizContent = view => JSON.stringify([view.phase, view.round, view.number, view.isShown, view.task, view.waiting, view.you, view.paused, view.tutorial, myTeam(view),
  view.players.find(p => p.id === view.you.id), view.phase === "Winner" ? view.standings : null]);

/** Everything the quiz shows on a phone. */
export function quizScreen(view, { send }) {
  if (!myTeam(view)) {
    return [h("h1", {}, "You're in!"), h("p", {}, "The Doctor will find you a body before the next round.")];
  }
  return [teamBar(view), SCREENS[view.phase](view, send)];
}

const myTeam = view => view.teams.find(t => t.id === view.teamId);
const partners = view => view.partners.join(" and ") || "nobody";
const time = () => h("p", { id: "timer", class: "lab-time", role: "timer" });
const placeName = n => ["1st", "2nd", "3rd"][n - 1] ?? `${n}th`;
/** What has been typed for this question, in case the page has to redraw. */
let draft = { key: "", text: "" };

function teamBar(view) {
  const team = myTeam(view);
  const members = team.memberIds.map(id => view.players.find(p => p.id === id)).filter(Boolean);
  return h("div", { class: "team-bar", style: `--skin: ${colourOf(team)}` },
    h("div", { class: "pair" }, members.map(p => h("span", { class: "face" }, p.photo ? h("img", { src: p.photo, alt: "" }) : illustration(p)))),
    h("b", {}, team.name), h("span", { class: "volts" }, `${team.score} volts`));
}

const ask = text => h("div", { class: "panel ask" }, text);

const choices = (task, send) => h("div", { class: "choices" }, task.options.map(option => h("button", {
  type: "button", class: "choice", disabled: task.chosen !== null, "aria-pressed": String(task.chosen === option.id), onclick: () => send("LockAnswer", option.id)
}, option.text)));

function numberForm(view, send) {
  const { task } = view;
  if (task.guess !== null) {
    return [h("h1", {}, task.guess.toLocaleString("en-GB", { useGrouping: task.guess > 2100 })), h("p", {}, `Locked in. Your answer is halfway between yours and ${partners(view)}'s.`)];
  }
  const key = `${view.round.number} ${view.number}`;
  if (draft.key !== key) {
    draft = { key, text: "" };
  }
  const input = h("input", { type: "text", id: "number", inputmode: "numeric", pattern: "[0-9 ,]*", autocomplete: "off", maxlength: 12, "aria-label": "Your guess", oninput: event => { draft.text = event.target.value; } });
  input.value = draft.text;
  return h("form", { class: "number", onsubmit: event => {
    event.preventDefault();
    const digits = input.value.replace(/\D/g, "");
    if (digits) {
      send("GuessNumber", Number(digits));
    }
  } }, input, task.unit && h("p", {}, task.unit), h("button", { type: "submit", class: "button" }, "Lock it in"));
}

function questionScreen(view, send) {
  const { task } = view;
  if (!task) {
    return h("p", {}, "You'll join in with the next question.");
  }
  const isIn = task.chosen !== null;
  const locked = isIn && h("p", { class: "good" }, "Locked in. Watch the TV.");
  switch (view.round.id) {
    case "SplitScreen":
      if (task.isLead && task.isAnswerer) {
        return [time(), ask(task.question), h("p", {}, view.partners.length ? `${partners(view)} isn't real, so you've got both halves.` : "You've got both halves."), choices(task, send), locked];
      }
      return task.isLead
        ? [time(), h("h1", {}, isIn ? "Answer locked in" : "You've got the question"), ask(task.question), h("p", {}, isIn ? "Let's hope they were listening." : `Read it out to ${partners(view)}, who has the answers.`)]
        : [time(), h("h1", {}, "You've got the answers"), h("p", {}, isIn ? "" : `Ask ${partners(view)} for the question, then tap the right one.`), choices(task, send), locked];
    case "NearestWins":
      return [time(), ask(task.question), numberForm(view, send)];
    case "BackYourPartner":
      return task.isAnswerer
        ? [time(), h("p", { class: "topic" }, task.topic), ask(task.question), h("p", {}, `There's ${task.stake} volts riding on you.`), choices(task, send), locked]
        : [time(), h("h1", {}, "Not a word!"), h("p", {}, `You bet ${task.stake} volts on ${partners(view)}. Now sit there and suffer.`)];
    case "Snap":
      return [time(), ask(task.question), h("p", {}, "No talking. You both have to be right."), choices(task, send), locked];
    default:
      return [time(), h("p", { class: "topic" }, task.topic), ask(task.question), h("p", {}, `Agree with ${partners(view)}. The first tap counts for you both.`), choices(task, send), locked];
  }
}

const wordCard = card => h("div", { class: "word-card" }, h("h1", {}, card.word), h("p", {}, "Don't say"), h("ul", {}, card.banned.map(word => h("li", {}, word))));

const SCREENS = {
  Teams: view => [h("h1", {}, "You've been stitched together!"), h("p", {}, `Your other head is ${partners(view)}. Go and sit together.`)],

  Intro: view => [h("p", {}, `Experiment ${view.round.number} of ${view.round.total}`), h("h1", {}, view.round.title), h("p", {}, view.round.rule)],

  Stake(view, send) {
    const { task } = view;
    if (!task?.stakes) {
      return [time(), h("h1", {}, "Look confident"), h("p", {}, `${partners(view)} is deciding how clever you are.`)];
    }
    return [time(), h("p", {}, "The topic is"), h("h1", {}, task.topic), h("p", {}, `How many volts will you bet on ${partners(view)} knowing the answer?`),
      h("div", { class: "stakes" }, task.stakes.map(stake => h("button", { type: "button", class: "choice", disabled: task.stake !== null, "aria-pressed": String(task.stake === stake), onclick: () => send("PlaceBet", stake) }, String(stake))))];
  },

  Pick(view, send) {
    const victim = view.task?.victim;
    if (!victim) {
      return [h("h1", {}, "Watch the TV")];
    }
    return [time(), h("h1", {}, `What will ${victim.name} hate?`), h("p", {}, "They get a question on it. Quietly agree, then tap one."),
      h("div", { class: "choices" }, victim.topics.map(topic => h("button", { type: "button", class: "choice", disabled: victim.topic !== null, "aria-pressed": String(topic === victim.topic), onclick: () => send("PickTopic", topic) }, topic)))];
  },

  Question: questionScreen,

  Reveal(view) {
    const { task } = view;
    if (!view.isShown || !task) {
      return [h("h1", {}, "Watch the TV"), h("p", {}, "The switch is about to be thrown.")];
    }
    const isGood = view.round.id === "NearestWins" ? task.gain > 0 : task.isRight;
    return [h("h1", {}, isGood ? "It's working!" : view.round.id === "NearestWins" ? "Not close enough" : "Slimed!"), h("p", { class: "gain" }, task.gain ? `${task.gain > 0 ? "+" : ""}${task.gain}` : "No volts")];
  },

  Ready: view => ({
    describe: [h("h1", {}, "You're describing"), h("p", {}, `Get ${partners(view)} to say the word on your phone, without saying any of the banned ones.`)],
    guess: [h("h1", {}, "You're guessing"), h("p", {}, `Listen to ${view.task?.describer}, and shout out your guesses.`)],
    listen: [h("h1", {}, "You're listening"), h("p", {}, `If ${view.task?.describer} says a banned word, hit your buzzer.`)]
  })[view.task?.role],

  Describe(view, send) {
    const { task } = view;
    if (task.role === "guess") {
      return [time(), h("h1", {}, "Shout out your guesses!"), h("p", {}, `${task.describer} will tap when you get one.`)];
    }
    if (!task.card) {
      return [time(), h("h1", {}, "No words left")];
    }
    return task.role === "describe"
      ? [time(), wordCard(task.card), h("div", { class: "two" }, h("button", { type: "button", class: "choice yes", onclick: () => send("FinishCard", task.cardNumber, true) }, "Got it"), h("button", { type: "button", class: "choice", onclick: () => send("FinishCard", task.cardNumber, false) }, "Pass"))]
      : [time(), wordCard(task.card), h("button", { type: "button", class: "buzz", onclick: () => send("BuzzCard", task.cardNumber) }, "Buzz!"), h("p", {}, "Only if they say one of those words, or the word itself.")];
  },

  TurnOver: () => [h("h1", {}, "Time's up"), h("p", {}, "Watch the TV.")],

  Dash(view, send) {
    const { task } = view;
    if (!task) {
      return [h("h1", {}, "Watch the TV")];
    }
    if (!task.isRunning) {
      return [time(), h("h1", {}, `${task.runner} has the brain`), h("p", {}, "You're next if they slip up, or get three in a row. Shout if you like.")];
    }
    return [time(), h("div", { class: "panel ask statement" }, task.statement ?? "You've done them all!"),
      task.statement && h("div", { class: "two" }, [["True", true], ["False", false]].map(([text, isTrue]) => h("button", { type: "button", class: `choice ${isTrue ? "yes" : "no"}`, onclick: () => send("AnswerDash", task.position, isTrue) }, text)))];
  },

  Scores: view => [h("h1", {}, `You're ${placeName(place(view))}`), h("p", { class: "gain" }, `${myTeam(view).score} volts`)],

  Winner: view => [h("h1", {}, place(view) === 1 ? "You're alive!" : `You came ${placeName(place(view))}`), h("p", { class: "gain" }, `${myTeam(view).score} volts`), h("p", {}, place(view) === 1 ? "The Doctor's greatest creation." : "Back in the spare parts drawer.")],

  PracticeOver: () => [h("h1", {}, "You're ready"), h("p", {}, "That's how it works. The real thing has more questions, and the volts count.")]
};

const place = view => view.standings.indexOf(view.teamId) + 1;
