import { attackerView } from './siege.js';
import { sols } from '../../viewmodel/format.js';
import { changeChips, choices, each, esc, primary, tabBar, tag, when } from '../html.js';
import { candidatesView, rivalTabsView, teamView } from './shared.js';

const PARTS = [
  ['about', '정보'],
  ['talk', '대화'],
  ['spy', '첩보'],
  ['attack', '공격'],
];

function aboutView({ facts, advice }) {
  const fact = ({ label, value }) =>
    `<div class="${value == null ? 'dim' : ''}"><span>${label}</span><b>${value ?? '?'}</b></div>`;
  return `<div class="facts">${each(facts, fact)}</div><p class="hint">${advice}</p>`;
}

function favoursView({ choices: list, owed }) {
  const debt = `<p class="hint">그들에게 빚이 있습니다. 요청한 것을 보내거나 선물을 주세요.</p>`;
  return `<h3>호의 요청</h3>${choices(list)}${when(owed, debt)}`;
}

const talkView = ({ intro, choices: list, hint, favours }) =>
  when(intro, `<p>${intro}</p>`) +
  choices(list) +
  when(hint, `<p class="hint">${hint}</p>`) +
  (favours ? favoursView(favours) : '');

function spyPartView({ drone, pilot, jobs, backIn, candidates, hasTreaty }) {
  const back = when(backIn != null, ` 누군가 ${sols(backIn ?? 0)} 뒤 돌아옵니다.`);
  const ours = jobs.length
    ? `<h3>한 사람 파견</h3>${choices(jobs)}`
    : `<p class="hint">보안에 여유가 없습니다.${back}</p>`;
  return [
    drone ? choices([drone, pilot].filter(Boolean)) : '',
    candidates ? candidatesView(candidates, '보안에 아무도 없습니다. 누군가 고르세요') : ours,
    when(hasTreaty, '<p class="hint">붙잡히면 그들이 당신을 덜 신뢰합니다.</p>'),
  ].join('');
}

function attackView({ captiveName, rescue, attack, war }) {
  const captive = when(captiveName, `<h3>${esc(captiveName)}을(를) 붙잡고 있습니다</h3>${choices(rescue)}`);
  return captive + choices([attack, ...war]);
}

const PART_VIEWS = { about: aboutView, talk: talkView, spy: spyPartView, attack: attackView };

function standingView({ mood, isAtWar, warning, trust, revoltLeft }) {
  return `<div class="stand"><b class="${isAtWar ? 'bad' : ''}">${mood}</b>${when(warning, `<span class="bad">${warning}</span>`)}</div>
    <div class="trust" role="img" aria-label="신뢰 ${trust}" style="--f:${(trust + 100) / 200}"></div>
    ${when(revoltLeft, `<p class="last even">거리에서 반란. ${sols(revoltLeft)} 뒤 진정.</p>`)}`;
}

const answerView = ({ text, changes }) =>
  `<p class="answer" role="status"><span>${esc(text)}${changeChips(changes)}</span></p>`;

const distressView = ({ solsLeft, attacker, choices: list }) =>
  `<p class="last bad">공격받는 중. ${sols(solsLeft)} 안에 지원해야 합니다.</p>${attackerView(attacker)}${choices(list)}`;

/** `answer` is what they said to the last thing you did, in the window where you did it. */
export function rivalView(rival, answer) {
  return {
    title: '',
    body: [
      rivalTabsView(rival.tabs, 'site'),
      standingView(rival),
      tabBar('showPart', PARTS, rival.part, 'parts'),
      answer ? answerView(answer) : '',
      rival.distress ? distressView(rival.distress) : '',
      PART_VIEWS[rival.part](rival.content),
    ].join(''),
  };
}

const BACK = '<button data-do="work|">뒤로</button>';

export const warView = ({ rivalId, rivalName, name, about, costs }) => ({
  title: '',
  body: `<h2>${name}<small>${esc(rivalName)}</small></h2><p>${about}</p>${each(costs, (cost) => `<p>${esc(cost)}</p>`)}`,
  foot: `${primary(name, `declareWar|${rivalId}`)}<div class="under">${BACK}</div>`,
});

export function missionView(mission) {
  const {
    rivalId,
    rivalName,
    kind,
    name,
    about,
    isForTeam,
    people,
    most,
    candidates,
    odds,
    risk,
    fuel,
    send,
  } = mission;
  const top = `<h2>${name}<small>${esc(rivalName)}</small></h2><p>${about}</p>`;
  if (candidates)
    return {
      title: '',
      body: top + candidatesView(candidates, '보안에 아무도 없습니다. 누군가 고르세요'),
      foot: `<div class="under">${BACK}</div>`,
    };
  return {
    title: '',
    body: [
      top,
      when(!isForTeam, '<h3>누가 갈까요?</h3>'),
      teamView(people, isForTeam ? 'toggle' : 'sendOne', most),
      `<div class="chance"><b class="${odds.mood}">${odds.text}</b><p>${risk}</p></div>`,
      when(isForTeam, '<p class="hint">보낸 사람은 공격받을 때 여기 없습니다.</p>'),
    ].join(''),
    foot: `${primary(esc(send.label), `mission|${rivalId}|${kind}`, send.disabled)}<div class="under">${tag('Fuel', fuel, { kind: 'Fuel', label: '연료' })}${BACK}</div>`,
  };
}
