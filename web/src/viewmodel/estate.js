// Everything you own at once: each colony with its buildings, and whatever is being built, wherever that is.
import { ORDER } from '../content/people.js';
import { amountOf, openPlacesIn } from './colony.js';
import { percent, sols } from './format.js';
import { inShort, numbered, outpostRow, byNeed, workRow } from './jobs.js';
import { isIdle, workersAt } from './outposts.js';

export const HOME = '본 기지';

const plural = (count, word) => `${word} ${count}개`;

/** Whether it is a colony with buildings of its own, and not a mine or a relay. */
const isColony = (outpost) => Boolean(outpost.buildings);

const emptyAtHome = (state) =>
  state.modules.filter((m) => m.slots && !m.staff.length && openPlacesIn(state, m) > 0);
const emptyMines = (state) => state.outposts.filter((o) => o.site && !o.silent && isIdle(o));

function placeName(state, siteId) {
  if (!siteId) return HOME;
  const outpost = state.outposts.find((o) => o.site === siteId);
  return outpost ? outpost.name : '지도 밖 원정 중';
}

const progress = (share, left) => ({ share, percent: percent(share), left });

/** What the workshop at home makes, and what goes up at each of the others. */
function underWay(state) {
  const isMoving = state.fabrication > 0;
  const home = state.projects.map((project) => ({
    name: project.job === 'Upgrade' ? `${project.name}, 업그레이드` : project.name,
    where: placeName(state, project.site),
    go: project.site ? `open|map|${project.site}` : 'open|build',
    ...progress(
      project.progress,
      project.sols != null && (isMoving || project.rushed) ? sols(project.sols) : '건설 인력 대기 중',
    ),
  }));
  const away = state.outposts
    .filter((o) => o.work)
    .map((o) => ({
      name: o.work,
      where: o.name,
      go: `visit|${o.site}`,
      ...progress(Math.max(0, 1 - o.workLeft / o.workSols), sols(o.workLeft)),
    }));
  return [...home, ...away].sort((a, b) => b.share - a.share);
}

const MOST_KINDS = 9;

/** The home base has dozens: what there is most of, and how many more. Everything is under "누가 어디서 일하는지". */
function shortList(names) {
  if (names.length <= MOST_KINDS + 1) return names;
  const count = (name) => Number(/×(\d+)$/.exec(name)?.[1] || 1);
  const most = [...names].sort((a, b) => count(b) - count(a)).slice(0, MOST_KINDS);
  return [...most, `${names.length - MOST_KINDS}가지 더`];
}

function homeCard(state, work) {
  const empty = emptyAtHome(state).length;
  return {
    go: 'estateTab|work',
    name: HOME,
    note: `${state.crew.length}명과 로봇`,
    trouble: empty ? `빈자리 ${empty}` : '',
    buildings: shortList(inShort(state.modules.filter((m) => m.kind !== 'Wall').map((m) => m.name))),
    building: work.filter((job) => job.where === HOME).length,
  };
}

function colonyCard(outpost, work) {
  const broken = outpost.buildings.filter((b) => b.down).length;
  const isUnguarded = !outpost.silent && !outpost.guards.length;
  let trouble = isUnguarded ? '경비 없음' : '';
  if (broken) trouble = `파손 ${broken}`;
  if (outpost.silent) trouble = '교신 없음';
  return {
    go: `${outpost.silent ? 'open|map' : 'visit'}|${outpost.site}`,
    name: outpost.name,
    note: `${workersAt(outpost)}명 작업 중`,
    trouble,
    buildings: inShort([...outpost.buildings.map((b) => b.name), ...(outpost.rail ? ['철도'] : [])]),
    building: work.filter((job) => job.where === outpost.name).length,
  };
}

function cityCard({ city, credits }) {
  const go = 'open|city';
  if (!city.founded)
    return { go, name: '도시 건설', note: city.whyNot || '동업자들과 함께', buildings: [] };
  const note = city.open ? `${city.people}명 · 크레딧 ${credits}` : `${sols(city.opensIn)} 뒤 개장`;
  return {
    go,
    name: city.name,
    note,
    trouble: city.runDown ? '황폐함' : '',
    buildings: city.places,
    building: city.work ? 1 : 0,
  };
}

function overview(state) {
  const work = underWay(state);
  const standing = state.outposts.filter((o) => o.site);
  return {
    work,
    colonies: [
      homeCard(state, work),
      ...standing.filter(isColony).map((o) => colonyCard(o, work)),
      cityCard(state),
    ],
    mines: standing
      .filter((o) => !isColony(o))
      .map(outpostRow)
      .sort(byNeed),
  };
}

function whoWorksWhere(state) {
  const places = numbered(state.modules.filter((m) => m.slots));
  const alone = state.modules.filter((m) => !m.slots && m.kind !== 'Wall');
  return {
    buildings: places.map((place) => workRow(place, openPlacesIn(state, place.building))).sort(byNeed),
    alone: inShort(alone.map((m) => m.name)).join(', '),
  };
}

/** How many places stand empty that somebody could work in. */
export const emptyPlaces = (state) => emptyAtHome(state).length + emptyMines(state).length;

/** The colony shares people out between buildings only with this much food in store, as in the rules. */
const ENOUGH_FOOD_SOLS = 25;

const PINNED = [ORDER.stay, ORDER.repairs, ORDER.workshop];
const isPinned = (person) => person.free && !person.infirm && PINNED.includes(person.order);

/** Why places are empty although everybody has a job. */
export function whyEmpty(state) {
  const empty = emptyPlaces(state);
  const eaters = state.crew.filter((c) => !c.humanoid).length;
  if (amountOf(state, 'Food') < eaters * ENOUGH_FOOD_SOLS)
    return '모두 일자리가 있습니다. 식량이 우선이라, 더 쌓이면 이 자리가 채워집니다.';
  return `모두 일자리가 있습니다. ${empty === 1 ? '한 명' : '더 많은 사람'}이 필요합니다.`;
}

function staffing(state) {
  const empty = emptyPlaces(state);
  if (!empty) {
    const isLabWaiting = state.modules.some((m) => m.kind === 'Laboratory' && !m.staff.length);
    const labs = '연구할 것이 생기면 연구소가 채워집니다.';
    return {
      title: '사람이 모자란 곳이 없습니다',
      text: isLabWaiting ? labs : '대원들은 필요한 곳으로 스스로 갑니다.',
    };
  }
  const canFill = state.crew.some(isPinned);
  const text = canFill ? '한 가지 일에 고정된 사람이 있습니다. 이걸 풀면 옮길 수 있습니다.' : whyEmpty(state);
  return { title: `사람이 없는 자리 ${empty}곳`, text, isShort: true, canFill };
}

export function estateScreen(state, tab) {
  return {
    tab,
    staffing: staffing(state),
    ...(tab === 'work' ? whoWorksWhere(state) : overview(state)),
  };
}
