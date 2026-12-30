// A neighbour: how they feel, what they would trade, and what could be done to them.
import { CHARACTER_NAMES } from '../content/leaders.js';
import { DECLARE_WAR, MISSION, MISSION_TEXT, TEMPERS } from '../content/rivals.js';
import { SKILL } from '../content/people.js';
import { leaderName } from './leaders.js';
import { amountOf, canLeave, guards, bestAgent, rivalTabs } from './colony.js';
import { asLabel, capitalize, listOf, sols } from './format.js';
import { securityCandidates } from './people.js';
import { agentCandidates, oddsText, quietJobs, quietRisk } from './quiet-work.js';
import { targetText } from './targets.js';
import { attackerFacts } from './siege.js';
import { teamCandidates, withOneChanged } from './place.js';
import { DISLIKE, biddingText, friendlyChoices, hostileChoices, tradeHint } from './talks.js';

const WEAK_SPOT_INTEL = 3;
const GUARDS_FOR_ATTACK = 3;
const MOST_ATTACKERS = 6;
const MOST_HELPERS = 2;
const NOTICEABLE_GAIN = 0.03;

export function moodText(rival) {
  if (rival.grudge) return '당신을 증오합니다. 거래 불가';
  if (rival.war) return '당신과 전쟁 중';
  if (rival.treaty === 'Allied') return '당신의 동맹';
  if (rival.treaty === 'Peace') return `평화, ${sols(rival.peaceLeft)} 남음`;
  if (rival.relation < -30) return '당신을 증오함';
  if (rival.relation < DISLIKE) return '적대적';
  if (rival.trading) return '당신과 교역 중';
  return rival.relation < 18 ? '중립' : '우호적';
}

/** What another visit would be good for. */
function scoutingAdvice({ seenAgo }, foundWeakSpot, isKnown) {
  const age = seenAgo ? `${sols(seenAgo)} 전에 확인. ` : '';
  if (!isKnown) return '아직 아는 것이 없습니다. 정찰해서 알아내세요.';
  if (!foundWeakSpot) return `${age}정찰해서 더 알아보세요.`;
  return seenAgo ? `${age}다시 정찰해서 최신 정보로 갱신하세요.` : '최신 정보입니다.';
}

function factsAbout(rival) {
  const isStudied = rival.temper || rival.intel;
  const foundWeakSpot = rival.intel > WEAK_SPOT_INTEL;
  const facts = [
    { label: '사람', value: rival.people },
    { label: '병사', value: rival.strength },
    {
      label: '건물',
      value: rival.buildings?.map((b) => capitalize(b.toLowerCase())).join(', '),
    },
    { label: '그들의 기분', value: isStudied ? TEMPERS[rival.temper] : null },
    {
      label: leaderName(rival),
      value: foundWeakSpot ? CHARACTER_NAMES[rival.leader.character] : null,
    },
    { label: '약점', value: foundWeakSpot ? '찾았습니다. 모든 작전이 쉬워집니다' : null },
  ];
  const isKnown = facts.some(({ value }) => value != null);
  return { advice: scoutingAdvice(rival, foundWeakSpot, isKnown), facts: isKnown ? facts : [] };
}

/** Only the first sentence of a refusal: there is no room for more on a button. */
const firstSentence = (text) => (text || '').replace(/\. .*|\.$/, '');

function favours(rival) {
  if (rival.treaty !== 'Allied') return null;
  const refusal = (reason) => (rival.helpIn ? `${sols(rival.helpIn)} 뒤 다시 가능` : firstSentence(reason));
  const soldiers = rival.lent
    ? `${rival.lentMen}명이 ${sols(rival.lent)} 동안 여기 있음`
    : refusal(rival.noMen) || `그들의 병사 ${rival.men}명, 25솔`;
  return {
    owed: rival.owed,
    choices: [
      {
        go: `askHelp|${rival.id}|1`,
        title: '병사 빌리기',
        note: soldiers,
        disabled: Boolean(rival.noMen),
      },
      {
        go: `askHelp|${rival.id}|0`,
        title: '보급품 요청',
        note: refusal(rival.noGoods) || `${rival.helpWith.toLowerCase()}을(를) 보내 줄 것입니다`,
        disabled: Boolean(rival.noGoods),
      },
    ],
  };
}

const NO_DEALS =
  '그들은 당신을 증오하고 상대하려 하지 않습니다. 당신과 싸우는 데 충분히 손해를 봐야 말을 들을 것입니다.';

const talkPart = (state, rival) =>
  rival.grudge
    ? { choices: hostileChoices(rival), intro: NO_DEALS }
    : {
        choices: friendlyChoices(state, rival),
        intro: biddingText(rival),
        hint: tradeHint(rival),
        favours: favours(rival),
      };

