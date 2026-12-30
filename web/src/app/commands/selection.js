// The people the player has picked, and the spot or building they are sent to.
import { ORDER } from '../../content/people.js';
import { sim } from '../../data/sim.js';
import { asLabel } from '../../viewmodel/format.js';

const LONGEST_NAMES = 33;

function sendToWork({ world }, ids, { target, order, verb }) {
  for (const id of ids) {
    sim.order(id, order);
    world.crew.sendTo(id, target.id);
  }
  return { text: `${verb} ${target.name.toLowerCase()}` };
}

function sendInside({ world }, ids, building) {
  let refusal = '';
  const sent = ids.slice(0, building.slots).filter((id) => {
    refusal = sim.post(id, building.id);
    if (!refusal) world.crew.sendTo(id, building.id);
    return !refusal;
  });
  return sent.length ? { text: `${building.name}으로` } : { refusal };
}

/** Everyone after the first stands a little further out, in a spiral. */
function spotInGroup(index, x, z) {
  const angle = index * 2.4;
  const distance = index ? 0.9 + index * 0.25 : 0;
  return [x + Math.cos(angle) * distance, z + Math.sin(angle) * distance];
}

function sendToGuard({ world }, ids, x, z) {
  let count = 0;
  let refusal = '';
  for (const id of ids) {
    const reason = sim.order(id, ORDER.guard);
    if (reason) refusal = reason;
    else if (world.crew.send(id, ...spotInGroup(count, x, z))) count++;
  }
  return count ? { text: '그 지점을 지키는 중' } : { refusal: asLabel(refusal) || '그곳에 갈 수 없습니다' };
}

function sendTo(game, ids, { targetId, x, z }) {
  const project = game.state.projects.find((p) => p.id === targetId);
  if (project) return sendToWork(game, ids, { target: project, order: ORDER.workshop, verb: 'building' });
  const building = game.state.modules.find((m) => m.id === targetId);
  if (building && !building.ok)
    return sendToWork(game, ids, { target: building, order: ORDER.repairs, verb: 'repairing' });
  return building?.slots ? sendInside(game, ids, building) : sendToGuard(game, ids, x, z);
}

function namesOf(state, ids) {
  const names = ids.map((id) => state.crew.find((c) => c.id === id)?.name).join(' and ');
  return names.length > LONGEST_NAMES ? '그들' : names;
}

export const selectionCommands = (game) => {
  const { ui, world, selection } = game;
  return {
    /** Adds or drops one person. From their card, the card gets out of the way first. */
    pickOne(id, from) {
      if (from) {
        ui.close();
        selection.clear();
      }
      selection.toggle(id);
      game.showBar();
    },
    dismiss() {
      selection.forget();
      world.select(null);
      game.placement.cancel();
      game.showBar();
    },
    /** The selected people go to a spot, or into a building. */
    send(targetId, x, z) {
      const { ids } = selection;
      if (game.raid) {
        game.raid.order(ids, x, z);
        world.ping(x, z);
        return;
      }
      const { text, refusal } = sendTo(game, ids, { targetId, x, z });
      if (refusal) {
        ui.say('fail', refusal);
        return;
      }
      ui.say('note', `${namesOf(game.state, ids)}: ${text}`);
      const item = world.items.get(targetId);
      world.ping(item?.x ?? x, item?.z ?? z);
      selection.clear();
      game.update();
    },
  };
};
