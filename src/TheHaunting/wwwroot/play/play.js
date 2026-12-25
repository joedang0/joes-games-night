import { h, byId, card, capital, connect, createTimer, clock, title } from "/shared/common.js";
import { wake, play } from "/tv/sound.js";
import { derbyScreen } from "/derby/play.js";
import { museumContent, museumScreen } from "/museum/play.js";
import { quizContent, quizScreen } from "/quiz/play.js";
import { bingoContent, bingoScreen } from "/bingo/play.js";
import { overloadedContent, overloadedScreen } from "/overloaded/play.js";
import { canSpeak, allowSpeech, speakAs, hush } from "./speech.js";

const app = document.getElementById("app");

const TOKEN = "haunting-token";
const PHOTO_SIZE = 600;

let view = null;
let draft = {};
let draftKey = "";
let photo = null;
/** Whose selfie was skipped on this phone, so that a reload in the middle of a game does not ask again. */
const SKIPPED = "haunting-no-selfie";
/** Remembered on the phone too, so the page is already big before they join. */
const SIMPLE = "haunting-simple";
let strokes = [];
let joinName = "";
let usingSeatCode = false;
let toastTimer = null;
let shownPhotoScreen = null;
let previousContent = "";
let shownScreen = null;
let spoilerTimer = null;
let spoilerEndsAt = null;

const isRinging = () => view?.phase === "Debate" && Boolean(view.prompt) && !view.prompt.answered;

// Browsers only allow sound after a tap, so the ringtone is prepared on the first one.
document.addEventListener("pointerdown", wake);
setInterval(() => {
  if (isRinging()) {
    play("phone");
    navigator.vibrate?.([300, 150, 300]);
  }
}, 3000);

const sizeButton = document.getElementById("text-size");
const isSimple = () => document.documentElement.classList.contains("simple");

function setSimple(on) {
  document.documentElement.classList.toggle("simple", on);
  localStorage.setItem(SIMPLE, on ? "yes" : "");
  sizeButton.textContent = on ? "Aa  Normal screen" : "Aa  Big & simple screen";
}

sizeButton.addEventListener("click", async () => {
  const on = !isSimple();
  setSimple(on);
  if (view?.you && !await send("SetSimpleScreen", on)) {
    setSimple(!on);
  }
});
setSimple(localStorage.getItem(SIMPLE) === "yes");

const setFuse = createTimer(seconds => {
  const element = document.getElementById("fuse");
  if (element) {
    element.textContent = seconds === null ? "" : `The bomb goes off in ${Math.ceil(seconds)} seconds.`;
  }
});

const setTimer = createTimer((seconds, paused) => {
  const element = document.getElementById("timer");
  if (element) {
    element.textContent = seconds === null ? "" : `${clock(seconds)}${paused ? " (paused)" : ""}`;
  }
});

const hub = connect({
  hello: async hub => {
    const token = localStorage.getItem(TOKEN);
    if (!token || !await hub.invoke("PlayerHello", token)) {
      forgetSeat();
    }
  },
  handlers: { view: receive, seatLost: forgetSeat },
  onStatus: online => { document.getElementById("offline").hidden = online; }
});

/** The TV takes a few seconds to announce a banished player's role, so phones wait for it. */
function receive(newView) {
  clearTimeout(spoilerTimer);
  if (newView.isSimple !== undefined && newView.isSimple !== isSimple()) {
    setSimple(newView.isSimple);
  }
  // The styles do the rest, so changing it never redraws a page somebody is typing or drawing on.
  delete newView.isSimple;
  if (newView.phase === "Banished" && view?.phase === "VoteReveal") {
    spoilerTimer = setTimeout(() => show(newView), Math.max(0, (spoilerEndsAt ??= Date.now() + 5500) - Date.now()));
    return;
  }
  spoilerEndsAt = null;
  show(newView);
}

