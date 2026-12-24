import { h, byId, card, capital, drawing, connect, createTimer, clock } from "/shared/common.js";
import { picture } from "./pictures.js";
import { drawScene } from "./scenes.js";
import { createDerby } from "/derby/tv.js";
import { createMuseum } from "/museum/tv.js";
import { createQuiz } from "/quiz/tv.js";
import { createBingo } from "/bingo/tv.js";
import { createOverloaded } from "/overloaded/tv.js";
import { createMenu } from "./menu.js";
import { createVoteShow } from "./vote.js";
import { confetti, pop } from "/shared/motion.js";
import { openingTitles, endTitles, closeUp, changeCloseUp, haunt, inTime } from "./portraits.js";
import { wake, play, setDrone, toggleMute, setVolume, loadRecordings } from "./sound.js";
import { setMusic } from "./music.js";

const $ = id => document.getElementById(id);
const MEMORISE_SECONDS = 15;
const DARK_SECONDS = 3;
const TALKING = ["Sharing", "SharingResult", "Challenge", "ChallengeResult", "Debate", "Morning", "Vote", "Choice"];
const DARK = ["Footage", "HotSeat", "Night", "Ghosts", "Messages", "VoteReveal", "ChoiceReveal", "Banished", "FinaleIntro"];
/** The quiet phases aren't listed. Reveals work better in silence. */
const TUNES = {
  Roles: ["debate", "gallery"], Opening: ["titles", "result"], Sharing: ["debate", "gallery"], SharingResult: ["debate", "talk"], Challenge: ["debate", "gallery"], ChallengeResult: ["debate", "talk"],
  Debate: ["debate", "talk"], Vote: ["night", "gallery"], Advert: ["finale", "talk"], AdvertVote: ["finale", "gallery"], AdvertResult: ["finale", "menu"],
  Night: ["night", "menu"], Ghosts: ["night", "menu"], Messages: ["night", "gallery"], Footage: ["night", "gallery"], FinaleIntro: ["night", "gallery"], Choice: ["night", "gallery"],
  Credits: ["finale", "result"], Awards: ["finale", "menu"], TutorialEnd: ["finale", "gallery"]
};
const SCENE_SOUNDS = { broadcast: "crackle", harvest: "toll", voyage: "horn", retreat: "gong" };
const PLACES = {
  Sharing: v => v.twist.title,
  SharingResult: v => v.twist.title,
  Challenge: v => v.challenge.title,
  ChallengeResult: v => v.challenge.title,
  Debate: v => v.isFinale ? capital(v.words.finale) : `Day ${v.round}: the debate`,
  Vote: v => v.tiedIds.length ? "The revote" : v.isFinale ? "The final vote" : `Day ${v.round}: the vote`,
  VoteReveal: () => voteShow.progress(),
  HotSeat: () => "The lie detector",
  Footage: v => `Night ${v.round - 1}, caught on camera`,
  Night: v => `Night ${v.round - 1}`,
  Ghosts: v => capital(v.words.ghostPlace),
  Messages: v => capital(v.words.ghostPlace),
  Morning: v => `Morning ${v.round}`,
  Choice: v => capital(v.words.finale),
  ChoiceReveal: v => capital(v.words.finale)
};
const SHOWS_GUESTS = ["Opening", "Night", "Ghosts", "Messages"];

let current = null;
let previousPhase = "";
let previousContent = "";
let challengeStarted = 0;
let lastTick = null;
let pinWasAskedFor = false;

const others = { derby: createDerby($("derby")), museum: createMuseum($("museum")), quiz: createQuiz($("quiz")), bingo: createBingo($("bingo")), overloaded: createOverloaded($("overloaded")) };
const menu = createMenu($("menu"));
const voteShow = createVoteShow({ stage: $("stage"), onProgress: () => { $("where").textContent = voteShow.progress(); } });

setStory("broadcast");
wake();
document.addEventListener("click", wake);
document.addEventListener("keydown", async event => {
  wake();
  if (event.key.toLowerCase() === "m") {
    toggleMute();
  }
  if (event.key.toLowerCase() === "h") {
    showPin(await hub.invoke("ShowHostPin"));
    pinWasAskedFor = true;
    setTimeout(() => { $("pin").hidden = true; pinWasAskedFor = false; }, 15000);
  }
});
setInterval(() => {
  if ((current?.phase === "ChoiceReveal" && current.reveal.holding) || (current?.phase === "HotSeat" && current.lieTest.lies === null)) {
    play("heartbeat");
  }
}, 1100);
setInterval(() => {
  if (current?.phase !== "Challenge" || !current.challenge.startedAt) {
    return;
  }
  if (current.challenge.kind === "PassTheBomb" && !current.challenge.bombIsFinished) {
    play("tick");
  }
  const airClockFace = $("air-clock");
  if (airClockFace && airClockFace.textContent !== airClock()) {
    airClockFace.textContent = airClock();
    play("knock");
  }
}, 250);
setInterval(() => {
  if (current?.phase === "Vote") {
    changeCloseUp(current.players.filter(p => p.alive));
  }
}, 100);
setInterval(() => {
  if (current?.call && !current.call.answered) {
    play("phone");
  }
}, 3000);

