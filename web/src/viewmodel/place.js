// One place on the map: what it is, and what can be done there.
import { SKILL } from '../content/people.js';
import { MAP_FILTERS, OUTPOST_TEXT, PLACE_NAMES, PLACE_PICTURES, PLACE_TEXT } from '../content/places.js';
import { amountOf, buildingAt, canLeave, guards, hasWorking, outpostAt, resource, tripTo } from './colony.js';
import { asLabel, listOf, sols } from './format.js';
import { kindsIn, placesOnMap, visiblePlaces } from './map-places.js';

import { guardPost, isIdle, leftOver, outputOf, perWorker, workersAt } from './outposts.js';

const DEFAULT_TEAM_SIZE = 2;
const RESCUE_SEATS = 4;
const NOT_A_DESTINATION = /Raiders|Team|Rival|Gang/;
const joinIds = (ids) => [...ids].join();

/** The most experienced scouts who have nothing better to do. */
export function defaultTeam(state) {
  const available = state.crew.filter(canLeave);
  const idle = available.filter((c) => /Idle|Maintenance/.test(c.doing));
  const pool = idle.length ? idle : available;
  return new Set(
    [...pool]
      .sort((a, b) => b.levels[SKILL.scouting] - a.levels[SKILL.scouting])
      .slice(0, Math.min(DEFAULT_TEAM_SIZE, idle.length || 1))
      .map((c) => c.id),
  );
}

/** Who takes a place back: security first, the best fighters of them. */
export function rescueTeam(state) {
  const fighters = guards(state)
    .filter(canLeave)
    .sort((a, b) => b.levels[SKILL.combat] - a.levels[SKILL.combat])
    .slice(0, DEFAULT_TEAM_SIZE);
  return fighters.length ? new Set(fighters.map((c) => c.id)) : defaultTeam(state);
}

/** The team with one person added, or taken out if they were in it. */
export function withOneChanged(team, id) {
  const changed = new Set(team);
  if (!changed.delete(id)) changed.add(id);
  return changed;
}

function unavailableReason(person) {
  if (canLeave(person)) return '';
  if (!person.infirm) return '외출 중';
  return person.humanoid ? '수리 중' : '부상';
}

/** People to choose from, each with what they would add. */
export function teamCandidates(people, { chosen, skill, gainOf }) {
  return people
    .filter((c) => c.doing !== 'Captive')
    .sort((a, b) => chosen.has(b.id) - chosen.has(a.id) || b.levels[skill] - a.levels[skill])
    .map((c) => {
      const reason = unavailableReason(c);
      return {
        id: c.id,
        name: c.name,
        skill,
        level: c.levels[skill],
        isChosen: chosen.has(c.id),
        disabled: Boolean(reason),
        notes: reason ? [reason] : gainOf(c.id),
      };
    });
}

function gainForTrip({ team, escort }, teamWorth) {
  const escortIds = joinIds(escort);
  const worth = teamWorth(joinIds(team), escortIds);
  return (id) => {
    const other = teamWorth(joinIds(withOneChanged(team, id)), escortIds);
    const differs = (measure) => Math.round(Math.abs(other[measure] - worth[measure]) * 100) > 0;
    return [differs('haul') && '더 많이 운반', differs('odds') && '더 안전'].filter(Boolean);
  };
}

function teamPicker(state, choice, teamWorth, canHaveEscort) {
  const { team, escort, isPickingGuards } = choice;
  if (canHaveEscort && isPickingGuards)
    return {
      isPickingGuards: true,
      most: state.kit.seats,
      candidates: teamCandidates(
        guards(state).filter((c) => !team.has(c.id)),
        { chosen: escort, skill: SKILL.combat, gainOf: (id) => (escort.has(id) ? ['탑승'] : []) },
      ),
    };
  const people = canHaveEscort ? state.crew.filter((c) => !escort.has(c.id)) : [...state.crew];
  if (!canHaveEscort)
    return {
      isPickingGuards: false,
      most: RESCUE_SEATS,
      candidates: teamCandidates(people, { chosen: team, skill: SKILL.combat, gainOf: () => [] }),
    };
  return {
    isPickingGuards: false,
    most: state.vehicle.seats,
    candidates: teamCandidates(people, {
      chosen: team,
      skill: SKILL.scouting,
      gainOf: gainForTrip(choice, teamWorth),
    }),
  };
}

