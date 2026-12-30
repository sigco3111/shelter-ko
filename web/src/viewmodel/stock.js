// One store: where it comes from, where it goes, and every way to get more of it.
import { blueprintKey } from './buildings.js';
import { perSol, resource } from './colony.js';
import { luxuriesLink } from './luxuries.js';
import { shownAmount, sols } from './format.js';
import { res, season as seasonName } from '../ko.js';

const ABOUT = {
  Water: '매 솔 조금씩 새어 나갑니다.',
  Food: '사람이 안에서 일하는 동안 온실이 길러 냅니다.',
  Power: '햇빛에서 나옵니다. 먼지와 폭풍이 줄입니다.',
  Materials: '무엇을 지을 때나 값을 치릅니다.',
  Stone: '성벽과 포탑, 탑, 대피소, 큰 돔에 듭니다.',
  Fuel: '이동할 때 연소됩니다.',
};
const RUNNING_OUT_SOLS = 12;
const FULL_SHARE = 0.98;
const PLACES = 'open|map||places';

const gain = (kind, amount) => `+매 솔 ${res(kind)} ${amount}`;

/** A new building of this kind, if there is one that makes the store. */
function build(state, kind, store, title) {
  const item = state.catalog.find((i) => i.kind === kind && i.tier === 1);
  return {
    go: `open|build|${blueprintKey(item)}`,
    title,
    note: item.makes[store] ? gain(store, item.makes[store]) : '',
  };
}

/** A better one of what you have, if that makes more. */
function upgrade(state, kind, store, title, note) {
  const building = state.modules.find((m) => m.kind === kind && m.next);
  if (!building) return null;
  const more = building.nextMakes[store];
  return {
    go: `open|build|up:${kind}`,
    title,
    note: note || `${building.makes[store] || 0} → ${more}`,
  };
}

const onTheMap = (title, note, go = PLACES) => ({ go, title, note });

function findIce(state) {
  const ice = state.map.find(
    (site) => site.kind === 'Ice' && (site.deposit || (site.reachable && site.state === 'Detected')),
  );
  return ice
    ? onTheMap('얼음 지대로 가기', '얼음 광산 짓기', `open|map|${ice.id}`)
    : onTheMap('얼음 찾기', '얼음 광산을 위해');
}

const WAYS = {
  Power: (state) => [
    build(state, 'Generator', 'Power', '태양광 패널 짓기'),
    upgrade(state, 'Generator', 'Power', '개량 태양광 패널'),
  ],
  Food: (state) => [
    build(state, 'Greenhouse', 'Food', '온실 짓기'),
    upgrade(state, 'Greenhouse', 'Food', '개량 온실'),
  ],
  Fuel: (state) => [
    build(state, 'FuelPlant', 'Fuel', '연료 공장 짓기'),
    upgrade(state, 'FuelPlant', 'Fuel', '개량 연료 공장'),
  ],
  Materials: (state) => [
    build(state, 'Quarry', 'Materials', '채석장 짓기'),
    upgrade(state, 'Quarry', 'Materials', '개량 채석장'),
    onTheMap('탐사대 보내기', '조금 가져오기'),
  ],
  Stone: (state) => [
    build(state, 'Quarry', 'Stone', '채석장 짓기'),
    upgrade(state, 'Quarry', 'Stone', '개량 채석장'),
  ],
  Water: (state) => [
    findIce(state),
    build(state, 'Greenhouse', 'Water', '온실 짓기'),
    upgrade(state, 'LifeSupport', 'Water', '개량 재순환기', '새는 양이 적습니다'),
  ],
};

/** More room: a new building, or a bigger one in place of what stands there. */
function moreRoom(state, store) {
  const next = state.catalog.find((i) => i.kind === 'StorageDepot' && i.tier === 1);
  const small = state.modules.find((m) => m.kind === 'StorageDepot' && m.next);
  return [
    small && {
      go: `open|module|${small.id}`,
      title: '더 큰 저장고',
      note: `${small.name}이(가) ${small.next}(으)로 업그레이드됩니다`,
    },
    {
      go: `open|build|${blueprintKey(next)}`,
      title: '저장고 짓기',
      note: `${res(store)}을(를) 더 많이 보관합니다`,
    },
  ];
}

/** Stone stands with the materials: the two pay for buildings together. */
function stoneLine(state) {
  const stone = resource(state, 'Stone');
  return stone
    ? {
        go: 'open|stock|Stone',
        title: `석재: ${shownAmount(stone.amount)}`,
        note: ABOUT.Stone,
      }
    : { go: 'open|build|Quarry1', title: '석재: 없음', note: '채석장에서 나옵니다' };
}

const NEXT_SEASON = { Spring: 'Summer', Summer: 'Autumn', Autumn: 'Winter', Winter: 'Spring' };
const WHAT_IT_DOES = {
  Spring: '',
  Summer: ' 태양이 강하지만 모래 폭풍이 잦습니다.',
  Autumn: '',
  Winter: ' 태양이 약해 난방에 전력이 더 듭니다.',
};

function seasonLine({ weather: { season, seasonLeft, temp } }) {
  return `${seasonName(season)}, 바깥 ${temp}°C.${WHAT_IT_DOES[season]} ${sols(seasonLeft)} 뒤 ${seasonName(NEXT_SEASON[season])}.`;
}

export function stockScreen(state, name) {
  const stock = resource(state, name);
  const isFull = stock.cap > 0 && stock.amount >= stock.cap * FULL_SHARE;
  const storageHelps = /Materials|Food/.test(name);
  return {
    name,
    about: name === 'Power' ? `${seasonLine(state)} ${ABOUT.Power}` : ABOUT[name],
    amount: shownAmount(stock.amount),
    cap: stock.cap,
    alongside: name === 'Materials' ? [stoneLine(state), luxuriesLink(state)] : [],
    ledger: stock.ledger,
    change: perSol(stock),
    solsLeft: stock.sols,
    isUrgent: stock.sols != null && stock.sols < RUNNING_OUT_SOLS,
    isFull,
    ways: [...WAYS[name](state), ...(storageHelps ? moreRoom(state, name) : [])].filter(Boolean),
  };
}
