// The interface: which screen is open, what has been picked on it, and what the bars show.
// It reads the state and draws; everything that changes the game goes through the commands it is given.
import { Journal } from '../data/journal.js';
import { nextHint } from '../viewmodel/advice/index.js';
import { suggestedKey } from '../viewmodel/buildings.js';
import { rivalById, standingRivals } from '../viewmodel/colony.js';
import { statusLine, storeGauges } from '../viewmodel/hud.js';
import { mapFilters, visiblePlaces } from '../viewmodel/map-places.js';
import { $, icon } from './html.js';
import * as hud from './hud.js';
import { animatePresses, listenForCommands, listenForKeys, preventPageZoom } from './input.js';
import { clearOverlay, showGameOver } from './overlays.js';
import { MapPins, nearbyView } from './pins.js';
import { nearbyPlaces } from '../viewmodel/map-pins.js';
import { renderScreen } from './screens/index.js';
import { landingView, titleView } from './title.js';

const QUIET_KINDS = /^(fail|good|note)$/;
const ANSWER_MS = 9000;
/** How much more of the map must be explored before its gauge is drawn again. */
const EXPLORED_STEP = 0.004;

const newChoice = () => ({
  team: null,
  escort: new Set(),
  isPicking: false,
  isPickingGuards: false,
  missionKind: null,
  building: '',
  who: '',
  person: '',
  item: '',
});

const toggleIn = (set, id, most) => {
  if (!set.delete(id) && set.size < Number(most)) set.add(id);
};

export class UI {
  /**
   * `commands` change the game. `queries` ask it something without changing it:
   * forecast, teamWorth, pictureOf and shareExplored. `events` say what the player is looking at.
   */
  constructor(root, { commands, queries, events }) {
    this.root = root;
    this.queries = queries;
    this.events = events;
    this.pins = new MapPins(root);
    this.journal = new Journal();
    this.tabs = { crew: '', log: '', build: '' };
    this.filterKey = '';
    this.barSwappedAt = -Infinity;
    this.#reset();
    const own = this.#ownCommands();
    listenForCommands(
      root,
      (name, args) => (own[name] || commands[name])(...args),
      () => this.barSwappedAt,
    );
    listenForKeys({ onEscape: () => this.back(), onSpace: () => commands.speed(-1) });
    animatePresses();
    preventPageZoom();
  }

