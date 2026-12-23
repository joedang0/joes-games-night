/** Simple shapes for the Blackout challenge, each drawn on a 100 by 100 grid. */
const SHAPES = {
  moon: `<path d="M66 12a40 40 0 1 0 18 58A34 34 0 0 1 66 12z" fill="#f3b83b"/>`,
  star: `<path d="M50 8l12 29 31 2-24 20 8 31-27-17-27 17 8-31L7 39l31-2z" fill="#f3b83b"/>`,
  key: `<circle cx="30" cy="50" r="17" fill="none" stroke="#ef7b30" stroke-width="10"/><path d="M47 45h44v24H79V56H69v10H58V56H47z" fill="#ef7b30"/>`,
  candle: `<path d="M38 42h24v48H38z" fill="#f7e8c9"/><path d="M50 8q15 18 0 28-15-10 0-28z" fill="#ef7b30"/>`,
  ghost: `<path d="M20 90V46a30 30 0 0 1 60 0v44l-10-9-10 9-10-9-10 9-10-9z" fill="#f7e8c9"/><circle cx="40" cy="45" r="5" fill="#0d1a1b"/><circle cx="60" cy="45" r="5" fill="#0d1a1b"/>`,
  skull: `<path d="M50 10a36 36 0 0 0-22 64v14h44V74A36 36 0 0 0 50 10z" fill="#f7e8c9"/><circle cx="37" cy="47" r="9" fill="#0d1a1b"/><circle cx="63" cy="47" r="9" fill="#0d1a1b"/><path d="M50 56l6 11H44z" fill="#0d1a1b"/>`,
  clock: `<circle cx="50" cy="50" r="38" fill="#f7e8c9"/><path d="M50 24v27l18 12" fill="none" stroke="#d63c2f" stroke-width="8" stroke-linecap="round"/>`,
  eye: `<path d="M6 50q44-54 88 0-44 54-88 0z" fill="#f7e8c9"/><circle cx="50" cy="50" r="18" fill="#43b3a7"/><circle cx="50" cy="50" r="8" fill="#0d1a1b"/>`,
  heart: `<path d="M50 88C-8 48 20 2 50 32 80 2 108 48 50 88z" fill="#d63c2f"/>`,
  bolt: `<path d="M58 6L20 56h24l-8 38 42-54H52z" fill="#f3b83b"/>`,
  umbrella: `<path d="M8 52a42 42 0 0 1 84 0z" fill="#d63c2f"/><path d="M50 50v32a9 9 0 0 1-18 0" fill="none" stroke="#f7e8c9" stroke-width="7"/>`,
  fish: `<path d="M8 50q34-40 60 0l24-20v40L68 50q-26 40-60 0z" fill="#ef7b30"/><circle cx="28" cy="46" r="5" fill="#0d1a1b"/>`,
  cup: `<path d="M18 30h52v32a20 20 0 0 1-20 20H38a20 20 0 0 1-20-20z" fill="#43b3a7"/><path d="M70 38h8a10 10 0 0 1 0 22h-8" fill="none" stroke="#43b3a7" stroke-width="8"/>`,
  bell: `<path d="M50 10a26 26 0 0 0-26 26v26L14 76h72L76 62V36a26 26 0 0 0-26-26z" fill="#f3b83b"/><circle cx="50" cy="84" r="9" fill="#f3b83b"/>`,
  tree: `<path d="M50 6l30 38H66l22 30H12l22-30H20z" fill="#43b3a7"/><path d="M43 74h14v20H43z" fill="#b98f55"/>`,
  crown: `<path d="M10 82V28l22 22 18-34 18 34 22-22v54z" fill="#f3b83b"/><circle cx="50" cy="66" r="6" fill="#d63c2f"/>`
};

export function picture(name, number) {
  const holder = document.createElement("div");
  holder.className = "box";
  holder.innerHTML = `<svg viewBox="0 0 100 100" aria-label="${name}">${SHAPES[name]}</svg><b>${number}</b>`;
  return holder;
}