function show(newView) {
  for (const game of ["derby", ...Object.keys(OTHER_GAMES)]) {
    document.body.classList.toggle(game, newView.game === game);
  }
  if (newView.game) {
    showOtherGame(newView);
    return;
  }
  const previousPhase = view?.phase;
  const wasRinging = isRinging();
  const wasTalking = Boolean(view?.prompt?.answered);
  const hadBomb = Boolean(view?.prompt?.hasBomb);
  view = newView;
  const key = `${view.gameId}:${view.phase}:${view.round}:${view.tiedIds?.length}`;
  if (key !== draftKey) {
    draftKey = key;
    draft = Array.isArray(view.prompt?.chosen) ? { answers: view.prompt.chosen } : { ...view.prompt?.chosen };
    draft.sent = Boolean(view.prompt?.answered);
    strokes = [];
    if (previousPhase) {
      navigator.vibrate?.(200);
      scrollTo(0, 0);
    }
  }
  const content = JSON.stringify({ ...view, timer: null, fuse: null });
  // Redrawing the page in the middle of a pen stroke or while typing the code would interrupt it.
  const busy = previousPhase === "Challenge" && view.phase === "Challenge" && !draft.sent
    && (["WrongPicture", "CastingCall"].includes(view.challenge.kind) || view.prompt?.isOperator)
    || previousPhase === "Sharing" && view.phase === "Sharing" && !draft.sent
    || previousPhase === "Ghosts" && view.phase === "Ghosts" && view.prompt?.lastWords && !draft.sent;
  if (content !== previousContent && !busy) {
    previousContent = content;
    render();
  }
  if (view.phase !== "Debate" || !view.prompt) {
    hush();
  } else if (wasRinging && view.prompt.answered && !wasTalking) {
    speak(view.prompt.text);
  }
  document.body.dataset.story = view.episode?.id ?? "broadcast";
  if (isRinging() && !wasRinging) {
    scrollTo(0, 0);
  }
  if (view.prompt?.hasBomb && !hadBomb) {
    scrollTo(0, 0);
    navigator.vibrate?.([200, 80, 200]);
    play("buzzer");
  }
  setTimer(view.timer);
  setFuse(view.fuse);
}

const OTHER_GAMES = {
  museum: { content: museumContent, screen: museumScreen },
  quiz: { content: quizContent, screen: quizScreen },
  bingo: { content: bingoContent, screen: bingoScreen },
  overloaded: { content: overloadedContent, screen: overloadedScreen }
};

/** The other games look after their own screens. */
function showOtherGame(newView) {
  const moved = view?.phase !== newView.phase || view?.raceNumber !== newView.raceNumber || view?.exhibit?.id !== newView.exhibit?.id || view?.number !== newView.number;
  const tasksLeft = v => v?.tasks?.filter(t => !t.sent).length;
  const nextTask = tasksLeft(view) !== tasksLeft(newView);
  view = newView;
  draftKey = "";
  hush();
  const content = OTHER_GAMES[view.game]?.content(view) ?? JSON.stringify(view);
  if (moved || nextTask) {
    strokes = [];
  }
  if (content !== previousContent) {
    previousContent = content;
    render();
  }
  if (moved) {
    scrollTo(0, 0);
    navigator.vibrate?.(200);
  } else if (nextTask) {
    scrollTo(0, 0);
  }
  setTimer(view.timer);
  setFuse(null);
}

function forgetSeat() {
  previousContent = "";
  localStorage.removeItem(TOKEN);
  clearTimeout(spoilerTimer);
  view = null;
  photo = null;
  render();
}

/** Calls the server and shows its message if it refuses. Returns true when accepted. */
async function send(method, ...args) {
  try {
    const error = await hub.invoke(method, ...args);
    if (error) {
      toast(error);
    }
    return !error;
  } catch {
    toast("That didn't get through. Try again in a moment.");
    return false;
  }
}

function speak(text) {
  speakAs(text, view.speech);
}

function toast(message) {
  const element = document.getElementById("toast");
  element.textContent = message;
  element.hidden = false;
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => { element.hidden = true; }, 4000);
}

function button(label, onclick, { plain = false, disabled = false } = {}) {
  return h("button", { type: "button", class: `button ${plain ? "plain" : ""}`, onclick, disabled }, label);
}

