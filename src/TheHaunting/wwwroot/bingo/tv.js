import { byId, h } from "/shared/common.js";
import { createCrowd, face, standings } from "/shared/crowd.js";
import { confetti, fadeAway, pop } from "/shared/motion.js";
import { play } from "/tv/sound.js";
import { setMusic } from "/tv/music.js";
import { picture } from "./pictures.js";

const LAST_NUMBER = 25;
const cog = (size, left, top, turns) => {
  const holder = h("div", { class: "cog", style: `width: ${size}rem; height: ${size}rem; left: ${left}; top: ${top}rem; --turns: ${turns}` });
  holder.innerHTML = `<svg viewBox="-50 -50 100 100">${Array.from({ length: 10 }, (_, i) => `<rect x="-7" y="-49" width="14" height="20" transform="rotate(${i * 36})"/>`).join("")}<circle r="39"/><circle r="27" class="hole"/><path d="M-30 0H30M0-30V30" stroke-width="9"/><circle r="10"/></svg>`;
  return holder;
};
const strip = (name, path) => {
  const holder = h("div", { class: `strip ${name}` });
  holder.innerHTML = `<svg viewBox="0 0 400 60" preserveAspectRatio="none"><path d="${path}"/></svg>`;
  return holder;
};

/** A paper theatre: flat cut-outs on strings, one behind another. */
const theatre = () => h("div", { class: "theatre", "aria-hidden": "true" },
  cog(15, "2%", 6, 1), cog(9, "11%", 17, -1.7), cog(11, "1%", 23, 1.4), cog(15, "82%", 6, -1), cog(9, "79.5%", 18, 1.7), cog(11, "88%", 23, -1.4),
  h("div", { class: "playhouse" },
    strip("clouds one", "M0 0H400V22Q380 44 350 26Q330 48 300 28Q270 50 240 26Q210 46 180 26Q150 50 120 28Q90 46 60 26Q30 46 0 24Z"),
    strip("clouds two", "M0 0H400V12Q370 32 340 14Q310 34 280 14Q250 32 220 14Q180 34 150 14Q120 32 90 14Q50 34 0 12Z"),
    strip("hills one", "M0 60V34Q50 4 110 30T220 22T330 28T400 14V60Z"), strip("hills two", "M0 60V44Q60 22 130 42T260 38T400 40V60Z"),
    h("div", { class: "boards" }), h("div", { class: "drape left" }), h("div", { class: "drape right" }), h("div", { class: "pelmet" })),
  h("div", { class: "arch" }, h("i", {}), h("i", {})));

