import { sols, wholeNumber } from '../../viewmodel/format.js';
import { blocked, each, esc, placeIcon, primary, tabBar, tag, when } from '../html.js';
import { guardPostView, teamView } from './shared.js';

const under = (...parts) => (parts.some(Boolean) ? `<div class="under">${parts.join('')}</div>` : '');
const fuelTag = (amount) => tag('Fuel', wholeNumber(amount), { kind: 'Fuel', label: '연료' });
const teamButton = (isPicking) => `<button data-do="pickTeam">${isPicking ? '완료' : '변경'}</button>`;

const outputView = (output = []) =>
  when(
    output.length,
    `<p class="line">${each(output, ({ kind, amount }) => tag(kind, `${amount < 0 ? '−' : '+'}${Math.abs(amount)}`, { kind }))} 매 솔</p>`,
  );

function headerView({ id, base, picture, title, name, text, alarm, isFilmed, output }, queries) {
  const url = base ? queries.basePictureOf(id, base).url : picture && queries.pictureOf(picture);
  const image = url ? `<img src="${url}" alt="">` : `<div class="q">${placeIcon('Unknown')}</div>`;
  const words = [
    when(alarm, `<b class="bad">${alarm}</b>`),
    text || '',
    when(isFilmed, '<b class="good">촬영됨, 더 안전</b>'),
  ];
  return `<div class="spot">${image}<div><h2>${title}<small>${esc(name)}</small></h2><p>${words.filter(Boolean).join(' ')}</p>${outputView(output)}</div></div>`;
}

function pickerView({ isPickingGuards, most, candidates }, seats) {
  const tabs = [
    ['', `대원 ${seats?.team}`],
    ['guard', `보안 ${seats?.escort}`],
  ];
  const note =
    '<p class="hint">경비병이 매복을 막아 다치는 사람이 줄어듭니다. 전투도 더 배웁니다.</p>';
  return [
    seats ? tabBar('seat', tabs, isPickingGuards ? 'guard' : '') : '',
    teamView(candidates, isPickingGuards ? 'escorts' : 'toggle', most),
    when(isPickingGuards, note),
  ].join('');
}

function droneView(drone, siteId) {
  if (!drone) return '';
  if (drone.solsLeft != null) return `<span class="sub">Drone: ${sols(drone.solsLeft)}</span>`;
  return `<button data-do="fly|${siteId}" ${drone.isReady ? '' : 'disabled'}>드론 보내기</button>`;
}

function tripView({ action, id, isPicking }) {
  const { plan, drone } = action;
  return [
    primary(esc(plan.label), `launch|${id}`, plan.disabled),
    under(
      plan.way ? `<span>${plan.way.text}, ${plan.way.sols}</span>` : '',
      when(plan.fuel > 0, fuelTag(plan.fuel)),
      when(plan.isGuarded, `<span class="good">경비 중</span>`),
      when(plan.storesAreFull, '<span class="warn">저장고 가득 참</span>'),
      when(plan.canChangeTeam, teamButton(isPicking)),
    ),
    under(droneView(drone, id)),
  ].join('');
}

function rescueView({ action, id, isPicking }) {
  if (action.solsLeft != null) return blocked(`지원: ${sols(action.solsLeft)} 뒤 복귀`);
  const { outpostId, raidersSeen, fuel, send, drone, canFlyThere } = action;
  const sendButton = `<button class="${raidersSeen ? 'go' : 'quiet'}" data-do="help|${outpostId}" ${send.disabled ? 'disabled' : ''}>${esc(send.label)}</button>`;
  return [
    when(!raidersSeen, primary(drone.label, `fly|${id}`, drone.disabled)),
    sendButton,
    under(
      fuelTag(fuel),
      when(canFlyThere, `<button data-do="pilot|${id}">직접 조종</button>`),
      teamButton(isPicking),
    ),
  ].join('');
}

function underWayView({ action: { isOutbound, solsLeft }, id }) {
  const recall = when(isOutbound, `<button data-do="recallTrip|${id}">불러들이기</button>`);
  return blocked(`${isOutbound ? '도착' : '귀환'}까지 ${sols(solsLeft)}`) + under(recall);
}

function offersView({ action: { offers }, id }) {
  const offer = ({ name, cost, slots, bunks, text, disabled }) => {
    const price = [
      tag('Materials', cost, { kind: 'Materials' }),
      when(slots, tag('crew', slots, { label: '운영 인원' })),
      when(bunks, tag('bed', bunks, { label: 'bunks' })),
    ].join('');
    return `<button data-do="outpost|${id}|${esc(name)}" ${disabled ? 'disabled' : ''}><b>${esc(name)}</b><small>${text}</small><span class="line">${price}</span></button>`;
  };
  return offers.length ? `<div class="outs">${each(offers, offer)}</div>` : '';
}

/** Out of reach: say why, and offer what would change that. */
function blockedView({ action: { reason, way, drone }, id }) {
  const words = `<p><b>${reason}.</b> ${way?.note || ''}</p>`;
  return words + (way?.go ? primary(way.label, way.go) : '') + under(droneView(drone, id));
}

const ACTION_VIEWS = {
  visit: ({ id }) => primary('가서 보기', `visit|${id}`),
  rescue: rescueView,
  underWay: underWayView,
  blocked: blockedView,
  trip: tripView,
  build: offersView,
  building: ({ action: { solsLeft } }) =>
    blocked(solsLeft == null ? '건설 인력 대기 중' : `${sols(solsLeft)} 뒤 완성`),
};

export function placeView(place, queries) {
  const { picker, seats, guardPost, action } = place;
  return {
    title: '',
    body: `${headerView(place, queries)}${picker ? pickerView(picker, seats) : ''}${guardPostView(guardPost)}`,
    foot: ACTION_VIEWS[action.type](place),
  };
}

export function travellerView({ title, name, picture, text, isThreat }, pictureOf) {
  return {
    title: '',
    body: `<div class="spot"><img src="${pictureOf(picture)}" alt=""><div><h2>${title}<small>${esc(name)}</small></h2><p class="${isThreat ? 'bad' : ''}">${text}</p></div></div>`,
    foot: when(isThreat, primary('방어 시설 건설', 'open|build|Turret1')),
  };
}
