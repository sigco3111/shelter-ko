// Loads everything, then runs the game.
import '@fontsource/saira-semi-condensed/latin-400.css';
import '@fontsource/saira-semi-condensed/latin-500.css';
import '@fontsource/saira-semi-condensed/latin-600.css';
import '@fontsource/saira-semi-condensed/latin-700.css';
import './styles/index.css';
import { createGame } from './app/create-game.js';
import { advance } from './app/loop.js';
import { loadSim, sim } from './data/sim.js';
import { loadModels, MODEL_COUNT } from './scene/models.js';

const byId = (id) => document.getElementById(id);

/** The rules are one big download, worth as much of the loading bar as this many models. */
const RULES_WEIGHT = 6;
const LONGEST_FRAME = 0.25;

async function loadEverything() {
  let loaded = 0;
  const addProgress = (weight) => {
    loaded += weight;
    byId('bootbar').style.width = `${(loaded / (MODEL_COUNT + RULES_WEIGHT)) * 100}%`;
  };
  await Promise.all([
    loadModels(() => addProgress(1)),
    loadSim().then(() => addProgress(RULES_WEIGHT)),
    document.fonts.ready,
  ]);
}

function runFrames(onFrame) {
  let previous = performance.now();
  const frame = (now) => {
    requestAnimationFrame(frame);
    const seconds = Math.min(LONGEST_FRAME, (now - previous) / 1000);
    previous = now;
    onFrame(Math.max(0, seconds));
  };
  requestAnimationFrame(frame);
}

async function boot() {
  try {
    await loadEverything();
    const { game, commands } = createGame(byId('view'), byId('ui'));
    const onFrame = (seconds) => advance(game, commands, seconds);
    runFrames(onFrame);
    // for trying things out from the browser console while developing
    if (import.meta.env.DEV) window.dev = { game, commands, sim, advance: onFrame };
  } catch (error) {
    console.error(error);
    byId('bootmsg').textContent = `게임을 시작하지 못했습니다: ${error.message}`;
  }
}

boot();
