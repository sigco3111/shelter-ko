import { each, esc, icon, tabBar, when } from '../html.js';

const TABS = [
  ['', '모든 콜로니'],
  ['work', '누가 어디서 일하나'],
];

const staffRow = ({ go, name, note, count, isEmpty }) =>
  `<button class="jobrow${isEmpty ? ' empty' : ''}" data-do="${go}"><b>${esc(name)}</b><em>${count}</em><small>${esc(note)}</small>${icon('right')}</button>`;

const workRow = ({ go, name, where, share, percent, left }) =>
  `<button class="rising" data-do="${go}"><b>${esc(name)}</b><em>${percent}</em><small>${esc(where)}</small><small>${left}</small><i style="--f:${share}"></i></button>`;

const colonyCard = ({ go, name, note, trouble, buildings, building }) =>
  `<button class="colony" data-do="${go}"><b>${esc(name)}</b><small>${note}${when(building, ` · ${building} 건설 중`)}</small>${when(trouble, `<em>${trouble}</em>`)}${icon('right')}<span class="kinds">${each(buildings, (kind) => `<i>${esc(kind)}</i>`)}</span></button>`;

/** Places fill by themselves. The button is only for people who were put somewhere by hand. */
const staffingCard = ({ title, text, isShort, canFill }) =>
  `<div class="autofill${isShort ? ' short' : ''}"><p><b>${title}</b><small>${text}</small></p>${when(canFill, '<button data-do="fillPlaces">옮겨 가게 하기</button>')}</div>`;

const overviewView = ({ work, colonies, mines }) => `
  ${when(work.length, `<h3>건설 중</h3><div class="jobs-list">${each(work, workRow)}</div>`)}
  <h3>콜로니</h3><div class="jobs-list">${each(colonies, colonyCard)}</div>
  ${when(mines.length, `<h3>광산과 전초기지</h3><div class="jobs-list">${each(mines, staffRow)}</div>`)}`;

const staffView = ({ buildings, alone }) => `
  <div class="jobs-list">${each(buildings, staffRow)}</div>
  <h3>사람이 필요 없는 시설</h3><p class="hint">${esc(alone)}</p>`;

export const estateView = (screen) => ({
  title: '건물',
  body: `${tabBar('estateTab', TABS, screen.tab)}${staffingCard(screen.staffing)}${screen.tab === 'work' ? staffView(screen) : overviewView(screen)}`,
});