/** Screens slide in when they're new, but not when they're only being updated. */
function arriveOnce(screen) {
  app.classList.toggle("arriving", screen !== shownScreen);
  document.body.classList.toggle("menu", !view || view.phase === "Lobby");
  document.body.dataset.choice = view?.gameChoice ?? "";
  shownScreen = screen;
}

function render() {
  const inLobby = view?.phase === "Lobby";
  arriveOnce(!view ? `join ${usingSeatCode}` : inLobby ? photo ? "photo" : "lobby" : `${view.phase} ${view.exhibit?.id ?? view.tasks?.filter(t => !t.sent).length ?? view.number ?? ""}`);
  if (!view) {
    app.replaceChildren(...joinScreen());
  } else if (view.phase === "Resume") {
    app.replaceChildren(h("h1", {}, "One moment"), h("p", {}, "The host is deciding whether to carry on with the last game."));
  } else {
    const me = byId(view, view.you.id);
    const needsPhoto = view.you.retakeRequested || (view.phase === "Lobby" || view.game) && !me.photo && localStorage.getItem(SKIPPED) !== me.id;
    if (needsPhoto || photo) {
      // Redrawing would remove the file input while the phone's camera is still open.
      const screen = photo?.url ?? "camera";
      if (shownPhotoScreen !== screen) {
        app.replaceChildren(...photoScreen(me).filter(Boolean));
        shownPhotoScreen = screen;
      }
      return;
    }
    if (view.game) {
      const screen = view.game === "derby" ? derbyScreen(view, send, render) : OTHER_GAMES[view.game].screen(view, { send, redraw: render, pad: drawingPad });
      app.replaceChildren(...[view.tutorial?.tip && h("p", { class: "tip" }, h("b", {}, "Practice:"), ` ${view.tutorial.tip}`), screen].flat(2).filter(Boolean));
      setTimer(view.timer);
      shownPhotoScreen = null;
      return;
    }
    app.replaceChildren(...gameScreen(me).flat().filter(Boolean));
  }
  shownPhotoScreen = null;
}

// ---------- Joining ----------

function joinScreen() {
  const input = h("input", {
    type: "text",
    id: "join-value",
    maxlength: usingSeatCode ? 6 : 14,
    inputmode: usingSeatCode ? "numeric" : null,
    autocomplete: "off",
    enterkeyhint: "go"
  });
  input.value = joinName;
  input.addEventListener("input", () => { joinName = input.value; });
  const submit = async event => {
    event.preventDefault();
    try {
      const result = await hub.invoke(usingSeatCode ? "ClaimSeat" : "Join", input.value);
      if (result.error) {
        toast(result.error);
        return;
      }
      joinName = "";
      usingSeatCode = false;
      localStorage.setItem(TOKEN, result.token);
      const wantsSimple = isSimple();
      await hub.invoke("PlayerHello", result.token);
      if (wantsSimple) {
        await send("SetSimpleScreen", true);
      }
    } catch {
      toast("The game isn't answering. Check you're on the right Wi-Fi.");
    }
  };
  return [
    title("Joe's Games Night"),
    h("form", { class: "panel", onsubmit: submit },
      h("label", { for: "join-value" }, usingSeatCode ? "Six-digit seat code from the host" : "Your name", input),
      h("button", { class: "button" }, usingSeatCode ? "Take my seat" : "Join the game")),
    button(usingSeatCode ? "I'm new here" : "I was already playing on another phone", () => {
      usingSeatCode = !usingSeatCode;
      joinName = "";
      render();
    }, { plain: true })
  ];
}

function photoScreen(me) {
  const chooser = label => h("label", {},
    h("input", { type: "file", accept: "image/*", capture: "user", onchange: photoChosen }),
    h("span", { class: `button ${photo ? "plain" : ""}` }, label));
  if (photo) {
    return [
      h("h1", {}, "Gorgeous"),
      h("div", { class: "selfie" }, card({ ...me, photo: photo.url })),
      button("Keep it", uploadPhoto),
      chooser("Take another")
    ];
  }
  return [
    h("h1", {}, "Get camera ready"),
    h("p", {}, "Take a selfie. It's your face in every game tonight. It stays on the host's machine and is deleted at the end of the night."),
    chooser("Take selfie"),
    !view.you.retakeRequested && button("Skip and use a cartoon face", () => { localStorage.setItem(SKIPPED, view.you.id); render(); }, { plain: true })
  ];
}

