// The screen in a shootout: a ring to aim with, what you have left, and two buttons for the thumbs.
import { $, each } from './html.js';

const TURN_PER_PIXEL = 0.0042;
const HIT_MS = 130;

const isTouchScreen = () => matchMedia('(pointer: coarse)').matches;

const view = (most) => `<section class="shoot" id="shoot">
    <div class="ring" id="ring"><i></i><i></i><i></i><i></i></div>
    <div class="struck" id="struck"></div>
    <div class="shotbar"><span class="lives" id="lives">${each(Array.from({ length: most }), () => '<i></i>')}</span><span class="outlaws">무법자 <b id="outlaws"></b></span></div>
    <button class="pullback" data-do="pullBack">떠나기</button>
    <p class="flyhint" id="shoothint">${isTouchScreen() ? '왼쪽 엄지로 이동, 오른쪽으로 조준' : 'WASD 이동, 마우스 조준과 사격. R 재장전, C 숙이기, Esc 마우스 해제'}</p>
    <div class="stick" id="stick"><i></i></div>
    <button class="duck" id="duck">숙이기</button>
    <button class="reload" id="reload">재장전</button>
    <button class="shootkey" id="shootkey"><span><b id="ammo"></b><small id="ammoOf"></small></span></button></section>`;

/** How far this finger moved since last time. */
function dragOf({ pointerId, clientX, clientY }, last) {
  const before = last.get(pointerId);
  if (!before) return [0, 0];
  last.set(pointerId, [clientX, clientY]);
  return [clientX - before[0], clientY - before[1]];
}

/** Dragging anywhere turns the head, the fire button too, so one thumb can do both. */
function connectAim(root, fight) {
  const last = new Map();
  root.addEventListener('pointerdown', (event) => {
    if (event.target.closest('.pullback, .duck, .reload, .stick')) return;
    last.set(event.pointerId, [event.clientX, event.clientY]);
    const isMouse = event.pointerType === 'mouse';
    // the mouse stays in the window until Escape or the end
    if (isMouse) root.requestPointerLock?.()?.catch?.(() => {});
    if (isMouse || event.target.closest('#shootkey')) fight.isFiring = true;
    $('#shoothint').hidden = true;
  });
  root.addEventListener('pointermove', (event) => {
    const [dx, dy] = event.pointerType === 'mouse' ? [event.movementX, event.movementY] : dragOf(event, last);
    fight.turn(dx * TURN_PER_PIXEL, -dy * TURN_PER_PIXEL);
  });
  const lift = (event) => {
    last.delete(event.pointerId);
    if (event.pointerType === 'mouse' || event.target.closest('#shootkey')) fight.isFiring = false;
  };
  root.addEventListener('pointerup', lift);
  root.addEventListener('pointercancel', lift);
}

/** The left thumb pushes the knob the way it wants to go. */
function connectStick(stick, feet) {
  const knob = stick.firstElementChild;
  let thumb = null;
  const push = (event) => {
    if (event.pointerId !== thumb) return;
    const { left, top, width, height } = stick.getBoundingClientRect(),
      half = width / 2,
      x = (event.clientX - left - half) / half,
      y = (event.clientY - top - height / 2) / half,
      reach = Math.max(1, Math.hypot(x, y));
    feet.ask(-y / reach, x / reach);
    knob.style.translate = `${(x / reach) * half * 0.6}px ${(y / reach) * half * 0.6}px`;
  };
  const release = (event) => {
    if (event.pointerId !== thumb) return;
    thumb = null;
    feet.ask(0, 0);
    knob.style.translate = '';
  };
  stick.addEventListener('pointerdown', (event) => {
    if (thumb !== null) return;
    thumb = event.pointerId;
    stick.setPointerCapture(thumb);
    push(event);
  });
  stick.addEventListener('pointermove', push);
  stick.addEventListener('pointerup', release);
  stick.addEventListener('pointercancel', release);
}

export function openShootoutHud(fight) {
  $('#over').innerHTML = view(fight.most);
  connectAim($('#shoot'), fight);
  connectStick($('#stick'), fight.feet);
  $('#reload').addEventListener('pointerdown', () => fight.reload());
  $('#duck').addEventListener('pointerdown', () => fight.duck(!fight.isDucked));
}

export function drawShootout(fight) {
  if (!$('#shoot')) return;
  [...$('#lives').children].forEach((bar, i) => bar.classList.toggle('gone', i >= fight.health));
  $('#outlaws').textContent = fight.left + fight.standing().length;
  const isReloading = fight.reloading > 0;
  $('#ammo').textContent = isReloading ? '…' : Math.floor(fight.ammo);
  $('#ammoOf').textContent = `/${fight.gun.magazine}`;
  $('#reload').classList.toggle('low', !isReloading && fight.ammo <= fight.gun.magazine / 4);
  $('#reload').hidden = Boolean(fight.gun.cools);
  $('#reload').disabled = isReloading || fight.ammo === fight.gun.magazine;
  $('#duck').setAttribute('aria-pressed', fight.isDucked);
  $('#ring').classList.toggle('on', fight.nearestAngle() < 0.035);
  $('#ring').hidden = fight.isDucked;
}

/** The ring closes on a hit, and turns red when somebody goes down. */
export function showHit(isDown) {
  const ring = $('#ring');
  ring.classList.add(isDown ? 'down' : 'hit');
  setTimeout(() => ring.classList.remove('hit', 'down'), isDown ? HIT_MS * 3 : HIT_MS);
}

/** A red edge on the side it came from. `bearing`: 0 is straight ahead, clockwise. */
export function showHurt(bearing) {
  const edge = $('#struck');
  edge.style.setProperty('--at', `${Math.round(50 + Math.max(-1, Math.min(1, bearing)) * 50)}%`);
  edge.classList.remove('on');
  void edge.offsetWidth; // starts the fade again
  edge.classList.add('on');
}
