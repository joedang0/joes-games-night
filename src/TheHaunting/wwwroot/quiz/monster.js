import { h, illustration } from "/shared/common.js";

const COLOURS = ["#86dc4f", "#b98bff", "#ff9f45", "#ff7fb4", "#57d4ea"];

export const colourOf = team => COLOURS[team.colour % COLOURS.length];

const BODY = `<svg viewBox="0 0 260 150" aria-hidden="true">
  <g class="arm left"><path d="M52 66Q12 70 14 118" fill="none" stroke="#17101f" stroke-width="34" stroke-linecap="round"/><path d="M52 66Q12 70 14 118" fill="none" stroke="var(--skin)" stroke-width="25" stroke-linecap="round"/><path d="M6 96l18 5M8 86l18 3" stroke="#17101f" stroke-width="3"/></g>
  <g class="arm right"><path d="M208 66Q248 70 246 118" fill="none" stroke="#17101f" stroke-width="34" stroke-linecap="round"/><path d="M208 66Q248 70 246 118" fill="none" stroke="var(--skin)" stroke-width="25" stroke-linecap="round"/><path d="M236 96l18 5M234 86l18 3" stroke="#17101f" stroke-width="3"/></g>
  <path d="M40 156Q30 44 78 34L182 34Q230 44 220 156z" fill="#4c4468" stroke="#17101f" stroke-width="5"/>
  <path d="M130 34L220 156H130z" fill="#6a5d8c"/><path d="M130 34L182 34Q230 44 220 156H130z" fill="#6a5d8c" stroke="#17101f" stroke-width="5"/>
  <path d="M78 34Q100 62 130 34M130 34Q160 62 182 34" fill="var(--skin)" stroke="#17101f" stroke-width="5"/>
  <path d="M130 40V156" stroke="#f4ecd8" stroke-width="4" stroke-dasharray="1 13" stroke-linecap="round"/><path d="M121 56l18 6M121 74l18-5M121 92l18 6M121 110l18-5M121 128l18 6" stroke="#f4ecd8" stroke-width="3.5" stroke-linecap="round"/>
  <path d="M58 92l34-7 6 32-34 7z" fill="var(--skin)" stroke="#17101f" stroke-width="3" stroke-dasharray="7 5"/>
</svg>`;

const SLIME = `<svg viewBox="0 0 260 130" preserveAspectRatio="none" aria-hidden="true"><path d="M8 26Q10 4 60 6T140 4T220 6Q252 6 252 30V74Q250 92 238 90T226 70V56Q216 44 208 58V104Q204 126 192 122T182 98V64Q172 50 162 62V80Q158 94 148 90T138 74V58Q128 48 120 60V112Q114 130 102 124T92 100V60Q84 50 74 60V88Q68 102 58 96T50 78V56Q40 46 34 58V74Q26 88 14 80T8 56z" fill="#a4f02b" stroke="#3d6b00" stroke-width="4"/><path d="M34 20q50-10 90 0M190 18q24-4 40 6" stroke="#e8ffb0" stroke-width="6" stroke-linecap="round" fill="none"/></svg>`;

const svg = (name, markup) => {
  const holder = h("div", { class: name });
  holder.innerHTML = markup;
  return holder;
};

export const face = player => player?.photo ? h("img", { src: player.photo, alt: "" }) : illustration(player ?? { id: "nobody" });

/** A whole team as one stitched-together body with everybody's face on it. */
export function monster(team, players) {
  const members = team.memberIds.map(id => players.find(p => p.id === id)).filter(Boolean);
  return h("div", { class: `monster heads-${members.length}`, "data-key": team.id, style: `--skin: ${colourOf(team)}` },
    h("div", { class: "creature" },
      svg("body", BODY),
      h("div", { class: "heads" }, members.map((player, n) => h("div", { class: "head", "data-player": player.id, style: `--n: ${n}` },
        h("i", { class: "neck" }), h("i", { class: "peg one" }), h("i", { class: "peg two" }), h("div", { class: "face" }, face(player)), h("i", { class: "stitches" }), h("b", { class: player.name.length > 8 && "long" }, player.name)))),
      svg("slime", SLIME),
      h("div", { class: "sparks" }, h("i", {}), h("i", {}), h("i", {})),
      h("div", { class: "sign" })),
    h("div", { class: "plate" }, h("span", { class: "who" }, team.name), h("span", { class: "volts" }, String(team.score))),
    h("div", { class: "gain" }));
}
