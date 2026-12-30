// The two lists over the map: places to go, and places that are yours.
import { wholeNumber } from '../../viewmodel/format.js';
import { each, esc, placeIcon, tag, when } from '../html.js';

function destinationRow({ id, kind, title, name, status, fuel, isWalk }) {
  const right = status || (isWalk ? '도보' : tag('Fuel', wholeNumber(fuel), { kind: 'Fuel' }));
  return `<button class="place ${kind}" data-do="site|${id}"><i>${placeIcon(kind)}</i><span><b>${title}</b><small>${esc(name)}</small></span><em>${right}</em></button>`;
}

export function destinationsView({ groups, tooFar }) {
  const group = ({ title, places }) => `<h3>${title}</h3>${each(places, destinationRow)}`;
  const list = groups.length ? each(groups, group) : '<p>지금은 닿는 곳이 없습니다.</p>';
  const more = `<p class="hint">${tooFar} 곳은 지금은 너무 멉니다.</p>`;
  return { title: '', body: list + when(tooFar, more) };
}

export function ownPlacesView(places) {
  const product = ({ kind, amount }) => tag(kind, `${amount < 0 ? '−' : '+'}${Math.abs(amount)}`, { kind });
  const row = ({ go, name, makes, status, isBad }) =>
    `<button class="place Own" data-do="${go}"><span><b>${esc(name)}</b><small class="${isBad ? 'bad' : ''}">${esc(status)}</small></span><em>${each(makes, product)}</em></button>`;
  const nothing = '<p>아직 없습니다. 얼음이나 광석을 찾은 곳에 광산을 지으세요.</p>';
  return { title: '', body: each(places, row) || nothing };
}
