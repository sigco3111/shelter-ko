// Things that cannot wait: people in danger, bases gone quiet, and broken machines.
import { ORDER } from '../../content/people.js';
import { canLeave, gangById, rivalById } from '../colony.js';
import { sols } from '../format.js';
import { canSetOut, canTravel, nearestMaterials } from './context.js';

const REPAIR_COST = 8;

function decidePrisoner({ state }) {
  if (!state.prisoner) return null;
  return { text: '포로가 있습니다', sub: '어떻게 할지 정하세요', do: 'open|prisoner' };
}

const helpIsOnTheWay = (state, siteId) => state.missions.some((m) => m.rival === siteId);

function retakeBase({ state, isMuted }) {
  const isLost = (o) => o.heldBy && !helpIsOnTheWay(state, o.site) && !isMuted(`lost:${o.site}`);
  const lost = state.outposts.find(isLost);
  if (!lost || state.crew.filter(canLeave).length < 2) return null;
  return {
    text: `${lost.name} 되찾기`,
    sub: `${lost.heldBy}이(가) 점령 중`,
    opt: `lost:${lost.site}`,
    do: `open|map|${lost.site}`,
    bad: true,
  };
}

function lookAtQuietBase({ state, power, isCalm }) {
  const { drones, outposts } = state;
  const isUnseen = (o) =>
    o.silent && o.raiders == null && drones.out[o.site] == null && !helpIsOnTheWay(state, o.site);
  const quiet = outposts.find(isUnseen);
  if (!quiet || !drones.ready || power < drones.power || !isCalm) return null;
  return {
    text: '기지 하나가 조용해졌습니다',
    sub: '드론을 보내 살펴보기',
    do: `open|map|${quiet.site}`,
    bad: true,
  };
}

function helpNeighbour({ state, fuel }) {
  const caller = state.rivals.find((r) => r.distress != null);
  if (!caller || helpIsOnTheWay(state, caller.id) || state.drones.out[caller.id] != null) return null;
  const guardCanGo =
    fuel >= Math.max(state.helpFuel, state.missionFuel) &&
    state.crew.some((c) => c.order === ORDER.guard && canLeave(c) && !c.infirm);
  if (!state.drones.ready && !guardCanGo) return null;
  return {
    text: `${caller.name}이(가) 도움을 청합니다`,
    sub: `${rivalById(state, caller.attacker)?.name || '누군가'}이(가) 공격합니다. ${sols(caller.distress)} 남음`,
    do: `open|map|${caller.id}`,
    bad: true,
  };
}

function freeCaptive({ state, materials, agent }) {
  const captive = state.crew.find((c) => c.heldBy);
  const captor = captive && (rivalById(state, captive.heldBy) || gangById(state, captive.heldBy));
  if (!captor || helpIsOnTheWay(state, captor.id)) return null;
  const canPay = materials >= state.ransom;
  if (!canPay && !agent) return null;
  return {
    text: `${captive.name} 구출`,
    sub: canPay ? `자재 ${state.ransom}을(를) 요구합니다` : `${agent.name} 보내기`,
    do: `open|map|${captor.id}|attack`,
    bad: true,
  };
}

function findMaterials({ state, materials, brokenCount, basic }) {
  const cannotRepair = materials < 15 && brokenCount > 0;
  const isWaiting = basic.wait && materials < 45;
  if ((!cannotRepair && !isWaiting) || !canTravel(state)) return null;
  const place = nearestMaterials(state);
  if (!place || !canSetOut(state, place)) return null;
  return {
    text: brokenCount ? '수리할 자재 찾기' : '자재 더 찾기',
    sub: brokenCount ? `${brokenCount}개 고장` : '',
    do: `open|map|${place.id}`,
    bad: brokenCount > 2,
  };
}

/** Nothing else matters while these are down. */
function repairVitals({ state, materials }) {
  const broken = state.modules.find((m) => !m.ok && /LifeSupport|Workshop/.test(m.kind));
  if (!broken || materials < REPAIR_COST) return null;
  const isUnderWay = state.crew.some(
    (c) => (c.doing === 'Maintenance' || c.order === ORDER.repairs) && !c.infirm,
  );
  if (!isUnderWay) return { text: `수리: ${broken.name}`, do: 'staff|2', bad: true };
  return {
    text: `수리 중: ${broken.name}`,
    sub: '탭해서 시간을 앞당기세요',
    do: 'speed|4',
    wait: true,
  };
}

export const EMERGENCIES = [
  decidePrisoner,
  retakeBase,
  lookAtQuietBase,
  helpNeighbour,
  freeCaptive,
  findMaterials,
  repairVitals,
];