const namesOf = (state, ...teams) =>
  state.crew.filter((c) => teams.some((team) => team.has(c.id))).map((c) => c.name);

function sendLabel(names) {
  if (!names.length) return '누군가 고르기';
  return `${names.length > 3 ? `${names.length}명` : listOf(names)} 보내기`;
}

/** Why nobody can go there at all, or nothing. */
function outOfReach(state, place) {
  if (place.state === 'RivalClaimed') return '다른 누군가가 먼저 왔습니다';
  if (place.reachable) return '';
  if (state.vehicle.tier >= 2) return '너무 멉니다';
  if (/fl[iy]/i.test(place.why || '')) return '호퍼만 여기 내릴 수 있습니다';
  return `${state.vehicle.name.toLowerCase()}(으)로는 너무 멉니다`;
}

const HOPPER_TIER = 2;

/** What would get somebody there: the hopper, or the garage it is built in. */
function wayToReach(state, place) {
  const { vehicle, projects } = state;
  if (place.state === 'RivalClaimed' || vehicle.tier >= HOPPER_TIER) return null;
  const comingUp = projects.find((p) => p.job === 'Vehicle' || p.kind === 'VehicleBay');
  if (comingUp) return { note: `건설 중: ${comingUp.name}` };
  if (!hasWorking(state, 'VehicleBay'))
    return {
      label: '차량고 짓기',
      go: 'open|build|VehicleBay1',
      note: '호퍼면 갈 수 있습니다. 차량고에서 만듭니다.',
    };
  const bay = state.modules.find((m) => m.kind === 'VehicleBay' && m.ok);
  return { label: '호퍼 건조', go: `open|module|${bay.id}`, note: '호퍼면 갈 수 있습니다.' };
}

/** How they would go, on the button's second line. */
const WAYS = {
  Walk: { text: '도보' },
  Jet: { text: '제트팩' },
  Rover: { text: '로버' },
  Hopper: { text: '호퍼' },
  Rail: { text: '철도' },
};

function launchLabel(state, choice, { why }) {
  if (!state.crew.some(canLeave)) return { label: '아무도 갈 수 없습니다', disabled: true };
  if (why) return { label: asLabel(why), disabled: true };
  return {
    label: sendLabel(choice.team.size ? namesOf(state, choice.team, choice.escort) : []),
    disabled: !choice.team.size,
  };
}

function tripPlan(state, place, choice, { teamWorth, planTrip }) {
  const store = resource(state, 'Materials');
  const [team, escort] = [joinIds(choice.team), joinIds(choice.escort)];
  const plan = planTrip(place.id, team, escort);
  return {
    ...launchLabel(state, choice, plan),
    fuel: plan.fuel,
    way: plan.why ? null : { ...WAYS[plan.way], sols: sols(plan.sols) },
    isGuarded: teamWorth(team, escort).guarded,
    storesAreFull: store.amount >= store.cap * 0.9 && !/HighGround|Spot/.test(place.kind),
    canChangeTeam: true,
  };
}

/** A drone can take a look first at places nobody knows. */
function droneLook(state, place) {
  const { drones } = state;
  const isUnseen = place.state === 'Detected' && !place.charted && place.kind === 'Unknown';
  if (!isUnseen || !drones.pads || place.ring > drones.reach) return null;
  return { solsLeft: drones.out[place.id], isReady: drones.ready };
}

function droneLabel({ drones }, siteId) {
  if (drones.out[siteId] != null) return '드론이 가는 중입니다';
  if (!drones.pads) return '드론 패드가 필요합니다';
  return drones.ready ? '드론을 보내 살펴보기' : '준비된 드론 없음';
}

