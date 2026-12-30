// Starting, stopping, and moving between windows.
import { placeById } from '../../viewmodel/place.js';
import { saves } from '../../data/saves.js';
import { toggleFold } from '../../view/fold.js';
import { clearNews } from '../../view/hud.js';

/** The map needs a moment to open before the camera can travel to a place on it. */
const MAP_OPENS_MS = 60;

export const menuCommands = (game, commands) => {
  const { ui, world, sim } = game;

  /** The map with nothing on top of it, looking at a place. A second id stands in if the first is not there. */
  function showOnMap(id, orElse, withCard) {
    game.carryOn();
    ui.open(
      'map',
      withCard === true ? [id, orElse].find((place) => placeById(game.state, place)) : undefined,
    );
    clearNews();
    setTimeout(
      () => world.map.watch(id, withCard) || (orElse && world.map.watch(orElse, withCard)),
      MAP_OPENS_MS,
    );
  }

  return {
    showOnMap,
    look: showOnMap,
    fold: toggleFold,
    resume() {
      const save = saves.read();
      if (!save) return;
      if (!game.resume(save)) {
        if (saves.isReadyMade) commands.again();
        else ui.showTitle(null, sim.sites());
        return;
      }
      if (game.state.raid) commands.alarm();
    },
    land(siteId) {
      game.start(siteId);
      game.stop('무사히 내려왔습니다', [
        '일곱 명의 사람과 로봇 하나. 모두를 살려 두고 지구와 교신하세요.',
        '오콩크워와 바스케스가 보안을 맡습니다. 로봇 리벳은 모든 일을 돕습니다.',
      ]);
    },
    again() {
      game.state = null;
      // a lost ready-made colony leads back to the player's own
      if (saves.isReadyMade) {
        saves.useOwn();
        ui.showTitle(saves.read(), sim.sites());
        return;
      }
      ui.showTitle(null, sim.sites());
      ui.showLandingSites();
    },
    /** 0, 1 or 4; -1 switches between stopped and the last speed. */
    speed(value) {
      const speed = Number(value);
      if (speed >= 0) game.setSpeed(speed);
      else game.setSpeed(game.speed ? 0 : game.lastSpeed);
    },
    see(name, arg, part) {
      game.carryOn();
      ui.open(name, arg, part);
    },
    recentre() {
      world.visit?.end();
      ui.root.classList.remove('visiting');
      ui.close();
      game.showBar();
      world.home(false);
    },
    tripDone() {
      game.carryOn();
      commands.celebrate();
    },
  };
};
