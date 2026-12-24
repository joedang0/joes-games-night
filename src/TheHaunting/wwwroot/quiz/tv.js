import { h, clock, createTimer } from "/shared/common.js";
import { play } from "/tv/sound.js";
import { setMusic } from "/tv/music.js";
import { confetti, fadeAway, pop } from "/shared/motion.js";
import { colourOf, monster } from "./monster.js";

const JARS = [["10%", "#7dff6b"], ["15.5%", "#ff7fb4"], ["82%", "#57d4ea"], ["87.5%", "#ffd34d"]];

/** The laboratory. Only opacity and movement are animated, so the Deck can keep it smooth. */
const laboratory = () => h("div", { class: "lab", "aria-hidden": "true" },
  h("div", { class: "window" }, h("i", { class: "storm" }), h("i", { class: "bolt" }), h("i", { class: "bars" })),
  h("div", { class: "shelf" }), h("div", { class: "shelf right" }),
  JARS.map(([left, colour], n) => h("div", { class: "jar", style: `left: ${left}; --goo: ${colour}; --n: ${n}` }, h("i", {}), h("i", {}), h("i", {}))),
  ["left", "right"].map(side => h("div", { class: `coil ${side}` }, h("i", { class: "arc" }), h("i", { class: "arc two" }))),
  h("div", { class: "floor" }), h("div", { class: "flash" }));

