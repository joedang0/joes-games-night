import { h, drawing, illustration } from "/shared/common.js";

/** Half-written answers, by exhibit, so nothing is lost if the page has to redraw. */
const drafts = new Map();
const sentFrom = new Set();
/** What's been tapped but hasn't come back from the server yet. */
let tapped = { exhibit: null, answer: null };

/** Only the parts that should redraw the phone. Somebody else finishing mustn't interrupt your typing. */
export const museumContent = view => JSON.stringify({ ...view, timer: null, ready: null, readyIds: null, players: view.tasks || ["Sketch", "Value", "Paint", "Describe", "Repaint"].includes(view.phase) ? view.players.find(p => p.id === view.you.id) : view.players });

/** Everything the museum shows on a phone. Pad makes a drawing pad that hands over its strokes. */
export function museumScreen(view, { send, redraw, pad }) {
  return SCREENS[view.phase](view, { send, redraw, pad }) ?? [];
}

const time = () => h("p", { id: "timer", class: "museum-time", role: "timer" });
const placeName = n => ["1st", "2nd", "3rd"][n - 1] ?? `${n}th`;

/** Shows a tap straight away, and takes it back if the server says no. */
function picker(key, saved, submit, redraw) {
  const pick = async id => {
    tapped = { exhibit: key, answer: id };
    redraw();
    if (!await submit(id)) {
      tapped = { exhibit: null, answer: null };
      redraw();
    }
  };
  return { pick, chosen: tapped.exhibit === key ? tapped.answer : saved };
}

function suspect(view, id, name, isChosen, onclick) {
  const player = view.players.find(p => p.id === id);
  return h("button", { type: "button", class: "suspect", "aria-pressed": String(isChosen), onclick },
    h("span", { class: "face" }, player?.photo ? h("img", { src: player.photo, alt: "" }) : illustration({ id })), name);
}

const people = (view, options, chosen, pick) => h("div", { class: `suspects ${options.length === 2 ? "two" : ""}` }, options.map(p => suspect(view, p.id, p.name, p.id === chosen, () => pick(p.id))));

function duelResult({ exhibit, you }) {
  if (!exhibit.isRevealed) {
    return [h("h1", {}, "Watch the TV"), h("p", {}, "Did they pick the same person?")];
  }
  const earned = exhibit.points.find(p => p.id === you.id)?.amount ?? 0;
  const isInPair = exhibit.pair.people.some(p => p.id === you.id);
  return [h("h1", {}, isInPair ? exhibit.pair.isMatch ? "You agree!" : "You don't agree!" : exhibit.pair.isMatch ? "They agree!" : "They don't agree!"), h("p", { class: "earned" }, earned ? `+${earned}` : "No points this time")];
}

/** Two or three lines to type, with a button that wakes up once there's something to send. */
function writing(id, view, send) {
  const box = h("textarea", { id: "label-text", rows: 3, maxlength: view.maxLetters, enterkeyhint: "send", "aria-label": "What do you think it is?" });
  box.value = drafts.get(id) ?? "";
  const button = h("button", { type: "submit", class: "button", disabled: !box.value.trim() }, "Send");
  box.addEventListener("input", () => { drafts.set(id, box.value); button.disabled = !box.value.trim(); });
  const submit = async event => {
    event.preventDefault();
    button.disabled = true;
    button.disabled = Boolean(await send("SubmitLabel", id, box.value));
  };
  box.addEventListener("keydown", event => { if (event.key === "Enter") { submit(event); } });
  return h("form", { class: "writing", onsubmit: submit }, box, button);
}

/** What somebody without a painting, or who has finished theirs, sees while the rest carry on. */
function restoringIdle({ restoring }, key) {
  if (restoring?.sent) {
    sentFrom.add(key);
  }
  return !restoring ? [h("h1", {}, "Put your feet up"), h("p", {}, "There's nothing for you to restore this time."), time()]
    : restoring.sent ? [h("h1", {}, "All done"), h("p", {}, "Don't tell anyone what it was. The rest are still working."), time()] : null;
}

const takenDown = key => sentFrom.has(key) && h("p", { class: "message" }, "The host took your last one down. Try something else.");

