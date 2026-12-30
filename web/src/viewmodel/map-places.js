// Everything with a place on the map, and which of it is worth showing.
import { MAP_FILTERS } from '../content/places.js';
import { MISSION } from '../content/rivals.js';
import { buildingAt, gangById, outpostAt, rivalById, stance } from './colony.js';
import { listOf } from './format.js';

const RAID_WARNING_SOLS = 5;
const ALWAYS_NEAR = { state: 'Detected', reachable: true, ring: 1, outposts: [] };

export const onBearing = (angle, distance) => ({
  x: Math.cos(angle) * distance,
  y: Math.sin(angle) * distance,
});

function positionOf(state, id) {
  const site = state.map.find((m) => m.id === id);
  if (site) return site;
  const rival = rivalById(state, id);
  return rival && onBearing(rival.angle, rival.distance);
}

function dronesInTheAir(state) {
  return Object.entries(state.drones.out)
    .filter(([target]) => positionOf(state, target))
    .map(([target, solsLeft]) => {
      const { x, y } = positionOf(state, target);
      const progress = solsLeft > 1 ? 0.4 : 0.86;
      return {
        ...ALWAYS_NEAR,
        id: `fly-${target}`,
        name: outpostAt(state, target)?.name || rivalById(state, target)?.name || '주변 살피는 중',
        kind: 'TeamDrone',
        x: x * progress,
        y: y * progress,
        left: solsLeft,
      };
    });
}

function unrestOf(rival) {
  if (rival.revolt) return 2;
  return rival.temper > 2 ? 1 : 0;
}

const rivalColonies = (state) =>
  state.rivals
    .filter((rival) => !rival.beaten || outpostAt(state, rival.id))
    .map((rival) => ({
      id: rival.id,
      name: rival.name,
      kind: 'Rival',
      won: rival.beaten,
      // known once it is yours, or once a scout has been there
      buildings: outpostAt(state, rival.id)?.buildings || rival.base,
      unrest: unrestOf(rival),
      mood: rival.beaten ? 'friend' : stance(rival),
      state: rival.beaten ? 'Exploited' : 'Detected',
      reachable: true,
      ring: 9,
      outposts: [],
      ...onBearing(rival.angle, rival.distance),
    }));

const raidersOnTheRoad = (state) =>
  state.rivals
    .filter((r) => !r.beaten && r.treaty === 'None' && r.raidIn != null && r.raidIn <= RAID_WARNING_SOLS)
    .map((rival) => ({
      ...ALWAYS_NEAR,
      id: `raid-${rival.id}`,
      name: rival.name,
      kind: 'Raiders',
      left: rival.raidIn,
      ...onBearing(rival.angle, rival.distance * Math.min(1, (rival.raidIn + 0.6) / 5.6)),
    }));

const outlawCamps = (state) =>
  state.gangs
    .filter((gang) => gang.known)
    .map(({ id, name, angle, distance }) => ({
      ...ALWAYS_NEAR,
      id,
      name,
      kind: 'Gang',
      ...onBearing(angle, distance),
    }));

/** What it is drawn as, by how much of it stands. */
const cityOnMap = ({ city }) =>
  city.founded
    ? [
        {
          ...ALWAYS_NEAR,
          id: city.id,
          name: city.name,
          kind: 'City',
          model: city.open ? `City${city.places.length + 1}` : 'City0',
          ...onBearing(city.angle, city.distance),
        },
      ]
    : [];

const whoIs = (state, id) => rivalById(state, id) || gangById(state, id);

/** Missions that are drawn as people on the road. */
export const missionsOnTheRoad = (state) =>
  state.missions.filter((m) => m.sols != null && m.kind !== MISSION.fight && whoIs(state, m.rival));

const TRIP_SOLS = { [MISSION.scout]: 3, [MISSION.talks]: 3, [MISSION.hunt]: 2, [MISSION.manhunt]: 2 };

/** 0 at your gate, 1 at theirs. */
function shareOfTheWay({ kind, sols }) {
  if (kind === MISSION.relief) return 0.5;
  const wholeTrip = TRIP_SOLS[kind] || 5;
  return 1 - Math.abs(1 - 2 * Math.min(1, sols / wholeTrip));
}

const onTheWayTo = ({ angle, distance }, share) => onBearing(angle, 0.1 + (distance - 0.14) * share);

const teamsOnTheRoad = (state) =>
  missionsOnTheRoad(state).map((mission, index) => ({
    ...ALWAYS_NEAR,
    id: `out-${index}-${mission.rival}`,
    name: listOf(mission.team),
    kind: mission.hopper || (mission.kind === MISSION.relief && state.vehicle.tier >= 2) ? 'TeamFly' : 'Team',
    left: mission.sols,
    ...onTheWayTo(whoIs(state, mission.rival), shareOfTheWay(mission)),
  }));

export const placesOnMap = (state) => [
  ...dronesInTheAir(state),
  ...state.map,
  ...rivalColonies(state),
  ...outlawCamps(state),
  ...cityOnMap(state),
  ...raidersOnTheRoad(state),
  ...teamsOnTheRoad(state),
];

function isWorthShowing(state, place) {
  if (place.outposts.length) return true;
  // yours, or used up and empty
  if (place.state === 'Exploited') return Boolean(outpostAt(state, place.id) || buildingAt(state, place.id));
  if (place.state !== 'Detected') return false;
  const droneCouldSeeIt = state.drones.pads > 0 && place.ring <= state.drones.reach;
  const isNear = place.reachable || place.ring <= state.reach + 1;
  return place.kind === 'Signal' || isNear || droneCouldSeeIt || Boolean(place.charted);
}

/** Places to go, places you own, and a hint of what lies beyond. */
export const visiblePlaces = (state) => placesOnMap(state).filter((place) => isWorthShowing(state, place));

const BASES = 'Bases';
const filterByKey = (key) => MAP_FILTERS.find(([filterKey]) => filterKey === key);
export const kindsIn = ([, , , ...kinds]) => kinds;

export function matchesFilter(place, key) {
  if (!key) return true;
  return place.state === 'Exploited' ? key === BASES : kindsIn(filterByKey(key)).includes(place.kind);
}

/** The filters that have something to show, and which one is on. A filter that ran empty switches itself off. */
export function mapFilters(places, currentKey) {
  const hasPlaces = (key) => places.some((place) => matchesFilter(place, key));
  const active = currentKey && hasPlaces(currentKey) ? currentKey : '';
  return {
    active,
    options: MAP_FILTERS.filter(([key]) => !key || hasPlaces(key)).map(([key, label, icon]) => ({
      key,
      label,
      icon,
      isActive: key === active,
    })),
  };
}
