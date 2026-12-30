// The city: what it takes to found one, what stands there, and what every place in it has to offer.
import { CITY_PLACES, CLUNKER_JOBS, CLUNKER_PASTS, CLUNKER_QUALITY, SHARE_WORDS } from '../content/city.js';
import { SKILLS } from '../content/people.js';
import { amountOf } from './colony.js';
import { asLabel, listOf, sols } from './format.js';
import { asCard, asDetail } from './luxuries.js';
import { res } from '../ko.js';

const USUAL_SHARE = 0.5;
const WARE = 'ware:';

/** The nearest everyday word for a part of something. */
export const shareWords = (share) =>
  SHARE_WORDS.reduce((best, words) =>
    Math.abs(words[0] - share) < Math.abs(best[0] - share) ? words : best,
  )[1];

// ------------------------------------------------------------ founding it ---
function whyNotNow(state, { materials, stone }) {
  if (state.city.whyNot) return asLabel(state.city.whyNot);
  if (amountOf(state, 'Materials') < materials) return `자재 ${materials} 필요`;
  return amountOf(state, 'Stone') < stone ? `석재 ${stone} 필요, 채석장에서` : '';
}

function foundingScreen(state, choice) {
  const share = Number(choice.share) || USUAL_SHARE;
  const isHalfway = choice.spot === 'halfway';
  const plan = state.city.shares.find((s) => s.share === share);
  const whyNot = whyNotNow(state, plan);
  return {
    kind: 'founding',
    isPossible: !state.city.whyNot,
    share,
    shares: state.city.shares.map((s) => [s.share, shareWords(s.share)]),
    spot: isHalfway ? 'halfway' : 'near',
    spotNote: isHalfway
      ? '지나는 사람이 많아 수입이 늘어납니다. 철도가 더 깁니다.'
      : '기지에서 가깝습니다. 짧고 값싼 철도입니다.',
    materials: plan.materials,
    stone: plan.stone,
    partners: listOf(plan.partners.map((p) => p.name)),
    action: {
      label: whyNot || '도시 건설',
      go: `foundCity|${isHalfway ? 1 : 0}|${share}`,
      disabled: Boolean(whyNot),
    },
  };
}

// ------------------------------------------------------------ all of it ---
const isBuilt = ({ city }, name) => city.places.includes(name);

/** Everything there is to do there. The board hangs there from the first sol. */
function doorsOf(state) {
  const { city, clunkers } = state;
  const market = isBuilt(state, 'Market');
  return [
    market && door('market', '시장', `판매 품목 ${city.wares.length}개`),
    market && door('yard', '고물 로봇 마당', `고물 로봇 ${city.yard.length}대`),
    isBuilt(state, 'Bar') && door('bar', '술집', '소문, 그리고 일자리를 찾는 사람들'),
    isBuilt(state, 'Bar') && { go: 'sitDown', title: '카드 테이블', note: '크레딧을 걸고 블랙잭' },
    door('wanted', '수배 게시판', `수배자 ${state.gangs.length}명`),
    clunkers.length > 0 && door('robots', '당신의 고물 로봇들', `${clunkers.length}대 보유`),
  ].filter(Boolean);
}
const door = (part, title, note) => ({ go: `showPart|${part}`, title, note });

const offerOf = ({ name, cost, sols: time, whyNot }) => ({
  go: `buildInCity|${name}`,
  title: name === 'Rail' ? '철도' : name,
  text: CITY_PLACES[name],
  cost,
  time: sols(time),
  whyNot: asLabel(whyNot),
});

function workOf({ city }) {
  if (!city.open)
    return {
      name: '첫 번째 돔',
      left: sols(city.opensIn),
      share: Math.max(0, 1 - city.opensIn / city.foundingSols),
    };
  if (!city.work) return null;
  const { name, left, sols: whole } = city.work;
  return { name: name === 'Rail' ? '철도' : name, left: sols(left), share: 1 - left / whole };
}

function overview(state) {
  const { city, credits } = state;
  const partners = listOf(city.partners.map((p) => p.name));
  return {
    kind: 'overview',
    name: city.name,
    people: city.open ? `${city.people}명` : '건설 중',
    yours: shareWords(city.share),
    partners,
    credits,
    income: city.income,
    upkeep: { Materials: city.upkeepMaterials, Power: city.upkeepPower },
    isRunDown: city.runDown,
    work: workOf(state),
    doors: city.open ? doorsOf(state) : [],
    offers: city.open ? city.offers.map(offerOf) : [],
  };
}

// ------------------------------------------------------------ the market ---
function wareDetail({ credits, testing }, ware) {
  const canPay = testing || credits >= ware.cost;
  return {
    ...asDetail(ware),
    action: {
      label: canPay ? `구입, 크레딧 ${ware.cost}` : `크레딧 ${ware.cost} 필요`,
      go: `buyInCity|${ware.item}`,
      disabled: !canPay,
    },
  };
}

const ownDetail = ({ city }, item) => ({
  ...asDetail(item),
  action: { label: `크레딧 ${city.pays[item.item]}에 판매`, go: `sellInCity|${item.item}` },
});

