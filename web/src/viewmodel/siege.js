// A colony under attack that asked for help: who is at their gates, and what can be seen from a drone.
import { MISSION } from '../content/rivals.js';
import { rivalById } from './colony.js';
import { sols } from './format.js';
import { placeById } from './place.js';

const FEWEST_DEFENDERS = 3,
  MOST_DEFENDERS = 6,
  USUAL_DEFENDERS = 4;

/** What is known about whoever is attacking them. */
export function attackerFacts(state, friend) {
  const foe = rivalById(state, friend.attacker);
  if (!foe) return { id: null, name: '누군가', soldiers: '얼마나 많은지 아무도 모릅니다.' };
  return {
    id: foe.id,
    name: foe.name,
    soldiers:
      foe.strength == null
        ? '정찰해서 얼마나 강한지 알아보세요.'
        : `병력은 ${foe.strength}명입니다.`,
  };
}

const dropAt = (state, rivalId) => state.missions.find((m) => m.hopper && m.rival === rivalId);

/** Ours, if the hopper took them. */
function guardsThere(state, rivalId) {
  const drop = dropAt(state, rivalId);
  return drop ? state.crew.filter((c) => drop.ids.includes(c.id)) : [];
}

/** Everything needed to draw it, or null when nobody is attacking that colony. */
export function attackOn(state, rivalId) {
  const friend = rivalById(state, rivalId);
  if (friend?.distress == null) return null;
  const at = placeById(state, rivalId);
  const from = placeById(state, friend.attacker);
  return {
    at,
    from: from ? Math.atan2(at.y - from.y, from.x - at.x) : 0,
    buildings: friend.siege,
    guards: guardsThere(state, rivalId),
    attackers: friend.besiegers,
    defenders: Math.max(FEWEST_DEFENDERS, Math.min(MOST_DEFENDERS, friend.strength ?? USUAL_DEFENDERS)),
  };
}

export function siegeScreen(state, rivalId) {
  const friend = rivalById(state, rivalId);
  if (friend?.distress == null) return null;
  return {
    id: friend.id,
    name: friend.name,
    attacker: attackerFacts(state, friend),
    left: sols(friend.distress),
    help: `work|${MISSION.help}`,
    isHelpThere: Boolean(dropAt(state, rivalId)),
  };
}
