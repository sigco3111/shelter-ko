import { choices, each, esc, primary, progressRow, tag, when } from '../html.js';
import { guardPostView } from './shared.js';

const buildingRow = ({ name, product, does, trouble }) =>
  `<li class="${trouble ? 'off' : ''}"><b>${esc(name)}</b>${product ? tag(product.kind, `+${product.amount}`, { kind: product.kind }) : ''}<small>${trouble || does}</small></li>`;

const homeButton = ({ id, name }) => `<button data-do="bringHome|${id}">${esc(name)} 귀환</button>`;

export function visitView(visit) {
  if (!visit) return { title: '없어짐', body: '<p>이제 여기에는 아무것도 없습니다.</p>' };
  const {
    name,
    text,
    makes,
    staff,
    needsStaff,
    isIdle,
    guardPost,
    nextSite,
    outpostId,
    oneMore,
    buildings,
    people,
    hasRail,
    offers,
    work,
  } = visit;
  const gain = oneMore.map(({ kind, amount }) => `+${amount} ${kind.toLowerCase()}`).join(', ');
  const product = ({ kind, amount }) =>
    tag(kind, `${amount < 0 ? '−' : '+'}${Math.abs(amount)} a sol`, { kind });
  return {
    title: esc(name),
    body: [
      `<p>${text}</p><div class="line">${each(makes, product)}${when(staff, `<span>${esc(staff)}</span>`)}${when(hasRail, '<span>철도</span>')}</div>`,
      when(isIdle, '<p class="bad">일하는 사람이 없어 아무것도 생산하지 못합니다.</p>'),
      when(people.length, `<div class="under">${each(people, homeButton)}</div>`),
      guardPostView(guardPost),
      work
        ? `<h3>건설 중</h3><div class="jobs">${progressRow(esc(work.name), work.left, work.share)}</div>`
        : '',
      when(offers.length, `<h3>여기 건설</h3>${choices(offers)}`),
      when(
        buildings,
        `<h3>여기 있는 것</h3><ul class="works">${each(buildings || [], buildingRow)}</ul>`,
      ),
    ].join(''),
    foot: [
      when(
        needsStaff,
        primary(
          `보내기: ${isIdle ? '일할 사람' : '한 명 더'}${gain && `: ${gain}`}`,
          `workAt|${outpostId}`,
        ),
      ),
      '<div class="under">',
      when(nextSite, `<button data-do="visit|${nextSite}">다음 장소</button>`),
      `<button data-do="recentre">기지로</button></div>`,
    ].join(''),
  };
}
