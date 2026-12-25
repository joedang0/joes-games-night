import { h, byId, card, connect, drawing, createTimer, clock } from "/shared/common.js";

const app = document.getElementById("app");
let shownScript = "";
const dialog = document.getElementById("dialog");
const TOKEN = "haunting-host";
const PHASES = {
  Lobby: "Joe's Games Night", Roles: "Secret roles", Opening: "The story begins", Sharing: "Everyone writing", SharingResult: "The sharing circle", Challenge: "Challenge", ChallengeResult: "Challenge result",
  Debate: "Debate", Vote: "Vote", VoteReveal: "The votes", Banished: "Banished", Night: "Night", Ghosts: "Ghosts writing in",
  Messages: "Ghost messages", Morning: "Morning", FinaleIntro: "The finale", Choice: "End it or keep going?",
  ChoiceReveal: "The choices", Credits: "The credits", Awards: "The awards",
  HotSeat: "Lie detector", Advert: "The sale", AdvertVote: "Judging the sale", AdvertResult: "Best salesperson", Footage: "Caught on camera",
  TutorialEnd: "End of practice"
};
const DERBY_PHASES = { LineUp: "Lining up", Race: "Racing", Result: "The result" };
const MUSEUM_PHASES = { Welcome: "Welcome", Writing: "Writing labels", Perform: "The performance", Sketch: "The forgery", Duel: "The double act", Heist: "The heist", HeistReveal: "Lights on", Guess: "Guessing", Reveal: "The reveal", Scores: "Half time", Value: "The valuation", Paint: "Painting", Describe: "Saying what they are", Repaint: "Repainting", Unveil: "The restorations", WorstVote: "Voting for the worst", Worst: "The worst one", Statues: "The statues", Finish: "The winner", PracticeOver: "End of practice" };
const QUIZ_PHASES = { Teams: "Teams", Intro: "Explaining", Stake: "Placing bets", Pick: "Choosing topics", Question: "Question", Reveal: "The answer", Ready: "Getting ready", Describe: "Describing", TurnOver: "Time's up", Dash: "True or false", Scores: "Scores so far", Winner: "The winner", PracticeOver: "End of practice" };
const PARTY_PHASES = {
  bingo: { Intro: "Welcome", Calling: "Calling numbers", Logan: "Logan's got the ball", Claim: "Somebody's won", Prize: "Prize", Scores: "Scores so far", Winner: "The winner", PracticeOver: "End of practice" },
  overloaded: { Intro: "Welcome", Choose: "Everyone's choosing", Drop: "The drop", Scores: "Scores so far", Winner: "The winner", PracticeOver: "End of practice" }
};
const WAITS_FOR_PLAYERS = ["Choose", "Stake", "Pick", "Question", "Writing", "Sketch", "Value", "Paint", "Describe", "Repaint", "WorstVote", "Duel", "Heist", "Guess", "Roles", "Challenge", "Night", "Ghosts", "Vote", "Choice", "HotSeat", "AdvertVote", "Sharing", "Betting", "Stables"];

let view = null;
let tvIsBusy = false;
let tvTimer = null;
let showSecrets = false;
let toastTimer = null;

const setTimer = createTimer(seconds => {
  const element = document.getElementById("time");
  if (element) {
    element.textContent = seconds === null ? "" : clock(seconds);
  }
});

const hub = connect({
  hello: async hub => {
    const token = localStorage.getItem(TOKEN);
    if (!token || !await hub.invoke("HostHello", token)) {
      view = null;
      render();
    }
  },
  handlers: {
    view: newView => {
      waitForTv(newView);
      // "Move on without them?" makes no sense once the game has moved on.
      if (dialog.open && dialog.forStep && dialog.forStep !== newView.step) {
        dialog.close();
      }
      view = newView;
      render();
      setTimer(view.timer);
    },
    seatLost: () => {
      view = null;
      dialog.close();
      render();
      toast("Another tablet has taken over as host.");
    }
  },
  onStatus: online => { document.getElementById("offline").hidden = online; }
});

