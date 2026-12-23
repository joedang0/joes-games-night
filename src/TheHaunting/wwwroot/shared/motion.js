const calm = matchMedia("(prefers-reduced-motion: reduce)");
const BOUNCE = "cubic-bezier(.2, 1.6, .4, 1)";

/** A quick jump, for anything that has just changed. */
export function pop(element, size = 1.18, duration = 320) {
  if (element && !calm.matches) {
    element.animate([{ scale: 1 }, { scale: size, offset: .35 }, { scale: 1 }], { duration, easing: "ease-out" });
  }
}

/** Lets a list change its order, then slides everything from where it was. Children need a data-key. */
export function glide(list, change) {
  const before = new Map([...list.children].map(child => [child.dataset.key, child.offsetTop]));
  change();
  if (calm.matches) {
    return;
  }
  for (const child of list.children) {
    const from = before.get(child.dataset.key);
    if (from === undefined) {
      child.animate([{ opacity: 0, transform: "translateX(2rem)" }, { opacity: 1, transform: "none" }], { duration: 350, easing: "ease-out" });
    } else if (from !== child.offsetTop) {
      const isRising = from > child.offsetTop;
      child.animate([{ transform: `translateY(${from - child.offsetTop}px) scale(${isRising ? 1.12 : .94})` }, { transform: "none" }], { duration: 420, easing: BOUNCE });
    }
  }
}

/** Rolls a number up from nothing. */
export function countUp(element, total, { delay = 0, duration = 900, write = n => n.toLocaleString("en-GB") } = {}) {
  if (calm.matches || !total) {
    element.textContent = write(total);
    return;
  }
  element.textContent = write(0);
  const began = performance.now() + delay;
  const step = now => {
    const along = Math.min(1, Math.max(0, (now - began) / duration));
    element.textContent = write(Math.round(total * (1 - (1 - along) ** 3)));
    if (along < 1 && (element.isConnected || now < began)) {
      requestAnimationFrame(step);
    }
  };
  requestAnimationFrame(step);
}

/** Moves what's on a layer to a copy behind it, which fades away while the new things arrive. */
export function fadeAway(layer) {
  if (calm.matches || !layer.childElementCount || !layer.isConnected) {
    return;
  }
  const old = document.createElement("div");
  old.className = `${layer.className} leaving`;
  old.append(...layer.childNodes);
  layer.before(old);
  old.animate([{ opacity: 1, transform: "none" }, { opacity: 0, transform: "translateX(-3rem)" }], { duration: 320, easing: "ease-in", fill: "forwards" }).finished.finally(() => old.remove());
}

const PAPER = ["#f3b83b", "#d63c2f", "#43b3a7", "#ef7b30", "#ffe9c4"];

/** Paper falling from the top of the screen. */
export function confetti(pieces = 46) {
  const layer = document.createElement("div");
  layer.className = "confetti";
  layer.setAttribute("aria-hidden", "true");
  for (let i = 0; i < pieces; i++) {
    const piece = document.createElement("i");
    piece.style.cssText = `left: ${(i * 61.8) % 100}%; background: ${PAPER[i % PAPER.length]}; --lean: ${(i * 37) % 24 - 12}vw; animation: confetti ${3.4 + (i * 7) % 5 * .5}s ${(i * 13) % 40 / 10}s linear 4 backwards;`;
    layer.append(piece);
  }
  return layer;
}
