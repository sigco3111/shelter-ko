// Quiet work against a neighbour: who could go, what they could do there, and how likely it is to work.
import { SKILL } from '../content/people.js';
import { MISSION, MISSION_TEXT } from '../content/rivals.js';
import { bestAgent, guards } from './colony.js';
import { asLabel } from './format.js';
import { teamCandidates } from './place.js';

const HIGH_RISK = 0.4;
const SOME_RISK = 0.25;
const SMALL_RISK = 0.1;
const WELL_SCOUTED = 2;

export function oddsText(odds) {
  if (odds >= 0.75) return { text: '될 것 같습니다', mood: 'good' };
  if (odds >= 0.5) return { text: '반반입니다', mood: 'even' };
  return { text: odds >= 0.25 ? '가망이 적습니다' : '거의 가망 없습니다', mood: 'bad' };
}

/** Everything one of your people could do there without being seen, with the odds of your best one. */
export function quietJobs(state, rival, forecast) {
  const agent = bestAgent(state);
  if (!agent) return [];
  const isHoldingSomeone = state.crew.some((c) => c.heldBy === rival.id);
  const { scout, rob, steal, sabotage, revolt, assassinate, rescue } = MISSION;
  const kinds = [...(isHoldingSomeone ? [rescue] : []), scout, rob, steal, sabotage, revolt, assassinate];
  return kinds.map((kind) => {
    const outlook = forecast(rival.id, kind, agent.id);
    const refusal = asLabel(outlook.why);
    const odds = oddsText(outlook.odds);
    return {
      go: `work|${kind}`,
      title: MISSION_TEXT[kind].name,
      note: refusal || odds.text,
      mood: refusal ? '' : odds.mood,
      disabled: Boolean(refusal),
    };
  });
}

/** Everybody in security, with how good a choice each would be for this job. */
export function agentCandidates(state, rival, kind, chosen, forecast) {
  const oddsOf = (id) => oddsText(forecast(rival.id, kind, id).odds);
  const everybody = teamCandidates(guards(state), {
    chosen,
    skill: SKILL.spying,
    gainOf: (id) => [oddsOf(id).text],
  });
  return everybody.map((person) => ({ ...person, mood: person.disabled ? '' : oddsOf(person.id).mood }));
}

export function quietRisk(rival, kind, caught) {
  const advice =
    kind !== MISSION.scout && (rival.intel || 0) < WELL_SCOUTED ? ' 먼저 정찰하면 도움이 됩니다.' : '';
  if (caught > HIGH_RISK) return `매우 위험합니다. 아마 붙잡힐 것입니다.${advice}`;
  if (caught > SOME_RISK) return `위험합니다. 붙잡힐 가능성이 큽니다.${advice}`;
  return caught > SMALL_RISK ? `붙잡힐 위험이 조금 있습니다.${advice}` : '위험이 거의 없습니다.';
}
