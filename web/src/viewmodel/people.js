// People: what they are doing, where they are, and what can be asked of them.
import {
  GEAR_NAMES,
  MOST_TALENTS,
  ORDER,
  ROBOT_GEAR_NAMES,
  SKILL,
  SKILLS,
  TALENTS,
} from '../content/people.js';
import { personalityOf } from '../content/personalities.js';
import {
  amountOf,
  gangById,
  guards,
  hasWorking,
  missionOf,
  needsBeds,
  openPlacesIn,
  rivalById,
  standingRivals,
} from './colony.js';
import { asLabel, sols } from './format.js';
import { approvalCard } from './approval.js';
import { gunOffer, gunsLink } from './guns.js';
import { humanoidCard } from './humanoids.js';
import { isUnassigned } from './jobs.js';
import { missionsOnTheRoad } from './map-places.js';
import { inText } from './outposts.js';

const DUTY_NAMES = {
  Maintenance: '수리',
  Idle: '비번',
  Security: '순찰 중',
  Deployment: '이동 중',
  Mission: '임무 중',
  Captive: '포로로 잡힘',
  OutpostGuard: '전초기지 경비',
};
const VETERAN_LEVEL = 3;
const MOST_CANDIDATES = 12;

export function dutyOf(person) {
  if (person.infirm) return `${person.humanoid ? '수리 중' : '부상'}, ${sols(person.infirm)}`;
  if (person.humanoid && person.doing === 'Idle') return '충전 중';
  return DUTY_NAMES[person.doing] || person.doing;
}

/** The mine or other place away from home where somebody works. */
const workplaceOf = (state, person) =>
  person.doing === 'Outpost' && state.outposts.find((o) => o.staff.includes(person.name));

/** In words: "At the workshop", "Guarding the ice mine", "Away at Vostok". */
export function whereabouts(state, person) {
  const mission = missionOf(state, person.id);
  const prey = mission && gangById(state, mission.rival);
  if (prey) return `${prey.name} 추격 중`;
  if (mission) return `${rivalById(state, mission.rival)?.name || '전초기지'}에 파견 중`;
  const watched = person.watching && state.outposts.find((o) => o.id === person.watching);
  if (watched) return `${inText(watched)} 경비 중`;
  const mine = workplaceOf(state, person);
  if (mine) return `${inText(mine)}에서 작업 중`;
  const building = state.modules.find((m) => m.id === person.at);
  if (building) return `${building.name.toLowerCase()}에 있음`;
  return person.doing === 'Security' ? '순찰 중' : dutyOf(person);
}

/** Where to look for somebody: a place on the map (with a second best), or a building at home. */
export function findPerson(state, person) {
  const mission = missionOf(state, person.id);
  if (mission) {
    const index = missionsOnTheRoad(state).indexOf(mission);
    return { map: index >= 0 ? `out-${index}-${mission.rival}` : mission.rival, orElse: mission.rival };
  }
  const trip = state.trips.find((t) => t.ids.includes(person.id));
  if (trip) return { map: trip.site };
  if (person.heldBy) return { map: person.heldBy };
  const outpost = state.outposts.find(
    (o) => o.site && (o.staff.includes(person.name) || o.id === person.watching),
  );
  return outpost ? { map: outpost.site } : { building: person.at };
}

/** Who could join security, best first. */
export function securityCandidates(state) {
  const skill = SKILL.combat;
  return {
    order: ORDER.guard,
    skill,
    people: state.crew
      .filter((c) => c.free && !c.infirm && c.order !== ORDER.guard)
      .sort((a, b) => b.levels[skill] - a.levels[skill])
      .slice(0, MOST_CANDIDATES),
  };
}

const inSecurity = (person) => person.order === ORDER.guard;

/** Next to the card about robots, so they are easy to find. */
const robotsFirst = (a, b) => b.humanoid - a.humanoid;

/** Places at the base with nobody in them. */
export const openJobs = (state) => state.modules.reduce((sum, m) => sum + openPlacesIn(state, m), 0);

function headcount(state) {
  const jobs = openJobs(state);
  return [
    `${state.crew.length - state.humanoids.count}명`,
    needsBeds(state) && `${state.waiting - state.bunks}명이 침상을 기다리는 중`,
    jobs && `아무도 하지 않는 일자리 ${jobs}개`,
  ]
    .filter(Boolean)
    .join(', ');
}