/** Stops the host cutting off a vote while the TV is still revealing it. */
function waitForTv(newView) {
  const stage = v => v?.phase === "VoteReveal" ? v.reveal.finished ? "finished" : v.reveal.holding ? "holding" : "counting" : null;
  if (stage(newView) === stage(view)) {
    return;
  }
  clearTimeout(tvTimer);
  const seconds = !view || !newView.reveal?.total ? 0 : { holding: 5, finished: 13 }[stage(newView)] ?? 0;
  tvIsBusy = seconds > 0;
  if (tvIsBusy) {
    tvTimer = setTimeout(() => { tvIsBusy = false; render(); }, seconds * 1000);
  }
}

async function send(method, ...args) {
  try {
    const error = await hub.invoke(method, ...args);
    if (error) {
      toast(error);
    }
  } catch {
    toast("That didn't get through. Try again in a moment.");
  }
}

function toast(message) {
  const element = document.getElementById("toast");
  element.textContent = message;
  element.hidden = false;
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => { element.hidden = true; }, 4000);
}

function button(label, onclick, options = {}) {
  return h("button", { type: "button", onclick, ...options }, label);
}

function openDialog(title, body, actions = []) {
  dialog.forStep = null;
  dialog.replaceChildren(h("div", {},
    h("h2", {}, title),
    body,
    h("div", { class: "row" },
      actions.map(([label, action, danger]) => button(label, () => { dialog.close(); action(); }, { class: danger ? "danger" : null })),
      button("Close", () => dialog.close()))));
  dialog.showModal();
}

function confirmThen(title, text, label, action, step = null) {
  openDialog(title, h("p", {}, text), [[label, action, true]]);
  dialog.forStep = step;
}

/** The words slide in when they're new, but stay still when the page is only being updated. */
function script() {
  const words = view.script.join("|");
  const isNew = words !== shownScript;
  shownScript = words;
  return h("div", { class: `script ${isNew ? "new" : ""}` }, view.script.map(line => h("p", {}, line)));
}

function render() {
  if (!view) {
    app.replaceChildren(login());
  } else if (view.awaitingResume) {
    app.replaceChildren(h("div", { class: "login" },
      h("h1", {}, "A game was interrupted"),
      h("p", {}, `${view.players.length} players were in it. Carry on, or delete it along with everyone's photos?`),
      button("Carry on", () => send("Resume"), { class: "main" }),
      button("Delete it and start afresh", () => send("EndSession"), { class: "danger" })));
  } else {
    app.replaceChildren(h("div", { class: "board" }, topBar(), storyColumn(), peopleColumn()));
  }
}

function login() {
  const input = h("input", { type: "text", id: "host-pin", inputmode: "numeric", maxlength: 4, autocomplete: "off" });
  return h("form", {
    class: "login",
    onsubmit: async event => {
      event.preventDefault();
      const result = await hub.invoke("HostLogin", input.value);
      if (result.error) {
        toast(result.error);
        input.value = "";
        return;
      }
      localStorage.setItem(TOKEN, result.token);
      await hub.invoke("HostHello", result.token);
    }
  }, h("h1", {}, "Joe's Games Night"), h("p", {}, "You're the host."), h("label", { for: "host-pin" }, "PIN shown on the TV"), input, h("button", { class: "main" }, "Take charge"));
}

const isDerby = () => view.game === "derby";
const isMuseum = () => view.game === "museum";
const isQuiz = () => view.game === "quiz";
const isParty = () => view.game in PARTY_PHASES;
const isRacing = () => view.phase === "Race";

