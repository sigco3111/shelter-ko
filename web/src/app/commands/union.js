// Bringing colonies closer: treaties, and everything that makes one of them part of yours.
import { sim } from '../../data/sim.js';
import { isOverlayOpen } from '../../view/overlays.js';
import { personNamed, rivalById } from '../../viewmodel/colony.js';
import { joinedAlert } from '../../viewmodel/news.js';
import { deal as dealWith } from './deal.js';

const SIGNED = {
  Trade: (name) => `${name}이(가) 이제 당신과 교역합니다`,
  Peace: (name) => `${name}와 평화 상태입니다`,
  Alliance: (name) => `${name}이(가) 이제 당신의 동맹입니다`,
  Union: (name) => `${name}이(가) 기지와 사람들과 함께 당신 콜로니의 일부가 되었습니다`,
};

export const unionCommands = (game, commands) => {
  const deal = (...what) => dealWith(game, ...what);

  /** A whole colony became part of yours. If it was the last one, there is something bigger to celebrate. */
  function welcomeColony(name, id) {
    if (commands.celebrate()) return;
    const { title, lines, buttons } = joinedAlert(name, id);
    game.stop(title, lines, buttons);
  }

  return {
    propose(id) {
      const { name, step } = rivalById(game.state, id);
      const news = SIGNED[step](name);
      if (!deal(id, sim.propose(id), news)) return;
      if (step === 'Union') welcomeColony(name, id);
      else commands.celebrate();
    },
    letThemJoin(id) {
      const { name } = rivalById(game.state, id);
      if (isOverlayOpen()) game.carryOn();
      if (deal(id, sim.letThemJoin(id), SIGNED.Union(name))) welcomeColony(name, id);
    },
    bid(id, size) {
      const { name, bidding } = rivalById(game.state, id);
      deal(id, sim.bid(id, Number(size)), `${name}에게 자재 ${bidding?.sizes[size]}을(를) 제안했습니다`);
    },
    /** The first time for a price, and once more for a lower one. */
    askToSell(id, personId) {
      const { name } = rivalById(game.state, id);
      deal(
        id,
        sim.askToSell(id, personId),
        `${personNamed(game.state, personId)}이(가) ${name}에게 가는 중입니다. 3솔 뒤 귀환`,
      );
    },
    buy(id) {
      const { name } = rivalById(game.state, id);
      if (isOverlayOpen()) game.carryOn();
      if (deal(id, sim.buy(id), SIGNED.Union(name))) welcomeColony(name, id);
    },
  };
};