const setTimer = createTimer((seconds, paused) => {
  $("timer").textContent = seconds === null ? "" : clock(seconds);
  $("timer").classList.toggle("urgent", seconds !== null && seconds <= 10);
  $("timer").classList.toggle("paused", paused);
  const whole = seconds === null ? null : Math.ceil(seconds);
  if (whole !== lastTick && !paused) {
    if (whole === 0 && lastTick === 1) {
      play("bell");
    } else if (whole !== null && whole > 0 && whole <= 10) {
      play("tick");
      pop($("timer"));
    }
    lastTick = whole;
  }
});

loadRecordings();

const hub = connect({
  hello: hub => hub.invoke("TvHello"),
  handlers: { view: receive, seatLost: () => {} },
  onStatus: online => { $("offline").hidden = online; }
});

function receive(view) {
  if (view.volume !== undefined) {
    setVolume(view.volume);
  }
  if (view.phase !== "Lobby") {
    menu.stop();
  }
  if (view.phase !== "Opening") {
    endTitles();
  }
  haunt(["Ghosts", "Messages"].includes(view.phase) ? view.players.filter(p => !p.alive && p.fate !== "Left") : []);
  for (const [id, game] of Object.entries(others)) {
    if (id !== view.game) {
      game.stop();
    }
  }
  if (view.game) {
    current = null;
    previousContent = previousPhase = "";
    voteShow.stop();
    setDrone(false);
    setTimer(null);
    others[view.game].update(view);
    return;
  }
  if (view.phase === "Resume") {
    setMusic(null);
    current = null;
    previousContent = "";
    $("bar").hidden = true;
    $("guests").replaceChildren();
    $("pin").hidden = true;
    $("stage").replaceChildren(
      h("h1", {}, "Please stand by"),
      h("p", { class: "lead" }, "The last game was interrupted. The host can carry on or start afresh from the tablet."),
      view.hostPin ? h("div", { class: "host-sign-in" },
        h("p", {}, "On your tablet, open"), h("b", {}, `${view.joinUrl.replace("http://", "")}/host`),
        h("p", {}, "and enter the PIN"), h("b", { class: "big" }, view.hostPin)) : "");
    return;
  }
  if (view.phase === "Lobby") {
    showMenu(view);
    return;
  }
  current = view;
  setStory(view.episode?.id ?? "broadcast");
  setTimer(view.timer);
  chooseMusic(view);
  // Phones coming and going must not restart a reveal, so only redraw when something visible changed.
  const content = JSON.stringify({ ...view, timer: null, volume: null, musicOff: null });
  if (content !== previousContent) {
    previousContent = content;
    render(view);
  }
}

function chooseMusic(view) {
  // A beat would help people count to ten.
  const isSilent = view.musicOff || view.timer?.paused || view.phase === "Challenge" && view.challenge.kind === "TenSeconds";
  const [tune, mood] = !isSilent && TUNES[view.phase] || [];
  if (view.phase === "Opening" && view.tutorial) {
    setMusic(tune && "debate", "talk");
  } else {
    setMusic(tune ?? null, view.call ? "hush" : mood);
  }
  if (view.phase !== "VoteReveal") {
    setDrone(DARK.includes(view.phase) && !tune);
  }
}

function showMenu(view) {
  current = null;
  previousContent = previousPhase = "";
  voteShow.stop();
  setTimer(null);
  setDrone(false);
  $("bar").hidden = $("tip").hidden = true;
  $("stage").replaceChildren();
  $("call").replaceChildren();
  $("guests").replaceChildren();
  menu.update(view);
  if (view.hostPin) {
    showPin(view.hostPin);
  } else if (!pinWasAskedFor) {
    $("pin").hidden = true;
  }
}