async function photoChosen(event) {
  const chosen = await readPhoto(event);
  if (chosen) {
    photo = chosen;
    render();
  }
}

/** Crops the chosen photo to a small square. Returns null if there isn't one that can be read. */
async function readPhoto(event) {
  const file = event.target.files[0];
  if (!file) {
    return null;
  }
  const image = new Image();
  const source = URL.createObjectURL(file);
  image.src = source;
  try {
    await image.decode();
  } catch {
    toast("That photo couldn't be read. Try again.");
    return null;
  } finally {
    URL.revokeObjectURL(source);
  }
  const side = Math.min(image.naturalWidth, image.naturalHeight);
  const canvas = h("canvas", { width: PHOTO_SIZE, height: PHOTO_SIZE });
  canvas.getContext("2d").drawImage(image,
    (image.naturalWidth - side) / 2, (image.naturalHeight - side) / 2, side, side, 0, 0, PHOTO_SIZE, PHOTO_SIZE);
  const blob = await new Promise(done => canvas.toBlob(done, "image/jpeg", 0.85));
  return { blob, url: URL.createObjectURL(blob) };
}

async function uploadPhoto() {
  if (await upload("/photo", photo.blob)) {
    photo = null;
    render();
  }
}

async function upload(address, blob) {
  try {
    const response = await fetch(address, {
      method: "POST",
      headers: { "X-Player-Token": localStorage.getItem(TOKEN) },
      body: blob
    });
    if (!response.ok) {
      toast(await response.json());
    }
    return response.ok;
  } catch {
    toast("The photo didn't get through. Try again.");
    return false;
  }
}

// ---------- Playing ----------

function waitingScreen(me) {
  const game = view.menu.find(g => g.id === view.gameChoice);
  const others = view.players.filter(p => p.id !== me.id);
  return [
    h("div", { class: "spotlit" }, h("div", { class: "rays" }), card(me)),
    h("h1", {}, "You're in!"),
    h("div", { class: "panel next-up", role: "status" }, game
      ? [h("p", {}, "Next up"), h("h2", {}, game.title), h("p", {}, game.tagline)]
      : [h("h2", {}, "Which game will it be?"), h("p", {}, "Your host is choosing. Watch the TV.")]),
    others.length > 0 && h("h2", { class: "extra" }, "Also here"),
    others.length > 0 && h("div", { class: "people extra" }, others.map(p => card(p))),
    h("p", { class: "quiet" }, "Keep this page open. If your phone locks, just open it again.")
  ];
}

function gameScreen(me) {
  if (view.phase === "Lobby") {
    return waitingScreen(me);
  }
  const playing = !["Credits", "Awards", "TutorialEnd"].includes(view.phase);
  const proof = view.clues.filter(c => c.proven);
  const messages = view.clues.filter(c => !c.proven);
  return [
    h("div", { class: "me" }, card(me),
      h("div", {}, h("h1", {}, me.fullName), me.description && h("div", { class: "quiet extra" }, me.description))),
    h("h2", {}, heading(me), " ", h("span", { id: "timer", class: "quiet" })),
    view.phase === "Opening" && view.twist && h("div", { class: "panel" }, h("h2", {}, view.twist.title), h("p", {}, view.twist.rule)),
    view.tutorial && h("p", { class: "tip" }, h("b", {}, "Practice:"), ` ${view.tip}`),
    actionPanel(),
    playing && secretPanel(),
    proof.length > 0 && h("div", { class: "panel" }, h("h2", {}, "Proven clues"),
      h("ul", { class: "proof" }, proof.map(c => h("li", {}, c.text)))),
    messages.length > 0 && h("div", { class: "panel" }, h("h2", {}, "Ghost messages, may be lies"),
      h("ul", {}, messages.map(c => h("li", {}, `Night ${c.round - 1}: ${c.text}`)))),
    view.players.length > 1 && h("div", { class: "people extra" }, view.players.filter(p => p.id !== me.id).map(p => card(p)))
  ];
}