function topBar() {
  return h("div", { class: "top" },
    h("h1", {}, isDerby() ? `${view.tutorial ? "Practice race" : `Race ${view.raceNumber}`}: ${DERBY_PHASES[view.phase].toLowerCase()}` : isMuseum() ? museumTitle() : isQuiz() ? quizTitle() : isParty() ? partyTitle() : view.tutorial ? `Practice: ${PHASES[view.phase].toLowerCase()}` : view.round ? `${PHASES[view.phase]}, day ${view.round}` : PHASES[view.phase]),
    view.timer && [
      h("span", { id: "time", class: "time", role: "timer" }),
      button(view.timer.paused ? "Resume" : "Pause", () => send("TogglePause")),
      button("+1 minute", () => send("AddTime", 60))
    ],
    (isDerby() && isRacing() || isMuseum() && (view.phase === "Reveal" && !view.exhibit.isRevealed || view.phase === "HeistReveal" && !view.heist.isOver || view.phase === "Unveil" && !view.restoration.isDone || view.phase === "Statues") || isParty() && view.phase === "Drop" && !view.isSettled) && button(view.paused ? "Resume" : "Pause", () => send("TogglePause")),
    view.ready && h("span", { class: "quiet" }, `${view.ready.done} of ${view.ready.total} ready`),
    h("span", { class: "end row" },
      !isDerby() && !isQuiz() && !isParty() && button(showSecrets ? "Hide secrets" : "Show secrets", () => { showSecrets = !showSecrets; render(); }, { "aria-pressed": String(showSecrets) }),
      button("TV sound", tvSound),
      button("Options", options)));
}

function tvSound() {
  const slider = h("input", { type: "range", id: "volume", min: 0, max: 100, step: 5, onchange: event => send("SetVolume", Number(event.target.value)) });
  slider.value = view.volume;
  openDialog("TV sound", h("div", {}, h("label", { for: "volume" }, "Volume. All the way left is silent."), slider));
}

function next() {
  // The step on screen when this was tapped, so saying yes late can't skip the one after it.
  const { step } = view;
  if (["Awards", "TutorialEnd"].includes(view.phase)) {
    return send("NewGame");
  }
  const waiting = view.ready && view.ready.done < view.ready.total && WAITS_FOR_PLAYERS.includes(view.phase);
  if (waiting) {
    const names = view.allPlayers.filter(p => p.waiting).map(p => byId(view, p.id).name).join(", ");
    return confirmThen("Not everyone has finished", `Still waiting for ${names}. Move on without them?`, "Move on", () => send("Next", step), step);
  }
  if (isDerby() && isRacing()) {
    return confirmThen(`${view.nextLabel}?`, "It moves on by itself. Skipping means nobody sees the rest.", "Skip", () => send("Next", step), step);
  }
  return send("Next", step);
}

const museumTitle = () => (view.tutorial && view.phase !== "PracticeOver" ? "Practice: " : "") + museumPlace();

const museumPlace = () => view.exhibit ? `${MUSEUM_PHASES[view.phase]}, ${view.exhibit.number} of ${view.exhibit.total}` : MUSEUM_PHASES[view.phase];

const isRestoring = () => ["Paint", "Describe", "Repaint", "Unveil", "WorstVote"].includes(view.phase);

function museumColumn() {
  return h("div", {},
    script(),
    button(view.nextLabel, next, { class: "main" }),
    h("div", { class: "row" }, view.phase === "Heist" && button("Skip the heist", () => confirmThen("Skip the heist?", "Nobody gets robbed.", "Skip", () => send("SkipExhibit"))), isRestoring() && button("Skip the restoration", () => confirmThen("Skip the restoration?", "It goes straight on, and nobody scores for it.", "Skip", () => send("SkipExhibit"))), ["Perform", "Sketch", "Duel", "Guess", "Value"].includes(view.phase) && button("Skip this exhibit", () => confirmThen("Skip this exhibit?", "Nobody scores for it.", "Skip", () => send("SkipExhibit"))), musicButton()),
    view.written.length > 0 && h("div", { class: "panel" },
      h("h2", {}, view.phase === "Writing" ? "What people are writing" : isRestoring() ? "Paintings" : view.phase === "Sketch" ? "What people are drawing, and what's to come" : "Still to come"),
      h("p", { class: "quiet" }, isRestoring() ? "Take one down while they're still working and they'll be asked for another. After that, the whole painting goes." : ["Writing", "Sketch"].includes(view.phase) ? "Take one down and they'll be asked for another." : "Take down a fake and the museum replaces it. Take down a real answer, or anything on the TV now, and that exhibit is skipped."),
      view.written.map(w => h("div", { class: "written" },
        h("div", {}, h("p", { class: "quiet" }, w.question), w.strokes ? drawing(w.strokes) : h("p", {}, w.text), showSecrets && h("p", { class: "waiting" }, w.isTrue === null ? w.by : `${w.by}, ${w.isTrue ? "the real answer" : "a fake"}`)),
        button("Take down", () => send("RemoveLabel", w.id), { "aria-label": `Take down: ${w.text ?? "drawing"}` })))));
}

