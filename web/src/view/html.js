// The small pieces of HTML every screen is made of.
import { ICON_PATHS, PLACE_GLYPHS, SIGN_PATHS } from '../content/icons.js';

export const $ = (selector, root = document) => root.querySelector(selector);

/** Makes any text safe to put inside HTML. */
export const esc = (text) => String(text ?? '').replace(/[&<>"']/g, (c) => `&#${c.charCodeAt(0)};`);

const drawing = (path) => `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="${path}"/></svg>`;

export const icon = (name) => drawing(ICON_PATHS[name]);

/** The solid signs on the main buttons. */
export const solidSign = (name) =>
  `<svg class="sign" viewBox="0 0 24 24" aria-hidden="true"><path d="${SIGN_PATHS[name]}"/></svg>`;

/** The sign on a map pin for this kind of place. */
export const placeIcon = (kind) => drawing(ICON_PATHS[PLACE_GLYPHS[kind]] || PLACE_GLYPHS[kind]);

export const each = (items, draw) => items.map(draw).join('');

export const when = (condition, html) => (condition ? html : '');

/** An amount of something. `kind` colours it. `label` says what it is, and without one an icon does. */
export function tag(iconName, text, { kind = '', label = '' } = {}) {
  return `<span class="res ${kind}">${label ? '' : icon(iconName)}${text}${label && `<em>${label}</em>`}</span>`;
}

/** Several amounts at once: { Water: 3, Power: 7 }. */
export const amounts = (bag, sign = '') =>
  each(Object.entries(bag), ([kind, value]) => tag(kind, `${sign}${value}`, { kind, label: kind }));

/** One of the big choices in a grid: a name, and a line of explanation. */
export function choice({ go, title, note, disabled = false, mood = '', isCurrent }) {
  const pressed = isCurrent == null ? '' : `aria-pressed="${isCurrent}"`;
  return `<button data-do="${go}" ${disabled ? 'disabled' : ''} ${pressed}><b>${title}</b>${note ? `<small class="${mood}">${note}</small>` : ''}</button>`;
}

export const choices = (list) => `<div class="outs">${each(list, choice)}</div>`;

/** The main button of a screen. */
export const primary = (label, go, disabled = false) =>
  `<button class="go" data-do="${go}" ${disabled ? 'disabled' : ''}>${label}</button>`;

export const secondary = (label, go) => `<button class="quiet" data-do="${go}">${label}</button>`;

/** A button that cannot be pressed, saying why. */
export const blocked = (reason) => `<button class="go" disabled>${reason}</button>`;

/** Tabs across a screen. `tabs` is a list of [value, label]. */
export function tabBar(action, tabs, current, className = 'tabs') {
  const tab = ([value, label]) =>
    `<button data-do="${action}|${value}" aria-pressed="${value === current}">${label}</button>`;
  return `<div class="${className}">${each(tabs, tab)}</div>`;
}

/** Something under way, with a bar from 0 to 1. */
export const progressRow = (name, status, share, action = '') =>
  `<div><b>${name}</b><span>${status}</span>${action}<i style="--f:${share}"></i></div>`;

/** Pay extra, and it is done in two sols. */
export const rushButton = ({ go, cost, disabled }) =>
  `<button class="rush" data-do="${go}" ${disabled ? 'disabled' : ''}>Rush it ${tag('Materials', cost, { kind: 'Materials' })}</button>`;

/** Trust, soldiers and the like, going up or down. */
export function changeChips(changes) {
  if (!changes?.length) return '';
  const isGood = ([what, by]) => by > 0 === (what === 'Trust' || what === '그곳의 분노');
  const chip = (change) => {
    const [what, by] = change;
    return `<i class="${isGood(change) ? 'up' : 'dn'}">${what} ${by > 0 ? '+' : '−'}${Math.abs(by)}</i>`;
  };
  return `<small class="fx">${each(changes, chip)}</small>`;
}
