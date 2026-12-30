// At the card table in the city's bar. The colony waits until you stand up.
import { sim } from '../data/sim.js';
import { REACH } from '../scene/map/places.js';
import { chat, coverUp, drawTable, openTableHud } from '../view/city-hud.js';
import { clearOverlay } from '../view/overlays.js';
import { leaderName } from '../viewmodel/leaders.js';
import { onBearing } from '../viewmodel/map-places.js';

const FRAMES = 4,
  LONGEST_WAIT = 900; // ms

const spotOf = ({ angle, distance }) => {
  const { x, y } = onBearing(angle, distance);
  return { x: x * REACH, z: -y * REACH };
};

/** What lies on the card table. Somebody who runs a colony is there under their own name. */
function readTable({ rivals }) {
  const table = sim.table();
  for (const guest of table.guests ?? [])
    if (guest.kind === 'leader') guest.name = leaderName(rivals.find((r) => r.id === guest.id));
  return table;
}

/** Until the picture has been drawn a few times. A page in the background draws none. */
const untilDrawn = () =>
  Promise.race([
    new Promise((resolve) => setTimeout(resolve, LONGEST_WAIT)),
    new Promise((resolve) => {
      let left = FRAMES;
      const next = () => (left-- ? requestAnimationFrame(next) : resolve());
      next();
    }),
  ]);

export class TableVisit {
  #game;
  /** What lies on the card table, as the rules have it. */
  #table = null;
  #heard = '';
  #isOnTheWay = false;

  constructor(game) {
    this.#game = game;
  }

  /** Puts the table away. */
  #clear() {
    const game = this.#game;
    game.flight?.end();
    game.flight = null;
    clearOverlay();
  }

  #enter(scene) {
    const game = this.#game;
    game.flight = scene;
    game.isPaused = true;
    game.ui.root.classList.add('flying');
  }

  /** Keeps everything covered while `arrive` loads and builds the table. */
  async #travel(arrive) {
    if (this.#isOnTheWay) return;
    this.#isOnTheWay = true;
    const uncover = coverUp();
    try {
      await arrive();
      await untilDrawn();
    } catch (error) {
      console.error(error);
      this.leave();
      this.#game.ui.say('fail', '테이블을 불러오지 못했습니다. 다시 시도하세요');
    } finally {
      this.#isOnTheWay = false;
      uncover();
    }
  }

  showTable() {
    return this.#travel(() => this.#buildTable());
  }

  /** `andThen` opens whatever should be on screen again, before the cover comes off. */
  standUp(andThen) {
    return this.#travel(() => {
      this.leave();
      andThen();
    });
  }

  leave() {
    const game = this.#game;
    this.#clear();
    game.ui.root.classList.remove('flying');
    game.isPaused = false;
    game.update();
  }

  async #buildTable() {
    const { CardTable } = await import('../scene/city/table.js');
    this.#clear();
    this.#table = readTable(this.#game.state);
    this.#heard = this.#table.heard;
    const { world, state } = this.#game;
    const eyes = new CardTable(world, spotOf(state.city), this.#table.guests, {
      settled: () => this.#settle(),
    });
    this.#enter(eyes);
    openTableHud();
    drawTable(this.#table, false);
  }

  /** The cards lie still: now it can be said how it went. */
  #settle() {
    const table = this.#table;
    drawTable(table, false);
    chat(table, table.heard && table.heard !== this.#heard);
    this.#heard = table.heard;
  }

  get canPlay() {
    const { flight } = this.#game;
    return Boolean(flight?.show) && !flight.isBusy;
  }

  /** One move at the table, and the cards that come of it. */
  play(refusal) {
    const game = this.#game;
    if (refusal) {
      game.ui.say('fail', refusal);
      return;
    }
    this.#table = readTable(game.state);
    drawTable(this.#table, true);
    game.flight.show(this.#table);
    // a bet cannot be undone by closing the page
    game.save();
  }
}
