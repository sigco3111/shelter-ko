// Who is listening for an order, and who the player just looked up.
import { drawFound, drawSquad, drawVisiting } from '../view/hud.js';
import { whereabouts } from '../viewmodel/people.js';

export class Selection {
  #game;
  #ids = new Set();
  /** Somebody the player asked to see. The camera follows them. */
  #lookedUpId = null;

  constructor(game) {
    this.#game = game;
  }

  get ids() {
    return [...this.#ids];
  }
  get isEmpty() {
    return this.#ids.size === 0;
  }
  has(id) {
    return this.#ids.has(id);
  }

  #isAvailable(id) {
    return this.#game.state.crew.some((c) => c.id === id && c.free);
  }

  toggle(id) {
    this.#lookedUpId = null;
    if (!this.#ids.delete(id) && this.#isAvailable(id)) this.#ids.add(id);
  }

  replaceWith(ids) {
    this.#lookedUpId = null;
    this.#ids = new Set(ids);
  }

  clear() {
    this.#ids.clear();
  }

  forget() {
    this.clear();
    this.#lookedUpId = null;
  }

  keepOnlyAvailable() {
    for (const id of this.#ids) if (!this.#isAvailable(id)) this.#ids.delete(id);
  }

  lookUp(id) {
    this.clear();
    this.#lookedUpId = id;
    this.showBar();
  }

  /** Everybody with a ring round their feet. */
  get marked() {
    return this.#lookedUpId ? [...this.#ids, this.#lookedUpId] : this.ids;
  }

  followLookedUp(world) {
    if (!this.#lookedUpId || world.map.on || !world.goal) return;
    const person = world.crew.people.get(this.#lookedUpId);
    if (person?.out) world.goal.t.set(person.x, 0, person.z);
  }

  showBar() {
    const { state, raid, world } = this.#game;
    if (!state) return;
    if (world.visit) {
      drawVisiting(world.visit);
      return;
    }
    const lookedUp = state.crew.find((c) => c.id === this.#lookedUpId);
    if (lookedUp && !raid && this.isEmpty) {
      drawFound(lookedUp, whereabouts(state, lookedUp));
      return;
    }
    this.#lookedUpId = null;
    drawSquad(
      state.crew.filter((c) => this.#ids.has(c.id)),
      this.#raidHint(raid),
    );
  }

  #raidHint(raid) {
    if (!raid?.here) return '';
    return this.isEmpty ? '대원을 탭해 명령하세요' : '땅이나 적을 탭하세요';
  }
}
