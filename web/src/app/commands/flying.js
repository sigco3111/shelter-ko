// The player takes the stick of the drone. Time on the ground waits for them.
import { inText } from '../../viewmodel/outposts.js';
import { sim } from '../../data/sim.js';
import { Flight } from '../../scene/flight.js';
import { REACH } from '../../scene/map.js';
import * as flightHud from '../../view/flight-hud.js';
import { clearOverlay } from '../../view/overlays.js';
import { outpostAt, rivalById } from '../../viewmodel/colony.js';
import { placesOnMap } from '../../viewmodel/map-places.js';
import { attackOn } from '../../viewmodel/siege.js';
import { outpostAlert } from '../../viewmodel/news.js';

const SEEN_RADIUS = 27;
const SEEN_GRID = 14;
const TOO_CLOSE_TO_HOME = 48;
const ROUGH_GROUND = 0.5;

const toGrid = (value) => Math.round(value / SEEN_GRID) * SEEN_GRID;

/** Remembers the ground under the drone, so it stays on the map. */
function rememberGround(meta, { x, z }) {
  const flownOver = (meta.air ??= []);
  const patch = [toGrid(x), toGrid(z), SEEN_RADIUS];
  if (!flownOver.some(([px, pz]) => px === patch[0] && pz === patch[1])) flownOver.push(patch);
}

/** Back to the colony. Answers what the drone found. */
function endFlight(game) {
  const { found } = game.flight;
  sim.land();
  game.flight.end();
  game.flight = null;
  game.ui.root.classList.remove('flying');
  clearOverlay();
  game.isPaused = false;
  game.update();
  return found;
}

const flightEvents = (game, commands) => ({
  seen(place) {
    // said again after landing, where nobody is busy flying
    if (outpostAt(game.state, place.id)) game.answer = place;
    game.flight.found.push(place.id);
    const kind = /raider|soldiers/.test(place.text) ? 'raid' : 'drone';
    game.ui.say(kind, place.text, { go: `open|map|${place.id}` });
  },
  /** A shot hit something, or a missile landed. Answers whether the attackers gave up. */
  struck(colonyId, { attackers, defenders, building }, isMissile) {
    const { seen, ...state } = sim.strike(colonyId, attackers, defenders, building, isMissile);
    game.flight.state = { ...game.flight.state, ...state };
    for (const { id: kind, text } of seen)
      game.ui.say(kind, text, { go: colonyId && `open|map|${colonyId}` });
    if (isMissile && !seen.length) game.ui.say('note', '아무것도 맞히지 못했습니다');
    return seen.some(({ id: kind }) => kind === 'relief');
  },
  tick(flight) {
    rememberGround(game.meta, flight);
    flightHud.drawFlightGauges(flight);
  },
  frame: flightHud.drawFlightNames,
  low: () => game.ui.say('short', '배터리 부족. 스스로 귀환합니다', { go: '' }),
  view: () => commands.view(),
  tag: () => commands.tag(),
  home: () => commands.flyHome(),
  landed() {
    const found = endFlight(game);
    game.ui.say('good', '드론이 돌아왔습니다. 충전에 한 솔이 필요합니다');
    const { answer } = game;
    game.answer = null;
    if (answer) {
      const { title, lines, buttons } = outpostAlert(answer, game.state);
      game.stop(title, lines, buttons);
    } else if (found.length) game.ui.open('map', found.at(-1));
  },
  lost(reason) {
    const found = endFlight(game);
    const consolation = found.length ? '드론이 본 것이 지도에 표시됩니다.' : '';
    game.stop('드론을 잃었습니다', [`${reason}. 새 드론은 10솔이 걸립니다.`, consolation]);
  },
});

/** Where it heads by itself: the place or colony asked for, or a base of ours that has gone quiet. */
function headFor({ state, flight }, siteId) {
  const rival = rivalById(state, siteId);
  if (rival && flight.aimAt(rival.id, rival.name)) {
    flightHud.showFlightTarget(rival.name);
    return;
  }
  const outpost = siteId
    ? outpostAt(state, siteId)
    : state.outposts.find((o) => o.silent && o.raiders == null);
  if (outpost && flight.aimAt(outpost.site, outpost.name))
    flightHud.showFlightTarget(`${inText(outpost)}`);
}

/** What stands out there. Colonies and the city have a name over them. */
function everythingBelow(state) {
  const named = new Map(placesOnMap(state).map((place) => [place.id, place]));
  const nameOf = ({ id }) => {
    const { name, mood } = named.get(id) || {};
    return { name, mood };
  };
  const city = [...named.values()].filter(({ kind }) => kind === 'City');
  return [
    ...sim.below().map((place) => ({
      ...place,
      ...(place.kind === 'Rival' ? nameOf(place) : {}),
      attack: attackOn(state, place.id),
    })),
    ...city.map(({ id, kind, name, model, x, y }) => ({ id, kind, name, model, x, y, mood: 'friend' })),
  ];
}

function takeOff(game, commands) {
  const { ui, world } = game;
  ui.close();
  game.selection.clear();
  game.showBar();
  game.isPaused = true;
  game.meta.flown = game.state.sol;
  game.flight = new Flight(world, everythingBelow(game.state), sim.fly, flightEvents(game, commands));
  game.flight.found = [];
  ui.root.classList.add('flying');
  flightHud.openFlightHud(game.flight);
}

export const flyingCommands = (game, commands) => ({
  pilot(siteId) {
    if (game.flight || game.raid) return;
    const refusal = sim.takeOff();
    if (refusal) {
      game.ui.say('fail', refusal);
      return;
    }
    takeOff(game, commands);
    headFor(game, siteId);
  },
  /** Through the camera, or from behind. */
  view() {
    game.flight.first = !game.flight.first;
  },
  fireMissile: () => game.flight.missiles.fire(),
  flyHome() {
    game.flight.home = !game.flight.home;
    flightHud.drawFlightGauges(game.flight);
  },
  /** Marks the ground below as a place for a second base. */
  tag() {
    const { flight, ui } = game;
    const roughness = flight.rough();
    const id = sim.tag(flight.x / REACH, -flight.z / REACH, roughness);
    if (!id) {
      const isNear = flight.range < TOO_CLOSE_TO_HOME;
      ui.say('fail', isNear ? '기지에 너무 가깝습니다' : '여기에는 안 됩니다. 다른 장소에 너무 가깝습니다');
      return;
    }
    flight.found.push(id);
    flight.light(flight.x, flight.z);
    const ground =
      roughness > ROUGH_GROUND
        ? '거친 지면: 방어는 쉽고 건설은 느립니다'
        : '평평한 지면: 건설이 빠릅니다';
    ui.say('good', `표시했습니다. ${ground}`);
  },
});