/** Draws the theatre over the top of the normal TV page. Call update with every view, and stop when it's over. */
export function createBingo(root) {
  let view = null;
  let scene = "";
  let winks = null;
  const stage = theatre();
  const show = h("div", { class: "show" });
  const where = h("div", { class: "where" });
  const tickets = h("div", { class: "tickets" }, Array.from({ length: LAST_NUMBER }, (_, i) => h("i", {}, String(i + 1))));
  const guests = h("div", { class: "guests" });
  const coach = h("p", { class: "coach" });
  const crowd = createCrowd(guests);

  function update(newView) {
    const isNew = !view;
    view = newView;
    if (isNew) {
      root.hidden = false;
      root.replaceChildren(stage, tickets, show, where, guests, coach);
    }
    root.dataset.phase = view.phase;
    root.classList.toggle("coached", Boolean(view.tutorial?.tip));
    coach.hidden = !view.tutorial?.tip;
    coach.replaceChildren(...view.tutorial?.tip ? [h("b", {}, "Practice"), h("span", {}, view.tutorial.tip)] : []);
    where.replaceChildren(...["Intro", "Winner", "PracticeOver"].includes(view.phase) ? [] : [
      h("b", {}, view.tutorial ? "Practice card" : view.card.isDouble ? "Last card: double prizes" : `Card ${view.card.number} of ${view.card.total}`),
      h("span", {}, view.prizeFor === "line" ? "Playing for a line" : "Playing for a full house")]);
    [...tickets.children].forEach((ticket, i) => ticket.classList.toggle("out", view.called.includes(i + 1)));
    crowd.update(view.players, markGuest);
    const latest = `${view.phase} ${view.number}`;
    if (latest !== scene) {
      scene = latest;
      clearTimeout(winks);
      fadeAway(show);
      show.replaceChildren(...[SCENES[view.phase](view)].flat().filter(Boolean));
      soundsFor();
    } else if (view.phase === "Logan") {
      show.querySelector(".sign p:last-child").textContent = havePicked(view);
    }
    const mood = { Intro: "lineup", Calling: "talk", Logan: "race", Claim: "talk", Prize: "gallery", Scores: "lineup", Winner: "result" }[view.phase] ?? "gallery";
    setMusic(view.musicOff || view.paused ? null : view.card.isDouble && !view.tutorial || view.phase === "Winner" ? "bingo-final" : "bingo", mood);
  }

  function markGuest(seat, player) {
    const board = view.boards.find(b => b.id === player.id);
    const extra = seat.querySelector(".extra");
    if (extra.childElementCount !== (board ? 9 : 0)) {
      extra.replaceChildren(...board ? board.tapped.map(() => h("i", {})) : []);
    }
    board?.tapped.forEach((isTapped, i) => {
      const cell = extra.children[i];
      if (isTapped && !cell.classList.contains("on")) {
        pop(cell, 2, 350);
        play("dab");
      }
      cell.classList.toggle("on", isTapped);
    });
    seat.classList.toggle("close", board?.toGo === 1 && view.phase === "Calling");
    seat.classList.toggle("won", view.winnerIds.includes(player.id));
  }

  function soundsFor() {
    switch (view.phase) {
      case "Calling":
        if (view.ball) {
          stage.classList.remove("turning");
          void stage.offsetWidth;
          stage.classList.add("turning");
          play("lever");
          play("unfold", 1);
          play("ding", 1.45);
        }
        break;
      case "Logan":
        play("scamper");
        play("woof", 0.7);
        play("scamper", 1.6);
        play("squeak", 2.4);
        break;
      case "Claim":
        play("drumroll");
        break;
      case "Prize":
        play("bell");
        play("cheer", 0.3);
        play("fanfare", 0.5);
        root.append(confetti(30));
        break;
      case "Winner":
        play("fanfare");
        play("cheer", 0.8);
        winks = setTimeout(() => { if (view?.phase === "Winner") { root.append(confetti()); } }, 900);
        break;
      default:
        play(view.phase === "Intro" ? "curtain" : "jingle");
    }
  }

  function stop() {
    if (!view) {
      return;
    }
    view = null;
    scene = "";
    clearTimeout(winks);
    setMusic(null);
    root.hidden = true;
    root.replaceChildren();
  }

  return { update, stop };
}

/** Somebody's selfie on a stick. A different person takes the part each time. */
const puppet = (view, n, side) => {
  const player = view.players[n % view.players.length];
  return player && h("div", { class: `puppet ${side}` }, h("i", {}), h("div", { class: "ruff" }), face(player));
};
const sign = (title, ...lines) => h("div", { class: "sign" }, h("i", {}), h("i", {}), h("h1", {}, title), lines.filter(Boolean).map(line => h("p", {}, line)));
const winners = view => h("div", { class: "stars" }, view.winnerIds.map(id => byId(view, id)).filter(Boolean).map(player => h("div", {}, face(player), h("b", {}, player.fullName))));

const havePicked = view => `${view.ready.done} of ${view.ready.total} have picked`;

const SCENES = {
  Intro: view => [sign("Pop-up Bingo", view.tutorial ? "A quick practice" : "Every number is a star"), puppet(view, 0, "left"), puppet(view, 1, "right")],
  Calling: view => view.ball
    ? h("div", { class: "popup" }, h("div", { class: "medal" }, h("b", {}, String(view.ball.number))), h("div", { class: "prop" }, picture(view.ball.picture)), puppet(view, view.called.length, "right"), h("p", { class: "rhyme" }, view.ball.rhyme))
    : sign("Eyes down!", "The first number is coming up"),
  Logan: view => [sign("Logan's got the ball!", "Tap any number you like. It's free!", havePicked(view)), h("div", { class: "thief", "aria-hidden": "true" }, h("i", {}), h("b", {}, "?"))],
  Claim: view => sign(view.winning > 1 ? "Two bingos at once!".replace("Two", ["Two", "Three", "Four", "Five"][view.winning - 2] ?? "Lots of") : "Somebody's got it!", "Check your phone. Is it you?"),
  Prize: view => h("div", { class: "prize" }, h("h1", {}, "Bingo!"), winners(view), h("p", {}, `${view.points} points and ${view.prize}`)),
  Scores: view => h("div", { class: "scores" }, h("h1", {}, "The scores so far"), standings(view.players)),
  Winner: view => h("div", { class: "prize final" }, h("h1", {}, view.winnerIds.length > 1 ? "The stars of the show" : "The star of the show"), winners(view), h("p", {}, `${Math.max(0, ...view.players.map(p => p.score))} points`)),
  PracticeOver: () => sign("That's all there is to it!", "The real game has three cards")
};
