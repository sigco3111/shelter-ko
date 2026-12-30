// The robots: how many there are, what the next one needs, and when Earth sends more parts.
import { beforeContact, hasBuilding } from './colony.js';
import { sols } from './format.js';

export const BUILD_ROBOT_LABEL = '로봇 만들기';

function podLine(state) {
  if (beforeContact(state)) return '안테나를 완성하세요. 그러면 지구가 부품을 보냅니다.';
  return `지구의 다음 보급 포드가 ${sols(state.humanoids.nextPod)} 뒤 착륙합니다. 로봇 한 대 분량의 부품이 실려 있습니다.`;
}

/** What stands between you and one more robot: a line of text, and a button if there is something to press. */
function nextRobot(state) {
  const { why, cost, building } = state.humanoids;
  if (!hasBuilding(state, 'RobotBay')) {
    const isComing = state.projects.some((p) => p.kind === 'RobotBay');
    return isComing
      ? { line: '로봇 격납고를 짓는 중입니다.' }
      : {
          line: '로봇 격납고는 로봇을 더 만들고 충전합니다.',
          action: { label: '로봇 격납고', go: 'open|build|RobotBay1' },
        };
  }
  if (!why) return { action: { label: `${BUILD_ROBOT_LABEL}, 자재 ${cost}`, go: 'buildHumanoid' } };
  if (/robot parts/.test(why)) return { line: podLine(state) };
  if (/charger/.test(why)) return { line: building ? '한 대를 만드는 중입니다.' : '충전 자리가 모두 찼습니다.' };
  return { line: why };
}

/** The same card wherever somebody might look for it. */
export function humanoidCard(state) {
  const { count, chargers } = state.humanoids;
  const { line = '', action = null } = nextRobot(state);
  return { title: `로봇 ${count}/${chargers}`, line, action };
}

export function supplyCard(state) {
  if (beforeContact(state))
    return { title: '아직 지구가 당신을 듣지 못합니다', line: '안테나를 완성하면 보급품을 보내 옵니다.' };
  return {
    title: `보급 포드 ${sols(state.humanoids.nextPod)} 뒤`,
    line: '자재와 식량, 로봇 부품입니다. 착륙하면 가지러 가세요.',
  };
}
