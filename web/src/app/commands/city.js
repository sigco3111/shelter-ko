// Founding the city, doing business there, and the card table.
import { CLUNKER_JOBS } from '../../content/city.js';
import { sim } from '../../data/sim.js';
import { shareWords } from '../../viewmodel/city.js';
import { TableVisit } from '../city-visit.js';

/** What there is to buy, sell and build. */
const businessCommands = (game) => {
  const { ui } = game;
  const clunkerNamed = (id) =>
    [...game.state.clunkers, ...(game.state.city.yard || [])].find((c) => c.id === id);

  /** Whatever was picked is gone from the shelf once it worked. */
  function trade(refusal, success) {
    const picked = ui.choice.item;
    ui.choice.item = '';
    if (!game.attempt(refusal, success)) ui.choice.item = picked;
    ui.fill({ isFresh: true });
  }

  return {
    foundCity(isHalfway, share) {
      const refusal = sim.foundCity(isHalfway === '1', Number(share));
      if (!game.attempt(refusal, `도시 공사가 시작됐습니다. 당신 몫은 ${shareWords(Number(share))}`)) return;
      ui.fill({ isFresh: true });
    },
    buildInCity: (name) =>
      game.attempt(
        sim.buildInCity(name),
        `${name === 'Rail' ? '철도' : name} 공사를 시작했습니다`,
      ),
    buyInCity(item) {
      const { name } = game.state.city.wares.find((ware) => ware.item === item);
      trade(sim.buyInCity(item), `이제 당신 것: ${name}`);
    },
    sellInCity(item) {
      const { name } = game.state.luxuries.owned.find((o) => o.item === item);
      trade(sim.sellInCity(item), `크레딧 ${game.state.city.pays[item]}에 팔았습니다: ${name}`);
    },
    sellLoad(kind) {
      const load = game.state.city.loads.find((l) => l.kind === Number(kind));
      trade(sim.sellLoad(Number(kind)), `크레딧 ${load.pays}에 팔았습니다`);
    },
    hireInCity() {
      const { name } = game.state.city.recruit;
      trade(sim.hireInCity(), `${name}이(가) 함께 살러 옵니다`);
    },
    buyRumour() {
      const refusal = sim.buyRumour();
      trade(refusal, refusal ? '' : sim.state().city.heard);
    },
    buyClunker(id) {
      const { name, job } = clunkerNamed(id);
      trade(sim.buyClunker(id), `${name}은(는) 이제 당신 것입니다. ${CLUNKER_JOBS[job][1]}`);
    },
    fixClunker(id) {
      const { name } = clunkerNamed(id);
      trade(sim.fixClunker(id), `${name}이(가) 새것처럼 좋아졌습니다`);
    },
    breakUpClunker(id) {
      const { name } = clunkerNamed(id);
      trade(sim.breakUpClunker(id), `${name}을(를) 부품으로 분해했습니다`);
    },
  };
};

export const cityCommands = (game) => {
  const { ui } = game;
  const visit = new TableVisit(game);
  /** The window the player came from, to go back to. */
  let cameFrom = {};

  return {
    ...businessCommands(game),
    sitDown() {
      if (!game.state.city.open || game.raid) return;
      const refusal = sim.sitDown();
      if (refusal) {
        ui.say('fail', refusal);
        return;
      }
      cameFrom = { part: ui.part, isOnMap: Boolean(ui.under) };
      ui.close();
      game.selection.clear();
      visit.showTable();
    },
    standUp() {
      const { part, isOnMap } = cameFrom;
      game.refresh();
      visit.standUp(() => {
        if (isOnMap) ui.open('map');
        ui.open('city', undefined, part);
      });
    },
    bet(amount) {
      if (visit.canPlay) visit.play(sim.dealCards(Number(amount)));
    },
    card(move) {
      if (visit.canPlay) visit.play(sim.playCards(move));
    },
  };
};
