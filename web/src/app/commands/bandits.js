// Dealing with outlaws: go after them, pay them, or take them in.
import { sim } from '../../data/sim.js';
import { isOverlayOpen } from '../../view/overlays.js';
import { gangById } from '../../viewmodel/colony.js';

export const banditCommands = (game) => {
  const { ui } = game;
  const finish = (refusal, success) => {
    if (!refusal) ui.close();
    game.attempt(refusal, success);
  };
  /** The page stays open and shows what changed. */
  const act = (refusal, success) => {
    game.attempt(refusal, success);
    ui.fill({ isFresh: true });
  };
  return {
    huntGang: (id) =>
      finish(sim.huntGang(id, [...(ui.choice.team || [])].join()), '팀이 가고 있습니다. 2솔 뒤 귀환'),
    postBounty: (id) => game.attempt(sim.postBounty(id), '현상금이 걸렸습니다. 사냥꾼들이 알게 될 것입니다'),
    payGang(id) {
      const names = gangById(game.state, id).holds.join(' and ');
      finish(sim.payGang(id), `${names}이(가) 풀려났습니다`);
    },
    payGold(id, item) {
      const names = gangById(game.state, id).holds.join(' and ');
      finish(sim.payGangInGold(id, item), `${names}이(가) 풀려났습니다. 금을 가져갔습니다`);
    },
    startManhunt(id, hunterId, amount) {
      const { name } = game.state.crew.find((c) => c.id === hunterId);
      act(
        sim.startManhunt(id, hunterId, Number(amount)),
        `${name}이(가) 이제 ${gangById(game.state, id).name}을(를) 쫓습니다`,
      );
    },
    addToHunt(id, amount) {
      if (isOverlayOpen()) game.carryOn();
      act(sim.addToHunt(id, Number(amount)), `사냥꾼이 쓸 수 있는 자재가 ${amount} 늘었습니다`);
    },
    callHunter: (id) => act(sim.callHunterHome(id), '사냥꾼이 돌아오는 중입니다'),
    endHunt(id, verdict) {
      const { leader } = gangById(game.state, id);
      act(sim.endManhunt(id, Number(verdict)), `지시를 내렸습니다. 다음 솔에 ${leader}에 대해 알게 됩니다`);
    },
    offerHome(id) {
      const { name } = gangById(game.state, id);
      finish(sim.offerHome(id), `${name}이(가) 이제 당신과 살게 됩니다`);
    },
  };
};
