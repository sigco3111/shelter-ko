// The windows of the city: founding it, looking after it, and doing business there.
import { amounts, choices, each, esc, primary, progressRow, secondary, tabBar, tag, when } from '../html.js';
import { itemPicture, turningItem } from '../turntable.js';

const SPOTS = [
  ['near', '바로 옆'],
  ['halfway', '중간 지점'],
];
const purse = (credits) =>
  `<div class="purse">${tag('credits', credits.toLocaleString(), { kind: 'credits', label: '크레딧' })}</div>`;
const button = ({ label, go, disabled, isQuiet }) =>
  isQuiet ? secondary(esc(label), go) : primary(esc(label), go, disabled);
const back = (go) => `<div class="under"><button data-do="${go}">뒤로</button></div>`;
const toCity = back('showPart|');

const itemCard = ({ item, go, title, note }) =>
  `<button data-do="${esc(go)}" class="rarity${item.rarity}">${itemPicture(item)}<b>${esc(title)}</b><small>${esc(note)}</small></button>`;
const shelf = (cards) => `<div class="shelf">${each(cards, itemCard)}</div>`;

const foundingView = ({ isPossible, share, shares, spot, spotNote, materials, stone, partners, action }) => ({
  title: '도시 건설',
  body: `<p>교역하는 콜로니들과 함께 짓습니다. 시장과 술집이 있고 자체 화폐가 있습니다.</p>${when(
    isPossible,
    `<h3>어디에?</h3>${tabBar('choose|spot', SPOTS, spot)}<p class="hint">${spotNote}</p>
    <h3>얼마만큼 당신 것입니까?</h3>${tabBar('choose|share', shares, share)}
    <p class="hint">모든 비용과 수입에서 그 지분만큼을 가집니다. ${esc(partners)}이(가) 나머지를 냅니다.</p>
    <div class="line big">${tag('Materials', materials, { kind: 'Materials', label: '자재' })}${tag('Stone', stone, { kind: 'Stone', label: '석재' })}</div>`,
  )}`,
  foot: button(action),
});

const offerRow = ({ go, title, text, cost, time, whyNot }) =>
  `<button class="offer" data-do="${go}" ${whyNot ? 'disabled' : ''}><span><b>${title}</b><small>${text}</small>${when(whyNot, `<small class="bad">${esc(whyNot)}</small>`)}</span><em>${tag('Materials', cost, { kind: 'Materials' })}<small>${time}</small></em></button>`;

const overviewView = (screen) => {
  const { name, people, yours, partners, credits, income, upkeep, isRunDown, work, doors, offers } = screen;
  return {
    title: `${esc(name)}<small>${people}</small>`,
    body: [
      purse(credits),
      when(isRunDown, '<p class="warn">불이 꺼졌습니다. 당신에게서 자재와 전력이 필요합니다.</p>'),
      when(
        work,
        `<div class="jobs">${work ? progressRow(work.name, `${work.left} 남음`, work.share) : ''}</div>`,
      ),
      when(doors.length, choices(doors)),
      when(offers.length, `<h3>그곳에 건설</h3><div class="offers">${each(offers, offerRow)}</div>`),
      '<h3>당신의 소유</h3>',
      `<p>${yours === 'all of it' ? '전부 당신 것입니다.' : `당신 몫: ${yours}. 나머지는 ${esc(partners)}의 것입니다.`}</p>`,
      when(
        doors.length,
        `<div class="line">${tag('credits', `+${income}`, { kind: 'credits', label: '매 솔' })}${amounts(upkeep, '−')}</div>`,
      ),
    ].join(''),
  };
};

const marketView = ({ credits, detail, wares, newIn, owned, loads }) => {
  if (detail)
    return {
      title: '',
      body: `<div class="close-up rarity${detail.item.rarity}">${turningItem(detail.item)}</div><h2>${esc(detail.name)}</h2><p class="kind">${esc(detail.kind)}</p><p>${esc(detail.story)}</p>`,
      foot: button(detail.action) + back('showItem|'),
    };
  return {
    title: '시장',
    body: [
      purse(credits),
      '<h3>판매 품목</h3>',
      wares.length ? shelf(wares) : '<p>다 팔렸습니다.</p>',
      `<p class="hint">${newIn}에 새 물건이 들어옵니다.</p>`,
      `<h3>저장고에서 판매</h3>${choices(loads)}`,
      when(owned.length, `<h3>가진 것 판매</h3>${shelf(owned)}`),
    ].join(''),
    foot: toCity,
  };
};

const robotRow = (pictureOf) => (robot) =>
  `<button class="clunker" data-do="showItem|${robot.id}"><img src="${pictureOf(robot.clunker)}" alt=""><span><b>${esc(robot.title)}</b><small>${robot.job}. ${robot.what}</small></span><em>${esc(robot.note)}</em></button>`;

const yardView = ({ title, credits, robots, empty, hint }, pictureOf) => ({
  title,
  body: [
    credits == null ? '' : purse(credits),
    robots.length ? `<div class="clunkers">${each(robots, robotRow(pictureOf))}</div>` : `<p>${empty}</p>`,
    when(hint, `<p class="hint">${hint}</p>`),
  ].join(''),
  foot: toCity,
});

const clunkerView = ({ clunker, title, job, what, past, judged, status, actions }, pictureOf) => ({
  title: '',
  body: `<div class="close-up portrait"><img src="${pictureOf(clunker)}" alt=""></div><h2>${esc(title)}</h2><p class="kind">${job}. ${what}</p><p>${past}</p><p class="hint">${judged}.</p>${when(status, `<p><b>${status}</b></p>`)}`,
  foot: each(actions, button) + back('showItem|'),
});

const barView = ({ credits, heard, rumour, recruit }) => ({
  title: '술집',
  body: [
    purse(credits),
    when(heard, `<p class="answer" role="status"><span>${esc(heard)}.</span></p>`),
    choices(recruit ? [rumour, recruit] : [rumour]),
  ].join(''),
  foot: primary('카드 테이블에 앉기', 'sitDown') + toCity,
});

const VIEWS = {
  founding: foundingView,
  overview: overviewView,
  market: marketView,
  yard: yardView,
  clunker: clunkerView,
  bar: barView,
};

/** `pictureOf` answers with a picture of an old robot. */
export const cityView = (screen, pictureOf) => VIEWS[screen.kind](screen, pictureOf);
