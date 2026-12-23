import { h, drawing, illustration } from "/shared/common.js";

/** Half-written answers, by exhibit, so nothing is lost if the page has to redraw. */
const drafts = new Map();
const sentFrom = new Set();
/** What's been tapped but hasn't come back from the server yet. */
let tapped = { exhibit: null, answer: null };

/** Only the parts that should redraw the phone. Somebody else finishing mustn't interrupt your typing. */
export const museumContent = view => JSON.stringify({ ...view, timer: null, ready: null, readyIds: null, players: view.tasks ? view.players.find(p => p.id === view.you.id) : view.players });

/** Everything the museum shows on a phone. Pad makes a drawing pad that hands over its strokes. */
export function museumScreen(view, { send, redraw, pad }) {
  return SCREENS[view.phase](view, { send, redraw, pad }) ?? [];
}

const time = () => h("p", { id: "timer", class: "museum-time", role: "timer" });
const placeName = n => ["1st", "2nd", "3rd"][n - 1] ?? `${n}th`;

const SCREENS = {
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

  Guess(view, { send, redraw }) {
    const { exhibit } = view;
    if (!view.canGuess) {
      return [h("h1", {}, "You're on show"), h("div", { class: "panel ivory" }, h("p", { class: "ask" }, exhibit.question)),
        h("p", {}, "Keep a straight face. You score for each person who finds your real answer, unless they all do.")];
    }
    const pick = async answer => {
      tapped = { exhibit: exhibit.id, answer: answer.id };
      redraw();
      if (!await send("GuessLabel", answer.id)) {
        tapped = { exhibit: null, answer: null };
        redraw();
      }
    };
    const chosen = tapped.exhibit === exhibit.id ? tapped.answer : view.guess;
    if (exhibit.isMystery) {
      return [h("p", { class: "quiet" }, exhibit.question), time(), h("div", { class: "panel ivory" }, h("p", { class: "ask" }, exhibit.clue)),
        h("h1", {}, "Whose answer is this?"), view.isYou && h("p", { class: "secret" }, "It's yours! Pick somebody else, so nobody suspects."),
        h("div", { class: "suspects" }, exhibit.answers.filter(a => a.id !== view.yours).map(answer => {
          const player = view.players.find(p => p.id === answer.suspectId);
          return h("button", { type: "button", class: "suspect", "aria-pressed": String(answer.id === chosen), onclick: () => pick(answer) },
            h("span", { class: "face" }, player?.photo ? h("img", { src: player.photo, alt: "" }) : illustration({ id: answer.suspectId })), answer.text);
        }))];
    }
    return [h("p", { class: "quiet" }, `Which is ${exhibit.name}'s real answer?`), time(), h("h1", {}, exhibit.question),
      h("div", { class: `guesses ${exhibit.isDrawing ? "sketches" : ""}` }, exhibit.answers.map((answer, i) => h("button", {
        type: "button", class: "guess", disabled: answer.id === view.yours, "aria-pressed": String(answer.id === chosen),
        onclick: () => pick(answer)
      }, h("b", {}, "ABCDE"[i]), answer.strokes ? drawing(answer.strokes) : h("span", {}, answer.text), answer.id === view.yours && h("small", {}, "Yours")))),
      h("p", { class: "quiet" }, chosen ? "You can change your mind until the reveal." : "Tap the one you believe.")];
  },

  Reveal(view) {
    const { exhibit, you } = view;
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
    const prize = view.prizes.find(p => p.playerId === view.you.id);
    return [h("h1", {}, place(view) === 1 ? "You're the star attraction!" : `You came ${placeName(place(view))}`), h("p", { class: "earned" }, `${mine(view).score} points`),
      prize && h("div", { class: "panel ivory" }, h("p", {}, "Your prize"), h("p", { class: "ask" }, prize.title), h("p", {}, `You ${prize.why}.`.replace("You was", "You were")))];
  }
};

const mine = view => view.scores.find(s => s.id === view.you.id);
const place = view => view.scores.findIndex(s => s.id === view.you.id) + 1;