function render(view) {
  const phaseKey = `${view.gameId}:${view.phase}:${view.round}:${view.tiedIds.length}`;
  const newPhase = phaseKey !== previousPhase;
  const bombJustFinished = view.phase === "Challenge" && view.challenge.bombIsFinished && $("stage").querySelector(".bomb");
  const newCall = Boolean(view.call) && !$("call").childElementCount;
  if (newPhase) {
    if (view.phase === "Challenge") {
      startChallenge();
    }
    staticBurst();
    endTitles();
    $("stage").style.setProperty("--intro", `${view.phase === "Opening" && !view.tutorial ? openingTitles(view.players) : 0}s`);
  }
  document.body.dataset.phase = view.phase;
  document.body.dataset.mood = DARK.includes(view.phase) ? "dark" : TALKING.includes(view.phase) ? "talk" : "live";
  $("stage").classList.toggle("arrive", newPhase);
  if (view.phase === "VoteReveal") {
    voteShow.update(view, newPhase);
  } else {
    voteShow.stop();
    $("stage").replaceChildren(...STAGES[view.phase](view).flat().filter(Boolean));
  }
  $("bar").hidden = !PLACES[view.phase];
  $("where").textContent = PLACES[view.phase]?.(view) ?? "";
  // How many have tapped would give away the time in Ten Seconds to Air.
  const wasReady = $("ready").textContent;
  $("ready").textContent = view.ready?.total && view.phase !== "Roles" && !(view.phase === "Challenge" && view.challenge.kind === "TenSeconds") ? `${view.ready.done} of ${view.ready.total} ready` : "";
  if (!newPhase && $("ready").textContent !== wasReady) {
    pop($("ready"));
  }
  $("tip").hidden = !view.tutorial;
  $("tip").replaceChildren(...(view.tutorial ? [h("b", {}, `Practice ${view.tutorial.step} of ${view.tutorial.total}`), h("span", {}, view.tutorial.tv)] : []));
  $("call").classList.toggle("incoming", newCall);
  $("call").replaceChildren(...phoneCall(view));
  if (newCall) {
    play("phone");
  }
  $("guests").classList.toggle("entering", !$("guests").childElementCount);
  $("guests").replaceChildren(...(SHOWS_GUESTS.includes(view.phase) ? view.players.map(p => card(p)) : []));
  [...$("guests").children].forEach((guest, n) => guest.style.setProperty("--n", n));
  if (!pinWasAskedFor) {
    $("pin").hidden = true;
  }
  lightLamps(view);
  playSounds(view, newPhase);
  if (bombJustFinished) {
    (view.challenge.defused ? ["relief"] : ["crash", "slam"]).forEach(sound => play(sound));
    staticBurst();
  }
  previousPhase = phaseKey;
}