function quizTitle() {
  const place = view.questions > 1 && view.number > 0 && view.phase !== "Scores" ? `, ${view.number} of ${view.questions}` : "";
  const round = ["Teams", "Winner", "PracticeOver"].includes(view.phase) ? "" : `${view.round.title}: `;
  const phase = QUIZ_PHASES[view.phase];
  return (view.tutorial && view.phase !== "PracticeOver" ? "Practice. " : "") + round + (round ? phase.toLowerCase() : phase) + place;
}

function quizColumn() {
  return h("div", {},
    script(),
    button(view.nextLabel, next, { class: "main" }),
    h("div", { class: "row" },
      view.phase === "Teams" && button("Shuffle the teams", () => send("ShuffleTeams")),
      view.canSkip && button(view.describing ? "Skip this turn" : "Skip this question", () => confirmThen("Skip it?", "It moves on, and nobody scores for it.", "Skip", () => send("SkipQuestion"))),
      musicButton()),
    view.secrets?.length > 0 && h("div", { class: "panel" }, h("h2", {}, view.secrets.length > 1 ? "Questions and answers" : "Question and answer"),
      view.secrets.map(s => h("div", { class: "written" }, h("div", {}, s.for && h("p", { class: "quiet" }, s.for), h("p", {}, s.question), h("p", { class: "waiting" }, s.answer))))),
    view.card && h("div", { class: "panel" }, h("h2", {}, view.card.word), h("p", {}, `They can't say: ${view.card.banned.join(", ")}`)),
    h("div", { class: "panel" }, h("h2", {}, view.phase === "Teams" ? "Teams" : "Teams and volts"),
      h("p", { class: "quiet" }, view.phase === "Teams" ? "Tap somebody to swap them with another team." : "Your word is final. Add or take off volts if you disagree with the game."),
      view.teams.map(team => h("div", { class: "written" },
        h("div", {}, h("b", {}, team.name), h("p", { class: "quiet" }, `${team.memberIds.map(id => byId(view, id).name).join(" and ")}. ${team.score} volts`)),
        h("div", { class: "row" }, view.phase === "Teams"
          ? team.memberIds.map(id => button(`Swap ${byId(view, id).name}`, () => swap(id, team)))
          : [-100, -50, 50, 100].map(points => button(`${points > 0 ? "+" : ""}${points}`, () => send("AdjustScore", team.id, points), { "aria-label": `${points > 0 ? "Give" : "Take"} ${Math.abs(points)} volts ${points > 0 ? "to" : "from"} ${team.name}` })))))));
}

function partyTitle() {
  const place = view.game === "bingo"
    ? ["Calling", "Logan", "Claim", "Prize"].includes(view.phase) ? `, card ${view.card.number} of ${view.card.total}` : ""
    : ["Choose", "Drop"].includes(view.phase) ? `, load ${view.number} of ${view.total}` : "";
  return (view.tutorial && view.phase !== "PracticeOver" ? "Practice. " : "") + PARTY_PHASES[view.game][view.phase] + place;
}

/** Pop-up Bingo and Overloaded. */
function partyColumn() {
  return h("div", {},
    script(),
    view.nextBall && h("p", { class: "next-ball" }, h("b", {}, String(view.nextBall)), h("span", {}, "is next. Read the rhyme, pull the lever, then say the number.")),
    button(view.nextLabel, next, { class: "main" }),
    h("div", { class: "row" }, view.canSkip && button("Swap this load", () => send("SkipLoad")), musicButton()),
    view.answer && h("div", { class: "panel" }, h("h2", {}, "The answer"), h("p", {}, view.answer)),
    view.called?.length > 0 && h("div", { class: "panel" }, h("h2", {}, "Called so far"), h("p", {}, view.called.join(", "))),
    h("div", { class: "panel" }, h("h2", {}, "Scores"), [...view.players].sort((a, b) => b.score - a.score).map(p => h("div", { class: "written" }, h("b", {}, p.fullName), h("span", {}, String(p.score))))));
}

