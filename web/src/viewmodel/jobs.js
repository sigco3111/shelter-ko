// Who works where: the job each person has, and every building with whoever is in it.
import { ORDER, SKILL, SKILLS, SKILL_FOR_BUILDING } from '../content/people.js';
import { inText } from './outposts.js';

/** What it says for a job that is not in a building. Anybody not here and not in a building has none. */
const JOB_BY_ORDER = {
  [ORDER.guard]: '보안 근무',
  [ORDER.repairs]: '수리 담당',
  [ORDER.workshop]: '작업장에서 건설',
};

/** In words, or empty for somebody with nothing to do. */
export function jobOf(state, person) {
  const mine = state.outposts.find((o) => o.staff.includes(person.name));
  if (mine) return `${inText(mine)}에서 일합니다`;
  if (person.order === ORDER.guard) return JOB_BY_ORDER[ORDER.guard];
  const building = state.modules.find((m) => m.staff.includes(person.name));
  if (building) return `${building.name}에서 일합니다`;
  if (JOB_BY_ORDER[person.order]) return JOB_BY_ORDER[person.order];
  if (person.doing === 'Maintenance') return JOB_BY_ORDER[ORDER.repairs];
  return person.doing === 'Idle' ? '' : '바쁨';
}

/** Really nothing to do. Whoever is on repairs is busy, even when nobody told them to be. */
export const isUnassigned = (state, person) =>
  person.free && !person.infirm && person.doing === 'Idle' && !jobOf(state, person);

/** Who is missed least comes first: nothing to do, then repairs, then everybody else. */
const howMissed = ({ job }) => ['', JOB_BY_ORDER[ORDER.repairs]].indexOf(job) + 1 || 3;

/** Who could go into a building: whoever is missed least first, then the best at it. */
export function staffChoices(state, building) {
  const skill = SKILL_FOR_BUILDING[building.kind] ?? SKILL.building;
  return state.crew
    .filter((c) => c.free && !c.infirm && !building.staff.includes(c.name))
    .map((c) => ({
      id: c.id,
      name: c.name,
      level: c.levels[skill],
      icon: SKILLS[skill][1],
      job: jobOf(state, c),
    }))
    .sort((a, b) => howMissed(a) - howMissed(b) || b.level - a.level);
}

/** Two of a kind get a number behind the name. */
export const numbered = (list) =>
  list.map((building) => {
    const alike = list.filter((other) => other.name === building.name);
    return { building, name: building.name + (alike.length > 1 ? ` ${alike.indexOf(building) + 1}` : '') };
  });

export function workRow({ building, name }, openPlaces) {
  const { id, ok, staff, slots } = building;
  let note = staff.join(', ') || '아무도 없음';
  if (!ok) note = '고장';
  else if (!openPlaces && staff.length < slots) note = '지금은 연구할 것이 없습니다';
  return {
    go: ok && openPlaces ? `sendInto|${id}` : `open|module|${id}`,
    name,
    note,
    count: `${staff.length}/${slots}`,
    openPlaces,
    isEmpty: ok && openPlaces > 0 && !staff.length,
  };
}

export const outpostRow = (outpost) => ({
  go: `${outpost.silent ? 'open|map' : 'visit'}|${outpost.site}`,
  name: outpost.name,
  note: outpost.silent ? '아무도 닿을 수 없습니다' : outpost.staff.join(', ') || '아무도 없음',
  count: `${outpost.staff.length}/${outpost.slots}`,
  isEmpty: !outpost.staff.length && !outpost.silent,
});

/** The emptiest first. */
export const byNeed = (a, b) => b.isEmpty - a.isEmpty || (b.openPlaces || 0) - (a.openPlaces || 0);

/** For example ["Storage", "Shelter ×6"]. */
export function inShort(names) {
  const counts = new Map();
  for (const name of names) counts.set(name, (counts.get(name) || 0) + 1);
  return [...counts].map(([name, count]) => (count > 1 ? `${name} ×${count}` : name));
}
