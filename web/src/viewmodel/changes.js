// What changed between two moments.
import { rivalById } from './colony.js';

const NOTICEABLE_TRUST = 3;

/** What changed between you and a neighbour, for the log: [['Trust', 5], ['Soldiers', -1]]. */
export function relationChanges(before, after, rivalId, leastTrust = NOTICEABLE_TRUST) {
  const was = rivalById(before, rivalId);
  const is = rivalById(after, rivalId);
  if (!was || !is) return [];
  const changes = [];
  const trust = is.relation - was.relation;
  if (Math.abs(trust) >= leastTrust) changes.push(['신뢰', trust]);
  const knowsBoth = was.strength != null && is.strength != null;
  if (knowsBoth && is.strength !== was.strength) changes.push(['병사', is.strength - was.strength]);
  return changes;
}
