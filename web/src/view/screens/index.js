// Which screen shows what: gathers the plain data for a screen, and hands it to the view that draws it.
import { DECLARE_WAR, MISSION } from '../../content/rivals.js';
import { buildScreen, buildingScreen } from '../../viewmodel/buildings.js';
import { gangScreen, huntTeam, wantedList } from '../../viewmodel/gangs.js';
import { envoyScreen } from '../../viewmodel/envoys.js';
import { goalsScreen } from '../../viewmodel/goals.js';
import { logEntries } from '../../viewmodel/log.js';
import { ownPlaces, visitScreen } from '../../viewmodel/outposts.js';
import { LUXURIES } from '../../content/luxuries.js';
import { collectionScreen, luxuryScreen } from '../../viewmodel/luxuries.js';
import { siegeScreen } from '../../viewmodel/siege.js';
import { crewScreen, personScreen, securityScreen } from '../../viewmodel/people.js';
import {
  defaultTeam,
  destinations,
  placeById,
  placeScreen,
  rescueTeam,
  travellerScreen,
} from '../../viewmodel/place.js';
import { missionScreen, missionTeam, rivalScreen, warScreen } from '../../viewmodel/rival.js';
import { scienceScreen } from '../../viewmodel/science.js';
import { hasPicture, targetScreen } from '../../viewmodel/targets.js';
import { stockScreen } from '../../viewmodel/stock.js';
import { estateScreen } from '../../viewmodel/estate.js';
import { cityScreen } from '../../viewmodel/city.js';
import { gangById, outpostAt, rivalById } from '../../viewmodel/colony.js';
import { buildView } from './build.js';
import { buildingView } from './building.js';
import { estateView } from './estate.js';
import { cityView } from './city.js';
import { gangView, wantedView } from './gang.js';
import { envoyView } from './envoy.js';
import { goalsView } from './goals.js';
import { logView } from './log.js';
import { destinationsView, ownPlacesView } from './map-lists.js';
import { crewView, personView, securityView } from './people.js';
import { placeView, travellerView } from './place.js';
import { prisonerView } from './prisoner.js';
import { missionView, rivalView, warView } from './rival.js';
import { scienceView } from './science.js';
import { settingsView } from './settings.js';
import { targetsView } from './targets.js';
import { stockView } from './stock.js';
import { collectionView, gunsView, luxuriesView } from './luxuries.js';
import { gunsScreen } from '../../viewmodel/guns.js';
import { siegeView } from './siege.js';
import { visitView } from './visit.js';
import { secondary } from '../html.js';

function neighbourScreen(state, rival, context) {
  const { part, choice, queries, answer } = context;
  if (choice.who) return { ...envoyView(envoyScreen(state, rival, choice)), className: 'rival' };
  if (choice.missionKind == null)
    return { ...rivalView(rivalScreen(state, rival, part, queries.forecast), answer), className: 'rival' };
  if (choice.missionKind === LUXURIES)
    return { ...luxuriesView(luxuryScreen(state, rival, choice.item), answer), className: 'rival' };
  if (choice.missionKind === DECLARE_WAR) return { ...warView(warScreen(rival)), className: 'rival' };
  if (choice.missionKind === MISSION.sabotage && hasPicture(rival) && !choice.building)
    return { ...targetsView(targetScreen(rival), queries.basePictureOf), className: 'rival' };
  choice.team = missionTeam(state, choice.missionKind, choice.team);
  const mission = missionScreen(state, rival, choice, queries.forecast);
  return { ...missionView(mission), className: 'rival' };
}

function mapListView(state, mapList) {
  if (mapList === 'own') return ownPlacesView(ownPlaces(state));
  if (mapList === 'wanted') return wantedView(wantedList(state));
  return destinationsView(destinations(state));
}

function mapScreen(state, context) {
  const { arg, mapList, choice, queries } = context;
  if (!arg) {
    return { ...mapListView(state, mapList), className: 'list' };
  }
  const gang = gangById(state, arg);
  if (gang) {
    choice.team ||= huntTeam(state, choice.huntWay);
    return gangView(gangScreen(state, gang, choice, queries.huntOdds), queries.pictureOf);
  }
  const place = placeById(state, arg);
  if (!place) return { title: '지도', body: '<p>아직 닿는 곳이 없습니다.</p>' };
  if (/Team|Raiders/.test(place.kind)) return travellerView(travellerScreen(place), queries.pictureOf);
  if (place.kind === 'Rival' && !place.won)
    return neighbourScreen(state, rivalById(state, place.id), context);
  choice.team ||= outpostAt(state, place.id)?.silent ? rescueTeam(state) : defaultTeam(state);
  return placeView(placeScreen(state, place, choice, queries), queries);
}

function cityPage(state, { part, choice, queries }) {
  const screen = cityScreen(state, part, choice);
  if (screen.kind !== 'wanted') return cityView(screen, queries.clunkerPicture);
  const board = wantedView(wantedList(state));
  return { ...board, title: '수배자', foot: secondary('뒤로', 'showPart|') };
}

const CREW_TABS = {
  everyone: (state) => crewView(crewScreen(state)),
  guard: (state) => securityView(securityScreen(state)),
};

const SCREENS = {
  build: (state, { arg, tabs, hint, queries }) =>
    buildView(buildScreen(state, { selected: arg, tab: tabs.build, hint }), queries.pictureOf),
  city: cityPage,
  crew: (state, { tabs }) => CREW_TABS[tabs.crew || 'everyone'](state),
  estate: (state, { tabs }) => estateView(estateScreen(state, tabs.estate || '')),
  goals: (state) => goalsView(goalsScreen(state)),
  log: (state, { journal, tabs }) =>
    logView({ entries: logEntries(journal.entries, tabs.log, journal.newCount), page: tabs.log }),
  guns: (state, { choice }) => gunsView(gunsScreen(state, choice.item)),
  luxuries: (state, { choice }) => collectionView(collectionScreen(state, choice.item)),
  map: mapScreen,
  member: (state, { arg }) => personView(personScreen(state, arg)),
  module: (state, { arg, choice }) => buildingView(buildingScreen(state, arg, choice.isPicking)),
  prisoner: prisonerView,
  science: (state) => scienceView(scienceScreen(state)),
  settings: settingsView,
  stock: (state, { arg }) => stockView(stockScreen(state, arg)),
  visit: (state, { arg }) => {
    const siege = siegeScreen(state, arg);
    return siege ? siegeView(siege) : visitView(visitScreen(state, arg));
  },
};

/** The contents of a screen: { title, body, foot, className }. */
export const renderScreen = (name, state, context) => SCREENS[name](state, context);
