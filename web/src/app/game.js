// One game being played: the latest state, the clock, and what the player is in the middle of.
// Commands change it through the simulation; refresh() then shows the result everywhere.
import { ORDER } from '../content/people.js';
import { saves } from '../data/saves.js';
import { sim } from '../data/sim.js';
import { siteName } from '../viewmodel/format.js';
import { railLines } from '../viewmodel/outposts.js';
import { visiblePlaces } from '../viewmodel/map-places.js';
import { clearOverlay, showAlert } from '../view/overlays.js';
import { exploredGround } from './explored.js';
import { rememberHint } from '../viewmodel/advice/fatigue.js';
import { Placement } from './placement.js';
import { Selection } from './selection.js';
import { StoreWarnings } from './store-warnings.js';

const UNLIMITED = 99999;
const START_OF_DAY = 0.12;

/** Everything about a game that the rules do not keep. */
const metaFrom = ({ siteId, seed, won, settled, log, posts, flown, air, muted, hinted, hints }) => ({
  siteId,
  seed,
  won,
  settled,
  log,
  posts,
  flown,
  air,
  muted,
  hinted,
  hints,
});

export class Game {
  constructor(world) {
    this.world = world;
    this.sim = sim;
    this.ui = null;
    this.state = null;
    this.meta = null;
    this.raid = null;
    this.flight = null;
    /** The part of the current sol that has passed, from 0 to 1. */
    this.clock = 0;
    this.speed = 1;
    this.lastSpeed = 1;
    /** Time stands still while a window is open. */
    this.isPaused = true;
    this.breakthroughs = [];
    this.newcomers = [];
    /** What happened on the sol of a raid. It is told when the fight is over. */
    this.untold = [];
    this.selection = new Selection(this);
    this.placement = new Placement(this);
    this.warnings = new StoreWarnings();
  }

  // ------------------------------------------------------- starting a colony ---
  start(siteId) {
    saves.useOwn();
    this.meta = { siteId, seed: Math.floor(Math.random() * 1e9) };
    this.world.slots = {};
    sim.start(siteId, this.meta.seed);
    this.#enter();
    this.save();
  }

  /** Whether the save could be opened. */
  resume(save) {
    try {
      sim.load(save.snap);
    } catch (error) {
      console.error(error);
      saves.clear();
      return false;
    }
    this.meta = metaFrom(save);
    this.world.slots = save.slots || {};
    this.#enter();
    return true;
  }

  #enter() {
    const { world, meta } = this;
    this.#clearWorld();
    world.ground.build(meta.siteId, meta.seed);
    this.ui.startGame(meta.log || []);
    this.state = this.#readState();
    this.#showKnownGround({ isOldNews: true });
    this.refresh();
    this.#returnGuardsToTheirSpots();
    world.crew.populate();
    world.arrive();
    this.isPaused = false;
    this.clock = 0;
    world.time = START_OF_DAY;
    this.setSpeed(1);
    this.warnings.startFrom(this.state);
  }

  #clearWorld() {
    const { world } = this;
    world.items.forEach((item) => world.base.remove(item.group));
    world.items.clear();
    world.visit?.end();
    this.ui.root.classList.remove('visiting');
    world.map.close();
    world.map.clear();
    world.map.forget();
    world.fence(false);
    world.siren.stop();
    world.trip = null;
    world.lander = null;
    this.raid = null;
    this.flight?.end();
    this.flight = null;
    this.breakthroughs = [];
    this.newcomers = [];
    this.untold = [];
    this.selection.forget();
    this.placement.cancel();
  }

  #returnGuardsToTheirSpots() {
    for (const [id, spot] of Object.entries(this.meta.posts || {})) {
      const person = this.world.crew.people.get(id);
      if (person?.c.order === ORDER.guard) person.hold = spot;
    }
  }

  // ---------------------------------------------------------------- showing ---
  /** Reads the state again and shows it everywhere. */
  refresh() {
    const { world, ui } = this;
    this.state = this.#readState();
    const { state } = this;
    world.gone = new Set([
      ...state.trips.map((trip) => trip.way),
      ...(state.missions.some((mission) => mission.hopper) ? ['Hopper'] : []),
    ]);
    world.sync(state);
    world.parked();
    this.selection.keepOnlyAvailable();
    this.showBar();
    ui.draw(state);
    if (this.meta) rememberHint(this.meta, ui.hint, state.sol);
    if (world.moved) {
      world.moved = false;
      ui.say('good', '공간을 내려고 성벽이 밖으로 밀려났습니다');
    }
    world.map.sync(visiblePlaces(state), state.reachRadius, state.siteId);
    this.#showKnownGround();
    world.map.showRails(railLines(state));
    world.map.showUnrest(state.rivals.filter((r) => r.revolt).map((r) => r.id));
    if (state.over) this.#lose();
  }

  /** New ground opens up slowly; old news is simply there. */
  #showKnownGround({ isOldNews = false } = {}) {
    const { map } = this.world;
    map.uncover(exploredGround(this.state, map, this.meta?.air), isOldNews);
  }

  #readState() {
    const state = sim.state();
    if (state.testing)
      for (const stock of state.resources) if (/Materials|Stone/.test(stock.name)) stock.amount = UNLIMITED;
    const { flown = -99, muted = [], hinted = {}, hints = 'all' } = this.meta || {};
    return Object.assign(state, {
      flown,
      muted,
      hinted,
      hints,
      isReadyMade: saves.isReadyMade,
      hasReadyMade: saves.hasReadyMade(),
    });
  }

  #lose() {
    this.isPaused = true;
    saves.clear();
    this.ui.gameOver(this.state);
  }

  save() {
    const { state, world, ui, meta } = this;
    const snap = sim.save();
    if (!snap || !state || state.over) return;
    const standing = [...world.crew.people.values()].filter((p) => p.hold);
    saves.write({
      ...meta,
      snap,
      slots: world.slots,
      log: ui.journal.entries,
      posts: Object.fromEntries(standing.map((p) => [p.id, p.hold])),
      sol: state.sol,
      site: siteName(state.site),
    });
  }

  /** After anything that changed the colony. */
  update({ isScreenFresh = false } = {}) {
    this.refresh();
    this.save();
    if (isScreenFresh) this.ui.fill({ isFresh: true });
  }

  /** Shows why something was refused, or that it worked. Answers whether it worked. */
  attempt(refusal, success) {
    this.ui.say(refusal ? 'fail' : 'good', refusal || success);
    this.refresh();
    if (!refusal) this.save();
    return !refusal;
  }

  /** The bar that says who is listening for an order, or what is about to be placed. */
  showBar() {
    if (this.placement.isActive) this.placement.showBar();
    else this.selection.showBar();
  }

  // ------------------------------------------------------------------- time ---
  setSpeed(speed) {
    if (speed) this.lastSpeed = speed;
    this.speed = speed;
    this.ui.setSpeed(speed);
  }

  /** Stops the clock and says why. */
  stop(title, lines, buttons) {
    this.ui.close();
    this.isPaused = true;
    showAlert(title, lines, buttons);
  }

  /** Puts away whatever window stopped the clock. */
  carryOn() {
    clearOverlay();
    this.isPaused = false;
  }
}
