import { h, byId, card, drawing, connect, createTimer, clock } from "/shared/common.js";
import { picture } from "./pictures.js";
import { createVoteShow } from "./vote.js";
import { wake, play, setDrone, toggleMute } from "./sound.js";

const $ = id => document.getElementById(id);
const MEMORISE_SECONDS = 15;
const DARK_SECONDS = 3;
const TALKING = ["Challenge", "ChallengeResult", "Debate", "Morning", "Vote", "Choice"];
const DARK = ["Footage", "HotSeat", "Night", "Ghosts", "Messages", "VoteReveal", "ChoiceReveal", "Banished", "FinaleIntro"];
const PLACES = {
  Challenge: v => v.challenge.title,
  ChallengeResult: v => v.challenge.title,
  Debate: v => v.isFinale ? "The Final Transmission" : `Day ${v.round}: the debate`,
  Vote: v => v.tiedIds.length ? "The revote" : v.isFinale ? "The final vote" : `Day ${v.round}: the vote`,
  VoteReveal: () => voteShow.progress(),
  HotSeat: () => "The lie detector",
  Footage: v => `Night ${v.round - 1}, caught on camera`,
  Night: v => `Night ${v.round - 1}`,
  Ghosts: () => "The studio audience",
  Messages: () => "The studio audience",
  Morning: v => `Morning ${v.round}`,
  Choice: () => "The Final Transmission",
  ChoiceReveal: () => "The Final Transmission"
};
const SHOWS_GUESTS = ["Opening", "Night", "Ghosts", "Messages"];

let current = null;
let previousPhase = "";
let previousContent = "";
let previousPlayers = 0;
let challengeStarted = 0;
let lastTick = null;

const voteShow = createVoteShow({ stage: $("stage"), onProgress: () => { $("where").textContent = voteShow.progress(); } });

drawStudio();
wake();
document.addEventListener("click", wake);
document.addEventListener("keydown", async event => {
  wake();
  if (event.key.toLowerCase() === "m") {
    toggleMute();
  }
  if (event.key.toLowerCase() === "h") {
    showPin(await hub.invoke("ShowHostPin"));
    setTimeout(() => { $("pin").hidden = true; }, 15000);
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
    }
    lastTick = whole;
  }
});

const hub = connect({
  hello: hub => hub.invoke("TvHello"),
  handlers: { view: receive, seatLost: () => {} },
  onStatus: online => { $("offline").hidden = online; }
});

function receive(view) {
  if (view.phase === "Resume") {
    current = null;
    previousContent = "";
    $("bar").hidden = true;
    $("guests").replaceChildren();
    $("stage").replaceChildren(h("h1", {}, "Please stand by"), h("p", { class: "lead" }, "The show was interrupted. The host can carry on or start afresh from the tablet."));
    return;
  }
  current = view;
  setTimer(view.timer);
  // Phones coming and going must not restart a reveal, so only redraw when something visible changed.
  const content = JSON.stringify({ ...view, timer: null });
  if (content !== previousContent) {
    previousContent = content;
    render(view);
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
    if (view.phase !== "Lobby") {
      staticBurst();
    }
  }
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
  $("ready").textContent = view.ready?.total && view.phase !== "Roles" && !(view.phase === "Challenge" && view.challenge.kind === "TenSeconds") ? `${view.ready.done} of ${view.ready.total} ready` : "";
  $("tip").hidden = !view.tutorial;
  $("tip").replaceChildren(...(view.tutorial ? [h("b", {}, `Practice ${view.tutorial.step} of ${view.tutorial.total}`), h("span", {}, view.tutorial.tv)] : []));
  $("call").replaceChildren(...phoneCall(view));
  if (newCall) {
    play("phone");
  }
  $("guests").replaceChildren(...(SHOWS_GUESTS.includes(view.phase) ? view.players.map(p => card(p)) : []));
  if (view.hostPin) {
    showPin(view.hostPin);
  } else if (view.phase !== "Lobby" || newPhase) {
    $("pin").hidden = true;
  }
  lightLamps(view);
  playSounds(view, newPhase);
  if (bombJustFinished) {
    (view.challenge.defused ? ["relief"] : ["crash", "slam"]).forEach(sound => play(sound));
    staticBurst();
  }
  previousPhase = phaseKey;
  previousPlayers = view.players.length;
}

