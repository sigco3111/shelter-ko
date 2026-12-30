// Trips, drones, and places away from home.
import { sim } from '../../data/sim.js';
import { tripTo } from '../../viewmodel/colony.js';
import { sols } from '../../viewmodel/format.js';

const joinIds = (ids) => [...(ids || [])].join();

export const travelCommands = (game) => {
  const { ui, world } = game;
  return {
    /** Sends them and gets on with things. */
    launch(siteId) {
      const { team, escort } = ui.choice;
      const refusal = sim.launch(siteId, joinIds(team), joinIds(escort));
      if (refusal) {
        ui.say('fail', refusal);
        return;
      }
      ui.close();
      game.refresh();
      const trip = tripTo(game.state, siteId);
      world.travel(true, trip.way);
      ui.say('note', `${sols(trip.sols)} 뒤 도착합니다`);
      game.save();
    },
    recallTrip: (siteId) => game.attempt(sim.recallTrip(siteId), '돌아서는 중입니다'),
    /** To a base of ours that raiders hold. */
    help(outpostId) {
      const refusal = sim.sendHelp(outpostId, joinIds(ui.choice.team));
      if (refusal) {
        ui.say('fail', refusal);
        return;
      }
      ui.say('note', '지원이 가고 있습니다');
      ui.close();
      game.update();
    },
    /** Sends a drone, which flies and reports by itself. */
    fly(siteId) {
      const refusal = sim.sendDrone(siteId);
      if (refusal) {
        ui.say('fail', refusal);
        return;
      }
      const go = `open|map|fly-${siteId}`;
      ui.say('note', '드론이 가고 있습니다. 2솔 뒤 보고합니다', { go });
      game.update();
      if (!world.map.on) ui.close();
    },
    /** Goes to look at a place of yours. */
    visit: (siteId) => ui.open('visit', siteId),
  };
};
