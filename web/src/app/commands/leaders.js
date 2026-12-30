// Talking to another colony's leader, face to face.
import { SPEAK } from '../../content/leaders.js';
import { sim } from '../../data/sim.js';
import { isOverlayOpen } from '../../view/overlays.js';
import { outcomeText } from '../../viewmodel/audience.js';
import { relationChanges } from '../../viewmodel/changes.js';
import { rivalById } from '../../viewmodel/colony.js';

export const leaderCommands = (game) => {
  const { ui } = game;

  function openAudience(id) {
    if (isOverlayOpen()) game.carryOn();
    ui.open('map', id, 'talk');
    ui.choice.missionKind = SPEAK;
    ui.fill({ isFresh: true });
  }

  function speak(id, approach) {
    const before = game.state;
    const { name, leader } = rivalById(before, id);
    const reply = sim.speak(id, Number(approach));
    if (reply.why) {
      game.attempt(reply.why);
      return;
    }
    game.update();
    const changes = relationChanges(before, game.state, id, 1);
    // who they were when they said it: the subject may be another one by now
    ui.choice.said = { ...leader, ...reply, approach, changes };
    ui.say('deal', outcomeText(name, reply), { go: `open|map|${id}|talk`, fx: changes, isQuiet: true });
    ui.fill({ isFresh: true });
  }

  function takeAtWord(id) {
    ui.choice.missionKind = null;
    game.attempt(sim.takeAtWord(id), `${rivalById(game.state, id).name}와 전쟁 중입니다`);
  }

  return { openAudience, speak, takeAtWord };
};
