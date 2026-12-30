// Everything the screens say about people.

/** Standing orders, by the number the rules give them. */
export const ORDER = { stay: 0, auto: 1, repairs: 2, workshop: 3, outpost: 4, guard: 7 };

/** Skills, by the number the rules give them. */
export const SKILL = { building: 0, farming: 1, scouting: 2, combat: 3, spying: 4 };

export const TOP_LEVEL = 5;

/** Name and icon, in the order the rules number them. */
export const SKILLS = [
  ['건설', 'wrench'],
  ['농사', 'Food'],
  ['정찰', 'map'],
  ['전투', 'aim'],
  ['첩보', 'eye'],
];

/** What somebody in security can be taught, by the number the rules use: key, name, what it does. */
export const TALENTS = [
  ['Tracking', '추적', '숨은 무법자 야영지를 찾아냅니다'],
  ['Evasion', '회피', '발각되면 빠져나갑니다'],
  ['Surveillance', '감시', '방문할 때 두 배로 배웁니다'],
  ['ElectronicWarfare', '전자전', '포탑을 눈멀게 합니다. 아무도 당신 로봇을 해킹할 수 없습니다'],
  ['JiuJitsu', '근접 전투', '사람을 사로잡고 덜 다칩니다'],
];
export const MOST_TALENTS = 3;

/** Which skill a building asks for. Building, when it is not listed. */
export const SKILL_FOR_BUILDING = { Greenhouse: 1, Workshop: 0 };

/** Weapon and armour together, worst first. */
export const GEAR_NAMES = [
  '기본 소총과 슈트',
  '조준경 소총, 가슴 장갑',
  '중소총, 전신 장갑',
  '어깨 기관포, 동력 프레임',
];

/** The same for a robot, which starts with nothing. */
export const ROBOT_GEAR_NAMES = [
  '무기 없음, 맨 몸체',
  '소총, 금장 갑옷',
  '중소총, 전신 금장 갑옷',
  '팔 기관포, 레이저 눈, 올 블랙',
];