function heading(me) {
  if (view.phase === "Credits" || view.phase === "Awards") {
    const wasMurderer = me.revealedMurderer;
    return wasMurderer === view.ending.murderersWon ? "You won" : "You lost";
  }
  if (!me.alive && !view.prompt && view.phase !== "TutorialEnd") {
    return me.fate === "Left" ? "You've left the game" : "You're a ghost. Say nothing, and look mournful.";
  }
  return {
    Roles: "Your secret",
    TutorialEnd: "You're ready",
    Opening: "Listen to your host",
    Challenge: view.challenge?.title,
    Sharing: view.twist?.title,
    SharingResult: view.twist?.title,
    Debate: view.isFinale ? capital(view.words.finale) : view.prompt ? isRinging() ? "Your phone is ringing" : `${view.words.caller} is on the line` : "The debate",
    HotSeat: view.prompt ? "You're in the hot seat" : "Watch the hot seat",
    Advert: view.advert?.playerIds.includes(me.id) ? "You're on. Sell it!" : "Watch the performance",
    AdvertVote: view.prompt ? "Who sold it better?" : "They're judging you",
    Footage: "Watch the TV",
    Night: "Night",
    Ghosts: me.alive ? "Your last words" : "Send a message to the living",
    Vote: me.alive ? "The vote" : "If it's a tie, the ghosts decide",
    Choice: `End ${view.words?.show}, or keep going?`
  }[view.phase] ?? "Watch the TV";
}

function actionPanel() {
  const { phase, prompt, you } = view;
  if (phase === "Roles") {
    return button(you.ready ? "Waiting for the others" : "I know who I am", () => send("Ready"), { disabled: you.ready });
  }
  if (!prompt) {
    return null;
  }
  return h("div", { class: "panel action" }, PANELS[phase](prompt));
}

const PANELS = {
  Sharing: prompt => {
    const text = h("textarea", { id: "share", maxlength: 120, rows: 4, "aria-label": "Your answer" });
    text.value = draft.text ?? "";
    text.addEventListener("input", () => { draft.text = text.value; });
    return [
      h("p", { class: "private message" }, prompt.question),
      draft.sent
        ? [h("p", {}, "It's in. Look innocent."), button("Change it", () => change({ sent: false }), { plain: true })]
        : [text, h("p", { class: "quiet" }, "Nobody sees your name, unless yours is the one that gets named."),
          button("Send it in", async () => {
            if (await send("SubmitShare", text.value)) {
              change({ sent: true });
            }
          })]
    ];
  },
  Challenge: prompt => CHALLENGES[view.challenge.kind](prompt),
  Vote: prompt => [
    h("h2", {}, "Who should go?"),
    picker(prompt.options),
    submitButton("SubmitVote", () => draft.targetId, Boolean(draft.targetId))
  ],
  Night: prompt => [
    h("h2", {}, prompt.question),
    prompt.partners.map(line => h("p", {}, line, " If you disagree, fate picks.")),
    picker(prompt.options),
    h("button", {
      type: "button", class: "chip nobody", "aria-pressed": String(draft.targetId === null), onclick: () => change({ targetId: null })
    }, "Nobody tonight"),
    submitButton("SubmitNight", () => ({ targetId: draft.targetId }), draft.targetId !== undefined)
  ],
  Debate: prompt => prompt.answered
    ? [h("p", {}, `${view.words.caller} says:`), h("p", { class: "private message" }, prompt.text),
      canSpeak && button("Hear it again", () => speak(prompt.text), { plain: true }),
      h("p", { class: "quiet" }, "You can tell the others the truth, a lie or nothing at all. It's saved in your secret notes."),
      button("Hang up", () => {
        hush();
        return send("HangUp");
      })]
    : [h("p", {}, canSpeak ? `Turn your volume down low and go somewhere private, then answer. ${view.words.caller} will talk out loud.` : "Take your phone somewhere private, then answer."),
      button("Answer", () => {
        allowSpeech();
        return send("AnswerCall");
      })],
  HotSeat: prompt => {
    const said = draft.said ?? [];
    return [
      h("p", {}, "Say each answer out loud, and tap the same one here. You're allowed to lie."),
      prompt.questions.map((question, i) => [
        h("h2", {}, question.text),
        h("p", { class: "quiet" }, `The true answer is ${question.truth ? "yes" : "no"}.`),
        h("div", { class: "pair" }, [true, false].map(answer => h("button", {
          type: "button", class: "chip", "aria-pressed": String(said[i] === answer),
          onclick: () => change({ said: prompt.questions.map((_, j) => j === i ? answer : said[j] ?? null) })
        }, answer ? "Yes" : "No")))
      ]),
      submitButton("SubmitLieAnswers", () => draft.said, said.length === prompt.questions.length && said.every(a => a !== null))
    ];
  },
  AdvertVote: prompt => [
    picker(prompt.options),
    submitButton("SubmitAdvertVote", () => draft.targetId, Boolean(draft.targetId))
  ],
  Ghosts: prompt => prompt.lastWords ? lastWords() : [
    h("p", {}, h("b", {}, prompt.fragment)),
    h("div", { class: "chips" }, choiceChip("Trust", "trust", true), choiceChip("Don't trust", "trust", false)),
    picker(prompt.options),
    submitButton("SubmitMessage", () => ({ targetId: draft.targetId, trust: draft.trust }), Boolean(draft.targetId) && draft.trust !== undefined)
  ],
  Choice: () => [
    h("p", {}, "It only ends if everyone chooses to end it. If a murderer is still here, they win."),
    h("div", { class: "pair" },
      h("button", { type: "button", class: "button end", "aria-pressed": String(draft.end === true), onclick: () => change({ end: true }) }, `End ${view.words.show}`),
      h("button", { type: "button", class: "button go", "aria-pressed": String(draft.end === false), onclick: () => change({ end: false }) }, "Keep going")),
    submitButton("SubmitChoice", () => draft.end, typeof draft.end === "boolean")
  ]
};

