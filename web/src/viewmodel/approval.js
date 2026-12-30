// What your people think of you.
const HAPPY = 75,
  UNHAPPY = 35;

const MOODS = {
  good: { short: '좋음', word: '대원들이 당신을 따릅니다', line: '더 빨리 일하고, 다른 이들도 그 소식을 듣습니다.' },
  fine: { short: '만족', word: '대원들이 만족합니다', line: '사치품을 나눠 기분을 풀어 주세요.' },
  bad: {
    short: '불만',
    word: '대원들이 불만입니다',
    line: '느리게 일하고, 누군가는 떠날 수 있습니다.',
  },
};

function moodOf(approval) {
  if (approval >= HAPPY) return 'good';
  return approval <= UNHAPPY ? 'bad' : 'fine';
}

export function approvalCard({ approval, complaints }) {
  const mood = moodOf(approval);
  const { short, word, line } = MOODS[mood];
  return { mood, short, word, line: complaints.length ? `${complaints[0]}.` : line, share: approval / 100 };
}
