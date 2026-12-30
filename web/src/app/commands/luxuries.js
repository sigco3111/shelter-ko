// Giving, trading and making the fine things.
import { sim } from '../../data/sim.js';
import { personNamed, rivalById } from '../../viewmodel/colony.js';
import { sentText } from '../../viewmodel/luxuries.js';

/** Whose it was stays behind the star. */
const withStar = (item) => item.replace(/^[^@]+/, '$&*');

/** `deal` does something to a neighbour and says what came of it. */
export function luxuryCommands(game, deal) {
  const { ui } = game;
  const owned = (item) => game.state.luxuries.owned.find((o) => o.item === item);

  /** The answer appears on the shelf, not beside the thing that has gone. */
  function dealOnce(...args) {
    const picked = ui.choice.item;
    ui.choice.item = '';
    if (!deal(...args)) ui.choice.item = picked;
  }

  return {
    sendLuxury(id, item) {
      const present = owned(item);
      const refusal = sim.sendLuxury(id, item);
      dealOnce(id, refusal, refusal ? '' : sentText(rivalById(sim.state(), id), present));
    },
    buyLuxury(id, wanted) {
      const { name, cellar } = rivalById(game.state, id);
      const { name: what } = cellar.find((o) => o.id === wanted);
      dealOnce(id, sim.buyLuxury(id, wanted), `${name}이(가) 이것을 팔았습니다: ${what}`);
    },
    swapLuxury(id, yours, theirs) {
      const { cellar } = rivalById(game.state, id);
      const { name } = cellar.find((o) => o.id === theirs);
      const given = owned(yours).name;
      dealOnce(id, sim.swapLuxury(id, yours, theirs), `교환했습니다. ${given} 대신 ${name}`);
    },
    shareDiscovery(id, scienceId) {
      const { name, lessons } = rivalById(game.state, id);
      const lesson = lessons.find((l) => l.id === Number(scienceId));
      deal(
        id,
        sim.shareDiscovery(id, Number(scienceId)),
        `${name}에게 ${lesson.name}을(를) 가르쳤습니다`,
      );
    },
    sendPerson(id, personId) {
      const leaving = personNamed(game.state, personId);
      deal(id, sim.sendPerson(id, personId), `${leaving}이(가) ${rivalById(game.state, id).name}로 살러 갔습니다`);
    },
    sellLuxury(id, item) {
      const { name } = owned(item);
      const { pays, name: colony } = rivalById(game.state, id);
      dealOnce(id, sim.sellLuxury(id, item), `${colony}이(가) 자재 ${pays[item]}을(를) 냈습니다: ${name}`);
    },
    shareWithPeople(item) {
      const { name } = owned(item);
      if (game.attempt(sim.shareWithPeople(item), `대원들이 아주 좋아했습니다: ${name}`)) ui.choice.item = '';
      ui.fill();
    },
    engrave(item) {
      const { name } = owned(item);
      if (game.attempt(sim.engrave(item), `각인했습니다: ${name}`)) ui.choice.item = withStar(item);
      ui.fill();
    },
    makeKeepsake(id) {
      const { name } = game.state.luxuries.makes.find((m) => m.id === id);
      if (game.attempt(sim.makeKeepsake(id), `작업장에서 만들었습니다: ${name}`)) ui.choice.item = id;
      ui.fill();
    },
  };
}