function swap(playerId, team) {
  openDialog(`Swap ${byId(view, playerId).name} with`, null, view.teams.filter(t => t.id !== team.id).flatMap(t => t.memberIds).map(id => [byId(view, id).name, () => send("SwapPlayers", playerId, id)]));
}

function derbyColumn() {
  return h("div", {},
    script(),
    isRacing()
      ? button(view.geeseReleased ? "The geese are out" : "Release the geese", () => send("ReleaseGeese"), { class: "main", disabled: view.geeseReleased || view.paused })
      : button(view.nextLabel, next, { class: "main" }),
    h("div", { class: "row" }, isRacing() && button(view.nextLabel, next), musicButton()),
    view.phase === "LineUp" && h("div", { class: "panel" }, h("h2", {}, "Track"),
      h("p", { class: "quiet" }, "Tap one to race there instead."),
      h("div", { class: "row" }, view.tracks.map(t => button(t.name, () => send("ChooseTrack", t.id), { "aria-pressed": String(t.id === view.track.id) })))));
}

const musicButton = () => button(view.musicOff ? "Turn the music on" : "Turn the music off", () => send("ToggleMusic"));

function menuPanel() {
  const chosen = view.menu.find(g => g.id === view.gameChoice);
  const missing = (chosen?.minPlayers ?? 0) - view.players.length;
  return [
    button(chosen ? missing > 0 ? `${chosen.title} needs ${missing} more player${missing === 1 ? "" : "s"}` : `Start ${chosen.title}` : "Pick a game to start", next, { class: "main", disabled: !chosen || missing > 0 }),
    h("div", { class: "panel" }, h("h2", {}, "Pick a game"),
      h("div", { class: "games" }, view.menu.map(game => h("button", { type: "button", class: `game ${game.id}`, "aria-pressed": String(game.id === view.gameChoice), onclick: () => send("ChooseGame", game.id === view.gameChoice ? null : game.id) },
        h("b", {}, game.title), h("span", {}, game.tagline), h("small", {}, `${game.minPlayers} or more players`)))),
      h("div", { class: "row" }, chosen && button("Back to all games", () => send("ChooseGame", null)), musicButton())),
    chosen?.id === "broadcast" && lobbyPanel(),
    chosen && practicePanel(chosen)
  ];
}

function storyColumn() {
  if (isDerby()) {
    return derbyColumn();
  }
  if (isMuseum()) {
    return museumColumn();
  }
  if (isQuiz()) {
    return quizColumn();
  }
  if (isParty()) {
    return partyColumn();
  }
  if (view.phase === "Lobby") {
    return h("div", {}, menuPanel());
  }
  return h("div", {},
    script(),
    button(tvIsBusy ? "Watch the TV" : view.nextLabel, next, { class: "main", disabled: tvIsBusy }),
    view.shares?.length > 0 && h("div", { class: "panel" },
      h("h2", {}, "What people wrote"),
      view.shares.map(share => h("div", { class: "written" }, h("p", {}, share.text), button("Take down", () => send("RemoveShare", share.id), { "aria-label": `Take down: ${share.text}` })))),
    h("div", { class: "row" },
      view.canRingPhone && button("Make a phone ring", () => send("RingPhone")),
      view.canUseLieDetector && button("Use the lie detector", chooseHotSeat),
      musicButton(),
      view.canEndShow && button("End the show now", () => confirmThen("End the show now?", "It goes straight to the credits and names the murderers. They win if one of them is still in.", "Roll the credits", () => send("EndShow")))),
    showSecrets && view.callSecret && h("div", { class: "panel" },
      h("h2", {}, `${view.words.caller}'s call to ${view.callSecret.name}`), h("p", {}, view.callSecret.text)),
    showSecrets && view.messageSources.length > 0 && h("div", { class: "panel" },
      h("h2", {}, "Who sent the messages"),
      h("ul", {}, view.messageSources.map(m => h("li", {}, `Night ${m.round - 1}. "${m.text}" ${m.source}, ${m.honest ? "honest" : "a lie"}`)))));
}