const CHALLENGES = {
  WrongPicture: prompt => draft.sent
    ? h("p", {}, "Your masterpiece is in. Say nothing about what it is.")
    : [h("p", {}, "Draw:"), h("p", { class: "private" }, prompt.private), drawingPad()],
  CastingCall: prompt => {
    if (draft.sent) {
      return h("p", {}, "Your audition is in. Say nothing about the part.");
    }
    const parts = [h("p", {}, "Pull this face:"), h("p", { class: "private" }, prompt.private)];
    if (draft.drawing) {
      return [...parts, h("p", {}, "Draw yourself doing it."), drawingPad()];
    }
    const chooser = h("label", {},
      h("input", { type: "file", accept: "image/*", capture: "user", onchange: async event => {
        const audition = await readPhoto(event);
        if (audition) {
          change({ audition });
        }
      } }),
      h("span", { class: `button ${draft.audition ? "plain" : ""}` }, draft.audition ? "Take another" : "Take selfie"));
    return draft.audition
      ? [...parts, h("img", { class: "audition", src: draft.audition.url, alt: "Your audition photo" }),
        button("Send it in", async () => {
          if (await upload("/audition", draft.audition.blob)) {
            change({ sent: true });
          }
        }), chooser]
      : [...parts, chooser, button("No camera? Draw it instead", () => change({ drawing: true }), { plain: true })];
  },
  PassTheBomb: prompt => {
    if (!view.challenge.startedAt) {
      return h("p", {}, "Wait for the host to light the fuse.");
    }
    if (view.challenge.bombIsFinished) {
      return h("p", {}, "It's over. Watch the TV.");
    }
    if (!prompt.hasBomb) {
      return h("p", {}, "The bomb isn't on your phone. Keep listening, and say so if you've had it.");
    }
    return [
      h("p", { class: "private bomb" }, "You've got the bomb!"),
      h("p", {}, "Tap somebody who hasn't had it."),
      h("div", { class: "pair" }, view.players.filter(p => p.alive && p.id !== view.you.id).map(p =>
        button(p.name, () => send("SubmitAnswers", [p.id]))))
    ];
  },
  TenSeconds: prompt => !view.challenge.startedAt
    ? h("p", {}, "Watch the TV. When the clock starts, a button will appear here.")
    : prompt.answered
      ? h("p", {}, "Tapped. Keep a straight face.")
      : h("button", { type: "button", class: "button tap", onclick: () => send("SubmitAnswers", ["now"]) }, "Ten seconds!"),
  PrizePot: () => [
    h("p", {}, "Nobody will be told what you chose. If you steal, you can't be murdered tonight."),
    h("div", { class: "pair" }, answerChip("in", "Put £100 in"), answerChip("steal", "Steal £100")),
    submitButton("SubmitAnswers", () => draft.answers, Boolean(draft.answers))
  ],
  CutTheWire: prompt => [
    h("p", {}, "Your list. Read it out:"),
    h("p", { class: "private" }, prompt.private),
    h("h2", {}, "Which wire should we cut?"),
    h("div", { class: "pair" }, view.challenge.wires.map((name, i) => answerChip(String(i), h("span", { class: `wire-name ${name}` }, name)))),
    submitButton("SubmitAnswers", () => draft.answers, Boolean(draft.answers))
  ],
  DeadAir: prompt => {
    const parts = [h("p", {}, "Say this out loud, or something like it:"), h("p", { class: "private" }, prompt.private)];
    if (!prompt.isOperator) {
      return parts;
    }
    const input = h("input", {
      type: "text", id: "code", class: "keypad", inputmode: "numeric", autocomplete: "off", maxlength: view.challenge.digits, disabled: draft.sent,
      oninput: () => { draft.answers = [input.value]; confirm.disabled = !new RegExp(`^\\d{${view.challenge.digits}}$`).test(input.value); }
    });
    input.value = draft.answers?.[0] ?? "";
    const confirm = button(draft.sent ? "Code sent" : "Send the code", async () => {
      if (await send("SubmitAnswers", draft.answers)) {
        change({ sent: true });
      }
    }, { disabled: true });
    return [...parts, h("label", { for: "code" }, `You're entering the code. ${view.challenge.digits} digits, one try.`, input), confirm];
  },
  Blackout: () => [
    h("p", {}, "Which box changed? Hold the panel below for your private note."),
    h("div", { class: "boxes" }, Array.from({ length: 12 }, (_, i) => h("button", {
      type: "button", class: "chip", "aria-pressed": String(draft.answers?.[0] === String(i)), onclick: () => change({ answers: [String(i)] })
    }, i + 1))),
    submitButton("SubmitAnswers", () => draft.answers, Boolean(draft.answers))
  ],
  MostLikely: () => {
    const answers = draft.answers ?? [];
    return [
      view.challenge.questions.map((question, i) => [
        h("h2", {}, question),
        h("div", { class: "chips" }, view.players.filter(p => p.alive).map(p => h("button", {
          type: "button", class: "chip", "aria-pressed": String(answers[i] === p.id),
          onclick: () => change({ answers: view.challenge.questions.map((_, j) => j === i ? p.id : answers[j] ?? null) })
        }, p.name)))
      ]),
      submitButton("SubmitAnswers", () => draft.answers, answers.length === view.challenge.questions.length && answers.every(Boolean))
    ];
  }
};

