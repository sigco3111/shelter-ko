// When raiders come: they drive in, people fight, and it is over.
import { Raid } from '../../scene/raid.js';
import { clearOverlay } from '../../view/overlays.js';
import { relationChanges } from '../../viewmodel/changes.js';

const FASTEST_IN_BATTLE = 2;

export const raidCommands = (game, commands) => {
  const { ui, world, selection } = game;

  function reportOutcome(events, headline, before) {
    for (const event of events) {
      const raider = event === headline && game.state.rivals.find((r) => event.text.includes(r.name));
      ui.say(event.kind, event.text, {
        go: event.kind === 'level' ? 'open|crew' : '',
        fx: raider ? relationChanges(before, game.state, raider.id) : [],
        isQuiet: true,
      });
    }
  }

  return {
    /** They are here. Nothing pops up: the vehicles drive in and the banner says how many. */
    alarm() {
      world.visit?.end();
      ui.root.classList.remove('visiting');
      ui.close();
      clearOverlay();
      game.isPaused = false;
      game.raiderName = game.state.raid.rival;
      selection.clear();
      game.placement.cancel();
      if (!game.speed || game.speed > FASTEST_IN_BATTLE) game.setSpeed(1);
      const raid = new Raid(world, game.state.raid);
      game.raid = raid.done ? null : raid;
      game.showBar();
    },
    skipFight() {
      if (game.raid) commands.endRaid();
    },
    endRaid() {
      const before = game.state;
      const events = game.raid.end();
      const headline = events.find((e) => /raid|broke/.test(e.text)) || events[0];
      game.raid = null;
      ui.setBattle(null);
      selection.clear();
      game.update();
      reportOutcome(events, headline, before);
      world.home(false);
      if (game.state.over) return;
      const others = events.filter((e) => e !== headline).map((e) => e.text);
      game.stop(headline?.text || '습격이 끝났습니다', others);
    },
  };
};