export function crewScreen(state) {
  return {
    summary: headcount(state),
    approval: approvalCard(state),
    humanoids: humanoidCard(state),
    skills: SKILLS,
    people: state.crew
      .map((person) => ({
        ...person,
        humanoid: Boolean(person.humanoid),
        inSecurity: inSecurity(person),
        isUnassigned: isUnassigned(state, person),
        status: whereabouts(state, person),
      }))
      .sort((a, b) => b.isUnassigned - a.isUnassigned || robotsFirst(a, b)),
  };
}

const WELL_GUARDED = 0.75;

function safetyText(catchOdds) {
  if (catchOdds > WELL_GUARDED) return '경비가 삼엄함';
  if (catchOdds > 0.5) return '그럭저럭 안전함';
  return catchOdds > 0.25 ? '몰래 들어가기 쉬움' : '완전히 열려 있음';
}

export function securityScreen(state) {
  const onDuty = guards(state);
  return {
    safety: {
      text: safetyText(state.catchOdds),
      share: state.catchOdds,
      hint:
        state.catchOdds > WELL_GUARDED
          ? ''
          : '경비를 늘리거나 센서 기둥, 성벽을 세우면 몰래 들어가기 어려워집니다.',
    },
    prisoners: {
      count: state.locked.length,
      earns: state.locked.length * state.prisonerWork,
      what: state.prisonersDig.toLowerCase(),
    },
    mostGuards: state.mostGuards,
    guns: gunsLink(state),
    guards: onDuty.map((person) => ({
      ...person,
      status: `${person.levels[SKILL.combat] >= VETERAN_LEVEL ? '베테랑. ' : ''}${whereabouts(state, person)}`,
    })),
    candidates: onDuty.length < state.mostGuards ? securityCandidates(state) : null,
  };
}

/** Why a button is grey, when it is the price. */
const shortOf = (state, cost) => {
  const missing = Math.ceil(cost - amountOf(state, 'Materials'));
  return missing > 0 ? `자재가 ${missing} 더 필요합니다` : '';
};

/** Better gear: what is next, what it costs, and what is in the way. */
function gearOffer(state, person) {
  const tier = Math.min(person.weapon, person.armour);
  const names = person.humanoid ? ROBOT_GEAR_NAMES : GEAR_NAMES;
  if (tier >= state.kit.max)
    return { title: names[tier], note: '입고 있습니다. 더 좋은 것은 없습니다', isOwned: true };
  const cost = state.kit.cost[tier];
  const needsBarracks = tier > 0 && !hasWorking(state, 'Barracks');
  return {
    go: `kit|${person.id}|gear`,
    title: `더 좋은 장비, ${tier + 1}/${state.kit.max}`,
    note: [names[tier + 1], needsBarracks ? '병영이 필요합니다' : shortOf(state, cost)]
      .filter(Boolean)
      .join('. '),
    cost,
    disabled: needsBarracks || amountOf(state, 'Materials') < cost,
  };
}

/** Only for robots: they fly where others drive. */
function jetpackOffer(state, person) {
  if (!person.humanoid) return [];
  const cost = state.kit.jet;
  if (person.jet)
    return [
      {
        title: '제트팩',
        note: `먼 곳까지 날아갑니다. 이동마다 연료 ${state.kit.jetFuel}`,
        isOwned: true,
      },
    ];
  const needsBay = !state.testing && !hasWorking(state, 'RobotBay');
  return [
    {
      go: `kit|${person.id}|jet`,
      title: '제트팩',
      note: needsBay
        ? '로봇 격납고가 필요합니다'
        : shortOf(state, cost) || '로버 없이 먼 곳으로, 그리고 더 빨리 귀환',
      cost,
      disabled: needsBay || amountOf(state, 'Materials') < cost,
    },
  ];
}

/** What they could learn next, or why nobody can teach them now. Whoever knows three things has no room for more. */
function lessonOffers(state, person) {
  if (person.talents.length >= MOST_TALENTS) return [];
  return TALENTS.map(([key, title, does], index) => ({
    go: `kit|${person.id}|${key}`,
    title,
    note: does,
    cost: state.kit.train,
    disabled: Boolean(person.noLesson),
    index,
  })).filter(({ index }) => !person.talents.includes(index));
}

const talentsOf = (person) =>
  person.talents.map((index) => ({
    title: TALENTS[index][1],
    note: TALENTS[index][2],
  }));

