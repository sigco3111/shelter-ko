// Food, water, power and beds: what to do when one of them runs short.
import { ORDER } from '../../content/people.js';
import { buildingsOf, perSol, resource } from '../colony.js';
import { sols } from '../format.js';
import { isRunningThin, nearestPlace, outpostPlan } from './context.js';
import { couldFarmMore, possibleFarmers } from './farmers.js';
import { afford, buildStep, driveTo, upgradeStep, waitFor } from './steps.js';

/** Three small greenhouses are everybody can tend; after that, better ones. */
const ENOUGH_GREENHOUSES = 3;
const FIRST_SOLS = 3;

export const sendMiners = { text: '전초기지 운영 인력 보내기', do: 'staff|4' };

/** Told to go, but kept in by the weather: asking again changes nothing. */
export const minersAreKeptIn = (state) =>
  state.crew.some((c) => c.order === ORDER.outpost && !c.infirm && !/Outpost/.test(c.doing));

export const isFlareNear = ({ weather }) => Boolean(weather.flare || weather.flareIn);

export const staffGreenhouse = (state) =>
  possibleFarmers(state).length
    ? { text: '온실에 사람 배치', do: 'staff|1' }
    : waitFor('작물 기다리는 중');

function waterProject(state) {
  const isRecycler = (id) => state.modules.some((m) => m.id === id && m.kind === 'LifeSupport');
  return state.projects.find((p) => /Ice Mine/.test(p.name) || (p.job === 'Upgrade' && isRecycler(p.id)));
}

function buildIceMine(state) {
  const ice = state.map.find((m) => m.kind === 'Ice' && m.deposit);
  const plan = outpostPlan(state, 'Ice Mine');
  if (!ice || !plan) return null;
  const step = { text: '얼음 광산 건설', do: `open|map|${ice.id}` };
  return afford(state, plan.cost, '얼음 광산', step);
}

function betterRecyclerOrIce(state) {
  const upgrade = () => upgradeStep(state, 'LifeSupport', '물 재순환기 업그레이드');
  const recycler = state.modules.find((m) => m.kind === 'LifeSupport' && m.next);
  if (recycler && resource(state, 'Materials').amount >= recycler.nextCost) return upgrade();
  const search = driveTo(state, nearestPlace(state, 'Ice', 'Unknown'), '얼음 찾기');
  return search || upgrade() || waitFor('얼음 탐색 중');
}

export function moreWater(state) {
  const mine = state.outposts.find((o) => o.makes.Water || o.makes.LifeSupport);
  if (mine && !mine.staff.length) {
    const mustWait = minersAreKeptIn(state) || mine.silent || isFlareNear(state);
    return mustWait ? waitFor('채굴하기 좋은 날씨를 기다리는 중') : sendMiners;
  }
  const project = waterProject(state);
  if (project) return waitFor(`건설 중: ${project.name}`, project.sols);
  return buildIceMine(state) || betterRecyclerOrIce(state);
}

export function biggerFarms(state) {
  const greenhouses = buildingsOf(state, 'Greenhouse');
  const halfEmpty = greenhouses.filter((m) => m.staff.length < m.slots);
  if (halfEmpty.length > 1) return waitFor('작물 기다리는 중');
  if (greenhouses.length < ENOUGH_GREENHOUSES)
    return buildStep(state, 'Greenhouse', '온실 추가 건설');
  return upgradeStep(state, 'Greenhouse', '온실 업그레이드') || waitFor('작물 기다리는 중');
}

export const moreFood = (state) => (couldFarmMore(state) ? staffGreenhouse(state) : biggerFarms(state));

const morePower = (state) => ({
  ...buildStep(state, 'Generator', '태양광 패널 더 짓기'),
  sub: '전력이 거의 다 떨어졌습니다',
});

function isPowerFlat(state) {
  const power = resource(state, 'Power');
  return state.sol > FIRST_SOLS && power.amount < 40 && perSol(power) < 3 && !state.weather.storm;
}

function dirtyPanels(state) {
  if (state.dust <= 0.3 || state.crew.some((c) => c.order === ORDER.repairs)) return null;
  const isFarming = ({ name }) => buildingsOf(state, 'Greenhouse').some((m) => m.staff.includes(name));
  const someoneCould = state.crew.some((c) => c.order === ORDER.auto && c.free && !c.infirm && !isFarming(c));
  return someoneCould ? { text: '태양광 패널 청소', do: 'staff|2' } : null;
}

function emptyOutposts(state) {
  if (minersAreKeptIn(state) || isFlareNear(state)) return null;
  const isWaiting = state.outposts.some((o) => !o.staff.length && o.slots && !o.silent);
  const spare = state.crew.filter((c) => c.free && !c.infirm && c.order === ORDER.auto);
  return isWaiting && spare.length > 2 ? sendMiners : null;
}

function shortOf(state, name, warnAt, remedy) {
  if (!isRunningThin(state, name, warnAt)) return null;
  const { sols: left } = resource(state, name);
  return { ...remedy(state), sub: `${name} ${sols(left)} 동안`, bad: left < 20 };
}

/** The most pressing need, or nothing when everyone has enough. */
export function pressingNeed(state) {
  const isFlat = isPowerFlat(state);
  if (isFlat && resource(state, 'Power').amount < 15) return { ...morePower(state), bad: true };
  return (
    shortOf(state, 'Food', couldFarmMore(state) ? 90 : 50, moreFood) ||
    shortOf(state, 'Water', 60, moreWater) ||
    dirtyPanels(state) ||
    (isFlat ? morePower(state) : null) ||
    emptyOutposts(state)
  );
}

export const REMEDIES = { water: moreWater, food: moreFood, power: morePower };

const KIND_THAT_HELPS = { Food: 'Greenhouse', Power: 'Generator' };

/** What is being built or upgraded already that will end a shortage. */
export function helpUnderWay(state, resourceName) {
  if (resourceName === 'Water') return waterProject(state);
  return state.projects.find((p) => p.kind && p.kind === KIND_THAT_HELPS[resourceName]);
}