function marketScreen(state, picked) {
  const { city, credits, luxuries } = state;
  const ware = city.wares.find((w) => WARE + w.item === picked);
  const own = luxuries.owned.find((o) => o.item === picked);
  const page = { kind: 'market', credits };
  if (ware) return { ...page, detail: wareDetail(state, ware) };
  if (own) return { ...page, detail: ownDetail(state, own) };
  return {
    ...page,
    wares: city.wares.map((w) => ({ ...asCard(w, `크레딧 ${w.cost}`), go: `showItem|${WARE}${w.item}` })),
    newIn: sols(city.newWaresIn),
    owned: luxuries.owned.map((item) => asCard(item, `크레딧 ${city.pays[item.item]}`)),
    loads: city.loads.map(({ name, kind, pays, enough }) => ({
      go: `sellLoad|${kind}`,
      title: `${res(name)} ${city.load}`,
      note: enough ? `크레딧 ${pays}` : '그만큼 없습니다',
      disabled: !enough,
    })),
  };
}

// ------------------------------------------------------------ old robots ---
const asClunker = (state, clunker) => {
  const [job, what] = CLUNKER_JOBS[clunker.job];
  let judged = '기지에 기계를 볼 줄 아는 사람이 없습니다';
  if (state.judgesClunkers) judged = CLUNKER_QUALITY[clunker.quality];
  return { ...clunker, title: clunker.name, job, what, past: CLUNKER_PASTS[clunker.past], judged, clunker };
};

function yardScreen(state, picked) {
  const { city, credits } = state;
  const chosen = city.yard.find((c) => c.id === picked);
  if (chosen)
    return {
      kind: 'clunker',
      credits,
      ...asClunker(state, chosen),
      actions: [
        {
          label: asLabel(chosen.whyNot) || `구입, 크레딧 ${chosen.price}`,
          go: `buyClunker|${chosen.id}`,
          disabled: Boolean(chosen.whyNot),
        },
      ],
    };
  return {
    kind: 'yard',
    credits,
    title: '고물 로봇 마당',
    robots: city.yard.map((c) => ({ ...asClunker(state, c), note: `크레딧 ${c.price}` })),
    empty: '모두 팔렸습니다.',
    hint: `${sols(city.newYardIn)} 뒤 새 물건이 들어옵니다. 세 대까지 보관할 수 있습니다.`,
  };
}

function statusOf({ works, backIn, fixed }) {
  if (!works) return backIn > 0 ? `고장. ${sols(backIn)} 뒤 복귀` : '고장. 자재 4 필요';
  return fixed ? '작동합니다. 고장 나지도 않습니다' : '작동';
}

function robotsScreen(state, picked) {
  const chosen = state.clunkers.find((c) => c.id === picked);
  if (chosen) {
    const isDone = chosen.fixed;
    return {
      kind: 'clunker',
      ...asClunker(state, chosen),
      status: statusOf(chosen),
      actions: [
        !isDone && {
          label: asLabel(chosen.whyNot) || `수리, 자재 ${state.fixClunkerCost}`,
          go: `fixClunker|${chosen.id}`,
          disabled: Boolean(chosen.whyNot),
        },
        {
          label: state.halfKit
            ? '분해: 로봇 부품 세트를 완성합니다'
            : '부품 반 세트로 분해하기',
          go: `breakUpClunker|${chosen.id}`,
          isQuiet: true,
        },
      ].filter(Boolean),
    };
  }
  return {
    kind: 'yard',
    title: '당신의 옛 로봇들',
    robots: state.clunkers.map((c) => ({ ...asClunker(state, c), note: statusOf(c) })),
    empty: '없습니다.',
    hint: state.halfKit ? '분해한 로봇 하나에서 나온 부품 반 세트가 있습니다.' : '',
  };
}

// ------------------------------------------------------------ the bar ---
function barScreen({ city, credits }) {
  const { recruit, noHire, noRumour, rumourPrice, heard } = city;
  return {
    kind: 'bar',
    credits,
    heard,
    rumour: {
      go: 'buyRumour',
      title: 'Buy a round',
      note: asLabel(noRumour) || `누군가 입을 엽니다. ${rumourPrice} 크레딧`,
      disabled: Boolean(noRumour),
    },
    recruit: recruit && {
      go: 'hireInCity',
      title: `Hire ${recruit.name}`,
      note: asLabel(noHire) || `${SKILLS[recruit.field][0]} ${recruit.level}. ${recruit.price} credits`,
      disabled: Boolean(noHire),
    },
  };
}

const PARTS = {
  market: (state, { item }) => marketScreen(state, item),
  yard: (state, { item }) => yardScreen(state, item),
  robots: (state, { item }) => robotsScreen(state, item),
  bar: barScreen,
  wanted: () => ({ kind: 'wanted' }),
};

/** What has to stand before a page can be shown. */
const NEEDS = { market: 'Market', yard: 'Market', bar: 'Bar' };

/** A page of the city: the whole of it, or one of its places. */
export function cityScreen(state, part, choice) {
  const { city } = state;
  if (!city.founded) return foundingScreen(state, choice);
  const isMissing = NEEDS[part] && !isBuilt(state, NEEDS[part]);
  return PARTS[part] && city.open && !isMissing ? PARTS[part](state, choice) : overview(state);
}