const STAGES = {
  Roles: view => [
    h("h1", {}, "Who are you, really?"),
    h("div", { class: "lineup", style: inTime(view.players.length * 0.5) }, view.players.map((p, n) => {
      const one = card(p);
      one.style.cssText = `--n: ${n}; --total: ${view.players.length}`;
      return one;
    })),
    h("p", { class: "lead" }, "Look at your phone. Show nobody."),
    h("p", { class: "lead quiet" }, `${view.ready.done} of ${view.ready.total} know their secret`)
  ],
  Opening: view => view.tutorial ? [
    h("h1", {}, "Practice round"),
    h("p", { class: "lead" }, "One quick day and night, to show you how it works. Nothing counts.")
  ] : [
    view.episode.id !== "broadcast" && h("p", { class: "lead quiet" }, "The Last Broadcast presents"),
    h("h1", {}, view.episode.title),
    h("p", { class: "lead" }, view.episode.tagline),
    view.twist && h("div", { class: "panel twist" }, h("h3", {}, view.twist.title), h("p", {}, view.twist.rule)),
    h("p", { class: "teletext late" }, "Somebody here is a murderer.")
  ],
  Sharing: view => [
    h("h1", {}, view.twist.title),
    h("p", { class: "lead" }, view.sharing.prompt),
    h("p", { class: "teletext" }, "It's anonymous, but one of you will be named.")
  ],
  SharingResult: view => {
    const { shares, prompt } = view.sharing;
    return [
      h("p", { class: "lead" }, prompt),
      h("div", { class: `shares ${shares.length > 6 ? "many" : ""} ${shares.some(s => s.authorId) ? "named" : ""}` }, shares.map(share => {
        const author = share.authorId && byId(view, share.authorId);
        return h("div", { class: `share panel ${author ? "outed" : ""}` }, author && card(author), h("p", {}, share.text));
      }))
    ];
  },
  Challenge: view => {
    const { challenge } = view;
    if (challenge.kind === "Blackout") {
      return blackout(view);
    }
    if (challenge.kind === "PassTheBomb" && challenge.startedAt) {
      return bomb(view);
    }
    if (challenge.kind === "TenSeconds" && challenge.startedAt) {
      return [h("div", { id: "air-clock" }, airClock()), h("p", { class: "lead" }, "Tap when you think ten seconds are up. No counting out loud.")];
    }
    return [
      h("h1", {}, challenge.title),
      h("div", { class: "rules" }, challenge.rules.map(r => h("p", { class: "lead" }, r))),
      challenge.kind === "DeadAir" && h("p", { class: "teletext proven" }, `${byId(view, challenge.operatorId).fullName} enters the code. ${challenge.digits} digits, one try.`),
      challenge.kind === "CutTheWire" && wires(view),
      challenge.kind === "PrizePot" && h("p", { class: "teletext proven" }, `Target: £${challenge.needed} from ${challenge.living} of you.`),
      challenge.kind === "MostLikely" && h("p", { class: "teletext" }, `The room agrees when ${challenge.needed} or more of you pick the same person.`)
    ];
  },
  ChallengeResult: view => {
    const { challenge } = view;
    const newClues = view.clues.filter(c => c.proven && c.round === view.round);
    return [
      challenge.won === null ? h("h1", {}, challenge.kind === "CastingCall" ? "The auditions" : "The gallery") : h("h1", {}, view.tutorial ? "Here's your clue" : challenge.won ? "You win a clue" : "No clue today"),
      challengeResult(view),
      ...newClues.map(c => h("p", { class: "teletext proven late" }, c.text))
    ];
  },
  Debate: view => view.isFinale ? [
    h("h1", {}, "Is it over?"),
    h("div", { class: "choices" }, view.players.filter(p => p.alive).map(p => card(p))),
    h("div", { class: "evidence across" }, clueList(view))
  ] : [h("div", { class: "split" },
    h("div", { class: "evidence" }, clueList(view),
      (view.event || view.twistNews || view.challenge?.recap || view.call?.finished || view.lieDetectorReady) && h("div", { class: "panel" }, h("h3", {}, "Today"), h("ul", {},
        view.event && h("li", {}, view.event.rule),
        view.twistNews && h("li", {}, view.twistNews),
        view.challenge?.recap && h("li", {}, view.challenge.recap),
        view.call?.finished && h("li", {}, `${view.words.caller} phoned ${byId(view, view.call.playerId).name}.`),
        view.lieDetectorReady && h("li", {}, "The lie detector is ready. It works once.")))),
    h("div", { class: "people" }, view.players.map(p => withPicture(card(p), challengePicture(view, p)))))],
  Vote: view => [
    h("h1", {}, view.tiedIds.length ? "It's a tie" : "Cast your vote"),
    view.tiedIds.length > 0 && h("div", { class: "spotlight" }, view.tiedIds.map(id => card(byId(view, id)))),
    !view.tiedIds.length && closeUp(view.players.filter(p => p.alive)),
    h("p", { class: "lead" }, view.isFinale ? "Somebody wants to keep going. Ghosts, your votes break a tie." : "Who should be banished? Choose on your phone.")
  ],
  Banished: view => {
    const player = byId(view, view.banished.id);
    if (!player) {
      return [h("h1", {}, "Nobody is banished"), h("p", { class: "lead" }, "Not one vote between you.")];
    }
    return [
      h("h1", {}, `${player.name} is banished`),
      view.banished.tieBreak && h("p", { class: "lead" }, view.banished.tieBreak),
      h("div", { class: "spotlight" }, card({ ...player, revealedRole: null, revealedMurderer: false }, { asLiving: true, classes: "going-dark" })),
      h("p", { class: "lead late" }, player.revealedRole ? `${player.name} was...` : "Murderer or innocent? You'll find out when it's all over."),
      player.revealedRole && h("p", { class: `teletext verdict-line later ${player.revealedMurderer ? "proven" : ""}` }, player.revealedRole)
    ];
  },
  Night: view => [
    h("h1", {}, view.words.nightTitle),
    h("p", { class: "lead" }, "If you still have a pulse, use your phone.")
  ],
  Ghosts: view => [
    h("h1", {}, view.words.ghostTitle),
    h("p", { class: "lead" }, "The dead are writing in. The living are drawing their last words.")
  ],
  Messages: view => [
    h("h1", {}, view.words.messagesTitle),
    h("div", { class: "messages" }, view.clues.filter(c => !c.proven && c.round === view.round).map(c => h("p", { class: "teletext lie" }, c.text))),
    h("p", { class: "lead later" }, `One came from ${view.words.voice}. Any of them could be a lie.`)
  ],
  Morning: view => {
    const victim = byId(view, view.death.victimId);
    return [
      h("h1", {}, victim ? `${victim.name} is dead` : "Everyone survived"),
      h("div", { class: "obituary" }, victim && card(victim), h("p", { class: "lead" }, view.death.text),
        view.death.lastWords && h("figure", { class: "last-words sketching" }, drawing(view.death.lastWords), h("figcaption", {}, "Last words"))),
      (view.event || view.twistNews) && h("div", { class: "panel late" },
        view.event && [h("h3", {}, view.event.title), h("p", {}, view.event.text), h("p", { class: "quiet" }, view.event.rule)],
        view.twistNews && h("p", { class: "news" }, view.twistNews)),
      view.gossip && h("p", { class: "later" }, `People are whispering about ${view.gossip}.`)
    ];
  },
  Footage: view => [
    h("div", { class: "cctv" },
      h("div", { class: "camera" }, h("span", {}, view.words.camera), h("span", {}, "03:07:41")),
      h("div", { class: "corridor" }, view.footage.at(-1).playerIds.map(id => suspect(byId(view, id))))),
    h("p", { class: "lead late" }, `${view.footage.at(-1).playerIds.map(id => byId(view, id).name).join(" and ")} left their ${view.words.room}s. At least one of them only wanted a snack.`)
  ],
  HotSeat: view => {
    const { lieTest } = view;
    return [h("div", { class: "hotseat" },
      card(byId(view, lieTest.playerId)),
      h("div", { class: "questions" },
        lieTest.questions.map((question, i) => h("div", { class: `panel question ${lieTest.answers.length && lieTest.lies === null ? "answered" : ""}`, style: `--n: ${i}` }, h("span", {}, question),
          h("b", {}, lieTest.answers.length ? lieTest.answers[i] ? "Yes" : "No" : "?"))),
        h("p", { class: `verdict ${lieTest.lies ? "lied" : ""} ${lieTest.lies !== null ? "final" : lieTest.answers.length ? "thinking" : ""}` }, lieTest.lies === null
          ? lieTest.answers.length ? "The machine is thinking" : "Answer out loud"
          : lieSummary(lieTest))))];
  },
  Advert: view => [
    h("h1", {}, view.words.advertTitle),
    h("p", { class: "teletext proven" }, `On sale today: ${view.advert.product}`),
    h("div", { class: "spotlight" }, view.advert.playerIds.map(id => card(byId(view, id)))),
    h("p", { class: "lead" }, "Thirty seconds to sell it. Nobody can murder the better performer tonight.")
  ],
  AdvertVote: view => [
    h("h1", {}, "Who sold it better?"),
    h("div", { class: "spotlight" }, view.advert.playerIds.map(id => card(byId(view, id)))),
    h("p", { class: "lead" }, "Everyone else, vote on your phone. Ghosts too.")
  ],
  AdvertResult: view => {
    const winner = byId(view, view.advert.winnerId);
    return winner ? [
      h("h1", {}, `${winner.name} is a star`),
      h("div", { class: "spotlight" }, card(winner)),
      h("p", { class: "teletext proven" }, `Nobody can murder ${winner.name} tonight.`)
    ] : [h("h1", {}, "The sale was cancelled")];
  },
  Awards: view => [
    h("h1", {}, "Tonight's awards"),
    h("div", { class: "awards" }, view.awards.map(award => h("div", { class: "award panel" },
      h("h3", {}, award.title), card(byId(view, award.playerId), { asLiving: true }), h("p", {}, award.reason))))
  ],
  TutorialEnd: view => {
    const murderer = view.players.find(p => p.revealedMurderer);
    return [
      h("h1", {}, "You're ready"),
      murderer && h("p", { class: "teletext proven" }, `The practice murderer was ${murderer.name}.`),
      h("div", { class: "panel still-to-come" }, h("h3", {}, "Also in the real game"), h("ul", {}, view.tutorial.stillToCome.map(line => h("li", {}, line))))
    ];
  },
  FinaleIntro: view => [
    h("h1", {}, capital(view.words.finale)),
    h("div", { class: "choices" }, view.players.filter(p => p.alive).map(p => card(p))),
    h("p", { class: "lead late" }, `If a murderer is still here when ${view.words.show} ends, they win.`)
  ],
  Choice: view => [
    h("h1", {}, `End ${view.words.show}, or keep going?`),
    h("div", { class: "choices" }, view.players.filter(p => p.alive).map(p => card(p, { extra: h("div", { class: "lampbox" }, "?") }))),
    h("p", { class: "lead" }, "Everyone must choose to end it. Choose in secret.")
  ],
  ChoiceReveal: view => {
    const { reveal } = view;
    const goOn = reveal.choices.some(c => !c.end);
    return [
      h("h1", {}, reveal.finished ? `${capital(view.words.show)} ${goOn ? "goes on" : "is over"}` : reveal.holding ? "One light left" : "Your choices"),
      h("div", { class: `choices ${reveal.holding ? "holding" : ""}` }, view.players.filter(p => p.alive).map(p => {
        const choice = reveal.choices.find(c => c.playerId === p.id);
        return card(p, { extra: h("div", { class: `lampbox ${choice ? choice.end ? "end" : "go" : ""} ${choice && choice === reveal.choices.at(-1) && !reveal.finished ? "latest" : ""}` }, choice ? choice.end ? "End it" : "Keep going" : "?") });
      })),
      reveal.finished && h("p", { class: "lead" }, goOn ? "Somebody isn't sure. One more of you must be banished." : "You've all chosen to end it. I hope you were right.")
    ];
  },
  Credits: view => {
    const winners = view.players.filter(p => p.revealedMurderer === view.ending.murderersWon);
    const caught = view.players.filter(p => p.revealedMurderer);
    const murderers = caught.map(p => p.name);
    return [
      h("h1", {}, view.ending.murderersWon ? murderers.length > 1 ? "The murderers win" : "The murderer wins" : `The ${view.words.group} win`),
      h("div", { class: `winners ${winners.length > 6 ? "many" : ""}` }, winners.map(p => card(p, { asLiving: true }))),
      h("p", { class: "lead" }, view.ending.text),
      h("div", { class: "unmasked late" }, !view.ending.murderersWon && caught.map(p => card(p, { asLiving: true })),
        h("p", { class: "teletext" }, `${murderers.length > 1 ? "The murderers were" : "The murderer was"} ${murderers.join(", ")}`)),
      !view.ending.murderersWon && confetti()
    ];
  }
};

