// Going into an outlaw camp in person. The clock of the colony waits until it is over.
import { sim } from '../../data/sim.js';
import { Shootout } from '../../scene/shootout.js';
import { listenToKeys } from '../../view/shootout-keys.js';
import { drawShootout, openShootoutHud, showHit, showHurt } from '../../view/shootout-hud.js';
import { clearOverlay } from '../../view/overlays.js';
import { campBeingWatched } from '../../viewmodel/gangs.js';
import { haulAlert } from '../../viewmodel/news.js';

export const shootoutCommands = (game) => {
  const { ui, world } = game;
  let stopListening = () => {};

  function close() {
    game.flight?.end();
    game.flight = null;
    stopListening();
    document.exitPointerLock?.();
    ui.root.classList.remove('flying');
    clearOverlay();
    game.isPaused = false;
    game.update();
  }

  function finish({ gang, shooter }, hasWon, down) {
    const isHurt = game.flight.health <= 0;
    const events = sim.finishShootout(gang.id, shooter.id, down, isHurt);
    close();
    for (const event of events) if (event.kind !== 'haul') ui.say(event.kind, event.text);
    game.save();
    const haul = events.find((event) => event.kind === 'haul');
    if (hasWon && haul) showHaul(haul);
    else if (isHurt)
      game.stop(`${shooter.name}이(가) 맞았습니다`, [
        gang.hunt
          ? '그들은 달아났고, 돌아오는 중입니다.'
          : '팀이 물러났습니다. 그들을 데리고 돌아옵니다.',
      ]);
    else ui.say('note', gang.hunt ? `${gang.leader}이(가) 달아났습니다` : '팀이 물러났습니다');
  }

  /** What they had on them, piece by piece. */
  function showHaul(haul) {
    const { title, lines, buttons } = haulAlert(haul, game.state);
    ui.say(haul.kind, haul.text);
    game.stop(title, lines, buttons);
  }

  return {
    /** `shooterId` is whose eyes it is. The best fighter there, unless somebody else is asked for. */
    shootout(gangId, shooterId) {
      const camp = campBeingWatched(game.state, gangId, shooterId);
      if (!camp || game.flight || game.raid) return;
      ui.close();
      clearOverlay();
      game.selection.clear();
      game.showBar();
      game.isPaused = true;
      ui.root.classList.add('flying');
      const fight = new Shootout(world, camp, {
        tick: drawShootout,
        hit: showHit,
        hurt: showHurt,
        over: (hasWon, down) => finish(camp, hasWon, down),
      });
      game.flight = fight;
      openShootoutHud(fight);
      stopListening = listenToKeys(fight);
    },
    /** Before anybody is hit the team simply does it without you. After that it counts as pulling back. */
    pullBack() {
      const { flight } = game;
      if (!flight) return;
      if (flight.down || flight.health < flight.most) flight.on.over(false, flight.down);
      else close();
    },
  };
};
