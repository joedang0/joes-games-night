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

const LABELS = { truth: "Tell the truth", fake: "Make it up", tap: "Tap one", draw: "Draw", type: "Type it in", talk: "Your turn to talk", listen: "Listen", quiet: "Say nothing", watch: "Watch the TV", wait: "Nothing to do yet" };

/** The first thing on every screen: what kind of job it is, then exactly what to do. */
const job = (kind, title, ...lines) => h("div", { class: `job ${kind}` }, h("b", {}, LABELS[kind]), h("h1", {}, title), lines.filter(Boolean).map(line => h("p", {}, line)));
const watch = (title, ...lines) => job("watch", title, ...lines);
const question = (text, before) => h("div", { class: "panel ivory" }, before && h("p", {}, before), h("p", { class: "ask" }, text));
/** Says a tap has worked, and that it isn't final. */
const picked = what => h("p", { class: "picked", role: "status" }, h("b", {}, what), " You can still change it.");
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
    return [watch("Did they pick the same person?")];
  }
  const earned = exhibit.points.find(p => p.id === you.id)?.amount ?? 0;
  const isInPair = exhibit.pair.people.some(p => p.id === you.id);
  return [h("h1", {}, isInPair ? exhibit.pair.isMatch ? "You agree!" : "You don't agree!" : exhibit.pair.isMatch ? "They agree!" : "They don't agree!"), h("p", { class: "earned" }, earned ? `+${earned}` : "No points this time")];
}

/** Two or three lines to type, with a button that wakes up once there's something to send. */
function writing(id, view, send) {
  const box = h("textarea", { id: "label-text", rows: 3, placeholder: "Type what you think it is", maxlength: view.maxLetters, enterkeyhint: "send", "aria-label": "What do you think it is?" });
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
  return !restoring ? [job("wait", "Put your feet up", "There's no painting for you this time. The others are working."), time()]
    : restoring.sent ? [job("wait", "Done! Now wait for the others", "Don't tell anyone what it was."), time()] : null;
}

const takenDown = key => sentFrom.has(key) && h("p", { class: "message" }, "The host took your last one down. Try something else.");