function clueList(view) {
  const proof = view.clues.filter(c => c.proven);
  const messages = view.clues.filter(c => !c.proven);
  const onRecord = [
    ...view.footage.map(f => `Night ${f.round - 1}: ${f.playerIds.map(id => byId(view, id).name).join(" and ")} were on camera.`),
    ...(view.lieTest?.lies != null ? [`${byId(view, view.lieTest.playerId).name}: ${lieSummary(view.lieTest).toLowerCase()} in the lie detector.`] : [])
  ];
  return [
    proof.length > 0 && h("div", { class: "panel" }, h("h3", {}, "Proven clues"), h("ul", { class: "proof" }, proof.map(c => h("li", {}, c.text)))),
    onRecord.length > 0 && h("div", { class: "panel" }, h("h3", {}, "On the record"), h("ul", {}, onRecord.map(line => h("li", {}, line)))),
    messages.length > 0 && h("div", { class: "panel" }, h("h3", {}, "Ghost messages, may be lies"),
      h("ul", {}, [...new Set(messages.map(c => c.round))].map(round =>
        h("li", {}, `Night ${round - 1}: `, messages.filter(c => c.round === round).map(c => c.text).join(" "))))),
    proof.length + messages.length + onRecord.length === 0 && h("div", { class: "panel" }, h("h3", {}, "No clues yet"), h("p", {}, "You'll have to trust your instincts. Or don't."))
  ].filter(Boolean);
}