/** A base that has stopped answering: go and look, or go and fight. */
function rescuePlan(state, outpost, choice) {
  const underWay = state.missions.find((m) => m.rival === outpost.site);
  if (underWay) return { solsLeft: underWay.sols };
  const missingFuel = state.helpFuel - amountOf(state, 'Fuel');
  const names = namesOf(state, choice.team);
  const raidersSeen = Boolean(outpost.heldBy);
  return {
    outpostId: outpost.id,
    raidersSeen,
    fuel: state.helpFuel,
    send: {
      label: missingFuel > 0 ? `연료가 ${Math.ceil(missingFuel)} 더 필요합니다` : sendLabel(names),
      disabled: !names.length || missingFuel > 0,
    },
    drone: {
      label: droneLabel(state, outpost.site),
      disabled: !state.drones.ready || state.drones.out[outpost.site] != null,
    },
    canFlyThere: !raidersSeen && state.drones.ready,
  };
}

/** A mine is worth what it digs up; the rest are worth more than their output. */
function offerText({ name, makes, slots }) {
  const [output, ...others] = perWorker({ makes, slots });
  if (!output || others.length || !/Mine/.test(name)) return OUTPOST_TEXT[name];
  return `일꾼 한 명당 매 솔 ${output.amount} ${output.kind.toLowerCase()}, 최대 ${slots}명`;
}

function outpostOffers(state, place) {
  return place.outposts.map((name) => {
    const { cost, slots, bunks, makes } = state.outpostCatalog.find((o) => o.name === name);
    const disabled = amountOf(state, 'Materials') < cost || !state.canBuild;
    return { name, cost, slots, bunks, text: offerText({ name, makes, slots }), disabled };
  });
}

/** Who runs a place that was taken from you. */
function describeHolders({ heldBy, raiders, theirWorker }) {
  const guardsThere = raiders ? `${raiders}명이 지킵니다` : '경비 없음';
  return theirWorker
    ? { alarm: `${heldBy}이(가) 차지했습니다.`, text: `일꾼 하나, ${guardsThere}. 생산물은 그들이 가집니다` }
    : { alarm: `${heldBy}이(가) 차지했습니다.`, text: `${guardsThere}만 있고 일꾼이 없어 아무것도 생산하지 못합니다` };
}

/** A mine that could do better with one more pair of hands. */
function roomForMore(outpost) {
  if (!/Mine/.test(outpost.name) || outpost.staff.length >= outpost.slots) return '';
  return '. Room for one more';
}

/** The words under the name. `alarm` comes first and in red. */
function describe(place, outpost, project) {
  if (project) return { text: `${project.name}, 건설 중` };
  if (place.state === '조사됨') return { text: '여기 와 본 적이 있습니다. 무언가 지을까요?' };
  if (place.state !== '개발됨') return { text: PLACE_TEXT[place.kind] };
  if (!outpost) return { text: '당신의 전초기지' };
  if (outpost.heldBy) return describeHolders(outpost);
  if (outpost.silent) return { alarm: '교신 없음.', text: '무전 문제일 수도, 공격일 수도 있습니다' };
  if (isIdle(outpost)) return { alarm: '여기서 일하는 사람이 없습니다.', text: '누군가 일하기 전까지는 아무것도 생산하지 못합니다' };
  if (outpost.buildings) return { text: `${workersAt(outpost)}명 작업 중`, output: leftOver(outpost) };
  const staff = outpost.staff.length ? `. ${listOf(outpost.staff)} at work` : '';
  return { text: `${outpost.name}${staff}${roomForMore(outpost)}`, output: outputOf(outpost) };
}

/** What the bottom of the card offers. Only one of these applies at a time. */
function actionFor(state, place, outpost, choice, queries) {
  if (outpost?.silent) return { type: 'rescue', ...rescuePlan(state, outpost, choice) };
  if (outpost) return { type: 'visit' };
  const project = buildingAt(state, place.id);
  if (project) return { type: 'building', solsLeft: project.sols };
  const trip = tripTo(state, place.id);
  if (trip) return { type: 'underWay', isOutbound: trip.phase === '출발함', solsLeft: trip.sols };
  const reason = place.state === '개발됨' ? '' : outOfReach(state, place);
  if (reason)
    return { type: 'blocked', reason, way: wayToReach(state, place), drone: droneLook(state, place) };
  if (place.state === '탐지됨')
    return {
      type: 'trip',
      plan: tripPlan(state, place, choice, queries),
      drone: droneLook(state, place),
    };
  return { type: 'build', offers: outpostOffers(state, place) };
}

