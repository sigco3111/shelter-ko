// The bars round the edge of the screen: stores, weather, and everything that is under way.
import { approvalCard } from './approval.js';
import { perSol } from './colony.js';
import { listOf, shownAmount, signed, sols, wholeNumber } from './format.js';

const LOW_SOLS = 12;
const LOW_SHARE = 0.1;
const MOST_OUTPOST_CHIPS = 4;

function trendOf(change) {
  if (Math.abs(change) <= 0.05) return '';
  return change > 0 ? 'up' : 'dn';
}

function storeGauge(stock) {
  const isLow = stock.sols != null ? stock.sols < LOW_SOLS : stock.amount < stock.cap * LOW_SHARE;
  const change = perSol(stock);
  const lowText = stock.sols != null ? sols(stock.sols) : '부족';
  return {
    name: stock.name,
    amount: shownAmount(stock.amount),
    change: signed(change),
    trend: trendOf(change),
    lowText: isLow ? lowText : '',
    share: stock.cap ? Math.min(1, stock.amount / stock.cap) : 0,
    description: `${stock.name}, ${wholeNumber(stock.amount)}/${wholeNumber(stock.cap)}, 매 솔 ${signed(change)}`,
  };
}

function weatherWarning({ flare, flareIn, storm, left, warning }) {
  if (flare) return `태양 폭발: ${sols(flare)}`;
  if (flareIn) return `태양 폭발 ${sols(flareIn)} 뒤`;
  if (storm) return `모래 폭풍: ${sols(left)}`;
  return warning > 0 ? `모래 폭풍 ${sols(warning)} 뒤` : '';
}

const chip = (go, label, text = label) => ({ go, label, text });

const tripChips = ({ trips }) =>
  trips.map((trip) => {
    const arrival = `${trip.phase === 'Outbound' ? '도착' : '귀환'}까지 ${sols(trip.sols)}`;
    return chip(`open|map|${trip.site}`, `${listOf(trip.team)}: ${arrival}`, `팀 ${arrival}`);
  });

const missionChips = ({ missions }) =>
  missions
    .filter((m) => m.sols != null)
    .map((m) =>
      chip(`open|map|${m.rival}`, `${listOf(m.team)}: ${sols(m.sols)} 뒤 귀환`, `임무: ${sols(m.sols)}`),
    );

const droneChips = ({ drones }) =>
  Object.entries(drones.out)
    .filter(([target]) => target !== 'charging')
    .map(([target, solsLeft]) =>
      target === 'rebuilding'
        ? chip('open|build|DronePad1', `새 드론: ${sols(solsLeft)}`)
        : chip(`open|map|${target}`, `드론: ${sols(solsLeft)}`),
    );

function labChips({ science }) {
  if (!science.finds.length || !science.lab) return [];
  const label = `연구소가 ${science.things[science.finds[0]]}을(를) 연구 중`;
  return [chip('open|science', label, science.sols > 0 ? `연구소: ${sols(science.sols)}` : '연구소에 전력이 없습니다')];
}

const outpostChips = ({ outposts }) =>
  outposts
    .filter((o) => o.site && !o.silent)
    .slice(0, MOST_OUTPOST_CHIPS)
    .map((o) => chip(`visit|${o.site}`, o.name));

export const storeGauges = (state) => state.resources.map(storeGauge);

/** The line under the hint: goals, people, weather, and what is out there. */
export const statusLine = (state) => ({
  goals: state.objectives.map((goal) => goal.met),
  people: state.crew.length - state.humanoids.count,
  robots: state.humanoids.count,
  approval: approvalCard(state),
  warning: weatherWarning(state.weather),
  underWay: [tripChips, missionChips, droneChips, labChips].flatMap((chips) => chips(state)),
  outposts: outpostChips(state),
});
