// A gang of outlaws: who they are, what they have of yours, and what can be done about them.
import { SKILL, TALENTS } from '../content/people.js';
import { MISSION } from '../content/rivals.js';
import { amountOf, bestAgent, canLeave, gangById, guards } from './colony.js';
import { listOf, sols } from './format.js';
import { onBearing } from './map-places.js';
import { teamCandidates } from './place.js';
import { oddsText } from './quiet-work.js';

const MOST_HUNTERS = 4;
const RANKS = ['좀도둑', '잘 알려진 강도', '갱 두목', '전설'];
/** How far along the trail is, from 0 to 1. */
const WARM = 0.35;
const CLOSE = 0.7;
/** Tracking, evasion, surveillance and close combat: what helps somebody alone on a trail. */
const HUNTING_TALENTS = new Set([0, 1, 2, 4]);

const nameOf = (state, id) => state.crew.find((c) => c.id === id)?.name;
const HOW_GOOD = ['서투름', '교활함', '기계에 능함', '로봇을 해킹함', '치명적'];

/** Whoever is best at staying out of sight. */
export function huntTeam(state, way) {
  if (way !== 'team') return new Set([bestAgent(state)?.id].filter(Boolean));
  const fighters = guards(state)
    .filter(canLeave)
    .sort((a, b) => b.levels[SKILL.combat] - a.levels[SKILL.combat]);
  return new Set(fighters.slice(0, MOST_HUNTERS).map((c) => c.id));
}

/** A camp one of your teams is lying in front of: who is in there, whose eyes to see it through, and who else came. */
export function campBeingWatched(state, gangId, shooterId) {
  const hunt = state.missions.find((m) => m.rival === gangId && m.atCamp);
  const gang = gangById(state, gangId);
  if (!hunt || !gang) return null;
  const team = state.crew
    .filter((c) => hunt.ids.includes(c.id))
    .sort((a, b) => b.levels[SKILL.combat] + b.weapon - a.levels[SKILL.combat] - a.weapon);
  const shooter = team.find((c) => c.id === shooterId) || team[0];
  const { x, y } = onBearing(gang.angle, gang.distance);
  // somebody alone waits until the leader is out with only a few of them
  const men = gang.hunt?.facing ?? gang.men;
  return { gang: { ...gang, x, y, men }, shooter, mates: team.filter((c) => c !== shooter) };
}

function sendButton(state, team, fuel) {
  if (!guards(state).length) return { label: '보안에 아무도 없습니다', disabled: true };
  if (!team.size) return { label: '누군가 고르기', disabled: true };
  if (amountOf(state, 'Fuel') < fuel) return { label: `연료 ${Math.ceil(fuel)} 필요`, disabled: true };
  return { label: '야영지 습격', disabled: false };
}

/** What you could add to the price on their heads. */
function bountyOffer(state, gang) {
  const isHighest = gang.reward + state.bountyStep > state.highestReward;
  return {
    reward: gang.reward,
    cost: state.bountyStep,
    disabled: isHighest || amountOf(state, 'Materials') < state.bountyStep,
  };
}

/** The board: everybody with a price on their heads, the most wanted first. */
export const wantedList = (state) =>
  state.gangs
    .toSorted((a, b) => b.reward + b.costYou - a.reward - a.costYou)
    .map((gang) => ({
      id: gang.id,
      name: gang.name,
      leader: gang.leader,
      men: gang.men,
      isKnown: gang.known,
      wantedBy: gang.wantedBy,
      rank: RANKS[gang.rank],
      costYou: gang.costYou,
      hunter: gang.hunt && nameOf(state, gang.hunt.id),
      reward: gang.reward,
      paidIn: state.city.open ? 'credits' : 'Materials',
    }));

const hunters = (state, hunt) =>
  state.crew.filter((c) => hunt.ids.includes(c.id)).map(({ id, name }) => ({ id, name }));