function headingOf(place, outpost) {
  if (outpost?.buildings)
    return { title: outpost.name, name: '당신 콜로니의 일부', base: outpost.buildings };
  return { title: PLACE_NAMES[place.kind], name: place.name };
}

/** A place somebody could go to, or already lives at. */
export function placeScreen(state, place, choice, queries) {
  const isOurs = place.state === '개발됨';
  const outpost = isOurs ? outpostAt(state, place.id) : null;
  const action = actionFor(state, place, outpost, choice, queries);
  const canGo = action.type === 'trip';
  const needsTeam = canGo || action.type === 'rescue';
  return {
    id: place.id,
    ...headingOf(place, outpost),
    picture: isOurs && !place.won ? 'Habitat1' : PLACE_PICTURES[place.kind],
    ...describe(place, outpost, buildingAt(state, place.id)),
    isFilmed: Boolean(place.charted) && canGo && place.kind !== 'Spot',
    isPicking: choice.isPicking,
    seats: canGo && {
      team: `${choice.team.size}/${state.vehicle.seats}`,
      escort: `${choice.escort.size}/${state.kit.seats}`,
    },
    picker: choice.isPicking && needsTeam ? teamPicker(state, choice, queries.teamWorth, canGo) : null,
    guardPost: outpost ? guardPost(state, outpost) : null,
    action,
  };
}

/** Somebody or something moving across the map. */
export function travellerScreen(place) {
  const { kind, name, left } = place;
  if (kind === 'Raiders')
    return {
      title: 'Raiders',
      name,
      picture: 'RaidRover',
      text: left ? `${sols(left)} 뒤 도착` : '거의 다 왔습니다',
      isThreat: true,
    };
  const arrival = kind === 'TeamDrone' ? `${sols(left)} 뒤 보고` : `${sols(left)} 남음`;
  return {
    title: PLACE_NAMES[kind],
    name,
    picture: { TeamFly: 'Hopper', TeamDrone: 'Drone' }[kind] || 'Rover',
    text: left ? arrival : '거의 다 왔습니다',
    isThreat: false,
  };
}

export const placeById = (state, id) => placesOnMap(state).find((place) => place.id === id);

function placeStatus(state, place) {
  if (tripTo(state, place.id)) return { status: '팀 도착' };
  if (place.outposts.length) return { status: '여기 짓기' };
  return place.state === '조사됨' ? { status: '방문함' } : { fuel: place.fuel, isWalk: place.walk };
}

/** Places somebody could go or build, nearest first within each kind. */
export function destinations(state) {
  const visible = visiblePlaces(state);
  const reachable = visible
    .filter((p) => p.reachable && p.state !== '개발됨' && !NOT_A_DESTINATION.test(p.kind))
    .sort((a, b) => a.fuel - b.fuel);
  const toRow = (place) => ({
    id: place.id,
    kind: place.kind,
    title: PLACE_NAMES[place.kind],
    name: place.name,
    ...placeStatus(state, place),
  });
  const buildable = reachable.filter((p) => p.outposts.length);
  const unvisited = reachable.filter((p) => !p.outposts.length);
  const byKind = MAP_FILTERS.slice(1).map((filter) => ({
    title: filter[0] === 'Bases' ? '표시됨' : filter[1],
    places: unvisited.filter((p) => kindsIn(filter).includes(p.kind)).map(toRow),
  }));
  return {
    groups: [{ title: '건설 가능', places: buildable.map(toRow) }, ...byKind].filter(
      (group) => group.places.length,
    ),
    tooFar: visible.filter((p) => !p.reachable && p.state === '탐지됨').length,
  };
}
