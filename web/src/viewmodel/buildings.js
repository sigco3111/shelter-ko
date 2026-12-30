// The build list, and the card of one building.
import {
  BUILDING_PURPOSE,
  MAIN_OUTPUT,
  BUILDING_TEXT,
  BUILD_GROUPS,
  ONE_IS_ENOUGH,
  isPlacedByHand,
  SHORT_NAMES,
  UPGRADE_TEXT,
} from '../content/buildings.js';
import { amountOf, beforeContact, buildingsOf, hasBuilding, needsBeds, resource } from './colony.js';
import { percent, sols } from './format.js';
import { humanoidCard } from './humanoids.js';
import { staffChoices } from './jobs.js';
import { rushOffer } from './rush.js';
import { res } from '../ko.js';

const FIRST_DANGER_SOL = 14;
const BARRACKS_SOL = 35;
const UPGRADE_PREFIX = 'up:';

export const blueprintKey = ({ kind, tier }) => kind + tier;
const shortName = (kind, tier) => SHORT_NAMES[kind + tier] || SHORT_NAMES[kind];

const isThreatened = (state) => state.sol > FIRST_DANGER_SOL || state.rivals.some((r) => r.war);
const afterContact = (state) => !beforeContact(state);
const readyForForts = (state) => hasBuilding(state, 'Turret') && state.sol > BARRACKS_SOL;

/** Nothing is offered before there is a use for it. Kinds that are not here are always offered. */
const USEFUL_WHEN = {
  Turret: isThreatened,
  Watchtower: (state) => isThreatened(state) && hasBuilding(state, 'Turret'),
  Wall: (state) => isThreatened(state) && hasBuilding(state, 'Quarry'),
  Barracks: readyForForts,
  RobotBay: afterContact,
  Habitat: needsBeds,
  Laboratory: (state) => afterContact(state) || state.science.finds.length > 0,
  Infirmary: (state) => afterContact(state) || state.crew.some((c) => c.infirm),
  RadiationShelter: afterContact,
  VehicleBay: afterContact,
  DronePad: afterContact,
};
const isUseful = (state, kind) => state.testing || (USEFUL_WHEN[kind]?.(state) ?? true);

/** What is still missing before this can be paid for, as the label of its button. */
function shortage(state, cost, stone, prefix = '필요') {
  const missingMaterials = Math.ceil(cost - amountOf(state, 'Materials'));
  if (missingMaterials > 0) return `${prefix} 자재 ${missingMaterials} 더 필요`;
  const missingStone = Math.ceil((stone || 0) - amountOf(state, 'Stone'));
  return missingStone > 0 ? `${prefix} 석재 ${missingStone} 더 필요` : '';
}

/** What the hint at the top is pointing at, if it is something to build. */
export const suggestedKey = (hint) => /open.build.(.+)/.exec(hint?.do || '')?.[1];

/** One upgrade per kind of building: they all get better the same way. */
function upgradesFor(state) {
  const busy = new Set(state.projects.map((p) => p.id));
  const seen = new Set();
  return state.modules.filter((building) => {
    if (!building.next || busy.has(building.id) || seen.has(building.kind)) return false;
    if (building.kind === 'Habitat' && !state.testing && !needsBeds(state)) return false;
    seen.add(building.kind);
    return true;
  });
}

function vehicleOffer(state) {
  const { vehicle, projects } = state;
  const isUnderWay = projects.some((p) => p.job === 'Vehicle');
  if (!vehicle.next || !vehicle.bay || isUnderWay) return null;
  return {
    go: 'upgradeVehicle',
    picture: vehicle.tier >= 1 ? 'Hopper' : 'Rover',
    name: vehicle.next,
    cost: vehicle.nextCost,
    note: '더 멀리 이동',
    isTooDear: amountOf(state, 'Materials') < vehicle.nextCost,
    disabled: amountOf(state, 'Materials') < vehicle.nextCost || !state.canBuild,
  };
}

function offeredBlueprints(state, keep) {
  const isTaken = ({ kind }) =>
    ONE_IS_ENOUGH.has(kind) && (hasBuilding(state, kind) || state.projects.some((p) => p.kind === kind));
  const available = state.catalog.filter((item) => item.tier === 1 && !isTaken(item));
  const shown = available.filter((item) => isUseful(state, item.kind) || keep.includes(blueprintKey(item)));
  return { shown, hasMoreLater: shown.length < available.length };
}

/** The suggested one first, then whatever can be paid for. */
const bySuggestionThenPrice = (suggested, key, cost, budget) => (a, b) =>
  (key(b) === suggested) - (key(a) === suggested) || (cost(b) <= budget) - (cost(a) <= budget);

