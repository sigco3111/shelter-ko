// Getting on with a neighbour: a diplomat, their terms, regular trade, and what there is to sign next.
import { LUXURIES } from '../content/luxuries.js';
import { BIDDING_TEXT, LADDER, TRADE_HINTS } from '../content/rivals.js';
import { amountOf } from './colony.js';
import { asLabel, sols } from './format.js';
import { res } from '../ko.js';

/** Below this they do not like you. */
export const DISLIKE = -8;

const amountText = (amount, what) => `${res(what)} ${amount}`;

/** What they want, as the thing you would do about it. */
export function termsText({ give, giveAmount, get, getAmount }) {
  if (!getAmount) return `지불: ${amountText(giveAmount, give)}`;
  if (!giveAmount) return `받기: ${amountText(getAmount, get)}`;
  return `주기 ${amountText(giveAmount, give)}, 받기 ${amountText(getAmount, get)}`;
}

/** What meeting their terms is good for. */
export function termsOutcome({ war, fault, relation }) {
  if (war) return '전쟁을 끝냅니다';
  return fault || relation < DISLIKE ? '당신들 사이에서 정리됩니다' : '당신을 더 신뢰하게 됩니다';
}

function termsChoice(rival) {
  const { id, terms } = rival;
  return {
    go: `acceptTerms|${id}`,
    title: termsText(terms),
    note: terms.why ? asLabel(terms.why) : `${termsOutcome(rival)}. ${sols(terms.sols)} 남음`,
    disabled: Boolean(terms.why),
  };
}

const CHANCES = ['거절할 것입니다', '아마 거절할 것입니다', '동의할지도 모릅니다'];
const PURPOSES = { you: '값을 부를 것입니다', they: '그들이 한 일의 값을 요구합니다' };

function diplomatChoice({ noTalks, talks, fault, diplomat }) {
  return {
    go: 'pickWho|talks',
    title: '외교관 파견',
    note: asLabel(noTalks) || CHANCES[talks] || PURPOSES[fault] || `${diplomat}, 또는 당신이 고른 사람`,
    disabled: Boolean(noTalks),
  };
}

export const needsDiplomat = ({ trading, fault, war, relation }) =>
  !trading || Boolean(fault) || war || relation < DISLIKE;

function talksChoice(rival) {
  if (rival.terms) return [termsChoice(rival)];
  return needsDiplomat(rival) ? [diplomatChoice(rival)] : [];
}

function tradeChoices({ id, trading, offers, tradeIn }) {
  if (!trading) return [];
  const noteFor = (offer) => {
    if (tradeIn) return `다음 수송대 ${sols(tradeIn)} 뒤`;
    const isNeededAtHome = offer.why?.startsWith('당신 편');
    return `${amountText(offer.giveAmount, offer.give)} 주고${isNeededAtHome ? '. 대원들에게 필요한 물자입니다' : ''}`;
  };
  return offers.map((offer, index) => ({
    go: `trade|${id}|${index}`,
    title: `받기 ${amountText(offer.getAmount, offer.get)}`,
    note: noteFor(offer),
    disabled: Boolean(tradeIn || offer.why),
  }));
}

function ladderChoice({ id, step, stepWhy, stepCost }) {
  const next = LADDER[step];
  if (!next) return [];
  return [
    {
      go: `propose|${id}`,
      title: next.title,
      note:
        asLabel(stepWhy) || [next.note, stepCost && `자재 ${stepCost} 소모`].filter(Boolean).join('. '),
      disabled: Boolean(stepWhy),
    },
  ];
}

function needChoice(state, { id, need }) {
  if (!need) return [];
  return [
    {
      go: `sendNeed|${id}`,
      title: `${amountText(need.amount, need.what)} 보내기`,
      note: `그들이 요청했습니다. ${sols(need.sols)} 남음`,
      disabled: amountOf(state, need.what) < need.amount,
    },
  ];
}