/** One person, alone, for as long as it takes. */
function hunterPicker(state, gang, { team, budget }) {
  const amount = budget || state.huntBudgets[1];
  const [id] = team;
  const chosen = state.crew.find((c) => c.id === id);
  const isTooDear = amountOf(state, 'Materials') < amount;
  const talentsOf = (person) => state.crew.find((c) => c.id === person).talents;
  let send = { label: `${chosen?.name}을(를) 자재 ${amount}와 함께 보내기`, disabled: false };
  if (isTooDear) send = { label: `자재 ${amount} 필요`, disabled: true };
  if (!chosen)
    send = { label: guards(state).length ? '누군가 고르기' : '보안에 아무도 없습니다', disabled: true };
  return {
    people: teamCandidates(guards(state), {
      chosen: new Set(chosen ? [id] : []),
      skill: SKILL.spying,
      gainOf: (person) =>
        talentsOf(person)
          .filter((talent) => HUNTING_TALENTS.has(talent))
          .map((talent) => TALENTS[talent][1]),
    }),
    budgets: state.huntBudgets.map((value) => [value, `${value}`]),
    amount,
    send: { ...send, go: `startManhunt|${gang.id}|${id}|${amount}` },
  };
}

function stepOf({ trail, broke, watching, ending }) {
  if (watching) return '시야에 잡았습니다';
  if (ending) return '돌아오는 중';
  if (broke) return '자금이 바닥나 느리게 갑니다';
  if (trail >= CLOSE) return '점점 좁혀 가는 중';
  return trail >= WARM ? '목격자를 찾았습니다' : '주변을 탐문하는 중';
}

/** How the hunt is going, and the only moments you have a say in it. */
function manhunt(state, gang) {
  const { hunt } = gang;
  if (!hunt) return null;
  const name = nameOf(state, hunt.id);
  const isDeciding = Boolean(hunt.watching && !hunt.ending);
  const extra = state.huntBudgets[0];
  return {
    name,
    step: stepOf(hunt),
    left: hunt.left,
    share: isDeciding ? 1 : hunt.trail,
    verdicts: isDeciding && {
      left: sols(hunt.watching),
      guards: hunt.facing - 1,
      arrest: oddsText(hunt.arrest),
      kill: oddsText(hunt.kill),
      shooter: hunt.id,
    },
    more: !hunt.ending && { amount: extra, disabled: amountOf(state, 'Materials') < extra },
    isEnding: hunt.ending,
  };
}

/** What people say they own. */
const belongings = ({ goods, robot }) => [...goods.map((item) => item.name), ...(robot ? ['로봇 한 대'] : [])];

const goldFor = ({ luxuries }) =>
  luxuries.owned.filter((o) => o.kind === 'Jewellery').sort((a, b) => a.rarity - b.rarity)[0];

function whoTheyAre({ men, from, leader, known }) {
  const who = men === 1 ? `${from}에서 쫓겨남` : `${leader}이(가) 이끄는 무법자 ${men}명`;
  return known ? who : `${who}. 어디 있는지 아무도 모릅니다`;
}

/** What it takes to get back whoever they hold. */
function ransomOffer(state, { holds }) {
  if (!holds.length) return null;
  return {
    cost: state.ransom,
    disabled: amountOf(state, 'Materials') < state.ransom,
    gold: goldFor(state),
  };
}

export function gangScreen(state, gang, choice, huntOdds) {
  const { team } = choice;
  const underWay = state.missions.find((m) => m.rival === gang.id && m.kind === MISSION.hunt);
  const [captive] = gang.holds;
  return {
    id: gang.id,
    name: gang.name,
    picture: 'Lost',
    who: whoTheyAre(gang),
    skill: `${RANKS[gang.rank]}. ${HOW_GOOD[gang.skill]}`,
    owns: belongings(gang),
    loot: gang.loot,
    costYou: gang.costYou,
    huntCost: gang.huntCost,
    captive: captive && { names: listOf(gang.holds), note: `${sols(gang.joinsIn)} 뒤 합류합니다` },
    solsLeft: underWay?.sols,
    canShoot: underWay?.atCamp && [...hunters(state, underWay)],
    hunt: manhunt(state, gang),
    // storming takes a camp to storm
    way: gang.known && choice.huntWay === 'team' ? 'team' : 'hunter',
    canStorm: gang.known,
    hunter: hunterPicker(state, gang, choice),
    people: teamCandidates(guards(state), { chosen: team, skill: SKILL.combat, gainOf: () => [] }),
    most: MOST_HUNTERS,
    odds: team.size ? oddsText(huntOdds(gang.id, [...team].join())) : null,
    fuel: state.helpFuel,
    send: sendButton(state, team, state.helpFuel),
    ransom: ransomOffer(state, gang),
    bounty: bountyOffer(state, gang),
    home: gang.known && gang.hungry && { cost: gang.homeCost, whyNot: gang.noHome },
  };
}