/** How many you have, and how many more are going up. */
function ownedText(state, kind) {
  const count = buildingsOf(state, kind).length;
  const rising = state.projects.filter((p) => p.kind === kind && p.job === 'NewModule').length;
  return `${count ? `${count}개 보유` : '아직 없음'}${rising ? `, ${rising}개 건설 중` : ''}`;
}

function tile(
  state,
  key,
  { picture, name, count, owned, cost, stone, note, isGain },
  { selected, suggested },
) {
  return {
    go: `pickBuilding|${key}`,
    picture,
    name,
    count,
    owned,
    cost,
    stone,
    note,
    isGain,
    isSelected: key === selected,
    isSuggested: key === suggested,
    isTooDear: Boolean(shortage(state, cost, stone)),
  };
}

/** What you get for it: "+3 materials", or in words. */
function purposeOf({ kind, makes }) {
  const store = MAIN_OUTPUT[kind];
  return makes[store] ? `+${res(store)} ${makes[store]}` : BUILDING_PURPOSE[kind];
}

function newTiles(state, blueprints, marks) {
  const budget = amountOf(state, 'Materials');
  const order = bySuggestionThenPrice(marks.suggested, blueprintKey, (item) => item.cost, budget);
  const toTile = (item) =>
    tile(
      state,
      blueprintKey(item),
      {
        picture: blueprintKey(item),
        name: shortName(item.kind, item.tier),
        count: buildingsOf(state, item.kind).length,
        owned: ownedText(state, item.kind),
        cost: item.cost,
        stone: item.stone,
        note: purposeOf(item),
        isGain: Boolean(item.makes[MAIN_OUTPUT[item.kind]]),
      },
      marks,
    );
  return BUILD_GROUPS.map(([title, ...kinds]) => ({
    title,
    tiles: kinds
      .flatMap((kind) => blueprints.filter((item) => item.kind === kind))
      .sort(order)
      .map(toTile),
  })).filter((group) => group.tiles.length);
}

function upgradeTiles(state, upgrades, marks) {
  const key = (building) => UPGRADE_PREFIX + building.kind;
  const budget = amountOf(state, 'Materials');
  const order = bySuggestionThenPrice(marks.suggested, key, (building) => building.nextCost, budget);
  return [...upgrades].sort(order).map((building) =>
    tile(
      state,
      key(building),
      {
        picture: building.kind + building.nextTier,
        name: shortName(building.kind, building.nextTier),
        cost: building.nextCost,
        stone: building.nextStone,
        note: `${shortName(building.kind, building.tier)}에서`,
      },
      marks,
    ),
  );
}

function upgradeDetails(state, building) {
  const missing = shortage(state, building.nextCost, building.nextStone);
  return {
    isUpgrade: true,
    id: building.id,
    name: building.next,
    text: UPGRADE_TEXT[building.kind + building.nextTier] || '',
    changes: Object.entries(building.nextMakes).map(([kind, amount]) => ({
      kind,
      from: building.makes[kind] || 0,
      to: amount,
    })),
    bunks: building.nextBunks > building.bunks ? { from: building.bunks, to: building.nextBunks } : null,
    label: missing || '업그레이드',
    disabled: Boolean(missing) || !state.canBuild,
  };
}

const UNSTAFFED_RATE = 6;

function blueprintDetails(state, item) {
  const rate = (state.fabrication || UNSTAFFED_RATE) / (state.projects.length + 1);
  const time = sols(Math.max(1, Math.ceil(item.work / rate)));
  const missing = shortage(state, item.cost, item.stone);
  const ready = isPlacedByHand(item.kind) ? `위치 선택, ${time}` : `건설, ${time}`;
  return {
    ...item,
    text: BUILDING_TEXT[item.kind],
    owned: ownedText(state, item.kind),
    needsQuarry: amountOf(state, 'Stone') < (item.stone || 0),
    label: missing || ready,
    disabled: Boolean(missing) || !state.canBuild,
  };
}

function workshopProblem(state) {
  if (!state.canBuild) return '작업장이 고장 났습니다';
  return state.fabrication <= 0 && state.projects.length ? '작업장에 사람이 없습니다' : '';
}

const jobStatus = (state, project) => ({
  id: project.id,
  name: project.name,
  share: project.progress,
  solsLeft: project.sols != null && (state.fabrication > 0 || project.rushed) ? project.sols : null,
  rush: rushOffer(state, project),
});

