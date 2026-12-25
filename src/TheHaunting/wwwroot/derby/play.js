import { h } from "/shared/common.js";
import { hatPicture, rider } from "./riders.js";

const PLACES = ["1st", "2nd", "3rd"];
const placeName = n => PLACES[n - 1] ?? `${n}th`;

/** What's been tapped but hasn't come back from the server yet, so quick taps don't undo each other. */
let tapped = { race: null, look: {} };
/** Everything the derby shows on a phone. The race itself is all on the TV. */
export function derbyScreen(view, send, redraw) {
  const lane = view.runners.findIndex(r => r.playerId === view.you.id);
  const mine = view.runners[lane];
  if (!mine) {
    return [h("h1", {}, view.track.name), h("p", {}, "This race was already lined up when you joined. You'll ride in the next one.")];
  }
  const ride = h("div", { class: "panel own" }, rider(mine, lane), h("div", {}, h("h2", {}, `You're on ${mine.mount}`), h("p", { class: "extra" }, `"${mine.form}"`)));
  if (view.phase === "Result") {
    const place = view.order.indexOf(mine.id) + 1;
    const award = view.awards.find(a => a.runnerId === mine.id);
    return [h("h1", {}, place === 1 ? "You won!" : place === view.order.length ? "You came last" : `You came ${placeName(place)}`), award && h("p", { class: "message" }, `Your award: ${award.title}`), ride, h("p", { class: "quiet" }, "You can change your ride before the next race.")];
  }
  return view.phase === "Race"
    ? [h("h1", {}, "You're racing!"), h("p", {}, "Watch the TV, and shout at it."), ride]
    : [h("h1", {}, view.track.name), ride, ...stable(view, mine, lane, send, redraw)];
}

function stable(view, mine, lane, send, redraw) {
  if (tapped.race !== view.raceNumber) {
    tapped = { race: view.raceNumber, look: {} };
  }
  const look = { mountId: mine.mountId, hat: mine.hat, dance: mine.dance, ...tapped.look };
  const option = (key, choice, picture) => h("button", { type: "button", class: "pick", "aria-pressed": String(look[key] === choice.id), onclick: async () => {
    tapped.look = { ...look, [key]: choice.id };
    redraw();
    if (!await send("ChooseLook", tapped.look)) {
      tapped.look = {};
      redraw();
    }
  } }, picture, h("span", {}, choice.name.replace(/^an? /, "").replace(/^./, letter => letter.toUpperCase())));
  return [
    h("h2", {}, "Your ride"), h("div", { class: "picker" }, view.choices.mounts.map(m => option("mountId", m, rider({ ...mine, hat: look.hat, mountId: m.id }, lane)))),
    h("h2", { class: "extra" }, "Your hat"), h("div", { class: "extra picker" }, view.choices.hats.map(c => option("hat", c, hatPicture(c.id, lane)))),
    h("h2", { class: "extra" }, "Your victory dance"), h("div", { class: "extra picker dances" }, view.choices.dances.map(d => option("dance", d)))
  ];
}