function answerChip(value, label) {
  return h("button", { type: "button", class: "chip", "aria-pressed": String(draft.answers?.[0] === value), onclick: () => change({ answers: [value] }) }, label);
}

function lastWords() {
  return draft.sent
    ? h("p", {}, "Saved. Let's hope nobody ever sees it.")
    : [h("p", {}, "Draw something to help the others if you don't wake up. No letters or numbers. It's only shown if you're murdered."), drawingPad()];
}

/** @param submit takes the finished strokes and says whether they were accepted */
function drawingPad(submit = finishDrawing) {
  const canvas = h("canvas", { class: "pad", width: 1000, height: 1000 });
  const pen = canvas.getContext("2d");
  pen.lineWidth = 18;
  pen.lineCap = pen.lineJoin = "round";
  pen.strokeStyle = "#1d2b2c";
  const redraw = () => {
    pen.clearRect(0, 0, 1000, 1000);
    for (const stroke of strokes) {
      pen.beginPath();
      pen.moveTo(stroke[0], stroke[1]);
      for (let i = 0; i < stroke.length; i += 2) {
        pen.lineTo(stroke[i], stroke[i + 1]);
      }
      pen.stroke();
    }
    done.disabled = strokes.length === 0;
  };
  const position = event => {
    const bounds = canvas.getBoundingClientRect();
    return [event.clientX - bounds.left, event.clientY - bounds.top]
      .map(n => Math.max(0, Math.min(1000, Math.round(n / bounds.width * 1000))));
  };
  canvas.addEventListener("pointerdown", event => {
    canvas.setPointerCapture(event.pointerId);
    strokes.push(position(event));
    redraw();
  });
  canvas.addEventListener("pointermove", event => {
    if (!event.buttons || strokes.length === 0) {
      return;
    }
    const stroke = strokes.at(-1);
    const [x, y] = position(event);
    if (Math.hypot(x - stroke.at(-2), y - stroke.at(-1)) > 9) {
      stroke.push(x, y);
      redraw();
    }
  });
  const done = button("Finished", async () => {
    done.disabled = true;
    if (!await submit(strokes)) {
      done.disabled = false;
    }
  });
  redraw();
  return [canvas, h("div", { class: "pair" },
    button("Undo", () => { strokes.pop(); redraw(); }, { plain: true }),
    button("Clear", () => { strokes = []; redraw(); }, { plain: true })), done];
}