/** Places of yours a guard could look after. */
function guardPosts(state, person) {
  if (!person.free && !person.watching) return [];
  const posts = state.outposts
    .filter((o) => o.site && o.slots && !o.silent && o.id !== person.watching)
    .map((o) => ({
      go: `sendGuard|${person.id}|${o.id}`,
      title: `${inText(o)} 지키기`,
      note: o.guards.length ? `지금 ${o.guards.length}명 있음` : '경비 없음',
      disabled: o.guards.length >= 2,
    }));
  const home = {
    go: `callHome|${person.id}`,
    title: '기지로 복귀',
    note: '기지에서 지키기',
  };
  const spot = {
    go: `pickOne|${person.id}|card`,
    title: '지점 경비',
    note: '그다음 땅을 탭하세요',
  };
  return person.watching ? [home, ...posts] : [spot, ...posts];
}

/** A robot nobody gave a job does everything, and drops its tools when raiders come. */
const ROBOT_ON_AUTO = {
  order: ORDER.auto,
  title: '무엇이든 조금씩',
  note: '일하고, 수리하고, 습격에서 싸웁니다',
};

const ASSIGNMENTS = [
  { order: ORDER.auto, title: '필요한 곳에', note: '가장 쓸모 있는 일을 고릅니다' },
  { order: ORDER.workshop, title: '작업장', note: '무엇이든 짓습니다' },
  { order: ORDER.repairs, title: '수리', note: '시설이 돌아가게 합니다' },
  { order: ORDER.outpost, title: '전초기지', note: '광산에서 일합니다' },
];

/** What anybody who fights can be given: better gear, and lessons in either skill. */
const improvements = (state, person) => [
  gearOffer(state, person),
  ...(inSecurity(person) ? gunOffer(state, person) : []),
  ...jetpackOffer(state, person),
];

function workerActions(state, person) {
  const isFull = guards(state).length >= state.mostGuards;
  const hasOutposts = state.outposts.some((o) => o.slots);
  const building = person.order === ORDER.stay && state.modules.find((m) => m.id === person.at);
  const fixedPost = { title: building?.name, note: '그곳에 머뭅니다', go: '', isCurrent: true };
  const everyJob = person.humanoid ? [ROBOT_ON_AUTO, ...ASSIGNMENTS.slice(1)] : ASSIGNMENTS;
  const assignments = everyJob
    .filter((job) => job.order !== ORDER.outpost || hasOutposts)
    .map((job) => ({ ...job, go: `order|${person.id}|${job.order}`, isCurrent: job.order === person.order }));
  const security = {
    go: `order|${person.id}|${ORDER.guard}`,
    title: '보안',
    note: isFull ? `지금 ${state.mostGuards}명, 최대치입니다` : '경비하고, 싸우고, 들키지 않고 일합니다',
    disabled: isFull,
  };
  return {
    assignments: [...(building ? [fixedPost] : []), ...assignments, security],
    training: person.humanoid ? improvements(state, person) : [],
  };
}

/** The neighbour somebody would most likely be sent to. */
function quietWorkOffer(state, person) {
  const rivals = standingRivals(state).filter((r) => r.treaty !== 'Allied');
  const worst = rivals.sort((a, b) => a.relation - b.relation)[0];
  if (!worst || !person.free) return [];
  return [
    {
      go: `open|map|${worst.id}|spy`,
      title: '이웃에게 가기',
      note: '정찰, 절도, 사보타주',
    },
  ];
}

const homeOffer = ({ id }, mine) => ({
  go: `bringHome|${id}`,
  title: '집으로 데려오기',
  note: mine.silent ? '아무도 닿을 수 없습니다. 먼저 도움을 보내세요' : '다시 기지에서 일합니다',
  disabled: mine.silent,
});

/** One person or robot: who they are, what they are doing, and only what makes sense for them. */
export function personScreen(state, id) {
  const person = state.crew.find((c) => c.id === id);
  if (!person) return null;
  const screen = {
    person,
    status: `${whereabouts(state, person)}. ${personalityOf(person).name}${person.from ? `, ${person.from} 출신` : ''}`,
    skills: SKILLS,
    inSecurity: inSecurity(person),
  };
  if (person.doing === 'Captive') return { ...screen, role: 'captive' };
  if (inSecurity(person))
    return {
      ...screen,
      role: 'security',
      posts: [...guardPosts(state, person), ...quietWorkOffer(state, person)],
      talents: talentsOf(person),
      lessons: lessonOffers(state, person),
      noLesson: asLabel(person.noLesson),
      training: improvements(state, person),
    };
  const mine = workplaceOf(state, person);
  // somebody at a mine can be given another job like anybody else
  const isBusy = (!person.free && !mine) || person.infirm;
  return {
    ...screen,
    role: 'worker',
    home: mine ? homeOffer(person, mine) : null,
    ...(isBusy ? {} : workerActions(state, person)),
  };
}