/** Draws the laboratory over the top of the normal TV page. Call update with every view, and stop when it's over. */
export function createQuiz(root) {
  let view = null;
  let before = null;
  let scene = "";
  let lastTick = null;
  const lab = laboratory();
  const panel = h("div", { class: "bench" });
  const cast = h("div", { class: "cast" });
  const where = h("div", { class: "where" });
  const timer = h("div", { class: "clock", role: "timer" });
  const coach = h("p", { class: "coach" });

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
    before = view;
    view = newView;
    if (!before) {
      root.hidden = false;
      root.replaceChildren(lab, panel, cast, where, timer, coach);
    }
    root.dataset.phase = view.phase;
    root.dataset.round = view.round.id;
    root.classList.toggle("shown", view.isShown);
    root.classList.toggle("coached", Boolean(view.tutorial?.tip));
    setTimer(view.timer);
    coach.hidden = !view.tutorial?.tip;
    coach.replaceChildren(...view.tutorial?.tip ? [h("b", {}, "Practice"), h("span", {}, view.tutorial.tip)] : []);
    where.replaceChildren(...["Teams", "Intro", "Winner", "PracticeOver"].includes(view.phase) ? [] : [h("b", {}, view.round.title),
      view.questions > 1 && view.number > 0 && view.phase !== "Scores" && h("span", {}, `${view.number} of ${view.questions}`), view.ready && h("span", {}, `${view.ready.done} of ${view.ready.total} in`)].filter(Boolean));
    drawCast();
    const latest = [view.phase, view.round.id, view.number, view.phase === "Teams" ? view.teams.map(t => t.memberIds).join() : ""].join();
    const isNewScene = latest !== scene;
    if (isNewScene) {
      scene = latest;
      fadeAway(panel);
      panel.replaceChildren(...[PANELS[view.phase]?.(view)].flat().filter(Boolean));
      play({ Teams: "thunder", Intro: "thunder", Stake: "creak", Pick: "creak", Question: "bubble", Reveal: "drumroll", Ready: "whoosh", Describe: "bell", TurnOver: "relief", Dash: "powerUp", Scores: "fanfare", Winner: "powerUp", PracticeOver: "fanfare" }[view.phase]);
      if (["Teams", "Intro", "Dash", "Winner"].includes(view.phase)) {
        strike();
      }
      if (view.phase === "Winner") {
        play("thunder", 0.9);
        play("cheer", 1.6);
        setTimeout(() => { if (view?.phase === "Winner") { root.append(confetti()); } }, 1600);
      }
    }
    if (view.phase === "Reveal" && view.isShown && (isNewScene || !before?.isShown)) {
      giveAway();
    }
    if (view.describing) {
      updateWords();
    }
    if (view.phase === "Dash") {
      updateDash();
    }
    const track = ["Dash", "Winner"].includes(view.phase) ? "quiz-final" : "quiz";
    const mood = { Teams: "lineup", Question: "hush", Describe: "hush", Ready: "talk", Reveal: view.isShown ? "gallery" : "hush", Dash: "race", Winner: "result", Scores: "lineup" }[view.phase] ?? "gallery";
    setMusic(view.musicOff || view.paused ? null : track, mood);
  }

  function strike() {
    lab.classList.remove("struck");
    void lab.offsetWidth;
    lab.classList.add("struck");
  }

  // ---------- The monsters ----------

  function drawCast() {
    const winnerFirst = view.phase === "Winner";
    const teams = winnerFirst ? [...view.teams].sort((a, b) => view.standings.indexOf(a.id) - view.standings.indexOf(b.id)) : view.teams;
    const key = JSON.stringify([winnerFirst, teams.map(t => [t.id, t.memberIds.map(id => view.players.find(p => p.id === id)).map(p => [p?.name, p?.photo])])]);
    if (cast.dataset.cast !== key) {
      cast.dataset.cast = key;
      cast.replaceChildren(...teams.map((team, n) => {
        const creature = monster(team, view.players);
        creature.style.setProperty("--i", n);
        return creature;
      }));
      if (before && view.phase === "Teams") {
        play("bubble");
      }
    }
    for (const team of teams) {
      const creature = cast.querySelector(`[data-key="${team.id}"]`);
      const isShocked = view.isShown && (team.isRight ?? team.gain > 0);
      creature.classList.toggle("charged", isShocked || winnerFirst && team === teams[0]);
      creature.classList.toggle("slimed", view.isShown && !isShocked);
      creature.classList.toggle("ready", Boolean(view.ready) && team.isIn);
      creature.classList.toggle("onstage", view.describing?.teamId === team.id);
      creature.classList.toggle("offstage", Boolean(view.describing) && view.describing.teamId !== team.id);
      creature.querySelectorAll(".head").forEach(head => {
        head.classList.toggle("active", [team.runnerId, view.describing?.describerId].includes(head.dataset.player) && ["Dash", "Ready", "Describe"].includes(view.phase));
      });
      const sign = signFor(team);
      const holder = creature.querySelector(".sign");
      if (holder.dataset.text !== sign) {
        holder.dataset.text = sign;
        holder.replaceChildren(...sign.split("\n").filter(Boolean).map(line => h("p", { class: line.length > 16 ? "long" : "" }, line)));
        pop(holder);
      }
      const volts = creature.querySelector(".volts");
      if (volts.textContent !== String(team.score)) {
        volts.textContent = String(team.score);
        pop(volts, 1.5, 420);
      }
      const gain = creature.querySelector(".gain");
      gain.textContent = view.isShown && team.gain ? `${team.gain > 0 ? "+" : ""}${team.gain}` : "";
      gain.classList.toggle("loss", team.gain < 0);
    }
  }

  /** What a monster is holding up. */
  function signFor(team) {
    if (view.phase === "Question") {
      return team.stake ? `Bet ${team.stake}` : team.topic ?? "";
    }
    if (view.phase === "Dash") {
      return `${team.right} right`;
    }
    if (view.phase !== "Reveal") {
      return "";
    }
    if (team.guesses) {
      return team.average === null ? "No guess" : Math.round(team.average * 10) / 10 + "";
    }
    const answers = [...new Set(team.answers?.map(a => a.text) ?? [])];
    return answers.length ? answers.join("\n") : "No answer";
  }

  function giveAway() {
    strike();
    const anybody = view.teams.some(t => t.isRight ?? t.gain > 0);
    play(anybody ? "zap" : "wrong");
    if (view.teams.some(t => !(t.isRight ?? t.gain > 0))) {
      play("splat", 0.45);
    }
    if (anybody) {
      play("jingle", 0.3);
    }
    panel.querySelectorAll("[data-option]").forEach(option => option.classList.add(Number(option.dataset.option) === view.question?.correct ? "right" : "wrong"));
    const answer = panel.querySelector(".answer");
    if (answer) {
      answer.textContent = view.question.answer;
      answer.classList.add("right");
    }
    view.teams.forEach(team => {
      const own = panel.querySelector(`[data-own="${team.id}"]`);
      if (own) {
        own.textContent = team.ownAnswer;
        own.classList.add(team.isRight ? "good" : "bad");
      }
    });
  }

  function updateWords() {
    const words = view.describing.cards;
    const list = panel.querySelector(".words");
    if (!list) {
      return;
    }
    words.slice(list.childElementCount).forEach(card => {
      list.append(h("li", { class: card.result.toLowerCase() }, card.word, card.result === "Buzzed" && h("small", {}, `${card.buzzedBy ?? "Somebody"} buzzed`)));
      if (before?.phase === "Describe") {
        play({ Got: "jingle", Passed: "whoosh", Buzzed: "buzzer" }[card.result]);
      }
      if (card.result === "Buzzed") {
        strike();
      }
    });
    panel.querySelector(".tally").textContent = String(words.filter(c => c.result === "Got").length);
  }

  function updateDash() {
    const most = Math.max(10, ...view.teams.map(t => t.right));
    for (const team of view.teams) {
      const old = before?.teams.find(t => t.id === team.id);
      panel.querySelector(`[data-tube="${team.id}"]`)?.style.setProperty("--full", team.right / most);
      const creature = cast.querySelector(`[data-key="${team.id}"] .creature`);
      if (before?.phase !== "Dash" || !old) {
        continue;
      }
      if (team.right > old.right) {
        play("pop");
        pop(creature, 1.08, 200);
      } else if (team.wrong > old.wrong) {
        play("splat");
        creature.animate([{ translate: "0" }, { translate: "-1rem" }, { translate: "1rem" }, { translate: "0" }], { duration: 260 });
      }
    }
  }

  function stop() {
    if (!view) {
      return;
    }
    view = null;
    before = null;
    scene = "";
    root.hidden = true;
    root.replaceChildren();
    delete cast.dataset.cast;
    setTimer(null);
    setMusic(null);
  }

  return { update, stop };
}