function lieSummary(lieTest) {
  return lieTest.lies === 0 ? "No lies" : `${lieTest.lies} ${lieTest.lies === 1 ? "lie" : "lies"} out of ${lieTest.questions.length}`;
}

function phoneCall(view) {
  if (!view.call || view.call.finished) {
    return [];
  }
  const player = byId(view, view.call.playerId);
  return [h("div", { class: `call ${view.call.answered ? "" : "ringing"}` }, card(player),
    h("div", {}, h("h2", {}, view.call.answered ? `On the phone to ${view.words.caller}` : "Phone call!"),
      h("p", {}, view.call.answered ? `${player.name} is listening.` : `It's for you, ${player.name}. Answer it in private.`)))];
}

/** A grainy figure in a corridor, with the player's own face. */
function suspect(player) {
  const figure = card(player);
  figure.classList.add("suspect");
  figure.querySelector(".name").remove();
  figure.append(h("div", { class: "body" }));
  return figure;
}

/** What this player drew, or their audition photo. */
function challengePicture(view, player) {
  const { drawings, auditions } = view.challenge ?? {};
  return auditions?.[player.id] ? h("img", { class: "drawing", src: auditions[player.id], alt: "" })
    : drawings?.[player.id] ? drawing(drawings[player.id])
    : null;
}

