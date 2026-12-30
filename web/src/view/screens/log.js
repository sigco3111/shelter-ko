import { LOG_PAGES } from '../../content/events.js';
import { changeChips, each, esc, icon, tabBar } from '../html.js';

function entryView(entry) {
  const heading = entry.startsSol ? `<li class="sol">${entry.sol}솔</li>` : '';
  const content = `<span>${esc(entry.text)}${changeChips(entry.fx)}</span>`;
  const row = entry.go
    ? `<button data-do="${entry.go}">${content}${icon('right')}</button>`
    : `<div>${content}</div>`;
  return `${heading}<li class="${entry.kind} ${entry.tone}${entry.isNew ? ' fresh' : ''}">${row}</li>`;
}

export function logView({ entries, page }) {
  const list = entries.length ? `<ol class="events">${each(entries, entryView)}</ol>` : '<p>아직 없습니다.</p>';
  return { title: '무슨 일이 있었나', body: tabBar('logPage', LOG_PAGES, page, 'tabs small') + list };
}
