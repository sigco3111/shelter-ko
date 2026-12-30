// Who should do a job when the player asks for one, and who has been pinned to a job for too long.
import { ORDER, SKILL } from '../content/people.js';

const SKILL_FOR_ORDER = {
  [ORDER.workshop]: SKILL.building,
  [ORDER.outpost]: SKILL.scouting,
  [ORDER.guard]: SKILL.combat,
};

const worksOutside = (person) => /Outpost/.test(person.doing);

/**
 * People to put back on "필요한 곳". Job by job everybody would end up pinned to something and nobody
 * would farm, so one repairer, one builder and as many as the outposts hold may stay.
 */
export function overstaffed(state) {
  const room = {
    [ORDER.stay]: 0,
    [ORDER.repairs]: 1,
    [ORDER.workshop]: 1,
    [ORDER.outpost]: state.outposts.reduce((sum, o) => sum + (o.silent ? o.staff.length : o.slots), 0),
  };
  const isFarming = (person) =>
    person.order === ORDER.stay &&
    state.modules.some((m) => m.kind === 'Greenhouse' && m.staff.includes(person.name));
  return [...state.crew]
    .sort((a, b) => worksOutside(b) - worksOutside(a))
    .filter((person) => {
      if (!(person.order in room) || isFarming(person)) return false;
      const isTooMany = room[person.order] <= 0;
      room[person.order] -= 1;
      return isTooMany && person.free;
    });
}

/** People with nothing special to do come first: "필요한 곳", then repairs, then the workshop. */
function mostAvailable(state, order) {
  // a robot on "필요한 곳" turns out for a raid anyway
  const isSuitable = (c) => order !== ORDER.guard || !c.humanoid;
  const everyone = state.crew.filter((c) => !c.infirm && c.free && c.order !== order && isSuitable(c));
  const flexible = [ORDER.auto, ORDER.repairs, ORDER.workshop]
    .map((current) => everyone.filter((c) => c.order === current))
    .find((group) => group.length);
  const group = flexible || everyone;
  const idle = group.filter((c) => /Maintenance|Idle/.test(c.doing));
  return idle.length ? idle : group.filter((c) => !worksOutside(c));
}

/** A mine needs one person; the player decides on a second. Other places are filled. */
const openPlacesAt = ({ name, silent, slots, staff }) => {
  if (silent) return 0;
  return /Mine/.test(name) ? Number(!staff.length) : slots - staff.length;
};

/** The best people for a job: enough for every outpost, or one for anything else. */
export function bestPeopleFor(state, order) {
  const skill = SKILL_FOR_ORDER[order] ?? SKILL.building;
  const openPlaces = state.outposts.reduce((sum, o) => sum + openPlacesAt(o), 0);
  const count = order === ORDER.outpost ? Math.max(1, openPlaces) : 1;
  return mostAvailable(state, order)
    .sort((a, b) => b.levels[skill] - a.levels[skill])
    .slice(0, count);
}
