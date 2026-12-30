// The wall of guns: what hangs there, who carries what, and everything one of them is good for.
import { FAMILIES, GUNS } from '../content/guns.js';
import { SKILL } from '../content/people.js';
import { guards } from './colony.js';
import { asCard, asDetail, bestOffers, engraveAction, isGun } from './luxuries.js';

const familyOf = ({ id }) => FAMILIES[GUNS[id].family];

const isAtHome = ({ doing }) => !/Mission|Captive|Deployment/.test(doing);

/** Whoever is in security and at home. Whoever has one already swaps it. */
const carriers = (state, { item }) =>
  guards(state)
    .filter(isAtHome)
    .sort((a, b) => b.levels[SKILL.combat] - a.levels[SKILL.combat])
    .map((person) => ({
      go: `giveGun|${person.id}|${item}`,
      title: `${person.name}에게 주기`,
      note: person.gun ? `${person.gun.name} 대신` : '근무할 때 가지고 다닙니다',
    }));

const withFamily = (item) => ({
  ...asDetail(item),
  about: `${familyOf(item).name}. ${familyOf(item).about}`,
});

export function gunsScreen(state, picked) {
  const onTheWall = state.luxuries.owned.filter(isGun);
  const armed = state.crew.filter((person) => person.gun);
  const mine = onTheWall.find((gun) => gun.item === picked);
  if (mine)
    return {
      detail: withFamily(mine),
      carriers: carriers(state, mine),
      offers: bestOffers(state, mine),
      engrave: engraveAction(state, mine),
    };
  const holder = armed.find((person) => person.gun.item === picked);
  if (holder)
    return {
      detail: withFamily(holder.gun),
      takeBack: { label: `${holder.name}에게서 회수`, go: `takeGun|${holder.id}` },
    };
  return {
    progress: `${state.luxuries.gunsFound} of ${Object.keys(GUNS).length} found`,
    wall: onTheWall.map((gun) => asCard(gun, familyOf(gun).name)),
    carried: armed.map((person) => asCard(person.gun, person.name)),
  };
}

/** On somebody's page: what they carry, or what they could. */
export function gunOffer(state, { gun, humanoid, weapon }) {
  const isWorthLooking = gun || state.luxuries.owned.some(isGun);
  const hasCannon = humanoid && weapon >= 3 && !gun;
  if (!isWorthLooking || hasCannon) return [];
  return [
    {
      go: gun ? `open|guns|${gun.item}` : 'open|guns',
      title: gun ? gun.name : '벽에 걸린 총',
      note: gun ? familyOf(gun).name : '모아 둔 총 중 하나를 줍니다',
    },
  ];
}

export const gunsLink = ({ luxuries, crew }) => ({
  go: 'open|guns',
  title: '모아 둔 총',
  note: `보유 ${luxuries.owned.filter(isGun).length + crew.filter((c) => c.gun).length}`,
});
