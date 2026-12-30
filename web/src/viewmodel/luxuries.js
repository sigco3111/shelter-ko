// Old bottles, sweets and keepsakes: what you own, what others have, and what their leaders like.
import { GUNS } from '../content/guns.js';
import { LUXURY_LOOKS, RARITY_NAMES } from '../content/luxuries.js';
import { leaderName } from './leaders.js';
import { amountOf } from './colony.js';
import { sols } from './format.js';

const TASTES = [
  '그들은 그걸 직접 만듭니다',
  '그들은 예의 바르게 받았습니다',
  '그들은 즐겼습니다',
  '그들은 이런 걸 아주 좋아합니다',
];
const MOST_SWAPS = 4;
const MOST_OFFERS = 2;

const INSULTED = '그들은 위협으로 받아들였습니다';

function taste(rival, { kind, home }) {
  if (home === rival.id) return TASTES[0];
  const liked = rival.tastes[kind];
  return liked < 0 ? INSULTED : (TASTES[liked] ?? '');
}

export const isGun = ({ kind }) => kind === 'Guns';

/** Guns say who made them too. Whose it was last makes it dearer. */
export function storyOf({ id, owner }) {
  const gun = GUNS[id];
  const story = gun ? `${gun.maker}. ${gun.story}` : LUXURY_LOOKS[id][2];
  return owner ? `${story} 마지막으로 지녔던 사람은 ${owner}입니다.` : story;
}

export const asCard = (item, note) => ({ item, go: `showItem|${item.item}`, title: item.name, note });

/** One thing up close. */
export const asDetail = (item) => ({
  item,
  name: item.name,
  kind: item.engraved ? `${RARITY_NAMES[item.rarity]}, 각인됨` : RARITY_NAMES[item.rarity],
  story: storyOf(item),
});

const canPay = (state, cost) => amountOf(state, 'Materials') >= cost;

export function engraveAction(state, item) {
  const { engraving, noWork } = state.luxuries;
  if (item.engraved) return null;
  return {
    label: noWork || `각인, 자재 ${engraving}`,
    go: `engrave|${item.item}`,
    disabled: Boolean(noWork) || !canPay(state, engraving),
  };
}

/** For the whole colony. A keepsake cannot be shared out. */
function shareAction({ treatIn }, item) {
  if (/Keepsakes|Jewellery/.test(item.kind)) return null;
  return {
    label: treatIn ? `${sols(treatIn)} 뒤 다시 나눌 수 있습니다` : '대원들과 나누기',
    go: `shareWithPeople|${item.item}`,
    disabled: treatIn > 0,
  };
}

const sellAction = ({ id, pays, noLuxuries, war }, { item }) =>
  noLuxuries || war ? null : { label: `자재 ${pays[item]}에 판매`, go: `sellLuxury|${id}|${item}` };

/** Who would pay most for it, without walking round to ask everybody. */
export function bestOffers(state, { item }) {
  return [...cityOffer(state, item), ...colonyOffers(state, item)];
}

const cityOffer = ({ city }, item) =>
  city.places?.includes('Market')
    ? [
        {
          go: `sellInCity|${item}`,
          title: `${city.name}에서 판매`,
          note: `크레딧 ${city.pays[item]}`,
        },
      ]
    : [];

function colonyOffers(state, item) {
  return state.rivals
    .filter((r) => !r.beaten && !r.war && !r.noLuxuries)
    .sort((a, b) => b.pays[item] - a.pays[item])
    .slice(0, MOST_OFFERS)
    .map((r) => ({
      go: `sellLuxury|${r.id}|${item}`,
      title: `${r.name}에게 판매`,
      note: `자재 ${r.pays[item]}`,
    }));
}

/** Everything you own, or the one that was picked. Guns hang on a wall of their own. */
export function collectionScreen(state, picked) {
  const { makes, found, all, noWork, awards } = state.luxuries;
  const owned = state.luxuries.owned.filter((item) => !isGun(item));
  const mine = owned.find((o) => o.item === picked);
  if (mine)
    return {
      detail: asDetail(mine),
      offers: bestOffers(state, mine),
      share: shareAction(state, mine),
      engrave: engraveAction(state, mine),
    };
  const making = makes.find((m) => `make:${m.id}` === picked);
  if (making)
    return {
      detail: asDetail(making),
      make: {
        label: noWork || `제작, 자재 ${making.cost}`,
        go: `makeKeepsake|${making.id}`,
        disabled: Boolean(noWork) || !canPay(state, making.cost),
      },
    };
  return {
    progress: `${all}개 중 ${found}개 발견`,
    awards,
    owned: owned.map((item) => asCard(item, RARITY_NAMES[item.rarity])),
    makes: makes.map((item) => ({
      ...asCard(item, `자재 ${item.cost}`),
      go: `showItem|make:${item.id}`,
    })),
  };
}