const SCREENS = {
  Value(view, { send, redraw }) {
    const { exhibit } = view;
    const key = `amount ${exhibit.id}`;
    const isSent = view.amount !== null && !drafts.has(key);
    if (isSent) {
      return [h("h1", {}, "It's in"), h("p", { class: "earned" }, view.amount.toLocaleString("en-GB")), h("p", {}, view.isYou ? "Don't tell anyone. Look mysterious." : "You can change your mind until the reveal."), time(),
        h("button", { type: "button", class: "button plain", onclick: () => { drafts.set(key, ""); redraw(); } }, "Change it")];
    }
    const box = h("input", { id: "amount", type: "text", inputmode: "numeric", pattern: "[0-9]*", maxlength: 6, autocomplete: "off", enterkeyhint: "send", "aria-label": exhibit.question });
    box.value = drafts.get(key) ?? "";
    const button = h("button", { type: "submit", class: "button", disabled: !box.value }, "Send");
    box.addEventListener("input", () => { box.value = box.value.replace(/\D/g, ""); drafts.set(key, box.value); button.disabled = !box.value; });
    const submit = async event => {
      event.preventDefault();
      button.disabled = true;
      if (box.value && await send("Appraise", Number(box.value))) {
        drafts.delete(key);
        redraw();
      } else {
        button.disabled = !box.value;
      }
    };
    return [time(), h("h1", { class: view.isYou ? "truth" : "" }, view.isYou ? "About you: tell the truth" : "Guess the number"), h("div", { class: "panel ivory" }, h("p", { class: "ask" }, view.isYou ? view.askedYou : exhibit.question)),
      h("form", { class: "writing amount", onsubmit: submit }, box, button), h("p", { class: "quiet" }, view.isYou ? "Your best estimate will do." : "The nearest guess scores, and spot on scores double.")];
  },

  Paint(view, { send, pad }) {
    const key = `paint ${view.restoring?.id}`;
    return restoringIdle(view, key) ?? [time(), h("h1", { class: "truth" }, "Paint something true"), takenDown(key), h("div", { class: "panel ivory" }, h("p", { class: "ask" }, view.restoring.subject)),
      h("p", {}, "No writing. Somebody else has to work out what it is."), pad(strokes => send("SubmitSketch", view.restoring.id, strokes))];
  },

  Describe(view, { send }) {
    const key = `describe ${view.restoring?.id}`;
    return restoringIdle(view, key) ?? [time(), h("h1", {}, "What do you think this is?"), takenDown(key), drawing(view.restoring.strokes), writing(view.restoring.id, view, send), h("p", { class: "quiet" }, "Somebody has to paint it again from your words.")];
  },

  Repaint(view, { send, pad }) {
    const key = `repaint ${view.restoring?.id}`;
    return restoringIdle(view, key) ?? [time(), h("h1", {}, "Paint this"), takenDown(key), h("div", { class: "panel ivory" }, h("p", { class: "ask" }, view.restoring.description)), h("p", {}, "That's all that's left of the original. No writing."), pad(strokes => send("SubmitSketch", view.restoring.id, strokes))];
  },

  Unveil({ restoration, you, players }) {
    const name = players.find(p => p.id === you.id)?.name;
    const { work, isDone } = restoration;
    return work.playerId === you.id ? [h("h1", { class: "truth" }, "This one was yours!"), h("p", {}, isDone ? "Tell everyone what it was meant to be." : "Watch the TV, and brace yourself.")]
      : isDone && [work.describedBy, work.repaintedBy].includes(name) ? [h("h1", {}, "You helped with that"), h("p", {}, "You should be very proud.")]
        : [h("h1", {}, "Watch the TV"), h("p", {}, `${work.name}'s painting is being restored.`)];
  },

  WorstVote(view, { send, redraw }) {
    if (!view.canGuess) {
      return [h("h1", {}, "You ruined too many"), h("p", {}, "You had a hand in all of these, so you can't vote.")];
    }
    const { pick, chosen } = picker("worst", view.guess, id => send("GuessLabel", id), redraw);
    return [h("h1", {}, "Which is the worst?"), time(), h("div", { class: "guesses sketches ruins" }, view.worst.map((work, i) => h("button", { type: "button", class: "guess", disabled: view.yourWork.includes(work.id), "aria-pressed": String(work.id === chosen), onclick: () => pick(work.id) },
      h("b", {}, "ABCDEFGHIJ"[i]), drawing(work.repainted), h("small", {}, view.yourWork.includes(work.id) ? "You helped with this" : `${work.name}'s`)))),
    h("p", { class: "quiet" }, chosen ? "You can change your mind until it's announced." : "Tap the one that made you laugh the most.")];
  },

  Worst({ worst, worstPoints, you, players }) {
    const earned = worstPoints.find(p => p.id === you.id)?.amount ?? 0;
    const name = players.find(p => p.id === you.id)?.name;
    return [h("h1", {}, worst.some(w => [w.describedBy, w.repaintedBy].includes(name)) ? "Yours was the worst!" : "The worst is on the TV"), h("p", { class: "earned" }, earned ? `+${earned}` : "No points this time")];
  },

  Welcome: view => view.tutorial ? [h("h1", {}, "The Museum of You"), h("p", {}, "You'll get one question to answer in a moment.")] : [h("h1", {}, "The Museum of You"), h("div", { class: "panel ivory" },
    h("p", {}, "It's the year 2526, and you're an exhibit."),
    h("ol", {}, h("li", {}, "Write one true answer about yourself."), h("li", {}, "Write two fakes about other people."), h("li", {}, "Read out your labels, and spot everyone else's real one.")),
    h("p", {}, "You score for finding the truth, and for everyone your fakes fool."))],

  PracticeOver: () => [h("h1", {}, "You're ready"), h("p", {}, "That's how it works. The real game starts in a moment, with more questions and points that count.")],

  Writing(view, { send, redraw, pad }) {
    if (view.tasks.length === 0) {
      return [h("h1", {}, "Just in time"), h("p", {}, "The labels are already being written. You can still guess, and you'll be an exhibit in the next half.")];
    }
    const task = view.tasks.find(t => !t.sent);
    if (!task) {
      return [h("h1", {}, "All done"), h("p", {}, "The museum opens when everyone has finished."), time()];
    }
    const number = view.tasks.indexOf(task) + 1;
    const wasTakenDown = sentFrom.has(task.id);
    const sent = () => { sentFrom.add(task.id); drafts.delete(task.id); };
    const heading = [
      h("p", { class: "quiet" }, `${number} of ${view.tasks.length}`), time(),
      h("h1", { class: task.isAboutYou ? "truth" : "" }, task.isSecret ? "Shh! A secret one about you" : task.isAboutYou ? "About you: tell the truth" : `About ${task.name}: make it up`),
      wasTakenDown && h("p", { class: "message" }, "The host took your last one down. Try something else."),
      h("div", { class: "panel ivory" }, h("p", { class: "ask" }, task.question))
    ];
    if (task.isDrawing) {
      return [...heading, h("p", {}, task.isAboutYou ? "Draw what's really true for you. No writing." : `Draw what ${task.name} might have drawn. No writing.`), pad(async strokes => {
        const accepted = await send("SubmitSketch", task.id, strokes);
        if (accepted) {
          sent();
        }
        return accepted;
      })];
    }
    const box = h("textarea", { id: "label-text", rows: 3, maxlength: view.maxLetters, enterkeyhint: "send", "aria-label": task.question });
    box.value = drafts.get(task.id) ?? "";
    const button = h("button", { type: "submit", class: "button", disabled: !box.value.trim() }, "Send");
    box.addEventListener("input", () => { drafts.set(task.id, box.value); button.disabled = !box.value.trim(); });
    const submit = async event => {
      event.preventDefault();
      button.disabled = true;
      if (await send("SubmitLabel", task.id, box.value)) {
        sent();
      } else {
        button.disabled = false;
      }
    };
    box.addEventListener("keydown", event => { if (event.key === "Enter") { submit(event); } });
    return [...heading, h("form", { class: "writing", onsubmit: submit }, box, button),
      h("p", { class: "quiet" }, task.isSecret ? "Tell the truth. This goes on show without your name, and everyone guesses whose it is. Don't let on." : task.isAboutYou ? "Short and surprising is best." : `If people think it's real, you score. ${task.name} will see it too.`)];
  },

  Perform({ exhibit, isYou }) {
    if (!isYou) {
      return [h("h1", {}, `${exhibit.name} is on show`), h("div", { class: "panel ivory" }, h("p", { class: "ask" }, exhibit.question)), h("p", {}, "Listen carefully, and ask awkward questions. You'll choose in a moment.")];
    }
    return [h("h1", { class: "truth" }, "You're on!"), h("p", {}, exhibit.isDrawing ? "Explain every drawing as if you did them all." : "Read them all out as if every one is true."),
      h("div", { class: "panel ivory" }, h("p", { class: "ask" }, exhibit.question)),
      h("div", { class: `guesses ${exhibit.isDrawing ? "sketches" : ""}` }, exhibit.answers.map((answer, i) => h("div", { class: "guess" }, h("b", {}, "ABCDE"[i]), answer.strokes ? drawing(answer.strokes) : h("span", {}, answer.text))))];
  },

  Sketch(view, { send, pad }) {
    const { exhibit } = view;
    if (view.sent) {
      sentFrom.add(exhibit.id);
      return [h("h1", {}, "It's in"), h("p", {}, "Don't let anyone see it. The portraits go up in a moment."), time()];
    }
    return [time(), h("h1", { class: view.isYou ? "truth" : "" }, view.isYou ? "Draw yourself" : `Draw ${exhibit.name}`),
      sentFrom.has(exhibit.id) && h("p", { class: "message" }, "The host took your last one down. Try something else."),
      h("p", {}, view.isYou ? "You score for each person who spots yours, unless they all do. No writing." : "From memory, and no peeking. You score if anyone thinks yours is the real self-portrait. No writing."),
      pad(strokes => send("SubmitSketch", exhibit.id, strokes))];
  },

  Duel(view, { send, redraw }) {
    const { exhibit } = view;
    const { pick, chosen } = picker(exhibit.id, view.choice, id => send("ChooseInPair", id), redraw);
    const [one, two] = exhibit.pair.people;
    if (view.isYou) {
      return [h("p", { class: "quiet" }, "You're the double act. No conferring!"), time(), h("h1", { class: "truth" }, exhibit.question),
        people(view, [one, two], chosen, pick), h("p", {}, "You each score if you both pick the same person.")];
    }
    const bet = (id, text) => h("button", { type: "button", class: "guess bet", "aria-pressed": String(chosen === id), onclick: () => pick(id) }, text);
    return [h("p", { class: "quiet" }, `${one.name} and ${two.name} are both answering this:`), time(), h("div", { class: "panel ivory" }, h("p", { class: "ask" }, exhibit.question)),
      h("h1", {}, "Will they pick the same person?"), h("div", { class: "guesses" }, bet("match", "Yes, they'll agree"), bet("clash", "No, they won't"))];
  },

  Heist(view, { send, redraw }) {
    const { pick, chosen } = picker("heist", view.target, id => send("Rob", id), redraw);
    return [h("h1", {}, "Who will you rob?"), time(), h("p", {}, `Steal ${view.loot} points, but only if nobody else picks the same person.`),
      people(view, view.scores.filter(s => s.id !== view.you.id), chosen, pick)];
  },

  HeistReveal(view) {
    const { robberies, isOver } = view.heist;
    if (!isOver) {
      return [h("h1", {}, "Watch the TV"), h("p", {}, "The lights are back on.")];
    }
    const yours = robberies.find(r => r.thiefIds.includes(view.you.id));
    const against = robberies.find(r => r.targetId === view.you.id && r.amount > 0);
    const nameOf = id => view.players.find(p => p.id === id)?.name ?? "Somebody";
    const change = (yours?.amount ?? 0) - (against?.amount ?? 0);
    return [h("h1", {}, !yours ? "You stayed out of it" : yours.amount ? "You got away with it" : yours.thiefIds.length > 1 ? "You bumped into someone" : "Their pockets were empty"),
      h("p", { class: "earned" }, change > 0 ? `+${change}` : String(change)), against && h("p", {}, `${nameOf(against.thiefIds[0])} robbed you of ${against.amount}.`)];
  },

  Guess(view, { send, redraw }) {
    const { exhibit } = view;
    if (!view.canGuess) {
      return [h("h1", {}, "You're on show"), h("div", { class: "panel ivory" }, h("p", { class: "ask" }, exhibit.question)),
        h("p", {}, `Keep a straight face. You score for each person who finds your real ${exhibit.isForgery ? "drawing" : "answer"}, unless they all do.`)];
    }
    const { pick, chosen } = picker(exhibit.id, view.guess, id => send("GuessLabel", id), redraw);
    if (exhibit.isMystery) {
      return [h("p", { class: "quiet" }, exhibit.question), time(), h("div", { class: "panel ivory" }, h("p", { class: "ask" }, exhibit.clue)),
        h("h1", {}, "Whose answer is this?"), view.isYou && h("p", { class: "secret" }, "It's yours! Pick somebody else, so nobody suspects."),
        h("div", { class: "suspects" }, exhibit.answers.filter(a => a.id !== view.yours).map(answer => suspect(view, answer.suspectId, answer.text, answer.id === chosen, () => pick(answer.id))))];
    }
    return [h("p", { class: "quiet" }, exhibit.isForgery ? "The rest are forgeries." : `Which is ${exhibit.name}'s real answer?`), time(), h("h1", {}, exhibit.isForgery ? `Which did ${exhibit.name} draw?` : exhibit.question),
      h("div", { class: `guesses ${exhibit.isDrawing ? "sketches" : ""}` }, exhibit.answers.map((answer, i) => h("button", {
        type: "button", class: "guess", disabled: answer.id === view.yours, "aria-pressed": String(answer.id === chosen),
        onclick: () => pick(answer.id)
      }, h("b", {}, "ABCDEFGHIJ"[i]), answer.strokes ? drawing(answer.strokes) : h("span", {}, answer.text), answer.id === view.yours && h("small", {}, "Yours")))),
      h("p", { class: "quiet" }, chosen ? "You can change your mind until the reveal." : "Tap the one you believe.")];
  },

  Reveal(view) {
    const { exhibit, you } = view;
    if (exhibit.pair) {
      return duelResult(view);
    }
    if (exhibit.valuation) {
      const { guesses, real } = exhibit.valuation;
      const yours = guesses.find(g => g.id === you.id);
      const won = exhibit.points?.find(p => p.id === you.id)?.amount;
      return !exhibit.isRevealed ? [h("h1", {}, "Watch the TV"), h("p", {}, "The worst guesses are going first.")]
        : [h("h1", {}, exhibit.playerId === you.id ? "Now they know" : yours?.isNearest ? yours.amount === real ? "Spot on!" : "You were nearest!" : `It was ${real.toLocaleString("en-GB")}`), h("p", { class: "earned" }, won ? `+${won}` : "No points this time")];
    }
    if (!exhibit.isRevealed) {
      return [h("h1", {}, "Watch the TV"), h("p", {}, exhibit.isMystery ? "Suspects are being ruled out." : "The fakes are coming down.")];
    }
    const truth = exhibit.answers.find(a => a.isTrue);
    const earned = exhibit.points.find(p => p.id === you.id)?.amount ?? 0;
    const fooled = exhibit.answers.filter(a => !a.isTrue && a.authors.includes(view.players.find(p => p.id === you.id).name)).flatMap(a => a.believers).length;
    const title = exhibit.playerId === you.id ? `${truth.believers.length} found the real you` : truth.believers.includes(you.id) ? "You spotted it" : exhibit.isMystery ? `It was ${exhibit.name}` : "You were fooled";
    return [h("h1", {}, title), h("p", { class: "earned" }, earned ? `+${earned}` : "No points this time"),
      fooled > 0 && h("p", {}, `Your fake fooled ${fooled} ${fooled === 1 ? "person" : "people"}.`),
      h("div", { class: "panel ivory" }, h("p", {}, exhibit.question), truth.strokes ? drawing(truth.strokes) : h("p", { class: "ask" }, exhibit.clue ?? truth.text))];
  },

  Scores: view => [h("h1", {}, `You're ${placeName(place(view))}`), h("p", { class: "earned" }, `${mine(view).score} points`), h("p", {}, "Everything is worth double in the second half.")],

  Statues: view => view.statue?.playerId === view.you.id
    ? [h("h1", {}, "That's you!"), h("p", {}, "This is how you'll be remembered. Sorry.")]
    : [h("h1", {}, "Watch the TV"), h("p", {}, "The museum has decided what to remember about everyone.")],

  Finish(view) {
    tapped = { exhibit: null, answer: null };
    const prize = view.prizes.find(p => p.playerId === view.you.id);
    return [h("h1", {}, place(view) === 1 ? "You're the star attraction!" : `You came ${placeName(place(view))}`), h("p", { class: "earned" }, `${mine(view).score} points`),
      prize && h("div", { class: "panel ivory" }, h("p", {}, "Your prize"), h("p", { class: "ask" }, prize.title), h("p", {}, `You ${prize.why}.`.replace("You was", "You were")))];
  }
};

const mine = view => view.scores.find(s => s.id === view.you.id);
const place = view => view.scores.findIndex(s => s.id === view.you.id) + 1;
