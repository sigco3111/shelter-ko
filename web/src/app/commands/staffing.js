// Jobs that need somebody: the colony picks who.
import { ORDER } from '../../content/people.js';
import { sim } from '../../data/sim.js';
import { choreFor } from '../../viewmodel/advice/index.js';
import { emptyPlaces, whyEmpty } from '../../viewmodel/estate.js';
import { possibleFarmers } from '../../viewmodel/advice/farmers.js';
import { bestPeopleFor, overstaffed } from '../../viewmodel/staffing.js';

const MOST_NEW_FARMERS = 2;

const areOnIt = (names) => `${names.join(' 그리고 ')}이(가) 맡았습니다`;

/** Fills the empty places in the greenhouses. Answers who went. */
function staffGreenhouses({ state, world }) {
  const available = possibleFarmers(state);
  const sent = [];
  for (const greenhouse of state.modules.filter((m) => m.kind === 'Greenhouse' && m.ok)) {
    let places = greenhouse.slots - greenhouse.staff.length;
    for (; places > 0 && available.length && sent.length < MOST_NEW_FARMERS; places--) {
      const person = available.shift();
      if (sim.post(person.id, greenhouse.id)) continue;
      // the game chose them, not the player, so they may move on once there is enough to eat
      sim.order(person.id, ORDER.auto);
      sent.push(person.name);
      world.crew.sendTo(person.id, greenhouse.id);
    }
  }
  return sent;
}

/** Whoever was called home by the player is left there for a while. */
function withoutRested(state, { rested = {} }) {
  return { ...state, crew: state.crew.filter((c) => !(rested[c.id] > state.sol)) };
}

function giveOrder({ state, meta }, order, isQuiet) {
  for (const person of overstaffed(state)) sim.order(person.id, ORDER.auto);
  const now = sim.state();
  const team = bestPeopleFor(isQuiet ? withoutRested(now, meta) : now, order);
  for (const person of team) sim.order(person.id, order);
  return team.map((person) => person.name);
}

export const staffingCommands = (game) => ({
  /** Puts the most suitable people on a job. Quietly, when the colony does it by itself. */
  staff(value, isQuiet = false) {
    const order = Number(value);
    const names = order === ORDER.auto ? staffGreenhouses(game) : giveOrder(game, order, isQuiet);
    if (isQuiet) {
      game.refresh();
      return;
    }
    if (names.length) game.ui.say('good', names.length > 3 ? '모두 달려들었습니다' : areOnIt(names));
    game.setSpeed(1);
    game.update();
  },
  /** Everybody goes where they are needed, now. Whoever was placed by hand may move again, and mines get somebody. */
  fillPlaces() {
    sim.fillEveryPlace();
    game.refresh();
    if (choreFor(game.state) === ORDER.outpost) giveOrder(game, ORDER.outpost, true);
    game.update({ isScreenFresh: true });
    const left = emptyPlaces(game.state);
    if (left) game.ui.say('note', `${left} 자리가 아직 비었습니다. ${whyEmpty(game.state)}`);
    else game.ui.say('good', '이제 사람이 모자란 곳이 없습니다');
  },
  /** One more person at one of the mines. */
  workAt(outpostId) {
    const [person] = bestPeopleFor(game.state, ORDER.outpost);
    const refusal = person ? sim.workAt(person.id, outpostId) : '지금은 아무도 시간이 없습니다.';
    game.attempt(refusal, person && `${person.name}이(가) 가는 중입니다`);
  },
  /** Something new at a colony that is ours now. */
  buildAt(outpostId, name) {
    game.attempt(sim.buildAt(outpostId, name), `${name}: 짓고 있습니다`);
  },
  /** Everybody indoors before a flare. Rock keeps radiation out, so a cave is as good as home. */
  comeIn() {
    const { state } = game;
    const isCave = (outpost) => /Cave/.test(outpost.name);
    for (const outpost of state.outposts)
      if (outpost.guards.length && !isCave(outpost)) sim.guardOutpost(outpost.id, false);
    const isInCave = ({ name }) => state.outposts.some((o) => isCave(o) && o.staff.includes(name));
    for (const person of state.crew) {
      const isMining = /Outpost/.test(person.doing) && person.doing !== 'OutpostGuard';
      if (person.free && isMining && !isInCave(person)) sim.order(person.id, ORDER.auto);
    }
    for (const trip of state.trips) if (trip.phase === 'Outbound') sim.recallTrip(trip.site);
    game.carryOn();
    game.ui.say('good', '모두 들어오는 중입니다');
    game.update();
  },
});