function spyPart(state, rival, forecast) {
  const isStaffed = guards(state).length > 0;
  const nextBack = Math.min(...state.missions.map((m) => m.sols ?? Infinity));
  return {
    drone: state.drones.pads
      ? {
          go: `fly|${rival.id}`,
          title: '드론을 띄워 보내기',
          note: state.drones.ready ? '사람이 다칠 위험 없음' : '준비된 드론 없음',
          disabled: !state.drones.ready,
        }
      : null,
    pilot: state.drones.ready
      ? { go: `pilot|${rival.id}`, title: '직접 조종하기', note: '그들의 기지를 가까이서 봅니다' }
      : null,
    jobs: quietJobs(state, rival, forecast),
    backIn: Number.isFinite(nextBack) ? nextBack : null,
    candidates: isStaffed ? null : securityCandidates(state),
    hasTreaty: rival.treaty !== 'None',
  };
}

const isTheirFault = ({ fault }) => fault === 'they';

function attackPart(state, rival) {
  const captive = state.crew.find((c) => c.heldBy === rival.id);
  const count = guards(state).length;
  const isTooFew = count < GUARDS_FOR_ATTACK;
  return {
    captiveName: captive?.name,
    rescue: [
      {
        go: 'ransom',
        title: '지불',
        note: `${state.ransom} 자재`,
        disabled: amountOf(state, 'Materials') < state.ransom,
      },
      { go: `work|${MISSION.rescue}`, title: '구출대 파견', note: '한 사람 또는 팀' },
    ],
    war: rival.war
      ? []
      : [
          {
            go: `work|${DECLARE_WAR}`,
            title: MISSION_TEXT[DECLARE_WAR].name,
            note: isTheirFault(rival) ? '그들이 먼저 공격했습니다' : '다른 콜로니들이 좋아하지 않을 것입니다',
          },
        ],
    attack: {
      go: `work|${MISSION.attack}`,
      title: MISSION_TEXT[MISSION.attack].name,
      note: isTooFew
        ? `보안에 ${GUARDS_FOR_ATTACK}명이 필요합니다. 지금은 ${count}명입니다`
        : `당신 ${count}명 대 ${rival.strength ?? '?'}명`,
      disabled: isTooFew,
    },
  };
}

const PARTS = {
  about: (state, rival) => factsAbout(rival),
  talk: talkPart,
  spy: spyPart,
  attack: attackPart,
};

/** The part somebody most likely wants to see first. */
function likelyPart(state, rival) {
  if (rival.war || state.crew.some((c) => c.heldBy === rival.id)) return 'attack';
  return rival.relation < DISLIKE ? 'spy' : 'talk';
}

/** Why no drone can help them now, or nothing. */
function whyNoArmedDrone({ drones }) {
  if (!drones.pads) return '드론 패드가 필요합니다';
  if (!drones.armed) return '먼저 누군가에게 무기를 주세요';
  return drones.ready ? '' : '준비된 드론 없음';
}

/** Sent by itself, or flown by the player. */
function droneHelp(state, rival) {
  const refusal = whyNoArmedDrone(state);
  const isGrounded = Boolean(refusal);
  return [
    {
      go: `pilot|${rival.id}`,
      title: '드론을 직접 조종하세요',
      note: refusal || '기관포와 미사일 네 발. 그들의 건물을 조심하세요',
      disabled: isGrounded,
    },
    {
      go: `fly|${rival.id}`,
      title: '드론 보내기',
      note: refusal || '드론을 잃을 수 있습니다',
      disabled: isGrounded,
    },
  ];
}

const rescueCall = (state, rival) => ({
  solsLeft: rival.distress,
  attacker: attackerFacts(state, rival),
  choices: [
    {
      go: `visit|${rival.id}`,
      title: '드론에서 지켜보기',
      note: state.drones.ready ? '높이 있어 안전합니다' : '준비된 드론 없음',
      disabled: !state.drones.ready,
    },
    { go: `work|${MISSION.help}`, title: '보안팀 파견', note: '지상 또는 호퍼로' },
    ...droneHelp(state, rival),
  ],
});

export function rivalScreen(state, rival, requestedPart, forecast) {
  const part = requestedPart || likelyPart(state, rival);
  let warning = '';
  if (rival.war) warning = rival.raidIn != null ? `${sols(rival.raidIn)} 뒤 공격` : '공격할 작정입니다';
  return {
    id: rival.id,
    tabs: rivalTabs(state, rival.id),
    mood: moodText(rival),
    isAtWar: rival.war,
    warning,
    trust: rival.relation,
    revoltLeft: rival.revolt || 0,
    distress: rival.distress == null ? null : rescueCall(state, rival),
    part,
    content: PARTS[part](state, rival, forecast),
  };
}