function sendAction(rival, item) {
  const onlyPipe = rival.war && item.id !== 'peacepipe';
  const why = (onlyPipe && '전쟁 중입니다') || (rival.giftIn && `${sols(rival.giftIn)} 뒤 다시`);
  return {
    label: why || `${leaderName(rival)}에게 보내기`,
    go: `sendLuxury|${rival.id}|${item.item}`,
    disabled: Boolean(why),
  };
}

function buyAction(state, { id, noLuxuries }, item) {
  return {
    label: noLuxuries || `구입, 자재 ${item.cost}`,
    go: `buyLuxury|${id}|${item.id}`,
    disabled: Boolean(noLuxuries) || !canPay(state, item.cost),
  };
}

/** What of yours they would take for it: as rare, and not from their own cellar. The least rare first. */
const swapsFor = (state, rival, wanted) =>
  rival.noLuxuries
    ? []
    : state.luxuries.owned
        .filter((mine) => mine.rarity >= wanted.rarity && mine.home !== rival.id)
        .sort((a, b) => a.rarity - b.rarity)
        .slice(0, MOST_SWAPS)
        .map((mine) => ({
          ...asCard(mine, '이것과 교환'),
          go: `swapLuxury|${rival.id}|${mine.item}|${wanted.id}`,
        }));

function greatGifts({ luxuries }, { lessons, giftIn, war }) {
  const isWaiting = Boolean(giftIn || war);
  const pause = (war && '전쟁 중입니다') || (giftIn && `${sols(giftIn)} 뒤 다시`);
  return [
    lessons.length && {
      go: 'pickWho|lesson',
      title: '발견 공유',
      note: pause || (lessons.length > 1 ? `${lessons.length}개 중 하나 고르기` : lessons[0].name),
      disabled: isWaiting,
    },
    luxuries.spare && {
      go: 'pickWho|move',
      title: '누군가 보내기',
      note: pause || '그곳에 정착할 사람 고르기',
      disabled: isWaiting,
    },
  ].filter(Boolean);
}

export function luxuryScreen(state, rival, picked) {
  const mine = state.luxuries.owned.find((o) => o.item === picked);
  if (mine)
    return {
      detail: asDetail(mine),
      taste: taste(rival, mine),
      action: sendAction(rival, mine),
      sell: sellAction(rival, mine),
    };
  const theirs = rival.cellar.find((o) => `their:${o.id}` === picked);
  if (theirs)
    return {
      detail: asDetail(theirs),
      action: buyAction(state, rival, theirs),
      swaps: swapsFor(state, rival, theirs),
    };
  return {
    name: rival.name,
    owned: state.luxuries.owned.map((item) => asCard(item, taste(rival, item) || RARITY_NAMES[item.rarity])),
    great: greatGifts(state, rival),
    cellar: rival.cellar.map((item) => ({
      ...asCard(item, `자재 ${item.cost}`),
      go: `showItem|their:${item.id}`,
    })),
    noLuxuries: rival.noLuxuries,
  };
}

const REACTIONS = [
  (leader, name) => `${leader}이(가) 미소 짓습니다. ${name}은(는) 그들이 직접 만듭니다`,
  (leader) => `${leader}이(가) 정중히 감사 인사를 합니다`,
  (leader, name) => `${leader}이(가) 곧바로 엽니다. 좋은 선택입니다, ${name}`,
  (leader, name) => `${leader}이(가) 아주 좋아합니다: ${name}`,
];

/** What came of sending one. `after` is how things stand once they have it. */
export function sentText(after, { id, kind, home, name }) {
  if (id === 'peacepipe') return `${leaderName(after)}이(가) 평화의 파이프를 나눕니다. 외교관의 말을 들어 줄 것입니다`;
  const delight = home === after.id ? 0 : after.tastes[kind];
  if (delight < 0) return `${leaderName(after)}이(가) 그게 위협이냐고 묻습니다: ${name}`;
  return REACTIONS[delight](leaderName(after), name);
}

/** The luxury a piece of news is about, if it is about one. */
export const itemInNews = (event, state) =>
  [...state.luxuries.owned].reverse().find(({ name }) => event.text.includes(`: ${name}`));

export const luxuriesLink = ({ luxuries }) => ({
  go: 'open|luxuries',
  title: '사치품과 기념품',
  note: `보유 ${luxuries.owned.filter((item) => !isGun(item)).length}`,
});
