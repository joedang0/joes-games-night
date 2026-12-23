import { h } from "/shared/common.js";
import { play } from "./sound.js";

const wait = ms => new Promise(done => setTimeout(done, ms));
const between = (low, high) => low + Math.random() * (high - low);
const either = (a, b) => Math.random() < 0.5 ? a : b;

/** Logan, the French bulldog who lives on the main menu. He runs along the top of the posters or the bottom of the screen, and gets up to something different each time. */
export function createLogan(root) {
  const body = h("i", {}, h("b", { class: "tennis-ball" }));
  const dog = h("div", { class: "logan", "aria-hidden": "true" }, body, h("span", { class: "snore" }, "z"), h("span", { class: "woof" }, "Woof!"));
  const ball = h("div", { class: "logan-ball", "aria-hidden": "true" }, h("b", { class: "tennis-ball" }));

  /** Goes up each time he arrives or leaves, so an old outing never carries on alongside a new one. */
  let visit = 0;
  let isHere = false;
  let width = 0;

  function place(ledge) {
    const screen = root.getBoundingClientRect();
    const posters = root.querySelector(".posters").getBoundingClientRect();
    width = screen.width;
    for (const thing of [dog, ball]) {
      thing.style.top = `${(ledge === "posters" ? posters.top : screen.bottom) - screen.top}px`;
      thing.classList.toggle("low", ledge !== "posters");
    }
  }

  const at = x => `translate(${x * width}px, -100%)`;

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
    const run = async (from, to, pace = 5200) => {
      check();
      dog.dataset.doing = "run";
      dog.classList.toggle("left", to < from);
      await dog.animate([{ transform: at(from) }, { transform: at(to) }], { duration: Math.abs(to - from) * pace, fill: "forwards" }).finished.catch(() => {});
      check();
    };
    return { rest, run, isStillHere: () => visit === thisVisit };
  }

  /** How far through its flight the ball lands each time. */
  const BOUNCES = [.2, .52, .76, .92];

  function throwBall(from, to, isStillHere) {
    BOUNCES.forEach(moment => setTimeout(() => isStillHere() && play("ballBounce"), moment * 2300));
    ball.classList.add("thrown");
    ball.animate([{ transform: at(from) }, { transform: at(to) }], { duration: 2300, easing: "cubic-bezier(.2, .6, .5, 1)", fill: "forwards" });
    const hop = (height, offset) => [{ transform: `translateY(-${height}rem)`, offset, easing: "ease-in" }];
    const land = offset => [{ transform: "none", offset, easing: "ease-out" }];
    ball.firstChild.animate([...hop(6, 0), ...land(BOUNCES[0]), ...hop(4, .36), ...land(BOUNCES[1]), ...hop(2, .64), ...land(BOUNCES[2]), ...hop(.7, .84), ...land(BOUNCES[3]), ...land(1)], { duration: 2300 });
  }

  const antics = {
    async hello({ rest, run }, start, end) {
      const spot = between(0.04, 0.4);
      await run(start, spot);
      await rest("sit", 2600);
      dog.classList.add("barking");
      play("woof");
      await rest("sit", 1500);
      dog.classList.remove("barking");
      await rest("sit", 1500);
      await run(spot, either(start, end));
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
      ball.classList.remove("thrown");
      dog.classList.add("carrying");
      play("squeak");
      await run(spot, start, 4600);
      dog.classList.remove("carrying");
    },

    async sleep({ rest, run }, start, end) {
      const spot = between(0.04, 0.4);
      await run(start, spot);
      await rest("sit", 1800);
      for (let breath = 0; breath < 4; breath++) {
        play("snore");
        await rest("sleep", 2400);
      }
      await rest("sit", 1200);
      await run(spot, either(start, end));
    },

    async zoomies({ run }, start, end) {
      for (const [from, to] of [[start, end], [end, start], [start, end]]) {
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
    }
  };

  async function live(thisVisit) {
    // He always says hello first, and the ball always comes out next.
    const plans = ["hello", "ball"];
    let last = "";
    await wait(3000);
    while (visit === thisVisit) {
      last = plans.shift() ?? either("ball", Object.keys(antics).filter(name => name !== last)[Math.floor(Math.random() * 4)]);
      place(last === "zoomies" ? "floor" : last === "ball" ? either("posters", "floor") : "posters");
      const [start, end] = either([-0.15, 1.05], [1.05, -0.15]);
      await antics[last](outing(thisVisit), start, end);
      await wait(between(3000, 7000));
    }
  }

  return {
    arrive() {
      if (isHere) {
        return;
      }
      isHere = true;
      visit++;
      dog.dataset.doing = "";
      dog.classList.remove("carrying", "barking");
      ball.classList.remove("thrown");
      root.append(ball, dog);
      if (matchMedia("(prefers-reduced-motion: reduce)").matches) {
        place("posters");
        dog.dataset.doing = "sit";
        dog.style.transform = at(0.08);
        return;
      }
      dog.getAnimations().forEach(a => a.cancel());
      live(visit).catch(() => {});
    },
    leave() {
      isHere = false;
      visit++;
    }
  };
}
