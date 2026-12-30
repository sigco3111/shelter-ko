// The models baked by art/blender/export_web.py and the materials that draw them.
import * as THREE from 'three';
import { addBuildings } from './models/buildings.js';
import { addPebble } from './models/derived.js';
import { createMaterials } from './models/materials.js';
import { MODEL_NAMES } from './models/names.js';
import { parseModel } from './models/parse.js';
import { models } from './models/registry.js';
import { addRamparts } from './models/ramparts.js';
import { addRobotStations } from './models/robotStations.js';
import { shared } from './shared.js';

export { mats, solidMaterial } from './models/materials.js';
export { models } from './models/registry.js';
export { instanced, spawn } from './models/spawn.js';
export { PAINT, shared } from './shared.js';

const TEXTURES = { uGravel: 'gravel', uGravelC: 'gravel_c', uSand: 'sand', uRock: 'rock', uHull: 'hull' };

/** How many files `loadModels` fetches, for the loading bar. */
export const MODEL_COUNT = MODEL_NAMES.length + Object.keys(TEXTURES).length;

async function loadTexture(loader, uniform, file) {
  const texture = await loader.loadAsync(new URL(`tex/${file}.jpg`, document.baseURI).href);
  texture.wrapS = texture.wrapT = THREE.RepeatWrapping;
  texture.anisotropy = 8;
  if (file === 'gravel_c') texture.colorSpace = THREE.SRGBColorSpace;
  shared[uniform].value = texture;
}

async function loadModel(name) {
  const response = await fetch(new URL(`models/${name}.bin`, document.baseURI));
  if (!response.ok) throw new Error(`${name}을(를) 불러오지 못했습니다`);
  models[name] = parseModel(await response.arrayBuffer());
}

export async function loadModels(onStep) {
  const loader = new THREE.TextureLoader();
  await Promise.all([
    ...Object.entries(TEXTURES).map(([uniform, file]) => loadTexture(loader, uniform, file).then(onStep)),
    ...MODEL_NAMES.map((name) => loadModel(name).then(onStep)),
  ]);
  addBuildings();
  addRamparts();
  addRobotStations();
}

export function initMaterials(detail) {
  addPebble();
  shared.uDetail.value = detail;
  createMaterials();
}
