// The steps that lead to a building, an upgrade or a trip: do it, or say what it is waiting for.
import { amountOf, buildingsOf, resource } from '../colony.js';
import { sols } from '../format.js';
import { blueprint, hasStone, nearestMaterials, nobodyBuilds } from './context.js';

/** Kept back for repairs once Earth can hear us. */
const REPAIR_RESERVE = 20;

export const waitFor = (text, solsLeft) => ({
  text,
  sub: solsLeft != null ? sols(solsLeft) : '탭해서 시간을 앞당기세요',
  do: 'speed|4',
  wait: true,
});

function budget(state) {
  const stock = amountOf(state, 'Materials');
  const hasRepairReserve = !state.objectives.some((goal) => goal.id === 'comms');
  return hasRepairReserve ? Math.max(0, stock - REPAIR_RESERVE) : stock;
}

/** A trip, unless the vehicle or the tank says not yet. */
export function driveTo(state, place, text) {
  if (!place) return null;
  const { vehicle } = state;
  // more teams can go, but the hints send one at a time and leave the rest to the player
  const [trip] = state.trips;
  if (trip) {
    const isOutbound = trip.phase === 'Outbound';
    return waitFor(isOutbound ? '팀이 가는 중입니다' : '팀이 돌아오는 중입니다', trip.sols);
  }
  if (vehicle.readyIn && !place.walk && place.ring > 2)
    return waitFor(`${vehicle.name} 정비 중`, vehicle.readyIn);
  if (amountOf(state, 'Fuel') < place.fuel) return waitFor('다음 이동을 위한 연료 생산 중');
  return { text, do: `open|map|${place.id}` };
}

export function gatherMaterials(state, missing, purpose) {
  const store = resource(state, 'Materials');
  // no amount of driving fixes a store too small to hold the price
  if (missing + store.amount > store.cap && purpose !== 'Storage')
    return buildStep(state, '자재를 더 보관할 저장고 건설', '자재를 더 보관할 저장고 건설');
  const text = `자재 ${Math.ceil(missing)} 확보`;
  return driveTo(state, nearestMaterials(state), text) || waitFor(`${purpose}용 자재를 기다리는 중`);
}

/** Pay for something, or go and find what is missing. */
export function afford(state, cost, purpose, step) {
  const available = budget(state);
  return available >= cost ? step : gatherMaterials(state, cost - available, purpose);
}

/** Heavy things need stone too, and that only comes from a quarry. */
function quarryFirst(state, stone) {
  if (hasStone(state, stone)) return null;
  return buildingsOf(state, 'Quarry').length
    ? waitFor('석재 캐는 중')
    : buildStep(state, 'Quarry', '석재용 채석장 파기');
}

export function buildStep(state, kind, text) {
  const project = state.projects.find((p) => p.kind === kind && p.job !== 'Upgrade');
  if (project && nobodyBuilds(state)) return { text: '작업장에 사람을 넣으세요', do: 'staff|3' };
  if (project) return waitFor(`건설 중: ${project.name}`, project.sols);
  const { cost, name, stone } = blueprint(state, kind);
  const purpose = kind === 'StorageDepot' ? '저장고' : name;
  const step = { text, do: `open|build|${kind}1` };
  return quarryFirst(state, stone) || afford(state, cost, purpose, step);
}

export function upgradeStep(state, kind, text) {
  const building = state.modules.find((m) => m.kind === kind && m.next);
  if (!building) return null;
  const project = state.projects.find((p) => p.id === building.id);
  if (project) return waitFor(`업그레이드 중: ${building.name}`, project.sols);
  const step = { text, do: `open|module|${building.id}` };
  return quarryFirst(state, building.nextStone) || afford(state, building.nextCost, '업그레이드', step);
}
