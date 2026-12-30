// The bars round the edge of the screen.
import { EVENTS_BY_WEIGHT } from '../content/events.js';
import { toneOf } from '../viewmodel/log.js';
import { drawFold } from './fold.js';
import { $, changeChips, each, esc, icon, solidSign, when } from './html.js';
import { res, season } from '../ko.js';

const LINK_MS = 6000;
const NOTE_MS = 3000;
const FADE_MS = 500;
const SPEEDS = [
  ['0', 'pause', '일시정지'],
  ['1', 'play', '보통 속도'],
  ['4', 'fast', '빠르게'],
];
const MAP_SECTIONS = [
  ['map', '지도'],
  ['cols', '콜로니'],
  ['places', '장소'],
  ['own', '내 것'],
  ['wanted', '수배자'],
];

const speedButton = ([value, iconName, label]) =>
  `<button data-do="speed|${value}" data-speed="${value}" aria-label="${label}">${icon(iconName)}</button>`;
const sectionButton = ([key, label]) =>
  `<button data-do="section|${key}" data-sec="${key}">${label}</button>`;
const closeButton = (label) =>
  `<button class="x" data-do="dismiss" aria-label="${label}">${icon('close')}</button>`;

export function hudView() {
  return `<header class="top"><div class="stores" id="stores"></div></header>
    <div class="goal" id="goal"></div><div class="pins" id="pins"></div><div class="filters" id="filters"></div><div class="toasts" id="log" aria-live="polite"></div><div class="badges" id="badges"></div>
    <div class="side">
      <button data-do="fold" id="foldbtn"></button>
      <button data-do="recentre" aria-label="기지로">기지</button>
      <button data-do="open|log" aria-label="무슨 일이 있었나" id="logbtn">기록</button>
      <button data-do="pilot" aria-label="드론 조종" id="flybtn" hidden>드론</button>
      <button data-do="open|settings" id="cogbtn">설정</button>
    </div>
    <div class="squad" id="squad" hidden></div>
    <nav class="dock"><button data-do="open|build">${solidSign('build')}건설</button><button data-do="open|crew">${solidSign('crew')}대원</button><button data-do="open|estate">${solidSign('town')}건물</button><button data-do="open|map">${solidSign('map')}지도</button>
      <div class="clock"><button class="when" data-do="open|stock|Power"><b id="sol"></b><small id="season"></small></button><div>${each(SPEEDS, speedButton)}</div></div></nav>
    <nav class="mapdock"><button data-do="close">뒤로</button>${each(MAP_SECTIONS, sectionButton)}</nav>
    <section class="sheet" id="sheet" hidden></section><div id="over"></div>`;
}

/** The sol, and what it is like outside. */
export function drawClock({ sol, weather }) {
  $('#sol').textContent = `${sol}솔`;
  $('#season').innerHTML = `<span>${season(weather.season)}</span> ${weather.temp}°C`;
  $('.when').setAttribute('aria-label', `${sol}솔. ${season(weather.season)}, 바깥 ${weather.temp}도`);
}

function gaugeView(store) {
  const { name, amount, change, trend, lowText, share, description } = store;
  return `<button data-do="open|stock|${name}" class="${name}${lowText ? ' low' : ''}" aria-label="${esc(res(name))} ${esc(description)}"><span>${esc(res(name))}</span><b>${amount}</b><small class="${trend}">${lowText || change}</small><i style="--f:${share}"></i></button>`;
}

export function drawStores(gauges) {
  const stores = $('#stores');
  stores.style.setProperty('--n', gauges.length);
  stores.innerHTML = each(gauges, gaugeView);
}

function hintMood({ bad, wait, opt }) {
  if (bad) return ' bad';
  return wait || opt ? ' later' : '';
}

function hintView(hint) {
  const arrow = hint.wait && !hint.still ? 'fast' : 'right';
  const hush = `<button class="hush" data-do="mute|${hint.opt}" aria-label="다시 제안하지 않기">${icon('close')}</button>`;
  return `<div class="tip"><button class="step${hintMood(hint)}" data-do="${hint.do}"><span><b>${esc(hint.text)}</b>${when(hint.sub, `<small>${esc(hint.sub)}</small>`)}</span>${icon(arrow)}</button>${when(hint.opt, hush)}</div>`;
}

function statusView({ goals, people, robots, approval, warning, underWay, outposts }) {
  const done = goals.filter(Boolean).length;
  const chip = ({ go, label, text }) =>
    `<button class="field" data-do="${go}" aria-label="${esc(label)}">${esc(text)}</button>`;
  return `<div class="chips">${when(warning, `<b class="storm">${warning}</b>`)}<button class="field" data-do="open|goals">목표 ${done}/${goals.length}</button><button class="field people" data-do="open|crew" aria-label="${people}명과 로봇 ${robots}대. ${approval.word}">${people}명 <span class="mood ${approval.mood}">${approval.short}</span></button>${each(underWay, chip)}${each(outposts, chip)}</div>`;
}