function chooseHotSeat() {
  openDialog("Who's in the hot seat?", h("p", {}, "It works once tonight, so let the room agree on somebody first."),
    view.players.filter(p => p.alive).map(p => [p.name, () => send("StartLieDetector", p.id)]));
}

function lobbyPanel() {
  const choice = h("select", { id: "episode", onchange: event => send("ChooseEpisode", event.target.value || null) },
    h("option", { value: "" }, "Surprise us with something unplayed"),
    view.episodes.map(e => h("option", { value: e.id, selected: e.id === view.episodeChoice }, e.title)));
  const chosen = view.episodes.find(e => e.id === view.episodeChoice);
  return h("div", { class: "panel" },
    h("h2", {}, "Tonight's story"),
    h("label", { for: "episode" }, "Story"), choice,
    chosen && h("p", {}, chosen.tagline),
    chosen?.twist && h("p", {}, chosen.twist),
    h("h2", {}, "Murderers"),
    h("p", { class: "quiet" }, murdererSummary()),
    h("div", { class: "row" }, button("Choose the murderers", chooseMurderers)));
}

/** Doesn't name anybody, in case somebody is looking over the host's shoulder. */
function murdererSummary() {
  const { ids, count } = view.murdererChoice;
  return ids.length ? `You've secretly picked ${ids.length}. They're used in the next game.`
    : count ? `There'll be ${count}, picked at random.` : "One to three, picked at random. Not even you know how many until it starts.";
}

function chooseMurderers() {
  const picked = new Set(view.murdererChoice.ids);
  let count = view.murdererChoice.count;
  const body = h("div", {});
  const draw = () => body.replaceChildren(
    h("p", { class: "quiet" }, "Only this tablet shows this, so keep it to yourself. Your choice lasts for one game."),
    h("h2", {}, "Pick who"),
    h("div", { class: "row" }, view.players.length === 0 && h("p", {}, "Nobody has joined yet."), view.players.map(p => button(p.name, () => { picked.delete(p.id) || picked.size < 3 && picked.add(p.id); draw(); }, { "aria-pressed": String(picked.has(p.id)), disabled: !picked.has(p.id) && picked.size === 3 }))),
    h("h2", {}, "Or just how many"),
    h("div", { class: "row" }, [null, 1, 2, 3].map(n => button(n ? String(n) : "Surprise us", () => { picked.clear(); count = n; draw(); }, { "aria-pressed": String(!picked.size && count === n) }))));
  draw();
  openDialog("Choose the murderers", body, [["Save", () => send("ChooseMurderers", [...picked], picked.size ? null : count)]]);
}

const PRACTICES = {
  broadcast: { name: "Play a practice round", about: "One quick day and night on the real screens, with explanations. It doesn't count, and everyone gets a new role afterwards." },
  derby: { name: "Run a practice race", about: "One race with explanations. Then it goes straight on to the real ones." },
  museum: { name: "Play a practice visit", about: "One go at each kind of round, including the valuation, the forgery, the double act, the restoration and the heist, with explanations. Then it goes on to the real game." },
  quiz: { name: "Run a practice experiment", about: "One quick go at all seven rounds, with explanations. Then it goes on to the real game." },
  bingo: { name: "Play a practice card", about: "A few numbers, a visit from Logan and a quick win, with explanations. Then it goes on to the real game." },
  overloaded: { name: "Load a practice ship", about: "One go at each kind of load, including three cranes, the smuggler and Man Overboard, with explanations. Then it goes on to the real game." }
};

function practicePanel(game) {
  const practice = PRACTICES[game.id];
  const isShort = view.players.length < (game.id === "broadcast" ? view.minTutorialPlayers : game.minPlayers);
  return h("div", { class: "panel" },
    h("h2", {}, "First time playing?"),
    h("p", { class: "quiet" }, practice.about + (isShort ? " You can run it now to show how it works. Made-up players fill the empty seats, and they leave when it ends." : "")),
    button(practice.name, () => send("StartTutorial")));
}