/** `selected` is a blueprint key, "up:Kind", or the id of a building to upgrade. */
export function buildScreen(state, { selected, tab, hint }) {
  const tapped = state.modules.find((m) => m.id === selected);
  const selectedKey = tapped ? UPGRADE_PREFIX + tapped.kind : selected;
  const marks = { selected: selectedKey, suggested: suggestedKey(hint) };
  const upgrades = upgradesFor(state);
  const vehicle = vehicleOffer(state);
  const upgrade = upgrades.find((b) => UPGRADE_PREFIX + b.kind === selectedKey);
  const blueprint = state.catalog.find((item) => blueprintKey(item) === selectedKey);
  const { shown, hasMoreLater } = offeredBlueprints(state, [marks.suggested, selectedKey]);
  const upgradeCount = upgrades.length + (vehicle ? 1 : 0);
  let details = null;
  if (upgrade) details = upgradeDetails(state, upgrade);
  else if (blueprint) details = blueprintDetails(state, blueprint);
  return {
    jobs: state.projects.map((project) => jobStatus(state, project)),
    problem: workshopProblem(state),
    upgradeCount,
    isUpgradeTab: upgradeCount > 0 && (tab ? tab === 'up' : Boolean(upgrade)),
    groups: newTiles(state, shown, marks),
    hasMoreLater,
    vehicle,
    upgrades: upgradeTiles(state, upgrades, marks),
    details,
  };
}

function vehicleAction(state, building) {
  const { vehicle } = state;
  const isUnderWay = state.projects.some((p) => p.job === 'Vehicle');
  if (building.kind !== 'VehicleBay' || !vehicle.next || isUnderWay) return null;
  const materials = resource(state, 'Materials');
  let label = `${vehicle.next} 건조`;
  if (vehicle.nextCost > materials.amount)
    label =
      vehicle.nextCost > materials.cap
        ? `${vehicle.next}에는 저장 공간을 먼저 늘려야 합니다`
        : `${vehicle.next}에 자재가 ${Math.ceil(vehicle.nextCost - materials.amount)} 더 필요합니다`;
  return {
    label,
    disabled: vehicle.nextCost > materials.amount || !building.ok || !state.canBuild,
  };
}

function upgradeAction(state, building) {
  if (!building.next) return null;
  const missing = shortage(state, building.nextCost, building.nextStone, '업그레이드에 필요');
  const stone = building.nextStone ? ` 그리고 석재 ${building.nextStone}` : '';
  return {
    label: missing || `업그레이드: 자재 ${building.nextCost}${stone}`,
    disabled: Boolean(missing) || !state.canBuild,
  };
}

const labStudy = ({ science }) => (science.finds.length ? science.things[science.finds[0]] : null);

/** Every place filled is an equal share of what a building can do. */
function staffingText(state, { kind, slots, staff }) {
  if (!slots) return '';
  if (staff.length >= slots) return '인원이 가득 차 최고 속도로 작동합니다.';
  if (!staff.length && kind === 'Laboratory' && !state.science.finds.length)
    return '지금은 연구할 것이 없습니다. 팀이 무언가 가져오면 사람이 들어갑니다.';
  if (!staff.length) {
    const hasSpare = state.crew.some((c) => c.free && !c.infirm && c.doing === 'Idle');
    const why = hasSpare ? '아직 여기서 일하는 사람이 없습니다' : '모두 다른 곳에서 바빠 아무도 여기서 일하지 않습니다';
    return `${why}. ${slots}명이 필요합니다.`;
  }
  return `${staff.length} of ${slots} at work: ${percent(staff.length / slots)} of what it could do.`;
}

/** What it makes now, with the people it has. */
function madeNow({ makes, slots, staff }) {
  const share = slots ? Math.min(1, staff.length / slots) : 1;
  return Object.fromEntries(
    Object.entries(makes || {}).map(([kind, amount]) => [kind, Math.round(amount * share * 10) / 10]),
  );
}

function repairText(state, building) {
  if (!building.repairIn)
    return amountOf(state, 'Materials') < building.repairCost
      ? `수리에 자재 ${building.repairCost}이(가) 필요합니다.`
      : '수리에 사람을 배치하세요. 많을수록 빠릅니다.';
  return `${sols(building.repairIn)} 뒤 수리 완료. 수리 인력이 많을수록 빨라집니다.`;
}

/** One building somebody tapped, finished or still going up. */
export function buildingScreen(state, id, isPicking) {
  const building = state.modules.find((m) => m.id === id);
  const project = state.projects.find((p) => p.id === id);
  const job = project && jobStatus(state, project);
  if (!building) return job ? { name: project.name, job } : null;
  return {
    building,
    name: building.name,
    text: BUILDING_TEXT[building.kind],
    job,
    makes: madeNow(building),
    staffing: staffingText(state, building),
    repair: repairText(state, building),
    canMove: !project && building.kind !== 'Wall',
    posts: Array.from({ length: building.slots }, (_, index) => building.staff[index]),
    candidates: isPicking ? staffChoices(state, building) : null,
    canSendStaff: building.slots > 0 && !project,
    upgrade: project ? null : upgradeAction(state, building),
    vehicle: vehicleAction(state, building),
    study: labStudy(state),
    humanoids: building.kind === 'RobotBay' && building.ok ? humanoidCard(state) : null,
  };
}