const talking = (one, two) => h("div", { class: "halves" }, h("div", {}, h("b", {}, "?"), h("span", {}, one)), h("i", {}), h("div", {}, h("b", {}, "A B C D"), h("span", {}, two)));

const questionCard = ({ question }) => h("div", { class: "card-board" },
  question.topic && h("p", { class: "topic" }, question.topic),
  h("h1", { class: question.text.length > 62 ? "long" : "" }, question.text),
  question.options && h("div", { class: "options" }, question.options.map((text, i) => h("div", { class: "option", "data-option": i }, text))));

const tubes = view => h("div", { class: "tubes" }, view.teams.map(team => h("div", { class: "tube", "data-tube": team.id, style: `--skin: ${colourOf(team)}; --full: 0` }, h("i", {}))));

const PANELS = {
  Teams: view => h("div", { class: "opening" }, h("p", {}, view.tutorial ? "A quick practice of" : "The Doctor presents"), h("h1", {}, "Two Heads"), h("p", {}, "Find your other head and sit together.")),

  Intro: ({ round }) => h("div", { class: `opening ${round.title.length > 13 ? "long" : ""}` }, h("p", {}, `Experiment ${round.number} of ${round.total}`), h("h1", {}, round.title), h("p", {}, round.rule)),

  Stake: () => h("div", { class: "opening small" }, h("h1", {}, "Place your bets"), h("p", {}, "One head can see the topic. Will the other know the answer?")),

  Pick: view => h("div", { class: "opening small" }, h("h1", {}, "Pick a nasty topic"),
    h("ul", { class: "victims" }, view.teams.map(team => h("li", {}, h("b", {}, team.saboteur), " picks for ", h("b", {}, team.name))))),

  Question: view => view.round.id === "Sabotage" ? h("div", { class: "opening small" }, h("h1", {}, "Check your phones"), h("p", {}, "Every monster has its own question. Work it out together."))
    : view.question?.text ? questionCard(view)
      : h("div", { class: "opening small" }, talking("One of you has the question", "The other has the answers"), h("h1", {}, "Talk to your other head!")),

  Reveal: view => view.round.id === "Sabotage"
    ? h("div", { class: "own" }, view.teams.map(team => h("div", { class: "row", style: `--skin: ${colourOf(team)}` }, h("b", {}, team.name), h("span", {}, team.ownQuestion), h("strong", { "data-own": team.id }, "?"))))
    : view.question.options ? questionCard(view) : h("div", { class: "card-board" }, h("h1", {}, view.question.text), h("p", { class: "answer" }, "?")),

  Ready(view) {
    const describer = view.players.find(p => p.id === view.describing.describerId);
    const team = view.teams.find(t => t.id === view.describing.teamId);
    return h("div", { class: "opening small" }, h("p", {}, `${team?.name ?? "Somebody"} is next`), h("h1", {}, `${describer?.name ?? "Somebody"} describes`), h("p", {}, "The other head guesses out loud. Rivals, listen for banned words."));
  },

  Describe: () => wordBoard("Got so far"),
  TurnOver: () => wordBoard("Words guessed"),

  Dash: view => h("div", { class: "opening small" }, h("h1", {}, "True or false?"), tubes(view)),

  Scores: view => h("div", { class: "opening small" }, h("p", {}, `${view.round.total - view.round.number} to go`), h("h1", {}, `${view.teams.find(t => t.id === view.standings[0])?.name ?? "Nobody"} leads`)),

  Winner(view) {
    const winner = view.teams.find(t => t.id === view.standings[0]);
    return h("div", { class: "opening winner" }, h("p", {}, "It's alive!"), h("h1", {}, winner?.name ?? "Nobody"), h("p", {}, `${winner?.memberIds.map(id => view.players.find(p => p.id === id)?.name).join(" and ")}, with ${winner?.score.toLocaleString("en-GB")} volts`));
  },

  PracticeOver: () => h("div", { class: "opening" }, h("p", {}, "End of the practice"), h("h1", {}, "Ready for the real thing?"))
};

const wordBoard = title => h("div", { class: "word-board" }, h("div", {}, h("span", { class: "tally" }, "0"), h("p", {}, title)), h("ul", { class: "words" }));
