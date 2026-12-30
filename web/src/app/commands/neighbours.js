// Dealing with the other colonies: talking, trading, and less friendly things.
import { sim } from '../../data/sim.js';
import { thanksFrom } from '../../viewmodel/leaders.js';
import { personNamed, rivalById } from '../../viewmodel/colony.js';
import { termsText } from '../../viewmodel/talks.js';
import { deal as dealWith } from './deal.js';
import { luxuryCommands } from './luxuries.js';
import { isOverlayOpen } from '../../view/overlays.js';

const agreed = ({ name, terms, war }) =>
  `${name}와의 합의: ${termsText(terms)}${war ? '. 전쟁이 끝났습니다' : ''}`;

export const neighbourCommands = (game) => {
  const { ui } = game;

  const deal = (...what) => dealWith(game, ...what);
  const nameOf = (id) => rivalById(game.state, id).name;

  return {
    sendDiplomat(id, personId) {
      const { name } = rivalById(game.state, id);
      ui.choice.missionKind = null;
      deal(
        id,
        sim.sendDiplomat(id, personId),
        `${personNamed(game.state, personId)}이(가) ${name}에게 가는 중입니다. 3솔 뒤 귀환`,
      );
    },
    acceptTerms(id) {
      const rival = rivalById(game.state, id);
      // the answer may come from the alert that brought the terms
      if (isOverlayOpen()) game.carryOn();
      deal(id, sim.acceptTerms(id), agreed(rival));
    },
    sendNeed(id) {
      deal(id, sim.sendNeed(id), thanksFrom(rivalById(game.state, id)));
    },
    askHelp(id, wantsSoldiers) {
      const isForSoldiers = wantsSoldiers === '1';
      const news = `${nameOf(id)}이(가) ${isForSoldiers ? '병사' : '보급품'}을(를) 보냈습니다`;
      deal(id, sim.askForHelp(id, isForSoldiers), news);
    },
    trade(id, index) {
      const { name, offers } = rivalById(game.state, id);
      const { get, getAmount } = offers[index];
      const news = `${name}와 교역했습니다. ${get} ${getAmount}을(를) 받았습니다`;
      deal(id, sim.trade(id, Number(index)), news);
    },
    gift(id) {
      const news = `${nameOf(id)}에게 자재 ${game.state.gift}을(를) 보냈습니다. 좋아했습니다`;
      deal(id, sim.gift(id), news);
    },
    ...luxuryCommands(game, deal),
    declareWar(id) {
      const { name } = rivalById(game.state, id);
      ui.choice.missionKind = null;
      deal(id, sim.declareWar(id), `${name}와 전쟁 중입니다`);
    },
  };
};