function peopleColumn() {
  return h("div", {}, h("div", { class: "panel" },
    h("h2", {}, "Players"),
    view.players.length === 0 && h("p", { class: "quiet" }, "Nobody yet. Ask everyone to scan the code on the TV."),
    view.players.map(p => {
      const secret = view.allPlayers.find(x => x.id === p.id);
      const status = !p.alive ? p.fate === "Left" ? "left the game" : `ghost, ${p.fate.toLowerCase()}` : "";
      return h("div", { class: "player" },
        card(p),
        h("div", {},
          h("b", {}, p.fullName), " ", h("span", { class: "quiet" }, status),
          !secret.connected && h("div", { class: "away" }, "Phone asleep or disconnected"),
          secret.waiting && h("div", { class: "waiting" }, "Still choosing"),
          view.simpleIds.includes(p.id) && h("div", { class: "quiet" }, "Big & simple screen"),
          showSecrets && secret.roleName && h("div", { class: "quiet" }, secret.roleName)),
        button("Manage", () => managePlayer(p, secret), { "aria-label": `Manage ${p.name}` }));
    })));
}

function managePlayer(player, secret) {
  const actions = [["Move to another phone", async () => {
    const code = await hub.invoke("CreateSeatCode", player.id);
    openDialog(`New phone for ${player.name}`, h("div", {},
      h("p", {}, "Open the game on the new phone, choose \"I was already playing on another phone\", and enter:"),
      h("p", { class: "code" }, code)));
  }], ["Ask for a new selfie", () => send("RemovePhoto", player.id, true)]];
  const isSimple = view.simpleIds.includes(player.id);
  actions.unshift([isSimple ? "Normal screen" : "Big & simple screen", () => send("SetSimpleFor", player.id, !isSimple)]);
  if (secret.hasPhoto) {
    actions.push(["Remove photo", () => send("RemovePhoto", player.id, false)]);
  }
  if (view.phase === "Lobby" || view.game) {
    actions.unshift(["Change name", () => rename(player)]);
  }
  if (player.alive) {
    actions.push(["Remove from game", () => confirmThen(`Remove ${player.name}?`, "They'll be out for the rest of this game.", "Remove", () => send("RemovePlayer", player.id)), true]);
  }
  openDialog(player.name, null, actions);
}

function rename(player) {
  const input = h("input", { type: "text", id: "new-name", maxlength: 14, autocomplete: "off" });
  input.value = player.name;
  openDialog(`Change ${player.name}'s name`, h("div", {}, h("label", { for: "new-name" }, "New name"), input), [["Save", () => send("RenamePlayer", player.id, input.value)]]);
}

async function credits() {
  openDialog("Music and sound credits", h("p", { class: "credits" }, await (await fetch("/music/CREDITS.txt")).text()));
}

function options() {
  const actions = [["Music and sound credits", credits]];
  const isEveryoneSimple = view.players.length > 0 && view.players.every(p => view.simpleIds.includes(p.id));
  if (view.players.length > 0) {
    actions.unshift([isEveryoneSimple ? "Normal screens for everyone" : "Big & simple screens for everyone", () => send("SetSimpleForAll", !isEveryoneSimple)]);
  }
  if (view.canGoBack) {
    actions.push(["Go back one step", () => confirmThen("Go back one step?", "Anything chosen since then will be undone.", "Go back", () => send("Back"))]);
  }
  if (!["Lobby", "Credits", "Awards", "TutorialEnd"].includes(view.phase)) {
    const label = view.tutorial && !view.game ? "End the practice" : "Quit to the main menu";
    actions.push([label, () => confirmThen(`${label}?`, "This game ends for everyone. They keep their names and photos.", label, () => send("NewGame")), true]);
  }
  actions.push(["Forget what we've played", () => confirmThen("Forget what we've played?", "Stories, challenges and questions you've already had may come up again.", "Forget", () => send("ResetHistory"))]);
  actions.push(["End the night", () => confirmThen("End the night?", "This removes everyone and permanently deletes all their photos.", "End and delete photos", () => send("EndSession")), true]);
  openDialog("Options", null, actions);
}
