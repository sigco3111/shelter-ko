// The next step towards the goal you are on.
import { hasBuilding } from '../colony.js';
import { BUILD_ROBOT_LABEL } from '../humanoids.js';
import { nearestPlace } from './context.js';
import { moreWater, pressingNeed, staffGreenhouse } from './needs.js';
import { afford, buildStep, driveTo, upgradeStep, waitFor } from './steps.js';

const buildOrWait = (state, kind, text, waiting) =>
  hasBuilding(state, kind) ? waitFor(waiting) : buildStep(state, kind, text);

function buildHopper(state) {
  const project = state.projects.find((p) => p.job === 'Vehicle');
  if (project) return waitFor(`건설 중: ${project.name}`, project.sols);
  const bay = state.modules.find((m) => m.kind === 'VehicleBay');
  const step = { text: '호퍼 건조', do: `open|module|${bay?.id}` };
  return afford(state, state.vehicle.nextCost, '호퍼', step);
}

/** One more robot: a bay to build it in, parts to build it from, and a charger to put it on. */
function anotherRobot(state) {
  const { why, nextPod, building, cost } = state.humanoids;
  if (!hasBuilding(state, 'RobotBay')) return buildStep(state, 'RobotBay', '로봇 격납고 건설');
  if (building) return waitFor('로봇 제작 중', state.projects.find((p) => p.job === 'Humanoid')?.sols);
  const step = { text: BUILD_ROBOT_LABEL, do: 'open|crew|everybody' };
  if (!why) return step;
  if (/charger/.test(why))
    return upgradeStep(state, 'RobotBay', '로봇 자리 늘리기') || waitFor('충전 자리가 모두 찼습니다');
  if (/materials/.test(why)) return afford(state, cost, '로봇', step);
  if (!/robot parts/.test(why)) return waitFor(why);
  const pod = nearestPlace(state, 'SupplyDrop');
  return driveTo(state, pod, '보급 포드 회수') || waitFor('지구가 로봇 부품을 보내는 중', nextPod);
}

function answerSignal(state) {
  const signal = state.map.find((m) => m.kind === 'Signal');
  if (signal?.reachable) return driveTo(state, signal, '신호에 응답');
  return upgradeStep(state, 'CommsArray', '안테나 업그레이드') || waitFor('신호를 듣는 중');
}

const GOAL_STEPS = {
  power: (state) => buildStep(state, 'Generator', '태양광 패널 짓기'),
  water: (state) =>
    buildOrWait(state, 'LifeSupport', '물 재순환기 짓기', '물 재순환기 수리 중'),
  food: (state) =>
    hasBuilding(state, 'Greenhouse')
      ? staffGreenhouse(state)
      : buildStep(state, 'Greenhouse', '온실 짓기'),
  site: (state) =>
    driveTo(state, nearestPlace(state, 'HighGround'), '능선으로 가기') ||
    waitFor('높은 곳을 찾는 중'),
  comms: (state) => buildOrWait(state, 'CommsArray', '안테나 짓기', '안테나 수리 중'),
  ice: moreWater,
  bay: (state) => buildStep(state, 'VehicleBay', '차량고 건설'),
  hopper: buildHopper,
  robots: anotherRobot,
  twelve: anotherRobot,
  signal: answerSignal,
};

const allGoalsMet = ({ settled }) => ({
  text: settled ? '화성은 당신 것입니다' : '계속 탐험하기',
  sub: settled ? '계속 건설하기' : '',
  do: 'open|map',
  wait: true,
});

/** What the colony itself needs next. The goals come after staying alive. */
export function basicStep(state) {
  const need = pressingNeed(state);
  if (need) return need;
  const goal = state.objectives.find((g) => !g.met);
  if (!goal) return allGoalsMet(state);
  const step = GOAL_STEPS[goal.id];
  return step ? step(state) : { text: goal.title, do: `open|${goal.screen || 'goals'}` };
}
