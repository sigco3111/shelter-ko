import { sols } from '../../viewmodel/format.js';
import { blocked, each, esc, placeIcon, primary, secondary, tabBar, tag, when } from '../html.js';
import { teamView } from './shared.js';

const materials = (amount) => tag('Materials', amount, { kind: 'Materials' });

const bountyButton = (id, { reward, cost, disabled }) =>
  `<button data-do="postBounty|${id}" ${disabled ? 'disabled' : ''}><b>${reward ? '현상금 올리기' : '현상금 걸기'}</b><small>모든 콜로니의 추적자들이 그들을 쫓습니다</small>${materials(cost)}</button>`;

const men = (count) => (count === 1 ? '혼자' : `${count}명`);

function wantedRow({ id, name, men: count, isKnown, rank, costYou, hunter, reward, paidIn }) {
  const where = isKnown ? '소굴을 압니다' : '아무도 그들의 위치를 모릅니다';
  const cost = when(costYou, `<small class="bad">피해 ${costYou}</small>`);
  const note = hunter ? `${esc(hunter)}이(가) 추적 중` : `${men(count)}. ${where}`;
  return `<button class="place Gang" data-do="site|${id}"><i>${placeIcon('Gang')}</i><span><b>${esc(name)}</b><small>${rank}. ${note}</small>${cost}</span><em>${reward ? tag(paidIn, reward, { kind: paidIn }) : '현상금 없음'}</em></button>`;
}

/** Everybody with a price on their heads. */
export const wantedView = (gangs) => ({
  title: '',
  body: each(gangs, wantedRow) || '<p>지금은 수배자가 없습니다.</p>',
});

function dealsView({ id, ransom, home, bounty }) {
  const pay =
    ransom &&
    `<button data-do="payGang|${id}" ${ransom.disabled ? 'disabled' : ''}><b>몸값 지불</b><small>모두 풀어줍니다</small>${materials(ransom.cost)}</button>`;
  const gold =
    ransom?.gold &&
    `<button data-do="payGold|${id}|${esc(ransom.gold.item)}"><b>금으로 지불</b><small>${esc(ransom.gold.name)}</small></button>`;
  const join =
    home &&
    `<button data-do="offerHome|${id}" ${home.whyNot ? 'disabled' : ''}><b>집을 제공하기</b><small>${esc(home.whyNot || '배고프고 환영받지 못한 사람들. 훔치는 것을 멈추고 당신과 살게 됩니다')}</small>${materials(home.cost)}</button>`;
  return `<div class="outs">${pay || ''}${gold || ''}${bountyButton(id, bounty)}${join || ''}</div>`;
}

const WAYS = [
  ['hunter', '추적자 보내기'],
  ['team', '소굴 습격'],
];

const hunterView = ({ people, budgets, amount, send }) => ({
  body: [
    '<p>그들은 혼자 가서 비밀과 서류를 사고 두목을 찾습니다. 중요한 일이 생기면 알려옵니다.</p>',
    teamView(people, 'sendOne', 1),
    `<h3>얼마까지 쓸 수 있습니까?</h3>${tabBar('huntBudget', budgets, amount, 'tabs small')}`,
  ].join(''),
  foot: primary(esc(send.label), send.go, send.disabled),
});

const stormView = ({ id, people, most, odds, send, fuel }) => ({
  body: [
    teamView(people, 'toggle', most),
    when(odds, `<div class="chance"><b class="${odds?.mood}">${odds?.text}</b></div>`),
  ].join(''),
  foot: `${primary(send.label, `huntGang|${id}`, send.disabled)}<div class="under">${tag('Fuel', fuel, { kind: 'Fuel', label: 'fuel' })}</div>`,
});

function planView(gang) {
  const plan = gang.way === 'team' ? stormView(gang) : hunterView(gang.hunter);
  const heading = gang.canStorm ? tabBar('huntWay', WAYS, gang.way, 'parts') : '<h3>추적자 보내기</h3>';
  return { ...plan, body: heading + plan.body };
}

/** They are in sight: the one decision that is yours. */
function verdictView(id, { left, guards, arrest, kill, shooter }) {
  const button = (go, title, note, odds) =>
    `<button data-do="${go}"><b>${title}</b><small>${note}</small>${when(odds, `<small class="${odds?.mood}">${odds?.text}</small>`)}</button>`;
  const company = guards ? `${guards}명의 부하와 함께` : '아무도 없음';
  return `<h3>${company}. ${left} to decide</h3><div class="outs">${button(`endHunt|${id}|1`, '체포하기', '그들이 가진 것을 모두 얻습니다', arrest)}${button(`endHunt|${id}|2`, '처치하기', '더 쉽습니다. 일부는 숨겨집니다', kill)}${button(`shootout|${id}|${shooter}`, '직접 쏘기', '그들의 눈으로 봅니다')}</div>`;
}

function trailView(id, { name, step, left, share, verdicts, more, isEnding }) {
  const panel = `<div class="trail"><b>${esc(name)}</b><span>${step}</span><i style="--f:${share}"></i><small>쓸 수 있는 자재 ${left}</small></div>`;
  if (verdicts) return { body: panel + verdictView(id, verdicts), foot: '' };
  if (isEnding) return { body: panel, foot: '' };
  const add = `<button data-do="addToHunt|${id}|${more.amount}" ${more.disabled ? 'disabled' : ''}><b>더 보내기</b>${materials(more.amount)}</button>`;
  return {
    body: `${panel}<div class="outs">${add}</div>`,
    foot: secondary('불러들이기', `callHunter|${id}`),
  };
}

/** Whether it is worth it: what they did to you beside what you spend on them. */
const balanceView = ({ costYou, huntCost }) =>
  when(
    costYou || huntCost,
    `<div class="balance"><div><small>지금까지 피해</small>${materials(costYou)}</div><div><small>추적 비용</small>${materials(huntCost)}</div></div>`,
  );

function gangHead(gang, pictureOf) {
  const { name, who, skill, loot, bounty, picture, owns } = gang;
  return `<div class="spot"><img src="${pictureOf(picture)}" alt=""><div><h2>${esc(name)}<small>${esc(who)}</small></h2><p>${skill}</p>${when(bounty.reward, `<p class="line">${materials(bounty.reward)} reward</p>`)}</div></div>${balanceView(gang)}${when(owns.length || loot, `<p>They are said to own: ${esc([...owns, `${loot} materials`].join(', '))}.</p>`)}`;
}

export function gangView(gang, pictureOf) {
  const { captive, solsLeft, canShoot, hunt, id } = gang;
  const held = when(captive, `<p><b class="bad">그들이 잡고 있는 사람: ${esc(captive?.names)}.</b> ${captive?.note}</p>`);
  const top = gangHead(gang, pictureOf) + held;
  if (canShoot)
    return {
      title: '',
      body: `${top}<h3>Go in as</h3><div class="outs">${each(canShoot, (person) => `<button data-do="shootout|${id}|${person.id}"><b>${esc(person.name)}</b><small>See it through their eyes</small></button>`)}</div>`,
      foot: '<p class="hint">아니면 팀에게 맡기세요.</p>',
    };
  if (hunt) {
    const trail = trailView(id, hunt);
    return { title: '', body: top + trail.body, foot: trail.foot };
  }
  if (solsLeft != null)
    return { title: '', body: top, foot: blocked(`팀: ${sols(solsLeft)} 뒤 복귀`) };
  const plan = planView(gang);
  return { title: '', body: top + plan.body + dealsView(gang), foot: plan.foot };
}
