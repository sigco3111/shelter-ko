// The card table: the credits you have, what everybody holds, and the buttons.
import { TABLE_LOSSES, TABLE_TALK, TABLE_WINS } from '../content/city.js';
import { $, each, icon, tag, when } from './html.js';

const purse = (credits) =>
  `<span class="purse">${tag('credits', Math.floor(credits).toLocaleString(), { kind: 'credits', label: '크레딧' })}</span>`;

/** Covers everything while the table is made ready, and takes the taps meant for nothing. */
export function coverUp() {
  $('#going')?.remove();
  const cover = Object.assign(document.createElement('div'), { id: 'going' });
  $('#over').after(cover);
  return () => {
    cover.classList.add('gone');
    setTimeout(() => cover.remove(), 350);
  };
}

function drawPurse(credits) {
  const holder = $('#citypurse');
  if (holder) holder.innerHTML = purse(credits);
}

// ------------------------------------------------------------- the table ---
const button = (go, label, { isMain = false, isOff = false } = {}) =>
  `<button data-do="${go}" class="${isMain ? 'main' : ''}" ${isOff ? 'disabled' : ''}>${label}</button>`;

const RESULTS = {
  Won: '이겼습니다',
  Blackjack: '블랙잭! 이겼습니다',
  Tie: '무승부. 건 것은 돌려받습니다',
  Lost: '졌습니다',
};

function outcome({ hands, dealer, paid, staked, insurance }) {
  const gained = paid - staked;
  if (hands.length > 1 || insurance) {
    if (!gained) return '본전입니다';
    return `${gained > 0 ? '이겼습니다' : '졌습니다'} ${Math.abs(gained)}`;
  }
  const [{ result, total }] = hands;
  const why = result === 'Lost' && total > 21 ? '너무 많습니다. ' : '';
  const isDealerOver = result === 'Won' && dealer.total > 21 ? '딜러가 넘었습니다. ' : '';
  return `${why}${isDealerOver}${RESULTS[result]}${gained ? ` ${Math.abs(gained)}` : ''}`;
}

function betting(table) {
  const { bets, credits, left } = table;
  const bet = (amount) => button(`bet|${amount}`, amount, { isOff: amount > credits || amount > left });
  const reason = left < bets[0] ? '오늘 밤은 이쯤이면 충분합니다' : '';
  const isBroke = credits < bets[0] ? '크레딧이 바닥났습니다' : '';
  const text = reason || isBroke || (table.phase === 'Betting' ? '베팅하세요' : '');
  return `${when(text, `<p>${text}</p>`)}<div class="bets">${each(bets, bet)}</div>`;
}

function moves({ canDouble, canSplit, hands, current, credits }) {
  const isPoor = credits < (hands[current]?.bet ?? 0);
  return `<div class="moves">${button('card|hit', '한 장 더', { isMain: true })}${button('card|stand', '스탠드', { isMain: true })}${when(canDouble, button('card|double', '더블', { isOff: isPoor }))}${when(canSplit, button('card|split', '스플릿', { isOff: isPoor }))}</div>`;
}

const insurance = ({ hands, credits }) =>
  `<p>딜러가 에이스를 보여줍니다. 블랙잭에 대비할까요?</p><div class="moves">${button('card|insure', `For ${hands[0].bet / 2}`, { isOff: credits < hands[0].bet / 2 })}${button('card|decline', '아니오', { isMain: true })}</div>`;

const PHASES = {
  Betting: betting,
  Insurance: insurance,
  Playing: moves,
  Over: (table) => `<p class="outcome">${outcome(table)}</p>${betting(table)}`,
};

const totalOf = ({ total, soft }) => (soft && total < 21 ? `${total - 10} or ${total}` : total);

function totals({ hands, dealer, phase, current }) {
  if (!dealer.cards.length) return '';
  const yours = hands
    .map((hand, i) =>
      hands.length > 1 && phase === 'Playing' && i === current ? `<u>${totalOf(hand)}</u>` : totalOf(hand),
    )
    .join(' 그리고 ');
  return `<span>나 <b>${yours}</b></span><span>딜러 <b>${dealer.total}</b></span>`;
}

export function openTableHud() {
  $('#over').innerHTML =
    `<section class="incity attable" id="incity"><div class="citybar"><b>카드 테이블</b><span id="citypurse"></span><button data-do="standUp" aria-label="테이블 떠나기">${icon('close')}</button></div><p class="said" id="said" hidden></p><div class="play" id="play"></div></section>`;
}

/** While cards are in the air there is nothing to press. */
export function drawTable(table, isBusy) {
  if (!$('#play')) return;
  $('#play').innerHTML =
    `<div class="totals">${isBusy ? '' : totals(table)}</div>${isBusy ? '<p>…</p>' : PHASES[table.phase](table)}`;
  $('#play').classList.toggle('busy', isBusy);
  if (!isBusy || table.phase !== 'Over') drawPurse(table.credits);
}

const anyOf = (list) => list[Math.floor(Math.random() * list.length)];

/** Somebody at the table says something now and then. */
export function chat({ guests, phase, watched, heard }, hasHeard) {
  const line = $('#said');
  if (!line) return;
  let text = '';
  if (watched) text = '딜러가 잠시 당신을 보다가 카드를 섞습니다.';
  else if (hasHeard) text = heard;
  else if (guests.length && Math.random() < 0.45) {
    const { name, kind, hand } = anyOf(guests);
    let words = TABLE_TALK[kind];
    if (phase === 'Over' && Math.random() < 0.6) words = hand.result === 'Lost' ? TABLE_LOSSES : TABLE_WINS;
    text = `${name}: “${anyOf(words)}”`;
  }
  line.hidden = !text;
  line.textContent = text;
}
