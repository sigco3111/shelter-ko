// Picking what to sabotage, from a picture of their base.
import { TARGETS } from '../content/targets.js';
import { sols } from './format.js';

export const hasPicture = (rival) => Boolean(rival.base);

const guardedText = (watchers) => {
  if (!watchers) return '경비 없음';
  return watchers > 1 ? '경비 삼엄' : '경비 있음';
};

/** Every building that can be picked, where it stands, and how well it is looked after. */
export function targetScreen({ id, name, base }) {
  return {
    id,
    name,
    base,
    targets: base
      .filter((building) => TARGETS[building.name].about)
      .map((building) => ({
        ...building,
        note: building.down ? `파괴됨. ${sols(building.down)} 뒤 수리` : guardedText(building.watchers),
        mood: building.watchers ? 'bad' : 'good',
        disabled: Boolean(building.down),
      })),
  };
}

export const targetText = (building) => TARGETS[building].about;