/** What a war with them would cost, before it is declared. */
export function warScreen(rival) {
  const { id, name, treaty, trading } = rival;
  const lost = [trading && 'trade', treaty === 'Peace' && 'peace', treaty === 'Allied' && '당신의 동맹'];
  return {
    rivalId: id,
    rivalName: name,
    ...MISSION_TEXT[DECLARE_WAR],
    costs: [
      lost.some(Boolean) && `${name}와의 ${listOf(lost.filter(Boolean))}이(가) 끝납니다.`,
      isTheirFault(rival)
        ? '그들이 먼저 공격했으니 아무도 당신을 탓하지 않을 것입니다.'
        : '다른 콜로니들이 당신을 덜 신뢰하게 됩니다.',
    ].filter(Boolean),
  };
}

// ------------------------------------------------------------------ missions ---
const HOPPER = 2;
const isFight = (kind) => kind === MISSION.attack || kind === MISSION.help;
const isForTeam = (kind) => isFight(kind) || kind === MISSION.rescue;

/** Whoever goes when nobody has been picked yet. */
export function missionTeam(state, kind, chosen) {
  if (chosen) return chosen;
  if (!isFight(kind)) {
    const agent = bestAgent(state);
    return new Set(agent ? [agent.id] : []);
  }
  return new Set(
    guards(state)
      .filter(canLeave)
      .sort((a, b) => b.levels[SKILL.combat] - a.levels[SKILL.combat])
      .slice(0, kind === MISSION.attack ? MOST_ATTACKERS : MOST_HELPERS)
      .map((c) => c.id),
  );
}

function riskText(rival, kind, caught) {
  if (kind === MISSION.help) return '';
  if (kind !== MISSION.attack) return quietRisk(rival, kind, caught);
  return rival.war || isTheirFault(rival)
    ? '당신이 한 일인 걸 알게 될 것입니다.'
    : '전쟁 중이 아닙니다. 다른 콜로니들이 당신을 덜 신뢰하게 됩니다.';
}

/** Whether the hopper takes them, or why it does not. */
function hopperText({ vehicle }, kind, team) {
  if (kind !== MISSION.help || vehicle.tier < HOPPER) return '';
  if (vehicle.out || vehicle.readyIn) return '호퍼가 준비되지 않아 차로 갑니다.';
  return team.size > vehicle.seats
    ? `호퍼 정원은 ${vehicle.seats}명입니다. 그보다 많으면 차로 가야 합니다.`
    : '호퍼가 전투 지점 바로 옆에 내려 줍니다.';
}

function sendButton(state, kind, team, refusal) {
  if (refusal) {
    const nobodyFree = !guards(state).some(canLeave);
    return { label: nobodyFree ? '지금은 아무도 시간이 없습니다' : asLabel(refusal), disabled: true };
  }
  const names = state.crew.filter((c) => team.has(c.id)).map((c) => c.name);
  return { label: `${names.length > 3 ? `${names.length}명` : listOf(names)} 보내기`, disabled: false };
}

/** Whether taking somebody along, or leaving them, makes a difference. */
const gainForMission = (rival, kind, team, outlook, forecast) => (id) => {
  const changed = withOneChanged(team, id);
  if (!changed.size || !team.size) return [];
  const difference = Math.abs(outlook.odds - forecast(rival.id, kind, [...changed].join()).odds);
  return difference < NOTICEABLE_GAIN ? [] : ['도움'];
};

export function missionScreen(state, rival, { missionKind: kind, team, building }, forecastAny) {
  const forecast = (id, job, crew) => forecastAny(id, job, crew, building || '');
  const screen = {
    rivalId: rival.id,
    rivalName: rival.name,
    kind,
    ...MISSION_TEXT[kind],
    isForTeam: isForTeam(kind),
    ...(building && { name: `${building.toLowerCase()} 사보타주`, about: targetText(building) }),
  };
  if (!guards(state).length) return { ...screen, candidates: securityCandidates(state) };
  const outlook = forecast(rival.id, kind, [...team].join());
  const pickTeam = () =>
    teamCandidates(guards(state), {
      chosen: team,
      skill: isFight(kind) ? SKILL.combat : SKILL.spying,
      gainOf: gainForMission(rival, kind, team, outlook, forecast),
    });
  return {
    ...screen,
    people: isForTeam(kind) ? pickTeam() : agentCandidates(state, rival, kind, team, forecast),
    most: outlook.most,
    odds: oddsText(outlook.odds),
    risk: riskText(rival, kind, outlook.caught) || hopperText(state, kind, team),
    fuel: outlook.fuel,
    send: sendButton(state, kind, team, outlook.why),
  };
}
