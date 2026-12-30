// Defences come last: staying alive and reaching Earth matter more, until somebody really means to attack.
import { ORDER, SKILL } from '../../content/people.js';
import { buildingsOf, guards, hasWorking, teamsAway } from '../colony.js';
import { sols } from '../format.js';
import { blueprint, hasStone, isBeingWorkedOn } from './context.js';

const ALARM_SOLS = 6;
const RAID_IN_SIGHT_SOLS = 18;
/** Somebody saving up for a big goal is only interrupted when it is close. */
const SAVING_RAID_SOLS = 7;
const SETTLED_SOL = 80;

const standing = (state, kind) =>
  buildingsOf(state, kind).length +
  state.projects.filter((p) => p.kind === kind && p.job !== 'Upgrade').length;

/** Sols until the first attack we know of, or nothing. */
function nextRaidIn(state) {
  const known = state.rivals.filter((r) => !r.beaten && r.treaty === 'None' && r.raidIn != null);
  return known.length ? Math.min(...known.map((r) => r.raidIn)) : null;
}

const isAtWar = (state) => state.rivals.some((r) => !r.beaten && r.war);

function addGuard({ state, isAlarm }) {
  const spare = state.crew.filter((c) => c.free && !c.infirm && c.order === ORDER.auto);
  const someoneIsIdle = spare.some((c) => /Maintenance|Idle/.test(c.doing));
  if (!guards(state).length && !teamsAway(state).length && (someoneIsIdle || (isAlarm && spare.length)))
    return ['보안에 사람 배치', 'staff|7'];
  const wanted = Math.min(state.mostGuards, 1 + Math.floor(state.crew.length / 5));
  const canGrow = state.sol > SETTLED_SOL && spare.length > 4;
  return canGrow && guards(state).length < wanted ? ['보안 인원 추가', 'staff|7'] : null;
}

/** Guns stand on stone, so without any the quarry comes first. */
function digForStone({ state, materials }) {
  const { stone } = blueprint(state, 'Turret');
  const isNeeded = !standing(state, 'Turret') && !standing(state, 'Quarry') && !hasStone(state, stone);
  return isNeeded && materials >= blueprint(state, 'Quarry').cost
    ? ['석재용 채석장 파기', 'open|build|Quarry1']
    : null;
}

function buildTurret({ state, materials }) {
  if (!hasStone(state, blueprint(state, 'Turret').stone)) return null;
  const count = standing(state, 'Turret');
  if (!count) return materials >= 40 ? ['포탑 건설', 'open|build|Turret1'] : null;
  const wanted = Math.min(4, 2 + Math.floor(state.sol / 120));
  return count < wanted && materials >= 45 ? ['포탑 추가 건설', 'open|build|Turret1'] : null;
}

function upgradeTurret({ state, materials }) {
  const canUpgrade = (m) =>
    m.next &&
    m.ok &&
    m.nextCost <= materials &&
    hasStone(state, m.nextStone) &&
    !isBeingWorkedOn(state, m.id);
  const isReady = state.sol > SETTLED_SOL && buildingsOf(state, 'Turret').some(canUpgrade);
  return isReady ? ['포탑 업그레이드', 'open|build|up:Turret'] : null;
}

function buildWall({ state, materials }) {
  const wall = state.catalog.find((b) => b.kind === 'Wall');
  const canPay = hasStone(state, wall.stone) && materials >= wall.cost;
  return !standing(state, 'Wall') && canPay ? ['기지 둘레에 성벽 쌓기', 'open|build|Wall1'] : null;
}

const buildBarracks = ({ state, materials }) =>
  state.sol > SETTLED_SOL && !standing(state, 'Barracks') && materials >= 50
    ? ['병영 건설', 'open|build|Barracks1']
    : null;

function betterGear({ state, materials }) {
  const best = hasWorking(state, 'Barracks') ? state.kit.max : 1;
  const tierOf = (person) => Math.min(person.weapon, person.armour);
  const fighters = [...guards(state), ...state.crew.filter((c) => c.humanoid && c.order === ORDER.auto)];
  const weakest = fighters
    .filter((c) => c.free && tierOf(c) < best)
    .sort((a, b) => a.weapon - b.weapon || b.levels[SKILL.combat] - a.levels[SKILL.combat])[0];
  if (!weakest || materials < state.kit.cost[tierOf(weakest)] + 20) return null;
  const isUnarmed = weakest.humanoid && !weakest.weapon;
  return [
    isUnarmed ? `${weakest.name}에게 총 주기` : `${weakest.name}에게 더 좋은 장비`,
    `open|member|${weakest.id}`,
  ];
}

/** Enough while they are only angry. */
const BASICS = [addGuard, digForStone, buildTurret];
/** People first, then guns, then bigger ones, then what the people carry. */
const MEASURES = [...BASICS, upgradeTurret, buildWall, buildBarracks, betterGear];

function isWorthPreparing({ state, isBeforeContact, basic, nextGoal }) {
  if (isBeforeContact || basic.bad) return false;
  const raidIn = nextRaidIn(state);
  const isSaving = /bay|hopper/.test(nextGoal?.id || '');
  const horizon = isSaving ? SAVING_RAID_SOLS : RAID_IN_SIGHT_SOLS;
  return raidIn != null ? raidIn < horizon : isAtWar(state);
}

/** The next thing that makes an expected attack easier to survive. Nothing while no attack is expected. */
export function prepareForRaid(context) {
  if (!isWorthPreparing(context)) return null;
  const raidIn = nextRaidIn(context.state);
  const isAlarm = raidIn != null && raidIn < ALARM_SOLS;
  // a war without a date can last for ever, and the goals have to go on
  for (const measure of raidIn != null ? MEASURES : BASICS) {
    const step = measure({ ...context, isAlarm });
    if (!step) continue;
    const [text, go] = step;
    const sub = raidIn != null ? `${sols(raidIn)} 뒤 습격` : '전쟁을 준비하고 있습니다';
    return { text, sub, do: go, bad: isAlarm };
  }
  return null;
}
