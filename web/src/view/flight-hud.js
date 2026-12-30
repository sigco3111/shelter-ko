// The screen while the player flies the drone: gauges, thumb stick and buttons.
import { wholeNumber } from '../viewmodel/format.js';
import { $, each, esc } from './html.js';
import { spreadLabels } from './labels.js';

const STICK_RADIUS = 46;
const STICK_DEAD_ZONE = 6;
const NEARLY_HOME = 20;
const NAME_HEIGHT = 13; // metres over the ground
const BELOW_GAUGES = 92; // pixels
const AT_HOME = 30; // metres: here nobody needs to be told where home is

const isTouchScreen = () => matchMedia('(pointer: coarse)').matches;

const nameView = ({ id, place: { name, mood } }) =>
  `<span class="flyname ${mood}" data-name="${id}">${esc(name)}</span>`;

function flightView(named) {
  return `<section class="fly"><div class="flynames">${each(named, nameView)}</div>
    <div class="gaugebar"><span class="Power">배터리<i id="flybat"></i></span><span class="hull" id="flyhull" hidden>선체<i></i></span><span id="flyhome"><svg class="needle" viewBox="0 0 24 24"><path d="M12 3l6 16-6-4-6 4z"/></svg><b></b></span></div>
    <div class="stick" id="stick"><i></i></div>
    <div class="guns" id="flyguns" hidden><button id="flygun">기관포</button><button id="flyfire" data-do="fireMissile"><span></span></button></div>
    <div class="flykeys"><button data-do="view" aria-label="시점 변경">시점</button><button data-do="tag">표시</button><button data-do="flyHome" id="flygo">귀환</button><button id="boost">가속</button></div>
    <p class="flyhint" id="flyhint">${isTouchScreen() ? '스틱을 밀어 비행' : 'W A S D 비행, Shift 가속, G와 F 발사'}</p></section>`;
}

export function openFlightHud(flight) {
  const home = { id: 'home', at: [0, 0], place: { name: '기지', kind: 'Home', mood: 'friend' } };
  flight.named.push(home);
  $('#over').innerHTML = flightView(flight.named);
  connectStick(flight);
  connectHold($('#boost'), (isOn) => (flight.boost = isOn));
  connectHold($('#flygun'), (isOn) => (flight.missiles.isShooting = isOn));
}

/** Written on the flying screen when there is somewhere to go. */
export function showFlightTarget(name) {
  const takeOver = isTouchScreen() ? '스틱을 미세요' : 'W A S D를 누르세요';
  $('#flyhint').textContent = `${name}까지 스스로 날아갑니다. 직접 조종하려면 ${takeOver}`;
}

function distanceText(flight, target) {
  if (flight.short && flight.range > NEARLY_HOME) return '지금 돌아가세요';
  if (!target) return `기지 ${wholeNumber(flight.range)} m`;
  return `${target.name} ${wholeNumber(Math.hypot(target.x - flight.x, target.z - flight.z))} m`;
}

export function drawFlightGauges(flight) {
  if (!$('#flybat')) return;
  const { battery, hull } = flight.state;
  const target = flight.home ? null : flight.aim;
  $('#flybat').style.setProperty('--f', battery);
  $('.gaugebar').classList.toggle('low', flight.short);
  $('#flyhull').hidden = hull >= 1;
  $('#flyhull i').style.setProperty('--f', hull);
  $('#flyhome b').textContent = distanceText(flight, target);
  $('#flyhome').classList.toggle('aim', Boolean(target));
  $('.needle').style.transform = `rotate(${target ? flight.toward(target) : flight.bearing}rad)`;
  $('#flygo').setAttribute('aria-pressed', flight.home);
  $('#flygo').lastChild.textContent = flight.home ? '귀환 중' : '귀환';
  const { state } = flight;
  $('#flyguns').hidden = !state.armed;
  $('#flyfire').disabled = !state.missiles;
  $('#flyfire span').textContent = state.missiles ? `미사일 ${state.missiles}` : '미사일 없음';
  drawFlightHint(flight);
}

/** Names over the colonies, wherever they are on the screen. */
export function drawFlightNames(flight) {
  const { world } = flight;
  const shown = [];
  for (const { id, at, place } of flight.named) {
    const element = $(`.flynames [data-name="${id}"]`);
    if (!element) return;
    const [x, z] = at;
    const point = world.screen({ x, z }, world.ground.height(x, z) + NAME_HEIGHT);
    const away = flight.awayFrom(at);
    const isOnScreen = point.on && point.x > 0 && point.x < innerWidth && point.y < innerHeight;
    const isShown = isOnScreen && !(id === 'home' && away < AT_HOME);
    element.style.visibility = isShown ? '' : 'hidden';
    element.classList.toggle('foe', place.mood === 'foe');
    if (isShown) shown.push({ element, x: point.x, y: point.y, away });
  }
  spreadLabels(shown, { top: BELOW_GAUGES });
}

/** What to know before you shoot here. */
function warningOver({ below, fight, isArmed }) {
  if (!isArmed || !below) return '';
  if (fight) return '공격자는 빨간색입니다. 조준 고리를 맞추세요';
  if (below.place.shielded)
    return `방어막이 모든 것을 막습니다. 먼저 ${below.place.name}의 원자로를 부수세요`;
  if (below.place.ready) return `${below.place.name}이(가) 준비됐습니다. 아무것도 통하지 않습니다`;
  return below.place.mood === 'foe' ? '' : `${below.place.name}을(를) 쏘면 모든 합의가 깨집니다`;
}

/** Over a colony it says who is who. Otherwise it is gone once somebody takes the stick. */
function drawFlightHint({ missiles, touched, home }) {
  const hint = $('#flyhint');
  const warning = warningOver(missiles);
  if (warning) hint.textContent = warning;
  hint.classList.toggle('over-fire', Boolean(warning));
  hint.hidden = !warning && (touched || home);
}

/** How far the thumb is from the middle, never further than the edge of the stick. */
function thumbOffset(event, stick) {
  const box = stick.getBoundingClientRect();
  const x = event.clientX - box.left - box.width / 2;
  const y = event.clientY - box.top - box.height / 2;
  const scale = Math.min(1, STICK_RADIUS / (Math.hypot(x, y) || 1));
  return { x: x * scale, y: y * scale };
}
const axis = (offset) => (Math.abs(offset) < STICK_DEAD_ZONE ? 0 : offset / STICK_RADIUS);

function connectStick(flight) {
  const stick = $('#stick');
  const thumb = $('i', stick);
  let pointerId = null;
  const move = (event) => {
    if (event.pointerId !== pointerId) return;
    const { x, y } = thumbOffset(event, stick);
    thumb.style.transform = `translate(${x}px,${y}px)`;
    flight.home = false;
    flight.stick = { x: axis(x), y: axis(y) };
  };
  const release = (event) => {
    if (event.pointerId !== pointerId) return;
    pointerId = null;
    thumb.style.transform = '';
    flight.stick = { x: 0, y: 0 };
  };
  stick.addEventListener('pointerdown', (event) => {
    pointerId = event.pointerId;
    try {
      stick.setPointerCapture(pointerId);
    } catch {
      // a made-up pointer cannot be captured, and does not need to be
    }
    move(event);
  });
  stick.addEventListener('pointermove', move);
  stick.addEventListener('pointerup', release);
  stick.addEventListener('pointercancel', release);
}

/** Something that goes on for as long as the button is held. */
function connectHold(button, set) {
  button.addEventListener('pointerdown', () => set(true));
  for (const type of ['pointerup', 'pointercancel', 'pointerleave'])
    button.addEventListener(type, () => set(false));
}
