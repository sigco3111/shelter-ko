// Windows that stop the game until somebody answers.
import { SKILLS } from '../content/people.js';
import { PLACE_PICTURES } from '../content/places.js';
import { listOf, siteName } from '../viewmodel/format.js';
import { itemPicture, turningItem } from './turntable.js';
import { $, amounts, each, esc, icon, primary, secondary, when } from './html.js';

const closeUp = (item) => `<div class="close-up rarity${item.rarity}">${turningItem(item)}</div>`;
const CARRY_ON = 'tripDone';

const paragraph = (text) => `<p>${esc(text)}</p>`;
const panel = (content, className = '') =>
  `<section class="trip"><div class="panel done ${className}">${content}</div></section>`;
const show = (html) => {
  $('#over').innerHTML = html;
};

export const isOverlayOpen = () => Boolean($('#over > *'));

export function clearOverlay() {
  $('#over')?.replaceChildren();
}

const skillOf = (level, index) => when(level, `<span>${SKILLS[index][0]} <b>${level}</b></span>`);

/** Somebody new: tapping the row opens everything about them. */
const newcomerRow = ({ id, name, from, levels }) =>
  `<button data-do="see|member|${id}"><b>${esc(name)}</b>${when(from, `<small>${esc(from || '')} 출신</small>`)}<div>${levels.map(skillOf).join('') || '<span>아직 훈련 없음</span>'}</div>${icon('right')}</button>`;

const haulCard = (item) =>
  `<div class="rarity${item.rarity}">${itemPicture(item)}<b>${esc(item.name)}</b></div>`;

/** Something the player must not miss. `action` and `dismiss` are { label, go }. */
export function showAlert(title, lines, { action, dismiss, item, items = [], people = [] } = {}) {
  const leave = { label: '계속', go: CARRY_ON, ...dismiss };
  const buttons = action
    ? primary(esc(action.label), action.go) + secondary(esc(leave.label), leave.go)
    : primary(esc(leave.label), leave.go);
  show(
    panel(
      `${item ? closeUp(item) : ''}<h2>${esc(title)}</h2>${each(lines.filter(Boolean), paragraph)}${when(items.length, `<div class="shelf haul">${each(items, haulCard)}</div>`)}${when(people.length, `<div class="newcomers">${each(people, newcomerRow)}</div>`)}${buttons}`,
    ),
  );
}

/** The mystery is solved, and the game simply goes on. */
export const showSignalFound = () =>
  showAlert(
    '신호를 찾았습니다',
    [
      '당신보다 먼저 비밀리에 이곳에 내린 우주비행사 세 명이 보낸 것이었습니다. 그들은 오래전에 죽었지만 무전은 계속 신호를 보냈습니다.',
      '수수께끼가 풀렸습니다. 콜로니는 계속됩니다.',
    ],
    { dismiss: { label: '계속하기', go: CARRY_ON } },
  );

export function showGameOver({ site, sol }) {
  show(
    panel(
      `<h2>콜로니를 잃었습니다</h2><p>${esc(siteName(site))} ${sol}솔에 조용해졌습니다.</p>${primary('다시 착륙', 'again')}`,
    ),
  );
}

function broughtBack({ haul, cargo, found, wasted, lost }) {
  if (Object.keys(haul).length) return `<div class="line big">${amounts(haul, '+')}</div>`;
  if (cargo || found.length || wasted) return '';
  return `<p>${lost ? '아무것도 없이' : '빈손으로'} 돌아왔습니다.</p>`;
}

/** They are back. What they brought, who got hurt, what they found. */
export function showHomecoming(trip, team, place, pictureOf) {
  const picture = PLACE_PICTURES[place?.kind];
  const broughtNothing = !Object.keys(trip.haul).length;
  const arrival = `${esc(listOf(team) || '팀')}이(가) 돌아왔습니다`;
  const canBuild = place?.outposts.length > 0;
  const buttons = canBuild
    ? primary('그곳에 짓기', `see|map|${place.id}`) + secondary('나중에', CARRY_ON)
    : primary('좋습니다', CARRY_ON);
  const content = [
    `<div class="spot">${when(picture, `<img src="${pictureOf(picture)}" alt="">`)}<h2>${trip.lost ? '일이 잘못됐습니다' : arrival}</h2></div>`,
    broughtBack(trip),
    each(trip.found, (find) => `<p class="last">${esc(find)}.</p>`),
    when(trip.hurt.length, `<p class="last bad">${esc(listOf(trip.hurt))}이(가) 다쳤습니다.</p>`),
    when(trip.wasted && broughtNothing, '<p class="sub">저장고가 가득 찼습니다.</p>'),
    buttons,
  ];
  show(panel(content.join(''), 'back'));
}