/** Only when something changed, and with the row of chips where the finger left it. */
function redrawGoal(html) {
  const goal = $('#goal');
  if (goal.dataset.said === html) return;
  const scrolled = $('.chips', goal)?.scrollLeft ?? 0;
  goal.dataset.said = html;
  goal.innerHTML = html;
  const chips = $('.chips', goal);
  if (chips) chips.scrollLeft = scrolled;
}

export function drawGoal(hint, status) {
  drawFold(hint);
  redrawGoal(hintView(hint) + statusView(status));
}

/** The fight so far, where the hint usually is. */
export function drawBattle(counts, rivalName) {
  const text = counts.coming
    ? `${counts.foes}명이 ${counts.fly ? '호퍼' : '로버'}로 옵니다`
    : `${counts.foes}명 공격, ${counts.ours}명 방어`;
  const html = `<div class="step bad"><span><b>${esc(rivalName)} 습격</b><small>${text}</small></span><button data-do="skipFight">건너뛰기</button></div>`;
  redrawGoal(html);
}

/** What the map shows, and what the colours mean. */
export function drawFilters({ options }, shareExplored) {
  const button = ({ key, label, icon: iconName, isActive }) =>
    `<button class="f${key}" data-do="only|${key}" aria-pressed="${isActive}">${icon(iconName)}${label}</button>`;
  const html = `<span class="known">탐사함<i style="--f:${shareExplored.toFixed(2)}"></i></span>${each(options, button)}`;
  const filters = $('#filters');
  if (filters.dataset.shown === html) return;
  filters.dataset.shown = html;
  filters.innerHTML = html;
}

// ----------------------------------------------------- the bar over the dock ---
function showBar(html) {
  const bar = $('#squad');
  if (!bar) return;
  bar.hidden = !html;
  bar.innerHTML = html;
}

/** Who is taking orders. */
export function drawSquad(people, hint) {
  if (!people.length && !hint) return showBar('');
  const person = ({ id, name }) => `<button data-do="pickOne|${id}">${esc(name)}${icon('close')}</button>`;
  return showBar(
    `${each(people, person)}<p>${hint || '땅이나 건물을 탭하세요'}</p>${when(people.length, closeButton('취소'))}`,
  );
}

/** Found them: who it is, where, and a way to everything else about them. */
export const drawFound = ({ id, name }, whereabouts) =>
  showBar(
    `<p><b>${esc(name)}</b> ${esc(whereabouts)}</p><button class="put" data-do="open|member|${id}">인물 정보</button>${closeButton('닫기')}`,
  );

/** Looking round another place of ours, with nothing in the way. */
export const drawVisiting = ({ name, site }) =>
  showBar(
    `<p><b>${esc(name)}</b></p><button class="put" data-do="visit|${site}">관리</button><button class="put plain" data-do="recentre">기지로</button>`,
  );

/** The building in the player's hand: what the colour means, and the button that puts it down. */
export const drawPlacing = (instruction, fits, label) =>
  showBar(
    `<p>${fits ? instruction : '거기에는 자리가 없습니다. 빈 곳으로 끌어다 놓으세요'}</p><button class="put" data-do="placeHere" ${fits ? '' : 'disabled'}>${label}</button>${closeButton('취소')}`,
  );

/** Progress and trouble, pinned over buildings: [{ x, y, kind, text, f }]. */
export function drawBadges(badges) {
  const holder = $('#badges');
  if (!holder) return;
  while (holder.children.length < badges.length) holder.append(document.createElement('span'));
  while (holder.children.length > badges.length) holder.lastChild.remove();
  badges.forEach((badge, index) => {
    const element = holder.children[index];
    element.className = badge.kind;
    element.style.setProperty('--f', badge.f ?? 1);
    if (element.textContent !== badge.text) element.textContent = badge.text;
    element.style.transform = `translate(${badge.x.toFixed(1)}px,${badge.y.toFixed(1)}px) translate(-50%,-100%)`;
  });
}

/** One small line at a time. A less important report never pushes out something that matters more. */
export function showNews({ kind, text, go, fx, isReport }) {
  const holder = $('#log');
  const weight = EVENTS_BY_WEIGHT.indexOf(kind);
  if (!holder || weight < 0) return;
  const current = holder.firstChild;
  const isOutranked = current && Number(current.dataset.weight) < weight;
  if (isReport && isOutranked && !current.classList.contains('out')) return;
  const line = document.createElement(go ? 'button' : 'div');
  line.className = `${kind} ${toneOf({ kind, text })}`;
  line.dataset.weight = weight;
  line.innerHTML = `<span>${esc(text)}${changeChips(fx)}</span>`;
  if (go) line.dataset.do = go;
  holder.replaceChildren(line);
  const duration = go ? LINK_MS : NOTE_MS;
  setTimeout(() => line.classList.add('out'), duration);
  setTimeout(() => line.remove(), duration + FADE_MS);
}

export const clearNews = () => $('#log')?.replaceChildren();

export function drawUnread(count) {
  const button = $('#logbtn');
  if (button) button.dataset.n = count > 99 ? '99' : count || '';
}
