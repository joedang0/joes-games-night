/** Builds an element. Text is always added as text, so names can't inject markup. */
export function h(tag, attributes = {}, ...children) {
  const element = document.createElement(tag);
  for (const [name, value] of Object.entries(attributes ?? {})) {
    if (value === null || value === undefined || value === false) {
      continue;
    }
    if (name.startsWith("on")) {
      element.addEventListener(name.slice(2), value);
    } else if (name === "class") {
      element.className = value;
    } else if (value === true) {
      element.setAttribute(name, "");
    } else {
      element.setAttribute(name, value);
    }
  }
  element.append(...children.flat(Infinity).filter(c => c !== null && c !== undefined && c !== false));
  return element;
}

export const capital = text => text[0].toUpperCase() + text.slice(1);

export const byId = (view, id) => view.players.find(p => p.id === id);

/** Keeps a connection alive for ever, saying hello again each time it comes back. */
export function connect({ hello, handlers, onStatus }) {
  const hub = new signalR.HubConnectionBuilder()
    .withUrl("/game")
    .withAutomaticReconnect({ nextRetryDelayInMilliseconds: () => 1500 })
    .build();
  hub.serverTimeoutInMilliseconds = 20000;
  hub.keepAliveIntervalInMilliseconds = 7000;
  for (const [name, handler] of Object.entries(handlers)) {
    hub.on(name, handler);
  }
  const arrive = async () => {
    onStatus?.(true);
    await hello(hub);
  };
  const start = async () => {
    if (hub.state !== "Disconnected") {
      return;
    }
    try {
      await hub.start();
      await arrive();
    } catch {
      onStatus?.(false);
      setTimeout(start, 1500);
    }
  };
  hub.onreconnecting(() => onStatus?.(false));
  hub.onreconnected(arrive);
  hub.onclose(() => { onStatus?.(false); start(); });
  start();
  return hub;
}

/** Counts down between server updates. */
export function createTimer(onTick) {
  let endsAt = null;
  let frozen = null;
  setInterval(() => onTick(read(), frozen !== null), 250);
  function read() {
    return frozen ?? (endsAt === null ? null : Math.max(0, (endsAt - performance.now()) / 1000));
  }
  return timer => {
    frozen = timer?.paused ? timer.seconds : null;
    endsAt = timer && !timer.paused ? performance.now() + timer.seconds * 1000 : null;
    onTick(read(), frozen !== null);
  };
}

export function clock(seconds) {
  const whole = Math.ceil(seconds);
  return `${Math.floor(whole / 60)}:${String(whole % 60).padStart(2, "0")}`;
}

export function illustration(player) {
  let hash = 0;
  for (const letter of player.id) {
    hash = (hash * 31 + letter.charCodeAt(0)) >>> 0;
  }
  const backdrop = ["#c4562a", "#2f7f79", "#b98a1f", "#94362d", "#4c6b3c"][hash % 5];
  const skin = ["#f0cfa8", "#d9a577", "#a9744c", "#74492f"][(hash >>> 3) % 4];
  const hair = ["#2b1a12", "#5b3218", "#c98b3b", "#8d8d86"][(hash >>> 6) % 4];
  const style = [
    `<path d="M29 50q-4-32 21-32t21 32q-4-16-12-19-14 5-24 1-5 6-6 18z"/>`,
    `<path d="M26 66q-6-50 24-50t24 50q-7-2-7-24-9-10-17-10t-17 10q0 22-7 24z"/>`,
    `<circle cx="50" cy="28" r="20"/><circle cx="33" cy="37" r="11"/><circle cx="67" cy="37" r="11"/>`
  ][(hash >>> 9) % 3];
  const holder = document.createElement("div");
  holder.innerHTML = `<svg viewBox="0 0 100 100" aria-hidden="true">
    <rect width="100" height="100" fill="${backdrop}"/><g fill="${hair}">${style}</g>
    <path d="M12 100q4-28 38-28t38 28z" fill="#f7e8c9"/><path d="M40 72l10 14 10-14z" fill="${skin}"/>
    <path d="M42 62h16v14l-8 6-8-6z" fill="${skin}"/><ellipse cx="50" cy="50" rx="17" ry="20" fill="${skin}"/>
    <circle cx="43" cy="49" r="2.2" fill="#1b1612"/><circle cx="57" cy="49" r="2.2" fill="#1b1612"/>
    <path d="M43 60q7 ${hash % 2 ? 5 : -3} 14 0" stroke="#1b1612" stroke-width="1.8" fill="none"/>
  </svg>`;
  return holder.firstElementChild;
}

const FATES = { Murdered: "Murdered", Banished: "Banished", Left: "Left the game" };

export function card(player, { extra = null, classes = "", asLiving = false } = {}) {
  const dead = !player.alive && !asLiving;
  const isLong = player.fullName.split(" ").some(word => word.length > 9);
  return h("div", { class: `card ${isLong ? "long-name" : ""} ${dead ? `dead ${player.fate?.toLowerCase() ?? ""}` : ""} ${player.revealedMurderer ? "murderer" : ""} ${classes}`, "data-id": player.id },
    h("div", { class: "frame" }, player.photo ? h("img", { src: player.photo, alt: "" }) : illustration(player)),
    player.badge && h("div", { class: "badge" }, player.badge),
    h("div", { class: "name" }, player.fullName),
    dead && h("div", { class: "fate" }, player.revealedRole ? `${FATES[player.fate]}: ${player.revealedRole}` : FATES[player.fate]),
    extra);
}

/** A heading whose letters can each move by themselves, but which is still read out as words. */
export const title = text => h("h1", { class: "title", "aria-label": text }, [...text].map((letter, n) => h("span", { style: `--n: ${n}`, "aria-hidden": "true" }, letter)));

const SVG = "http://www.w3.org/2000/svg";

export function drawing(strokes) {
  const svg = document.createElementNS(SVG, "svg");
  svg.setAttribute("viewBox", "0 0 1000 1000");
  svg.setAttribute("class", "drawing");
  for (const [n, stroke] of (strokes ?? []).entries()) {
    const line = document.createElementNS(SVG, "polyline");
    line.setAttribute("points", stroke.join(" "));
    line.setAttribute("pathLength", "1");
    line.style.setProperty("--stroke", n);
    line.setAttribute("fill", "none");
    line.setAttribute("stroke", "#1d2b2c");
    line.setAttribute("stroke-width", "18");
    line.setAttribute("stroke-linecap", "round");
    line.setAttribute("stroke-linejoin", "round");
    svg.append(line);
  }
  return svg;
}
