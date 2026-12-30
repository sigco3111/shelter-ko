// Hints, and the tools of test mode.
import { sim } from '../../data/sim.js';

export const settingsCommands = (game, commands) => {
  const { ui } = game;
  return {
    mute(topic) {
      (game.meta.muted ||= []).push(topic);
      game.update();
      ui.say('note', '다시는 알려주지 않습니다. 설정에서 되살릴 수 있습니다');
    },
    unmute() {
      game.meta.muted = [];
      game.update({ isScreenFresh: true });
    },
    hints(level) {
      game.meta.hints = level;
      game.update({ isScreenFresh: true });
    },
    testing(value) {
      const isOn = value === '1';
      sim.setTesting(isOn);
      ui.say('note', `테스트 모드 ${isOn ? '켜짐' : '꺼짐'}`);
      game.update({ isScreenFresh: true });
    },
    cheat(what) {
      if (what === 'raid' || what === 'prisoner') ui.close();
      const news = sim.cheat(what);
      if (!news) {
        ui.say('fail', '지금은 안 됨');
        return;
      }
      if (what !== 'raid') ui.say('note', news);
      game.update();
      if (game.state.raid) commands.alarm();
    },
    addColony() {
      const refusal = sim.inviteColony();
      if (game.attempt(refusal, '새 콜로니가 오고 있습니다. 2솔 뒤 착륙합니다')) ui.fill({ isFresh: true });
    },
    skipSols(count) {
      game.isPaused = false;
      for (let i = 0; i < Number(count) && !game.isPaused && !game.raid && !game.state.over; i++)
        commands.passSol();
      if (ui.sheet === 'settings') game.isPaused = true;
    },
  };
};
