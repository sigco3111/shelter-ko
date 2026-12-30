// A building in the player's hand: where it fits, what it would cover, and putting it down.
import { sim } from '../data/sim.js';
import { DEFENCES } from '../content/buildings.js';
import { drawPlacing } from '../view/hud.js';

const INSTRUCTIONS = {
  Turret: '끌어다 놓으세요. 초록색이 사거리입니다',
  Watchtower: '끌어다 놓으세요. 원 안의 포는 더 멀리 쏩니다',
};
const DRAG_IT = '원하는 곳에 끌어다 놓으세요';
const FIRST_RADIUS = 21;
const SEARCH_STEPS = 40;
const SEARCH_ANGLE = 0.08;

/** Everything standing or going up. In test mode a building is finished the moment it is ordered. */
const idsIn = ({ projects, modules }) => [...projects, ...modules].map(({ id }) => id);

export class Placement {
  #game;
  #plan = null;
  #cameFromMenu = false;

  constructor(game) {
    this.#game = game;
  }

  get isActive() {
    return this.#plan !== null;
  }
  get kind() {
    return this.#plan?.kind;
  }

  /** Picks up a building that stands already. It keeps everything it has, and moving it is free. */
  beginMove(building) {
    const { world } = this.#game;
    const { x, z } = world.items.get(building.id);
    this.begin(building, [x, z]);
  }

  /** `plan` is { type, tier, kind }, and has an `id` when it is a building being moved. */
  begin(plan, from) {
    const { world, state, ui, selection } = this.#game;
    selection.clear();
    this.#cameFromMenu = ui.sheet === 'build';
    ui.close();
    this.#plan = plan;
    world.home(false);
    const design = state.catalog.find((b) => b.kind === plan.kind && b.tier === plan.tier);
    world.lift(plan.id ?? null);
    world.hold(plan.kind, design?.range, plan.id && plan.tier);
    const spot = from ?? this.#firstSpot();
    this.moveTo(...spot);
    world.over(...spot);
  }

  /** Moves it, and shows what it would cover from there. */
  moveTo(x, z) {
    if (!this.isActive || x == null) return;
    const { world, state } = this.#game;
    const spot = world.plan.nearestFit(this.kind, x, z);
    world.moveGhost(spot?.x ?? x, spot?.z ?? z, spot?.slot ?? null);
    world.coverage(state, null, true);
    this.#game.showBar();
  }

  /** Builds it where it stands. */
  confirm() {
    const { world, state, ui } = this.#game;
    const spot = world.ghost;
    if (!this.isActive || !spot?.ok) return;
    const { x, z, slot } = spot;
    world.ping(x, z);
    if (this.#plan.id) {
      this.#putDown(this.#plan.id, slot);
      return;
    }
    const known = new Set(idsIn(state));
    const refusal = sim.build(this.#plan.type, this.#plan.tier);
    if (refusal) {
      ui.say('fail', refusal);
      return;
    }
    const id = idsIn(sim.state()).find((other) => !known.has(other));
    if (id) world.slots[id] = slot;
    this.cancel();
    ui.say('note', '건설을 시작했습니다');
    this.#game.update();
    if (this.#cameFromMenu) ui.showBuildMenu('new');
  }

  #putDown(id, slot) {
    const { world, ui } = this.#game;
    world.slots[id] = slot;
    world.lift(null);
    world.buildings.takeDown(id); // the next look at the state puts it up again where it belongs now
    this.cancel();
    this.#game.update();
    ui.say('note', '옮겼습니다');
  }

  cancel() {
    const { world, state } = this.#game;
    this.#plan = null;
    world.lift(null);
    world.hold(null);
    if (state) world.coverage(state);
    world.select(null);
  }

  showBar() {
    drawPlacing(
      INSTRUCTIONS[this.kind] || DRAG_IT,
      this.#game.world.ghost?.ok,
      this.#plan.id ? '여기로 이동' : '여기 건설',
    );
  }

  /** A sensible place to start from. Guns: the side the next raid comes from. The rest: the plan of the base. */
  #firstSpot() {
    const { plan, threat = 0 } = this.#game.world;
    if (!DEFENCES.has(this.kind)) {
      const { x, z } = plan.spotOf(plan.bestPlot(this.kind));
      return [x, z];
    }
    const at = (angle) => [Math.cos(angle) * FIRST_RADIUS, -Math.sin(angle) * FIRST_RADIUS];
    for (let step = 0; step < SEARCH_STEPS; step++) {
      const side = step % 2 ? 1 : -1;
      const spot = at(threat + side * step * SEARCH_ANGLE);
      if (plan.nearestFit(this.kind, ...spot)) return spot;
    }
    return at(threat);
  }
}