const STAGES = {
  Lobby: view => [
    h("h1", {}, "The Last Broadcast"),
    h("div", { class: "lobby" },
      h("div", { class: "join panel" },
        h("img", { class: "qr", src: "/qr.svg", alt: "QR code to join the game" }),
        h("div", { class: "url" }, view.joinUrl.replace("http://", "")),
        h("div", { class: "quiet" }, "Scan with your phone, on this Wi-Fi")),
      h("div", {},
        h("div", { class: "people" }, view.players.length
          ? view.players.map(p => card(p))
          : h("p", { class: "empty" }, "We're on air, and there's nobody on the set.")),
        h("p", { class: "count" }, `${view.players.length} of ${view.maxPlayers} contestants` +
          (view.players.length < view.minPlayers ? `, ${view.minPlayers - view.players.length} more needed` : ""))))
  ],
  Roles: view => [
    h("h1", {}, "Who are you, really?"),
    h("p", { class: "lead" }, "Look at your phone. Show nobody."),
    h("p", { class: "lead quiet" }, `${view.ready.done} of ${view.ready.total} know their secret`)
  ],
  Opening: view => view.tutorial ? [
    h("h1", {}, "Practice round"),
    h("p", { class: "lead" }, "One quick day and night, to show you how it works. Nothing counts.")
  ] : [
    h("h1", {}, view.episode.title),
    h("p", { class: "lead" }, view.episode.tagline),
    h("p", { class: "teletext late" }, "Somebody here is a murderer.")
  ],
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
    clueList(view)
  ] : [h("div", { class: "split" },
    h("div", { class: "evidence" }, clueList(view),
      (view.event || view.challenge?.recap || view.call?.finished || view.lieDetectorReady) && h("div", { class: "panel" }, h("h3", {}, "Today"), h("ul", {},
        view.event && h("li", {}, view.event.rule),
        view.challenge?.recap && h("li", {}, view.challenge.recap),
        view.call?.finished && h("li", {}, `Monty phoned ${byId(view, view.call.playerId).name}.`),
        view.lieDetectorReady && h("li", {}, "The lie detector is ready. It works once tonight.")))),
    h("div", { class: "people" }, view.players.map(p => withPicture(card(p), challengePicture(view, p)))))],
  Vote: view => [
    h("h1", {}, view.tiedIds.length ? "It's a tie" : "Cast your vote"),
    view.tiedIds.length > 0 && h("div", { class: "spotlight" }, view.tiedIds.map(id => card(byId(view, id)))),
    h("p", { class: "lead" }, view.isFinale ? "Somebody wants to keep going. Ghosts, your votes break a tie." : "Who should leave the show? Choose on your phone.")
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
      h("p", { class: "lead late" }, player.revealedRole ? `${player.name} was...` : "Murderer or innocent? You'll find out when the show ends."),
      player.revealedRole && h("p", { class: `teletext verdict-line later ${player.revealedMurderer ? "proven" : ""}` }, player.revealedRole)
    ];
  },
  Night: () => [
    h("h1", {}, "We'll be right back"),
    h("p", { class: "lead" }, "If you still have a pulse, use your phone.")
  ],
  Ghosts: () => [
    h("h1", {}, "Over to our audience"),
    h("p", { class: "lead" }, "The dead are writing in. The living are drawing their last words.")
  ],
  Messages: view => [
    h("h1", {}, "Messages from the static"),
    h("div", { class: "messages" }, view.clues.filter(c => !c.proven && c.round === view.round).map(c => h("p", { class: "teletext lie" }, c.text))),
    h("p", { class: "lead later" }, "One came from the studio itself. Any of them could be a lie.")
  ],
  Morning: view => {
    const victim = byId(view, view.death.victimId);
    return [
      h("h1", {}, victim ? `${victim.name} is dead` : "Everyone survived"),
      h("div", { class: "obituary" }, victim && card(victim), h("p", { class: "lead" }, view.death.text),
        view.death.lastWords && h("figure", { class: "last-words" }, drawing(view.death.lastWords), h("figcaption", {}, "Last words"))),
      view.event && h("div", { class: "panel late" }, h("h3", {}, view.event.title), h("p", {}, view.event.text), h("p", { class: "quiet" }, view.event.rule)),
      view.gossip && h("p", { class: "later" }, `The audience is whispering about ${view.gossip}.`)
    ];
  },
  Footage: view => [
    h("div", { class: "cctv" },
      h("div", { class: "camera" }, h("span", {}, "CAM 2  CORRIDOR"), h("span", {}, "03:07:41")),
      h("div", { class: "corridor" }, view.footage.at(-1).playerIds.map(id => suspect(byId(view, id))))),
    h("p", { class: "lead late" }, `${view.footage.at(-1).playerIds.map(id => byId(view, id).name).join(" and ")} left their dressing rooms. At least one of them only wanted a snack.`)
  ],
  HotSeat: view => {
    const { lieTest } = view;
    return [h("div", { class: "hotseat" },
      card(byId(view, lieTest.playerId)),
      h("div", { class: "questions" },
        lieTest.questions.map((question, i) => h("div", { class: "panel question" }, h("span", {}, question),
          h("b", {}, lieTest.answers.length ? lieTest.answers[i] ? "Yes" : "No" : "?"))),
        h("p", { class: `verdict ${lieTest.lies ? "lied" : ""}` }, lieTest.lies === null
          ? lieTest.answers.length ? "The machine is thinking" : "Answer out loud"
          : lieSummary(lieTest))))];
  },
  Advert: view => [
    h("h1", {}, "We'll be right back"),
    h("p", { class: "teletext proven" }, `Tonight's sponsor: ${view.advert.product}`),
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
    ] : [h("h1", {}, "The advert was cancelled")];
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
      h("div", { class: "panel still-to-come" }, h("h3", {}, "Also in the real show"), h("ul", {}, view.tutorial.stillToCome.map(line => h("li", {}, line))))
    ];
  },
  FinaleIntro: view => [
    h("h1", {}, "The Final Transmission"),
    h("div", { class: "choices" }, view.players.filter(p => p.alive).map(p => card(p))),
    h("p", { class: "lead late" }, "If a murderer is still here when the show ends, they win.")
  ],
  Choice: view => [
    h("h1", {}, "End the show, or keep going?"),
    h("div", { class: "choices" }, view.players.filter(p => p.alive).map(p => card(p, { extra: h("div", { class: "lampbox" }, "?") }))),
    h("p", { class: "lead" }, "Everyone must choose to end it. Choose in secret.")
  ],
  ChoiceReveal: view => {
    const { reveal } = view;
    const goOn = reveal.choices.some(c => !c.end);
    return [
      h("h1", {}, reveal.finished ? goOn ? "The show goes on" : "The show is over" : reveal.holding ? "One light left" : "Your choices"),
      h("div", { class: `choices ${reveal.holding ? "holding" : ""}` }, view.players.filter(p => p.alive).map(p => {
        const choice = reveal.choices.find(c => c.playerId === p.id);
        return card(p, { extra: h("div", { class: `lampbox ${choice ? choice.end ? "end" : "go" : ""}` }, choice ? choice.end ? "End the show" : "Keep going" : "?") });
      })),
      reveal.finished && h("p", { class: "lead" }, goOn ? "Somebody isn't sure. One more of you must be banished." : "You've all chosen to end it. I hope you were right.")
    ];
  },
  Credits: view => {
    const winners = view.players.filter(p => p.revealedMurderer === view.ending.murderersWon);
    const murderers = view.players.filter(p => p.revealedMurderer).map(p => p.name);
    return [
      h("h1", {}, view.ending.murderersWon ? murderers.length > 1 ? "The murderers win" : "The murderer wins" : "The contestants win"),
      h("div", { class: "winners" }, winners.map(p => card(p, { asLiving: true }))),
      h("p", { class: "lead" }, view.ending.text),
      h("p", { class: "teletext late" }, `${murderers.length > 1 ? "The murderers were" : "The murderer was"} ${murderers.join(", ")}`)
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
    h("div", {}, h("h2", {}, view.call.answered ? "On the phone to Monty" : "Phone call!"),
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
      return h("div", { class: "gallery" }, view.players.filter(p => challengePicture(view, p)).map(p =>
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
        ? `${byId(view, challenge.operatorId).name} entered ${challenge.entered}. ${challenge.won ? "We're back on air." : "Wrong. Somebody's digit was off."}`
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
  setDrone(DARK.includes(view.phase));
  if (view.phase === "HotSeat" && !newPhase) {
    play(view.lieTest.lies === null ? "tick" : view.lieTest.lies ? "buzzer" : "relief");
    return;
  }
  if (view.phase === "ChoiceReveal" && !newPhase && view.reveal.choices.length > 0) {
    play(view.reveal.choices.at(-1).end ? "bell" : "sting");
    return;
  }
  if (!newPhase) {
    if (view.phase === "Lobby" && view.players.length > previousPlayers) {
      play("arrive");
    }
    return;
  }
  switch (view.phase) {
    case "Opening": case "Challenge": case "Advert": case "Awards": case "TutorialEnd": play("jingle"); break;
    case "HotSeat": play("powerDown"); break;
    case "AdvertResult": play("relief"); break;
    case "ChallengeResult": play(view.challenge.won === false ? "sting" : "relief"); break;
    case "Night": play("midnight"); break;
    case "Messages": [0.5, 1, 1.5].forEach(at => play("whisper", at)); break;
    case "Morning": play(view.death.victimId ? "crash" : "relief"); break;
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
  play("crackle");
}

function showPin(pin) {
  if (pin) {
    $("pin").textContent = `Host: on your tablet, open the address above with /host on the end. PIN ${pin}`;
    $("pin").hidden = false;
  }
}

function drawStudio() {
  const bands = ["#d63c2f", "#ef7b30", "#f3b83b", "#43b3a7"];
  const lamp = i => {
    const x = 150 + i * 180;
    return `<g class="lamp"><path class="beam" d="M${x - 30} 70L${x - 190} 1080h380L${x + 30} 70z" fill="#ffe2a0"/>
      <path d="M${x - 5} 0h10v26h-10z" fill="#0b1617"/><path d="M${x - 24} 24h48l14 44h-76z" fill="#0b1617"/><ellipse class="glass" cx="${x}" cy="69" rx="36" ry="10"/></g>`;
  };
  $("scene").innerHTML = `<svg viewBox="0 0 1920 1080" preserveAspectRatio="xMidYMid slice">
    <g class="stripes" fill="none" stroke-width="46">
      ${bands.map((colour, i) => `<path stroke="${colour}" d="M-60 ${610 + i * 46}H900q${190 - i * 46} 0 ${190 - i * 46} ${-190 + i * 46}V-60"/>`).join("")}
      ${bands.map((colour, i) => `<path stroke="${colour}" d="M1980 ${900 - i * 46}H1560q${-220 + i * 46} 0 ${-220 + i * 46} ${-220 + i * 46}V-60" opacity=".5"/>`).join("")}
    </g>
    <path d="M0 930h1920v150H0z" fill="#0e2324"/><path d="M0 930h1920v8H0z" fill="#b98f55"/>
    ${Array.from({ length: 10 }, (_, i) => lamp(i)).join("")}
    <rect class="shade" width="1920" height="1080"/>
  </svg>`;
}

function lightLamps(view) {
  document.querySelectorAll("#scene .lamp").forEach((lamp, i) => {
    const player = view.players[i];
    lamp.classList.toggle("lit", Boolean(player?.alive));
    lamp.classList.toggle("out", Boolean(player && !player.alive));
  });
}