async function finishDrawing() {
  const accepted = await send("SubmitDrawing", strokes);
  if (accepted) {
    change({ sent: true });
  }
  return accepted;
}

function picker(ids) {
  return h("div", { class: "picker" }, ids.map(id => h("button", {
    type: "button",
    class: "pick",
    "aria-pressed": String(draft.targetId === id),
    onclick: () => change({ targetId: id })
  }, card(byId(view, id)))));
}

function choiceChip(label, field, value) {
  return h("button", { type: "button", class: "chip", "aria-pressed": String(draft[field] === value), onclick: () => change({ [field]: value }) }, label);
}

function change(fields) {
  draft = { ...draft, sent: false, ...fields };
  const scroll = scrollY;
  render();
  setTimer(view.timer);
  setFuse(view.fuse);
  scrollTo(0, scroll);
}

function submitButton(method, build, possible) {
  return button(draft.sent ? "Sent. You can still change it." : "Confirm", async () => {
    if (await send(method, build())) {
      change({ sent: true });
    }
  }, { disabled: !possible || draft.sent });
}

/** Hidden until held down, because people sit close together. */
function secretPanel() {
  const { you } = view;
  const privateNote = view.challenge?.kind === "Blackout" && view.prompt?.private;
  const panel = h("button", { type: "button", class: "panel secret" },
    h("span", { class: "cover" }, "Hold to see your secret role and notes"),
    h("span", { class: "shown" },
      privateNote && h("b", {}, privateNote),
      h("b", { id: "fuse" }),
      h("h2", {}, `You are ${you.roleName}`),
      h("span", {}, you.roleHelp),
      you.isMurderer && h("b", {}, you.accomplices.length > 0 ? `Your fellow murderer${you.accomplices.length > 1 ? "s" : ""}: ${you.accomplices.join(" and ")}.` : "You work alone."),
      you.notes.length > 0 && h("ul", {}, you.notes.map(n => h("li", {}, `Day ${n.round}: ${n.text}`)))));
  const show = open => () => panel.classList.toggle("open", open);
  panel.addEventListener("pointerdown", show(true));
  ["pointerup", "pointercancel", "pointerleave", "blur", "keyup"].forEach(e => panel.addEventListener(e, show(false)));
  panel.addEventListener("keydown", event => { if (event.key === " " || event.key === "Enter") { show(true)(); } });
  panel.addEventListener("contextmenu", event => event.preventDefault());
  return panel;
}
