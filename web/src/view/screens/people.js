import { SKILL, SKILLS } from '../../content/people.js';
import { choices, each, esc, icon, primary, secondary, tabBar, tag, when } from '../html.js';
import { infoCard } from './cards.js';
import { candidatesView } from './shared.js';

export const PEOPLE_TABS = [
  ['', '대원'],
  ['guard', '보안'],
];

function skillMeters(person, skills) {
  const meter = ([name, iconName], index) =>
    `<span class="${person.levels[index] ? '' : 'none'}" aria-label="${name} ${person.levels[index]}" title="${name}">${icon(iconName)}<b>${person.levels[index]}</b><i style="--f:${person.toNext[index]}"></i></span>`;
  return `<div class="fields">${skills.map(meter).join('')}</div>`;
}

/** What matters for security: how well they fight, and how well they stay out of sight. */
function securitySkills(person) {
  const meter = (skill) =>
    `<span title="${SKILLS[skill][0]}">${icon(SKILLS[skill][1])}<b>${person.levels[skill]}</b><i style="--f:${person.toNext[skill]}"></i></span>`;
  return `<div class="fields two">${meter(SKILL.combat)}${meter(SKILL.spying)}</div>`;
}

const badge = (label) => `<em class="role">${label}</em>`;

const badges = ({ humanoid }, inSecurity) =>
  when(humanoid, badge('로봇')) + when(inSecurity, badge('보안'));

/** A person in a list: the whole row opens everything about them. */
const personRow = (person) =>
  `<button class="person${person.infirm ? ' hurt' : ''}" data-do="open|member|${person.id}">
    <span class="who"><b>${esc(person.name)}${badges(person, person.inSecurity)}${when(person.isUnassigned, '<em class="role free">미배치</em>')}</b><small>${esc(person.isUnassigned ? '다음 솔부터 일합니다' : person.status)}</small></span>${icon('right')}
    ${skillMeters(person, SKILLS)}</button>`;

const approvalView = ({ word, mood, line, share }) =>
  `<div class="approval ${mood}"><div><b>${word}</b><p>${esc(line)}</p><i style="--f:${share}"></i></div></div>`;

export function crewView({ summary, approval, humanoids, skills, people }) {
  const key = each(skills, ([name, iconName]) => `<span>${icon(iconName)}${name}</span>`);
  return {
    title: `Crew<small>${summary}</small>`,
    body: `${tabBar('crewTab', PEOPLE_TABS, '')}${approvalView(approval)}${infoCard(humanoids, 'robot')}<div class="key">${key}</div>${each(people, personRow)}`,
  };
}

const securityRow = (person) =>
  `<div class="person${person.infirm ? ' hurt' : ''}"><button class="who" data-do="open|member|${person.id}"><b>${esc(person.name)}</b>${when(person.humanoid, `<p>${badge('로봇')}</p>`)}<p>${esc(person.status)}</p></button>${standDownButton(person)}${securitySkills(person)}</div>`;

const standDownButton = ({ id, doing }) =>
  `<button class="off" data-do="standDown|${id}" ${doing === 'Captive' ? 'disabled' : ''}>근무 해제</button>`;

const prisonersView = ({ count, earns, what }) =>
  `<div class="ship"><div><b>포로 ${count}명</b><p>매 솔 ${what} +${earns}</p></div></div>`;

export function securityView(security) {
  const { safety, prisoners, mostGuards, guards, candidates, guns } = security;
  const guardList = each(guards, securityRow);
  return {
    title: '대원',
    body: `${tabBar('crewTab', PEOPLE_TABS, 'guard')}
      <div class="safe"><b>${safety.text}</b><i style="--f:${safety.share}"></i></div>
      ${when(safety.hint, `<p class="hint">${safety.hint}</p>`)}
      ${when(prisoners.count, prisonersView(prisoners))}
      <h3>보안 ${guards.length}/${mostGuards}</h3>${guardList || '<p class="hint">아직 없습니다.</p>'}
      ${choices([guns])}
      ${candidates ? candidatesView(candidates, '사람 추가') : ''}`,
  };
}

/** Something to buy for a person, with its price. */
const offer = ({ go, title, note, cost, disabled, isOwned }) =>
  isOwned
    ? `<p class="line owned"><b>${title}</b> ${note}</p>`
    : `<button data-do="${go || ''}" ${disabled ? 'disabled' : ''}><b>${title}</b><small>${note}</small>${cost ? tag('Materials', cost, { kind: 'Materials' }) : ''}</button>`;

const offers = (heading, list, why = '') =>
  `<h3>${heading}</h3>${when(why, `<p class="warn">${why}</p>`)}<div class="outs">${each(list, offer)}</div>`;

const talentView = ({ title, note }) => `<p class="line"><b>${title}</b> ${note}</p>`;

const ACTIONS_BY_ROLE = {
  captive: () => '<p>붙잡혀 있습니다. 보안팀이 구해낼 수 있습니다.</p>',
  security: ({ posts, training, talents, lessons, noLesson }) =>
    [
      when(posts.length, `<h3>보내기</h3>${choices(posts)}`),
      when(talents.length, `<h3>기술</h3>${each(talents, talentView)}`),
      offers('장비', training),
      when(lessons.length, offers(talents.length ? '더 가르치기' : '가르치기', lessons, noLesson)),
    ].join(''),
  worker: ({ home, assignments, training }) =>
    (home ? choices([home]) : '') +
    (assignments
      ? `<h3>배치</h3>${choices(assignments)}${when(training.length, offers('장비', training))}`
      : ''),
};

export function personView(screen) {
  if (!screen) return { title: '없어짐', body: '' };
  const { person, status, skills, role, inSecurity } = screen;
  const leaveSecurity = secondary('근무 해제', `standDown|${person.id}`);
  return {
    title: `${esc(person.name)}${badges(person, inSecurity)}<small>${esc(status)}</small>`,
    body: `${skillMeters(person, skills)}${ACTIONS_BY_ROLE[role](screen)}`,
    foot: `<div class="pair">${primary('찾기', `find|${person.id}`)}${when(role === 'security', leaveSecurity)}</div>`,
  };
}