  #reset() {
    this.sheet = null;
    this.arg = null;
    this.part = null;
    this.mapList = '';
    this.under = null;
    /** Ids of places that share one spot on the map with the one being looked at. */
    this.nearby = [];
    this.choice = newChoice();
  }

  /** What buttons may ask of the interface itself. Every other command is about the game. */
  #ownCommands() {
    const redraw =
      (change) =>
      (...args) => {
        change(...args);
        this.fill({ isFresh: true });
      };
    const { tabs } = this;
    return {
      open: (...args) => this.open(...args),
      shut: () => this.back(),
      close: () => this.close(),
      section: (key) => this.showMapSection(key),
      site: (id) => this.showPlace(id),
      pin: (id) => this.tapPin(id),
      only: (key) => this.filterMap(key),
      pickSite: () => this.showLandingSites(),
      crewTab: redraw((key) => (tabs.crew = key)),
      estateTab: redraw((key) => (tabs.estate = key)),
      logPage: redraw((key) => (tabs.log = key)),
      buildTab: redraw((key) => {
        tabs.build = key || 'new';
        this.arg = null;
      }),
      pickBuilding: (key) => {
        this.arg = this.arg === key ? null : key;
        this.fill();
      },
      showPart: redraw((part) => {
        this.part = part;
        this.choice = newChoice();
      }),
      work: redraw((kind) => {
        this.choice = { ...newChoice(), missionKind: kind === '' ? null : Number(kind) };
      }),
      pickWho: redraw((who) => {
        this.choice.who = who;
        this.choice.person = '';
      }),
      choosePerson: redraw((id) => (this.choice.person = id)),
      huntWay: redraw((huntWay) => (this.choice = { ...newChoice(), huntWay })),
      huntBudget: redraw((amount) => (this.choice.budget = Number(amount))),
      choose: redraw((key, value) => (this.choice[key] = value)),
      showItem: redraw((item) => (this.choice.item = item)),
      aimAt: redraw((building) => (this.choice.building = building)),
      pickTeam: redraw(() => (this.choice.isPicking = !this.choice.isPicking)),
      seat: redraw((key) => (this.choice.isPickingGuards = key === 'guard')),
      escorts: redraw((id, most) => toggleIn(this.choice.escort, id, most)),
      sendOne: (id) => {
        this.choice.team = new Set([id]);
        this.#keepingScroll('.team', () => this.fill({ isFresh: true }));
      },
      toggle: (id, most) => {
        toggleIn(this.choice.team, id, most);
        this.#keepingScroll('.team', () => this.fill({ isFresh: true }));
      },
    };
  }

  // -------------------------------------------------------- before the game ---
  showTitle(save, sites, isReadyMade = false) {
    this.sites = sites;
    this.root.innerHTML = titleView(save, isReadyMade);
  }

  showLandingSites() {
    this.root.innerHTML = landingView(this.sites);
  }

  /** The empty bars, ready for a colony. */
  startGame(journalEntries) {
    this.#reset();
    this.journal = new Journal(journalEntries);
    this.answer = null;
    this.setBattle(null);
    this.#showMapBars(false);
    this.root.innerHTML = hud.hudView();
  }

  // ------------------------------------------------------------------- bars ---
  draw(state) {
    this.state = state;
    if (!$('#stores')) return;
    this.hint = nextHint(state);
    $('#cogbtn').classList.toggle('on', state.testing);
    hud.drawClock(state);
    $('#flybtn').hidden = !state.drones.ready;
    hud.drawStores(storeGauges(state));
    if (!this.isFighting) {
      hud.drawGoal(this.hint, statusLine(state));
      this.drawFilters();
    }
    this.fill();
  }

  /** The fight so far, or null when it is over. */
  setBattle(counts, rivalName) {
    const starts = counts && !this.isFighting;
    this.isFighting = Boolean(counts);
    this.root.classList.toggle('fighting', this.isFighting);
    if (starts) hud.clearNews();
    if (counts) hud.drawBattle(counts, rivalName);
  }

  setSpeed(speed) {
    for (const button of this.root.querySelectorAll('[data-speed]'))
      button.setAttribute('aria-pressed', button.dataset.speed === String(speed));
  }

  /**
   * One line of news. It also goes in the diary when it leads somewhere or matters later.
   * `isQuiet` keeps it to the diary alone. A report is what happened by itself: it waits its turn, while the answer
   * to a button is always seen at once.
   */
  say(kind, text, { go, fx, isQuiet = false, isReport = false } = {}) {
    if (!QUIET_KINDS.test(kind) || go !== undefined) {
      this.journal.add({ sol: this.state?.sol, kind, text, go, fx });
      if (this.sheet === 'log') this.journal.unreadCount = this.journal.newsCount = 0;
      hud.drawUnread(this.journal.newsCount);
    }
    if (!isQuiet) hud.showNews({ kind, text, go, fx, isReport });
  }

  /** What a neighbour said to the last thing you did, shown in the window where you did it. */
  setAnswer(rivalId, text, changes) {
    this.answer = { rivalId, text, changes, until: performance.now() + ANSWER_MS };
  }

  // -------------------------------------------------------------------- map ---
  drawFilters() {
    const filters = mapFilters(visiblePlaces(this.state), this.filterKey);
    this.filterKey = filters.active;
    this.drawnExplored = this.queries.shareExplored();
    hud.drawFilters(filters, this.drawnExplored);
  }

  filterMap(key) {
    this.filterKey = this.filterKey === key ? '' : key;
    this.drawFilters();
  }

  /** `points` are the places on the screen, or null while the map is closed. */
  drawPins(points) {
    if (!points) return this.pins.clear();
    if (Math.abs(this.queries.shareExplored() - (this.drawnExplored || 0)) > EXPLORED_STEP)
      this.drawFilters();
    return this.pins.draw(points, this.state, { selectedId: this.arg, filterKey: this.filterKey });
  }

  /** Opens the card. Where pins crowd together it also leads to the ones behind. */
  tapPin(id) {
    if (!this.nearby.includes(id)) this.nearby = this.pins.crowdAt(id);
    this.mapList = '';
    this.showPlace(id);
  }

  /** A tap on the ground of the map counts for the place that stands there. */
  tapMap(id) {
    if (id === 'base') this.close();
    else if (id) this.tapPin(this.pins.shownFor(id));
  }

  /** Opens the card of a place. With no id it shows the list, or the bare map. */
  showPlace(id) {
    if (id === this.state.city.id) {
      this.open('city');
      return;
    }
    if (this.sheet !== 'map') {
      this.open('map', id);
      return;
    }
    if (this.arg !== id) this.choice = newChoice();
    this.arg = id;
    if (!this.nearby.includes(id)) this.nearby = [];
    if (rivalById(this.state, id)) this.lastRivalId = id;
    $('#sheet').hidden = !id && !this.mapList;
    this.fill({ isFresh: true });
    this.events.onSelectPlace(id);
    this.#markMapSection();
  }

  /** The tabs under the map: the ground itself, the neighbours, places to go, and what is yours. */
  showMapSection(key) {
    if (key === 'cols') {
      this.#showNeighbours();
      return;
    }
    this.mapList = key === 'map' ? '' : key;
    this.showPlace(null);
    if (key === 'map') this.events.onWholeMap();
  }

  #showNeighbours() {
    const rivals = standingRivals(this.state);
    if (!rivals.length) {
      this.say('note', this.state.rivals.length ? '이곳에는 당신뿐입니다' : '아직 아무도 당신을 찾지 못했습니다');
      return;
    }
    const worst = [...rivals].sort((a, b) => a.relation - b.relation)[0];
    this.mapList = '';
    this.showPlace((rivals.find((r) => r.id === this.lastRivalId) || worst).id);
  }

  // ---------------------------------------------------------------- screens ---
  /** A city has a window of its own, not the card other places have. */
  #isCity = (id) => Boolean(id) && id === this.state?.city.id;

  /** Whatever opens over the map leaves it there, and closing goes back to it. */
  open(name, arg, part) {
    if (name === 'map' && this.#isCity(arg)) {
      this.open('map');
      name = 'city';
      arg = undefined;
    }
    this.under = this.#screenToReturnTo(name);
    this.mapList = name === 'map' && !arg ? part || '' : '';
    this.sheet = name;
    this.arg = arg;
    this.part = part;
    this.choice = newChoice();
    this.#prepareScreen(name, arg);
    this.#showMapBars(name === 'map' || (Boolean(this.under) && !/module|visit/.test(name)));
    const sheet = $('#sheet');
    sheet.innerHTML = '';
    sheet.hidden = name === 'map' && !arg && !this.mapList;
    if (!sheet.hidden) this.fill({ isFresh: true });
    sheet.scrollTop = 0;
    this.events.onScreen(name, this.arg);
    this.#markMapSection();
  }

  /** The list of what can be built, with nothing picked out: 'new' or 'up'. */
  showBuildMenu(tab) {
    if (this.sheet !== 'build') this.open('build');
    this.arg = null;
    this.tabs.build = tab;
    this.fill();
  }

  #screenToReturnTo(name) {
    if (name === 'map') return null;
    return this.sheet === 'map' ? { id: this.arg, mapList: this.mapList, part: this.part } : this.under;
  }

  #prepareScreen(name, arg) {
    if (name === 'crew' && arg) this.tabs.crew = arg === 'guard' ? 'guard' : '';
    if (name === 'log') {
      this.journal.markRead();
      hud.drawUnread(0);
    }
    if (name !== 'build') return;
    const selected = arg || suggestedKey(this.hint);
    this.tabs.build = selected ? '' : 'new';
    this.arg = selected;
  }

  /** The cross: puts away the card or window in front. On the map only "Back" leaves the map. */
  back() {
    // whoever went to see a place of theirs wants to see it
    if (this.sheet === 'visit') this.close();
    else if (this.under) {
      const { id, mapList, part } = this.under;
      this.open('map', id, id ? part : mapList);
      if (id) this.mapList = mapList;
      this.#markMapSection();
    } else if (this.sheet !== 'map' || (!this.arg && !this.mapList)) this.close();
    else {
      if (!this.arg) this.mapList = '';
      this.showPlace(null);
    }
  }

  close() {
    const wasOpen = this.sheet || this.root.classList.contains('mapping');
    this.sheet = this.under = null;
    this.mapList = '';
    const sheet = $('#sheet');
    if (sheet) {
      sheet.hidden = true;
      sheet.innerHTML = '';
    }
    this.#showMapBars(false);
    if (wasOpen) this.events.onScreen(null);
  }

  /** Draws the open screen again. A fresh one starts at the top; otherwise it stays where it was. */
  fill({ isFresh = false } = {}) {
    if (!this.sheet || (this.sheet === 'map' && !this.arg && !this.mapList)) return;
    const draw = () => {
      const { title, body, foot, className = '' } = renderScreen(this.sheet, this.state, this.#context());
      const sheet = $('#sheet');
      sheet.className = `sheet ${this.sheet} ${className}`;
      sheet.innerHTML = `<header><h2>${title}</h2><button data-do="shut" aria-label="닫기">${icon('close')}</button></header>${this.#nearbyRow()}<div class="body">${body}</div>${foot ? `<footer>${foot}</footer>` : ''}`;
    };
    try {
      if (isFresh) {
        draw();
        $('.tabs.cols [aria-pressed=true]')?.scrollIntoView({ block: 'nearest', inline: 'center' });
      } else this.#keepingScroll('#sheet .body', draw);
    } catch (error) {
      // never leave the last window's contents under a new name
      console.error(error);
      this.close();
    }
  }

  #nearbyRow() {
    const isCity = this.sheet === 'city' && Boolean(this.under) && !this.part;
    const id = isCity ? this.state.city.id : this.arg;
    if (!(isCity || this.sheet === 'map') || !this.nearby.includes(id)) return '';
    return nearbyView(nearbyPlaces(this.state, this.nearby, id));
  }

  #context() {
    const { arg, part, mapList, choice, tabs, hint, journal, queries, answer } = this;
    const isCurrent = answer && answer.rivalId === arg && performance.now() < answer.until;
    return { arg, part, mapList, choice, tabs, hint, journal, queries, answer: isCurrent ? answer : null };
  }

  #keepingScroll(selector, change) {
    const { scrollTop = 0, scrollLeft = 0 } = $(selector) || {};
    change();
    $(selector)?.scrollTo(scrollLeft, scrollTop);
  }

  /** The one place that says whether the map is on screen, so it can never be left half on. */
  #showMapBars(isOn) {
    if (this.root.classList.contains('mapping') !== isOn) {
      this.root.classList.toggle('mapping', isOn);
      this.barSwappedAt = performance.now();
    }
    if (!isOn) this.root.classList.remove('listing');
  }

  #currentMapSection() {
    if (this.sheet !== 'map') return '';
    if (this.mapList) return this.mapList;
    return standingRivals(this.state).some((r) => r.id === this.arg) ? 'cols' : 'map';
  }

  #markMapSection() {
    const current = this.#currentMapSection();
    this.root.classList.toggle('listing', Boolean(this.mapList) && !this.arg);
    for (const button of this.root.querySelectorAll('[data-sec]'))
      button.setAttribute('aria-pressed', button.dataset.sec === current);
  }

  gameOver(state) {
    this.close();
    clearOverlay();
    showGameOver(state);
  }
}
