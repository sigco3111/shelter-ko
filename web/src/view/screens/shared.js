// Pieces that more than one screen draws.
import { SKILLS } from '../../content/people.js';
import { each, esc, icon, when } from '../html.js';

/** The neighbours as tabs, with a dot that says how each stands towards you. */
export function rivalTabsView(tabs, action) {
  const tab = ({ id, name, stance, isCurrent }) =>
    `<button data-do="${action}|${id}" aria-pressed="${isCurrent}"><b>${esc(name)}</b><i class="${stance}"></i></button>`;
  return `<div class="tabs cols">${each(tabs, tab)}</div>`;
}

const robotMark = ({ humanoid }) => when(humanoid, ` 로봇`);

/** People to pick from for a role, one tap each. */
export function candidatesView({ order, skill, people }, heading = '') {
  const button = (person) =>
    `<button data-do="order|${person.id}|${order}"><b>${esc(person.name)}</b><small>${icon(SKILLS[skill][1])}${person.levels[skill]}${robotMark(person)}</small></button>`;
  return `${when(heading, `<h3>${heading}</h3>`)}<div class="team">${each(people, button)}</div>`;
}

/** People to take along: tap to add, tap again to leave them. */
export function teamView(candidates, action, most) {
  const card = ({ id, name, skill, level, isChosen, disabled, notes, mood = '' }) =>
    `<button data-do="${action}|${id}|${most}" aria-pressed="${isChosen}" ${disabled ? 'disabled' : ''}><b>${esc(name)}</b><small>${icon(SKILLS[skill][1])}${level}</small><em class="${mood}">${notes.join('<br>')}</em></button>`;
  return `<div class="team">${each(candidates, card)}</div>`;
}

/** Who looks after one of your places, and the button to change it. */
export function guardPostView(post) {
  if (!post) return '';
  const { outpostId, isGuarded, title, note, hasGuards, someoneIsFree } = post;
  const send = `<button data-do="ward|${outpostId}|1" ${someoneIsFree ? '' : 'disabled'}>${someoneIsFree ? '누군가 보내기' : '여유 인원 없음'}</button>`;
  let button = hasGuards ? send : '<button data-do="open|crew|guard">누군가 고르기</button>';
  if (isGuarded) button = `<button data-do="ward|${outpostId}|0">귀환</button>`;
  return `<div class="ward ${isGuarded ? 'on' : ''}"><span><b>${esc(title)}</b><small>${note}</small></span>${button}</div>`;
}
