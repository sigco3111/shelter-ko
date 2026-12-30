import { choices, each, esc, primary, secondary, tag, when } from '../html.js';
import { itemPicture, turningItem } from '../turntable.js';

const card = ({ item, go, title, note }) =>
  `<button data-do="${esc(go)}" class="rarity${item.rarity}">${itemPicture(item)}<b>${esc(title)}</b><small>${esc(note)}</small></button>`;
const shelf = (cards) => `<div class="shelf">${each(cards, card)}</div>`;

const closeUp = ({ item, name, kind, story }) =>
  `<div class="close-up rarity${item.rarity}">${turningItem(item)}</div>
    <h2>${esc(name)}</h2><p class="kind">${esc(kind)}</p><p>${esc(story)}</p>`;

const button = (action) => (action ? primary(esc(action.label), action.go, action.disabled) : '');
/** The main thing to do with it, and the other one. */
const footer = (main, other) => {
  const [first, second] = main ? [main, other] : [other, null];
  const extra = second ? secondary(esc(second.label), second.disabled ? '' : second.go) : '';
  return button(first) + extra + back('뒤로', 'showItem|');
};
const back = (label, go) => `<div class="under"><button data-do="${go}">${label}</button></div>`;
const answerLine = (answer) =>
  when(answer, `<p class="answer" role="status"><span>${esc(answer?.text ?? '')}</span></p>`);

/** Everything you own. */
export function collectionView(screen) {
  const { detail, offers = [], share, engrave, make, progress, awards, owned, makes } = screen;
  if (detail)
    return {
      title: '',
      body: closeUp(detail) + when(offers.length, choices(offers)),
      foot: footer(share || make, engrave),
    };
  return {
    title: `사치품<small>${progress}</small>`,
    body: [
      '<p>모으고, 대원들과 나누고, 팔거나, 알맞은 것으로 지도자를 사로잡으세요.</p>',
      when(
        awards,
        `<div class="line">${tag('medal', awards, { label: '훈장' })}</div>`,
      ),
      owned.length ? shelf(owned) : '<p class="hint">가진 것을 모두 나눠 주었습니다.</p>',
      `<h3>작업장에서 만들기</h3>${shelf(makes)}`,
    ].join(''),
  };
}

/** The wall of guns, or one of them. */
export function gunsView(screen) {
  const { detail, carriers = [], offers = [], engrave, takeBack, progress, wall, carried } = screen;
  if (detail)
    return {
      title: '',
      body: [
        closeUp(detail),
        `<p class="hint">${detail.about}.</p>`,
        when(carriers.length, choices(carriers)),
        when(offers.length, choices(offers)),
      ].join(''),
      foot: footer(takeBack || engrave),
    };
  return {
    title: `Guns<small>${progress}</small>`,
    body: [
      wall.length ? shelf(wall) : '<p class="hint">벽에 걸린 것이 없습니다. 좋은 총은 무법자들이 가지고 있습니다.</p>',
      when(carried.length, `<h3>대원들이 지닌 것</h3>${shelf(carried)}`),
    ].join(''),
  };
}

/** Giving to a colony, and what they would part with. `answer` is what came of the last thing you did. */
export function luxuriesView(screen, answer) {
  const { detail, taste, action, sell, swaps = [], name, owned, great, cellar, noLuxuries } = screen;
  if (detail)
    return {
      title: '',
      body:
        closeUp(detail) +
        when(taste, `<p class="hint">${taste}.</p>`) +
        when(swaps.length, `<h3>또는 가진 것과 교환</h3>${shelf(swaps)}`),
      foot: footer(action, sell),
    };
  return {
    title: '',
    body: [
      `<h2>사치품<small>${esc(name)}</small></h2>`,
      answerLine(answer),
      when(owned.length, `<h3>당신의 것</h3>${shelf(owned)}`),
      when(great.length, choices(great)),
      when(cellar.length, `<h3>그들이 가진 것</h3>${shelf(cellar)}`),
      when(cellar.length && noLuxuries, `<p class="hint">${noLuxuries}.</p>`),
    ].join(''),
    foot: back('뒤로', 'work|'),
  };
}
