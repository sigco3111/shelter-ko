// The labels pinned to places on the map, and what happens where they crowd together.
import { PLACE_NAMES } from '../content/places.js';
import { buildingAt, outpostAt, tripTo } from './colony.js';
import { sols } from './format.js';
import { matchesFilter, placesOnMap } from './map-places.js';
import { isIdle, outputOf } from './outposts.js';

const CROWD_WIDTH = 44;
const CROWD_HEIGHT = 46;
/** A city is drawn wider than the rest, and pins on its houses would take its taps. */
const CITY_CROWD = 1.6;
/** Pins this important always show, however close they stand. */
const ALWAYS_SHOWN = 2;

const ON_THE_MOVE = /Raiders|Team/;

/** How far you have got with a place: 'unseen', 'ready' to build on, or nothing for the rest. */
function progressOf(place) {
  if (place.state === 'Exploited' || /Rival|Gang|City/.test(place.kind) || ON_THE_MOVE.test(place.kind))
    return '';
  if (place.outposts.length) return 'ready';
  return place.state === 'Detected' ? 'unseen' : '';
}

/** What one of your places brings in, or what stops it. */
function outpostCaption(outpost) {
  if (outpost.heldBy) return `${outpost.heldBy}이(가) 점령`;
  if (outpost.silent) return '교신 없음';
  if (isIdle(outpost)) return '일꾼 없음';
  const output = outpost.buildings ? [] : outputOf(outpost);
  return output.length === 1 ? `+${output[0].amount}` : '';
}

const tripCaption = ({ phase, sols: left }) => (phase === 'Outbound' ? sols(left) : `귀환 ${sols(left)}`);

function captionOf(place, { isSelected, isBuilding, outpost, trip }) {
  if (trip) return tripCaption(trip);
  if (isBuilding) return '건설 중';
  const news = outpost && outpostCaption(outpost);
  if (news) return news;
  if (/Rival|Gang|City/.test(place.kind)) return place.name;
  if (ON_THE_MOVE.test(place.kind)) return PLACE_NAMES[place.kind];
  if (progressOf(place) === 'ready') return '여기 짓기';
  if (!isSelected || place.kind === 'Unknown') return '';
  return place.state === '당신 것' ? '당신 것' : PLACE_NAMES[place.kind];
}

function classesOf(place, { isSelected, isSilent, isBuilding, outpost }) {
  const flags = [
    place.unrest > 1 && 'riot',
    !place.reachable && 'far',
    isSelected && 'on',
    isSilent && 'quiet',
    isBuilding && 'building',
    outpost && isIdle(outpost) && 'idle',
    outpost?.heldBy && 'held',
  ];
  return [place.kind, place.mood, place.state, progressOf(place), ...flags].filter(Boolean).join(' ');
}

const UNREST = ['', '불안', '반란'];

/** What every pin says, by the id of its place. */
export function pinLabels(state, selectedId, filterKey) {
  const shown = placesOnMap(state).filter((p) => p.id === selectedId || matchesFilter(p, filterKey));
  return new Map(
    shown.map((place) => {
      const outpost = place.state === 'Exploited' ? outpostAt(state, place.id) : null;
      const status = {
        outpost,
        trip: tripTo(state, place.id),
        isSelected: place.id === selectedId,
        isSilent: Boolean(outpost?.silent),
        isBuilding: Boolean(buildingAt(state, place.id)),
      };
      const label = {
        id: place.id,
        kind: place.kind,
        isOurs: place.state === 'Exploited' && !status.isBuilding,
        caption: captionOf(place, status),
        unrest: status.isSilent || place.state === 'Exploited' ? '' : UNREST[place.unrest || 0],
        classes: classesOf(place, status),
        description: `${PLACE_NAMES[place.kind]}, ${place.name}`,
        rank: rankOf(place, status),
      };
      return [place.id, label];
    }),
  );
}

/** Places on the same spot as the one being looked at, as things to go to. Nothing when it stands alone. */
export function nearbyPlaces(state, ids, currentId) {
  const places = placesOnMap(state).filter((place) => ids.includes(place.id));
  if (places.length < 2) return [];
  return places.map(({ id, kind, name }) => ({ id, kind, name, isCurrent: id === currentId }));
}

/** Which pin stands for the others in a crowd: the lowest number wins. */
function rankOf(place, { isSelected, trip }) {
  if (isSelected) return 0;
  if (trip || ON_THE_MOVE.test(place.kind)) return 1;
  if (/Rival|Gang|City/.test(place.kind)) return 2;
  if (place.state === 'Exploited') return 3;
  if (place.deposit || place.kind === 'SupplyDrop') return 4;
  if (!place.reachable) return 9;
  return place.kind === 'Unknown' ? 7 : 5;
}

/**
 * Where places crowd together the most useful one stands for the rest.
 * Your base hides nobody: it is drawn under them.
 * Takes [{ id, x, y, rank }] and returns the hidden ids, and by the id of each remaining pin those behind it.
 */
export function groupCrowdedPins(points) {
  const standing = [];
  const hidden = new Set();
  const behind = new Map();
  for (const point of points.filter(({ id }) => id !== 'base').sort((a, b) => a.rank - b.rank)) {
    const leader =
      point.rank > ALWAYS_SHOWN &&
      standing.find((other) => {
        const reach = other.kind === 'City' ? CITY_CROWD : 1;
        return (
          Math.abs(other.x - point.x) < CROWD_WIDTH * reach &&
          Math.abs(other.y - point.y) < CROWD_HEIGHT * reach
        );
      });
    if (!leader) {
      standing.push(point);
      continue;
    }
    hidden.add(point.id);
    behind.set(leader.id, [...(behind.get(leader.id) || []), point.id]);
  }
  return { hidden, behind };
}
