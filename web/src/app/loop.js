// What happens every frame: time passes, the sky turns, and labels stay over what they describe.
import { RING } from '../scene/defence.js';
import { isOverlayOpen } from '../view/overlays.js';
import { drawBadges } from '../view/hud.js';
import { percent } from '../viewmodel/format.js';

const SOL_SECONDS = 26;
const LONGEST_STEP = 0.1;
const TITLE_TIME = 0.69;
const FAST_TIME = 0.5;
const MORNING = 0.12;
const FASTEST_IN_BATTLE = 2;

function stepRaid(game, commands, dt) {
  const { raid, ui } = game;
  const isWatched = game.speed && !ui.sheet && !isOverlayOpen();
  if (isWatched) raid.step(Math.min(LONGEST_STEP, dt) * Math.min(game.speed, FASTEST_IN_BATTLE));
  if (raid.done) {
    commands.endRaid();
    return;
  }
  if (raid.here && !raid.told) {
    raid.told = true;
    game.showBar();
  }
  ui.setBattle(raid.counts(), game.raiderName);
}

function stepColony(game, commands, dt) {
  if (!game.state || game.isPaused || !game.speed || game.state.raid) return;
  game.clock += (dt * game.speed) / SOL_SECONDS;
  while (game.clock >= 1 && !game.isPaused) {
    game.clock -= 1;
    commands.passSol();
  }
}

/** At normal speed the sky follows the sol. Fast-forward would strobe, so it settles into afternoon. */
function turnSky({ world, state, speed, clock, flight }, dt) {
  if (flight?.hour) return; // a shootout is always at sundown
  if (!state || speed > 1) {
    const goal = state ? FAST_TIME : TITLE_TIME;
    world.time += (goal - world.time) * Math.min(1, dt * 1.2);
    return;
  }
  const goal = (clock + MORNING) % 1;
  // the short way round midnight
  const difference = ((goal - world.time + 1.5) % 1) - 0.5;
  world.time = (world.time + difference * Math.min(1, dt * 2.5) + 1) % 1;
}

function buildingBadge(world, item) {
  const progress = item.progress ?? item.working;
  if (progress == null && item.ok) return null;
  const point = world.screen(item);
  if (!point.on) return null;
  return progress != null
    ? { ...point, kind: 'work', text: percent(progress) }
    : { ...point, kind: 'down', text: '고장' };
}

function wallBadge({ world, raid }) {
  const { wall } = world.rampart;
  if (!wall) return null;
  const isBroken = !wall.ok && !raid;
  if (wall.progress == null && !isBroken) return null;
  const point = world.screen(RING[0], 2.6);
  if (!point.on) return null;
  const text = wall.progress != null ? percent(wall.progress) : '고장';
  return { ...point, kind: wall.ok ? 'work' : 'down', text };
}

function drawLabels(game) {
  const { world, raid, flight, ui } = game;
  const isBaseHidden = world.map.on || flight || world.visit;
  const buildings = () => [...world.items.values()].map((item) => buildingBadge(world, item));
  const badges = isBaseHidden ? [] : [...buildings(), ...(raid?.bars() || []), wallBadge(game)];
  drawBadges(badges.filter(Boolean));
  world.map.isCovered = Boolean(ui.arg || ui.mapList);
  ui.drawPins(world.map.on ? world.map.screen() : null);
}

export function advance(game, commands, dt) {
  if (game.flight) game.flight.step(Math.min(LONGEST_STEP, dt));
  else if (game.raid) stepRaid(game, commands, dt);
  else stepColony(game, commands, dt);
  turnSky(game, dt);
  game.selection.followLookedUp(game.world);
  game.world.frame(dt);
  if (!game.state) return;
  game.world.crew.marks(game.selection.marked);
  drawLabels(game);
}
