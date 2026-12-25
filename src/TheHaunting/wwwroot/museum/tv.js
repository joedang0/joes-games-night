import { h, clock, createTimer, drawing, illustration } from "/shared/common.js";
import { play } from "/tv/sound.js";
import { setMusic } from "/tv/music.js";
import { countUp, fadeAway, pop } from "/shared/motion.js";
import { createGallery, MYSTERY } from "./gallery.js";

const LETTERS = "ABCDEFGHIJ";
const PRAISE = ["Good as new", "Nobody will notice", "Museum quality", "Expertly done"];
const WHERE = { phones: "On your phones", listen: "Listen", watch: "Watch the TV" };
const FAKE_WORDS = ["Fake", "Forgery", "Nonsense", "Utter fib"];

/** Draws the museum over the top of the normal TV page. Call update with every view, and stop when it's over. */
export function createMuseum(root) {
  let view = null;
  let gallery = null;
  let frame = null;
  let lastDraw = 0;
  let slowFrames = 0;
  let scene = "";
  let cards = new Map();
  let lastTick = null;
  let excitedUntil = 0;
  const panel = h("div", { class: "panel-layer" });
  const timer = h("div", { class: "clock", role: "timer" });
  const ready = h("div", { class: "ready" });
  const fromId = (words, id) => words[[...id].reduce((sum, letter) => sum + letter.charCodeAt(0), 0) % words.length];
  const todo = h("div", { class: "todo", role: "status" });
  let shownTodo = "";

  const setTimer = createTimer((seconds, paused) => {
    timer.textContent = seconds === null ? "" : clock(seconds);
    timer.classList.toggle("urgent", seconds !== null && seconds <= 10);
    timer.classList.toggle("paused", paused);
    const whole = seconds === null ? null : Math.ceil(seconds);
    if (view && whole !== lastTick && !paused && whole !== null && whole <= 5) {
      play(whole > 0 ? "tick" : lastTick === 1 ? "bell" : "");
      pop(timer);
    }
    lastTick = whole;
  });

  function update(newView) {
    const isNew = !view;
    view = newView;
    root.hidden = false;
    if (isNew) {
      gallery ??= createGallery();
      root.replaceChildren(gallery.canvas, h("div", { class: "vignette" }), panel, timer, ready, todo);
      // The brass plates are drawn with the page's fonts, so those have to be ready first.
      document.fonts.load("700 20px Alegreya").finally(() => { if (view) { gallery.setCast(view.players); arrangeSheets(); } });
    } else {
      gallery.setCast(view.players);
    }
    root.dataset.phase = view.phase;
    setTimer(view.timer);
    showReady();
    showTodo();
    const { exhibit, statue } = view;
    const latest = [["Perform", "Duel", "Reveal"].includes(view.phase) ? "Guess" : view.phase, view.half, exhibit?.id, statue?.playerId, view.restoration?.work.id].join();
    // Anything on screen that is secret again is left over from before the host went back.
    const wentBack = exhibit?.answers.some(a => a.isTrue === null && cards.get(a.id)?.classList.contains("shown"))
      || exhibit?.pair?.people.some(p => !p.choice && panel.querySelector(`.duel .shown[data-id="${CSS.escape(p.id)}"]`));
    if (latest !== scene || wentBack) {
      scene = latest;
      cards = new Map();
      excitedUntil = 0;
      fadeAway(panel);
      panel.replaceChildren(...[PANELS[view.phase]?.(view)].flat().filter(Boolean));
      play({ Welcome: "gong", Writing: "bell", Perform: "whoosh", Guess: "toll", Sketch: "bell", Duel: "warning", Heist: "powerDown", HeistReveal: "snap", Scores: "fanfare", Statues: "toll", Finish: "cheer", PracticeOver: "fanfare", Value: "bell", Paint: "thunder", Describe: "bell", Repaint: "splat", Unveil: "whoosh", WorstVote: "toll", Worst: "fanfare" }[view.phase]);
      play(view.phase === "Worst" ? "cheer" : "", 0.4);
      if (view.phase === "Finish") {
        play("fanfare", 0.4);
      }
    }
    arrangeSheets();
    if (view.heist) {
      updateHeist(view.heist);
    }
    if (view.restoration) {
      updateRestoration(view.restoration);
    }
    if (exhibit) {
      updateLabels(exhibit);
    }
    const mood = { Reveal: exhibit?.isRevealed ? "gallery" : "hush", Perform: "hush", Duel: "hush", Value: "gallery", Heist: "hush", HeistReveal: "hush", Guess: exhibit?.isMystery ? "hush" : "gallery", Finish: "result" }[view.phase] ?? "gallery";
    setMusic(view.musicOff || view.paused ? null : "museum", mood);
    frame ??= requestAnimationFrame(draw);
  }

  function arrangeSheets() {
    if (view.exhibit?.isMystery) {
      gallery.unmask(view.exhibit.isRevealed ? view.players.find(p => p.id === view.exhibit.playerId) : null);
    } else if (view.exhibit && view.phase !== "Sketch") {
      gallery.uncover(view.exhibit.playerId);
    }
    if (view.half === 2 || view.phase === "Scores") {
      gallery.uncover();
    }
    if (view.phase === "Finish") {
      gallery.crown(view.scores[0].id);
    }
  }

  /** What everyone should be doing right now. It only moves when it changes, so it catches the eye. */
  function showTodo() {
    const words = JSON.stringify([view.todo, Boolean(view.tutorial)]);
    todo.hidden = !view.todo;
    if (words === shownTodo) {
      return;
    }
    shownTodo = words;
    if (view.todo) {
      todo.className = `todo ${view.todo.where}`;
      todo.replaceChildren(h("h2", {}, WHERE[view.todo.where], view.tutorial && h("small", {}, "Practice")),
        ...view.todo.jobs.map(({ who, text }) => h("p", {}, who && h("b", {}, `${who}: `), text)));
      todo.getAnimations().forEach(a => a.cancel());
      todo.animate([{ opacity: 0, scale: .85 }, { opacity: 1, scale: 1.04, offset: .7 }, { opacity: 1, scale: 1 }], { duration: 500, delay: 250, easing: "ease-out", fill: "backwards" });
    }
  }

  function showReady() {
    const before = new Set([...ready.querySelectorAll(".done")].map(v => v.dataset.key));
    const hadAnyone = ready.childElementCount > 0;
    const waiting = view.ready ? view.players.filter(p => !view.readyIds.includes(p.id)) : [];
    const left = view.ready ? view.ready.total - view.ready.done : 0;
    const caption = !view.ready ? null : left === 0 ? "Everyone's done!" : left <= 2 && waiting.length === left ? `Waiting for ${waiting.map(p => p.name).join(" and ")}` : `${view.ready.done} of ${view.ready.total} done`;
    ready.replaceChildren(...view.ready ? [h("p", {}, caption), ...view.players.map(p => h("div", { class: `visitor ${view.readyIds.includes(p.id) ? "done" : ""}`, "data-key": p.id }, face(p)))] : []);
    if (hadAnyone) {
      ready.querySelectorAll(".done").forEach(v => before.has(v.dataset.key) || pop(v, 1.5, 450));
    }
  }

  // ---------- The labels on the wall ----------

  const face = player => h("span", { class: "face" }, player.photo ? h("img", { src: player.photo, alt: player.name }) : illustration(player));

  const heading = exhibit => h("p", { class: "number" }, `Exhibit ${exhibit.number} of ${exhibit.total}${view.half === 2 ? ", double points" : ""}`);

  const playerOf = id => view.players.find(p => p.id === id);
  const faces = ids => ids.map(playerOf).filter(Boolean).map(face);

  /** Two people, what each of them chose, and who thought they'd agree. */
  function duelPanel({ exhibit }) {
    const person = ({ id, name }) => h("div", { class: "person", "data-id": id }, playerOf(id) && face(playerOf(id)), h("h2", {}, name), h("div", { class: "choice" }, "?"));
    const [one, two] = exhibit.pair.people;
    return h("section", { class: "duel" }, heading(exhibit), h("h1", {}, exhibit.question),
      h("div", { class: "pair" }, person(one), h("div", { class: "verdict" }, h("b", {}, "Will they agree?")), person(two)),
      h("div", { class: "bets" }), h("div", { class: "points" }));
  }

  function updateDuel(exhibit) {
    const { pair } = exhibit;
    const section = panel.querySelector(".duel");
    for (const { id, choice } of pair.people) {
      const person = section.querySelector(`[data-id="${CSS.escape(id)}"]`);
      if (choice && !person.classList.contains("shown")) {
        person.classList.add("shown");
        const chosen = playerOf(choice);
        person.querySelector(".choice").replaceChildren(...[chosen && face(chosen), h("span", {}, "says ", h("b", {}, pair.people.find(p => p.id === choice).name))].filter(Boolean));
        play("slam");
        play(exhibit.isRevealed ? "" : "drumroll", 2.4);
      }
    }
    if (exhibit.isRevealed && !section.classList.contains("finished")) {
      section.classList.add("finished", pair.isMatch ? "matched" : "clashed");
      section.querySelector(".verdict b").textContent = pair.isMatch ? "They agree!" : "They don't agree!";
      const bet = (text, ids, isRight) => h("div", { class: isRight ? "right" : "" }, h("p", {}, text), h("div", {}, ids.length ? faces(ids) : "Nobody"));
      section.querySelector(".bets").replaceChildren(bet("Said they'd agree", pair.saidMatch, pair.isMatch), bet("Said they wouldn't", pair.saidClash, !pair.isMatch));
      showPoints(section, exhibit);
      play(pair.isMatch ? "fanfare" : "wrong", 0.3);
      play("cheer", 0.4);
      excitedUntil = performance.now() + 5000;
    }
  }

  const showPoints = (section, exhibit) => section.querySelector(".points").replaceChildren(...exhibit.points.map((p, i) => h("span", { style: `--n: ${i}` }, `${p.name} `, h("b", {}, `+${p.amount}`))));

  function updateHeist({ robberies }) {
    const list = panel.querySelector(".robberies");
    for (const robbery of robberies.slice(list.childElementCount)) {
      const names = robbery.thiefIds.map(playerOf).filter(Boolean).map(p => p.name);
      const target = playerOf(robbery.targetId);
      const isBump = robbery.thiefIds.length > 1;
      const thieves = names.length > 2 ? `${names.length} people` : names.length > 1 ? names.join(" and ") : names[0] ?? "Somebody";
      const text = isBump ? `${thieves} ${names.length === 2 ? "both" : "all"} tried ${target.name}` : robbery.amount ? `${thieves} robbed ${target.name}` : `${thieves} robbed ${target.name}, who had nothing`;
      list.append(h("li", { class: robbery.amount ? "success" : "bump" }, h("div", { class: "thieves" }, faces(robbery.thiefIds)), h("p", {}, text), h("b", {}, robbery.amount ? `+${robbery.amount}` : "0"), face(target)));
      play(robbery.amount ? "whoosh" : "boing");
      play(robbery.amount ? "pop" : "wrong", 0.35);
    }
  }

  /** Everybody's guesses in order, like price tickets, with the real number underneath. */
  function valuationPanel({ exhibit }) {
    return h("section", { class: "exhibit valuation" }, heading(exhibit), h("h1", { class: exhibit.question.length > 42 ? "long" : "" }, exhibit.question),
      h("div", { class: "prices" }, exhibit.valuation.guesses ? exhibit.valuation.guesses.map((g, i) => h("div", { class: "price", "data-id": g.id, style: `--n: ${i}` }, playerOf(g.id) && face(playerOf(g.id)), h("span", {}, g.name), h("b", {}, g.amount.toLocaleString("en-GB"))))
        : null),
      h("div", { class: "real-number" }, h("span", {}, "The real number"), h("b", {}, "?")), h("div", { class: "points" }));
  }

  function updateValuation(exhibit) {
    const section = panel.querySelector(".valuation");
    const { guesses, real } = exhibit.valuation;
    if (!guesses) {
      return;
    }
    for (const guess of guesses) {
      const price = section.querySelector(`.price[data-id="${CSS.escape(guess.id)}"]`);
      if (guess.isOut && !price.classList.contains("out")) {
        price.classList.add("out");
        play("tick");
      }
      price.classList.toggle("nearest", guess.isNearest);
    }
    const isNear = !exhibit.isRevealed && view.phase === "Reveal" && exhibit.isNumberNext;
    if (isNear && !section.classList.contains("suspense")) {
      play("drumroll", 1.5);
    }
    section.classList.toggle("suspense", isNear);
    if (exhibit.isRevealed && !section.classList.contains("finished")) {
      section.classList.add("finished");
      section.querySelector(".real-number b").textContent = real.toLocaleString("en-GB");
      showPoints(section, exhibit);
      play("slam");
      play("fanfare", 0.3);
      play("cheer", 0.4);
      excitedUntil = performance.now() + 5000;
    }
  }

  // ---------- Botched restorations ----------

  const framed = (strokes, caption, name) => h("div", { class: "framed sketching" }, drawing(strokes), h("p", {}, caption, name && h("b", {}, name)));

  /** Before, what somebody thought it was, and after. The last two arrive one at a time. */
  function restorationPanel({ restoration }) {
    const { work } = restoration;
    return h("section", { class: "restoration" }, h("p", { class: "number" }, `Restoration ${restoration.number} of ${restoration.total}`), h("h1", {}, work.subject),
      h("div", { class: "triptych" }, framed(work.original, "The original, by ", work.name), h("div", { class: "middle" }), h("div", { class: "after" })));
  }

  function updateRestoration({ work, isDone }) {
    const middle = panel.querySelector(".restoration .middle");
    const after = panel.querySelector(".restoration .after");
    if (work.description === null && middle.childElementCount) {
      middle.replaceChildren();
      after.replaceChildren();
    }
    if (work.description !== null && !middle.childElementCount) {
      middle.replaceChildren(h("p", {}, `${work.describedBy} said it was...`), h("div", { class: "clue" }, h("b", {}, work.description)));
      play("pop");
      play(isDone ? "" : "drumroll", 2.6);
    }
    if (work.repainted && !after.childElementCount) {
      after.replaceChildren(framed(work.repainted, "Restored by ", work.repaintedBy), h("div", { class: "praise" }, fromId(PRAISE, work.id)));
      play("reveal");
      play("slam", 1);
      play("cheer", 1.1);
      excitedUntil = performance.now() + 4000;
    }
  }

  const ruinPanel = ({ worst }) => h("section", { class: `exhibit sketches sketching forgery ruins ${worst.length > 6 ? "crowded" : ""}` }, h("p", { class: "number" }, "On your phones"), h("h1", {}, "Tap the worst restoration"),
    h("div", { class: "labels" }, worst.map((work, i) => h("div", { class: "label", style: `--n: ${i}` }, h("b", { class: "letter" }, LETTERS[i]), h("div", { class: "words" }, drawing(work.repainted), h("div", { class: "author" }, `${work.name}'s`))))));

  function worstPanel({ worst, worstPoints }) {
    const shown = worst.slice(0, 2);
    const section = h("section", { class: `restoration verdict-of-${shown.length}` }, h("p", { class: "number" }, worst.length > 1 ? "It's a draw" : "The people have spoken"), h("h1", {}, "The worst restoration in history"),
      h("div", { class: "worst" }, shown.map(work => h("div", { class: "triptych" }, framed(work.original, "", work.subject), h("div", { class: "middle" }, h("p", {}, `${work.describedBy} said it was...`), h("div", { class: "clue" }, h("b", {}, work.description)), h("div", { class: "voters" }, h("span", {}, "Voted for by"), faces(work.voters))),
        h("div", { class: "after" }, framed(work.repainted, "Restored by ", work.repaintedBy))))), h("div", { class: "points" }));
    showPoints(section, { points: worstPoints });
    return section;
  }

  /** One real answer, and everybody it could belong to. */
  function mysteryPanel({ exhibit }) {
    const suspects = exhibit.answers.map((answer, i) => {
      const player = view.players.find(p => p.id === answer.suspectId);
      const card = h("div", { class: "suspect", style: `--n: ${i}` }, player && face(player), h("p", {}, answer.text), h("div", { class: "believers" }));
      cards.set(answer.id, card);
      return card;
    });
    return h("section", { class: "exhibit mystery" }, heading(exhibit), h("h1", {}, "Whose answer is this?"),
      h("div", { class: "clue" }, h("p", {}, exhibit.question), h("b", {}, exhibit.clue)),
      h("div", { class: "suspects" }, suspects), h("div", { class: "points" }));
  }

  function exhibitPanel({ exhibit }) {
    if (exhibit.pair) {
      return duelPanel(view);
    }
    if (exhibit.isMystery) {
      return mysteryPanel(view);
    }
    if (exhibit.valuation) {
      return valuationPanel(view);
    }
    const labels = exhibit.answers.map((answer, i) => {
      const card = h("div", { class: "label", style: `--n: ${i}` },
        h("b", { class: "letter" }, LETTERS[i]),
        h("div", { class: "words" }, answer.strokes ? drawing(answer.strokes) : h("p", { class: answer.text.length > 42 ? "long" : "" }, answer.text), h("div", { class: "author" })),
        h("div", { class: "believers" }), h("div", { class: "stamp" }));
      cards.set(answer.id, card);
      return card;
    });
    return h("section", { class: `exhibit ${exhibit.isDrawing ? "sketches sketching" : ""} ${exhibit.isForgery ? "forgery" : ""} ${labels.length > 6 ? "crowded" : ""}` },
      heading(exhibit), h("h1", { class: exhibit.question.length > 42 ? "long" : "" }, exhibit.isForgery ? `Tap the one ${exhibit.name} really drew` : exhibit.question), h("div", { class: "labels" }, labels), h("div", { class: "points" }));
  }

  function updateLabels(exhibit) {
    if (exhibit.pair) {
      updateDuel(exhibit);
      return;
    }
    if (exhibit.valuation) {
      updateValuation(exhibit);
      return;
    }
    if (view.phase === "Sketch") {
      return;
    }
    for (const answer of exhibit.answers) {
      const card = cards.get(answer.id);
      if (answer.isTrue === null || !card || card.classList.contains("shown")) {
        continue;
      }
      card.classList.add("shown", answer.isTrue ? "real" : "fake");
      card.querySelector(".believers").replaceChildren(...answer.believers.map(id => view.players.find(p => p.id === id)).filter(Boolean).map(face));
      if (exhibit.isMystery) {
        play(answer.isTrue ? "crash" : answer.believers.length ? "slam" : "tick");
        if (answer.isTrue) {
          play("fanfare", 0.2);
          play("cheer", 0.3);
          excitedUntil = performance.now() + 5000;
        }
        continue;
      }
      card.querySelector(".stamp").textContent = answer.isTrue ? "Genuine" : fromId(FAKE_WORDS, answer.id);
      card.querySelector(".author").textContent = answer.isTrue ? exhibit.isForgery ? `The real ${exhibit.name}` : answer.matchedBy.length ? `The real answer. ${answer.matchedBy.join(" and ")} guessed it!` : "The real answer" : answer.authors.length ? `by ${answer.authors.join(" and ")}` : "by the museum";
      if (answer.isTrue) {
        play("crash");
        play("fanfare", 0.2);
        play("cheer", 0.3);
        excitedUntil = performance.now() + 5000;
      } else {
        play("slam");
        play(answer.believers.length ? "wrong" : "", 0.35);
      }
    }
    const isLast = !exhibit.isRevealed && view.phase === "Reveal" && exhibit.answers.filter(a => a.isTrue === null).length === 1;
    const section = panel.querySelector(".exhibit");
    if (isLast && !section.classList.contains("suspense")) {
      play("drumroll", 3.8);
    }
    section?.classList.toggle("suspense", isLast);
    if (exhibit.isRevealed && !section.classList.contains("finished")) {
      section.classList.add("finished");
      showPoints(section, exhibit);
    }
  }

  // ---------- Everything else ----------

  function points(score, delay) {
    const element = h("b", {});
    countUp(element, score, { delay });
    return element;
  }

  const standings = (scores, title) => h("section", { class: "standings" }, h("h1", {}, title),
    h("ol", {}, scores.map((s, i) => h("li", { style: `--n: ${scores.length - i}` }, face(view.players.find(p => p.id === s.id)), h("span", {}, s.name), points(s.score, (scores.length - i) * 300)))));

  const PANELS = {
    Welcome: v => h("section", { class: "welcome" }, h("p", {}, v.tutorial ? "A quick practice" : "The year is 2526"), h("h1", {}, "The Museum of You"),
      h("ol", {}, (v.tutorial
        ? ["A few of you answer a question about yourselves. Tell the truth.", "Everyone else makes up an answer about one of them.", "Spot the real answers, and fool everyone with your fakes."]
        : ["Answer a question about yourself. Tell the truth.", "Make up answers about two other people.", "Spot the real answers, and fool everyone with your fakes."]).map(rule => h("li", {}, rule)))),
    Writing: v => v.tutorial ? h("section", { class: "welcome" }, h("p", {}, "Practice"), h("h1", {}, "Answer the question")) : h("section", { class: "welcome" }, h("p", {}, v.half === 1 ? "The first collection" : "The second collection, for double points"), h("h1", {}, "Answer the questions")),
    Perform: exhibitPanel,
    Duel: exhibitPanel,
    Value: exhibitPanel,
    Paint: () => h("section", { class: "welcome" }, h("p", {}, "There's been a leak in the roof"), h("h1", {}, "Botched Restoration")),
    Describe: () => h("section", { class: "welcome" }, h("p", {}, "The labels have fallen off"), h("h1", {}, "What on earth is it?")),
    Repaint: () => h("section", { class: "welcome" }, h("p", {}, "Now the paint has run"), h("h1", {}, "Can you fix it?")),
    Unveil: restorationPanel,
    WorstVote: ruinPanel,
    Worst: worstPanel,
    Sketch: ({ exhibit }) => h("section", { class: "exhibit brief" }, heading(exhibit), h("h1", {}, `Everybody draw ${exhibit.name}!`)),
    Heist: v => [h("div", { class: "torch" }), h("section", { class: "heist" }, h("p", {}, "Who turned the lights off?"), h("h1", {}, "The Museum Heist"),
      h("ol", {}, v.scores.map(s => h("li", {}, face(playerOf(s.id)), h("span", {}, s.name), h("b", {}, s.score.toLocaleString("en-GB"))))))],
    HeistReveal: () => h("section", { class: "heist caught" }, h("h1", {}, "Caught on camera"), h("ol", { class: "robberies" })),
    Guess: exhibitPanel,
    Reveal: exhibitPanel,
    PracticeOver: v => h("section", { class: "welcome" }, h("p", {}, "That's how it works"), h("h1", {}, "You're ready"),
      h("div", { class: "more" }, h("h2", {}, "Also in the real game"), h("ul", {}, v.tutorial.stillToCome.map(line => h("li", {}, line))))),
    Scores: v => standings(v.scores, "Half time"),
    Statues: ({ statue }) => h("section", { class: "plaque" }, h("p", { class: "number" }, "On permanent display"), h("h1", {}, statue.name), h("p", { class: "note" }, statue.note),
      statue.facts.map((fact, i) => h("div", { class: "fact sketching", style: `--n: ${i}` }, h("p", {}, fact.question), fact.strokes ? drawing(fact.strokes) : h("b", {}, fact.text)))),
    Finish: v => [h("section", { class: "winner" }, h("p", {}, "The star attraction"), h("h1", {}, v.scores[0].name)),
      h("section", { class: "prizes" }, v.prizes.map((p, i) => h("div", { style: `--n: ${i}` }, face(v.players.find(x => x.id === p.playerId)), h("div", {}, h("b", {}, p.title), h("p", {}, `${v.players.find(x => x.id === p.playerId).name} ${p.why}`))))),
      h("p", { class: "final" }, v.scores.map(s => h("span", {}, `${s.name} `, h("b", {}, s.score.toLocaleString("en-GB")))))]
  };

  function draw(now) {
    frame = requestAnimationFrame(draw);
    const delta = Math.min(0.1, Math.max(0.001, (now - lastDraw) / 1000));
    lastDraw = now;
    if (!document.hidden && delta < 0.1) {
      slowFrames = delta > 1 / 36 ? slowFrames + 1 : Math.max(0, slowFrames - 2);
      if (slowFrames > 40) {
        slowFrames = 0;
        gallery.ease();
      }
    }
    const { phase, exhibit, statue, scores } = view;
    gallery.draw({
      shot: phase === "Finish" ? "star" : (exhibit && !exhibit.pair) || statue ? "exhibit" : "hall",
      playerId: exhibit?.isMystery || phase === "Sketch" ? MYSTERY : exhibit?.playerId ?? statue?.playerId ?? (phase === "Finish" ? scores[0].id : null),
      clock: now / 1000, delta, isExcited: now < excitedUntil || phase === "Finish"
    });
  }

  function stop() {
    if (view) {
      cancelAnimationFrame(frame);
      setMusic(null);
      setTimer(null);
      gallery.clear();
      root.hidden = true;
      root.replaceChildren();
      view = frame = null;
      shownTodo = "";
      scene = "";
    }
  }

  return { update, stop };
}
