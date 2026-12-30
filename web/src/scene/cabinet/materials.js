// Glass, clay, paper and metal for things that are looked at from close by.
import * as THREE from 'three';

const standard = (color, roughness, metalness = 0, more = {}) =>
  new THREE.MeshPhysicalMaterial({ color, roughness, metalness, ...more });

export const gold = () => standard('#e2a93b', 0.22, 1);
export const steel = (color = '#b9bcc0') => standard(color, 0.38, 0.9);
export const wood = (color = '#7a4a2a') =>
  standard(color, 0.62, 0, { clearcoat: 0.25, clearcoatRoughness: 0.5 });
export const clay = (color) => standard(color, 0.42, 0, { clearcoat: 0.6, clearcoatRoughness: 0.35 });
export const lacquer = (color) => standard(color, 0.35, 0.1, { clearcoat: 0.8, clearcoatRoughness: 0.2 });
export const stone = (color) => standard(color, 0.85);
export const cloth = (color) => standard(color, 0.95, 0, { side: THREE.DoubleSide });
export const crystal = (color) =>
  standard(color, 0.06, 0, {
    flatShading: true,
    clearcoat: 1,
    ior: 2.1,
    emissive: color,
    emissiveIntensity: 0.22,
  });
export const glass = () =>
  standard('#ffffff', 0.04, 0, { transparent: true, opacity: 0.22, clearcoat: 1, depthWrite: false });
/** Wine sits behind dark glass. Everything else shows its own colour. */
export const liquid = (color) =>
  standard(color, 0.12, 0, { clearcoat: 1, emissive: color, emissiveIntensity: 0.18 });

const PAPER = 512; // pixels

/** Breaks a name into lines that fit. */
function linesOf(context, text, width) {
  const lines = [''];
  for (const word of text.split(' ')) {
    const longer = `${lines.at(-1)} ${word}`.trim();
    if (context.measureText(longer).width <= width || !lines.at(-1)) lines[lines.length - 1] = longer;
    else lines.push(word);
  }
  return lines;
}

/** A printed label: what it is, and gilt around the edge when it is something special. */
export function label({ name, rarity, engraved }, shape = 1) {
  const canvas = document.createElement('canvas');
  canvas.width = PAPER;
  canvas.height = Math.round(PAPER / shape);
  const context = canvas.getContext('2d'),
    { width, height } = canvas,
    isDark = rarity === 3;
  context.fillStyle = isDark ? '#17130f' : '#efe4cb';
  context.fillRect(0, 0, width, height);
  context.strokeStyle = rarity > 1 ? '#b98a35' : '#8d6f4c';
  context.lineWidth = 8;
  context.strokeRect(18, 18, width - 36, height - 36);
  context.fillStyle = isDark ? '#e2bd6c' : '#2c1c12';
  context.textAlign = 'center';
  context.textBaseline = 'middle';
  let size = 78,
    lines;
  do {
    size -= 4;
    context.font = `600 ${size}px Georgia, serif`;
    lines = linesOf(context, name, width - 90);
  } while (size > 24 && lines.length * size * 1.15 > height - (engraved ? 130 : 80));
  const middle = height / 2 - (engraved ? 24 : 0);
  lines.forEach((line, i) => {
    context.fillText(line, width / 2, middle + (i - (lines.length - 1) / 2) * size * 1.15);
  });
  if (engraved) {
    context.fillStyle = '#b98a35';
    context.font = 'italic 600 34px Georgia, serif';
    context.fillText('존경을 담아, Shelter', width / 2, height - 54);
  }
  const map = new THREE.CanvasTexture(canvas);
  map.colorSpace = THREE.SRGBColorSpace;
  map.anisotropy = 8;
  return new THREE.MeshStandardMaterial({ map, roughness: 0.7, side: THREE.FrontSide });
}
