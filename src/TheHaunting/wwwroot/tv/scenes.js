/** The backdrop for each story. Every scene has ten lights, and each living player keeps one of them lit. */
export function drawScene(story) {
  return `<svg viewBox="0 0 1920 1080" preserveAspectRatio="xMidYMid slice">${(SCENES[story] ?? SCENES.broadcast)()}
    <rect class="shade" width="1920" height="1080"/></svg>`;
}

const TEN = Array.from({ length: 10 }, (_, i) => i);

const SCENES = {
  broadcast: () => {
    const bands = ["#d63c2f", "#ef7b30", "#f3b83b", "#43b3a7"];
    return `<g class="stripes" fill="none" stroke-width="46">
        ${bands.map((colour, i) => `<path stroke="${colour}" d="M-60 ${610 + i * 46}H900q${190 - i * 46} 0 ${190 - i * 46} ${-190 + i * 46}V-60"/>`).join("")}
        ${bands.map((colour, i) => `<path stroke="${colour}" d="M1980 ${900 - i * 46}H1560q${-220 + i * 46} 0 ${-220 + i * 46} ${-220 + i * 46}V-60" opacity=".5"/>`).join("")}
      </g>
      <path d="M0 930h1920v150H0z" fill="#0e2324"/><path d="M0 930h1920v8H0z" fill="#b98f55"/>
      ${TEN.map(i => {
        const x = 150 + i * 180;
        return `<g class="lamp"><path class="beam" d="M${x - 30} 70L${x - 190} 1080h380L${x + 30} 70z" fill="#ffe2a0"/>
          <path d="M${x - 5} 0h10v26h-10z" fill="#0b1617"/><path d="M${x - 24} 24h48l14 44h-76z" fill="#0b1617"/><ellipse class="glass" cx="${x}" cy="69" rx="36" ry="10"/></g>`;
      }).join("")}`;
  },

  harvest: () => `${sky("#2b1420", "#8c3a1c", "#d98a34")}
    <circle cx="1440" cy="470" r="210" fill="#f6c566"/>
    <path d="M0 720q300-150 640-60t620-30 660 40v410H0z" fill="#3a1d12"/>
    <path d="M1180 640v-90h-14l44-54 44 54h-14v90zM1200 510v-60h20v60z" fill="#1c0d08"/>
    ${scarecrow(420, 640, 1)}${scarecrow(700, 690, .7)}${scarecrow(1650, 660, .85)}
    <path d="M0 850q480-60 960 0t960-10v240H0z" fill="#1c0d08"/>
    <g stroke="#4a2814" stroke-width="7" stroke-linecap="round">${Array.from({ length: 64 }, (_, i) => `<path d="M${i * 31} 1080q${i % 3 * 6 - 6}-90 ${i % 5 * 7 - 14} ${-150 - i % 4 * 18}"/>`).join("")}</g>
    ${strungLights(({ x, y }) => `<path d="M${x} ${y}v18" stroke="#1c0d08" stroke-width="4"/><circle class="beam" cx="${x}" cy="${y + 44}" r="95" fill="#ffbf5e"/>
      <path class="glass" d="M${x - 20} ${y + 18}h40l8 50h-56z"/><path d="M${x - 24} ${y + 12}h48v8h-48zM${x - 30} ${y + 66}h60v8h-60z" fill="#1c0d08"/>`, "#1c0d08")}`,

  voyage: () => `${sky("#050c1a", "#0e2a50", "#2a5a86")}
    ${Array.from({ length: 70 }, (_, i) => `<circle cx="${i * 379 % 1920}" cy="${i * 173 % 560}" r="${1 + i % 3}" fill="#dfeaf5" opacity=".7"/>`).join("")}
    <circle cx="420" cy="330" r="86" fill="#eef1e4"/>
    <path d="M1240 700l70-190 60 60 70-150 120 160 50-30 90 150z" fill="#a9cfe0"/><path d="M1440 420l120 160 50-30 90 150h-330z" fill="#7fabc4"/>
    <path d="M0 690h1920v390H0z" fill="#0b2340"/>
    <g stroke="#eef1e4" stroke-width="6" opacity=".35" stroke-linecap="round">${[0, 1, 2, 3, 4, 5].map(i => `<path d="M${380 - i * 14} ${720 + i * 32}h${80 + i * 28}"/>`).join("")}</g>
    ${[0, 1, 2].map(row => `<path class="wave" fill="${["#0f2e52", "#0b2340", "#071830"][row]}" d="M-240 ${800 + row * 75}${"q60-34 120 0t120 0".repeat(10)}V1080H-240z"/>`).join("")}
    <g fill="none" stroke="#c3cbd4" stroke-width="12"><path d="M0 985h1920"/><path d="M0 1050h1920" stroke-width="7"/>${Array.from({ length: 13 }, (_, i) => `<path d="M${i * 160} 985v95"/>`).join("")}</g>
    ${strungLights(({ x, y }) => `<circle class="beam" cx="${x}" cy="${y + 22}" r="85" fill="#ffe7a6"/><path d="M${x - 9} ${y - 2}h18v14h-18z" fill="#050d18"/><circle class="glass" cx="${x}" cy="${y + 27}" r="19"/>`, "#050d18")}`,

  retreat: () => `${sky("#2a1f4a", "#7c4f86", "#e39a86")}
    <circle cx="960" cy="560" r="230" fill="#ffd0a6"/><g fill="none" stroke="#ffd0a6" stroke-width="4" opacity=".4">${[290, 350, 410].map(r => `<circle cx="960" cy="560" r="${r}"/>`).join("")}</g>
    <path d="M0 700l260-190 210 130 260-250 270 270 220-160 240 170 200-120 260 160v370H0z" fill="#4d3868"/>
    <path d="M0 800q480-70 960 0t960 0v280H0z" fill="#33254f"/><ellipse cx="960" cy="960" rx="760" ry="95" fill="#6f5a94"/>
    ${[[420, 940, 1], [1480, 950, 1.1], [760, 1000, .7], [1180, 995, .75]].map(([x, y, size]) => `<g transform="translate(${x} ${y}) scale(${size})"><path d="M0 0q-22-50 0-86 22 36 0 86zM0 0q-62-22-66-66 48 10 66 66zM0 0q62-22 66-66-48 10-66 66z" fill="#f7c3cf"/><ellipse cy="6" rx="84" ry="13" fill="#5d8f73"/></g>`).join("")}
    ${TEN.map(i => {
      const x = 130 + i * 184;
      const y = 60 + i * 37 % 60;
      return `<g class="lamp"><path d="M${x} 0v${y - 30}" stroke="#1b1526" stroke-width="4"/><circle class="beam" cx="${x}" cy="${y}" r="100" fill="#ffd7bf"/>
        <ellipse class="glass" cx="${x}" cy="${y}" rx="33" ry="29"/><path d="M${x - 29} ${y - 13}h58M${x - 33} ${y}h66M${x - 29} ${y + 13}h58" stroke="#1b152655" stroke-width="3"/></g>`;
    }).join("")}`
};

function sky(top, middle, horizon) {
  return `<defs><linearGradient id="sky" x2="0" y2="1"><stop stop-color="${top}"/><stop offset=".45" stop-color="${middle}"/><stop offset=".75" stop-color="${horizon}"/></linearGradient></defs>
    <rect width="1920" height="1080" fill="url(#sky)"/>`;
}

/** Hangs ten lights along a sagging wire. */
function strungLights(light, colour) {
  return `<path d="M0 20q960 130 1920 0" fill="none" stroke="${colour}" stroke-width="5"/>${TEN.map(i => {
    const x = 110 + i * 189;
    const t = x / 1920;
    return `<g class="lamp">${light({ x, y: Math.round(20 + 260 * t * (1 - t)) })}</g>`;
  }).join("")}`;
}

function scarecrow(x, y, size) {
  return `<g transform="translate(${x} ${y}) scale(${size})" fill="#1c0d08"><path d="M-6-120h12v330H-6zM-100-78h200v14h-200z"/><circle cy="-128" r="28"/>
    <path d="M-52-146h104v9H-52zM-26-190h52v46h-52zM-46-84h92l16 130h-124zM-104-88l24 54 14-44zM104-88l-24 54-14-44z"/></g>`;
}