function withPicture(playerCard, picture) {
  if (picture) {
    playerCard.classList.add("artist");
    playerCard.prepend(picture);
  }
  return playerCard;
}

function challengeResult(view) {
  const { challenge } = view;
  switch (challenge.kind) {
    case "WrongPicture":
    case "CastingCall":
      return h("div", { class: "gallery sketching" }, view.players.filter(p => challengePicture(view, p)).map(p =>
        h("figure", {}, challengePicture(view, p), h("figcaption", {}, p.fullName))));
    case "PassTheBomb":
      return [
        h("p", { class: "lead" }, challenge.recap),
        h("div", { class: "passes" }, challenge.passes.map(pass => h("span", { class: pass.jumped ? "jumped" : "" }, byId(view, pass.playerId).name))),
        challenge.passes.some(p => p.jumped) && h("p", { class: "quiet" }, "Red names got it because the last person held on for too long.")
      ];
    case "PrizePot":
      return h("p", { class: "lead" }, challenge.recap);
    case "TenSeconds":
      return h("div", { class: "taps" }, view.players.filter(p => p.alive).map(p => {
        const tap = challenge.taps.find(t => t.playerId === p.id);
        return { player: p, seconds: tap?.seconds ?? null };
      }).sort((a, b) => Math.abs((a.seconds ?? 99) - 10) - Math.abs((b.seconds ?? 99) - 10)).map(({ player, seconds }) =>
        card(player, { extra: h("div", { class: `tap ${seconds >= 8.5 && seconds <= 11.5 ? "close" : ""}` }, seconds?.toFixed(1) ?? "No tap") })));
    case "CutTheWire":
      return [wires(view), h("p", { class: "lead" }, challenge.recap)];
    case "DeadAir":
      return h("p", { class: "lead" }, challenge.entered
        ? `${byId(view, challenge.operatorId).name} entered ${challenge.entered}. ${challenge.won ? "The power's back." : "Wrong. Somebody's digit was off."}`
        : "No code was entered in time.");
    case "Blackout":
      return h("p", { class: "lead" }, `It was box ${challenge.changedBox}. ${challenge.correct} of you got it right.`);
    default:
      return h("div", { class: "results" }, challenge.topAnswers.map(a => h("div", { class: "panel" },
        h("h3", {}, a.question),
        a.votes === 0 ? "Nobody answered"
          : `${a.playerIds.map(id => byId(view, id).name).join(" and ")}, ${a.votes} vote${a.votes === 1 ? "" : "s"}${a.votes >= challenge.needed ? ". You agreed." : ". Not enough of you agreed."}`)));
  }
}

// ---------- Pass the Bomb, Ten Seconds and Cut the Wire ----------

function bomb(view) {
  const { challenge } = view;
  if (!challenge.bombIsFinished) {
    return [
      h("div", { class: "bomb" }, bombPicture()),
      h("p", { class: "lead" }, `It's reached ${view.bombReached} of ${challenge.living} of you. Who hasn't had it?`)
    ];
  }
  const holder = byId(view, challenge.holderId);
  return challenge.defused
    ? [h("h1", {}, "Bomb defused"), h("p", { class: "lead" }, "It reached everyone in time.")]
    : [h("h1", { class: "boom" }, "BOOM"), h("div", { class: "spotlight" }, card(holder)), h("p", { class: "lead" }, `It went off on ${holder.name}.`)];
}

function bombPicture() {
  const holder = document.createElement("div");
  holder.innerHTML = `<svg viewBox="0 0 200 200" aria-hidden="true"><path d="M118 52q14-34 48-22" fill="none" stroke="#b98f55" stroke-width="8"/>
    <circle class="spark" cx="168" cy="30" r="13" fill="#f3b83b"/><path d="M84 44h36v26H84z" fill="#26393a"/><circle cx="100" cy="122" r="66" fill="#0b1617" stroke="#26393a" stroke-width="5"/>
    <path d="M62 104q8-26 32-32" fill="none" stroke="#a9bdb4" stroke-width="9" stroke-linecap="round"/></svg>`;
  return holder.firstElementChild;
}

/** The TV runs on the same machine as the game, so their clocks agree. */
function airClock() {
  const elapsed = Math.floor((Date.now() - Date.parse(current.challenge.startedAt)) / 1000);
  return elapsed < 4 ? String(Math.max(0, elapsed)) : "?";
}