function pleaChoice({ id, plea }) {
  if (!plea) return [];
  return [
    {
      go: `letThemJoin|${id}`,
      title: '합류시키기',
      note: `그들이 요청했습니다. ${sols(plea)} 남음`,
    },
  ];
}

const BID_NAMES = ['작은 제안', '적당한 제안', '후한 제안'];

/** They look for somebody to take them in: one offer, of three sizes. */
function bidChoices(state, { id, bidding }) {
  if (!bidding || bidding.yours) return [];
  return bidding.sizes.map((size, index) => ({
    go: `bid|${id}|${index}`,
    title: BID_NAMES[index],
    note: `자재 ${size}`,
    disabled: amountOf(state, 'Materials') < size,
  }));
}

/** How the bidding stands, in words. */
export function biddingText({ bidding }) {
  if (!bidding) return '';
  if (bidding.yours) return `자재 ${bidding.yours}을(를) 제안했습니다. ${sols(bidding.sols)} 뒤에 결정합니다.`;
  return `받아 줄 콜로니를 찾고 있습니다. ${sols(bidding.sols)} 남음. ${BIDDING_TEXT}`;
}

function priceNote(state, { price, sols: left }) {
  const { cap } = state.resources.find((r) => r.name === 'Materials');
  if (price > cap) return `자재 ${price}. 먼저 저장 공간을 늘려야 합니다`;
  return `자재 ${price}. ${sols(left)} 남음`;
}

const SURE = 0.7,
  UNSURE = 0.4;

function sellingMood(odds) {
  if (odds >= SURE) return '팔 생각인 것 같습니다';
  return odds >= UNSURE ? '값을 부를지도 모릅니다' : '아마 거절할 것입니다';
}

/** A whole colony is not bought over the counter: a diplomat asks, they name a price, and you may haggle once. */
function saleChoices(state, { id, sale }) {
  if (!sale) return [];
  const { why, odds, price, last } = sale;
  const ask = { go: 'pickWho|sale', disabled: Boolean(why) };
  if (!price)
    return [{ ...ask, title: '팔 의향이 있는지 물어보기', note: why ? asLabel(why) : sellingMood(odds) }];
  const buy = {
    go: `buy|${id}`,
    title: '그들의 콜로니 사기',
    note: priceNote(state, sale),
    disabled: amountOf(state, 'Materials') < price,
  };
  const haggle = { ...ask, title: '깎아 달라고 하기', note: why ? asLabel(why) : '아니면 자리를 뜹니다' };
  return last ? [buy] : [buy, haggle];
}

function giftChoice(state, { id, bought, giftIn }) {
  let note = `자재 ${state.gift}`;
  if (giftIn) note = `${sols(giftIn)} 뒤 다시`;
  if (bought) note = '선물로는 더 나아가지 못합니다';
  return {
    go: `gift|${id}`,
    title: '자재 보내기',
    note,
    disabled: Boolean(giftIn || bought) || amountOf(state, 'Materials') < state.gift,
  };
}

const luxuryChoice = ({ war }) => ({
  go: `work|${LUXURIES}`,
  title: war ? '평화의 파이프 보내기' : '사치품',
  note: war ? '가지고 있다면' : '주고, 팔고, 사고, 바꾸기',
});

/** What trade is for, or how to use it. */
export const tradeHint = ({ trading, war, bidding }) => {
  if (war || bidding) return '';
  return trading ? TRADE_HINTS.after : TRADE_HINTS.before;
};

/** Everything friendly there is to do with them, the most pressing first. */
export const friendlyChoices = (state, rival) => [
  ...pleaChoice(rival),
  ...bidChoices(state, rival),
  ...needChoice(state, rival),
  ...talksChoice(rival),
  ...tradeChoices(rival),
  ...ladderChoice(rival),
  ...saleChoices(state, rival),
  luxuryChoice(rival),
  giftChoice(state, rival),
];

/** Somebody who hates you takes nothing from you, except a peace pipe. */
export const hostileChoices = (rival) => [luxuryChoice(rival)];
