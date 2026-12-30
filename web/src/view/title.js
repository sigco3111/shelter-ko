// The two screens before the game: the title, and where to land.
import { LANDING_SITES, TERRAIN_DEFENCE } from '../content/landing-sites.js';
import { siteName } from '../viewmodel/format.js';
import { each, esc } from './html.js';

// A full address: inside a style, a relative one is looked up from the stylesheet's folder.
const pictureOf = (site) => new URL(`map/${site}.jpg`, document.baseURI).href;

export function titleView(save, isReadyMade) {
  const resume = () =>
    `<button class="go" data-do="resume">솔 ${save.sol}에서 계속하기<small>${isReadyMade ? '준비된 콜로니' : esc(save.site)}</small></button>`;
  const land = save
    ? '<button class="quiet" data-do="pickSite">새 콜로니 시작</button>'
    : '<button class="go" data-do="pickSite">착륙 지점 고르기</button>';
  // a new colony would replace the player's own, which is not the one offered here
  const start = isReadyMade ? '<button class="quiet" data-do="backToOwn">내 게임으로 돌아가기</button>' : land;
  return `<section class="title"><h1>Shelter</h1><p>화성에 콜로니를 세우세요.</p>
    <div class="stack">${save ? resume() : ''}${start}</div></section>`;
}

export function landingView(sites) {
  const order = Object.keys(LANDING_SITES);
  const sorted = [...sites].sort((a, b) => order.indexOf(a.id) - order.indexOf(b.id));
  const card = ({ id, name, defence }) => {
    const [difficulty, character] = LANDING_SITES[id];
    return `<button data-do="land|${id}" style="--pic:url(${pictureOf(id)})"><em>${difficulty}</em><b>${esc(siteName(name))}</b><span>${character}. ${TERRAIN_DEFENCE[defence]}</span></button>`;
  };
  return `<section class="landing"><header><h2>착륙 지점 선택</h2></header><div class="places">${each(sorted, card)}</div></section>`;
}