function wires(view) {
  const { challenge } = view;
  const finished = challenge.safeWire !== null;
  return h("div", { class: "wires" }, challenge.wires.map((name, i) => h("div", { class: `wire ${name} ${finished && challenge.cutWire === i ? "cut" : ""}` },
    h("b", {}, name),
    h("div", { class: "strand" }),
    finished && h("div", { class: "verdict" }, challenge.safeWire === i ? "Safe" : challenge.cutWire === i ? "Bang" : ""),
    finished && h("div", { class: "voters" }, view.players.filter(p => challenge.wireVotes[p.id] === i).map(p => p.name).join(", ")))));
}

// ---------- Blackout ----------

function startChallenge() {
  challengeStarted = performance.now();
  for (const seconds of [MEMORISE_SECONDS, MEMORISE_SECONDS + DARK_SECONDS]) {
    setTimeout(() => {
      if (current?.pictures) {
        play(seconds === MEMORISE_SECONDS ? "powerDown" : "crackle");
        $("stage").classList.remove("arrive");
        $("stage").replaceChildren(...blackout(current).filter(Boolean));
      }
    }, seconds * 1000);
  }
}

function blackout(view) {
  const elapsed = (performance.now() - challengeStarted + 50) / 1000;
  if (elapsed >= MEMORISE_SECONDS && elapsed < MEMORISE_SECONDS + DARK_SECONDS) {
    return [h("h1", {}, "Blackout")];
  }
  const changed = elapsed >= MEMORISE_SECONDS;
  return [
    h("p", { class: "lead" }, changed ? "One box has changed. Which one? Agree, then answer on your phones." : "Memorise every box. The lights are about to go out."),
    h("div", { class: "boxes" }, (changed ? view.pictures.after : view.pictures.before).map((name, i) => picture(name, i + 1)))
  ];
}

// ---------- Sound and scenery ----------

function playSounds(view, newPhase) {
  if (view.phase === "HotSeat" && !newPhase) {
    play(view.lieTest.lies === null ? "tick" : view.lieTest.lies ? "buzzer" : "relief");
    return;
  }
  if (view.phase === "ChoiceReveal" && !newPhase && view.reveal.choices.length > 0) {
    play(view.reveal.choices.at(-1).end ? "bell" : "sting");
    return;
  }
  if (!newPhase) {
    return;
  }
  switch (view.phase) {
    case "Opening": case "Challenge": case "Advert": case "Awards": case "TutorialEnd": play("jingle"); break;
    case "HotSeat": play("powerDown"); break;
    case "AdvertResult": play("relief"); break;
    case "ChallengeResult": play(view.challenge.won === false ? "sting" : "relief"); break;
    case "Night": play("midnight"); break;
    case "Messages": [0.5, 1, 1.5].forEach(at => play("whisper", at)); break;
    case "Morning": play(view.death.victimId ? "crash" : "relief"); if (view.death.victimId) { play("slam", 1.9); play("glass", 1.9); } break;
    case "Debate": case "Vote": case "Choice": play("bell"); break;
    case "Banished": {
      const banished = byId(view, view.banished.id);
      if (banished) {
        play("powerDown", 1.4);
      }
      if (banished?.revealedRole) {
        play("drumroll", 3.6);
        play(banished.revealedMurderer ? "relief" : "sting", 5);
      }
      break;
    }
    case "FinaleIntro": play("crash"); play("midnight", 1); break;
    case "Credits": play("crash"); play(view.ending.murderersWon ? "sting" : "jingle", 1); break;
  }
}

function staticBurst() {
  const overlay = $("static");
  overlay.classList.remove("burst");
  void overlay.offsetWidth;
  overlay.classList.add("burst");
  play(SCENE_SOUNDS[document.body.dataset.story]);
}

function showPin(pin) {
  if (pin) {
    $("pin").textContent = `Host: on your tablet, open the address above with /host on the end. PIN ${pin}`;
    $("pin").hidden = false;
  }
}

/** Each story has its own scenery, colours and sound for changing scene. Between games it's always the studio. */
function setStory(story) {
  if (document.body.dataset.story !== story) {
    document.body.dataset.story = story;
    $("scene").innerHTML = drawScene(story);
  }
}

function lightLamps(view) {
  document.querySelectorAll("#scene .lamp").forEach((lamp, i) => {
    const player = view.players[i];
    lamp.classList.toggle("lit", Boolean(player?.alive));
    lamp.classList.toggle("out", Boolean(player && !player.alive));
  });
}
