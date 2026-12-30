// How every gun to collect looks, who made it and its story. The rules know what it is called and how rare it is.
import { HEAVY_GUNS } from './guns/heavy.js';
import { LIGHT_GUNS } from './guns/light.js';

/** What each family is like to shoot. */
export const FAMILIES = {
  pistol: { name: '권총', about: '빼고 장전하기 빠릅니다' },
  rifle: { name: '소총', about: '무난하게 다 좋습니다' },
  long: { name: '장총', about: '느리지만 한 발이 결정적입니다' },
  scatter: { name: '산탄총', about: '가까이서만' },
  energy: { name: '에너지 총', about: '재장전은 없지만 과열됩니다' },
};

/** By id. `parts`: the sight, the magazine and whatever else is on it. */
export const GUNS = { ...LIGHT_GUNS, ...HEAVY_GUNS };
