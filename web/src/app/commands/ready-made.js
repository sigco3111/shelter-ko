// The ready-made colony of test mode, and the way back to the player's own.
import readyMade from '../../content/ready-made.json';
import { saves } from '../../data/saves.js';

export const readyMadeCommands = (game, commands) => {
  const { ui } = game;
  /** Whether another colony can be opened now; says why not. */
  const canLeave = () => {
    const isBusy = Boolean(game.raid || game.flight);
    if (isBusy) ui.say('fail', '전투나 비행 중에는 할 수 없습니다');
    return !isBusy;
  };
  /** The ready-made colony as it was left, with whatever was done there. */
  const goOn = () => {
    game.save();
    saves.useReadyMade();
    ui.close();
    commands.resume();
  };
  const startAfresh = () => {
    if (!canLeave()) return;
    game.save();
    saves.useReadyMade();
    ui.close();
    if (game.resume(structuredClone(readyMade))) game.save();
    else commands.backToOwn();
  };
  return {
    /** A colony with a city and nearly everything built. The player's own game waits, saved. */
    openReadyMade() {
      if (!canLeave()) return;
      if (saves.hasReadyMade()) goOn();
      else startAfresh();
    },
    renewReadyMade: startAfresh,
    backToOwn() {
      if (!canLeave()) return;
      if (saves.isReadyMade) game.save();
      saves.useOwn();
      ui.close();
      if (saves.read()) commands.resume();
      else commands.again();
    },
  };
};