const SCREENS = {
  Value(view, { send, redraw }) {
    const { exhibit } = view;
    const key = `amount ${exhibit.id}`;
    const isSent = view.amount !== null && !drafts.has(key);
    if (isSent) {
      return [job("wait", "Done! Now wait for the others", view.isYou ? "Don't tell anyone the real number." : "Your guess is in. You can still change it."), h("p", { class: "earned" }, view.amount.toLocaleString("en-GB")), time(),
        h("button", { type: "button", class: "button plain", onclick: () => { drafts.set(key, ""); redraw(); } }, "Change it")];
    }
    const box = h("input", { id: "amount", type: "text", inputmode: "numeric", pattern: "[0-9]*", maxlength: 6, placeholder: "?", autocomplete: "off", enterkeyhint: "send", "aria-label": exhibit.question });
    box.value = drafts.get(key) ?? "";
    const button = h("button", { type: "submit", class: "button", disabled: !box.value }, view.isYou ? "Send the real number" : "Send my guess");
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
    return [view.isYou ? job("truth", "Type the real number", "Everyone else is guessing it. Your best estimate will do.") : job("type", "Guess the number", "The nearest guess wins. Spot on scores double."), time(), question(view.isYou ? view.askedYou : exhibit.question),
      h("form", { class: "writing amount", onsubmit: submit }, box, button)];
  },

  Paint(view, { send, pad }) {
    const key = `paint ${view.restoring?.id}`;
    return restoringIdle(view, key) ?? [job("draw", "Paint your true answer to this", "No words or numbers. Somebody else has to work out what it is."), time(), takenDown(key), question(view.restoring.subject), pad(strokes => send("SubmitSketch", view.restoring.id, strokes))];
  },

  Describe(view, { send }) {
    const key = `describe ${view.restoring?.id}`;
    return restoringIdle(view, key) ?? [job("type", "What do you think this is?", "Somebody else painted it. The next person has to paint it again using only your words."), time(), takenDown(key), drawing(view.restoring.strokes), writing(view.restoring.id, view, send)];
  },

  Repaint(view, { send, pad }) {
    const key = `repaint ${view.restoring?.id}`;
    return restoringIdle(view, key) ?? [job("draw", "Paint what this says", "Do your best to put the painting back. No words or numbers."), time(), takenDown(key), question(view.restoring.description), pad(strokes => send("SubmitSketch", view.restoring.id, strokes))];
  },

  Unveil({ restoration, you, players }) {
    const name = players.find(p => p.id === you.id)?.name;
    const { work, isDone } = restoration;
    return work.playerId === you.id ? [isDone ? job("talk", "Tell everyone what it was meant to be", "This one was your painting.") : watch("This one was your painting", "See what happened to it.")]
      : isDone && [work.describedBy, work.repaintedBy].includes(name) ? [watch("You helped with that", "You should be very proud.")]
        : [watch(`${work.name}'s painting is being restored`)];
  },

  WorstVote(view, { send, redraw }) {
    if (!view.canGuess) {
      return [job("wait", "You can't vote this time", "You helped to ruin all of these. The others are voting.")];
    }
    const { pick, chosen } = picker("worst", view.guess, id => send("GuessLabel", id), redraw);
    return [job("tap", "Tap the worst one", "Whoever ruined it gets 50 points for each vote."), time(), chosen && picked("Your vote is in."), h("div", { class: "guesses sketches ruins" }, view.worst.map((work, i) => h("button", { type: "button", class: "guess", disabled: view.yourWork.includes(work.id), "aria-pressed": String(work.id === chosen), onclick: () => pick(work.id) },
      h("b", {}, "ABCDEFGHIJ"[i]), drawing(work.repainted), h("small", {}, view.yourWork.includes(work.id) ? "You helped with this" : `${work.name}'s`))))];
  },

  Worst({ worst, worstPoints, you, players }) {
    const earned = worstPoints.find(p => p.id === you.id)?.amount ?? 0;
    const name = players.find(p => p.id === you.id)?.name;
    return [h("h1", {}, worst.some(w => [w.describedBy, w.repaintedBy].includes(name)) ? "Yours was the worst!" : "The worst one is on the TV"), h("p", { class: "earned" }, earned ? `+${earned}` : "No points this time")];
  },

  Welcome: view => [job("wait", "The Museum of You", view.tutorial ? "This is a practice, so points don't count. A question will appear here in a moment." : "Listen to your host. Questions will appear here in a moment."), h("div", { class: "panel ivory" }, h("p", { class: "ask" }, "How to play"),
    h("ol", {}, h("li", {}, "Answer a question about yourself. Tell the truth."), h("li", {}, "Make up answers about other people."), h("li", {}, "Tap the answer you think is real.")),
    h("p", {}, "You score when you spot the real one, and when somebody believes your fake."))],

  PracticeOver: () => [job("wait", "You're ready", "That's how it works. In the real game there are more questions, and points count.")],

  Writing(view, { send, redraw, pad }) {
    if (view.tasks.length === 0) {
      return [job("wait", "You've just joined", "The others are writing. You'll be able to guess in a moment, and write in the next half.")];
    }
    const task = view.tasks.find(t => !t.sent);
    if (!task) {
      return [job("wait", "Done! Now wait for the others", "You've answered everything. Next, we'll guess which answers are real."), time()];
    }
    const number = view.tasks.indexOf(task) + 1;
    const wasTakenDown = sentFrom.has(task.id);
    const sent = () => { sentFrom.add(task.id); drafts.delete(task.id); };
    const heading = [
      view.tasks.length > 1 && h("p", { class: "quiet" }, `Question ${number} of ${view.tasks.length}`),
      task.isSecret ? job("truth", "This one is about you, and it's secret", "It goes on the TV without your name, and everyone guesses whose it is. Don't tell anyone.")
        : task.isAboutYou ? job("truth", "This one is about you", `${task.isDrawing ? "Draw" : "Write"} your real answer. Later, the others try to spot it among the fakes.`)
          : job("fake", `Pretend to be ${task.name}`, `${task.isDrawing ? "Draw" : "Write"} a fake answer that people will think is really ${task.name}'s. You score for each person you fool.`),
      time(),
      wasTakenDown && h("p", { class: "message" }, "The host took your last one down. Try something else."),
      question(task.question)
    ];
    if (task.isDrawing) {
      return [...heading, h("p", {}, "No words or numbers in your drawing."), pad(async strokes => {
        const accepted = await send("SubmitSketch", task.id, strokes);
        if (accepted) {
          sent();
        }
        return accepted;
      })];
    }
    const box = h("textarea", { id: "label-text", rows: 3, placeholder: task.isAboutYou ? "Type your real answer" : "Type your fake answer", maxlength: view.maxLetters, enterkeyhint: "send", "aria-label": task.question });
    box.value = drafts.get(task.id) ?? "";
    const button = h("button", { type: "submit", class: "button", disabled: !box.value.trim() }, task.isAboutYou ? "Send my real answer" : "Send my fake");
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
    return [...heading, h("form", { class: "writing", onsubmit: submit }, box, button)];
  },

  Perform({ exhibit, isYou }) {
    if (!isYou) {
      return [job("listen", exhibit.isDrawing ? `${exhibit.name} will explain some drawings` : `${exhibit.name} will read out some answers`, "Only one is real. Ask questions, and work out which.", "You'll tap your choice here in a moment."), question(exhibit.question)];
    }
    return [job("talk", exhibit.isDrawing ? "Explain all of these out loud" : "Read all of these out loud", "Make every one sound true. Don't give away which is your real one."), question(exhibit.question),
      h("div", { class: `guesses ${exhibit.isDrawing ? "sketches" : ""}` }, exhibit.answers.map((answer, i) => h("div", { class: "guess" }, h("b", {}, "ABCDE"[i]), answer.strokes ? drawing(answer.strokes) : h("span", {}, answer.text))))];
  },

  Sketch(view, { send, pad }) {
    const { exhibit } = view;
    if (view.sent) {
      sentFrom.add(exhibit.id);
      return [job("wait", "Done! Now wait for the others", "Don't let anyone see your drawing."), time()];
    }
    return [view.isYou ? job("draw", "Draw yourself", "Everyone else is drawing you too. You score for each person who spots yours, unless they all do. No words.") : job("draw", `Draw ${exhibit.name} from memory`, `Make it look like ${exhibit.name} drew it. You score for each person you fool. No words, and no peeking.`), time(),
      sentFrom.has(exhibit.id) && h("p", { class: "message" }, "The host took your last one down. Try something else."),
      pad(strokes => send("SubmitSketch", exhibit.id, strokes))];
  },

  Duel(view, { send, redraw }) {
    const { exhibit } = view;
    const { pick, chosen } = picker(exhibit.id, view.choice, id => send("ChooseInPair", id), redraw);
    const [one, two] = exhibit.pair.people;
    if (view.isYou) {
      return [job("tap", `Try to pick the same person as ${one.id === view.you.id ? two.name : one.name}`, "You both score if you match. Don't talk to each other."), time(), question(exhibit.question), chosen && picked("Your answer is in."), people(view, [one, two], chosen, pick)];
    }
    const bet = (id, text) => h("button", { type: "button", class: "guess bet", "aria-pressed": String(chosen === id), onclick: () => pick(id) }, text);
    return [job("tap", "Will they pick the same person?", `${one.name} and ${two.name} are secretly answering the question below. You score if you guess right.`), time(), question(exhibit.question), chosen && picked("Your bet is in."), h("div", { class: "guesses" }, bet("match", "Yes, they'll agree"), bet("clash", "No, they won't"))];
  },

  Heist(view, { send, redraw }) {
    const { pick, chosen } = picker("heist", view.target, id => send("Rob", id), redraw);
    return [job("tap", "Tap somebody to rob", `You steal up to ${view.loot} points from them. If anyone else picks them too, you both get nothing.`), time(), chosen && picked("You're robbing them."),
      people(view, view.scores.filter(s => s.id !== view.you.id), chosen, pick)];
  },

  HeistReveal(view) {
    const { robberies, isOver } = view.heist;
    if (!isOver) {
      return [watch("Who robbed who?")];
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
      return [job("quiet", "Keep a straight face", `Everyone is trying to spot your real ${exhibit.isDrawing ? "drawing" : "answer"}. You score for each person who does, unless they all do.`), question(exhibit.question)];
    }
    const { pick, chosen } = picker(exhibit.id, view.guess, id => send("GuessLabel", id), redraw);
    if (exhibit.isMystery) {
      return [view.isYou ? job("tap", "This is your answer! Tap somebody else", "Don't let anyone know it's yours.") : job("tap", "Tap the person who wrote this", "It's a real answer from somebody in the room."), time(), question(exhibit.clue, exhibit.question), chosen && picked("Your guess is in."),
        h("div", { class: "suspects" }, exhibit.answers.filter(a => a.id !== view.yours).map(answer => suspect(view, answer.suspectId, answer.text, answer.id === chosen, () => pick(answer.id))))];
    }
    return [exhibit.isForgery ? job("tap", `Tap the one ${exhibit.name} drew`, "The rest were drawn by other people.") : job("tap", `Tap ${exhibit.name}'s real ${exhibit.isDrawing ? "drawing" : "answer"}`, "Only one is real. The rest are made up."), time(), !exhibit.isForgery && question(exhibit.question), chosen && picked(`You picked ${"ABCDEFGHIJ"[exhibit.answers.findIndex(a => a.id === chosen)]}.`),
      h("div", { class: `guesses ${exhibit.isDrawing ? "sketches" : ""}` }, exhibit.answers.map((answer, i) => h("button", {
        type: "button", class: "guess", disabled: answer.id === view.yours, "aria-pressed": String(answer.id === chosen),
        onclick: () => pick(answer.id)
      }, h("b", {}, "ABCDEFGHIJ"[i]), answer.strokes ? drawing(answer.strokes) : h("span", {}, answer.text), answer.id === view.yours && h("small", {}, "Your fake"))))];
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
      return !exhibit.isRevealed ? [watch("What's the real number?", "The furthest guesses go first.")]
        : [h("h1", {}, exhibit.playerId === you.id ? "Now they know" : yours?.isNearest ? yours.amount === real ? "Spot on!" : "You were nearest!" : `It was ${real.toLocaleString("en-GB")}`), h("p", { class: "earned" }, won ? `+${won}` : "No points this time")];
    }
    if (!exhibit.isRevealed) {
      return [watch(exhibit.isMystery ? "Whose answer was it?" : "Which one was real?", exhibit.isMystery ? "People are ruled out one at a time." : "The fakes go first.")];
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
    : [watch("See how you'll all be remembered")],

  Finish(view) {
    tapped = { exhibit: null, answer: null };
    const prize = view.prizes.find(p => p.playerId === view.you.id);
    return [h("h1", {}, place(view) === 1 ? "You're the star attraction!" : `You came ${placeName(place(view))}`), h("p", { class: "earned" }, `${mine(view).score} points`),
      prize && h("div", { class: "panel ivory" }, h("p", {}, "Your prize"), h("p", { class: "ask" }, prize.title), h("p", {}, `You ${prize.why}.`.replace("You was", "You were")))];
  }
};

const mine = view => view.scores.find(s => s.id === view.you.id);
const place = view => view.scores.findIndex(s => s.id === view.you.id) + 1;
