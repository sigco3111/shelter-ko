// The one thing worth doing next, in the fewest words, and the tap that does it.
//
// A hint is { text, sub, do } where `do` is a command, plus:
//   bad    somebody is in danger        wait   nothing to do but let time pass
//   opt    the topic, when the player may ask not to hear about it again
import { adviceContext } from './context.js';
import { prepareForRaid } from './defence.js';
import { EMERGENCIES } from './emergencies.js';
import { basicStep } from './goals.js';
import * as growth from './growth.js';
import { REMEDIES, helpUnderWay } from './needs.js';
import * as neighbours from './neighbours.js';
import * as spying from './spying.js';
import { rushOffer } from '../rush.js';

/** Good to do even while the colony has a next step of its own. */
const OPPORTUNITIES = [
  neighbours.bidForColony,
  prepareForRaid,
  neighbours.meetTerms,
  neighbours.settleWithTired,
  neighbours.sendWhatTheyNeed,
  neighbours.signNextStep,
  growth.buildBunks,
  growth.buildAnotherRobot,
  growth.staffWorkshop,
  neighbours.sendDiplomat,
  neighbours.sendGift,
  growth.visitStrangers,
];

/** Only while the colony is waiting for something. */
const WHILE_WAITING = [
  growth.buildOreMine,
  neighbours.tradeForGoods,
  neighbours.keepTrading,
  growth.foundCity,
  growth.buildInCity,
  growth.digQuarry,
  growth.upgradeWorkshop,
  growth.buildSecondHome,
  spying.scoutNeighbour,
  spying.weakenNeighbour,
  spying.guardMine,
  growth.flyDrone,
  growth.buildDronePad,
  growth.buildLab,
  growth.buildBreakthrough,
  growth.upgradeAnything,
];

function firstOf(advisors, context) {
  for (const advise of advisors) {
    const hint = advise(context);
    if (hint) return hint;
  }
  return null;
}

function bestHint(state) {
  const basic = basicStep(state);
  const context = { ...adviceContext(state), basic };
  const urgent = firstOf([...EMERGENCIES, neighbours.calmDown], context);
  if (urgent) return urgent;
  if (basic.bad) return neighbours.tradeForGoods(context) || basic;
  const idea = firstOf(OPPORTUNITIES, context);
  if (idea || !basic.wait) return idea || basic;
  return firstOf(WHILE_WAITING, context) || basic;
}

function goalReminder(state) {
  const goal = state.objectives.find((g) => !g.met);
  return {
    text: goal ? goal.title : '목표',
    sub: goal ? '다음 목표' : '',
    do: 'open|goals',
    wait: true,
    still: true,
  };
}

/** What to show at the top. A player who wants few hints only hears about danger, and prisoners. */
export function nextHint(state) {
  const hint = bestHint(state);
  const isImportant = hint.bad || /prisoner/.test(hint.do);
  return state.hints === 'few' && !isImportant ? goalReminder(state) : hint;
}

/** What to do about running short, when somebody asks. Nothing when it is already being done. */
export function remedyFor(state, resourceName) {
  const step = REMEDIES[resourceName.toLowerCase()]?.(state);
  return step && !step.wait ? step : null;
}

/** What is being built against a shortage already, if it can still be rushed. */
export function rushableHelp(state, resourceName) {
  const project = helpUnderWay(state, resourceName);
  const offer = project && rushOffer(state, project);
  return offer && !offer.disabled ? { ...project, offer } : null;
}

export { choreFor } from './chores.js';
