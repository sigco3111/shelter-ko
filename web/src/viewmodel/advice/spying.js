// Quiet spells are for finding out what the neighbours are up to, and for looking after your own places.
import { SKILL } from '../../content/people.js';

const FUEL_RESERVE = 10;
const WEAK_SPOT_INTEL = 3;
/** Below this level anything but scouting is asking to be caught. */
const TRAINED = 3;

const mostHostile = (rivals) => [...rivals].sort((a, b) => a.relation - b.relation)[0];

const spyHint = (rival, text, sub) => ({
  text,
  sub,
  opt: `spy:${rival.id}`,
  do: `open|map|${rival.id}|spy`,
});

const targetsFor = ({ state, isMuted }, mostRelation) =>
  state.rivals.filter(
    (r) => !r.beaten && r.treaty === 'None' && r.relation < mostRelation && !isMuted(`spy:${r.id}`),
  );

const canSendSomeone = ({ state, agent, fuel }) => agent && fuel > state.missionFuel + FUEL_RESERVE;

export function scoutNeighbour(context) {
  if (!canSendSomeone(context)) return null;
  const unknown = mostHostile(targetsFor(context, 10).filter((r) => (r.intel || 0) <= WEAK_SPOT_INTEL));
  return unknown ? spyHint(unknown, `${unknown.name} 정찰`, '쉽고, 좋은 연습입니다') : null;
}

export function weakenNeighbour(context) {
  if (!canSendSomeone(context) || context.agent.levels[SKILL.spying] < TRAINED) return null;
  const target = mostHostile(targetsFor(context, -8).filter((r) => !r.revolt && r.intel > WEAK_SPOT_INTEL));
  if (!target) return null;
  return target.war
    ? spyHint(target, `${target.name} 발목 잡기`, `${context.agent.name}이(가) 그들의 무기를 망가뜨릴 수 있습니다`)
    : spyHint(target, `${target.name} 반란 선동`, '그들의 사람들을 돌려세웁니다');
}

/** A mine with nobody watching it is asking for trouble, once there are guards to spare. */
export function guardMine({ state, isMuted, freeGuards }) {
  const hasEnemies = state.rivals.some((r) => !r.beaten && r.treaty === 'None' && r.relation < 0);
  if (state.sol <= 40 || isMuted('ward') || freeGuards.length <= 2 || !hasEnemies) return null;
  const unguarded = state.outposts.find(
    (o) => o.slots && !o.silent && o.site && !o.guards.length && !/Cave/.test(o.name),
  );
  if (!unguarded) return null;
  return {
    text: `${unguarded.name} 지키기`,
    sub: '누구나 털 수 있습니다',
    opt: 'ward',
    do: `open|map|${unguarded.site}`,
  };
}
