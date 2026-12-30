// Teams sent to other colonies, and prisoners on either side.
import { MISSION } from '../../content/rivals.js';
import { sim } from '../../data/sim.js';
import { isOverlayOpen } from '../../view/overlays.js';

const joinIds = (ids) => [...(ids || [])].join();

const DEPARTURES = {
  [MISSION.scout]: '조용히 떠났습니다. 3솔 뒤 귀환',
  [MISSION.attack]: '팀이 가고 있습니다. 5솔 뒤 귀환',
  [MISSION.help]: '지원이 가고 있습니다. 5솔 뒤 귀환',
};
const QUIET_DEPARTURE = '조용히 떠났습니다. 5솔 뒤 귀환';

/** Sending people out, and those who are caught on either side. */
export const missionCommands = (game) => {
  const { ui, world } = game;

  /** They take off here and come down there. Whoever is busy with something else is not dragged along. */
  function flyToTheFight(id) {
    ui.say('note', '경비병이 호퍼에 탔습니다. 2솔 뒤 귀환', { go: `visit|${id}` });
    world.travel(true, 'Hopper', () => {
      game.landingAt = id;
      if (!ui.sheet && !isOverlayOpen() && !game.raid && !game.flight) ui.open('visit', id);
    });
  }
  return {
    ransom: () => game.attempt(sim.ransom(), '풀려났습니다'),
    mission(id, kind) {
      const refusal = sim.sendMission(id, Number(kind), joinIds(ui.choice.team), ui.choice.building);
      if (refusal) {
        ui.say('fail', refusal);
        return;
      }
      ui.close();
      game.update();
      const isByHopper = game.state.missions.some((m) => m.hopper && m.rival === id);
      if (isByHopper && Number(kind) === MISSION.help) flyToTheFight(id);
      else ui.say('note', DEPARTURES[kind] || QUIET_DEPARTURE);
    },
    prisoner(fate) {
      const news = sim.prisoner(Number(fate));
      ui.close();
      if (news) ui.say('spy', news, { go: '' });
      game.update();
    },
  };
};
