import { h, byId, card } from "/shared/common.js";
import { play, setDrone } from "./sound.js";

const STOPPED = Symbol("stopped");

/** Stages the vote in beats. A vote only reaches the tally once its name has been revealed. */
export function createVoteShow({ stage, onProgress }) {
  let run = 0;
  let playing = false;
  let view = null;
  let shown = 0;
  let heldAt = null;
  let tally = new Map();
  let voter, link, target, headline, candidates;

  function update(newView, newPhase) {
    view = newView;
    const { votes, holding } = view.reveal;
    if (newPhase || votes.length < shown) {
      restart();
    }
    if (holding) {
      heldAt = votes.length;
    }
    if (!playing) {
      perform();
    }
  }

  function stop() {
    run++;
    playing = false;
    delete document.body.dataset.beat;
  }

  /** Votes already revealed when this page opens, or after stepping back, are simply put on the board. */
  function restart() {
    stop();
    shown = 0;
    heldAt = null;
    tally = new Map();
    voter = h("div", { class: "slot" });
    link = h("p", {});
    target = h("div", { class: "slot" });
    headline = h("div", { class: "headline" });
    candidates = h("div", { class: "candidates" });
    stage.replaceChildren(h("div", { class: "vote-show" }, h("div", { class: "booth" }, voter, link, target), headline, candidates));
    view.reveal.votes.forEach(land);
    say(...(view.reveal.total ? ["Lights down", "The votes are in"] : ["", "Nobody voted"]));
    setBeat("calm");
  }

  async function perform() {
    const thisRun = run;
    const wait = milliseconds => new Promise((resolve, reject) =>
      setTimeout(() => thisRun === run ? resolve() : reject(STOPPED), milliseconds));
    playing = true;
    try {
      while (shown < view.reveal.votes.length) {
        const { votes, finished } = view.reveal;
        const vote = votes[shown];
        if (finished && shown === heldAt) {
          await decidingVote(vote, wait);
        } else if ((finished ? heldAt : votes.length) - shown === 1) {
          await ordinaryVote(vote, wait);
        } else {
          land(vote);
          play("knock");
          await wait(380);
        }
      }
      playing = false;
      if (view.reveal.finished) {
        if (view.reveal.total) {
          await wait(600);
          settle();
        }
      } else if (view.reveal.holding) {
        await hold(wait);
      }
    } catch (error) {
      if (error !== STOPPED) {
        throw error;
      }
    }
  }

  async function ordinaryVote(vote, wait) {
    showVoter(vote, votedBefore(vote) ? "votes again, for" : "voted for");
    play("drumroll");
    await wait(view.reveal.holding ? 2200 : 1500);
    unmask(vote);
    await wait(650);
    land(vote);
    play("knock");
    await wait(1500);
  }

  async function hold(wait) {
    say("Everything rests on", "the next vote");
    markFront();
    setBeat("hold");
    for (let pause = 1200; document.body.dataset.beat === "hold"; pause = Math.max(620, pause - 40)) {
      play("heartbeat");
      await wait(pause);
    }
  }

  async function decidingVote(vote, wait) {
    showVoter(vote, "has the deciding vote");
    play("longroll");
    await wait(2000);
    setBeat("swing");
    const contenders = [...tally.values()];
    for (let step = 0; step < 11; step++) {
      contenders.forEach((c, i) => c.element.classList.toggle("lit", i === step % contenders.length));
      play("tick");
      await wait(200 + step * 32);
    }
    contenders.forEach(c => c.element.classList.remove("lit"));
    setBeat("black");
    setDrone(false);
    await wait(1300);
    link.textContent = "voted for";
    unmask(vote);
    play("sting");
    setDrone(true);
    await wait(1300);
    land(vote);
    play("knock");
    await wait(1100);
  }

  function settle() {
    const front = markFront();
    const votes = front[0].count;
    if (front.length > 1) {
      say("After all that", "It's a tie");
      play("bell");
    } else {
      say(`With ${votes} vote${votes === 1 ? "" : "s"}`, byId(view, front[0].id).name);
      play("slam");
    }
    setBeat("settled");
  }

  function showVoter(vote, text) {
    const player = vote.voterId && byId(view, vote.voterId);
    voter.replaceChildren(player ? card(player) : mystery("Somebody"));
    link.textContent = text;
    target.replaceChildren(mystery(""));
    setBeat("voter");
  }

  function unmask(vote) {
    target.replaceChildren(card(byId(view, vote.targetId), { classes: "slam" }));
    setBeat("name");
    play("slam");
  }

  function land(vote) {
    let pile = tally.get(vote.targetId);
    if (!pile) {
      const bulbs = h("div", { class: "bulbs" });
      const voters = h("div", { class: "voters" });
      pile = { id: vote.targetId, count: 0, bulbs, voters, element: card(byId(view, vote.targetId), { extra: [bulbs, voters] }) };
      tally.set(vote.targetId, pile);
      candidates.append(pile.element);
      candidates.classList.toggle("crowded", tally.size > 5);
    }
    const name = vote.voterId ? byId(view, vote.voterId).name + (votedBefore(vote) ? " again" : "") : "Somebody";
    pile.voters.append((pile.count ? ", " : "") + name);
    pile.bulbs.append(h("span", { class: "bulb" }));
    pile.count++;
    shown++;
    onProgress();
  }

  /** Whoever wears the Harvest Crown votes twice. */
  function votedBefore(vote) {
    return Boolean(vote.voterId) && view.reveal.votes.slice(0, shown).some(v => v.voterId === vote.voterId);
  }

  function markFront() {
    const piles = [...tally.values()];
    const front = piles.filter(p => p.count === Math.max(...piles.map(other => other.count)));
    tally.forEach(p => p.element.classList.toggle("front", front.includes(p)));
    return front;
  }

  function say(small, large) {
    headline.replaceChildren(small, h("strong", {}, large));
  }

  function setBeat(beat) {
    document.body.dataset.beat = beat;
  }

  return { update, stop, progress: () => `Vote ${shown} of ${view.reveal.total}` };
}

function mystery(name) {
  return h("div", { class: "card mystery" }, h("div", { class: "frame" }, "?"), h("div", { class: "name" }, name));
}
