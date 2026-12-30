// Your mines and other bases away from home.
import { ORDER } from '../content/people.js';
import { OUTPOST_TEXT } from '../content/places.js';
import { TARGETS } from '../content/targets.js';
import { guards, outpostAt } from './colony.js';
import { listOf, sols } from './format.js';

/** Who looks after a place, and what can be done about it. Nothing for places that need no guard. */
export function guardPost(state, outpost) {
  if ((!outpost.slots && !outpost.buildings) || outpost.silent) return null;
  const isGuarded = outpost.guards.length > 0;
  const ours = guards(state);
  return {
    outpostId: outpost.id,
    isGuarded,
    title: isGuarded ? `${listOf(outpost.guards)} 경비 중` : '경비 없음',
    note: isGuarded ? '첩자와 약탈자가 망설입니다' : '일꾼은 도둑이나 약탈자를 막지 못합니다',
    hasGuards: ours.length > 0,
    someoneIsFree: ours.some((c) => c.free && !c.infirm),
  };
}

const amounts = (makes, share) =>
  Object.entries(makes).map(([kind, amount]) => ({
    kind: kind === 'LifeSupport' ? '물' : kind,
    amount: Math.round(amount * share * 10) / 10,
  }));

const asProducts = (buildings) =>
  amounts(
    buildings.reduce((sum, { kind, perSol }) => ({ ...sum, [kind]: (sum[kind] || 0) + perSol }), {}),
    1,
  );

const madeIn = (buildings) => asProducts(buildings.filter((b) => b.kind));

/** Everybody at work there. In a base that joined you that is mostly the people who always lived in it. */
export const workersAt = ({ staff, locals = 0 }) => staff.length + locals;

/** What is dug or grown there with the people it has, as [{ kind, amount }]. */
export const outputOf = ({ makes, slots, staff, buildings }) =>
  buildings ? madeIn(buildings.filter((b) => b.works)) : amounts(makes, slots ? staff.length / slots : 1);

/** What is left of that once the place has fed and powered itself. Below zero it comes out of your stores. */
export function leftOver(outpost) {
  const net = Object.fromEntries(outputOf(outpost).map(({ kind, amount }) => [kind, amount]));
  for (const [kind, used] of [
    ['Food', outpost.usesFood],
    ['Power', outpost.usesPower],
  ])
    if (used) net[kind] = (net[kind] || 0) - used;
  return amounts(net, 1);
}

/** What one more person there brings in. */
export const perWorker = ({ makes, slots, buildings }) =>
  buildings
    ? madeIn(buildings.filter((b) => b.job && !b.works && !b.down).slice(0, 1))
    : amounts(makes, 1 / Math.max(1, slots));

/** Nobody is there to do the work, so nothing comes of it. */
export const isIdle = (outpost) => outpost.slots > 0 && !workersAt(outpost);

/** Its name inside a sentence: "얼음 광산", "옛 보스토크 기지". */
export const inText = ({ name, buildings }) => (buildings ? name.replace(/^Old/, 'old') : name.toLowerCase());

const standingOutposts = (state) => state.outposts.filter((o) => o.site);

/** Names of yours, and how many of the people who lived there before. */
function whoWorksAt({ staff, locals }) {
  const theirs = locals ? [`그들 중 ${locals}명`] : [];
  return listOf([...staff, ...theirs]);
}

function staffStatus(outpost) {
  if (outpost.heldBy) return { status: `${outpost.heldBy}이(가) 점령`, isBad: true };
  if (outpost.silent) return { status: '교신 없음', isBad: true };
  if (!outpost.slots && !outpost.buildings) return { status: OUTPOST_TEXT[outpost.name] || '', isBad: false };
  if (isIdle(outpost)) return { status: '여기서 일하는 사람이 없습니다', isBad: true };
  return { status: whoWorksAt(outpost), isBad: false };
}

export const ownPlaces = (state) =>
  standingOutposts(state).map((outpost) => ({
    go: `${outpost.silent ? 'site' : 'visit'}|${outpost.site}`,
    name: outpost.name,
    makes: outpost.silent || isIdle(outpost) ? [] : leftOver(outpost),
    ...staffStatus(outpost),
  }));

/** Building by building, what a base that used to be theirs does for you. */
function buildingRow({ name, kind, perSol, works, down }) {
  const [product] = kind ? asProducts([{ kind, perSol }]) : [];
  let trouble = '';
  if (!works) trouble = down ? '전투로 파손됨' : '여기서 일하는 사람이 없습니다';
  return { name: name, product, does: TARGETS[name].forYou, trouble };
}

/** What can be put up there, and what is being built now. */
function worksAt({ id, offers, work, workLeft, workSols, rail }) {
  if (!offers) return { offers: [], work: null, hasRail: false };
  return {
    hasRail: rail,
    work: work && { name: work, left: sols(workLeft), share: 1 - workLeft / workSols },
    offers: offers.map(({ name, cost, sols: takes, why }) => ({
      go: `buildAt|${id}|${name}`,
      title: name,
      note: `${(why || TARGETS[name].forYou).replace(/\.$/, '')}. 자재 ${cost}, ${sols(takes)}`,
      disabled: Boolean(why),
    })),
  };
}

/** Standing at one of your other places. */
export function visitScreen(state, siteId) {
  const outpost = outpostAt(state, siteId);
  if (!outpost) return null;
  const others = standingOutposts(state).filter((o) => !o.silent);
  const nextPlace = others[(others.indexOf(outpost) + 1) % others.length];
  const worksSomewhere = (person) => state.outposts.some((o) => o.staff.includes(person.name));
  const onTheWay = state.crew.find((c) => c.order === ORDER.outpost && !worksSomewhere(c));
  let staff = '아무도 없음';
  if (workersAt(outpost)) staff = whoWorksAt(outpost);
  else if (onTheWay) staff = `${onTheWay.name}이(가) 오는 중입니다`;
  const needsStaff = outpost.slots > outpost.staff.length && !onTheWay;
  return {
    name: outpost.name,
    text: outpost.buildings ? OUTPOST_TEXT.Won : OUTPOST_TEXT[outpost.name],
    buildings: outpost.buildings?.map(buildingRow),
    ...worksAt(outpost),
    people: state.crew.filter((c) => outpost.staff.includes(c.name)).map(({ id, name }) => ({ id, name })),
    makes: leftOver(outpost),
    staff: outpost.slots || outpost.buildings ? staff : '',
    outpostId: outpost.id,
    oneMore: needsStaff ? perWorker(outpost) : [],
    needsStaff,
    isIdle: needsStaff && isIdle(outpost),
    guardPost: guardPost(state, outpost),
    nextSite: others.length > 1 ? nextPlace.site : null,
  };
}

/** Rail lines to colonies of ours, and how much of each is there: 1 once trains run. */
const RAIL = 'Rail';
/** Metres from the middle of the city to where its line ends. */
const CITY_EDGE = 19;

function cityRail({ city }) {
  if (city.places?.includes(RAIL)) return [{ id: city.id, share: 1, clear: CITY_EDGE }];
  return city.work?.name === RAIL
    ? [{ id: city.id, share: 1 - city.work.left / city.work.sols, clear: CITY_EDGE }]
    : [];
}

export const railLines = (state) => [
  ...state.outposts
    .filter((o) => o.rail || o.work === '철도')
    .map((o) => ({ id: o.site, share: o.rail ? 1 : 1 - o.workLeft / o.workSols })),
  ...cityRail(state),
];
