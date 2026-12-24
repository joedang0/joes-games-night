import { h } from "/shared/common.js";
import { play } from "./sound.js";

const wait = ms => new Promise(done => setTimeout(done, ms));
const between = (low, high) => low + Math.random() * (high - low);
const oneOf = list => list[Math.floor(Math.random() * list.length)];
const shuffled = list => list.map(item => [Math.random(), item]).sort((a, b) => a[0] - b[0]).map(([, item]) => item);

const GREETINGS = ["Woof!", "Arf!", "Walkies?", "Got any sausages?", "Is it dinner yet?"];

/** Logan, the French bulldog who lives on the main menu. He runs along the top of the posters or the bottom of the screen, and gets up to something different each time. */
export function createLogan(root) {
  new Image().src = "/tv/logan-tricks.png";
  const body = h("i", {}, h("b", { class: "held" }));
  const speech = h("span", { class: "woof" });
  const dog = h("div", { class: "logan", "aria-hidden": "true" }, body, h("span", { class: "snore" }, "z"), h("div", { class: "bits" }, h("em", {}), h("em", {}), h("em", {})), speech);
  const ball = h("div", { class: "logan-toy", "aria-hidden": "true" }, h("b", { class: "tennis-ball" }));
  const butterfly = h("div", { class: "logan-toy", "aria-hidden": "true" }, h("b", { class: "butterfly" }));

  /** Goes up each time he arrives or leaves, so an old outing never carries on alongside a new one. */
  let visit = 0;
  let isHere = false;
  let width = 0;

  function place(ledge) {
    const screen = root.getBoundingClientRect();
    const posters = root.querySelector(".posters").getBoundingClientRect();
    width = screen.width;
    for (const thing of [dog, ball, butterfly]) {
      thing.style.top = `${(ledge === "floor" ? screen.bottom : posters.top) - screen.top}px`;
      thing.classList.toggle("low", ledge === "floor");
    }
    dog.classList.toggle("behind", ledge === "behind");
  }

  const at = (x, y = "-100%") => `translate(${x * width}px, ${y})`;
  const face = isLeft => dog.classList.toggle("left", isLeft);

  function tidyUp() {
    dog.dataset.doing = dog.dataset.holding = "";
    dog.classList.remove("barking", "behind");
    ball.classList.remove("out");
    butterfly.classList.remove("out");
    [dog, ball, butterfly].forEach(thing => thing.getAnimations().forEach(a => a.cancel()));
  }

  /** The outing in progress: every step stops it if he's since left the menu. */
  function outing(thisVisit) {
    const check = () => {
      if (visit !== thisVisit) {
        throw new Error("Logan has gone");
      }
    };
    const rest = async (doing, ms) => {
      check();
      dog.dataset.doing = doing;
      await wait(ms);
      check();
    };
    const move = async (doing, from, to, ms, easing = "linear") => {
      check();
      dog.dataset.doing = doing;
      await dog.animate([{ transform: from }, { transform: to }], { duration: ms, easing, fill: "forwards" }).finished.catch(() => {});
      check();
    };
    const run = (from, to, pace = 5200) => {
      check();
      face(to < from);
      return move("run", at(from), at(to), Math.abs(to - from) * pace);
    };
    const leap = (from, to) => {
      check();
      face(to < from);
      play("hop");
      body.animate([{ translate: "0 0", easing: "ease-out" }, { translate: "0 -5rem", easing: "ease-in" }, { translate: "0 0" }], { duration: 620 });
      return move("leap", at(from), at(to), 620);
    };
    const say = async (doing, words, sound, ms) => {
      check();
      speech.textContent = words;
      dog.classList.add("barking");
      play(sound);
      await rest(doing, ms);
      dog.classList.remove("barking");
    };
    /** Makes the same noise a few times while he's busy. */
    const repeat = async (doing, times, sound, ms) => {
      for (let turn = 0; turn < times; turn++) {
        check();
        play(sound);
        await rest(doing, ms);
      }
    };
    return { rest, move, run, leap, say, repeat, isStillHere: () => visit === thisVisit };
  }

  /** How far through its flight the ball lands each time. */
  const BOUNCES = [.2, .52, .76, .92];

  function throwBall(from, to, isStillHere) {
    BOUNCES.forEach(moment => setTimeout(() => isStillHere() && play("ballBounce"), moment * 2300));
    ball.classList.add("out");
    ball.animate([{ transform: at(from) }, { transform: at(to) }], { duration: 2300, easing: "cubic-bezier(.2, .6, .5, 1)", fill: "forwards" });
    const hop = (height, offset) => [{ transform: `translateY(-${height}rem)`, offset, easing: "ease-in" }];
    const land = offset => [{ transform: "none", offset, easing: "ease-out" }];
    ball.firstChild.animate([...hop(6, 0), ...land(BOUNCES[0]), ...hop(4, .36), ...land(BOUNCES[1]), ...hop(2, .64), ...land(BOUNCES[2]), ...hop(.7, .84), ...land(BOUNCES[3]), ...land(1)], { duration: 2300 });
  }

  /** Players' seats with a face in them, once their entrance is over. */
  const takenSeats = () => [...root.querySelectorAll(".seat:not(.away)")].filter(seat => seat.childElementCount);

  const antics = {
    async hello({ rest, run, say }, start, end) {
      const spot = between(0.04, 0.4);
      await run(start, spot);
      await rest("sit", 1800);
      await say("sit", oneOf(GREETINGS), "woof", 1900);
      await rest("sit", 1500);
      await run(spot, oneOf([start, end]));
    },

    async ball({ rest, run, isStillHere }, start, end) {
      const direction = Math.sign(end - start);
      const spot = between(0.4, 0.55);
      throwBall(start, spot + direction * 0.05, isStillHere);
      await wait(700);
      if (Math.random() < 0.4) {
        // Far too keen: he goes straight past it and has to come back.
        await run(start, spot + direction * 0.2, 3000);
        await rest("sit", 1100);
        await run(spot + direction * 0.2, spot + direction * 0.06, 4200);
      } else {
        await run(start, spot, 3600);
      }
      ball.classList.remove("out");
      dog.dataset.holding = "ball";
      play("squeak");
      await run(spot, start, 4600);
    },

    async sleep({ rest, run, repeat }, start, end) {
      const spot = between(0.04, 0.4);
      await run(start, spot);
      await rest("sit", 1800);
      await repeat("sleep", 4, "snore", 2400);
      await rest("sit", 1200);
      await run(spot, oneOf([start, end]));
    },

    async zoomies({ run, say }, start, end) {
      const spot = start < end ? 0.25 : 0.65;
      await run(start, spot);
      await say("bow", "Play!", "woof", 1900);
      play("scamper");
      await run(spot, end, 2400);
      for (const [from, to] of [[end, start], [start, end]]) {
        play("scamper");
        await run(from, to, 2400);
      }
    },

    async tail({ rest, run }, start, end) {
      const spot = between(0.1, 0.4);
      await run(start, spot);
      play("scamper");
      for (let turn = 0; turn < 9; turn++) {
        await run(spot + (turn % 2 ? 0.02 : 0), spot + (turn % 2 ? 0 : 0.02), 11000);
      }
      await rest("sit", 2200);
      await run(spot, end);
    },

    async scratch({ rest, run, repeat }, start, end) {
      const spot = between(0.04, 0.6);
      await run(start, spot);
      await rest("sit", 1200);
      await repeat("scratch", 3, "thump", 640);
      await rest("sit", 900);
      await repeat("scratch", 4, "thump", 640);
      await rest("sit", 1000);
      await run(spot, end);
    },

    async tummyRub({ rest, run, repeat }, start, end) {
      const spot = between(0.06, 0.55);
      await run(start, spot);
      await rest("sit", 1000);
      await rest("side", 240);
      await repeat("belly", 4, "pant", 1100);
      await rest("side", 240);
      await rest("sit", 1000);
      await run(spot, end);
    },

    async dig({ rest, run, repeat }, start, end) {
      const spot = between(0.1, 0.6);
      await run(start, spot);
      await repeat("dig", 5, "digging", 620);
      dog.dataset.holding = oneOf(["bone", "bone", "ball"]);
      play("squeak");
      await rest("sit", 1500);
      await run(spot, end, 4600);
    },

    async dance({ rest, run, say }, start, end) {
      const spot = between(0.06, 0.6);
      await run(start, spot);
      await rest("sit", 900);
      await rest("dance", 6000);
      await say("bow", "Ta-da!", "woof", 1800);
      await run(spot, end);
    },

    async howl({ rest, run, say }, start, end) {
      const spot = between(0.04, 0.4);
      await run(start, spot);
      await rest("sit", 1000);
      await say("howl", "Awoo!", "howl", 1800);
      await rest("sit", 700);
      await say("howl", "Awoooooo!", "howl", 2100);
      await rest("sit", 1400);
      await run(spot, end);
    },

    async butterfly({ rest, run, leap, isStillHere }, start, end) {
      const direction = Math.sign(end - start);
      const spot = direction > 0 ? between(0.2, 0.4) : between(0.5, 0.7);
      const flit = (from, fromHeight, to, toHeight, ms) => isStillHere() && butterfly.animate([{ transform: at(from, `${-fromHeight}rem`) }, { transform: at(to, `${-toHeight}rem`) }], { duration: ms, easing: "ease-in-out", fill: "forwards" });
      const ahead = x => x + direction * 0.08;
      butterfly.classList.add("out");
      flit(ahead(start), 9, ahead(spot), 8, Math.abs(spot - start) * 5200);
      await run(start, spot);
      for (let hop = 0; hop < 2; hop++) {
        const [from, to] = [spot + direction * 0.07 * hop, spot + direction * 0.07 * (hop + 1)];
        flit(ahead(from), hop ? 11 : 8, ahead(to), 11, 620);
        await leap(from, to);
        await rest("sit", 700);
      }
      // It lands on his nose, which tickles.
      const seat = spot + direction * 0.14;
      const nose = seat + (direction > 0 ? 5.9 : 0.4) * parseFloat(getComputedStyle(document.documentElement).fontSize) / width;
      flit(ahead(seat), 11, nose, 6.6, 1200);
      await rest("sit", 1200);
      await rest("still", 1500);
      await rest("sniff", 700);
      play("sneeze");
      flit(nose, 6.6, end, 16, 2600);
      await rest("sneeze", 700);
      await rest("sit", 1400);
      butterfly.classList.remove("out");
      await run(seat, end);
    },

    async sausages({ rest, run }, start, end) {
      dog.dataset.holding = "sausages";
      play("scamper");
      await run(start, end, 4200);
      dog.dataset.holding = "";
      await wait(1400);
      const spot = between(0.2, 0.6);
      await run(end, spot);
      play("slurp");
      await rest("lick", 1900);
      await run(spot, start);
    },

    async peek({ rest, move, say }) {
      const choice = root.querySelector(".poster.chosen");
      const screen = root.getBoundingClientRect();
      const spots = shuffled(choice ? [0.15, 0.4, 0.65].map(part => [choice, part]) : [...root.querySelectorAll(".poster")].map(poster => [poster, between(0.05, 0.3)])).slice(0, 3)
        .map(([poster, part]) => { const box = poster.getBoundingClientRect(); return (box.left - screen.left + box.width * part) / width; });
      for (const [turn, x] of spots.entries()) {
        face(Math.random() < 0.5);
        play("hop");
        await move("sit", at(x, "8%"), at(x, "-62%"), 380, "cubic-bezier(.3, 1.6, .5, 1)");
        if (turn === 2) {
          await say("still", "Boo!", "woof", 1500);
        } else {
          await rest("still", between(700, 1300));
        }
        await move("sit", at(x, "-62%"), at(x, "8%"), 260, "ease-in");
        await wait(500);
      }
    },

    async kiss({ rest, move, run, say, repeat }, start, end) {
      const seat = oneOf(takenSeats());
      if (!seat) {
        return;
      }
      const name = seat.querySelector(".name").textContent;
      const box = seat.getBoundingClientRect();
      const size = dog.offsetWidth;
      // He sits on whichever side has room for him.
      const isOnRight = box.left < size;
      const spot = (box.left - root.getBoundingClientRect().left + (isOnRight ? box.width - size * 0.12 : -size * 0.88)) / width;
      await run(start, spot);
      face(isOnRight);
      await rest("sit", 700);
      seat.animate([{ rotate: "0deg" }, { rotate: "-7deg" }, { rotate: "6deg" }, { rotate: "0deg" }], { duration: 550, iterations: 3 });
      await repeat("lick", 3, "slurp", 550);
      await say("sit", `I love ${name}!`, "woof", 2000);
      await run(spot, end);
    }
  };

  // Dancing needs the floor, as the title would hide his head up on the posters.
  const FLOOR = ["zoomies", "kiss", "dance"];
  const EITHER_LEDGE = ["ball", "sausages", "dig"];

  async function live(thisVisit) {
    // He always says hello first, then works through everything he knows before doing any of it again.
    let plans = ["hello"];
    let last = "";
    await wait(3000);
    while (visit === thisVisit) {
      if (!plans.length) {
        plans = shuffled(Object.keys(antics));
        if (plans[0] === last) {
          plans.push(plans.shift());
        }
      }
      last = plans.shift();
      if (last === "kiss" && !takenSeats().length) {
        continue;
      }
      tidyUp();
      place(last === "peek" ? "behind" : FLOOR.includes(last) || EITHER_LEDGE.includes(last) && Math.random() < 0.5 ? "floor" : "posters");
      const [start, end] = oneOf([[-0.15, 1.05], [1.05, -0.15]]);
      await antics[last](outing(thisVisit), start, end);
      await wait(between(2500, 5500));
    }
  }

  return {
    arrive() {
      if (isHere) {
        return;
      }
      isHere = true;
      visit++;
      // Before the posters, so he can hide behind them.
      root.querySelector(".posters").before(ball, dog, butterfly);
      tidyUp();
      if (matchMedia("(prefers-reduced-motion: reduce)").matches) {
        place("posters");
        dog.dataset.doing = "sit";
        dog.style.transform = at(0.08);
        return;
      }
      live(visit).catch(() => {});
    },
    leave() {
      isHere = false;
      visit++;
    }
  };
}
