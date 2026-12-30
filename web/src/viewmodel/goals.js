import { beforeContact } from './colony.js';
import { supplyCard } from './humanoids.js';

const GOAL_NAMES = {
  power: '태양광 패널 짓기',
  water: '물 재순환기 짓기',
  food: '식량 기르기',
  site: '능선으로 가기',
  comms: '안테나 짓기',
  ice: '물 더 찾기',
  bay: '차량고 짓기',
  hopper: '호퍼 건조',
  robots: '두 번째 로봇 만들기',
  twelve: '사람과 로봇 12명 만들기',
  signal: '무전 신호를 보내는 주체 찾기',
};

/** What a name leaves out, for the goals still to be met. */
const GOAL_NOTES = {
  twelve: ({ crew }) => `12명 중 ${crew.length}명`,
  signal: () => '지도 멀리 있습니다. 호퍼로 날아가세요',
};

export function goalsScreen(state) {
  const next = state.objectives.find((goal) => !goal.met);
  const progress = (goal) => {
    if (goal.met) return 'met';
    return goal === next ? 'now' : '';
  };
  return {
    title: beforeContact(state) ? '지구 호출' : '콜로니 키우기',
    goals: state.objectives.map((goal) => ({
      name: GOAL_NAMES[goal.id] || goal.title,
      note: goal.met ? '' : GOAL_NOTES[goal.id]?.(state) || '',
      progress: progress(goal),
    })),
    supplies: supplyCard(state),
  };
}
