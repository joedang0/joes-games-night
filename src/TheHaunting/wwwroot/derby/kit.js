import * as THREE from "three";

/** The same race always gets the same scenery, even if the TV is refreshed. */
export function seeded(text) {
  let hash = 2166136261;
  for (const letter of text) {
    hash = Math.imul(hash ^ letter.charCodeAt(0), 16777619);
  }
  return () => {
    hash = Math.imul(hash ^ (hash >>> 15), 2246822507) + 0x6d2b79f5 | 0;
    const mixed = Math.imul(hash ^ (hash >>> 13), 3266489909);
    return ((mixed ^ (mixed >>> 16)) >>> 0) / 4294967296;
  };
}

export function surface(draw, metres = 16) {
  const canvas = document.createElement("canvas");
  canvas.width = canvas.height = 512;
  draw(canvas.getContext("2d"));
  const map = new THREE.CanvasTexture(canvas);
  map.wrapS = map.wrapT = THREE.RepeatWrapping;
  map.colorSpace = THREE.SRGBColorSpace;
  map.anisotropy = 8;
  map.repeat.set(1 / metres, 1 / metres);
  return map;
}

export const fill = (pen, colour) => { pen.fillStyle = colour; pen.fillRect(0, 0, 512, 512); };

export function speckle(pen, random, colours, count, small, large, flat = 1) {
  for (let i = 0; i < count; i++) {
    pen.fillStyle = colours[Math.floor(random() * colours.length)];
    const [x, y, r] = [random() * 512, random() * 512, small + random() * (large - small)];
    // Drawn again on the far side, so the repeats don't show a seam.
    for (const dx of [-512, 0, 512]) {
      for (const dy of [-512, 0, 512]) {
        pen.beginPath();
        pen.ellipse(x + dx, y + dy, r, r * flat, 0, 0, 7);
        pen.fill();
      }
    }
  }
}

export function sign(text, { colour = "#ffffff", ink = "#1f2a1c", wide = 1024 } = {}) {
  const canvas = document.createElement("canvas");
  canvas.width = wide;
  canvas.height = 128;
  const pen = canvas.getContext("2d");
  pen.fillStyle = colour;
  pen.fillRect(0, 0, wide, 128);
  pen.fillStyle = ink;
  pen.font = "88px Righteous, sans-serif";
  pen.textAlign = "center";
  pen.textBaseline = "middle";
  pen.fillText(text, wide / 2, 68, wide - 40);
  const map = new THREE.CanvasTexture(canvas);
  map.colorSpace = THREE.SRGBColorSpace;
  map.anisotropy = 8;
  return new THREE.MeshBasicMaterial({ map });
}

export function chequers() {
  const canvas = document.createElement("canvas");
  canvas.width = canvas.height = 64;
  const pen = canvas.getContext("2d");
  pen.fillStyle = "#ffffff";
  pen.fillRect(0, 0, 64, 64);
  pen.fillStyle = "#111111";
  pen.fillRect(0, 0, 32, 32);
  pen.fillRect(32, 32, 32, 32);
  const map = new THREE.CanvasTexture(canvas);
  map.wrapS = map.wrapT = THREE.RepeatWrapping;
  map.magFilter = THREE.NearestFilter;
  map.colorSpace = THREE.SRGBColorSpace;
  return map;
}
